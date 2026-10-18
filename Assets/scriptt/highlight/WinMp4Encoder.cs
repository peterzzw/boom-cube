// SPDX-License-Identifier: MIT
using System;
using System.Runtime.InteropServices;

/// <summary>
/// Windows Media Foundation：把 NV12 帧写成 H.264 MP4。不上传。
/// </summary>
public static class WinMp4Encoder
{
    const int MfVersion = 0x00020070;

    public static bool TryWrite(string path, int width, int height, int fps, byte[][] frames, out string error)
    {
        return TryWrite(path, width, height, fps, frames, 0, null, out error);
    }

    public static bool TryWrite(string path, int width, int height, int fps, byte[][] frames, int sampleRate, byte[] pcm, out string error)
    {
        bool withAudio = sampleRate > 0 && pcm != null && pcm.Length >= 4;
        Session session;
        if (!Session.TryOpen(path, width, height, fps, withAudio ? sampleRate : 0, out session, out error))
            return false;
        using (session)
        {
            int nv12 = width * height * 3 / 2;
            for (int i = 0; i < frames.Length; i++)
            {
                if (frames[i] == null || frames[i].Length < nv12)
                {
                    error = "short frame " + i;
                    return false;
                }
                if (!session.WriteVideo(frames[i], out error))
                    return false;
            }
            if (withAudio && !session.WritePcm(pcm, out error))
                return false;
            return session.Finish(out error);
        }
    }

    /// <summary>边转边写，避免把整段原画都堆在内存里。</summary>
    public sealed class Session : IDisposable
    {
        IMFSinkWriter writer;
        IMFMediaType videoOut;
        IMFMediaType videoIn;
        IMFMediaType audioOut;
        IMFMediaType audioIn;
        object dxgiManager;
        IntPtr d3dDevice;
        IntPtr d3dContext;
        int videoStream;
        int audioStream = -1;
        long frameDur;
        int sampleRate;
        int frameIndex;
        bool mfStarted;
        public bool Hardware;

        public static bool TryOpen(string path, int width, int height, int fps, int sampleRate, out Session session, out string error)
        {
            if (fps < 1)
                fps = 1;
            return TryOpen(path, width, height, fps, 1, sampleRate, out session, out error);
        }

        public static bool TryOpen(string path, int width, int height, int rateNum, int rateDen, int sampleRate, out Session session, out string error)
        {
            session = null;
            error = null;
            if (rateNum < 1)
                rateNum = 1;
            if (rateDen < 1)
                rateDen = 1;
            if (width < 2 || height < 2 || (width & 1) != 0 || (height & 1) != 0)
            {
                error = "bad size";
                return false;
            }
            var s = new Session();
            s.frameDur = 10000000L * rateDen / rateNum;
            if (s.frameDur < 1)
                s.frameDur = 1;
            s.sampleRate = sampleRate;
            try
            {
                int hr = CoInitializeEx(IntPtr.Zero, 0);
                if (hr < 0 && hr != unchecked((int)0x80010106))
                {
                    error = "CoInitialize " + Hex(hr);
                    s.Dispose();
                    return false;
                }
                hr = MFStartup(MfVersion, 0);
                if (hr < 0)
                {
                    error = "MFStartup " + Hex(hr);
                    s.Dispose();
                    return false;
                }
                s.mfStarted = true;
                string setupError = null;
                bool ready = false;
                for (int pass = 0; pass < 2 && !ready; pass++)
                {
                    ClearWriter(s);
                    if (pass == 0)
                    {
                        if (!TryHardwareWriter(path, s, out setupError))
                            continue;
                        s.Hardware = true;
                    }
                    else
                    {
                        hr = MFCreateSinkWriterFromURL(path, IntPtr.Zero, IntPtr.Zero, out s.writer);
                        if (hr < 0 || s.writer == null)
                        {
                            error = setupError ?? ("CreateWriter " + Hex(hr));
                            s.Dispose();
                            return false;
                        }
                        s.Hardware = false;
                    }
                    if (SetupStreams(s, width, height, rateNum, rateDen, sampleRate, out setupError))
                        ready = true;
                }
                if (!ready)
                {
                    error = setupError ?? "open";
                    s.Dispose();
                    return false;
                }
                session = s;
                return true;
            }
            catch (Exception ex)
            {
                error = ex.GetType().Name + " " + ex.Message;
                s.Dispose();
                return false;
            }
        }

