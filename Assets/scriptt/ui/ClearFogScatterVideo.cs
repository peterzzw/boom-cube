// SPDX-License-Identifier: MIT
// Copyright (c) 2026 boom-cube contributors
using System.Collections;
using System.IO;
using UnityEngine;
using UnityEngine.Video;

/// <summary>
/// 背景视频按「本关进度」推进（无下落/倒退）：
/// - 每关进入时从 1s 起（0s 为黑帧）
/// - 第一/二章：进度 = 当前得分 ÷ 过关分数
/// - 第三章消除次数关：进度 = 已消除 ÷ clearTarget
/// - 2-2-2-4 映射：0–20%→1–5s，20–40%→5–10s，40–60%→10–15s，≥60%→15–30s 高潮循环
/// - 未到高潮前：有剩余可播区间就往后播，到点暂停
/// </summary>
public class ClearFogScatterVideo : MonoBehaviour
{
    const string FileName = "clear_fog_scatter.mp4";
    const string CacheName = "boomcube_clear_fog_scatter.mp4";
    const string FileNameLevel3 = "chapter1_level3.mp4";
    const string CacheNameLevel3 = "boomcube_chapter1_level3.mp4";

    const float StartTime = 1f;
    /// <summary>关卡进度比例 ≥ 此值进入高潮循环（对应 60%）。</summary>
    const float PeakScoreRatio = 0.6f;
    const float PeakLoopStart = 15f;
    const float PeakLoopEnd = 30f;
    const float PeakLoopWrapAt = 29f;
    const float PeakLoopPrepAt = 27f;

    static ClearFogScatterVideo instance;

    VideoPlayer player;
    VideoPlayer playerB;
    RenderTexture rt;
    RenderTexture rtB;
    MeshRenderer quadMr;
    Material mat;
    Material blackMat;
    bool ready;
    string playUrl;

    float allowedEndTime = StartTime;
    int syncedScore;
    bool playingWithCredit;
    bool peakLooping;
    bool standbyReady;
    bool standbyPreparing;
    Coroutine standbyPrepRoutine;
    float peakLoopEndActual = PeakLoopWrapAt;
    bool packageActive;

    /// <summary>通关结冰后临时覆盖贴图（碎片采样用）。</summary>
    Texture overrideTex;

    public static float CurrentTime
    {
        get
        {
            if (instance == null || instance.player == null || !instance.packageActive) return 0f;
            return (float)instance.player.time;
        }
    }

    public static bool IsPlayingForward
    {
        get
        {
            if (instance == null || instance.player == null || !instance.packageActive) return false;
            return instance.player.isPlaying && (instance.playingWithCredit || instance.peakLooping);
        }
    }

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
    static void Bootstrap()
    {
        if (instance != null) return;
        var go = new GameObject("ClearFogScatterVideo");
        DontDestroyOnLoad(go);
        instance = go.AddComponent<ClearFogScatterVideo>();
    }

    public static void PlayOnFirstClear() => SyncFromCurrentScore();

    /// <summary>是否已进入 15↔29 峰值自循环（≥60% 目标分）。</summary>
    public static bool IsPeakLooping => instance != null && instance.packageActive && instance.peakLooping;

    /// <summary>按关卡开关雾林背景视频。关闭时（第 1 关等）把背景片换成纯黑材质，而不是关掉 Renderer。</summary>
    public static void SetPackageActive(bool on)
    {
        if (instance == null) Bootstrap();
        instance?.ApplyPackageActive(on);
    }

    /// <summary>第 1 关 / 黑底关：背景片强制纯黑（可单独调用）。</summary>
    public static void ApplySolidBlackBackdrop()
    {
        if (EndlessMode.Active)
            return;
        if (LevelAtmosphereGate.UsesRainGlassAtmosphere
            || LevelAtmosphereGate.UsesLevel5PhotoAtmosphere)
            return;
        if (instance == null) Bootstrap();
        instance?.ApplyBlackBackdropInternal();
    }

    /// <summary>给相机背景 Quad 贴静图（第 5 关等）。确保材质存在并盖住黑底。</summary>
    public static void ApplyStaticTextureBackdrop(Texture tex)
    {
        if (tex == null) return;
        if (instance == null) Bootstrap();
        if (instance == null) return;
        instance.ApplyStaticTextureInternal(tex);
    }

