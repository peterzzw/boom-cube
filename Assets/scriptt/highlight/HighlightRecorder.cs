// SPDX-License-Identifier: MIT
using System;
using System.Collections;
using System.Collections.Concurrent;
using System.Collections.Generic;
using System.IO;
using System.Threading;
using UnityEngine;
using UnityEngine.Rendering;

/// <summary>
/// 本地高光：从方块落地开始录，到这一轮不再有新的消除，或到对局结束。
/// 移动方块时不抓帧。高光段里的每一帧先存下来，点「生成」才合并成视频。
/// 这一轮结束后再多录 2 秒。
/// 低于最低分不生成。退出或重开只丢掉正在录的内容。
/// </summary>
public class HighlightRecorder : MonoBehaviour
{
    public const int MinRoundScore = 20;
    public const float RingSeconds = 90f;
    public const float PadSeconds = 2f;
    public const int Fps = 12;

    const string PrefKey = "highlight.record";
    const int JpegQuality = 95;
    const int MaxFrames = 1800;

    static int capW;
    static int capH;

    public static int Width => capW > 0 ? capW : Screen.width & ~1;
    public static int Height => capH > 0 ? capH : Screen.height & ~1;

    public static bool WillOffer { get; private set; }
    public static bool ClipReady { get; private set; }
    public static bool Generating { get; private set; }
    static volatile int generatePermille;
    public static float GenerateProgress => generatePermille / 1000f;
    public static HighlightClip Clip { get; private set; }

    public static bool HasVideo
    {
        get { return Clip != null && !string.IsNullOrEmpty(Clip.videoPath) && File.Exists(Clip.videoPath); }
    }

    public static int OfferFrameCount
    {
        get { return offerShots == null ? 0 : offerShots.Count; }
    }

    public static bool TryOfferFrame(int index, out byte[] jpg, out float time)
    {
        jpg = null;
        time = 0f;
        if (offerShots == null || index < 0 || index >= offerShots.Count)
            return false;
        jpg = offerShots[index].jpg;
        time = offerShots[index].t;
        return jpg != null && jpg.Length > 0;
    }

    /// <summary>和预览同一套间隔，生成出来的视频长度跟预览一致。</summary>
    public static float OfferFrameHold(int index)
    {
        int count = OfferFrameCount;
        if (count <= 0 || index < 0 || index >= count)
            return 0.033f;
        if (index + 1 < count)
        {
            float d = offerShots[index + 1].t - offerShots[index].t;
            if (d < 0.012f)
                d = 0.012f;
            if (d > 0.2f)
                d = 0.2f;
            return d;
        }
        return 0.033f;
    }

    public static bool RecordingEnabled
    {
        get { return PlayerPrefs.GetInt(PrefKey, 1) == 1; }
        set
        {
            PlayerPrefs.SetInt(PrefKey, value ? 1 : 0);
            PlayerPrefs.Save();
            if (!value)
                CancelLiveIfNotOffering();
        }
    }

    struct Shot
    {
        public float t;
        public byte[] jpg;
        public long audio;
    }

    struct EncodedShot
    {
        public Take take;
        public float t;
        public long audio;
        public byte[] jpg;
    }

    sealed class Round
    {
        public float start;
        public float end;
        public float hit;
        public int score;
        public int bestHit;
        public bool open;
    }

    sealed class Take
    {
        public Round round;
        public readonly List<Shot> shots = new List<Shot>(128);
        public int inflight;
        public float tailUntil;
        public bool closing;
        public bool hold;
        public bool promoted;
        public volatile bool abandoned;
        public int width;
        public int height;
    }

    static HighlightRecorder inst;
    static bool liveRecording;
    static bool track;
    static bool sizeLocked;
    static bool loggedReadback;
    static int offerEpoch;
    static Take liveTake;
    static Take bestTake;
    static byte[] bestPcm;
    static List<Shot> offerShots;
    static byte[] offerPcm;
    static int bestLevel;
    static int bestSection = -1;
    static readonly List<Take> closingTakes = new List<Take>(4);
    static readonly ConcurrentQueue<EncodedShot> encoded = new ConcurrentQueue<EncodedShot>();

    const int BufferCount = 3;

    RenderTexture fullRt;
    RenderTexture flipRt;
    RenderTexture[] buffers;
    bool[] bufferBusy;
    Texture2D readTex;
    Coroutine captureLoop;
    float nextShot;
    readonly Take[] grabScratch = new Take[4];
    readonly Stack<GrabBatch> grabBatches = new Stack<GrabBatch>(8);
    readonly Stack<byte[]> rgbaPool = new Stack<byte[]>(8);
    readonly object poolLock = new object();