        public bool WriteVideo(byte[] nv12, out string error)
        {
            long duration = frameDur;
            return WriteVideoAt(nv12, frameIndex * duration, duration, out error);
        }

        public bool WriteVideoAt(byte[] nv12, long time100ns, long duration100ns, out string error)
        {
            error = null;
            if (duration100ns < 1)
                duration100ns = 1;
            if (time100ns < 0)
                time100ns = 0;
            int hr = WriteFrame(writer, videoStream, nv12, nv12.Length, time100ns, duration100ns, out string step);
            if (hr < 0)
            {
                error = step + " " + frameIndex + " " + Hex(hr);
                return false;
            }
            frameIndex++;
            return true;
        }

        public bool WritePcm(byte[] pcm, out string error)
        {
            error = null;
            if (audioStream < 0 || pcm == null || pcm.Length < 4 || sampleRate <= 0)
                return true;
            const int Packet = 1024;
            int packetBytes = Packet * 4;
            var chunk = new byte[packetBytes];
            int offset = 0;
            int index = 0;
            while (offset < pcm.Length)
            {
                int n = pcm.Length - offset;
                if (n > packetBytes)
                    n = packetBytes;
                if (n < packetBytes)
                {
                    Array.Clear(chunk, 0, packetBytes);
                    Buffer.BlockCopy(pcm, offset, chunk, 0, n);
                }
                else
                {
                    Buffer.BlockCopy(pcm, offset, chunk, 0, packetBytes);
                }
                long time = (long)index * Packet * 10_000_000L / sampleRate;
                long duration = (long)Packet * 10_000_000L / sampleRate;
                int hr = WriteFrame(writer, audioStream, chunk, packetBytes, time, duration, out string step);
                if (hr < 0)
                {
                    error = "audio " + step + " " + index + " " + Hex(hr);
                    return false;
                }
                offset += n;
                index++;
            }
            return true;
        }

        public bool Finish(out string error)
        {
            error = null;
            if (writer == null)
            {
                error = "no writer";
                return false;
            }
            int hr = writer.Finalize_();
            if (hr < 0)
            {
                error = "Finalize " + Hex(hr);
                return false;
            }
            return true;
        }

        public void Dispose()
        {
            Release(videoIn);
            Release(videoOut);
            Release(audioIn);
            Release(audioOut);
            Release(writer);
            videoIn = null;
            videoOut = null;
            audioIn = null;
            audioOut = null;
            writer = null;
            Release(dxgiManager);
            dxgiManager = null;
            if (d3dContext != IntPtr.Zero)
            {
                Marshal.Release(d3dContext);
                d3dContext = IntPtr.Zero;
            }
            if (d3dDevice != IntPtr.Zero)
            {
                Marshal.Release(d3dDevice);
                d3dDevice = IntPtr.Zero;
            }
            if (mfStarted)
            {
                MFShutdown();
                mfStarted = false;
            }
        }

        static void ClearWriter(Session s)
    {
        Release(s.videoIn);
        Release(s.videoOut);
        Release(s.audioIn);
        Release(s.audioOut);
        s.videoIn = null;
        s.videoOut = null;
        s.audioIn = null;
        s.audioOut = null;
        s.videoStream = 0;
        s.audioStream = -1;
        FreeHardware(s);
    }

