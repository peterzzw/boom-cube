// SPDX-License-Identifier: MIT
// Copyright (c) 2026 boom-cube contributors
using System.Collections;
using System.Collections.Generic;
using System.IO;
using UnityEngine;
using UnityEngine.Networking;

/// <summary>
/// 无限模式下落方案 BGM。
/// 方案1：FallingShapesSymphony（经典·档2）；方案2：BlockPartyShuffle（经典·档4）；
/// 方案3：Aug13Continuous（连续·档4）；方案4：Aug15Scheme4（经典·档3）。
/// 开局后台预加载全部曲目；播完自动切下一方案（速度档随之对应）。
/// </summary>
public class EndlessClassicBgm : MonoBehaviour
{
    public static EndlessClassicBgm Instance { get; private set; }

    const float Volume = 0.55f;

    /// <summary>歌曲播放速率固定 1 倍。</summary>
    public static float PlaybackPitch => 1f;

    // 兼容旧 HUD 常量名
    public const float PitchMin = 0.25f;
    public const float PitchMax = 1f;

    struct TrackInfo
    {
        public string streamingRel;
        public string absoluteFallback;
        public string clipName;
    }

    static readonly Dictionary<int, TrackInfo> TracksByScheme = new Dictionary<int, TrackInfo>
    {
        {
            1, new TrackInfo
            {
                streamingRel = "music/FallingShapesSymphony.mp3",
                absoluteFallback = @"d:\360Downloads\Falling Shapes Symphony (1).mp3",
                clipName = "FallingShapesSymphony"
            }
        },
        {
            2, new TrackInfo
            {
                streamingRel = "music/BlockPartyShuffle.mp3",
                absoluteFallback = @"d:\360Downloads\Block Party Shuffle (2).mp3",
                clipName = "BlockPartyShuffle"
            }
        },
        {
            3, new TrackInfo
            {
                streamingRel = "music/Aug13Continuous.mp3",
                absoluteFallback = @"d:\project\ai\test\8月13日 (1).mp3",
                clipName = "Aug13Continuous"
            }
        },
        {
            4, new TrackInfo
            {
                streamingRel = "music/Aug15Scheme4.mp3",
                absoluteFallback = @"d:\project\ai\test\8月15日(1).mp3",
                clipName = "Aug15Scheme4"
            }
        }
    };

    AudioSource source;
    readonly Dictionary<int, AudioClip> clipCache = new Dictionary<int, AudioClip>();
    readonly HashSet<int> loadingSchemes = new HashSet<int>();
    int activeScheme = -1;
    int pendingPlayScheme = -1;
    bool wantPlay;
    /// <summary>本段已真正开播过，避免加载间隙误触发「播完切歌」。</summary>
    bool trackStarted;
    bool advancing;
    bool preloadStarted;
    Coroutine preloadCo;

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
    static void Bootstrap()
    {
        Ensure().StartPreloadAll();
    }

    public static EndlessClassicBgm Ensure()
    {
        if (Instance != null) return Instance;
        var go = new GameObject(nameof(EndlessClassicBgm));
        DontDestroyOnLoad(go);
        Instance = go.AddComponent<EndlessClassicBgm>();
        return Instance;
    }

    void Awake()
    {
        if (Instance != null && Instance != this)
        {
            Destroy(gameObject);
            return;
        }
        Instance = this;
        source = gameObject.AddComponent<AudioSource>();
        source.playOnAwake = false;
        source.loop = false;
        source.volume = Volume;
        source.pitch = PlaybackPitch;
        source.spatialBlend = 0f;
    }

    void Start()
    {
        StartPreloadAll();
    }

    /// <summary>进无限 / 开局：后台慢慢把全部曲目载入内存。</summary>
    public static void PreloadAll()
    {
        Ensure().StartPreloadAll();
    }

    void StartPreloadAll()
    {
        if (preloadStarted) return;
        preloadStarted = true;
        if (preloadCo != null)
            StopCoroutine(preloadCo);
        preloadCo = StartCoroutine(PreloadAllRoutine());
    }

    IEnumerator PreloadAllRoutine()
    {
        var ids = new List<int>(TracksByScheme.Keys);
        ids.Sort();
        for (int i = 0; i < ids.Count; i++)
        {
            int schemeId = ids[i];
            if (clipCache.ContainsKey(schemeId) && clipCache[schemeId] != null)
                continue;
            yield return LoadClipIntoCache(schemeId);
            // 曲与曲之间让一帧，避免开局尖刺卡顿
            yield return null;
        }
        preloadCo = null;
        Debug.Log("[EndlessClassicBgm] 全部曲目预加载完成，共 " + clipCache.Count + " 首");
    }

    public static void ApplyPitchFromTier()
    {
        Ensure().ApplyPitchNow();
    }

    void ApplyPitchNow()
    {
        if (source != null)
            source.pitch = PlaybackPitch;
    }

    void OnDestroy()
    {
        if (Instance == this) Instance = null;
    }

