// SPDX-License-Identifier: MIT
// Copyright (c) 2026 boom-cube contributors
using System.Collections;
using System.IO;
using DG.Tweening;
using UnityEngine;
using UnityEngine.Networking;

/// <summary>
/// 气氛音频：
/// - 进关卡开始游戏后才播清晨雾床
/// - 视频进度 0~4s：随机 10~20 秒计时，到点播指定音效并触发拖尾
/// - 视频进度 5~8s：另一首音效间隔循环播放
/// - 视频进度 10~15s：得分中段循环（程序生成 FogClearing）
/// - 视频进度 15~30s：夜晚虫鸣氛围（安静夜气 + 时不时虫叫，取代 FogCrest）
/// - 升档加重：短过渡音效 + 拖尾特效
/// </summary>
public class MistyForestAmbientBgm : MonoBehaviour
{
    const string TweenId = "MistyForestPeakLoop";
    const string BedTweenId = "MistyForestBedLoop";
    const float BedVol = 0.48f;
    const float TransitionVol = 0.55f;
    const float PeakLoopVol = 0.62f;
    const float PeakFadeInSec = 2.2f;
    const float BedFadeSec = 1.8f;
    const float TransitionDur = 3.2f;
    const float PeakLoopDur = 32f;
    const float BedLoopDur = 32f;
    const float MidLoopDur = 28f;

    const string Zone04StreamingName = "dawn_fog_zone_0_4.mp3";
    const string Zone04AbsolutePath = @"C:\Users\98511\Videos\Captures\7月24日 (2)\7月24日 (2).mp3";
    const string Zone58StreamingName = "dawn_fog_zone_5_8.mp3";
    const string Zone58AbsolutePath = @"C:\Users\98511\Videos\Captures\7月24日 (2)(1).mp3";
    const string Zone815TweenId = "MistyForestZone815";

    static readonly string[] TransitionNames = { "", "过渡·微启", "过渡·苏醒", "过渡·脉动" };

    public static bool MuteOriginalBgm = false;
    public static int CurrentStage { get; private set; }
    public static bool PeakLoopPlaying { get; private set; }

    static MistyForestAmbientBgm instance;

    AudioSource bedSource;
    AudioSource sfxSource;
    AudioSource loopSource;
    AudioSource zone04Source;
    AudioSource zone58Source;
    AudioSource zone815Source;
    AudioClip bedLoopClip;
    AudioClip[] transitionClips = new AudioClip[4]; // 1~3
    AudioClip peakLoopClip;
    AudioClip zone04Clip;
    AudioClip zone58Clip;
    AudioClip zone815Clip;
    bool loading;
    bool allReady;
    bool gameplayActive;
    bool pendingGameplayStart;
    int transitionCount;

    // 视频进度 0~4s：随机 10~20 秒计时，到时播一次指定音效
    const float Zone04Min = 0f;
    const float Zone04Max = 4f;
    const float Zone04Vol = 0.58f;
    float nextZone04At = -1f;

    // 视频进度 5~8s：另一首音效，间隔循环播放
    const float Zone58Min = 5f;
    const float Zone58Max = 8f;
    const float Zone58Vol = 0.58f;
    float nextZone58At = -1f;

    // 视频进度 10~15s：得分中段新曲
    const float Zone815Min = 10f;
    const float Zone815Max = 15f;
    const float Zone815Vol = 0.60f;
    bool zone815Active;

    // 视频进度 15~30s：夜晚虫鸣氛围
    const float Zone15PlusVol = 0.72f;

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
    static void Bootstrap()
    {
        if (instance != null) return;
        var go = new GameObject("MistyForestAmbientBgm");
        Object.DontDestroyOnLoad(go);
        instance = go.AddComponent<MistyForestAmbientBgm>();
    }

    void Start()
    {
        // 只预加载，不播；等进关卡开始游戏再 NotifyGameplayStarted
        EnsureSources();
        if (!allReady && !loading)
            StartCoroutine(GenerateAllAsync());
    }

    /// <summary>关卡开始游戏时调用：才开雾床 / 0~4 音效。</summary>
    public static void NotifyGameplayStarted()
    {
        if (!LevelAtmosphereGate.UsesDawnFogAtmosphere)
        {
            NotifyGameplayEnded();
            return;
        }
        if (instance == null) Bootstrap();
        instance?.OnGameplayStarted();
    }

