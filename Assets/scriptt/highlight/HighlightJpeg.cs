// SPDX-License-Identifier: MIT
using System;
using System.Collections.Generic;
using System.Runtime.InteropServices;
using System.Runtime.InteropServices.ComTypes;
using System.Threading;
using System.Threading.Tasks;

/// <summary>
/// 后台把一帧压成 JPEG，避免对局线程卡在压图上。
/// 输入是底行在前的 RGBA。
/// </summary>
public static class HighlightJpeg
{
    const int PixelFormat24bppRgb = 0x00021808;

    static readonly Guid JpegClsid = new Guid("557cf401-1a04-11d3-9a73-0000f81ef32e");
    static readonly Guid QualityGuid = new Guid("1d5be4b5-fa4a-452d-9cdd-5db35105e7eb");

    static readonly object queueLock = new object();
    static readonly object gdiWork = new object();
    public static bool SkipGdiLock;
    static readonly Queue<Job> jobs = new Queue<Job>();
    static int queued;
    static int gdiReady;
    [ThreadStatic] static byte[] scratchBgr;
    static IntPtr gdiToken;

    struct Job
    {
        public byte[] rgba;
        public int w;
        public int h;
        public int quality;
        public Action<byte[]> done;
    }

    [StructLayout(LayoutKind.Sequential)]
    struct GdiplusStartupInput
    {
        public int GdiplusVersion;
        public IntPtr DebugEventCallback;
        public int SuppressBackgroundThread;
        public int SuppressExternalCodecs;
    }

    [StructLayout(LayoutKind.Sequential)]
    struct GdiplusStartupOutput
    {
        public IntPtr NotificationHook;
        public IntPtr NotificationUnhook;
    }

    [StructLayout(LayoutKind.Sequential)]
    struct EncoderParameter
    {
        public Guid Guid;
        public uint NumberOfValues;
        public uint Type;
        public IntPtr Value;
    }

    [StructLayout(LayoutKind.Sequential)]
    struct EncoderParameters
    {
        public uint Count;
        public EncoderParameter Parameter;
    }

    [StructLayout(LayoutKind.Sequential)]
    struct GpRect
    {
        public int X;
        public int Y;
        public int Width;
        public int Height;
    }

    [StructLayout(LayoutKind.Sequential)]
    struct BitmapData
    {
        public uint Width;
        public uint Height;
        public int Stride;
        public int PixelFormat;
        public IntPtr Scan0;
        public IntPtr Reserved;
    }

    public static int Queued => queued;

    public static void Submit(byte[] rgba, int width, int height, int quality, Action<byte[]> done)
    {
        if (done == null)
            return;
        if (rgba == null || width < 2 || height < 2)
        {
            done(null);
            return;
        }
        Interlocked.Increment(ref queued);
        EnsureThread();
        lock (queueLock)
        {
            jobs.Enqueue(new Job
            {
                rgba = rgba,
                w = width,
                h = height,
                quality = quality,
                done = done
            });
            Monitor.Pulse(queueLock);
        }
    }

    /// <summary>同步压图，给后台线程和自测用。</summary>
    public static byte[] EncodeRgbaBottomUp(byte[] rgba, int width, int height, int quality)
    {
        if (rgba == null || width < 2 || height < 2 || rgba.Length < width * height * 4)
            return null;
        if (quality < 1)
            quality = 1;
        if (quality > 100)
            quality = 100;
        EnsureGdi();
        int dstStride = (width * 3 + 3) & ~3;
        int bgrBytes = dstStride * height;
        if (scratchBgr == null || scratchBgr.Length < bgrBytes)
            scratchBgr = new byte[bgrBytes];
        byte[] bgr = scratchBgr;
        int srcStride = width * 4;
        for (int y = 0; y < height; y++)
        {
            int src = (height - 1 - y) * srcStride;
            int dst = y * dstStride;
            for (int x = 0; x < width; x++)
            {
                bgr[dst] = rgba[src + 2];
                bgr[dst + 1] = rgba[src + 1];
                bgr[dst + 2] = rgba[src];
                src += 4;
                dst += 3;
            }
        }

        GCHandle pin = GCHandle.Alloc(bgr, GCHandleType.Pinned);
        IntPtr bmp = IntPtr.Zero;
        IStream stream = null;
        IntPtr param = IntPtr.Zero;
        lock (gdiWork)
        try
        {
            int status = GdipCreateBitmapFromScan0(width, height, dstStride, PixelFormat24bppRgb, pin.AddrOfPinnedObject(), out bmp);
            if (status != 0 || bmp == IntPtr.Zero)
                return null;
            DrawWatermark(bmp, width, height);
            if (CreateStreamOnHGlobal(IntPtr.Zero, true, out stream) != 0 || stream == null)
                return null;
            param = BuildQuality(quality);
            Guid clsid = JpegClsid;
            status = GdipSaveImageToStream(bmp, stream, ref clsid, param);
            if (status != 0)
                return null;
            stream.Stat(out System.Runtime.InteropServices.ComTypes.STATSTG stat, 1);
            int size = (int)stat.cbSize;
            if (size < 4)
                return null;
            var jpg = new byte[size];
            stream.Seek(0, 0, IntPtr.Zero);
            stream.Read(jpg, size, IntPtr.Zero);
            if (jpg[0] != 0xFF || jpg[1] != 0xD8)
                return null;
            return jpg;
        }
        finally
        {
            if (param != IntPtr.Zero)
                Marshal.FreeHGlobal(param);
            if (bmp != IntPtr.Zero)
                GdipDisposeImage(bmp);
            if (stream != null)
                Marshal.ReleaseComObject(stream);
            pin.Free();
        }
    }