    [Serializable]
    class Meta
    {
        public int levelId;
        public int sectionId;
        public string videoLocalPath;
        public string thumbnailPath;
        public int roundScore;
        public float segmentStartTime;
        public float segmentEndTime;
        public string createTime;
    }

    public static void Begin()
    {
        AbandonOpen();
        track = false;
        liveRecording = false;
        sizeLocked = false;
        if (!RecordingEnabled)
            return;
        LockSize();
        HighlightAudioTap.Arm();
        var host = Host();
        host.ReleaseCaptureTargets();
        track = true;
        liveRecording = true;
        host.nextShot = 0f;
        if (host.captureLoop == null)
            host.captureLoop = host.StartCoroutine(host.CaptureLoop());
    }

    /// <summary>新下落块出现。这一轮如果还开着，说明消除已经结束。</summary>
    public static void OnNewPiece()
    {
        OnRoundQuiet();
    }

    /// <summary>方块已经落到盘面上。高光从这里开始。</summary>
    public static void OnPieceLanded()
    {
        if (!track)
            return;
        if (liveTake != null && !liveTake.closing)
            return;
        float now = Time.unscaledTime;
        if (liveTake != null)
            closingTakes.Add(liveTake);
        liveTake = new Take
        {
            round = new Round
            {
                start = now,
                end = now,
                hit = now,
                open = true
            }
        };
    }

    /// <summary>这一轮不会再有新的消除。</summary>
    public static void OnRoundQuiet()
    {
        if (!track || liveTake == null || liveTake.closing)
            return;
        BeginClose(liveTake, Time.unscaledTime, true);
    }

    public static void NoteScore(int add)
    {
        if (!track || add <= 0 || liveTake == null)
            return;
        Round round = liveTake.round;
        round.score += add;
        float now = Time.unscaledTime;
        if (now > round.end)
            round.end = now;
        if (add >= round.bestHit)
        {
            round.bestHit = add;
            round.hit = now;
        }
        if (liveTake.closing && now + PadSeconds > liveTake.tailUntil)
            liveTake.tailUntil = now + PadSeconds;
    }

    public static void Finish()
    {
        if (!track)
            return;
        track = false;
        float now = Time.unscaledTime;
        if (liveTake != null && !liveTake.closing)
            BeginClose(liveTake, now, true);
        if (!AnyWorth())
        {
            DropLive();
            return;
        }
        WillOffer = true;
        ClipReady = false;
        Clip = null;
        int epoch = ++offerEpoch;
        Host().StartCoroutine(Host().SealAfter(epoch));
    }

    /// <summary>退出或重开：不生成高光。</summary>
    public static void Abort()
    {
        offerEpoch++;
        DropLive();
        WillOffer = false;
        ClipReady = false;
        Clip = null;
        ClearOfferFrames();
        DeleteOfferFiles();
        HighlightOfferUi.ForceClose();
    }

    public static void DiscardOffer()
    {
        offerEpoch++;
        WillOffer = false;
        ClipReady = false;
        Clip = null;
        ClearOfferFrames();
        DeleteOfferFiles();
    }

    static void CancelLiveIfNotOffering()
    {
        if (WillOffer)
            return;
        DropLive();
    }

    static void DropLive()
    {
        track = false;
        liveRecording = false;
        AbandonOpen();
        if (bestTake != null)
        {
            bestTake.abandoned = true;
            bestTake.shots.Clear();
            bestTake = null;
            bestPcm = null;
        }
        ClearOfferFrames();
    }

    static void ClearOfferFrames()
    {
        Generating = false;
        SetGenerateProgress(0f);
        if (offerShots != null)
            offerShots.Clear();
        offerShots = null;
        offerPcm = null;
    }

    static void AbandonOpen()
    {
        if (liveTake != null)
        {
            liveTake.abandoned = true;
            liveTake.shots.Clear();
            liveTake = null;
        }
        for (int i = 0; i < closingTakes.Count; i++)
        {
            closingTakes[i].abandoned = true;
            closingTakes[i].shots.Clear();
        }
        closingTakes.Clear();
    }

    static void BeginClose(Take take, float now, bool hold)
    {
        if (take.round.end < now)
            take.round.end = now;
        take.round.open = false;
        take.closing = true;
        take.hold = true;
        float tail = now + PadSeconds;
        if (tail > take.tailUntil)
            take.tailUntil = tail;
    }