    /// <summary>失败 / 胜利 / 关卡结束：停掉全部雾林气氛音乐。</summary>
    public static void NotifyGameplayEnded()
    {
        instance?.StopAllAmbient();
    }

    void OnGameplayStarted()
    {
        gameplayActive = true;
        pendingGameplayStart = true;
        SilenceOriginalBgm();
        nextZone04At = -1f;
        nextZone58At = -1f;

        if (!allReady)
        {
            if (!loading)
                StartCoroutine(GenerateAllAsync());
            return;
        }

        pendingGameplayStart = false;
        StartBedLoop();
        Debug.Log("[MistyForestAmbientBgm] 开始游戏 → 雾床启动");
    }

    void StopAllAmbient()
    {
        gameplayActive = false;
        pendingGameplayStart = false;
        PeakLoopPlaying = false;
        zone815Active = false;
        CurrentStage = 0;
        nextZone04At = float.PositiveInfinity;
        nextZone58At = float.PositiveInfinity;

        DOTween.Kill(TweenId);
        DOTween.Kill(BedTweenId);
        DOTween.Kill(Zone815TweenId);

        StopSrc(bedSource);
        StopSrc(sfxSource);
        StopSrc(loopSource);
        StopSrc(zone04Source);
        StopSrc(zone58Source);
        StopSrc(zone815Source);

        Debug.Log("[MistyForestAmbientBgm] 游戏结束 → 气氛音乐已停");
    }

    static void StopSrc(AudioSource src)
    {
        if (src == null) return;
        src.Stop();
        src.volume = 0f;
        src.clip = null;
    }

    static void SilenceOriginalBgm()
    {
        if (!MuteOriginalBgm) return;
        AtmosphereProxy.FadeMasterVolume(0f, 0.05f);
    }

    IEnumerator GenerateAllAsync()
    {
        loading = true;

        yield return null;
        bedLoopClip = MistyForestAmbientGen.GenerateDawnFogBed(BedLoopDur);
        Debug.Log("[MistyForestAmbientBgm] 清晨雾床 8-bit ambient 已生成");

        for (int s = 1; s <= 3; s++)
        {
            yield return null;
            transitionClips[s] = MistyForestAmbientGen.GenerateTransition(s, TransitionDur);
            Debug.Log($"[MistyForestAmbientBgm] 过渡音效 {s} {TransitionNames[s]}");
            yield return null;
        }

        yield return LoadZone04Clip();
        yield return LoadZone58Clip();

        // 10~15 / 15~30：弃用旧 StreamingAssets MP3，改用新预设程序生成
        yield return null;
        zone815Clip = BuildScoreMidClip();
        Debug.Log("[MistyForestAmbientBgm] 10~15s 中段循环已重配: FogClearing");

        yield return null;
        peakLoopClip = BuildScorePeakClip();
        Debug.Log("[MistyForestAmbientBgm] 15~30s 已重配: 夜晚虫鸣 NightInsectBed");

        if (peakLoopClip == null)
        {
            peakLoopClip = MistyForestAmbientGen.GenerateNightInsectBed(PeakLoopDur);
            Debug.Log("[MistyForestAmbientBgm] 高潮循环回退 NightInsectBed");
        }

        allReady = true;
        loading = false;

        if (pendingGameplayStart || gameplayActive)
        {
            pendingGameplayStart = false;
            StartBedLoop();
        }
    }

    static AudioClip BuildScoreMidClip()
    {
        var settings = MitProceduralMusicGen.Settings.Default(MitProceduralMusicGen.Preset.FogClearing);
        settings.durationSec = MidLoopDur;
        settings.seed = 20260802;
        settings.prompt = "clear soft puzzle pad calm";
        return MitProceduralMusicGen.GenerateClip(settings, "ScoreMid_FogClearing_v1");
    }

    static AudioClip BuildScorePeakClip()
    {
        // 15~30：夜晚虫鸣（安静底噪 + 稀疏蟋蟀/虫叫），不再用 FogCrest 旋律曲
        return MistyForestAmbientGen.GenerateNightInsectBed(PeakLoopDur);
    }