    /// <summary>第 5 关快速换图：只改 override + 贴图，不找 Quad / 不重算缩放。</summary>
    public static void ApplyStaticTextureBackdropFast(Texture tex, Material sharedDisplayMat = null)
    {
        if (tex == null) return;
        if (instance == null) Bootstrap();
        if (instance == null) return;
        instance.overrideTex = tex;
        if (sharedDisplayMat != null)
        {
            if (instance.mat == null)
                instance.mat = sharedDisplayMat;
            instance.ApplyVideoTex(tex);
            if (instance.quadMr != null && instance.quadMr.sharedMaterial != sharedDisplayMat)
                instance.quadMr.sharedMaterial = sharedDisplayMat;
            return;
        }
        instance.EnsureUnlitDisplayMaterial();
        instance.ApplyVideoTex(tex);
    }

    /// <summary>关卡重开 / 清零得分时重置视频进度。</summary>
    public static void ResetProgress()
    {
        if (instance == null) return;
        instance.ResetProgressInternal();
    }

    /// <summary>按本关进度同步可播到的视频时间。</summary>
    public static void SyncFromScore(int logicalScore)
    {
        if (instance == null || !instance.packageActive) return;
        instance.ApplyScoreProgress(logicalScore);
    }

    public static void SyncFromLevelProgress() => SyncFromCurrentScore();

    public static void SyncFromCurrentScore()
    {
        int score = Score2Manager.Instance != null ? Score2Manager.Instance.LogicalScore : 0;
        SyncFromScore(score);
    }

    /// <summary>兼容旧调用：改为按当前得分同步。</summary>
    public static void AdvanceOnClear() => SyncFromCurrentScore();

    public static void AdvanceOnCombo() => SyncFromCurrentScore();

    /// <summary>主相机背景视频板（通关碎屏用）。</summary>
    public static MeshRenderer TryGetBackdropQuad()
    {
        if (instance == null) Bootstrap();
        if (instance == null) return null;
        instance.FindQuad();
        return instance.quadMr;
    }

    /// <summary>当前贴在背景板上的纹理（视频 RT / 帧）。</summary>
    public static Texture TryGetBackdropTexture()
    {
        if (instance == null) return null;
        if (instance.overrideTex != null) return instance.overrideTex;
        if (instance.player != null && instance.player.texture != null)
            return instance.player.texture;
        if (instance.rt != null) return instance.rt;
        if (instance.mat != null)
        {
            if (instance.mat.HasProperty("_BaseMap") && instance.mat.GetTexture("_BaseMap") != null)
                return instance.mat.GetTexture("_BaseMap");
            if (instance.mat.HasProperty("_MainTex") && instance.mat.GetTexture("_MainTex") != null)
                return instance.mat.GetTexture("_MainTex");
        }
        return null;
    }

    /// <summary>通关碎屏前：暂停视频但保持 Quad 可见，便于结冰/破碎。</summary>
    public static void PausePlaybackKeepVisible()
    {
        if (instance == null) return;
        instance.playingWithCredit = false;
        instance.peakLooping = false;
        if (instance.player != null && instance.player.isPlaying)
            instance.player.Pause();
        if (instance.playerB != null && instance.playerB.isPlaying)
            instance.playerB.Pause();
        if (instance.quadMr != null)
            instance.quadMr.enabled = true;
    }

    /// <summary>通关结冰：用已验证的视频材质贴静帧，并保证 Quad 可见。</summary>
    public static void ShowFrozenStill(Texture still)
    {
        if (instance == null || still == null) return;
        instance.overrideTex = still;
        if (instance.mat == null) return;
        instance.ApplyVideoTex(still);
        if (instance.mat.HasProperty("_BaseColor"))
            instance.mat.SetColor("_BaseColor", Color.white);
        if (instance.mat.HasProperty("_Color"))
            instance.mat.SetColor("_Color", Color.white);
        if (instance.quadMr != null)
        {
            instance.quadMr.enabled = true;
            instance.quadMr.sharedMaterial = instance.mat;
            instance.quadMr.material = instance.mat;
        }
    }

    /// <summary>去掉结冰材质；雾林关贴回视频材质，第 1 关等黑底关贴纯黑。</summary>
    public static void RebindBackdropMaterial()
    {
        if (instance == null) return;
        if (LevelAtmosphereGate.UsesRainGlassAtmosphere)
        {
            QuadRainGlassBackdrop.Apply();
            return;
        }
        if (LevelAtmosphereGate.UsesLevel5PhotoAtmosphere)
        {
            Level5PhotoBackdrop.Apply();
            return;
        }
        if (!LevelAtmosphereGate.UsesDawnFogAtmosphere)
        {
            instance.ApplyBlackBackdropInternal();
            return;
        }

        instance.FindQuad();
        if (instance.mat == null || instance.quadMr == null) return;
        instance.quadMr.enabled = true;
        instance.quadMr.material = instance.mat;
        Texture t = instance.overrideTex;
        if (t == null)
            t = instance.player != null && instance.player.texture != null
                ? (Texture)instance.player.texture
                : instance.rt;
        if (t != null)
            instance.ApplyVideoTex(t);
    }