    static bool SetupStreams(Session s, int width, int height, int rateNum, int rateDen, int sampleRate, out string error)
    {
        error = null;
        int hr = MFCreateMediaType(out s.videoOut);
        if (hr < 0 || !ConfigureH264(s.videoOut, width, height, rateNum, rateDen, out error))
        {
            if (error == null) error = "OutType " + Hex(hr);
            return false;
        }
        hr = s.writer.AddStream(s.videoOut, out s.videoStream);
        if (hr < 0)
        {
            error = "AddStream " + Hex(hr);
            return false;
        }
        if (sampleRate > 0)
        {
            hr = MFCreateMediaType(out s.audioOut);
            if (hr < 0 || !ConfigureAac(s.audioOut, sampleRate, out error))
            {
                if (error == null) error = "AacType " + Hex(hr);
                return false;
            }
            hr = s.writer.AddStream(s.audioOut, out s.audioStream);
            if (hr < 0)
            {
                error = "AddAudio " + Hex(hr);
                return false;
            }
        }
        hr = MFCreateMediaType(out s.videoIn);
        if (hr < 0 || !ConfigureNv12(s.videoIn, width, height, rateNum, rateDen, out error))
        {
            if (error == null) error = "InType " + Hex(hr);
            return false;
        }
        hr = s.writer.SetInputMediaType(s.videoStream, s.videoIn, IntPtr.Zero);
        if (hr < 0)
        {
            error = "SetInput " + Hex(hr);
            return false;
        }
        if (s.audioStream >= 0)
        {
            hr = MFCreateMediaType(out s.audioIn);
            if (hr < 0 || !ConfigurePcm(s.audioIn, sampleRate, out error))
            {
                if (error == null) error = "PcmType " + Hex(hr);
                return false;
            }
            hr = s.writer.SetInputMediaType(s.audioStream, s.audioIn, IntPtr.Zero);
            if (hr < 0)
            {
                error = "SetAudio " + Hex(hr);
                return false;
            }
        }
        hr = s.writer.BeginWriting();
        if (hr < 0)
        {
            error = "BeginWriting " + Hex(hr);
            return false;
        }
        return true;
    }

    static bool TryHardwareWriter(string path, Session s, out string error)
    {
        error = null;
        int level;
        int hr = D3D11CreateDevice(IntPtr.Zero, 1, IntPtr.Zero, 0x800, IntPtr.Zero, 0, 7, out s.d3dDevice, out level, out s.d3dContext);
        if (hr < 0 || s.d3dDevice == IntPtr.Zero)
        {
            error = "D3D " + Hex(hr);
            return false;
        }
        Guid mtGuid = new Guid("9B7E4E00-342C-4106-A19F-4F2704F689F0");
        IntPtr mtPtr;
        if (Marshal.QueryInterface(s.d3dDevice, ref mtGuid, out mtPtr) >= 0 && mtPtr != IntPtr.Zero)
        {
            var mt = (ID3D11Multithread)Marshal.GetObjectForIUnknown(mtPtr);
            Marshal.Release(mtPtr);
            mt.SetMultithreadProtected(1);
            Release(mt);
        }
        uint token;
        IMFDXGIDeviceManager mgr;
        hr = MFCreateDXGIDeviceManager(out token, out mgr);
        if (hr < 0 || mgr == null)
        {
            error = "DXGI " + Hex(hr);
            return false;
        }
        s.dxgiManager = mgr;
        hr = mgr.ResetDevice(s.d3dDevice, token);
        if (hr < 0)
        {
            error = "ResetDevice " + Hex(hr);
            return false;
        }
        IMFAttr attrs;
        hr = MFCreateAttributes(out attrs, 4);
        if (hr < 0 || attrs == null)
        {
            error = "attr " + Hex(hr);
            return false;
        }
        Guid kHw = MfReadwriteEnableHardwareTransforms;
        Guid kMgr = MfSinkWriterD3DManager;
        Guid kThr = MfSinkWriterDisableThrottling;
        attrs.SetUINT32(ref kHw, 1);
        attrs.SetUINT32(ref kThr, 1);
        IntPtr mgrPtr = Marshal.GetIUnknownForObject(mgr);
        hr = attrs.SetUnknown(ref kMgr, mgrPtr);
        Marshal.Release(mgrPtr);
        if (hr < 0)
        {
            Release(attrs);
            error = "SetUnknown " + Hex(hr);
            return false;
        }
        IntPtr attrPtr = Marshal.GetIUnknownForObject(attrs);
        hr = MFCreateSinkWriterFromURL(path, IntPtr.Zero, attrPtr, out s.writer);
        Marshal.Release(attrPtr);
        Release(attrs);
        if (hr < 0 || s.writer == null)
        {
            error = "CreateWriter " + Hex(hr);
            return false;
        }
        return true;
    }

    static void FreeHardware(Session s)
    {
        Release(s.writer);
        s.writer = null;
        Release(s.dxgiManager);
        s.dxgiManager = null;
        if (s.d3dContext != IntPtr.Zero)
        {
            Marshal.Release(s.d3dContext);
            s.d3dContext = IntPtr.Zero;
        }
        if (s.d3dDevice != IntPtr.Zero)
        {
            Marshal.Release(s.d3dDevice);
            s.d3dDevice = IntPtr.Zero;
        }
        }
    }