    /// <summary>把 JPEG 解成 NV12。画面上方对应输出的第一行。</summary>
    public static bool TryJpegToNv12(byte[] jpeg, int width, int height, byte[] nv12)
    {
        if (jpeg == null || jpeg.Length < 4 || nv12 == null || width < 2 || height < 2)
            return false;
        if (nv12.Length < width * height * 3 / 2)
            return false;
        byte[] bgr;
        int stride;
        int srcW;
        int srcH;
        if (!DecodeToBgr(jpeg, out bgr, out stride, out srcW, out srcH))
            return false;
        if (srcW == width && srcH == height)
            BgrToNv12Fast(bgr, stride, nv12, width, height);
        else
            BgrTopDownToNv12(bgr, stride, srcW, srcH, nv12, width, height);
        return true;
    }

    static bool DecodeToBgr(byte[] jpeg, out byte[] bgr, out int stride, out int srcW, out int srcH)
    {
        bgr = null;
        stride = 0;
        srcW = 0;
        srcH = 0;
        EnsureGdi();
        IStream stream = null;
        IntPtr bmp = IntPtr.Zero;
        bool bitsLocked = false;
        var data = new BitmapData();
        bool takeLock = !SkipGdiLock;
        if (takeLock)
            Monitor.Enter(gdiWork);
        try
        {
            try
            {
                if (CreateStreamOnHGlobal(IntPtr.Zero, true, out stream) != 0 || stream == null)
                    return false;
                stream.Write(jpeg, jpeg.Length, IntPtr.Zero);
                stream.Seek(0, 0, IntPtr.Zero);
                int status = GdipCreateBitmapFromStream(stream, out bmp);
                if (status != 0 || bmp == IntPtr.Zero)
                    return false;
                uint iw;
                uint ih;
                GdipGetImageWidth(bmp, out iw);
                GdipGetImageHeight(bmp, out ih);
                if (iw < 2 || ih < 2)
                    return false;
                var rect = new GpRect { Width = (int)iw, Height = (int)ih };
                status = GdipBitmapLockBits(bmp, ref rect, 1, PixelFormat24bppRgb, out data);
                if (status != 0 || data.Scan0 == IntPtr.Zero)
                    return false;
                bitsLocked = true;
                srcW = (int)iw;
                srcH = (int)ih;
                stride = data.Stride;
                int abs = stride < 0 ? -stride : stride;
                bgr = new byte[abs * srcH];
                IntPtr start = stride >= 0
                    ? data.Scan0
                    : new IntPtr(data.Scan0.ToInt64() + (long)(srcH - 1) * stride);
                Marshal.Copy(start, bgr, 0, bgr.Length);
                if (stride < 0)
                    stride = abs;
                return true;
            }
            finally
            {
                if (bitsLocked)
                    GdipBitmapUnlockBits(bmp, ref data);
                if (bmp != IntPtr.Zero)
                    GdipDisposeImage(bmp);
                if (stream != null)
                    Marshal.ReleaseComObject(stream);
            }
        }
        finally
        {
            if (takeLock)
                Monitor.Exit(gdiWork);
        }
    }