    IEnumerator LoadZone04Clip()
    {
        yield return LoadMp3Clip(
            ResolvePath(Zone04StreamingName, Zone04AbsolutePath),
            "DawnFog_Zone0_4",
            clip => zone04Clip = clip,
            "0~4s");
    }

    IEnumerator LoadZone58Clip()
    {
        yield return LoadMp3Clip(
            ResolvePath(Zone58StreamingName, Zone58AbsolutePath),
            "DawnFog_Zone5_8",
            clip => zone58Clip = clip,
            "5~8s");
    }

    // 旧 8~15 / >15 MP3 加载已废弃（保留空壳避免外部引用编译断）
    IEnumerator LoadZone815Clip()
    {
        zone815Clip = BuildScoreMidClip();
        yield break;
    }

    IEnumerator LoadZone15PlusClip()
    {
        peakLoopClip = BuildScorePeakClip();
        yield break;
    }

    IEnumerator LoadMp3Clip(string path, string clipName, System.Action<AudioClip> assign, string label)
    {
        if (string.IsNullOrEmpty(path))
        {
            Debug.LogWarning($"[MistyForestAmbientBgm] 未找到 {label} 氛围 MP3");
            yield break;
        }

        string url = path.StartsWith("file:", System.StringComparison.OrdinalIgnoreCase)
            ? path
            : "file:///" + path.Replace("\\", "/");

        using (UnityWebRequest req = UnityWebRequestMultimedia.GetAudioClip(url, AudioType.MPEG))
        {
            yield return req.SendWebRequest();
#if UNITY_2020_2_OR_NEWER
            bool ok = req.result == UnityWebRequest.Result.Success;
#else
            bool ok = !req.isNetworkError && !req.isHttpError;
#endif
            if (!ok)
            {
                Debug.LogWarning($"[MistyForestAmbientBgm] 加载 {label} MP3 失败: " + req.error + " @ " + path);
                yield break;
            }

            AudioClip clip = DownloadHandlerAudioClip.GetContent(req);
            if (clip != null)
            {
                clip.name = clipName;
                assign(clip);
                Debug.Log($"[MistyForestAmbientBgm] {label} 氛围 MP3 已加载: " + path);
            }
        }
    }

    static string ResolvePath(string streamingName, string absolutePath)
    {
        string streaming = Path.Combine(Application.streamingAssetsPath, streamingName);
        if (File.Exists(streaming))
            return streaming;
        if (File.Exists(absolutePath))
            return absolutePath;
        return null;
    }

    void Update()
    {
        TickZone04Sfx();
        TickZone58Sfx();
        TickZone815Music();
    }

    void TickZone04Sfx()
    {
        if (!gameplayActive || !allReady || zone04Clip == null || zone815Active || PeakLoopPlaying)
            return;

        float vt = ClearFogScatterVideo.CurrentTime;
        bool inZone = vt >= Zone04Min && vt < Zone04Max;
        if (!inZone)
        {
            nextZone04At = -1f;
            return;
        }

        if (nextZone04At < 0f)
            nextZone04At = Time.unscaledTime + Random.Range(10f, 20f);

        if (Time.unscaledTime < nextZone04At)
            return;

        PlayZone04Clip();
        nextZone04At = Time.unscaledTime + Random.Range(10f, 20f);
    }

    void TickZone58Sfx()
    {
        if (!gameplayActive || !allReady || zone58Clip == null || zone815Active || PeakLoopPlaying)
            return;

        // 进度 5~8 秒（不含 8）：间隔循环播放
        float vt = ClearFogScatterVideo.CurrentTime;
        bool inZone = vt >= Zone58Min && vt < Zone58Max;
        if (!inZone)
        {
            nextZone58At = -1f;
            return;
        }

        if (nextZone58At < 0f)
            nextZone58At = Time.unscaledTime + Random.Range(10f, 20f);

        if (Time.unscaledTime < nextZone58At)
            return;

        PlayZone58Clip();
        nextZone58At = Time.unscaledTime + Random.Range(10f, 20f);
    }

    void TickZone815Music()
    {
        if (!gameplayActive || !allReady || zone815Clip == null)
            return;

        float vt = ClearFogScatterVideo.CurrentTime;
        bool inZone = !PeakLoopPlaying && vt >= Zone815Min && vt < Zone815Max;

        if (inZone)
        {
            if (!zone815Active)
                EnterZone815();
        }
        else if (zone815Active)
        {
            ExitZone815(restoreBed: !PeakLoopPlaying);
        }
    }