    static bool AnyWorth()
    {
        if (Worth(bestTake) || Worth(liveTake))
            return true;
        for (int i = 0; i < closingTakes.Count; i++)
        {
            if (Worth(closingTakes[i]))
                return true;
        }
        return false;
    }

    static bool Worth(Take take)
    {
        return take != null && !take.abandoned && take.round != null && take.round.score >= MinRoundScore;
    }

    static HighlightRecorder Host()
    {
        if (inst != null)
            return inst;
        var go = new GameObject(nameof(HighlightRecorder));
        DontDestroyOnLoad(go);
        inst = go.AddComponent<HighlightRecorder>();
        return inst;
    }

    void OnApplicationQuit()
    {
        Abort();
    }

    void OnDestroy()
    {
        if (inst == this)
            inst = null;
        ReleaseCaptureTargets();
    }

    IEnumerator CaptureLoop()
    {
        var eof = new WaitForEndOfFrame();
        while (true)
        {
            DrainEncoded();
            PromoteReady();
            if (!ShouldGrab(Time.unscaledTime))
            {
                yield return null;
                continue;
            }
            yield return eof;
            if (!ShouldGrab(Time.unscaledTime))
                continue;
            Grab(Time.unscaledTime);
        }
    }

    bool ShouldGrab(float now)
    {
        if (!liveRecording)
            return false;
        if (AcceptsFrame(liveTake, now))
            return true;
        for (int i = 0; i < closingTakes.Count; i++)
        {
            if (AcceptsFrame(closingTakes[i], now))
                return true;
        }
        return false;
    }

    static bool AcceptsFrame(Take take, float now)
    {
        if (take == null || take.abandoned)
            return false;
        if (take.shots.Count + take.inflight >= MaxFrames)
            return false;
        if (!take.closing)
            return true;
        return take.hold && now <= take.tailUntil;
    }

    int CollectTargets(float now)
    {
        int n = 0;
        if (AcceptsFrame(liveTake, now))
            grabScratch[n++] = liveTake;
        for (int i = 0; i < closingTakes.Count && n < grabScratch.Length; i++)
        {
            Take take = closingTakes[i];
            if (take == liveTake)
                continue;
            if (AcceptsFrame(take, now))
                grabScratch[n++] = take;
        }
        return n;
    }

    void DrainEncoded()
    {
        EncodedShot item;
        while (encoded.TryDequeue(out item))
        {
            if (item.take == null || item.take.abandoned || item.jpg == null)
                continue;
            item.take.shots.Add(new Shot { t = item.t, jpg = item.jpg, audio = item.audio });
        }
    }

    void PromoteReady()
    {
        float now = Time.unscaledTime;
        for (int i = closingTakes.Count - 1; i >= 0; i--)
        {
            Take take = closingTakes[i];
            if (!ReadyToKeep(take, now))
                continue;
            closingTakes.RemoveAt(i);
            KeepIfBetter(take);
        }
        if (liveTake != null && ReadyToKeep(liveTake, now))
        {
            Take take = liveTake;
            liveTake = null;
            KeepIfBetter(take);
        }
    }

    static bool ReadyToKeep(Take take, float now)
    {
        if (take == null || take.promoted || take.abandoned || !take.closing)
            return false;
        if (now < take.tailUntil)
            return false;
        return Interlocked.CompareExchange(ref take.inflight, 0, 0) == 0;
    }

    static void KeepIfBetter(Take take)
    {
        if (take == null || take.promoted)
            return;
        take.promoted = true;
        if (take.abandoned || take.round == null || take.round.score < MinRoundScore || take.shots.Count == 0)
        {
            take.shots.Clear();
            return;
        }
        take.shots.Sort((a, b) => a.t.CompareTo(b.t));
        byte[] pcm = AudioOf(take.shots);
        if (bestTake != null)
        {
            bool worse = take.round.score < bestTake.round.score
                || (take.round.score == bestTake.round.score && take.round.end < bestTake.round.end);
            if (worse)
            {
                take.shots.Clear();
                return;
            }
            bestTake.abandoned = true;
            bestTake.shots.Clear();
        }
        bestTake = take;
        bestPcm = pcm;
        bestLevel = StatusContant.levelIndex;
        bestSection = RoguelikeMap.ActiveEncounter ? RoguelikeMap.PendingId : -1;
    }