    static void BgrToNv12Fast(byte[] bgr, int stride, byte[] nv, int w, int h)
    {
        int uvBase = w * h;
        Parallel.For(0, h / 2, row =>
        {
            int y = row * 2;
            int row0 = y * stride;
            int row1 = row0 + stride;
            int dst0 = y * w;
            int dst1 = dst0 + w;
            int dstu = uvBase + row * w;
            for (int x = 0; x < w; x += 2)
            {
                int p00 = row0 + x * 3;
                int p01 = p00 + 3;
                int p10 = row1 + x * 3;
                int p11 = p10 + 3;
                int b00 = bgr[p00];
                int g00 = bgr[p00 + 1];
                int r00 = bgr[p00 + 2];
                int b01 = bgr[p01];
                int g01 = bgr[p01 + 1];
                int r01 = bgr[p01 + 2];
                int b10 = bgr[p10];
                int g10 = bgr[p10 + 1];
                int r10 = bgr[p10 + 2];
                int b11 = bgr[p11];
                int g11 = bgr[p11 + 1];
                int r11 = bgr[p11 + 2];
                nv[dst0 + x] = (byte)(((66 * r00 + 129 * g00 + 25 * b00 + 128) >> 8) + 16);
                nv[dst0 + x + 1] = (byte)(((66 * r01 + 129 * g01 + 25 * b01 + 128) >> 8) + 16);
                nv[dst1 + x] = (byte)(((66 * r10 + 129 * g10 + 25 * b10 + 128) >> 8) + 16);
                nv[dst1 + x + 1] = (byte)(((66 * r11 + 129 * g11 + 25 * b11 + 128) >> 8) + 16);
                int u = (((-38 * r00 - 74 * g00 + 112 * b00 + 128) >> 8) + 128)
                    + (((-38 * r01 - 74 * g01 + 112 * b01 + 128) >> 8) + 128)
                    + (((-38 * r10 - 74 * g10 + 112 * b10 + 128) >> 8) + 128)
                    + (((-38 * r11 - 74 * g11 + 112 * b11 + 128) >> 8) + 128);
                int v = (((112 * r00 - 94 * g00 - 18 * b00 + 128) >> 8) + 128)
                    + (((112 * r01 - 94 * g01 - 18 * b01 + 128) >> 8) + 128)
                    + (((112 * r10 - 94 * g10 - 18 * b10 + 128) >> 8) + 128)
                    + (((112 * r11 - 94 * g11 - 18 * b11 + 128) >> 8) + 128);
                nv[dstu + x] = (byte)(u / 4);
                nv[dstu + x + 1] = (byte)(v / 4);
            }
        });
    }

    static void BgrTopDownToNv12(byte[] bgr, int stride, int srcW, int srcH, byte[] nv, int w, int h)
    {
        int uv = w * h;
        bool same = srcW == w && srcH == h;
        for (int y = 0; y < h; y++)
        {
            int sy = same ? y : y * srcH / h;
            int row = sy * stride;
            int dst = y * w;
            for (int x = 0; x < w; x++)
            {
                int sx = same ? x : x * srcW / w;
                int p = row + sx * 3;
                int b = bgr[p];
                int g = bgr[p + 1];
                int r = bgr[p + 2];
                int Y = ((66 * r + 129 * g + 25 * b + 128) >> 8) + 16;
                if ((uint)Y > 255)
                    Y = Y < 0 ? 0 : 255;
                nv[dst + x] = (byte)Y;
            }
        }
        for (int y = 0; y < h; y += 2)
        {
            int sy0 = same ? y : y * srcH / h;
            int sy1 = same ? y + 1 : (y + 1) * srcH / h;
            if (sy1 >= srcH)
                sy1 = srcH - 1;
            int row0 = sy0 * stride;
            int row1 = sy1 * stride;
            int dst = uv + (y / 2) * w;
            for (int x = 0; x < w; x += 2)
            {
                int sx0 = same ? x : x * srcW / w;
                int sx1 = same ? x + 1 : (x + 1) * srcW / w;
                if (sx1 >= srcW)
                    sx1 = srcW - 1;
                int u = 0;
                int v = 0;
                SampleUv(bgr, row0 + sx0 * 3, ref u, ref v);
                SampleUv(bgr, row0 + sx1 * 3, ref u, ref v);
                SampleUv(bgr, row1 + sx0 * 3, ref u, ref v);
                SampleUv(bgr, row1 + sx1 * 3, ref u, ref v);
                u /= 4;
                v /= 4;
                if ((uint)u > 255)
                    u = u < 0 ? 0 : 255;
                if ((uint)v > 255)
                    v = v < 0 ? 0 : 255;
                nv[dst + x] = (byte)u;
                nv[dst + x + 1] = (byte)v;
            }
        }
    }