    void Update()
    {
        if (!wantPlay || advancing) return;
        if (source == null) return;
        if (!trackStarted || activeScheme < 0 || source.clip == null) return;
        if (source.isPlaying) return;

        // 曲目自然播完 → 切下一方案（速度同步）
        advancing = true;
        wantPlay = false;
        trackStarted = false;
        EndlessMode.AdvanceFallSchemeOnTrackEnd();
        advancing = false;
    }

    /// <summary>开打后按当前方案播 BGM（经典/连续方案都播）。</summary>
    public static void SyncWithFallMode()
    {
        var bgm = Ensure();
        bgm.StartPreloadAll();
        if (!EndlessMode.Active)
        {
            bgm.StopInternal();
            return;
        }
        bgm.PlayForScheme(EndlessMode.FallScheme);
    }

    public static void Stop()
    {
        if (Instance != null)
            Instance.StopInternal();
    }

    void PlayForScheme(int schemeId)
    {
        if (!TracksByScheme.ContainsKey(schemeId))
            schemeId = 1;

        wantPlay = true;
        advancing = false;
        pendingPlayScheme = schemeId;

        if (clipCache.TryGetValue(schemeId, out AudioClip cached) && cached != null)
        {
            PlayClip(schemeId, cached);
            return;
        }

        // 尚未预载完：优先拉这一首，载完立刻播
        if (!loadingSchemes.Contains(schemeId))
            StartCoroutine(LoadAndPlay(schemeId));
    }

    void PlayClip(int schemeId, AudioClip c)
    {
        if (source == null || c == null) return;
        if (pendingPlayScheme >= 0 && schemeId != pendingPlayScheme)
            return;
        // 同曲且仍在播：不打断
        if (activeScheme == schemeId && source.isPlaying && source.clip == c)
            return;

        source.clip = c;
        source.volume = Volume;
        source.pitch = PlaybackPitch;
        source.loop = false;
        source.time = 0f;
        source.Play();
        activeScheme = schemeId;
        trackStarted = true;
        wantPlay = true;
        pendingPlayScheme = schemeId;
    }

    void StopInternal()
    {
        wantPlay = false;
        trackStarted = false;
        advancing = false;
        pendingPlayScheme = -1;
        activeScheme = -1;
        if (source != null && source.isPlaying)
            source.Stop();
    }

    IEnumerator LoadAndPlay(int schemeId)
    {
        yield return LoadClipIntoCache(schemeId);
        if (wantPlay && pendingPlayScheme == schemeId &&
            clipCache.TryGetValue(schemeId, out AudioClip ready) && ready != null)
        {
            PlayClip(schemeId, ready);
            Debug.Log("[EndlessClassicBgm] 方案" + schemeId + " 已播放（按需加载）");
        }
    }

    IEnumerator LoadClipIntoCache(int schemeId)
    {
        if (clipCache.TryGetValue(schemeId, out AudioClip existing) && existing != null)
            yield break;
        if (loadingSchemes.Contains(schemeId))
        {
            while (loadingSchemes.Contains(schemeId))
                yield return null;
            yield break;
        }
        if (!TracksByScheme.TryGetValue(schemeId, out TrackInfo info))
            yield break;

        loadingSchemes.Add(schemeId);
        string path = ResolvePath(info);
        if (string.IsNullOrEmpty(path))
        {
            Debug.LogWarning("[EndlessClassicBgm] 未找到方案" + schemeId + " 曲目: " + info.streamingRel);
            loadingSchemes.Remove(schemeId);
            yield break;
        }

        string url = path.StartsWith("file:", System.StringComparison.OrdinalIgnoreCase)
            ? path
            : "file:///" + path.Replace("\\", "/");

        using (UnityWebRequest req = UnityWebRequestMultimedia.GetAudioClip(url, AudioType.MPEG))
        {
            var handler = req.downloadHandler as DownloadHandlerAudioClip;
            if (handler != null)
            {
                // 完整解码进内存，切换时不流式读盘
                handler.streamAudio = false;
                handler.compressed = false;
            }

            yield return req.SendWebRequest();
            bool ok = req.result == UnityWebRequest.Result.Success;
            if (!ok)
            {
                Debug.LogWarning("[EndlessClassicBgm] 加载失败: " + req.error + " @ " + path);
                loadingSchemes.Remove(schemeId);
                yield break;
            }

            AudioClip clip = DownloadHandlerAudioClip.GetContent(req);
            if (clip != null)
            {
                clip.name = info.clipName;
                clipCache[schemeId] = clip;
                Debug.Log("[EndlessClassicBgm] 已缓存方案" + schemeId + ": " + info.clipName);
            }
        }

        loadingSchemes.Remove(schemeId);
    }

    static string ResolvePath(TrackInfo info)
    {
        string streaming = Path.Combine(Application.streamingAssetsPath, info.streamingRel);
        if (File.Exists(streaming))
            return streaming;
        if (!string.IsNullOrEmpty(info.absoluteFallback) && File.Exists(info.absoluteFallback))
            return info.absoluteFallback;
        return null;
    }
}