    static byte[] AudioOf(List<Shot> shots)
    {
        var cursors = new List<long>(shots.Count);
        for (int i = 0; i < shots.Count; i++)
            cursors.Add(shots[i].audio);
        float tail = 1f / 60f;
        if (shots.Count >= 2)
        {
            tail = shots[shots.Count - 1].t - shots[shots.Count - 2].t;
            if (tail < 1f / 120f)
                tail = 1f / 120f;
            if (tail > 0.05f)
                tail = 0.05f;
        }
        int extra = Mathf.Max(1, Mathf.RoundToInt(HighlightAudioTap.SampleRate * tail));
        return SliceAudio(cursors, extra);
    }

    static void LockSize()
    {
        int w = Screen.width & ~1;
        int h = Screen.height & ~1;
        if (w < 16) w = 1280;
        if (h < 16) h = 720;
        capW = w;
        capH = h;
    }

    void ReleaseCaptureTargets()
    {
        if (fullRt != null)
        {
            fullRt.Release();
            fullRt = null;
        }
        flipRt = null;
        if (buffers != null)
        {
            for (int i = 0; i < buffers.Length; i++)
            {
                if (buffers[i] != null)
                    buffers[i].Release();
            }
            buffers = null;
            bufferBusy = null;
        }
        if (readTex != null)
        {
            Destroy(readTex);
            readTex = null;
        }
    }

    void AdoptScreenSize()
    {
        if (sizeLocked && capW >= 16 && capH >= 16)
            return;
        int w = Screen.width & ~1;
        int h = Screen.height & ~1;
        if (w < 16 || h < 16)
            return;
        if (w != capW || h != capH)
            ReleaseCaptureTargets();
        capW = w;
        capH = h;
        sizeLocked = true;
    }

    void Grab(float now)
    {
        if (HighlightJpeg.Queued >= 3)
            return;
        int targets = CollectTargets(now);
        if (targets <= 0)
            return;
        if (!HighlightAudioTap.IsReady)
            HighlightAudioTap.Arm();
        AdoptScreenSize();
        int sw = Screen.width;
        int sh = Screen.height;
        int w = capW;
        int h = capH;
        if (sw < 16 || sh < 16 || w < 16 || h < 16)
            return;
        if (fullRt == null || fullRt.width != sw || fullRt.height != sh)
        {
            if (fullRt != null)
                fullRt.Release();
            fullRt = new RenderTexture(sw, sh, 0, RenderTextureFormat.ARGB32);
            fullRt.Create();
        }
        int slot = AcquireBuffer(w, h);
        if (slot < 0)
            return;
        flipRt = buffers[slot];
        var batch = RentBatch();
        batch.count = targets;
        batch.t = now;
        batch.audio = HighlightAudioTap.Cursor;
        batch.w = w;
        batch.h = h;
        batch.slot = slot;
        for (int i = 0; i < targets; i++)
        {
            Take take = grabScratch[i];
            take.width = w;
            take.height = h;
            batch.takes[i] = take;
            Interlocked.Increment(ref take.inflight);
        }
        try
        {
            ScreenCapture.CaptureScreenshotIntoRenderTexture(fullRt);
            Graphics.Blit(fullRt, flipRt, new Vector2(1f, -1f), new Vector2(0f, 1f));
            if (SystemInfo.supportsAsyncGPUReadback)
            {
                AsyncGPUReadback.Request(flipRt, 0, TextureFormat.RGBA32, req => OnReadback(batch, req));
            }
            else
            {
                byte[] rgba = ReadRgba(w, h);
                ReleaseBuffer(slot);
                SubmitJpeg(batch, rgba);
            }
        }
        catch (Exception ex)
        {
            ReleaseBuffer(slot);
            FailBatch(batch);
            Debug.LogWarning("[Highlight] capture " + ex.Message);
        }
    }

    int AcquireBuffer(int w, int h)
    {
        if (buffers == null || buffers.Length != BufferCount)
        {
            buffers = new RenderTexture[BufferCount];
            bufferBusy = new bool[BufferCount];
        }
        for (int i = 0; i < BufferCount; i++)
        {
            if (bufferBusy[i])
                continue;
            RenderTexture rt = buffers[i];
            if (rt == null || rt.width != w || rt.height != h)
            {
                if (rt != null)
                    rt.Release();
                rt = new RenderTexture(w, h, 0, RenderTextureFormat.ARGB32);
                rt.Create();
                buffers[i] = rt;
            }
            bufferBusy[i] = true;
            return i;
        }
        return -1;
    }

    void ReleaseBuffer(int slot)
    {
        if (bufferBusy == null || slot < 0 || slot >= bufferBusy.Length)
            return;
        bufferBusy[slot] = false;
    }