    void EnterZone815()
    {
        EnsureSources();
        zone815Active = true;
        nextZone04At = -1f;
        nextZone58At = -1f;

        // 只播中段新曲：关掉床与区间点播
        FadeBed(0f, 0.7f);
        if (zone04Source != null && zone04Source.isPlaying) zone04Source.Stop();
        if (zone58Source != null && zone58Source.isPlaying) zone58Source.Stop();

        zone815Source.clip = zone815Clip;
        zone815Source.loop = true;
        zone815Source.volume = 0f;
        if (!zone815Source.isPlaying)
            zone815Source.Play();

        DOTween.Kill(Zone815TweenId);
        DOTween.To(() => zone815Source.volume, v => zone815Source.volume = v, Zone815Vol, 1.0f)
            .SetEase(Ease.InOutSine)
            .SetUpdate(true)
            .SetId(Zone815TweenId);

        Debug.Log("[MistyForestAmbientBgm] 进入 10~15s → 得分中段 FogClearing");
    }

    void ExitZone815(bool restoreBed)
    {
        zone815Active = false;
        DOTween.Kill(Zone815TweenId);
        if (zone815Source != null)
        {
            AudioSource src = zone815Source;
            DOTween.To(() => src.volume, v => src.volume = v, 0f, 0.7f)
                .SetEase(Ease.InOutSine)
                .SetUpdate(true)
                .SetId(Zone815TweenId)
                .OnComplete(() =>
                {
                    if (src != null)
                        src.Stop();
                });
        }

        if (restoreBed)
        {
            if (bedSource != null && !bedSource.isPlaying && bedLoopClip != null)
            {
                bedSource.clip = bedLoopClip;
                bedSource.loop = true;
                bedSource.Play();
            }
            FadeBed(BedVol, BedFadeSec);
        }

        Debug.Log("[MistyForestAmbientBgm] 离开 10~15s");
    }

    void PlayZone04Clip()
    {
        EnsureSources();
        if (zone04Source == null || zone04Clip == null || zone815Active)
            return;

        zone04Source.Stop();
        zone04Source.clip = zone04Clip;
        zone04Source.loop = false;
        zone04Source.volume = Zone04Vol;
        zone04Source.pitch = 1f;
        zone04Source.Play();

        AtmosphereOverlayFx.PlayBurst();
    }

    void PlayZone58Clip()
    {
        EnsureSources();
        if (zone58Source == null || zone58Clip == null || zone815Active)
            return;

        zone58Source.Stop();
        zone58Source.clip = zone58Clip;
        zone58Source.loop = false;
        zone58Source.volume = Zone58Vol;
        zone58Source.pitch = 1f;
        zone58Source.Play();
    }

    /// <summary>每次消除升气氛：过渡音效 + 拖尾特效。</summary>
    public static void OnClearRise()
    {
        if (!LevelAtmosphereGate.UsesDawnFogAtmosphere) return;
        if (instance == null) Bootstrap();
        instance?.PlayTransitionOnRise();
    }

    public static void PlayOnFirstClear() => OnClearRise();

    /// <summary>视频进入 14↔27 循环动效：加重循环 BGM + 拖尾。</summary>
    public static void EnterPeakLoop()
    {
        if (!LevelAtmosphereGate.UsesDawnFogAtmosphere) return;
        if (instance == null) Bootstrap();
        instance?.StartPeakLoopMusic();
    }

    /// <summary>退出最高档循环动效：循环 BGM 淡出，回清晨雾床。</summary>
    public static void ExitPeakLoop()
    {
        if (instance == null) return;
        instance.StopPeakLoopMusic();
    }

    void PlayTransitionOnRise()
    {
        SilenceOriginalBgm();

        // 已在最高档循环：不再升气氛 / 拖尾
        if (PeakLoopPlaying)
            return;

        if (!allReady && !loading)
            StartCoroutine(GenerateThenTransition());
        else if (!allReady)
            StartCoroutine(WaitReadyThenTransition());
        else
            DoPlayTransition();
    }

    IEnumerator GenerateThenTransition()
    {
        yield return GenerateAllAsync();
        DoPlayTransition();
    }

