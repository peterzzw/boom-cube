// SPDX-License-Identifier: MIT
// Copyright (c) 2026 boom-cube contributors
using System;
using System.IO;
using UnityEngine;
using UnityEngine.UI;
using UnityEngine.Video;

/// <summary>
/// 第一次消行：全屏 RawImage 播雾散射视频当背景（URP 下比贴 Quad 材质稳）。
/// 视频先拷到 C:\Users\...\Temp\ 无空格路径，避免 WMF empty file。
/// </summary>
public class ClearFogScatterVideo : MonoBehaviour
{
    const string FileName = "clear_fog_scatter.mp4";
    const string CacheFileName = "boomcube_clear_fog_scatter.mp4";

    static ClearFogScatterVideo instance;

    VideoPlayer player;
    RenderTexture rt;
    Canvas canvas;
    RawImage rawImage;
    MeshRenderer sceneQuadRenderer;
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
        // 预拷贝 + Prepare，减少首次卡顿
        string url = ResolvePlayableUrl();
        if (!string.IsNullOrEmpty(url))
            SetupPlayer(url);
        if (player != null && !player.isPrepared)
            player.Prepare();
    }

    void BeginPlay()
    {
        if (hasPlayed) return;

        string url = ResolvePlayableUrl();
        if (string.IsNullOrEmpty(url))
        {
            Debug.LogError("[ClearFogScatterVideo] 找不到可播放视频");
            return;
        }

        if (!SetupPlayer(url))
            return;

        if (!EnsureUi())
        {
            Debug.LogError("[ClearFogScatterVideo] UI 背景创建失败");
            return;
        }

        hasPlayed = true;

        // 关掉场景里原来的 water Quad，避免挡画面
        HideSceneQuad();

        if (!hooked)
        {
            player.prepareCompleted += OnPrepared;
            player.loopPointReached += OnEnded;
            player.errorReceived += OnError;
            hooked = true;
        }

        player.isLooping = false;
        rawImage.enabled = true;
        canvas.enabled = true;
        BindTexture();

        Debug.Log("[ClearFogScatterVideo] Play → " + player.url);

        if (player.isPrepared)
            player.Play();
        else
            player.Prepare();
    }

    bool EnsureUi()
    {
        Camera cam = ResolveCamera();
        if (cam == null) return false;

        if (canvas == null)
        {
            var canvasGo = new GameObject("FogScatterVideoCanvas");
            canvasGo.transform.SetParent(transform, false);
            canvas = canvasGo.AddComponent<Canvas>();
            canvas.renderMode = RenderMode.ScreenSpaceCamera;
            canvas.worldCamera = cam;
            // 比玩法区更远：方块在前，视频在后当背景
            canvas.planeDistance = 90f;
            canvas.sortingOrder = -100;

            var scaler = canvasGo.AddComponent<CanvasScaler>();
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new Vector2(1920, 1080);

            canvasGo.AddComponent<GraphicRaycaster>().enabled = false;

            var imageGo = new GameObject("FogScatterRawImage", typeof(RectTransform), typeof(CanvasRenderer), typeof(RawImage));
            imageGo.transform.SetParent(canvasGo.transform, false);
            rawImage = imageGo.GetComponent<RawImage>();
            rawImage.color = Color.white;
            rawImage.raycastTarget = false;

            var rtTrans = rawImage.rectTransform;
            rtTrans.anchorMin = Vector2.zero;
            rtTrans.anchorMax = Vector2.one;
            rtTrans.offsetMin = Vector2.zero;
            rtTrans.offsetMax = Vector2.zero;
        }
        else
        {
            canvas.worldCamera = cam;
        }

        return rawImage != null;
    }

    void HideSceneQuad()
    {
        Camera cam = ResolveCamera();
        if (cam == null) return;
        var fit = cam.GetComponentInChildren<FitQuadToCamera>(true);
        if (fit != null)
        {
            sceneQuadRenderer = fit.GetComponent<MeshRenderer>();
            if (sceneQuadRenderer != null)
                sceneQuadRenderer.enabled = false;
        }
    }

    bool SetupPlayer(string url)
    {
        if (rt == null)
        {
            rt = new RenderTexture(1920, 1080, 0, RenderTextureFormat.ARGB32)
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

    void BindTexture()
    {
        if (rawImage == null) return;
        Texture tex = rt;
        if (player != null && player.texture != null)
            tex = player.texture;
        rawImage.texture = tex;
        rawImage.color = Color.white;
    }

    void Update()
    {
        if (!hasPlayed || rawImage == null) return;
        BindTexture();
    }

    void OnPrepared(VideoPlayer vp)
    {
        Debug.Log("[ClearFogScatterVideo] Prepared " + vp.width + "x" + vp.height);
        if (vp.width > 16 && vp.height > 16 && rt != null &&
            ((int)vp.width != rt.width || (int)vp.height != rt.height))
        {
            var newRt = new RenderTexture((int)vp.width, (int)vp.height, 0, RenderTextureFormat.ARGB32)
            {
                name = "FogScatterRT",
                filterMode = FilterMode.Bilinear
            };
            newRt.Create();
            vp.targetTexture = newRt;
            rt.Release();
            Destroy(rt);
            rt = newRt;
        }

        BindTexture();
        if (hasPlayed)
            vp.Play();
    }

    void OnEnded(VideoPlayer vp)
    {
        vp.Pause();
        if (vp.frameCount > 1)
            vp.frame = (long)vp.frameCount - 1;
        BindTexture();
        Debug.Log("[ClearFogScatterVideo] 停在最后一帧");
    }

    void OnError(VideoPlayer vp, string msg)
    {
        Debug.LogError("[ClearFogScatterVideo] " + msg + "\nurl=" + vp.url);
        if (rawImage != null)
            rawImage.color = new Color(0.15f, 0.4f, 0.45f, 1f);
    }

    static Camera ResolveCamera()
    {
        if (Camera.main != null) return Camera.main;
        foreach (var c in FindObjectsOfType<Camera>())
        {
            if (c != null && c.CompareTag("MainCamera"))
                return c;
        }
        var all = FindObjectsOfType<Camera>();
        return all != null && all.Length > 0 ? all[0] : null;
    }

    /// <summary>拷到系统 Temp（通常无空格），WMF 才能打开。</summary>
    static string ResolvePlayableUrl()
    {
        string source = FindSourceFile();
        if (source == null) return null;

        try
        {
            string cached = Path.Combine(Path.GetTempPath(), CacheFileName);
            var srcInfo = new FileInfo(source);
            if (!File.Exists(cached) || new FileInfo(cached).Length != srcInfo.Length)
            {
                File.Copy(source, cached, true);
                Debug.Log("[ClearFogScatterVideo] copied to " + cached + " (" + srcInfo.Length + " bytes)");
            }

            if (File.Exists(cached) && new FileInfo(cached).Length > 1024)
                return cached;
        }
        catch (Exception e)
        {
            Debug.LogWarning("[ClearFogScatterVideo] temp copy failed: " + e.Message);
        }

        // 最后手段：原路径（可能仍因空格失败）
        return source;
    }

    static string FindSourceFile()
    {
        string a = Path.Combine(Application.streamingAssetsPath, FileName);
        if (File.Exists(a) && new FileInfo(a).Length > 1024) return a;

        string b = Path.Combine(Application.dataPath, "videos", FileName);
        if (File.Exists(b) && new FileInfo(b).Length > 1024) return b;

        return null;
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
    }
}