    void OnReadback(GrabBatch batch, AsyncGPUReadbackRequest req)
    {
        ReleaseBuffer(batch.slot);
        if (req.hasError)
        {
            if (!loggedReadback)
            {
                loggedReadback = true;
                Debug.LogWarning("[Highlight] readback failed");
            }
            FailBatch(batch);
            return;
        }
        var raw = req.GetData<byte>();
        int need = batch.w * batch.h * 4;
        if (raw.Length < need)
        {
            FailBatch(batch);
            return;
        }
        byte[] rgba = RentRgba(need);
        Unity.Collections.NativeArray<byte>.Copy(raw, rgba, need);
        batch.rgba = rgba;
        SubmitJpeg(batch, rgba);
    }

    byte[] ReadRgba(int w, int h)
    {
        RenderTexture prev = RenderTexture.active;
        RenderTexture.active = flipRt;
        if (readTex == null || readTex.width != w || readTex.height != h)
        {
            if (readTex != null)
                Destroy(readTex);
            readTex = new Texture2D(w, h, TextureFormat.RGBA32, false);
        }
        readTex.ReadPixels(new Rect(0f, 0f, w, h), 0, 0);
        readTex.Apply(false);
        RenderTexture.active = prev;
        byte[] raw = readTex.GetRawTextureData();
        if (raw == null || raw.Length == 0)
            return null;
        byte[] copy = RentRgba(raw.Length);
        Buffer.BlockCopy(raw, 0, copy, 0, raw.Length);
        return copy;
    }

    void SubmitJpeg(GrabBatch batch, byte[] rgba)
    {
        if (rgba == null)
        {
            FailBatch(batch);
            return;
        }
        batch.rgba = rgba;
        HighlightJpeg.Submit(rgba, batch.w, batch.h, JpegQuality, jpg =>
        {
            for (int i = 0; i < batch.count; i++)
            {
                Take take = batch.takes[i];
                if (take != null)
                    Interlocked.Decrement(ref take.inflight);
                if (jpg == null || take == null || take.abandoned)
                    continue;
                encoded.Enqueue(new EncodedShot { take = take, t = batch.t, audio = batch.audio, jpg = jpg });
            }
            ReturnRgba(rgba);
            ReturnBatch(batch);
        });
    }

    void FailBatch(GrabBatch batch)
    {
        for (int i = 0; i < batch.count; i++)
        {
            Take take = batch.takes[i];
            if (take != null)
                Interlocked.Decrement(ref take.inflight);
        }
        ReturnRgba(batch.rgba);
        ReturnBatch(batch);
    }

    GrabBatch RentBatch()
    {
        lock (poolLock)
        {
            if (grabBatches.Count > 0)
                return grabBatches.Pop();
        }
        return new GrabBatch();
    }

    void ReturnBatch(GrabBatch batch)
    {
        if (batch == null)
            return;
        batch.count = 0;
        batch.rgba = null;
        lock (poolLock)
        {
            if (grabBatches.Count < 8)
                grabBatches.Push(batch);
        }
    }

    byte[] RentRgba(int need)
    {
        lock (poolLock)
        {
            while (rgbaPool.Count > 0)
            {
                byte[] buf = rgbaPool.Pop();
                if (buf.Length == need)
                    return buf;
            }
        }
        return new byte[need];
    }

    void ReturnRgba(byte[] buf)
    {
        if (buf == null)
            return;
        lock (poolLock)
        {
            if (rgbaPool.Count < 6)
                rgbaPool.Push(buf);
        }
    }

    sealed class GrabBatch
    {
        public readonly Take[] takes = new Take[4];
        public int count;
        public float t;
        public long audio;
        public int w;
        public int h;
        public int slot;
        public byte[] rgba;
    }