    static bool ConfigureH264(IMFMediaType type, int width, int height, int rateNum, int rateDen, out string error)
    {
        error = null;
        Guid major = MfMediaTypeVideo;
        Guid sub = MfVideoFormatH264;
        Guid kMajor = MfMtMajorType;
        Guid kSub = MfMtSubtype;
        Guid kBit = MfMtAvgBitrate;
        Guid kInterlace = MfMtInterlaceMode;
        Guid kSize = MfMtFrameSize;
        Guid kRate = MfMtFrameRate;
        Guid kPar = MfMtPixelAspect;
        int hr = type.SetGUID(ref kMajor, ref major);
        if (hr < 0) { error = "major " + Hex(hr); return false; }
        hr = type.SetGUID(ref kSub, ref sub);
        if (hr < 0) { error = "sub " + Hex(hr); return false; }
        int bitrate = width * height * 14;
        if (bitrate < 18000000) bitrate = 18000000;
        if (bitrate > 80000000) bitrate = 80000000;
        hr = type.SetUINT32(ref kBit, bitrate);
        if (hr < 0) { error = "bitrate " + Hex(hr); return false; }
        hr = type.SetUINT32(ref kInterlace, 2);
        if (hr < 0) { error = "interlace " + Hex(hr); return false; }
        hr = type.SetUINT64(ref kSize, Pack(width, height));
        if (hr < 0) { error = "size " + Hex(hr); return false; }
        hr = type.SetUINT64(ref kRate, Pack(rateNum, rateDen));
        if (hr < 0) { error = "rate " + Hex(hr); return false; }
        hr = type.SetUINT64(ref kPar, Pack(1, 1));
        return hr >= 0 || Fail(hr, "par", out error);
    }

    static bool ConfigureNv12(IMFMediaType type, int width, int height, int rateNum, int rateDen, out string error)
    {
        error = null;
        Guid major = MfMediaTypeVideo;
        Guid sub = MfVideoFormatNv12;
        Guid kMajor = MfMtMajorType;
        Guid kSub = MfMtSubtype;
        Guid kSize = MfMtFrameSize;
        Guid kRate = MfMtFrameRate;
        Guid kPar = MfMtPixelAspect;
        Guid kStride = MfMtDefaultStride;
        Guid kInterlace = MfMtInterlaceMode;
        int hr = type.SetGUID(ref kMajor, ref major);
        if (hr < 0) { error = "in major " + Hex(hr); return false; }
        hr = type.SetGUID(ref kSub, ref sub);
        if (hr < 0) { error = "in sub " + Hex(hr); return false; }
        hr = type.SetUINT64(ref kSize, Pack(width, height));
        if (hr < 0) { error = "in size " + Hex(hr); return false; }
        hr = type.SetUINT64(ref kRate, Pack(rateNum, rateDen));
        if (hr < 0) { error = "in rate " + Hex(hr); return false; }
        hr = type.SetUINT64(ref kPar, Pack(1, 1));
        if (hr < 0) { error = "in par " + Hex(hr); return false; }
        hr = type.SetUINT32(ref kStride, width);
        if (hr < 0) { error = "stride " + Hex(hr); return false; }
        hr = type.SetUINT32(ref kInterlace, 2);
        return hr >= 0 || Fail(hr, "in interlace", out error);
    }

    static bool ConfigureAac(IMFMediaType type, int sampleRate, out string error)
    {
        error = null;
        Guid major = MfMediaTypeAudio;
        Guid sub = MfAudioFormatAac;
        Guid kMajor = MfMtMajorType;
        Guid kSub = MfMtSubtype;
        Guid kChannels = MfMtAudioChannels;
        Guid kRate = MfMtAudioSamplesPerSecond;
        Guid kBytes = MfMtAudioAvgBytes;
        Guid kBits = MfMtAudioBits;
        Guid kPayload = MfMtAacPayload;
        int hr = type.SetGUID(ref kMajor, ref major);
        if (hr < 0) { error = "aac major " + Hex(hr); return false; }
        hr = type.SetGUID(ref kSub, ref sub);
        if (hr < 0) { error = "aac sub " + Hex(hr); return false; }
        hr = type.SetUINT32(ref kChannels, 2);
        if (hr < 0) { error = "aac ch " + Hex(hr); return false; }
        hr = type.SetUINT32(ref kRate, sampleRate);
        if (hr < 0) { error = "aac rate " + Hex(hr); return false; }
        hr = type.SetUINT32(ref kBytes, 24000);
        if (hr < 0) { error = "aac bytes " + Hex(hr); return false; }
        hr = type.SetUINT32(ref kBits, 16);
        if (hr < 0) { error = "aac bits " + Hex(hr); return false; }
        hr = type.SetUINT32(ref kPayload, 0);
        return hr >= 0 || Fail(hr, "aac payload", out error);
    }