    /// <summary>通关结冰烘图：碎片阶段临时覆盖背景贴图。</summary>
    public static void SetBackdropOverrideTexture(Texture tex)
    {
        if (instance == null) return;
        instance.overrideTex = tex;
        instance.ApplyVideoTex(tex != null ? tex : (instance.player != null && instance.player.texture != null
            ? (Texture)instance.player.texture
            : instance.rt));
    }

    public static void ClearBackdropOverrideTexture()
    {
        if (instance == null) return;
        instance.overrideTex = null;
        if (instance.mat != null && instance.rt != null)
            instance.ApplyVideoTex(instance.player != null && instance.player.texture != null
                ? (Texture)instance.player.texture
                : instance.rt);
    }

    /// <summary>
    /// 2-2-2-4：关卡进度比例 → 视频时间（秒）。开局停在 1s；≥60% 返回 <see cref="PeakLoopStart"/>。
    /// </summary>
    public static float MapScoreRatioToVideoTime(float ratio)
    {
        ratio = Mathf.Clamp01(ratio);
        if (ratio < 0.2f)
            return Mathf.Lerp(StartTime, 5f, ratio / 0.2f);
        if (ratio < 0.4f)
            return Mathf.Lerp(5f, 10f, (ratio - 0.2f) / 0.2f);
        if (ratio < PeakScoreRatio)
            return Mathf.Lerp(10f, 15f, (ratio - 0.4f) / 0.2f);
        return PeakLoopStart;
    }

    void ApplyPackageActive(bool on)
    {
        packageActive = on;
        if (!on)
        {
            playingWithCredit = false;
            peakLooping = false;
            if (player != null && player.isPlaying) player.Pause();
            if (playerB != null && playerB.isPlaying) playerB.Pause();
            // 无限模式 / 曲线关要看 Quad3 画线，不能刷成纯黑盖住
            if (EndlessMode.Active || ChapterUtil.UsesChapter3Scene)
            {
                FindQuad();
                if (quadMr != null && quadMr.gameObject.name != "Quad3")
                    quadMr.enabled = false;
                return;
            }
            // 第 3 / 5 关自管背景会接管 Quad，这里不要刷成黑底盖掉
            if (!LevelAtmosphereGate.UsesRainGlassAtmosphere
                && !LevelAtmosphereGate.UsesLevel5PhotoAtmosphere)
                ApplyBlackBackdropInternal();
            return;
        }

        FindQuad();
        if (quadMr != null)
        {
            quadMr.enabled = true;
            if (mat != null)
            {
                quadMr.sharedMaterial = mat;
                quadMr.material = mat;
            }
        }
        playingWithCredit = false;
        peakLooping = false;
        string needed = GetPlayPath();
        bool fileChanged = !string.IsNullOrEmpty(needed)
            && !string.IsNullOrEmpty(playUrl)
            && !string.Equals(playUrl, needed, System.StringComparison.OrdinalIgnoreCase);
        if (!ready || fileChanged)
            SetupHoldAtStart();
        else
            ResetProgressInternal();
    }

    void ApplyBlackBackdropInternal()
    {
        // 曲线关自管 Quad3，禁止刷黑盖住消除画线
        if (LevelAtmosphereGate.UsesRainGlassAtmosphere
            || LevelAtmosphereGate.UsesLevel5PhotoAtmosphere
            || ChapterUtil.UsesChapter3Scene
            || EndlessMode.Active)
            return;

        FindQuad();
        EnsureBlackMaterial();
        if (quadMr == null || blackMat == null)
            return;

        overrideTex = null;
        quadMr.enabled = true;
        quadMr.sharedMaterial = blackMat;
        quadMr.material = blackMat;
        Debug.Log("[ClearFogScatterVideo] backdrop → solid black");
    }

