// SPDX-License-Identifier: MIT
// Copyright (c) 2026 boom-cube contributors
using System;
using System.IO;
using UnityEngine;
using UnityEngine.Video;

/// <summary>
/// 第一次消行：把雾散射视频贴到「方块后方」的无雾背景板上。
/// 距离必须大于玩法区（约 50），否则会挡住方块；并用正确 file URI（路径空格）。
/// </summary>
public class ClearFogScatterVideo : MonoBehaviour
{
    const string FileName = "clear_fog_scatter.mp4";
    /// <summary>主相机到方块约 50；背景再远一点，保证在方块后面。</summary>
    const float BackdropDistance = 75f;

    static ClearFogScatterVideo instance;

    VideoPlayer player;
    RenderTexture rt;
    Transform targetQuad;
    MeshRenderer targetRenderer;
    Material runtimeMat;
    Material originalMat;
    bool hasPlayed;
    bool hooked;
    bool appliedTex;

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
    static void Bootstrap()
    {
        if (instance != null) return;
        var go = new GameObject("ClearFogScatterVideo");
        Object.DontDestroyOnLoad(go);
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
        EnsurePlayer();
        if (player != null && !string.IsNullOrEmpty(player.url) && !player.isPrepared)
            player.Prepare();
    }

    void LateUpdate()
    {
        if (!hasPlayed) return;
        PushFrameToMaterial();
    }

    void BeginPlay()
    {
        if (hasPlayed) return;

        if (!EnsureTargetQuad())
        {
            Debug.LogWarning("[ClearFogScatterVideo] no backdrop quad");
            return;
        }

        if (!EnsurePlayer())
        {
            Debug.LogWarning("[ClearFogScatterVideo] video player setup failed");
            return;
        }

        hasPlayed = true;
        ApplyRuntimeMaterial();
        FitQuadToView();

        if (!hooked)
        {
            player.prepareCompleted += OnPrepared;
            player.started += OnStarted;
            player.loopPointReached += OnLoopPointReached;
            player.errorReceived += OnVideoError;
            player.frameReady += OnFrameReady;
            hooked = true;
        }

        // 需要 frameReady 才能稳定取到第一帧
        player.sendFrameReadyEvents = true;
        player.isLooping = false;

        Debug.Log("[ClearFogScatterVideo] BeginPlay url=" + player.url);

        if (player.isPrepared)
        {
            player.Play();
            PushFrameToMaterial();
        }
        else
            player.Prepare();
    }

    bool EnsureTargetQuad()
    {
        if (targetQuad != null && targetRenderer != null) return true;

        Camera cam = ResolveMainCamera();
        if (cam == null) return false;

        // 优先用场景里挂了 FitQuadToCamera 的背景 Quad
        var fitters = cam.GetComponentsInChildren<FitQuadToCamera>(true);
        if (fitters != null && fitters.Length > 0 && fitters[0] != null)
        {
            targetQuad = fitters[0].transform;
            targetRenderer = targetQuad.GetComponent<MeshRenderer>();
            if (targetRenderer != null)
            {
                // 拉到方块后方，避免旧逻辑把板子放到近处挡住一切
                Vector3 lp = targetQuad.localPosition;
                float z = Mathf.Abs(lp.z) > 1f ? Mathf.Abs(lp.z) : BackdropDistance;
                if (z < 55f) z = BackdropDistance;
                targetQuad.localPosition = new Vector3(lp.x, lp.y, z);
                fitters[0].distance = z;
                fitters[0].cam = cam;
                return true;
            }
        }

        // 没有则自建一块在方块后方
        var go = GameObject.CreatePrimitive(PrimitiveType.Quad);
        go.name = "FogScatterBackdrop";
        Destroy(go.GetComponent<Collider>());
        go.transform.SetParent(cam.transform, false);
        go.transform.localPosition = new Vector3(0f, 0f, BackdropDistance);
        go.transform.localRotation = Quaternion.identity;
        targetQuad = go.transform;
        targetRenderer = go.GetComponent<MeshRenderer>();
        targetRenderer.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
        targetRenderer.receiveShadows = false;
        return targetRenderer != null;
    }

    void FitQuadToView()
    {
        if (targetQuad == null) return;
        Camera cam = targetQuad.GetComponentInParent<Camera>();
        if (cam == null) cam = ResolveMainCamera();
        if (cam == null) return;

        float dist = Mathf.Abs(targetQuad.localPosition.z);
        if (dist < 1f) dist = BackdropDistance;
        float height = 2f * dist * Mathf.Tan(cam.fieldOfView * 0.5f * Mathf.Deg2Rad);
        float width = height * cam.aspect;
        targetQuad.localScale = new Vector3(width, height, 1f);
        targetQuad.localRotation = Quaternion.identity;
    }