    IEnumerator WaitReadyThenTransition()
    {
        float t = 0f;
        while (!allReady && t < 12f)
        {
            t += Time.unscaledDeltaTime;
            yield return null;
        }
        if (allReady)
            DoPlayTransition();
    }

    void DoPlayTransition()
    {
        EnsureSources();
        transitionCount = Mathf.Min(transitionCount + 1, 3);
        CurrentStage = transitionCount;

        AudioClip clip = transitionClips[transitionCount];
        if (clip == null)
            clip = MistyForestAmbientGen.GenerateTransition(transitionCount, TransitionDur);

        sfxSource.Stop();
        sfxSource.clip = clip;
        sfxSource.loop = false;
        sfxSource.volume = TransitionVol;
        sfxSource.Play();

        // 加重同时：P 键同款拖尾
        AtmosphereOverlayFx.PlayBurst();

        SyncAtmosphereMusicLevel(CurrentStage);
        Debug.Log($"[MistyForestAmbientBgm] 气氛加重 {CurrentStage}/3 {TransitionNames[CurrentStage]} + 拖尾");
    }

    void StartBedLoop()
    {
        EnsureSources();
        if (bedLoopClip == null)
            bedLoopClip = MistyForestAmbientGen.Generate(1, BedLoopDur);

        if (PeakLoopPlaying)
            return;
        if (zone815Active)
            return;

        bedSource.clip = bedLoopClip;
        bedSource.loop = true;
        if (!bedSource.isPlaying)
        {
            bedSource.volume = 0f;
            bedSource.Play();
        }

        DOTween.Kill(BedTweenId);
        DOTween.To(() => bedSource.volume, v => bedSource.volume = v, BedVol, BedFadeSec)
            .SetEase(Ease.InOutSine)
            .SetUpdate(true)
            .SetId(BedTweenId);

        if (CurrentStage < 1)
            CurrentStage = 1;
        SyncAtmosphereMusicLevel(CurrentStage);
        Debug.Log("[MistyForestAmbientBgm] 清晨雾床循环开始");
    }

    void FadeBed(float targetVol, float dur)
    {
        if (bedSource == null) return;
        DOTween.Kill(BedTweenId);
        DOTween.To(() => bedSource.volume, v => bedSource.volume = v, targetVol, dur)
            .SetEase(Ease.InOutSine)
            .SetUpdate(true)
            .SetId(BedTweenId)
            .OnComplete(() =>
            {
                if (bedSource == null) return;
                if (targetVol <= 0.001f)
                    bedSource.Pause();
            });
    }

    void StartPeakLoopMusic()
    {
        SilenceOriginalBgm();
        if (PeakLoopPlaying)
            return;

        if (!allReady && !loading)
            StartCoroutine(GenerateThenPeak());
        else if (!allReady)
            StartCoroutine(WaitReadyThenPeak());
        else
            DoStartPeakLoop();
    }

    IEnumerator GenerateThenPeak()
    {
        yield return GenerateAllAsync();
        DoStartPeakLoop();
    }

    IEnumerator WaitReadyThenPeak()
    {
        float t = 0f;
        while (!allReady && t < 12f)
        {
            t += Time.unscaledDeltaTime;
            yield return null;
        }
        if (allReady)
            DoStartPeakLoop();
    }

    void DoStartPeakLoop()
    {
        EnsureSources();
        if (peakLoopClip == null)
            peakLoopClip = MistyForestAmbientGen.GenerateNightInsectBed(PeakLoopDur);

        // 雾床 / 0~8 点播 / 10~15 中段 全部让路 → 只播夜晚虫鸣
        if (zone815Active)
            ExitZone815(restoreBed: false);
        FadeBed(0f, 1.0f);
        nextZone04At = float.PositiveInfinity;
        nextZone58At = float.PositiveInfinity;

        if (sfxSource != null && sfxSource.isPlaying)
        {
            DOTween.To(() => sfxSource.volume, v => sfxSource.volume = v, 0f, 0.8f)
                .SetUpdate(true)
                .OnComplete(() =>
                {
                    if (sfxSource != null)
                        sfxSource.Stop();
                });
        }

        loopSource.clip = peakLoopClip;
        loopSource.loop = true;
        loopSource.volume = 0f;
        if (!loopSource.isPlaying)
            loopSource.Play();

        DOTween.Kill(TweenId);
        DOTween.To(() => loopSource.volume, v => loopSource.volume = v, Zone15PlusVol, PeakFadeInSec)
            .SetEase(Ease.InOutSine)
            .SetUpdate(true)
            .SetId(TweenId);

        PeakLoopPlaying = true;
        CurrentStage = 4;
        SyncAtmosphereMusicLevel(4);
        Debug.Log("[MistyForestAmbientBgm] 15~30s → 夜晚虫鸣 NightInsectBed");
    }