    void ApplyStaticTextureInternal(Texture tex)
    {
        FindQuad();
        EnsureUnlitDisplayMaterial();
        if (quadMr == null || mat == null || tex == null)
        {
            Debug.LogWarning("[ClearFogScatterVideo] ApplyStaticTexture 失败 quad=" +
                (quadMr != null) + " mat=" + (mat != null) + " tex=" + (tex != null));
            return;
        }

        overrideTex = tex;
        ApplyVideoTex(tex);
        if (mat.HasProperty("_BaseColor"))
            mat.SetColor("_BaseColor", Color.white);
        if (mat.HasProperty("_Color"))
            mat.SetColor("_Color", Color.white);

        // 激活父链，避免 inactive 导致看不见
        Transform t = quadMr.transform;
        while (t != null)
        {
            if (!t.gameObject.activeSelf)
                t.gameObject.SetActive(true);
            t = t.parent;
        }

        quadMr.enabled = true;
        quadMr.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
        quadMr.receiveShadows = false;
        quadMr.lightProbeUsage = UnityEngine.Rendering.LightProbeUsage.Off;
        quadMr.reflectionProbeUsage = UnityEngine.Rendering.ReflectionProbeUsage.Off;
        quadMr.sharedMaterial = mat;
        quadMr.material = mat;

        Camera cam = quadMr.GetComponentInParent<Camera>();
        if (cam == null) cam = Camera.main;
        if (cam != null)
        {
            cam.clearFlags = CameraClearFlags.SolidColor;
            cam.backgroundColor = new Color(0.04f, 0.05f, 0.08f, 1f);
            var fitter = quadMr.GetComponent<FitQuadToCamera>();
            // 优先用真实 local Z，避免 FitQuad.distance=10 但片在 z=80 时缩成一小块
            float d = Mathf.Abs(quadMr.transform.localPosition.z);
            if (d < 1f && fitter != null && fitter.distance > 1f)
                d = fitter.distance;
            if (d < 1f) d = 80f;
            float h = 2f * d * Mathf.Tan(cam.fieldOfView * 0.5f * Mathf.Deg2Rad);
            quadMr.transform.localScale = new Vector3(h * cam.aspect, h, 1f);
            Vector3 lp = quadMr.transform.localPosition;
            // 保持原有 Z 符号；仅在几乎为 0 时推到相机前方
            if (Mathf.Abs(lp.z) < 1f)
                quadMr.transform.localPosition = new Vector3(lp.x, lp.y, d);
        }

        Debug.Log("[ClearFogScatterVideo] static backdrop → " + tex.name);
    }

    void EnsureUnlitDisplayMaterial()
    {
        if (mat != null) return;
        Shader sh = PlayerShaderUtil.GetUrpLit();
        if (sh == null) sh = Shader.Find("Sprites/Default");
        if (sh == null) return;
        mat = new Material(sh) { name = "StaticBackdrop_Unlit" };
    }

    void EnsureBlackMaterial()
    {
        if (blackMat != null) return;

        // 优先用项目里的纯黑材质；没有则运行时造一个 Unlit 黑
        blackMat = Resources.Load<Material>("Materials/fiveblack");
        if (blackMat == null)
        {
            blackMat = PlayerShaderUtil.NewColorMat(Color.black, "Level1SolidBlack");
            if (blackMat == null)
                return;
        }
        else
        {
            blackMat = new Material(blackMat);
            blackMat.name = "Level1SolidBlack";
        }

        if (blackMat.HasProperty("_BaseColor"))
            blackMat.SetColor("_BaseColor", Color.black);
        if (blackMat.HasProperty("_Color"))
            blackMat.SetColor("_Color", Color.black);
        if (blackMat.HasProperty("_EmissionColor"))
            blackMat.SetColor("_EmissionColor", Color.black);
        var lit = PlayerShaderUtil.GetUrpLit();
        if (lit != null)
            blackMat.shader = lit;
    }

    void ResetProgressInternal()
    {
        syncedScore = 0;
        allowedEndTime = StartTime;
        playingWithCredit = false;
        peakLooping = false;
        standbyReady = false;
        standbyPreparing = false;
        if (standbyPrepRoutine != null)
        {
            StopCoroutine(standbyPrepRoutine);
            standbyPrepRoutine = null;
        }

        if (playerB != null && playerB.isPlaying)
            playerB.Pause();

        if (player == null || !ready || !packageActive)
            return;

        SeekHoldToStart(player);
        ApplyVideoTex(player.texture != null ? (Texture)player.texture : rt);
    }

