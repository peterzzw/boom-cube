// SPDX-License-Identifier: MIT
// Copyright (c) 2026 boom-cube contributors
using System.IO;
using UnityEngine;
using UnityEngine.Video;

/// <summary>
/// 第一次消行时，在主相机 Quad 上播放雾散射录屏，播完停在最后一帧。
/// </summary>
public class ClearFogScatterVideo : MonoBehaviour
{
    const string FileName = "clear_fog_scatter.mp4";
    const string ColorProp = "_BaseColor";
    const string ColorPropAlt = "_Color";
    const string MainTexProp = "_BaseMap";
    const string MainTexPropAlt = "_MainTex";

    static ClearFogScatterVideo instance;

    VideoPlayer player;
    RenderTexture rt;
    Transform quadRoot;
    MeshRenderer quadRenderer;
    Material originalMat;
    Material unlitMat;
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
        // 提前 Prepare，减少第一次消行卡顿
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

        if (originalMat == null)
            originalMat = quadRenderer.sharedMaterial;

        // 背景不吃光、不投影
        quadRenderer.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
        quadRenderer.receiveShadows = false;
        quadRenderer.lightProbeUsage = UnityEngine.Rendering.LightProbeUsage.Off;
        quadRenderer.reflectionProbeUsage = UnityEngine.Rendering.ReflectionProbeUsage.Off;

        if (rt == null)
        {
            // 先用常见 1080p；prepare 后可按视频尺寸重建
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
        if (vp.texture != null && (vp.texture.width != rt.width || vp.texture.height != rt.height))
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
            if (hasPlayed)
                ApplyVideoTexture();
        }

        // 若已请求播放但还在 prepare，补播
        if (hasPlayed && !vp.isPlaying)
        {
            ApplyVideoTexture();
            vp.Play();
        }
    }

    void OnLoopPointReached(VideoPlayer vp)
    {
        // 停在最后一帧：Pause 并保持 RT 贴在 Quad 上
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

        SetUnlitTexture(unlitMat, rt);
        SetUnlitColor(unlitMat, Color.white);
        // 强制关掉雾关键字，防止 URP 运行时又打开
        unlitMat.DisableKeyword("FOG_LINEAR");
        unlitMat.DisableKeyword("FOG_EXP");
        unlitMat.DisableKeyword("FOG_EXP2");
        quadRenderer.material = unlitMat;
        PinQuadNearCamera();
    }

    /// <summary>把背景拉到近裁剪面内侧，避免深度雾按距离洗掉画面。</summary>
    void PinQuadNearCamera()
    {
        if (quadRoot == null) return;
        Camera cam = quadRoot.GetComponentInParent<Camera>();
        if (cam == null) cam = Camera.main;
        if (cam == null) return;

        float d = Mathf.Max(0.35f, cam.nearClipPlane + 0.05f);
        Vector3 lp = quadRoot.localPosition;
        // 相机前方：子物体沿本地 +Z
        if (Mathf.Abs(lp.z - d) > 0.001f)
            quadRoot.localPosition = new Vector3(lp.x, lp.y, d);

        var fitter = quadRoot.GetComponent<FitQuadToCamera>();
        if (fitter != null)
        {
            fitter.distance = d;
            fitter.cam = cam;
            float height = 2f * d * Mathf.Tan(cam.fieldOfView * 0.5f * Mathf.Deg2Rad);
            float width = height * cam.aspect;
            quadRoot.localScale = new Vector3(width, height, 1f);
        }
    }

    static Material CreateUnlitBackdropMat()
    {
        // 专用无雾 Unlit，避免深度雾把背景视频洗灰
        Shader sh = Shader.Find("Custom/UnlitTextureNoFog");
        if (sh == null) sh = Shader.Find("Unlit/Texture");
        if (sh == null) sh = Shader.Find("Sprites/Default");

        var mat = new Material(sh);
        mat.name = "ClearFogScatter_UnlitNoFog";
        mat.renderQueue = (int)UnityEngine.Rendering.RenderQueue.Geometry - 200;
        if (mat.HasProperty("_ReceiveShadows"))
            mat.SetFloat("_ReceiveShadows", 0f);
        if (mat.HasProperty("_Surface"))
            mat.SetFloat("_Surface", 0f);
        mat.DisableKeyword("FOG_LINEAR");
        mat.DisableKeyword("FOG_EXP");
        mat.DisableKeyword("FOG_EXP2");
        SetUnlitColor(mat, Color.white);
        return mat;
    }

    static void SetUnlitTexture(Material mat, Texture tex)
    {
        if (mat == null) return;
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
