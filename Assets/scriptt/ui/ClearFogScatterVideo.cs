// SPDX-License-Identifier: MIT
// Copyright (c) 2026 boom-cube contributors
using System;
using System.IO;
using UnityEngine;
using UnityEngine.Video;

/// <summary>
/// 第一次消行：把 clear_fog_scatter.mp4 贴到主相机背景 Quad 上播放，播完停在最后一帧。
/// 先保证能播；暂不考虑深度雾。
/// </summary>
public class ClearFogScatterVideo : MonoBehaviour
{
    const string FileName = "clear_fog_scatter.mp4";

    static ClearFogScatterVideo instance;

    VideoPlayer player;
    RenderTexture rt;
    MeshRenderer quadRenderer;
    Material playMat;
    bool hasPlayed;
    bool hooked;

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
    static void Bootstrap()
    {
        if (instance != null) return;
        var go = new GameObject("ClearFogScatterVideo");
        DontDestroyOnLoad(go);
        instance = go.AddComponent<ClearFogScatterVideo>();
    }

    public static void PlayOnFirstClear()
    {
        if (instance == null) Bootstrap();
        if (instance == null || instance.hasPlayed) return;
        instance.BeginPlay();
    }

    void Start()
    {
        // 预热
        if (FindQuadRenderer() && SetupPlayer())
        {
            if (!player.isPrepared)
                player.Prepare();
        }
    }

    void Update()
    {
        if (!hasPlayed || playMat == null || player == null) return;
        Texture t = player.texture != null ? (Texture)player.texture : rt;
        if (t != null)
            playMat.mainTexture = t;
    }

    void BeginPlay()
    {
        if (hasPlayed) return;

        if (!FindQuadRenderer())
        {
            Debug.LogError("[ClearFogScatterVideo] 找不到主相机下的背景 Quad");
            return;
        }

        if (!SetupPlayer())
        {
            Debug.LogError("[ClearFogScatterVideo] VideoPlayer 初始化失败");
            return;
        }

        hasPlayed = true;
        ApplyPlayMaterial();

        if (!hooked)
        {
            player.prepareCompleted += OnPrepared;
            player.loopPointReached += OnEnded;
            player.errorReceived += OnError;
            hooked = true;
        }

        player.isLooping = false;
        Debug.Log("[ClearFogScatterVideo] Play → " + player.url);

        if (player.isPrepared)
            player.Play();
        else
            player.Prepare();
    }

    bool FindQuadRenderer()
    {
        if (quadRenderer != null) return true;

        Camera cam = Camera.main;
        if (cam == null)
        {
            foreach (var c in FindObjectsOfType<Camera>())
            {
                if (c != null && c.CompareTag("MainCamera"))
                {
                    cam = c;
                    break;
                }
            }
        }
        if (cam == null) return false;

        var fit = cam.GetComponentInChildren<FitQuadToCamera>(true);
        if (fit != null)
            quadRenderer = fit.GetComponent<MeshRenderer>();

        if (quadRenderer == null)
        {
            Transform q = cam.transform.Find("Quad");
            if (q != null)
                quadRenderer = q.GetComponent<MeshRenderer>();
        }

        return quadRenderer != null;
    }

    bool SetupPlayer()
    {
        string url = ResolveUrl();
        if (string.IsNullOrEmpty(url))
        {
            Debug.LogError("[ClearFogScatterVideo] 找不到视频文件 " + FileName
                + "\n请确认存在于 StreamingAssets 或 Assets/videos");
            return false;
        }

        if (rt == null)
        {
            rt = new RenderTexture(1920, 1080, 0)
            {
                name = "FogScatterRT",
                filterMode = FilterMode.Bilinear
            };
            rt.Create();
        }

        if (player == null)
        {
            player = gameObject.AddComponent<VideoPlayer>();
            player.playOnAwake = false;
            player.waitForFirstFrame = true;
            player.skipOnDrop = true;
            player.audioOutputMode = VideoAudioOutputMode.None;
            player.renderMode = VideoRenderMode.RenderTexture;
            player.targetTexture = rt;
            player.source = VideoSource.Url;
        }

        player.url = url;
        player.targetTexture = rt;
        return true;
    }

    void ApplyPlayMaterial()
    {
        if (quadRenderer == null) return;

        if (playMat == null)
        {
            // 最简单：Unlit 贴图，先不管雾
            Shader sh = Shader.Find("Unlit/Texture");
            if (sh == null) sh = Shader.Find("Universal Render Pipeline/Unlit");
            if (sh == null) sh = Shader.Find("Sprites/Default");
            playMat = new Material(sh);
            playMat.name = "FogScatterPlayMat";
        }

        playMat.color = Color.white;
        playMat.mainTexture = rt;
        if (playMat.HasProperty("_BaseMap"))
            playMat.SetTexture("_BaseMap", rt);
        if (playMat.HasProperty("_BaseColor"))
            playMat.SetColor("_BaseColor", Color.white);

        quadRenderer.enabled = true;
        quadRenderer.material = playMat;
    }

    void OnPrepared(VideoPlayer vp)
    {
        Debug.Log("[ClearFogScatterVideo] Prepared " + vp.width + "x" + vp.height);
        if (hasPlayed)
        {
            ApplyPlayMaterial();
            vp.Play();
        }
    }

    void OnEnded(VideoPlayer vp)
    {
        vp.Pause();
        if (vp.frameCount > 1)
            vp.frame = (long)vp.frameCount - 1;
        if (playMat != null && vp.texture != null)
            playMat.mainTexture = vp.texture;
        Debug.Log("[ClearFogScatterVideo] 停在最后一帧");
    }

    void OnError(VideoPlayer vp, string msg)
    {
        Debug.LogError("[ClearFogScatterVideo] " + msg + "\nurl=" + vp.url);
    }

    static string ResolveUrl()
    {
        string source = null;
        string a = Path.Combine(Application.streamingAssetsPath, FileName);
        if (File.Exists(a) && new FileInfo(a).Length > 1024)
            source = a;
        else
        {
            string b = Path.Combine(Application.dataPath, "videos", FileName);
            if (File.Exists(b) && new FileInfo(b).Length > 1024)
                source = b;
        }

        if (source == null) return null;

        // Windows Media Foundation 无法正确打开带 %20 的 file URI（会报 empty file）。
        // 工程路径含空格时，复制到无空格缓存目录再播。
        try
        {
            string cacheDir = Application.temporaryCachePath;
            Directory.CreateDirectory(cacheDir);
            string cached = Path.Combine(cacheDir, FileName);
            var srcInfo = new FileInfo(source);
            bool needCopy = !File.Exists(cached) || new FileInfo(cached).Length != srcInfo.Length;
            if (needCopy)
                File.Copy(source, cached, true);

            if (File.Exists(cached) && new FileInfo(cached).Length > 1024)
            {
                Debug.Log("[ClearFogScatterVideo] use cache: " + cached);
                return cached.Replace('\\', '/');
            }
        }
        catch (Exception e)
        {
            Debug.LogWarning("[ClearFogScatterVideo] cache copy failed: " + e.Message);
        }

        // 回退：直接本地路径（不要 AbsoluteUri / %20）
        return source.Replace('\\', '/');
    }

    void OnDestroy()
    {
        if (player != null)
        {
            player.prepareCompleted -= OnPrepared;
            player.loopPointReached -= OnEnded;
            player.errorReceived -= OnError;
        }
        if (rt != null)
        {
            rt.Release();
            Destroy(rt);
        }
        if (playMat != null)
            Destroy(playMat);
    }
}