    static void SeekHoldToStart(VideoPlayer vp)
    {
        if (vp == null) return;
        vp.isLooping = false;
        if (vp.isPlaying)
            vp.Pause();
        try
        {
            vp.time = StartTime;
        }
        catch
        {
            /* 部分平台 seek 会抛，忽略后仍 Pause 在当前位置 */
        }
    }

    static void GetLevelVideoProgress(out float ratio, out int cur, out int goal)
    {
        if (Chapter3TimedClearMode.UsesClearCountVictory)
        {
            goal = Chapter3TimedClearMode.ClearTarget;
            cur = Chapter3TimedClearMode.ClearCount;
            ratio = goal > 0 ? Mathf.Clamp01(cur / (float)goal) : 0f;
            return;
        }

        goal = LevelGoalUtil.GetTargetScore();
        cur = Score2Manager.Instance != null ? Score2Manager.Instance.LogicalScore : 0;
        ratio = goal > 0 ? Mathf.Clamp01(cur / (float)goal) : 0f;
    }

    void ApplyScoreProgress(int logicalScore)
    {
        if (!packageActive) return;

        syncedScore = Mathf.Max(0, logicalScore);

        if (!ready)
        {
            SetupHoldAtStart();
            StartCoroutine(SyncWhenReady());
            return;
        }

        if (peakLooping)
            return;

        GetLevelVideoProgress(out float ratio, out int cur, out int goal);

        if (ratio >= PeakScoreRatio)
        {
            StartPeakLoop();
            return;
        }

        allowedEndTime = MapScoreRatioToVideoTime(ratio);
        Debug.Log(
            $"[ClearFogScatterVideo] 关卡进度 {cur}/{goal} ({ratio * 100f:0.#}%) → 可播至 {allowedEndTime:0.##}s（当前 {player.time:0.##}s）");
        ResumeIfHasCredit();
    }

    IEnumerator SyncWhenReady()
    {
        float t = 0f;
        while (!ready && t < 5f)
        {
            t += Time.unscaledDeltaTime;
            yield return null;
        }
        if (ready)
            ApplyScoreProgress(syncedScore);
    }

    void Start()
    {
        // 等进关 Apply；默认不启动，避免污染第 1 关 house4
        packageActive = false;
    }

    IEnumerator BootRoutine()
    {
        yield return null;
        yield return null;
        SetupHoldAtStart();
    }

    /// <summary>加载期间先建 1080p RT，避免倒计时里 Create 卡一帧。</summary>
    public static void PrewarmHardware()
    {
        if (instance == null) Bootstrap();
        if (instance == null) return;
        instance.EnsureRenderTarget();
    }

    public static IEnumerator CoWaitReady()
    {
        if (instance == null || !instance.packageActive)
            yield break;
        float t = 0f;
        while (!instance.ready && t < 3f)
        {
            t += Time.unscaledDeltaTime;
            yield return null;
        }
        yield return null;
    }

    void EnsureRenderTarget()
    {
        if (rt != null) return;
        rt = new RenderTexture(1920, 1080, 0);
        rt.Create();
    }

    void SetupHoldAtStart()
    {
        if (!FindQuad())
        {
            StartCoroutine(RetryFind());
            return;
        }

        string path = GetPlayPath();
        if (string.IsNullOrEmpty(path))
        {
            Debug.LogError("[ClearFogScatterVideo] 视频文件不存在");
            return;
        }

        if (rt == null)
            EnsureRenderTarget();

        if (mat == null)
        {
            mat = PlayerShaderUtil.NewTextureMat(rt, "VideoAsTexture");
            if (mat == null) return;
        }

        ApplyVideoTex(rt);
        if (mat.HasProperty("_BaseColor")) mat.SetColor("_BaseColor", Color.white);
        if (mat.HasProperty("_Color")) mat.SetColor("_Color", Color.white);
        quadMr.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
        quadMr.receiveShadows = false;
        quadMr.lightProbeUsage = UnityEngine.Rendering.LightProbeUsage.Off;
        quadMr.reflectionProbeUsage = UnityEngine.Rendering.ReflectionProbeUsage.Off;
        quadMr.enabled = true;
        quadMr.material = mat;

        if (player == null)
            player = gameObject.AddComponent<VideoPlayer>();

        player.playOnAwake = false;
        player.isLooping = false;
        player.skipOnDrop = true;
        player.waitForFirstFrame = true;
        player.audioOutputMode = VideoAudioOutputMode.None;
        player.renderMode = VideoRenderMode.RenderTexture;
        player.targetTexture = rt;
        player.source = VideoSource.Url;
        if (player.isPlaying) player.Pause();
        player.url = path;
        playUrl = path;
        InvalidateStandbyPlayer();

        player.prepareCompleted -= OnPrepared;
        player.errorReceived -= OnError;
        player.prepareCompleted += OnPrepared;
        player.errorReceived += OnError;

        ready = false;
        Debug.Log("[ClearFogScatterVideo] Prepare hold@1s " + path);
        player.Prepare();
    }

