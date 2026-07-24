// SPDX-License-Identifier: MIT
// Copyright (c) 2026 boom-cube contributors
using System.IO;
using UnityEngine;
using UnityEngine.Video;

/// <summary>
/// 第一次消行时，在主相机 Quad 上播放雾散射录屏，播完停在最后一帧。
/// 背景使用无雾 Unlit：深度雾只作用于场景方块，不影响这张背景。
/// </summary>
public class ClearFogScatterVideo : MonoBehaviour
{
    const string FileName = "clear_fog_scatter.mp4";
    const string ColorProp = "_Color";
    const string ColorPropAlt = "_BaseColor";
    const string MainTexProp = "_MainTex";
    const string MainTexPropAlt = "_BaseMap";

    static ClearFogScatterVideo instance;

    VideoPlayer player;
    RenderTexture rt;
    Transform quadRoot;
    MeshRenderer quadRenderer;
    Material originalMat;
    Material unlitMat;
    Vector3 savedLocalPos;
    Vector3 savedLocalScale;
    bool savedTransform;
    bool hasPlayed;
    bool prepared;
    bool hooked;

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
    static void Bootstrap()
    {
        if (instance != null) return;
        var go = new GameObject("ClearFogScatterVideo");
        Object.DontDestroyOnLoad(go);
        instance = go.AddComponent<ClearFogScatterVideo>();
    }

    /// <summary>第一次消行调用；之后直接忽略。</summary>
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
        if (!hooked)
        {
            player.loopPointReached += OnLoopPointReached;
            player.prepareCompleted += OnPrepared;
            hooked = true;
        }

        player.isLooping = false;
        ApplyVideoTexture();
        if (player.isPrepared)
            player.Play();
        else
            player.Prepare();

        Debug.Log("[ClearFogScatterVideo] first clear → play fog scatter video");
    }

    bool EnsureSetup()
    {
        if (quadRoot == null)
            quadRoot = FindCameraQuad();
        if (quadRoot == null) return false;

        quadRenderer = quadRoot.GetComponent<MeshRenderer>();
        if (quadRenderer == null) return false;

        if (!savedTransform)
        {
            savedLocalPos = quadRoot.localPosition;
            savedLocalScale = quadRoot.localScale;
            savedTransform = true;
        }
        else
        {
            // 绝不改相机距离：改近了会裁掉/漆黑
            quadRoot.localPosition = savedLocalPos;
            if (savedLocalScale.sqrMagnitude > 0.0001f)
                quadRoot.localScale = savedLocalScale;
        }

        if (originalMat == null)
            originalMat = quadRenderer.sharedMaterial;

        quadRenderer.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
        quadRenderer.receiveShadows = false;
        quadRenderer.lightProbeUsage = UnityEngine.Rendering.LightProbeUsage.Off;
        quadRenderer.reflectionProbeUsage = UnityEngine.Rendering.ReflectionProbeUsage.Off;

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
            player.renderMode = VideoRenderMode.RenderTexture;
            player.targetTexture = rt;
            player.audioOutputMode = VideoAudioOutputMode.None;
            player.source = VideoSource.Url;
            player.url = ResolveVideoUrl();
            if (string.IsNullOrEmpty(player.url))
            {
                Debug.LogError("[ClearFogScatterVideo] video file not found: " + FileName);
                return false;
            }
        }

        if (!prepared && player != null && !player.isPrepared)
            player.Prepare();

        return true;
    }

    void OnPrepared(VideoPlayer vp)
    {
        prepared = true;
        if (vp.texture != null && rt != null &&
            (vp.texture.width != rt.width || vp.texture.height != rt.height) &&
            vp.width > 16 && vp.height > 16)
        {
            int w = Mathf.Max(16, (int)vp.width);
            int h = Mathf.Max(16, (int)vp.height);
            var newRt = new RenderTexture(w, h, 0, RenderTextureFormat.ARGB32)
            {
                name = "ClearFogScatterRT",
                filterMode = FilterMode.Bilinear
            };
            newRt.Create();
            vp.targetTexture = newRt;
            if (rt != null)
            {
                rt.Release();
                Destroy(rt);
            }
            rt = newRt;
        }

        if (hasPlayed)
        {
            ApplyVideoTexture();
            if (!vp.isPlaying)
                vp.Play();
        }
    }

    void OnLoopPointReached(VideoPlayer vp)
    {
        vp.Pause();
        if (vp.frameCount > 1)
            vp.frame = (long)vp.frameCount - 1;
        ApplyVideoTexture();
        Debug.Log("[ClearFogScatterVideo] held on last frame");
    }

    void ApplyVideoTexture()
    {
        if (quadRenderer == null || rt == null) return;

        if (unlitMat == null)
            unlitMat = CreateUnlitBackdropMat();

        // 只写 _MainTex（无雾 shader 主贴图），同时兼容 URP 命名
        SetUnlitTexture(unlitMat, rt);
        SetUnlitColor(unlitMat, Color.white);
        quadRenderer.material = unlitMat;
        quadRenderer.enabled = true;
    }

    static Material CreateUnlitBackdropMat()
    {
        Shader sh = Shader.Find("Custom/UnlitTextureNoFog");
        if (sh == null)
        {
            Debug.LogWarning("[ClearFogScatterVideo] Custom/UnlitTextureNoFog missing, fallback Unlit/Texture");
            sh = Shader.Find("Unlit/Texture");
        }
        if (sh == null)
            sh = Shader.Find("Sprites/Default");

        var mat = new Material(sh);
        mat.name = "ClearFogScatter_UnlitNoFog";
        mat.renderQueue = (int)UnityEngine.Rendering.RenderQueue.Geometry - 100;
        SetUnlitColor(mat, Color.white);
        return mat;
    }

    static void SetUnlitTexture(Material mat, Texture tex)
    {
        if (mat == null || tex == null) return;
        if (mat.HasProperty(MainTexProp)) mat.SetTexture(MainTexProp, tex);
        if (mat.HasProperty(MainTexPropAlt)) mat.SetTexture(MainTexPropAlt, tex);
    }

    static void SetUnlitColor(Material mat, Color c)
    {
        if (mat == null) return;
        if (mat.HasProperty(ColorProp)) mat.SetColor(ColorProp, c);
        if (mat.HasProperty(ColorPropAlt)) mat.SetColor(ColorPropAlt, c);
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
        }
        if (rt != null)
        {
            rt.Release();
            Destroy(rt);
        }
        if (unlitMat != null)
            Destroy(unlitMat);
    }
}
