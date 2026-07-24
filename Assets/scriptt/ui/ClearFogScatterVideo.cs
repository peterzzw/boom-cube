// SPDX-License-Identifier: MIT
// Copyright (c) 2026 boom-cube contributors
using System.IO;
using UnityEngine;
using UnityEngine.Video;

/// <summary>
/// 第一次消行：在主相机背景 Quad 上播雾散射视频，停在最后一帧。
/// 使用无雾材质（深度雾只作用于方块）；Video 用 MaterialOverride，避免 RT 黑屏。
/// </summary>
public class ClearFogScatterVideo : MonoBehaviour
{
    const string FileName = "clear_fog_scatter.mp4";

    static ClearFogScatterVideo instance;

    VideoPlayer player;
    Transform quadRoot;
    MeshRenderer quadRenderer;
    FitQuadToCamera fitter;
    Material backdropMat;
    Material originalMat;
    bool hasPlayed;
    bool hooked;
    bool prepared;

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
        if (EnsureSetup() && player != null && !player.isPrepared)
            player.Prepare();
    }

    void BeginPlay()
    {
        if (hasPlayed) return;
        if (!EnsureSetup())
        {
            Debug.LogWarning("[ClearFogScatterVideo] Quad / video setup failed");
            return;
        }

        hasPlayed = true;
        ApplyBackdropMaterial();
        FitBackdropSize();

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

        Debug.Log("[ClearFogScatterVideo] play → " + player.url);
    }

    bool EnsureSetup()
    {
        if (quadRoot == null)
            quadRoot = FindCameraQuad();
        if (quadRoot == null)
        {
            Debug.LogWarning("[ClearFogScatterVideo] camera Quad not found");
            return false;
        }

        quadRenderer = quadRoot.GetComponent<MeshRenderer>();
        if (quadRenderer == null) return false;

        fitter = quadRoot.GetComponent<FitQuadToCamera>();
        if (originalMat == null)
            originalMat = quadRenderer.sharedMaterial;

        quadRenderer.enabled = true;
        quadRenderer.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
        quadRenderer.receiveShadows = false;
        quadRenderer.lightProbeUsage = UnityEngine.Rendering.LightProbeUsage.Off;
        quadRenderer.reflectionProbeUsage = UnityEngine.Rendering.ReflectionProbeUsage.Off;

        if (backdropMat == null)
            backdropMat = CreateNoFogMaterial();

        if (player == null)
        {
            player = gameObject.AddComponent<VideoPlayer>();
            player.playOnAwake = false;
            player.isLooping = false;
            player.skipOnDrop = true;
            player.waitForFirstFrame = true;
            player.audioOutputMode = VideoAudioOutputMode.None;
            player.source = VideoSource.Url;
            player.url = ResolveVideoUrl();
            if (string.IsNullOrEmpty(player.url))
            {
                Debug.LogError("[ClearFogScatterVideo] missing " + FileName);
                return false;
            }

            // 直接盖到材质贴图上，比 RenderTexture 更不容易黑屏
            player.renderMode = VideoRenderMode.MaterialOverride;
            player.targetMaterialRenderer = quadRenderer;
            player.targetMaterialProperty = "_MainTex";
        }
        else
        {
            player.targetMaterialRenderer = quadRenderer;
            player.targetMaterialProperty = "_MainTex";
        }

        return true;
    }

    void ApplyBackdropMaterial()
    {
        if (quadRenderer == null || backdropMat == null) return;
        backdropMat.color = Color.white;
        if (backdropMat.HasProperty("_Color"))
            backdropMat.SetColor("_Color", Color.white);
        if (backdropMat.HasProperty("_BaseColor"))
            backdropMat.SetColor("_BaseColor", Color.white);
        quadRenderer.material = backdropMat;
        player.targetMaterialRenderer = quadRenderer;
    }

    void FitBackdropSize()
    {
        if (quadRoot == null) return;
        Camera cam = quadRoot.GetComponentInParent<Camera>();
        if (cam == null) cam = Camera.main;
        if (cam == null) return;

        // 保持场景里设好的距离（通常 80），只校正铺满视野；不挪近裁剪面
        float d = fitter != null ? Mathf.Max(1f, fitter.distance) : Mathf.Abs(quadRoot.localPosition.z);
        if (d < 1f) d = 80f;

        Vector3 lp = quadRoot.localPosition;
        quadRoot.localPosition = new Vector3(lp.x, lp.y, Mathf.Abs(lp.z) > 0.01f ? lp.z : d);

        float dist = Mathf.Abs(quadRoot.localPosition.z);
        float height = 2f * dist * Mathf.Tan(cam.fieldOfView * 0.5f * Mathf.Deg2Rad);
        float width = height * cam.aspect;
        quadRoot.localScale = new Vector3(width, height, 1f);

        // 保证朝向相机（Quad 默认法线 -Z）
        quadRoot.localRotation = Quaternion.identity;
    }

    static Material CreateNoFogMaterial()
    {
        Shader sh = Shader.Find("Custom/UnlitTextureNoFog");
        if (sh == null)
        {
            // Sprites/Default 自带 Fog Off，URP 下也较稳
            Debug.LogWarning("[ClearFogScatterVideo] NoFog shader missing, use Sprites/Default");
            sh = Shader.Find("Sprites/Default");
        }
        if (sh == null) sh = Shader.Find("Unlit/Texture");
        if (sh == null) sh = Shader.Find("Universal Render Pipeline/Unlit");

        var mat = new Material(sh);
        mat.name = "ClearFogScatter_NoFog";
        mat.renderQueue = (int)UnityEngine.Rendering.RenderQueue.Geometry - 100;
        if (mat.HasProperty("_Color")) mat.SetColor("_Color", Color.white);
        if (mat.HasProperty("_BaseColor")) mat.SetColor("_BaseColor", Color.white);
        // 初始化白贴图，Prepare 前不至于全黑一块
        var white = Texture2D.whiteTexture;
        if (mat.HasProperty("_MainTex")) mat.SetTexture("_MainTex", white);
        if (mat.HasProperty("_BaseMap")) mat.SetTexture("_BaseMap", white);
        return mat;
    }

    void OnPrepared(VideoPlayer vp)
    {
        prepared = true;
        ApplyBackdropMaterial();
        FitBackdropSize();
        if (hasPlayed && !vp.isPlaying)
            vp.Play();
    }

    void OnLoopPointReached(VideoPlayer vp)
    {
        vp.Pause();
        if (vp.frameCount > 1)
            vp.frame = (long)vp.frameCount - 1;
        Debug.Log("[ClearFogScatterVideo] held on last frame");
    }

    void OnVideoError(VideoPlayer vp, string message)
    {
        Debug.LogError("[ClearFogScatterVideo] " + message + " url=" + vp.url);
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

    static Transform FindCameraQuad()
    {
        Camera cam = Camera.main;
        if (cam == null)
        {
            var cams = Object.FindObjectsOfType<Camera>();
            for (int i = 0; i < cams.Length; i++)
            {
                if (cams[i] != null && cams[i].CompareTag("MainCamera"))
                {
                    cam = cams[i];
                    break;
                }
            }
        }
        if (cam == null) return null;

        var fitters = cam.GetComponentsInChildren<FitQuadToCamera>(true);
        if (fitters != null && fitters.Length > 0 && fitters[0] != null)
            return fitters[0].transform;

        Transform direct = cam.transform.Find("Quad");
        if (direct != null) return direct;

        for (int i = 0; i < cam.transform.childCount; i++)
        {
            Transform c = cam.transform.GetChild(i);
            if (c != null && c.name == "Quad")
                return c;
        }
        return null;
    }

    void OnDestroy()
    {
        if (player != null)
        {
            player.loopPointReached -= OnLoopPointReached;
            player.prepareCompleted -= OnPrepared;
            player.errorReceived -= OnVideoError;
        }
        if (backdropMat != null)
            Destroy(backdropMat);
    }
}
