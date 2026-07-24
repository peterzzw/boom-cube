// SPDX-License-Identifier: MIT
// Copyright (c) 2026 boom-cube contributors
using System.Collections;
using System.IO;
using UnityEngine;
using UnityEngine.Video;

/// <summary>
/// 最简单：开局就把视频当贴图赋给主相机背景 Quad 的材质并循环播放。
/// 不依赖消行；路径拷到系统 Temp 避免空格导致 WMF 读失败。
/// </summary>
public class ClearFogScatterVideo : MonoBehaviour
{
    const string FileName = "clear_fog_scatter.mp4";
    const string CacheName = "boomcube_clear_fog_scatter.mp4";

    static ClearFogScatterVideo instance;

    VideoPlayer player;
    RenderTexture rt;
    MeshRenderer quadMr;
    Material mat;
    bool started;

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
    static void Bootstrap()
    {
        if (instance != null) return;
        var go = new GameObject("ClearFogScatterVideo");
        DontDestroyOnLoad(go);
        instance = go.AddComponent<ClearFogScatterVideo>();
    }

    /// <summary>兼容旧调用；现在开局就会播，这里只是再确保一次。</summary>
    public static void PlayOnFirstClear()
    {
        if (instance == null) Bootstrap();
        instance?.EnsurePlaying();
    }

    void Start()
    {
        StartCoroutine(BootRoutine());
    }

    IEnumerator BootRoutine()
    {
        // 等一两帧，确保 Main Camera / Quad 已就绪
        yield return null;
        yield return null;
        EnsurePlaying();
    }

    void EnsurePlaying()
    {
        if (started && player != null && player.isPlaying) return;

        if (!FindQuad())
        {
            Debug.LogWarning("[ClearFogScatterVideo] 未找到背景 Quad，稍后重试");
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
            // Unlit：显示视频贴图，不受场景光照影响
            Shader sh = Shader.Find("Universal Render Pipeline/Unlit");
            if (sh == null) sh = Shader.Find("Unlit/Texture");
            if (sh == null) sh = Shader.Find("Sprites/Default");
            mat = new Material(sh);
            mat.name = "Video As Texture";
        }

        ApplyVideoTex(rt);
        if (mat.HasProperty("_BaseColor")) mat.SetColor("_BaseColor", Color.white);
        if (mat.HasProperty("_Color")) mat.SetColor("_Color", Color.white);
        // 不投影、不接收阴影
        quadMr.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
        quadMr.receiveShadows = false;
        quadMr.lightProbeUsage = UnityEngine.Rendering.LightProbeUsage.Off;
        quadMr.reflectionProbeUsage = UnityEngine.Rendering.ReflectionProbeUsage.Off;
        quadMr.enabled = true;
        quadMr.material = mat;

        if (player == null)
            player = gameObject.AddComponent<VideoPlayer>();

        player.playOnAwake = false;
        player.isLooping = true;
        player.skipOnDrop = true;
        player.waitForFirstFrame = true;
        player.audioOutputMode = VideoAudioOutputMode.None;
        player.renderMode = VideoRenderMode.RenderTexture;
        player.targetTexture = rt;
        player.source = VideoSource.Url;
        player.url = path;

        player.prepareCompleted -= OnPrepared;
        player.errorReceived -= OnError;
        player.prepareCompleted += OnPrepared;
        player.errorReceived += OnError;

        started = true;
        Debug.Log("[ClearFogScatterVideo] Prepare " + path);
        player.Prepare();
    }

    void Update()
    {
        if (mat == null || player == null) return;
        Texture t = player.texture != null ? (Texture)player.texture : rt;
        if (t != null)
            ApplyVideoTex(t);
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
        Debug.Log("[ClearFogScatterVideo] OK " + vp.width + "x" + vp.height + " → play");
        ApplyVideoTex(rt);
        vp.Play();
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
                EnsurePlaying();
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

        // 确保铺满视野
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

        // 无空格路径，给 WMF 用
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
        if (rt != null)
        {
            rt.Release();
            Destroy(rt);
        }
        if (mat != null)
            Destroy(mat);
    }
}