    static void SampleUv(byte[] bgr, int p, ref int u, ref int v)
    {
        int b = bgr[p];
        int g = bgr[p + 1];
        int r = bgr[p + 2];
        u += ((-38 * r - 74 * g + 112 * b + 128) >> 8) + 128;
        v += ((112 * r - 94 * g - 18 * b + 128) >> 8) + 128;
    }

    static void EnsureThread()
    {
        if (gdiReady == 2)
            return;
        lock (queueLock)
        {
            if (gdiReady != 0)
                return;
            gdiReady = 1;
            var thread = new Thread(ThreadMain);
            thread.IsBackground = true;
            thread.Name = "HighlightJpeg";
            thread.Start();
        }
    }

    static void ThreadMain()
    {
        CoInitializeEx(IntPtr.Zero, 0);
        EnsureGdi();
        gdiReady = 2;
        while (true)
        {
            Job job;
            lock (queueLock)
            {
                while (jobs.Count == 0)
                    Monitor.Wait(queueLock);
                job = jobs.Dequeue();
            }
            byte[] jpg = null;
            try
            {
                jpg = EncodeRgbaBottomUp(job.rgba, job.w, job.h, job.quality);
            }
            catch (Exception)
            {
                jpg = null;
            }
            Interlocked.Decrement(ref queued);
            try
            {
                job.done(jpg);
            }
            catch (Exception)
            {
            }
        }
    }

    const string WatermarkText = "Boom Cube";

    /// <summary>视频底部：半透明绿色小字。</summary>
    static void DrawWatermark(IntPtr bmp, int width, int height)
    {
        IntPtr graphics = IntPtr.Zero;
        IntPtr family = IntPtr.Zero;
        IntPtr font = IntPtr.Zero;
        IntPtr brush = IntPtr.Zero;
        IntPtr format = IntPtr.Zero;
        bool genericFamily = false;
        try
        {
            if (GdipGetImageGraphicsContext(bmp, out graphics) != 0 || graphics == IntPtr.Zero)
                return;
            GdipSetTextRenderingHint(graphics, 4);
            if (GdipCreateFontFamilyFromName("Segoe UI", IntPtr.Zero, out family) != 0 || family == IntPtr.Zero)
            {
                if (GdipGetGenericFontFamilySansSerif(out family) != 0 || family == IntPtr.Zero)
                    return;
                genericFamily = true;
            }
            float size = height * 0.022f;
            if (size < 13f)
                size = 13f;
            if (size > 28f)
                size = 28f;
            if (GdipCreateFont(family, size, 0, 2, out font) != 0 || font == IntPtr.Zero)
                return;
            int green = (150 << 24) | (70 << 16) | (220 << 8) | 110;
            if (GdipCreateSolidFill(green, out brush) != 0 || brush == IntPtr.Zero)
                return;
            if (GdipCreateStringFormat(0, 0, out format) != 0 || format == IntPtr.Zero)
                return;
            GdipSetStringFormatAlign(format, 1);
            GdipSetStringFormatLineAlign(format, 2);
            float band = size * 2.4f;
            var layout = new RectF
            {
                X = width * 0.04f,
                Y = height - band - size * 0.35f,
                Width = width * 0.92f,
                Height = band
            };
            GdipDrawString(graphics, WatermarkText, WatermarkText.Length, font, ref layout, format, brush);
        }
        catch (Exception)
        {
        }
        finally
        {
            if (format != IntPtr.Zero)
                GdipDeleteStringFormat(format);
            if (brush != IntPtr.Zero)
                GdipDeleteBrush(brush);
            if (font != IntPtr.Zero)
                GdipDeleteFont(font);
            if (family != IntPtr.Zero && !genericFamily)
                GdipDeleteFontFamily(family);
            if (graphics != IntPtr.Zero)
                GdipDeleteGraphics(graphics);
        }
    }

    static void EnsureGdi()
    {
        if (gdiToken != IntPtr.Zero)
            return;
        var input = new GdiplusStartupInput { GdiplusVersion = 1 };
        GdiplusStartupOutput output;
        int status = GdiplusStartup(out gdiToken, ref input, out output);
        if (status != 0)
            gdiToken = IntPtr.Zero;
    }