    bool EnsurePlayer()
    {
        string url = ResolveVideoUrl();
        if (string.IsNullOrEmpty(url))
        {
            Debug.LogError("[ClearFogScatterVideo] video not found: " + FileName
                + "\nStreamingAssets=" + Application.streamingAssetsPath);
            return false;
        }

        if (rt == null)
        {
            rt = new RenderTexture(1920, 1080, 0, RenderTextureFormat.ARGB32)
            {
                name = "ClearFogScatterRT",
                filterMode = FilterMode.Bilinear,
                wrapMode = TextureWrapMode.Clamp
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

    void ApplyRuntimeMaterial()
    {
        if (targetRenderer == null) return;
        if (originalMat == null)
            originalMat = targetRenderer.sharedMaterial;

        if (runtimeMat == null)
            runtimeMat = CreateVideoMaterial();

        runtimeMat.color = Color.white;
        SetTex(runtimeMat, rt);
        targetRenderer.enabled = true;
        targetRenderer.material = runtimeMat;
        appliedTex = true;
    }

    void PushFrameToMaterial()
    {
        if (runtimeMat == null) return;

        Texture frame = null;
        if (player != null && player.texture != null)
            frame = player.texture;
        else if (rt != null)
            frame = rt;

        if (frame == null) return;
        SetTex(runtimeMat, frame);
    }

    static void SetTex(Material mat, Texture tex)
    {
        if (mat == null || tex == null) return;
        mat.mainTexture = tex;
        if (mat.HasProperty("_MainTex")) mat.SetTexture("_MainTex", tex);
        if (mat.HasProperty("_BaseMap")) mat.SetTexture("_BaseMap", tex);
        if (mat.HasProperty("_Color")) mat.SetColor("_Color", Color.white);
        if (mat.HasProperty("_BaseColor")) mat.SetColor("_BaseColor", Color.white);
    }

    static Material CreateVideoMaterial()
    {
        Shader sh = Shader.Find("Custom/UnlitTextureNoFog");
        if (sh == null) sh = Shader.Find("Unlit/Texture");
        if (sh == null) sh = Shader.Find("Universal Render Pipeline/Unlit");
        if (sh == null) sh = Shader.Find("Sprites/Default");

        var mat = new Material(sh);
        mat.name = "FogScatterVideo_NoFog";
        // Background 队列：先画背景，方块后画盖在上面
        mat.renderQueue = (int)UnityEngine.Rendering.RenderQueue.Background + 10;
        if (mat.HasProperty("_Color")) mat.SetColor("_Color", Color.white);
        if (mat.HasProperty("_BaseColor")) mat.SetColor("_BaseColor", Color.white);
        return mat;
    }

    void OnPrepared(VideoPlayer vp)
    {
        Debug.Log("[ClearFogScatterVideo] prepared " + vp.width + "x" + vp.height);
        if (vp.width > 16 && vp.height > 16 && rt != null &&
            ((int)vp.width != rt.width || (int)vp.height != rt.height))
        {
            var newRt = new RenderTexture((int)vp.width, (int)vp.height, 0, RenderTextureFormat.ARGB32)
            {
                name = "ClearFogScatterRT",
                filterMode = FilterMode.Bilinear,
                wrapMode = TextureWrapMode.Clamp
            };
            newRt.Create();
            vp.targetTexture = newRt;
            rt.Release();
            Destroy(rt);
            rt = newRt;
        }

        ApplyRuntimeMaterial();
        if (hasPlayed)
        {
            vp.Play();
            PushFrameToMaterial();
        }
    }

    void OnStarted(VideoPlayer vp)
    {
        Debug.Log("[ClearFogScatterVideo] started");
        PushFrameToMaterial();
    }

    void OnFrameReady(VideoPlayer vp, long frameIdx)
    {
        PushFrameToMaterial();
        // 只需确认前几帧贴上即可，避免一直开 frameReady 开销
        if (frameIdx > 3 && player != null)
            player.sendFrameReadyEvents = false;
    }

    void OnLoopPointReached(VideoPlayer vp)
    {
        vp.Pause();
        if (vp.frameCount > 1)
            vp.frame = (long)vp.frameCount - 1;
        PushFrameToMaterial();
        Debug.Log("[ClearFogScatterVideo] held last frame");
    }

    void OnVideoError(VideoPlayer vp, string message)
    {
        Debug.LogError("[ClearFogScatterVideo] ERROR: " + message + "\nurl=" + vp.url);
        if (runtimeMat != null)
            runtimeMat.color = new Color(0.1f, 0.35f, 0.4f, 1f);
    }

    static Camera ResolveMainCamera()
    {
        if (Camera.main != null) return Camera.main;
        var cams = Object.FindObjectsOfType<Camera>();
        for (int i = 0; i < cams.Length; i++)
        {
            if (cams[i] != null && cams[i].CompareTag("MainCamera"))
                return cams[i];
        }
        return cams != null && cams.Length > 0 ? cams[0] : null;
    }

    static string ResolveVideoUrl()
    {
        string streaming = Path.Combine(Application.streamingAssetsPath, FileName);
        if (File.Exists(streaming))
            return ToFileUrl(streaming);

        string assetsVideos = Path.Combine(Application.dataPath, "videos", FileName);
        if (File.Exists(assetsVideos))
            return ToFileUrl(assetsVideos);

        return null;
    }

    /// <summary>路径含空格时必须用 Uri，否则 VideoPlayer 播不出来。</summary>
    static string ToFileUrl(string path)
    {
        try
        {
            return new Uri(path).AbsoluteUri;
        }
        catch
        {
            path = path.Replace("\\", "/");
            if (!path.StartsWith("file://"))
                path = "file:///" + path;
            return path.Replace(" ", "%20");
        }
    }

    void OnDestroy()
    {
        if (player != null)
        {
            player.prepareCompleted -= OnPrepared;
            player.started -= OnStarted;
            player.loopPointReached -= OnLoopPointReached;
            player.errorReceived -= OnVideoError;
            player.frameReady -= OnFrameReady;
        }
        if (rt != null)
        {
            rt.Release();
            Destroy(rt);
        }
        if (runtimeMat != null)
            Destroy(runtimeMat);
    }
}