    static bool ConfigurePcm(IMFMediaType type, int sampleRate, out string error)
    {
        error = null;
        Guid major = MfMediaTypeAudio;
        Guid sub = MfAudioFormatPcm;
        Guid kMajor = MfMtMajorType;
        Guid kSub = MfMtSubtype;
        Guid kChannels = MfMtAudioChannels;
        Guid kRate = MfMtAudioSamplesPerSecond;
        Guid kBytes = MfMtAudioAvgBytes;
        Guid kBits = MfMtAudioBits;
        Guid kBlock = MfMtAudioBlockAlign;
        int hr = type.SetGUID(ref kMajor, ref major);
        if (hr < 0) { error = "pcm major " + Hex(hr); return false; }
        hr = type.SetGUID(ref kSub, ref sub);
        if (hr < 0) { error = "pcm sub " + Hex(hr); return false; }
        hr = type.SetUINT32(ref kChannels, 2);
        if (hr < 0) { error = "pcm ch " + Hex(hr); return false; }
        hr = type.SetUINT32(ref kRate, sampleRate);
        if (hr < 0) { error = "pcm rate " + Hex(hr); return false; }
        hr = type.SetUINT32(ref kBits, 16);
        if (hr < 0) { error = "pcm bits " + Hex(hr); return false; }
        hr = type.SetUINT32(ref kBlock, 4);
        if (hr < 0) { error = "pcm align " + Hex(hr); return false; }
        hr = type.SetUINT32(ref kBytes, sampleRate * 4);
        return hr >= 0 || Fail(hr, "pcm bytes", out error);
    }

    static bool Fail(int hr, string stage, out string error)
    {
        error = stage + " " + Hex(hr);
        return false;
    }

    static int WriteFrame(IMFSinkWriter writer, int stream, byte[] nv12, int length, long time, long duration, out string step)
    {
        step = "sample";
        IMFSample sample = null;
        IMFMediaBuffer buffer = null;
        try
        {
            int hr = MFCreateSample(out sample);
            if (hr < 0 || sample == null) return hr < 0 ? hr : -1;
            step = "buffer";
            hr = MFCreateMemoryBuffer(length, out buffer);
            if (hr < 0 || buffer == null) return hr < 0 ? hr : -1;
            step = "lock";
            IntPtr ptr;
            int max, cur;
            hr = buffer.Lock(out ptr, out max, out cur);
            if (hr < 0) return hr;
            Marshal.Copy(nv12, 0, ptr, length);
            step = "unlock";
            hr = buffer.Unlock();
            if (hr < 0) return hr;
            step = "length";
            hr = buffer.SetCurrentLength(length);
            if (hr < 0) return hr;
            step = "add";
            hr = sample.AddBuffer(buffer);
            if (hr < 0) return hr;
            step = "time";
            hr = sample.SetSampleTime(time);
            if (hr < 0) return hr;
            step = "dur";
            hr = sample.SetSampleDuration(duration);
            if (hr < 0) return hr;
            step = "sample-write";
            return writer.WriteSample(stream, sample);
        }
        finally
        {
            Release(buffer);
            Release(sample);
        }
    }

    static long Pack(int high, int low)
    {
        return ((long)high << 32) | (uint)low;
    }

    static string Hex(int hr)
    {
        return "0x" + hr.ToString("X8");
    }

    static void Release(object com)
    {
        if (com == null) return;
        try { Marshal.ReleaseComObject(com); } catch { /* ignore */ }
    }