    IEnumerator SealAfter(int epoch)
    {
        float guard = Time.unscaledTime + 8f;
        while (Time.unscaledTime < guard)
        {
            if (epoch != offerEpoch)
                yield break;
            DrainEncoded();
            PromoteReady();
            if (BusyTakes())
            {
                yield return null;
                continue;
            }
            break;
        }
        if (epoch != offerEpoch)
            yield break;
        DrainEncoded();
        ForceKeepRemaining();
        if (bestTake == null || bestTake.shots.Count == 0)
        {
            WillOffer = false;
            HighlightOfferUi.ForceClose();
            yield break;
        }

        var selected = new List<Shot>(bestTake.shots);
        selected.Sort((a, b) => a.t.CompareTo(b.t));
        float hit = bestTake.round.hit;
        int score = bestTake.round.score;
        int levelId = bestLevel;
        int sectionId = bestSection;
        int videoW = bestTake.width >= 16 ? bestTake.width : capW;
        int videoH = bestTake.height >= 16 ? bestTake.height : capH;
        byte[] pcm = bestPcm;
        bestTake.abandoned = true;
        bestTake.shots.Clear();
        bestTake = null;
        bestPcm = null;
        liveRecording = false;

        int thumb = 0;
        float bestDist = float.MaxValue;
        for (int i = 0; i < selected.Count; i++)
        {
            float d = Mathf.Abs(selected[i].t - hit);
            if (d < bestDist)
            {
                bestDist = d;
                thumb = i;
            }
        }

        string dir = Path.Combine(Application.persistentDataPath, "highlights");
        Directory.CreateDirectory(dir);
        string video = Path.Combine(dir, "offer.mp4");
        string thumbPath = Path.Combine(dir, "offer.png");
        TryDelete(video);
        TryDelete(Path.Combine(dir, "offer.tmp.mp4"));

        var tex = new Texture2D(2, 2, TextureFormat.RGBA32, false);
        tex.LoadImage(selected[thumb].jpg);
        File.WriteAllBytes(thumbPath, tex.EncodeToPNG());
        Destroy(tex);
        if (epoch != offerEpoch)
            yield break;

        offerShots = selected;
        offerPcm = pcm;
        Generating = false;
        SetGenerateProgress(0f);
        Clip = new HighlightClip
        {
            thumbPath = thumbPath,
            roundScore = score,
            levelId = levelId,
            sectionId = sectionId,
            width = videoW,
            height = videoH
        };
        ClipReady = true;
        HighlightOfferUi.NotifyReady();
    }

    public static bool StartGenerate()
    {
        if (Generating || HasVideo)
            return false;
        if (offerShots == null || offerShots.Count == 0 || Clip == null)
            return false;
        Generating = true;
        SetGenerateProgress(0f);
        Host().StartCoroutine(Host().GenerateVideo(offerEpoch));
        return true;
    }

    IEnumerator GenerateVideo(int epoch)
    {
        List<Shot> shots = offerShots;
        byte[] pcm = offerPcm;
        HighlightClip clip = Clip;
        if (shots == null || shots.Count == 0 || clip == null)
        {
            Generating = false;
            HighlightOfferUi.NotifyGenerateFailed();
            yield break;
        }

        int count = shots.Count;
        var hold = new long[count];
        long total = 0;
        for (int i = 0; i < count; i++)
        {
            long ticks = (long)(OfferFrameHold(i) * 10000000f);
            if (ticks < 1)
                ticks = 1;
            hold[i] = ticks;
            total += ticks;
        }
        int rateDen = (int)Math.Max(1L, total / 10000L);
        int rateNum = count * 1000;
        if (rateNum < 1)
            rateNum = 1;

        string dir = Path.Combine(Application.persistentDataPath, "highlights");
        Directory.CreateDirectory(dir);
        string tempVideo = Path.Combine(dir, "offer.tmp.mp4");
        string video = Path.Combine(dir, "offer.mp4");
        string jsonPath = Path.Combine(dir, "offer.json");
        TryDelete(tempVideo);

        int videoW = clip.width >= 16 ? clip.width : capW;
        int videoH = clip.height >= 16 ? clip.height : capH;
        int audioRate = pcm != null ? HighlightAudioTap.SampleRate : 0;
        var jpgs = new byte[count][];
        for (int i = 0; i < count; i++)
            jpgs[i] = shots[i].jpg;
        var job = new GenJob
        {
            jpgs = jpgs,
            hold = hold,
            pcm = pcm,
            w = videoW,
            h = videoH,
            rateNum = rateNum,
            rateDen = rateDen,
            audioRate = audioRate,
            tempVideo = tempVideo
        };
        var thread = new Thread(EncodeJob);
        thread.IsBackground = true;
        thread.Name = "HighlightEncode";
        var encodeClock = System.Diagnostics.Stopwatch.StartNew();
        thread.Start(job);
        while (job.done == 0)
        {
            if (epoch != offerEpoch)
                job.cancel = 1;
            yield return null;
        }
        if (epoch != offerEpoch || job.ok == 0)
        {
            if (!string.IsNullOrEmpty(job.error) && epoch == offerEpoch && job.error != "cancel")
                Debug.LogWarning("[Highlight] encode " + job.error + " " + encodeClock.ElapsedMilliseconds + "ms");
            TryDelete(tempVideo);
            if (epoch == offerEpoch)
            {
                Generating = false;
                SetGenerateProgress(0f);
                HighlightOfferUi.NotifyGenerateFailed();
            }
            yield break;
        }

        TryDelete(video);
        File.Move(tempVideo, video);
        var meta = new Meta
        {
            levelId = clip.levelId,
            sectionId = clip.sectionId,
            videoLocalPath = video,
            thumbnailPath = clip.thumbPath,
            roundScore = clip.roundScore,
            segmentStartTime = shots[0].t,
            segmentEndTime = shots[count - 1].t,
            createTime = DateTime.Now.ToString("o")
        };
        File.WriteAllText(jsonPath, JsonUtility.ToJson(meta));
        clip.videoPath = video;
        Debug.Log("[Highlight] encode " + encodeClock.ElapsedMilliseconds + "ms frames=" + count + (job.hardware == 1 ? " gpu" : " cpu"));
        Generating = false;
        SetGenerateProgress(1f);
        HighlightOfferUi.NotifyGenerated();
    }

