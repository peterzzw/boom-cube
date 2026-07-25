// SPDX-License-Identifier: MIT
// Copyright (c) 2026 boom-cube contributors
using System.Collections;
using System.IO;
using System.Text;
using UnityEngine;
using UnityEngine.UI;
using UnityEngine.Video;

/// <summary>
/// 背景视频「时长额度」播放（无下落/倒退）：
/// - 开局停在 1s
/// - 每次消除 +1s 可播时长
/// - 有剩余额度就往后播，额度用尽则暂停
/// - 累计可播超过 14s 后：进入 14↔27 自循环，之后消除不再推进度 / 升气氛
/// </summary>
public class ClearFogScatterVideo : MonoBehaviour
{
    const string FileName = "clear_fog_scatter.mp4";
    const string CacheName = "boomcube_clear_fog_scatter.mp4";

    const float StartTime = 1f;
    const float ClearBonusSec = 1f;
    const float PeakLoopStart = 14f;
    const float PeakLoopEnd = 30f;
    const float PeakLoopWrapAt = 27f;
    const float PeakLoopPrepAt = 25f;

    static ClearFogScatterVideo instance;

    VideoPlayer player;
    VideoPlayer playerB;
    RenderTexture rt;
    RenderTexture rtB;
    MeshRenderer quadMr;
    Material mat;
    bool ready;
    string playUrl;

    float allowedEndTime = StartTime;
    /// <summary>消除次数累计（每次 +1s）。</summary>
    int clearRiseCount;
    bool playingWithCredit;
    bool peakLooping;
    bool standbyReady;
    bool standbyPreparing;
    Coroutine standbyPrepRoutine;
    float peakLoopEndActual = PeakLoopWrapAt;
    bool packageActive;

    Text debugText;
    readonly StringBuilder debugSb = new StringBuilder(128);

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

    public static void PlayOnFirstClear() => AdvanceOnClear();

    /// <summary>是否已进入 14↔27 峰值自循环（此后消除不再推视频额度）。</summary>
    public static bool IsPeakLooping => instance != null && instance.packageActive && instance.peakLooping;

    /// <summary>按关卡开关雾林背景视频；经典 house4 关关闭。</summary>
    public static void SetPackageActive(bool on)
    {
        if (instance == null) Bootstrap();
        instance?.ApplyPackageActive(on);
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
            if (quadMr != null) quadMr.enabled = false;
            if (debugText != null && debugText.transform.parent != null)
                debugText.transform.parent.gameObject.SetActive(false);
            return;
        }