    static IntPtr BuildQuality(int quality)
    {
        int bytes = Marshal.SizeOf(typeof(EncoderParameters));
        IntPtr block = Marshal.AllocHGlobal(bytes + 4);
        IntPtr value = new IntPtr(block.ToInt64() + bytes);
        Marshal.WriteInt32(value, quality);
        var ep = new EncoderParameters
        {
            Count = 1,
            Parameter = new EncoderParameter
            {
                Guid = QualityGuid,
                NumberOfValues = 1,
                Type = 4,
                Value = value
            }
        };
        Marshal.StructureToPtr(ep, block, false);
        return block;
    }

    [StructLayout(LayoutKind.Sequential)]
    struct RectF
    {
        public float X;
        public float Y;
        public float Width;
        public float Height;
    }

    [DllImport("ole32.dll")]
    static extern int CoInitializeEx(IntPtr reserved, uint coinit);

    [DllImport("ole32.dll")]
    static extern int CreateStreamOnHGlobal(IntPtr hGlobal, bool deleteOnRelease, out IStream stream);

    [DllImport("gdiplus.dll")]
    static extern int GdiplusStartup(out IntPtr token, ref GdiplusStartupInput input, out GdiplusStartupOutput output);

    [DllImport("gdiplus.dll")]
    static extern int GdipCreateBitmapFromScan0(int width, int height, int stride, int format, IntPtr scan0, out IntPtr bitmap);

    [DllImport("gdiplus.dll")]
    static extern int GdipSaveImageToStream(IntPtr image, IStream stream, ref Guid clsid, IntPtr encoderParams);

    [DllImport("gdiplus.dll")]
    static extern int GdipDisposeImage(IntPtr image);

    [DllImport("gdiplus.dll")]
    static extern int GdipCreateBitmapFromStream(IStream stream, out IntPtr bitmap);

    [DllImport("gdiplus.dll")]
    static extern int GdipGetImageWidth(IntPtr image, out uint width);

    [DllImport("gdiplus.dll")]
    static extern int GdipGetImageHeight(IntPtr image, out uint height);

    [DllImport("gdiplus.dll")]
    static extern int GdipBitmapLockBits(IntPtr bitmap, ref GpRect rect, uint flags, int format, out BitmapData data);

    [DllImport("gdiplus.dll")]
    static extern int GdipBitmapUnlockBits(IntPtr bitmap, ref BitmapData data);

    [DllImport("gdiplus.dll")]
    static extern int GdipGetImageGraphicsContext(IntPtr image, out IntPtr graphics);

    [DllImport("gdiplus.dll")]
    static extern int GdipDeleteGraphics(IntPtr graphics);

    [DllImport("gdiplus.dll")]
    static extern int GdipSetTextRenderingHint(IntPtr graphics, int mode);

    [DllImport("gdiplus.dll", CharSet = CharSet.Unicode)]
    static extern int GdipCreateFontFamilyFromName(string name, IntPtr fontCollection, out IntPtr fontFamily);

    [DllImport("gdiplus.dll")]
    static extern int GdipGetGenericFontFamilySansSerif(out IntPtr fontFamily);

    [DllImport("gdiplus.dll")]
    static extern int GdipDeleteFontFamily(IntPtr fontFamily);

    [DllImport("gdiplus.dll")]
    static extern int GdipCreateFont(IntPtr fontFamily, float emSize, int style, int unit, out IntPtr font);

    [DllImport("gdiplus.dll")]
    static extern int GdipDeleteFont(IntPtr font);

    [DllImport("gdiplus.dll")]
    static extern int GdipCreateSolidFill(int color, out IntPtr brush);

    [DllImport("gdiplus.dll")]
    static extern int GdipDeleteBrush(IntPtr brush);

    [DllImport("gdiplus.dll")]
    static extern int GdipCreateStringFormat(int attributes, int language, out IntPtr format);

    [DllImport("gdiplus.dll")]
    static extern int GdipDeleteStringFormat(IntPtr format);

    [DllImport("gdiplus.dll")]
    static extern int GdipSetStringFormatAlign(IntPtr format, int align);

    [DllImport("gdiplus.dll")]
    static extern int GdipSetStringFormatLineAlign(IntPtr format, int align);

    [DllImport("gdiplus.dll", CharSet = CharSet.Unicode)]
    static extern int GdipDrawString(IntPtr graphics, string text, int length, IntPtr font, ref RectF layoutRect, IntPtr stringFormat, IntPtr brush);
}