    void InvalidateStandbyPlayer()
    {
        standbyReady = false;
        standbyPreparing = false;
        if (standbyPrepRoutine != null)
        {
            StopCoroutine(standbyPrepRoutine);
            standbyPrepRoutine = null;
        }
        if (playerB != null)
        {
            if (playerB.isPlaying) playerB.Stop();
            Destroy(playerB);
            playerB = null;
        }
    }

    VideoPlayer CreatePlayer(RenderTexture target)
    {
        var vp = gameObject.AddComponent<VideoPlayer>();
        vp.playOnAwake = false;
        vp.isLooping = false;
        vp.skipOnDrop = true;
        vp.waitForFirstFrame = true;
        vp.audioOutputMode = VideoAudioOutputMode.None;
        vp.renderMode = VideoRenderMode.RenderTexture;
        vp.targetTexture = target;
        vp.source = VideoSource.Url;
        vp.url = playUrl;
        vp.errorReceived += OnError;
        return vp;
    }

    IEnumerator EnsureStandbyPrepared()
    {
        if (string.IsNullOrEmpty(playUrl)) yield break;

        if (rtB == null)
        {
            rtB = new RenderTexture(1920, 1080, 0);
            rtB.Create();
        }

        if (playerB == null)
        {
            playerB = CreatePlayer(rtB);
            bool prepared = false;
            void OnPrep(VideoPlayer vp) => prepared = true;
            playerB.prepareCompleted += OnPrep;
            playerB.Prepare();
            float w = 0f;
            while (!prepared && w < 5f)
            {
                w += Time.unscaledDeltaTime;
                yield return null;
            }
            playerB.prepareCompleted -= OnPrep;
            playerB.Pause();
        }
    }

    void StartStandbyPrep()
    {
        if (standbyReady || standbyPreparing) return;
        if (standbyPrepRoutine != null)
            StopCoroutine(standbyPrepRoutine);
        standbyPrepRoutine = StartCoroutine(PrepStandbyAt15());
    }

    IEnumerator PrepStandbyAt15()
    {
        standbyPreparing = true;
        standbyReady = false;

        yield return EnsureStandbyPrepared();
        if (playerB == null)
        {
            standbyPreparing = false;
            standbyPrepRoutine = null;
            yield break;
        }

        bool seekDone = false;
        void OnSeek(VideoPlayer vp) => seekDone = true;

        playerB.Pause();
        playerB.seekCompleted += OnSeek;
        playerB.time = PeakLoopStart;
        float wait = 0f;
        while (!seekDone && wait < 0.8f)
        {
            wait += Time.unscaledDeltaTime;
            yield return null;
        }
        playerB.seekCompleted -= OnSeek;

        playerB.Play();
        wait = 0f;
        while (wait < 0.12f)
        {
            wait += Time.unscaledDeltaTime;
            yield return null;
        }
        playerB.Pause();

        float t = (float)playerB.time;
        if (t < PeakLoopStart - 0.8f || t > PeakLoopStart + 1.5f)
        {
            seekDone = false;
            playerB.seekCompleted += OnSeek;
            playerB.time = PeakLoopStart;
            wait = 0f;
            while (!seekDone && wait < 0.5f)
            {
                wait += Time.unscaledDeltaTime;
                yield return null;
            }
            playerB.seekCompleted -= OnSeek;
            t = (float)playerB.time;
        }

        standbyReady = t >= PeakLoopStart - 0.8f && t <= PeakLoopStart + 1.8f;
        standbyPreparing = false;
        standbyPrepRoutine = null;
        Debug.Log(standbyReady
            ? $"[ClearFogScatterVideo] 备用机已预卷 @ {t:0.00}s"
            : $"[ClearFogScatterVideo] 备用机预卷失败 t={t:0.00}");
    }

    void SwapToStandby()
    {
        if (playerB == null || !standbyReady)
            return;

        playerB.Play();

        var oldPlayer = player;
        var oldRt = rt;
        player = playerB;
        rt = rtB;
        playerB = oldPlayer;
        rtB = oldRt;

        ApplyVideoTex(rt);
        if (player.texture != null)
            ApplyVideoTex(player.texture);

        playerB.Pause();
        standbyReady = false;
        StartStandbyPrep();
    }

