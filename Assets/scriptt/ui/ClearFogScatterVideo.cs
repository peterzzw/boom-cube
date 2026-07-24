// SPDX-License-Identifier: MIT
// Copyright (c) 2026 boom-cube contributors
using System.Collections;
using System.IO;
using UnityEngine;
using UnityEngine.Video;

/// <summary>
/// 背景视频分段：
/// - 开局停在 0s
/// - 第1次消除：0→4 停
/// - 第2次消除：4→8 停
/// - 第3次消除：8→15 停
/// - 第4次消除起：15→30 循环（最高档）
/// </summary>
public class ClearFogScatterVideo : MonoBehaviour
{
    const string FileName = "clear_fog_scatter.mp4";
    const string CacheName = "boomcube_clear_fog_scatter.mp4";

    const float PeakLoopStart = 15f;
    const float PeakLoopEnd = 30f;

    static ClearFogScatterVideo instance;

    VideoPlayer player;
    RenderTexture rt;
    MeshRenderer quadMr;
    Material mat;
    bool ready;
    bool segmentPlaying;
    bool peakLooping;
    float segmentEndTime;
    /// <summary>0=未播；1/2/3=前三段已完成；≥4=最高档循环中。</summary>
    int playedSegments;

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
    static void Bootstrap()
    {
        if (instance != null) return;
        var go = new GameObject("ClearFogScatterVideo");
        DontDestroyOnLoad(go);
        instance = go.AddComponent<ClearFogScatterVideo>();
    }

    public static void PlayOnFirstClear() => AdvanceOnClear();

    public static void AdvanceOnClear()
    {
        if (instance == null) Bootstrap();
        instance?.PlayNextSegment();
    }

    void Start() => StartCoroutine(BootRoutine());

    IEnumerator BootRoutine()
    {
        yield return null;
        yield return null;
        SetupHoldAtZero();
    }

    void SetupHoldAtZero()
    {
        if (!FindQuad())
        {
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
            Shader sh = Shader.Find("Universal Render Pipeline/Unlit");
            if (sh == null) sh = Shader.Find("Unlit/Texture");
            if (sh == null) sh = Shader.Find("Sprites/Default");
            mat = new Material(sh);
            mat.name = "Video As Texture";
        }

        ApplyVideoTex(rt);
        if (mat.HasProperty("_BaseColor")) mat.SetColor("_BaseColor", Color.white);
        if (mat.HasProperty("_Color")) mat.SetColor("_Color", Color.white);
        quadMr.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
        quadMr.receiveShadows = false;
        quadMr.lightProbeUsage = UnityEngine.Rendering.LightProbeUsage.Off;
        quadMr.reflectionProbeUsage = UnityEngine.Rendering.ReflectionProbeUsage.Off;
        quadMr.enabled = true;
        quadMr.material = mat;

        if (player == null)
            player = gameObject.AddComponent<VideoPlayer>();

        player.playOnAwake = false;
        player.isLooping = false;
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

        Debug.Log("[ClearFogScatterVideo] Prepare hold@0 " + path);
        player.Prepare();
    }

    void PlayNextSegment()
    {
        if (!ready)
        {
            SetupHoldAtZero();
            StartCoroutine(PlayWhenReady());
            return;
        }

        if (peakLooping)
        {
            Debug.Log("[ClearFogScatterVideo] 已在最高档 15~30s 循环");
            return;
        }

        if (segmentPlaying)
            return;

        // 前三段播完后，下一次进入最高档循环
        if (playedSegments >= 3)
        {
            StartPeakLoop();
            return;
        }

        float start;
        float end;
        if (playedSegments == 0)
        {
            start = 0f;
            end = 4f;
        }
        else if (playedSegments == 1)
        {
            start = 4f;
            end = 8f;
        }
        else
        {
            // 第3段接到最高档起点
            start = 8f;
            end = PeakLoopStart;
        }

        if (player.length > 0.1 && end > player.length)
            end = (float)player.length;

        segmentEndTime = end;
        player.isLooping = false;
        player.Pause();
        player.time = start;
        segmentPlaying = true;
        player.Play();
        Debug.Log($"[ClearFogScatterVideo] 消除 → 播 {start:0.#}s ~ {end:0.#}s");
    }

    void StartPeakLoop()
    {
        float loopEnd = PeakLoopEnd;
        if (player.length > 0.1 && loopEnd > player.length)
            loopEnd = (float)player.length;

        peakLooping = true;
        segmentPlaying = false;
        playedSegments = 4;
        segmentEndTime = loopEnd;

        player.isLooping = false; // 手动绕回 15s，避免整片 loop
        player.Pause();
        player.time = PeakLoopStart;
        player.Play();
        Debug.Log($"[ClearFogScatterVideo] 最高档循环 {PeakLoopStart:0.#}s ~ {loopEnd:0.#}s");
    }

    IEnumerator PlayWhenReady()
    {
        float t = 0f;
        while (!ready && t < 5f)
        {
            t += Time.unscaledDeltaTime;
            yield return null;
        }
        if (ready)
            PlayNextSegment();
    }

    void Update()
    {
        if (mat != null && player != null)
        {
            Texture tex = player.texture != null ? (Texture)player.texture : rt;
            if (tex != null)
                ApplyVideoTex(tex);
        }

        if (player == null) return;

        // 最高档：到 30s 绕回 15s
        if (peakLooping && player.isPlaying)
        {
            float loopEnd = segmentEndTime;
            if (player.time + 0.05f >= loopEnd)
            {
                player.time = PeakLoopStart;
            }
            return;
        }

        if (!segmentPlaying || !player.isPlaying)
            return;

        if (player.time + 0.04f >= segmentEndTime)
        {
            player.Pause();
            player.time = segmentEndTime;
            playedSegments++;
            segmentPlaying = false;
            ApplyVideoTex(player.texture != null ? (Texture)player.texture : rt);
            Debug.Log($"[ClearFogScatterVideo] 停在 {segmentEndTime:0.#}s（完成第 {playedSegments} 段）");
        }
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
        vp.Pause();
        vp.time = 0;
        if (vp.frameCount > 0)
            vp.frame = 0;
        ApplyVideoTex(rt);
        ready = true;
        playedSegments = 0;
        segmentPlaying = false;
        peakLooping = false;
        Debug.Log("[ClearFogScatterVideo] 就绪，停在 0s");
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
                SetupHoldAtZero();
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