    static readonly Guid MfMediaTypeVideo = new Guid("73646976-0000-0010-8000-00AA00389B71");
    static readonly Guid MfVideoFormatH264 = new Guid("34363248-0000-0010-8000-00AA00389B71");
    static readonly Guid MfVideoFormatNv12 = new Guid("3231564E-0000-0010-8000-00AA00389B71");
    static readonly Guid MfMtMajorType = new Guid("48eba18e-f8c9-4687-bf11-0a74c9f96a8f");
    static readonly Guid MfMtSubtype = new Guid("f7e34c9a-42e8-4714-b74b-cb29d72c35e5");
    static readonly Guid MfMtAvgBitrate = new Guid("20332624-fb0d-4d9e-bd0d-cbf6786c102e");
    static readonly Guid MfMtInterlaceMode = new Guid("e2724bb8-e676-4806-b4b2-a8d6efb44ccd");
    static readonly Guid MfMtFrameSize = new Guid("1652c33d-d6b2-4012-b834-72030849a37d");
    static readonly Guid MfMtFrameRate = new Guid("c459a2e8-3d2c-4e44-b132-fee5156c7bb0");
    static readonly Guid MfMtPixelAspect = new Guid("c6376a1e-8d0a-4027-be45-6d9a0ad39bb6");
    static readonly Guid MfMtDefaultStride = new Guid("644b4e48-1e02-4516-b0eb-c01ca9d49ac6");
    static readonly Guid MfMediaTypeAudio = new Guid("73647561-0000-0010-8000-00AA00389B71");
    static readonly Guid MfAudioFormatPcm = new Guid("00000001-0000-0010-8000-00AA00389B71");
    static readonly Guid MfAudioFormatAac = new Guid("00001610-0000-0010-8000-00AA00389B71");
    static readonly Guid MfMtAudioChannels = new Guid("37e48bf5-645e-4c5b-89de-ada9e29b696a");
    static readonly Guid MfMtAudioSamplesPerSecond = new Guid("5faeeae7-0290-4c31-9e8a-c534f68d9dba");
    static readonly Guid MfMtAudioAvgBytes = new Guid("1aab75c8-cfef-451c-ab95-ac034b8e1731");
    static readonly Guid MfMtAudioBlockAlign = new Guid("322de230-9eeb-43bd-ab7a-ff412251541d");
    static readonly Guid MfMtAudioBits = new Guid("f2deb57f-40fa-4764-aa33-ed4f2d1ff669");
    static readonly Guid MfMtAacPayload = new Guid("bfbabe79-7434-4d1c-94f0-72a3b9e17188");
    static readonly Guid MfReadwriteEnableHardwareTransforms = new Guid("a634a91c-822b-41b9-a494-4de4643612b0");
    static readonly Guid MfSinkWriterD3DManager = new Guid("ec822da2-e1e9-4b29-a0d8-563c719f5269");
    static readonly Guid MfSinkWriterDisableThrottling = new Guid("08b845d8-2b74-4afe-9d53-be16d2d5ae4f");

    [DllImport("ole32.dll")]
    static extern int CoInitializeEx(IntPtr reserved, uint coinit);

    [DllImport("mfplat.dll", PreserveSig = true)]
    static extern int MFStartup(int version, int flags);

    [DllImport("mfplat.dll", PreserveSig = true)]
    static extern int MFShutdown();

    [DllImport("mfplat.dll", PreserveSig = true)]
    static extern int MFCreateMediaType(out IMFMediaType type);

    [DllImport("mfplat.dll", PreserveSig = true)]
    static extern int MFCreateAttributes(out IMFAttr attributes, uint initialSize);

    [DllImport("mfplat.dll", PreserveSig = true)]
    static extern int MFCreateDXGIDeviceManager(out uint resetToken, out IMFDXGIDeviceManager manager);

    [DllImport("d3d11.dll", PreserveSig = true)]
    static extern int D3D11CreateDevice(
        IntPtr adapter,
        int driverType,
        IntPtr software,
        uint flags,
        IntPtr featureLevels,
        uint featureLevelCount,
        uint sdkVersion,
        out IntPtr device,
        out int featureLevel,
        out IntPtr context);

    [DllImport("mfplat.dll", PreserveSig = true)]
    static extern int MFCreateSample(out IMFSample sample);

    [DllImport("mfplat.dll", PreserveSig = true)]
    static extern int MFCreateMemoryBuffer(int maxLength, out IMFMediaBuffer buffer);

    [DllImport("mfreadwrite.dll", PreserveSig = true)]
    static extern int MFCreateSinkWriterFromURL(
        [MarshalAs(UnmanagedType.LPWStr)] string url,
        IntPtr byteStream,
        IntPtr attributes,
        out IMFSinkWriter writer);