    void ResumeIfHasCredit()
    {
        if (player == null || !ready || peakLooping) return;

        float playUntil = CreditPlayUntil();
        float now = (float)player.time;
        if (now + 0.02f >= playUntil)
        {
            PauseAtAllowedEnd();
            return;
        }

        playingWithCredit = true;
        player.isLooping = false;
        if (!player.isPlaying)
            player.Play();
    }

    float CreditPlayUntil() => Mathf.Min(allowedEndTime, PeakLoopStart);

    void PauseAtAllowedEnd()
    {
        if (player == null) return;
        float stop = CreditPlayUntil();
        if (player.length > 0.1)
            stop = Mathf.Min(stop, (float)player.length);
        player.Pause();
        player.time = stop;
        playingWithCredit = false;
        ApplyVideoTex(player.texture != null ? (Texture)player.texture : rt);
        Debug.Log($"[ClearFogScatterVideo] 进度到位，停在 {player.time:0.##}s");
    }

    void StartPeakLoop()
    {
        if (player == null) return;

        peakLoopEndActual = PeakLoopWrapAt;
        peakLooping = true;
        playingWithCredit = false;
        allowedEndTime = Mathf.Max(allowedEndTime, PeakLoopEnd);
        player.isLooping = false;

        float t = (float)player.time;
        if (t < PeakLoopStart - 0.3f || t > PeakLoopWrapAt)
        {
            player.Pause();
            player.time = PeakLoopStart;
            player.Play();
        }
        else if (!player.isPlaying)
        {
            player.Play();
        }

        StartStandbyPrep();
        MistyForestAmbientBgm.EnterPeakLoop();
        Debug.Log($"[ClearFogScatterVideo] 得分≥60% 高潮循环：>{PeakLoopWrapAt:0.#}s 切到预卷的 {PeakLoopStart:0.#}s");
    }

    void Update()
    {
        if (!packageActive) return;

        if (mat != null && player != null)
        {
            Texture tex = player.texture != null ? (Texture)player.texture : rt;
            if (tex != null)
                ApplyVideoTex(tex);
        }

        if (player == null || !ready) return;

        if (peakLooping)
        {
            float tNow = (float)player.time;

            if (tNow >= PeakLoopPrepAt && !standbyReady && !standbyPreparing)
                StartStandbyPrep();

            if (tNow > PeakLoopWrapAt)
            {
                if (standbyReady)
                    SwapToStandby();
                else
                {
                    if (!standbyPreparing)
                        StartStandbyPrep();
                    if (player.isPlaying)
                        player.Pause();
                }
                return;
            }

            if (tNow < PeakLoopStart - 1f)
            {
                if (standbyReady)
                    SwapToStandby();
                else if (!standbyPreparing)
                    StartStandbyPrep();
                return;
            }

            if (!player.isPlaying)
                player.Play();
            return;
        }

        if (playingWithCredit)
        {
            float playUntil = CreditPlayUntil();
            if (player.time + 0.04f >= playUntil)
            {
                if (allowedEndTime > PeakLoopStart + 0.001f)
                    StartPeakLoop();
                else
                    PauseAtAllowedEnd();
                return;
            }

            if (!player.isPlaying)
                player.Play();
            return;
        }

        if (player.isPlaying)
            player.Pause();
    }

    void ApplyVideoTex(Texture t)
    {
        if (mat == null || t == null) return;
        mat.mainTexture = t;
        if (mat.HasProperty("_BaseMap")) mat.SetTexture("_BaseMap", t);
        if (mat.HasProperty("_MainTex")) mat.SetTexture("_MainTex", t);
    }

    void OnPrepared(VideoPlayer vp)
    {
        if (peakLooping)
        {
            ready = true;
            return;
        }

        vp.Pause();
        SeekHoldToStart(vp);
        ApplyVideoTex(rt);
        ready = true;
        allowedEndTime = StartTime;
        syncedScore = 0;
        playingWithCredit = false;
        peakLooping = false;
        standbyReady = false;
        standbyPreparing = false;
        if (standbyPrepRoutine != null)
        {
            StopCoroutine(standbyPrepRoutine);
            standbyPrepRoutine = null;
        }
        Debug.Log($"[ClearFogScatterVideo] 就绪，停在 {StartTime:0.#}s（按得分比例推进）");
    }