        if (debugText != null && debugText.transform.parent != null)
            debugText.transform.parent.gameObject.SetActive(true);
        if (quadMr != null) quadMr.enabled = true;
        if (!ready)
            SetupHoldAtStart();
    }

    /// <summary>每次消除：视频额度 +1s（峰值循环中无效）。</summary>
    public static void AdvanceOnClear()
    {
        if (instance == null || !instance.packageActive) return;
        instance.AddClearCredit();
    }

    public static void AdvanceOnCombo() => AdvanceOnClear();

    void Start()
    {
        // 等进关 Apply；默认不启动，避免污染第 1 关 house4
        packageActive = false;
    }

    void EnsureDebugUi()
    {
        if (debugText != null) return;

        LevelScorePanel.EnsureVisible();
        if (LevelScorePanel.Instance == null) return;

        Transform scoreRoot = LevelScorePanel.Instance.transform;

        var panelGo = new GameObject("FogVideoDebug", typeof(RectTransform));
        panelGo.transform.SetParent(scoreRoot, false);
        var panelRt = panelGo.GetComponent<RectTransform>();
        panelRt.anchorMin = new Vector2(0f, 1f);
        panelRt.anchorMax = new Vector2(0f, 1f);
        panelRt.pivot = new Vector2(0f, 1f);
        panelRt.anchoredPosition = new Vector2(0f, -88f);
        panelRt.sizeDelta = new Vector2(360f, 150f);
        var bg = panelGo.AddComponent<Image>();
        bg.color = new Color(0f, 0f, 0f, 0.55f);
        bg.raycastTarget = false;

        var textGo = new GameObject("Text", typeof(RectTransform));
        textGo.transform.SetParent(panelGo.transform, false);
        var textRt = textGo.GetComponent<RectTransform>();
        textRt.anchorMin = Vector2.zero;
        textRt.anchorMax = Vector2.one;
        textRt.offsetMin = new Vector2(10f, 6f);
        textRt.offsetMax = new Vector2(-10f, -6f);
        debugText = textGo.AddComponent<Text>();
        Font font = Resources.GetBuiltinResource<Font>("Arial.ttf");
        if (font == null) font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
        debugText.font = font;
        debugText.fontSize = 18;
        debugText.color = new Color(0.7f, 1f, 0.85f, 1f);
        debugText.alignment = TextAnchor.UpperLeft;
        debugText.horizontalOverflow = HorizontalWrapMode.Wrap;
        debugText.verticalOverflow = VerticalWrapMode.Overflow;
        debugText.raycastTarget = false;
    }

    void RefreshDebugUi()
    {
        if (debugText == null)
            EnsureDebugUi();
        if (debugText == null) return;

        if (LevelScorePanel.Instance != null &&
            debugText.transform.parent != null &&
            debugText.transform.parent.parent != LevelScorePanel.Instance.transform)
        {
            debugText = null;
            EnsureDebugUi();
            if (debugText == null) return;
        }

        float t = player != null ? (float)player.time : 0f;
        float len = player != null ? (float)player.length : 0f;
        bool isPlaying = player != null && player.isPlaying;

        debugSb.Length = 0;
        debugSb.Append("FogVideo\n");
        debugSb.Append("t ").Append(t.ToString("0.00"));
        debugSb.Append(" / ").Append(len.ToString("0.00")).Append('\n');
        debugSb.Append("clear ").Append(clearRiseCount)
            .Append(" → allow ").Append(allowedEndTime.ToString("0.00")).Append('\n');
        debugSb.Append(playingWithCredit ? "credit " : "- ");
        debugSb.Append(peakLooping ? "LOOP" : "pause").Append(' ');
        debugSb.Append(isPlaying ? "PLAY" : "STOP");
        if (peakLooping)
        {
            debugSb.Append('\n');
            debugSb.Append("wrap >").Append(PeakLoopWrapAt.ToString("0.#"))
                .Append(" → ").Append(PeakLoopStart.ToString("0.#"));
            debugSb.Append("  stby:").Append(standbyReady ? "OK" : (standbyPreparing ? "prep" : "-"));
        }
        debugText.text = debugSb.ToString();
    }

    IEnumerator BootRoutine()
    {
        yield return null;
        yield return null;
        SetupHoldAtStart();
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
        {
            rt = new RenderTexture(1920, 1080, 0);
            rt.Create();
        }

        if (mat == null)
        {
            Shader sh = Shader.Find("Universal Render Pipeline/Unlit");
            if (sh == null) sh = Shader.Find("Unlit/Texture");
            if (sh == null) sh = Shader.Find("Sprites/Default");
            mat = new Material(sh);
            mat.name = "Video As Texture";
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
        player.url = path;
        playUrl = path;

        player.prepareCompleted -= OnPrepared;
        player.errorReceived -= OnError;
        player.prepareCompleted += OnPrepared;
        player.errorReceived += OnError;

        Debug.Log("[ClearFogScatterVideo] Prepare hold@1s " + path);
        player.Prepare();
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

    void AddClearCredit()
    {
        if (!packageActive) return;

        if (!ready)
        {
            SetupHoldAtStart();
            StartCoroutine(CreditWhenReady());
            return;
        }

        if (peakLooping)
            return; // 自循环中：消除不再推进度

        clearRiseCount++;
        allowedEndTime = StartTime + clearRiseCount * ClearBonusSec;
        if (player.length > 0.1 && allowedEndTime > player.length)
            allowedEndTime = (float)player.length;

        Debug.Log(
            $"[ClearFogScatterVideo] 消除×{clearRiseCount} → 可播至 {allowedEndTime:0.##}s（当前 {player.time:0.##}s）");

        if (allowedEndTime > PeakLoopStart + 0.001f)
        {
            StartPeakLoop();
            return;
        }

        ResumeIfHasCredit();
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
        Debug.Log($"[ClearFogScatterVideo] 额度用尽，停在 {player.time:0.##}s");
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
        Debug.Log($"[ClearFogScatterVideo] 双机位循环：>{PeakLoopWrapAt:0.#}s 切到预卷的 {PeakLoopStart:0.#}s");
    }

    IEnumerator CreditWhenReady()
    {
        float t = 0f;
        while (!ready && t < 5f)
        {
            t += Time.unscaledDeltaTime;
            yield return null;
        }
        if (ready)
            AddClearCredit();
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

        RefreshDebugUi();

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
        double hold = StartTime;
        if (vp.length > 0.1 && hold > vp.length)
            hold = 0;
        vp.time = hold;
        ApplyVideoTex(rt);
        ready = true;
        allowedEndTime = StartTime;
        clearRiseCount = 0;
        playingWithCredit = false;
        peakLooping = false;
        standbyReady = false;
        standbyPreparing = false;
        if (standbyPrepRoutine != null)
        {
            StopCoroutine(standbyPrepRoutine);
            standbyPrepRoutine = null;
        }
        Debug.Log($"[ClearFogScatterVideo] 就绪，停在 {StartTime:0.#}s（仅连消加时长）");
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

    static string GetPlayPath()
    {
        string src = null;
        string a = Path.Combine(Application.streamingAssetsPath, FileName);
        if (File.Exists(a) && new FileInfo(a).Length > 1024) src = a;
        if (src == null)
        {
            string b = Path.Combine(Application.dataPath, "videos", FileName);
            if (File.Exists(b) && new FileInfo(b).Length > 1024) src = b;
        }
        if (src == null) return null;

        string dst = Path.Combine(Path.GetTempPath(), CacheName);
        try
        {
            if (!File.Exists(dst) || new FileInfo(dst).Length != new FileInfo(src).Length)
                File.Copy(src, dst, true);
            return dst;
        }
        catch
        {
            return src;
        }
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