    [ComImport, Guid("2cd2d921-c447-44a7-a13c-4adabfc247e3"), InterfaceType(ComInterfaceType.InterfaceIsIUnknown)]
    interface IMFAttr
    {
        void GetItem(ref Guid key, IntPtr value);
        void GetItemType(ref Guid key, IntPtr type);
        void CompareItem(ref Guid key, IntPtr value, IntPtr result);
        void Compare(IntPtr theirs, int matchType, IntPtr result);
        void GetUINT32(ref Guid key, IntPtr value);
        void GetUINT64(ref Guid key, IntPtr value);
        void GetDouble(ref Guid key, IntPtr value);
        void GetGUID(ref Guid key, IntPtr value);
        void GetStringLength(ref Guid key, IntPtr length);
        void GetString(ref Guid key, IntPtr value, int buf, IntPtr length);
        void GetAllocatedString(ref Guid key, IntPtr value, IntPtr length);
        void GetBlobSize(ref Guid key, IntPtr size);
        void GetBlob(ref Guid key, IntPtr buf, int bufSize, IntPtr size);
        void GetAllocatedBlob(ref Guid key, IntPtr buf, IntPtr size);
        void GetUnknown(ref Guid key, ref Guid iid, IntPtr unk);
        void SetItem(ref Guid key, IntPtr value);
        void DeleteItem(ref Guid key);
        void DeleteAllItems();
        [PreserveSig] int SetUINT32(ref Guid key, int value);
        [PreserveSig] int SetUINT64(ref Guid key, long value);
        void SetDouble(ref Guid key, double value);
        [PreserveSig] int SetGUID(ref Guid key, ref Guid value);
        void SetString(ref Guid key, [MarshalAs(UnmanagedType.LPWStr)] string value);
        void SetBlob(ref Guid key, IntPtr buf, int size);
        [PreserveSig] int SetUnknown(ref Guid key, IntPtr unknown);
    }

    [ComImport, Guid("44ae0fa8-ea31-4109-8d2e-4cae4997c555"), InterfaceType(ComInterfaceType.InterfaceIsIUnknown)]
    interface IMFMediaType
    {
        void GetItem(ref Guid key, IntPtr value);
        void GetItemType(ref Guid key, IntPtr type);
        void CompareItem(ref Guid key, IntPtr value, IntPtr result);
        void Compare(IntPtr theirs, int matchType, IntPtr result);
        void GetUINT32(ref Guid key, IntPtr value);
        void GetUINT64(ref Guid key, IntPtr value);
        void GetDouble(ref Guid key, IntPtr value);
        void GetGUID(ref Guid key, IntPtr value);
        void GetStringLength(ref Guid key, IntPtr length);
        void GetString(ref Guid key, IntPtr value, int buf, IntPtr length);
        void GetAllocatedString(ref Guid key, IntPtr value, IntPtr length);
        void GetBlobSize(ref Guid key, IntPtr size);
        void GetBlob(ref Guid key, IntPtr buf, int bufSize, IntPtr size);
        void GetAllocatedBlob(ref Guid key, IntPtr buf, IntPtr size);
        void GetUnknown(ref Guid key, ref Guid iid, IntPtr unk);
        void SetItem(ref Guid key, IntPtr value);
        void DeleteItem(ref Guid key);
        void DeleteAllItems();
        [PreserveSig] int SetUINT32(ref Guid key, int value);
        [PreserveSig] int SetUINT64(ref Guid key, long value);
        void SetDouble(ref Guid key, double value);
        [PreserveSig] int SetGUID(ref Guid key, ref Guid value);
        void SetString(ref Guid key, [MarshalAs(UnmanagedType.LPWStr)] string value);
        void SetBlob(ref Guid key, IntPtr buf, int size);
        [PreserveSig] int SetUnknown(ref Guid key, IntPtr unknown);
    }