    void OnError(VideoPlayer vp, string msg)
    {
        Debug.LogError("[ClearFogScatterVideo] " + msg + "\n" + vp.url);
    }

    IEnumerator RetryFind()
    {
        for (int i = 0; i < 30; i++)
        {
            yield return new WaitForSeconds(0.2f);
            if (FindQuad())
            {
                SetupHoldAtStart();
                yield break;
            }
        }
        Debug.LogError("[ClearFogScatterVideo] 重试后仍无背景 Quad");
    }

    bool FindQuad()
    {
        if (quadMr != null) return true;

        Camera cam = Camera.main;
        if (cam == null)
        {
            var cams = FindObjectsOfType<Camera>();
            for (int i = 0; i < cams.Length; i++)
            {
                if (cams[i] != null && cams[i].CompareTag("MainCamera"))
                {
                    cam = cams[i];
                    break;
                }
            }
        }
        if (cam == null) return false;

        var fit = cam.GetComponentInChildren<FitQuadToCamera>(true);
        if (fit != null)
            quadMr = fit.GetComponent<MeshRenderer>();

        if (quadMr == null)
        {
            var t = cam.transform.Find("Quad");
            if (t != null) quadMr = t.GetComponent<MeshRenderer>();
        }

        if (quadMr != null)
        {
            var fitter = quadMr.GetComponent<FitQuadToCamera>();
            if (fitter != null && fitter.cam == null)
                fitter.cam = cam;
            float d = fitter != null ? fitter.distance : Mathf.Abs(quadMr.transform.localPosition.z);
            if (d < 1f) d = 80f;
            float h = 2f * d * Mathf.Tan(cam.fieldOfView * 0.5f * Mathf.Deg2Rad);
            quadMr.transform.localScale = new Vector3(h * cam.aspect, h, 1f);
        }

        return quadMr != null;
    }

    static bool UsesLevel3Video =>
        !EndlessMode.Active && ChapterUtil.IsChapter1 && StatusContant.levelIndex == ChapterUtil.TeachRotateLevelId;

    static string CurrentFileName => UsesLevel3Video ? FileNameLevel3 : FileName;

    static string CurrentCacheName => UsesLevel3Video ? CacheNameLevel3 : CacheName;

    static string GetPlayPath()
    {
        string fileName = CurrentFileName;
        string src = FindVideoFile(fileName);
        if (src == null && UsesLevel3Video)
            src = FindVideoFile("chapter1_level3.mp4");
        if (src == null && !UsesLevel3Video)
            src = FindVideoFile("clear_fog_scatter.mp4");
        if (src == null)
        {
            Debug.LogError("[ClearFogScatterVideo] 找不到视频 " + fileName
                + " streaming=" + Application.streamingAssetsPath
                + " data=" + Application.dataPath);
            return null;
        }

        Debug.Log("[ClearFogScatterVideo] 使用视频 " + src);
        return ToVideoUrl(src);
    }

    static string FindVideoFile(string fileName)
    {
        if (string.IsNullOrEmpty(fileName)) return null;
        string[] roots =
        {
            Application.streamingAssetsPath,
            Path.Combine(Application.dataPath, "StreamingAssets"),
            Path.Combine(Application.dataPath, "videos"),
            Path.Combine(Directory.GetParent(Application.dataPath)?.FullName ?? "", "StreamingAssets"),
        };
        for (int i = 0; i < roots.Length; i++)
        {
            if (string.IsNullOrEmpty(roots[i])) continue;
            string p = Path.Combine(roots[i], fileName);
            if (File.Exists(p) && new FileInfo(p).Length > 1024)
                return p;
        }
        return null;
    }

    static string ToVideoUrl(string path)
    {
        if (string.IsNullOrEmpty(path)) return path;
        if (path.Contains("://")) return path;
        string n = path.Replace("\\", "/");
        if (n.Length >= 2 && n[1] == ':')
            return "file:///" + n;
        if (!n.StartsWith("/"))
            n = "/" + n;
        return "file://" + n;
    }

    void OnDestroy()
    {
        if (player != null)
        {
            player.prepareCompleted -= OnPrepared;
            player.errorReceived -= OnError;
        }
        if (playerB != null)
            playerB.errorReceived -= OnError;
        if (rt != null)
        {
            rt.Release();
            Destroy(rt);
        }
        if (rtB != null)
        {
            rtB.Release();
            Destroy(rtB);
        }
        if (mat != null)
            Destroy(mat);
        if (instance == this)
            instance = null;
    }
}
