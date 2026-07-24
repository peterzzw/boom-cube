// SPDX-License-Identifier: MIT
// Copyright (c) 2026 boom-cube contributors
using System.IO;
using UnityEngine;
using UnityEngine.Video;

/// <summary>
/// 第一次消行：在主相机前自建无雾背景板播放雾散射视频（不依赖场景里 z=80 的 water Quad）。
/// 深度雾照常只影响方块；背景板放在雾起始距离之前。
/// </summary>
public class ClearFogScatterVideo : MonoBehaviour
{
    const string FileName = "clear_fog_scatter.mp4";
    const float BackdropDistance = 18f; // DepthFog 默认 start≈30，放在雾前

    static ClearFogScatterVideo instance;

    VideoPlayer player;
    RenderTexture rt;
    GameObject backdropGo;
    MeshRenderer backdropRenderer;
    Material backdropMat;
    bool hasPlayed;
    bool hooked;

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
        // 预创建 RT / Prepare，减少首次卡顿
        EnsurePlayer();
        if (player != null && !player.isPrepared)
            player.Prepare();
    }

    void LateUpdate()
    {
        if (!hasPlayed || backdropMat == null || player == null) return;
        // 每帧把当前帧贴上去，避免 MaterialOverride 在部分平台无效
        Texture frame = player.texture != null ? (Texture)player.texture : rt;
        if (frame != null)
        {
            if (backdropMat.HasProperty("_MainTex"))
                backdropMat.SetTexture("_MainTex", frame);
            backdropMat.mainTexture = frame;
        }
    }

    void BeginPlay()
    {
        if (hasPlayed) return;
        if (!EnsureBackdrop() || !EnsurePlayer())
        {
            Debug.LogWarning("[ClearFogScatterVideo] setup failed");
            return;
        }

        hasPlayed = true;
        backdropGo.SetActive(true);

        if (!hooked)
        {
            player.loopPointReached += OnLoopPointReached;
            player.prepareCompleted += OnPrepared;
            player.errorReceived += OnVideoError;
            hooked = true;
        }

        player.isLooping = false;
        if (player.isPrepared)
            player.Play();
        else
            player.Prepare();

        Debug.Log("[ClearFogScatterVideo] play " + player.url);
    }

    bool EnsureBackdrop()
    {
        Camera cam = ResolveMainCamera();
        if (cam == null)
        {
            Debug.LogWarning("[ClearFogScatterVideo] no main camera");
            return false;
        }

        if (backdropGo == null)
        {
            backdropGo = GameObject.CreatePrimitive(PrimitiveType.Quad);
            backdropGo.name = "FogScatterBackdrop";
            Object.Destroy(backdropGo.GetComponent<Collider>());
            backdropGo.transform.SetParent(cam.transform, false);
            backdropGo.layer = 0;

            backdropRenderer = backdropGo.GetComponent<MeshRenderer>();
            backdropRenderer.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            backdropRenderer.receiveShadows = false;
            backdropRenderer.lightProbeUsage = UnityEngine.Rendering.LightProbeUsage.Off;
            backdropRenderer.reflectionProbeUsage = UnityEngine.Rendering.ReflectionProbeUsage.Off;

            backdropMat = CreateNoFogMaterial();
            backdropRenderer.material = backdropMat;
            backdropGo.SetActive(false);
        }

        // 挂到当前主相机下（切场景后仍有效）
        if (backdropGo.transform.parent != cam.transform)
            backdropGo.transform.SetParent(cam.transform, false);

        backdropGo.transform.localPosition = new Vector3(0f, 0f, BackdropDistance);
        backdropGo.transform.localRotation = Quaternion.identity;
        float height = 2f * BackdropDistance * Mathf.Tan(cam.fieldOfView * 0.5f * Mathf.Deg2Rad);
        float width = height * cam.aspect;
        backdropGo.transform.localScale = new Vector3(width, height, 1f);
        return true;
    }

    bool EnsurePlayer()
    {
        if (rt == null)
        {
            rt = new RenderTexture(1920, 1080, 0, RenderTextureFormat.ARGB32)
            {
                name = "ClearFogScatterRT",
                filterMode = FilterMode.Bilinear
            };
            rt.Create();
        }

        if (player == null)
        {
            player = gameObject.AddComponent<VideoPlayer>();
            player.playOnAwake = false;
            player.isLooping = false;
            player.skipOnDrop = true;
            player.waitForFirstFrame = true;
            player.audioOutputMode = VideoAudioOutputMode.None;
            player.renderMode = VideoRenderMode.RenderTexture;
            player.targetTexture = rt;
            player.source = VideoSource.Url;
            player.url = ResolveVideoUrl();
            if (string.IsNullOrEmpty(player.url))
            {
                Debug.LogError("[ClearFogScatterVideo] missing video: " + FileName);
                return false;
            }
        }

        return true;
    }

    static Material CreateNoFogMaterial()
    {
        // Sprites/Default：URP 下稳，且 Fog Off
        Shader sh = Shader.Find("Sprites/Default");
        if (sh == null) sh = Shader.Find("Custom/UnlitTextureNoFog");
        if (sh == null) sh = Shader.Find("Unlit/Texture");
        if (sh == null) sh = Shader.Find("Universal Render Pipeline/Unlit");

        var mat = new Material(sh);
        mat.name = "FogScatterBackdrop_NoFog";
        mat.color = Color.white;
        if (mat.HasProperty("_Color")) mat.SetColor("_Color", Color.white);
        mat.mainTexture = Texture2D.whiteTexture;
        mat.renderQueue = (int)UnityEngine.Rendering.RenderQueue.Geometry - 50;
        return mat;
    }

    void OnPrepared(VideoPlayer vp)
    {
        if (vp.texture != null && rt != null &&
            vp.width > 16 && vp.height > 16 &&
            ((int)vp.width != rt.width || (int)vp.height != rt.height))
        {
            int w = (int)vp.width;
            int h = (int)vp.height;
            var newRt = new RenderTexture(w, h, 0, RenderTextureFormat.ARGB32)
            {
                name = "ClearFogScatterRT",
                filterMode = FilterMode.Bilinear
            };
            newRt.Create();
            vp.targetTexture = newRt;
            rt.Release();
            Destroy(rt);
            rt = newRt;
        }

        if (hasPlayed && !vp.isPlaying)
            vp.Play();
    }

    void OnLoopPointReached(VideoPlayer vp)
    {
        vp.Pause();
        if (vp.frameCount > 1)
            vp.frame = (long)vp.frameCount - 1;
        Debug.Log("[ClearFogScatterVideo] held last frame");
    }

    void OnVideoError(VideoPlayer vp, string message)
    {
        Debug.LogError("[ClearFogScatterVideo] " + message + " | " + vp.url);
        // 出错时至少露出非黑底，便于判断是视频问题还是材质问题
        if (backdropMat != null)
            backdropMat.color = new Color(0.08f, 0.22f, 0.28f, 1f);
    }

    static Camera ResolveMainCamera()
    {
        Camera cam = Camera.main;
        if (cam != null) return cam;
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

    static string ToFileUrl(string path)
    {
        path = path.Replace("\\", "/");
        if (!path.StartsWith("file://"))
            path = "file:///" + path;
        return path;
    }

    void OnDestroy()
    {
        if (player != null)
        {
            player.loopPointReached -= OnLoopPointReached;
            player.prepareCompleted -= OnPrepared;
            player.errorReceived -= OnVideoError;
        }
        if (rt != null)
        {
            rt.Release();
            Destroy(rt);
        }
        if (backdropMat != null)
            Destroy(backdropMat);
        if (backdropGo != null)
            Destroy(backdropGo);
    }
}