    [ComImport, Guid("c40a00f2-b93a-4d80-ae8c-5a1c634f58e4"), InterfaceType(ComInterfaceType.InterfaceIsIUnknown)]
    interface IMFSample
    {
        void GetItem(ref Guid key, IntPtr value);
        void GetItemType(ref Guid key, IntPtr type);
        void CompareItem(ref Guid key, IntPtr value, IntPtr result);
        void Compare(IntPtr theirs, int matchType, IntPtr result);
        void GetUINT32(ref Guid key, IntPtr value);
        void GetUINT64(ref Guid key, IntPtr value);
        void GetDouble(ref Guid key, IntPtr value);
        void GetGUID(ref Guid key, IntPtr value);
        void GetStringLength(ref Guid key, IntPtr length);
        void GetString(ref Guid key, IntPtr value, int buf, IntPtr length);
        void GetAllocatedString(ref Guid key, IntPtr value, IntPtr length);
        void GetBlobSize(ref Guid key, IntPtr size);
        void GetBlob(ref Guid key, IntPtr buf, int bufSize, IntPtr size);
        void GetAllocatedBlob(ref Guid key, IntPtr buf, IntPtr size);
        void GetUnknown(ref Guid key, ref Guid iid, IntPtr unk);
        void SetItem(ref Guid key, IntPtr value);
        void DeleteItem(ref Guid key);
        void DeleteAllItems();
        void SetUINT32(ref Guid key, int value);
        void SetUINT64(ref Guid key, long value);
        void SetDouble(ref Guid key, double value);
        void SetGUID(ref Guid key, ref Guid value);
        void SetString(ref Guid key, [MarshalAs(UnmanagedType.LPWStr)] string value);
        void SetBlob(ref Guid key, IntPtr buf, int size);
        void SetUnknown(ref Guid key, IntPtr unk);
        void LockStore();
        void UnlockStore();
        void GetCount(IntPtr count);
        void GetItemByIndex(int index, IntPtr key, IntPtr value);
        void CopyAllItems(IntPtr dest);
        void GetSampleFlags(IntPtr flags);
        void SetSampleFlags(int flags);
        void GetSampleTime(IntPtr time);
        [PreserveSig] int SetSampleTime(long hundredNs);
        void GetSampleDuration(IntPtr duration);
        [PreserveSig] int SetSampleDuration(long hundredNs);
        void GetBufferCount(IntPtr count);
        void GetBufferByIndex(int index, IntPtr buffer);
        void ConvertToContiguousBuffer(IntPtr buffer);
        [PreserveSig] int AddBuffer(IMFMediaBuffer buffer);
    }

    [ComImport, Guid("045fa593-8799-42b8-bc8d-8968c6453507"), InterfaceType(ComInterfaceType.InterfaceIsIUnknown)]
    interface IMFMediaBuffer
    {
        [PreserveSig] int Lock(out IntPtr buffer, out int maxLength, out int currentLength);
        [PreserveSig] int Unlock();
        void GetCurrentLength(IntPtr length);
        [PreserveSig] int SetCurrentLength(int length);
        void GetMaxLength(IntPtr length);
    }

    [ComImport, Guid("3137f1cd-fe5e-4805-a5d8-fb477448cb3d"), InterfaceType(ComInterfaceType.InterfaceIsIUnknown)]
    interface IMFSinkWriter
    {
        [PreserveSig] int AddStream(IMFMediaType targetType, out int streamIndex);
        [PreserveSig] int SetInputMediaType(int streamIndex, IMFMediaType inputType, IntPtr parameters);
        [PreserveSig] int BeginWriting();
        [PreserveSig] int WriteSample(int streamIndex, IMFSample sample);
        void SendStreamTick(int streamIndex, long timestamp);
        void PlaceMarker(int streamIndex, IntPtr context);
        void NotifyEndOfSegment(int streamIndex);
        void Flush(int streamIndex);
        [PreserveSig] int Finalize_();
    }

    [ComImport, Guid("eb533d5d-2db6-40f8-97a9-494692014f07"), InterfaceType(ComInterfaceType.InterfaceIsIUnknown)]
    interface IMFDXGIDeviceManager
    {
        void CloseDeviceHandle(IntPtr deviceHandle);
        void GetVideoService(IntPtr deviceHandle, ref Guid riid, out IntPtr service);
        void LockDevice(IntPtr deviceHandle, ref Guid riid, out IntPtr device, int block);
        void OpenDeviceHandle(out IntPtr deviceHandle);
        [PreserveSig] int ResetDevice(IntPtr device, uint resetToken);
        void TestDevice(IntPtr deviceHandle);
        void UnlockDevice(IntPtr deviceHandle, int saveState);
    }

    [ComImport, Guid("9B7E4E00-342C-4106-A19F-4F2704F689F0"), InterfaceType(ComInterfaceType.InterfaceIsIUnknown)]
    interface ID3D11Multithread
    {
        void Enter();
        void Leave();
        [PreserveSig] int SetMultithreadProtected(int enabled);
        int GetMultithreadProtected();
    }
}