    void StopPeakLoopMusic()
    {
        if (!PeakLoopPlaying && (loopSource == null || !loopSource.isPlaying))
        {
            PeakLoopPlaying = false;
            return;
        }

        PeakLoopPlaying = false;
        DOTween.Kill(TweenId);
        if (loopSource != null)
        {
            AudioSource src = loopSource;
            DOTween.To(() => src.volume, v => src.volume = v, 0f, 1.0f)
                .SetEase(Ease.InOutSine)
                .SetUpdate(true)
                .SetId(TweenId)
                .OnComplete(() =>
                {
                    if (src == null) return;
                    src.Stop();
                    src.volume = 0f;
                });
        }

        if (CurrentStage > 3)
            CurrentStage = 3;
        SyncAtmosphereMusicLevel(CurrentStage);

        // 回到清晨雾床
        if (bedSource != null)
        {
            if (!bedSource.isPlaying && bedLoopClip != null)
            {
                bedSource.clip = bedLoopClip;
                bedSource.loop = true;
                bedSource.Play();
            }
            FadeBed(BedVol, BedFadeSec);
        }

        Debug.Log("[MistyForestAmbientBgm] 退出最高档 → 回清晨雾床");
    }

    static void SyncAtmosphereMusicLevel(int stage)
    {
        stage = Mathf.Clamp(stage, 0, 4);
        if (FourStemMusicController4.Instance != null)
            FourStemMusicController4.Instance.SetMusicLevel(stage);
        else if (FourStemMusicController.Instance != null)
            FourStemMusicController.Instance.SetMusicLevel(stage);
    }

    void EnsureSources()
    {
        if (bedSource == null)
        {
            bedSource = CreateSource();
            bedSource.loop = true;
            bedSource.priority = 72;
        }
        if (sfxSource == null)
        {
            sfxSource = CreateSource();
            sfxSource.loop = false;
            sfxSource.priority = 48;
        }
        if (loopSource == null)
        {
            loopSource = CreateSource();
            loopSource.loop = true;
            loopSource.priority = 64;
        }
        if (zone04Source == null)
        {
            zone04Source = CreateSource();
            zone04Source.loop = false;
            zone04Source.priority = 42;
        }
        if (zone58Source == null)
        {
            zone58Source = CreateSource();
            zone58Source.loop = false;
            zone58Source.priority = 41;
        }
        if (zone815Source == null)
        {
            zone815Source = CreateSource();
            zone815Source.loop = true;
            zone815Source.priority = 50;
        }
    }

    AudioSource CreateSource()
    {
        var src = gameObject.AddComponent<AudioSource>();
        src.playOnAwake = false;
        src.loop = false;
        src.spatialBlend = 0f;
        src.volume = 0f;
        return src;
    }

    void OnDestroy()
    {
        DOTween.Kill(TweenId);
        DOTween.Kill(BedTweenId);
        DOTween.Kill(Zone815TweenId);
        for (int i = 1; i <= 3; i++)
        {
            if (transitionClips[i] != null)
            {
                Object.Destroy(transitionClips[i]);
                transitionClips[i] = null;
            }
        }
        if (bedLoopClip != null)
        {
            Object.Destroy(bedLoopClip);
            bedLoopClip = null;
        }
        if (peakLoopClip != null)
        {
            Object.Destroy(peakLoopClip);
            peakLoopClip = null;
        }
        if (zone04Clip != null)
        {
            Object.Destroy(zone04Clip);
            zone04Clip = null;
        }
        if (zone58Clip != null)
        {
            Object.Destroy(zone58Clip);
            zone58Clip = null;
        }
        if (zone815Clip != null)
        {
            Object.Destroy(zone815Clip);
            zone815Clip = null;
        }
        if (instance == this)
            instance = null;
    }
}