    static void SetGenerateProgress(float value)
    {
        int p = (int)(value * 1000f);
        if (p < 0)
            p = 0;
        else if (p > 1000)
            p = 1000;
        generatePermille = p;
    }

    sealed class GenJob
    {
        public byte[][] jpgs;
        public long[] hold;
        public byte[] pcm;
        public int w;
        public int h;
        public int rateNum;
        public int rateDen;
        public int audioRate;
        public string tempVideo;
        public volatile int cancel;
        public volatile int done;
        public volatile int ok;
        public volatile int hardware;
        public string error;
    }

    static void EncodeJob(object state)
    {
        var job = (GenJob)state;
        WinMp4Encoder.Session session = null;
        try
        {
            string error;
            byte[] pcm = job.pcm;
            int audioRate = job.audioRate;
            if (!WinMp4Encoder.Session.TryOpen(job.tempVideo, job.w, job.h, job.rateNum, job.rateDen, audioRate, out session, out error))
            {
                if (audioRate > 0)
                {
                    pcm = null;
                    audioRate = 0;
                    TryDelete(job.tempVideo);
                    if (!WinMp4Encoder.Session.TryOpen(job.tempVideo, job.w, job.h, job.rateNum, job.rateDen, 0, out session, out error))
                    {
                        job.error = error;
                        return;
                    }
                }
                else
                {
                    job.error = error;
                    return;
                }
            }

            int count = job.jpgs.Length;
            job.hardware = session.Hardware ? 1 : 0;
            if (!WriteFramesParallel(job, session))
                return;
            if (pcm != null && !session.WritePcm(pcm, out error))
            {
                job.error = error;
                return;
            }
            if (!session.Finish(out error))
            {
                job.error = error;
                return;
            }
            job.ok = 1;
        }
        catch (Exception ex)
        {
            job.error = ex.Message;
        }
        finally
        {
            if (session != null)
                session.Dispose();
            job.done = 1;
        }
    }

    static bool WriteFramesParallel(GenJob job, WinMp4Encoder.Session session)
    {
        int count = job.jpgs.Length;
        if (count < 1)
        {
            job.error = "empty";
            return false;
        }
        int wing = count < 4 ? count : 4;
        int nvSize = job.w * job.h * 3 / 2;
        var bufs = new byte[wing][];
        for (int i = 0; i < wing; i++)
            bufs[i] = new byte[nvSize];
        var state = new int[count];
        int nextDecode = 0;
        int encoded = -1;
        var pulse = new object();
        Exception failed = null;
        var threads = new Thread[wing];
        HighlightJpeg.SkipGdiLock = true;
        try
        {
            for (int t = 0; t < wing; t++)
            {
                threads[t] = new Thread(() =>
                {
                    try
                    {
                        while (true)
                        {
                            int frame;
                            lock (pulse)
                            {
                                while (true)
                                {
                                    if (job.cancel != 0 || failed != null)
                                        return;
                                    if (nextDecode >= count)
                                        return;
                                    if (nextDecode - encoded > wing)
                                    {
                                        Monitor.Wait(pulse);
                                        continue;
                                    }
                                    frame = nextDecode;
                                    nextDecode++;
                                    break;
                                }
                            }
                            bool ok = HighlightJpeg.TryJpegToNv12(job.jpgs[frame], job.w, job.h, bufs[frame % wing]);
                            lock (pulse)
                            {
                                if (!ok && failed == null)
                                    failed = new Exception("decode");
                                state[frame] = ok ? 1 : 2;
                                Monitor.PulseAll(pulse);
                            }
                        }
                    }
                    catch (Exception ex)
                    {
                        lock (pulse)
                        {
                            if (failed == null)
                                failed = ex;
                            Monitor.PulseAll(pulse);
                        }
                    }
                });
                threads[t].IsBackground = true;
                threads[t].Name = "HighlightDecode";
                threads[t].Start();
            }

            long cursor = 0;
            for (int i = 0; i < count; i++)
            {
                lock (pulse)
                {
                    while (state[i] == 0 && job.cancel == 0 && failed == null)
                        Monitor.Wait(pulse);
                    if (job.cancel != 0)
                    {
                        job.error = "cancel";
                        Monitor.PulseAll(pulse);
                        return false;
                    }
                    if (failed != null || state[i] != 1)
                    {
                        job.error = failed != null ? failed.Message : "decode";
                        Monitor.PulseAll(pulse);
                        return false;
                    }
                }
                string error;
                if (!session.WriteVideoAt(bufs[i % wing], cursor, job.hold[i], out error))
                {
                    job.error = error;
                    lock (pulse)
                    {
                        job.cancel = 1;
                        Monitor.PulseAll(pulse);
                    }
                    return false;
                }
                cursor += job.hold[i];
                generatePermille = (i + 1) * 1000 / count;
                lock (pulse)
                {
                    encoded = i;
                    Monitor.PulseAll(pulse);
                }
            }
            return true;
        }
        finally
        {
            lock (pulse)
            {
                Monitor.PulseAll(pulse);
            }
            for (int t = 0; t < threads.Length; t++)
            {
                if (threads[t] != null)
                    threads[t].Join();
            }
            HighlightJpeg.SkipGdiLock = false;
        }
    }

    bool BufferBusy()
    {
        if (bufferBusy == null)
            return false;
        for (int i = 0; i < bufferBusy.Length; i++)
        {
            if (bufferBusy[i])
                return true;
        }
        return false;
    }

    static byte[] SliceAudio(List<long> audioAt, int extraSamples = 0)
    {
        if (!HighlightAudioTap.IsReady || audioAt == null || audioAt.Count == 0)
            return null;
        long start = audioAt[0];
        long end = audioAt[audioAt.Count - 1];
        int extra = extraSamples > 0 ? extraSamples : HighlightAudioTap.SampleRate / Fps;
        if (extra < 1)
            extra = 1;
        long count64 = end - start + extra;
        if (count64 < HighlightAudioTap.SampleRate / 20)
            return null;
        int maxCount = HighlightAudioTap.SampleRate * (int)RingSeconds;
        if (count64 > maxCount)
            count64 = maxCount;
        return HighlightAudioTap.CopyStereo(start, (int)count64);
    }

    bool BusyTakes()
    {
        if (BufferBusy() || HighlightJpeg.Queued > 0 || encoded.Count > 0)
            return true;
        if (liveTake != null && !liveTake.promoted)
            return true;
        for (int i = 0; i < closingTakes.Count; i++)
        {
            if (!closingTakes[i].promoted)
                return true;
        }
        return false;
    }

    void ForceKeepRemaining()
    {
        DrainEncoded();
        if (liveTake != null && !liveTake.promoted)
        {
            Take take = liveTake;
            liveTake = null;
            if (!take.closing)
                BeginClose(take, Time.unscaledTime, false);
            KeepIfBetter(take);
        }
        for (int i = 0; i < closingTakes.Count; i++)
        {
            if (!closingTakes[i].promoted)
                KeepIfBetter(closingTakes[i]);
        }
        closingTakes.Clear();
    }

    static void DeleteOfferFiles()
    {
        string dir = Path.Combine(Application.persistentDataPath, "highlights");
        TryDelete(Path.Combine(dir, "offer.mp4"));
        TryDelete(Path.Combine(dir, "offer.tmp.mp4"));
        TryDelete(Path.Combine(dir, "offer.png"));
        TryDelete(Path.Combine(dir, "offer.json"));
    }

    static void TryDelete(string path)
    {
        try
        {
            if (!string.IsNullOrEmpty(path) && File.Exists(path))
                File.Delete(path);
        }
        catch (Exception ex)
        {
            Debug.LogWarning("[Highlight] delete " + ex.Message);
        }
    }
}

public sealed class HighlightClip
{
    public string videoPath;
    public string thumbPath;
    public int roundScore;
    public int levelId;
    public int sectionId;
    public int width;
    public int height;
}
