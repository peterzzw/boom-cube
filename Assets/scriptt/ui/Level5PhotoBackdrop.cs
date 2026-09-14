// SPDX-License-Identifier: MIT
// Copyright (c) 2026 boom-cube contributors
using System.Collections;
using System.Collections.Generic;
using System.IO;
using UnityEngine;
using UnityEngine.Rendering;

/// <summary>
/// 选关第三章：背景静图常驻缓存；进关预热 GPU，消除时只换前面面板贴图。
/// （效果由原第一章第 5 关迁来。）
/// </summary>
public class Level5PhotoBackdrop : MonoBehaviour
{
    static readonly string[] ResourceNames =
    {
        "level5_photo_01",
        "level5_photo_02",
        "level5_photo_03",
        "level5_photo_04",
        "level5_photo_05",
    };

    const string ResourceFolder = "Backgrounds/Level5";

    static Level5PhotoBackdrop instance;
    static bool wantActive;
    static bool cacheReady;
    static bool gpuWarmed;

    static readonly List<Texture2D> photos = new List<Texture2D>(8);
    static Material displayMat;
    static MeshRenderer boundQuad;
    static Texture2D currentTex;
    static int index;
    static bool quadBound;

    Coroutine bindRoutine;
    Coroutine warmRoutine;

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
    static void Bootstrap()
    {
        if (instance != null) return;
        var go = new GameObject("Level5PhotoBackdrop");
        Object.DontDestroyOnLoad(go);
        instance = go.AddComponent<Level5PhotoBackdrop>();
        // 启动后尽快把图读进内存，避免进第 11 关时同步解码卡死
        instance.StartCoroutine(instance.PreloadCacheRoutine());
    }

    /// <summary>进关加载时主动把静图读进内存（不做 GPU 预热，避免卡启动）。</summary>
    public static void PreloadForGameplay()
    {
        Bootstrap();
        instance.EnsureCacheSynced();
    }

    public static bool IsGpuWarmed => gpuWarmed;

    /// <summary>第 11 关加载条期间分帧预热 GPU，进关瞬间就不再尖刺。</summary>
    public static IEnumerator CoWarmDuringLoading()
    {
        Bootstrap();
        instance.EnsureCacheSynced();
        if (gpuWarmed) yield break;
        if (instance.warmRoutine != null)
        {
            while (!gpuWarmed)
                yield return null;
            yield break;
        }
        yield return instance.WarmGpuRoutine();
    }

    public static void Apply()
    {
        Bootstrap();
        wantActive = true;
        index = 0;
        instance.EnsureCacheSynced();
        SetVideoQuadVisible(false);
        SetPhotoQuadVisible(true);
        // 已绑过就只换第一张，避免每次进关再跑 30 帧重绑
        if (!quadBound || boundQuad == null)
            instance.KickBind();
        else
            instance.SwapTextureFast(photos.Count > 0 ? photos[0] : null);
        if (!gpuWarmed)
            instance.KickWarmGpu();
    }

    public static void Clear()
    {
        wantActive = false;
        if (instance == null) return;
        if (instance.bindRoutine != null)
        {
            instance.StopCoroutine(instance.bindRoutine);
            instance.bindRoutine = null;
        }

        // 静图关结束：藏 Quad2。曲线关不要把视频 Quad 抢回来盖住画线。
        SetPhotoQuadVisible(false);
        if (!ChapterUtil.UsesChapter3Scene && !EndlessMode.Active)
            SetVideoQuadVisible(true);
        boundQuad = null;
        quadBound = false;
        currentTex = null;
        Debug.Log("[Level5PhotoBackdrop] Clear → Quad2 隐藏，Quad 恢复");
    }

    /// <summary>消除后切下一张：只换已缓存贴图，不做加载/缩放。</summary>
    public static void AdvanceOnClear()
    {
        if (!wantActive || instance == null) return;
        if (photos.Count == 0)
        {
            instance.EnsureCacheSynced();
            if (photos.Count == 0) return;
        }
        index = (index + 1) % photos.Count;
        instance.SwapTextureFast(photos[index]);
    }

    void KickBind()
    {
        BindFull();
        if (bindRoutine != null)
            StopCoroutine(bindRoutine);
        bindRoutine = StartCoroutine(BindFrames());
    }

    void KickWarmGpu()
    {
        if (warmRoutine != null)
            StopCoroutine(warmRoutine);
        warmRoutine = StartCoroutine(WarmGpuRoutine());
    }

    IEnumerator PreloadCacheRoutine()
    {
        yield return null;
        yield return null;
        EnsureCacheSynced();
        // GPU 预热留给真正进静图关 Apply()，避免一进主菜单就卡
    }

    IEnumerator BindFrames()
    {
        for (int i = 0; i < 30; i++)
        {
            if (!wantActive) yield break;
            if (!quadBound)
                BindFull();
            else
                SwapTextureFast(photos[Mathf.Clamp(index, 0, photos.Count - 1)]);
            yield return null;
        }
        bindRoutine = null;
    }

    IEnumerator WarmGpuRoutine()
    {
        EnsureCacheSynced();
        EnsureDisplayMat();
        if (photos.Count == 0 || displayMat == null)
            yield break;

        // 用小 RT Blit 把每张图踢上 GPU，分帧做，避免一帧尖刺
        var rt = RenderTexture.GetTemporary(64, 64, 0, RenderTextureFormat.ARGB32);
        for (int i = 0; i < photos.Count; i++)
        {
            if (photos[i] == null) continue;
            Graphics.Blit(photos[i], rt);
            // 顺带让材质认一遍，减少首次 SetTexture 卡顿
            if (displayMat.HasProperty("_BaseMap"))
                displayMat.SetTexture("_BaseMap", photos[i]);
            if (displayMat.HasProperty("_MainTex"))
                displayMat.SetTexture("_MainTex", photos[i]);
            displayMat.mainTexture = photos[i];
            yield return null;
        }
        RenderTexture.ReleaseTemporary(rt);

        // 预热完贴回当前索引
        if (wantActive && photos.Count > 0)
            SwapTextureFast(photos[Mathf.Clamp(index, 0, photos.Count - 1)]);

        gpuWarmed = true;
        warmRoutine = null;
        Debug.Log("[Level5PhotoBackdrop] GPU 预热完成 photos=" + photos.Count);
    }

    void LateUpdate()
    {
        if (!wantActive) return;
        // 仅在尚未钉住 Quad 时重绑；钉住后靠 Advance 换图
        if (!quadBound)
            BindFull();
    }

    void BindFull()
    {
        EnsureCacheSynced();
        if (photos.Count == 0) return;
        EnsureDisplayMat();

        MeshRenderer quad = ResolveQuad();
        if (quad == null)
        {
            Debug.LogError("[Level5PhotoBackdrop] 主相机下找不到 Quad2，请确认已创建并命名为 Quad2");
            return;
        }

        // 第一章视频板与静图板分离：静图关只亮 Quad2
        SetVideoQuadVisible(false);
        FitAndEnableQuad(quad);
        boundQuad = quad;
        SwapTextureFast(photos[Mathf.Clamp(index, 0, photos.Count - 1)]);
        quadBound = true;

        Camera cam = quad.GetComponentInParent<Camera>();
        if (cam == null) cam = Camera.main;
        if (cam != null)
        {
            cam.clearFlags = CameraClearFlags.SolidColor;
            cam.backgroundColor = new Color(0.04f, 0.05f, 0.08f, 1f);
        }
    }

    void SwapTextureFast(Texture2D tex)
    {
        if (tex == null) return;
        EnsureDisplayMat();
        if (displayMat == null) return;

        if (currentTex == tex && boundQuad != null && boundQuad.enabled)
        {
            // 已是当前图：确保材质仍挂着即可
            if (boundQuad.sharedMaterial != displayMat)
                boundQuad.sharedMaterial = displayMat;
            return;
        }

        currentTex = tex;
        if (displayMat.HasProperty("_BaseColor"))
            displayMat.SetColor("_BaseColor", Color.white);
        if (displayMat.HasProperty("_Color"))
            displayMat.SetColor("_Color", Color.white);
        if (displayMat.HasProperty("_BaseMap"))
            displayMat.SetTexture("_BaseMap", tex);
        if (displayMat.HasProperty("_MainTex"))
            displayMat.SetTexture("_MainTex", tex);
        displayMat.mainTexture = tex;

        // 只贴 Quad2，不再同步到 ClearFogScatterVideo 的视频 Quad
        if (boundQuad == null)
            boundQuad = ResolveQuad();
        if (boundQuad != null)
        {
            boundQuad.enabled = true;
            boundQuad.sharedMaterial = displayMat;
        }
    }

    void EnsureCacheSynced()
    {
        if (cacheReady && photos.Count > 0) return;
        LoadAllPhotosIntoCache();
    }

    static void LoadAllPhotosIntoCache()
    {
        if (cacheReady && photos.Count > 0) return;
        photos.Clear();

        for (int i = 0; i < ResourceNames.Length; i++)
        {
            string path = ResourceFolder + "/" + ResourceNames[i];
            var t = Resources.Load<Texture2D>(path);
            if (t != null)
                photos.Add(t);
        }

        if (photos.Count == 0)
        {
            string dir = Path.Combine(Application.dataPath, "Resources", "Backgrounds", "Level5");
            for (int i = 0; i < ResourceNames.Length; i++)
            {
                string file = Path.Combine(dir, ResourceNames[i] + ".png");
                if (!File.Exists(file)) continue;
                try
                {
                    byte[] bytes = File.ReadAllBytes(file);
                    var tex = new Texture2D(2, 2, TextureFormat.RGBA32, false, false);
                    if (tex.LoadImage(bytes, true))
                    {
                        tex.name = ResourceNames[i] + "_cached";
                        tex.wrapMode = TextureWrapMode.Clamp;
                        tex.filterMode = FilterMode.Bilinear;
                        tex.anisoLevel = 1;
                        photos.Add(tex);
                    }
                    else Destroy(tex);
                }
                catch (System.Exception e)
                {
                    Debug.LogWarning("[Level5PhotoBackdrop] LoadImage 失败 " + file + " : " + e.Message);
                }
            }
        }

        if (photos.Count == 0)
        {
            var fallback = new Texture2D(64, 64, TextureFormat.RGBA32, false);
            var px = new Color[64 * 64];
            for (int y = 0; y < 64; y++)
            for (int x = 0; x < 64; x++)
                px[y * 64 + x] = Color.Lerp(
                    new Color(0.15f, 0.35f, 0.75f),
                    new Color(0.05f, 0.08f, 0.18f),
                    y / 63f);
            fallback.SetPixels(px);
            fallback.Apply(false, true);
            fallback.name = "Level5Photo_Fallback";
            photos.Add(fallback);
        }

        cacheReady = photos.Count > 0;
        gpuWarmed = false;
        Debug.Log("[Level5PhotoBackdrop] 缓存 " + photos.Count + " 张背景图");
    }

    static void EnsureDisplayMat()
    {
        if (displayMat != null) return;
        Shader sh = Shader.Find("Universal Render Pipeline/Unlit");
        if (sh == null) sh = Shader.Find("Custom/UnlitTextureNoFog");
        if (sh == null) sh = Shader.Find("Unlit/Texture");
        if (sh == null) sh = Shader.Find("Sprites/Default");
        if (sh == null) return;
        displayMat = new Material(sh)
        {
            name = "Level5Photo_CachedDisplay",
            hideFlags = HideFlags.DontSave
        };
    }

    static void FitAndEnableQuad(MeshRenderer quad)
    {
        Transform t = quad.transform;
        while (t != null)
        {
            if (!t.gameObject.activeSelf)
                t.gameObject.SetActive(true);
            t = t.parent;
        }

        quad.enabled = true;
        quad.shadowCastingMode = ShadowCastingMode.Off;
        quad.receiveShadows = false;
        quad.lightProbeUsage = LightProbeUsage.Off;
        quad.reflectionProbeUsage = ReflectionProbeUsage.Off;

        Camera cam = quad.GetComponentInParent<Camera>();
        if (cam == null) cam = ResolveMainCamera();
        if (cam == null) return;

        var fitter = quad.GetComponent<FitQuadToCamera>();
        if (fitter != null && fitter.cam == null)
            fitter.cam = cam;

        float d = Mathf.Abs(quad.transform.localPosition.z);
        if (d < 1f && fitter != null && fitter.distance > 1f)
            d = fitter.distance;
        if (d < 1f) d = 80f;
        float h = 2f * d * Mathf.Tan(cam.fieldOfView * 0.5f * Mathf.Deg2Rad);
        quad.transform.localScale = new Vector3(h * cam.aspect, h, 1f);
        Vector3 lp = quad.transform.localPosition;
        if (Mathf.Abs(lp.z) < 1f)
            quad.transform.localPosition = new Vector3(lp.x, lp.y, d);
    }

    /// <summary>静图专用：主相机下的 Quad2（与第一章视频 Quad 分离）。</summary>
    static MeshRenderer ResolveQuad()
    {
        if (boundQuad != null && boundQuad) return boundQuad;

        Camera cam = ResolveMainCamera();
        if (cam == null) return null;

        Transform q2 = FindChildNamed(cam.transform, "Quad2");
        if (q2 == null)
        {
            Debug.LogWarning("[Level5PhotoBackdrop] 未找到 Quad2");
            return null;
        }

        return q2.GetComponent<MeshRenderer>();
    }

    static Camera ResolveMainCamera()
    {
        Camera cam = Camera.main;
        if (cam != null) return cam;
        foreach (var c in Object.FindObjectsOfType<Camera>(true))
        {
            if (c != null && c.CompareTag("MainCamera"))
                return c;
        }
        return null;
    }

    static Transform FindChildNamed(Transform root, string name)
    {
        if (root == null) return null;
        Transform direct = root.Find(name);
        if (direct != null) return direct;
        for (int i = 0; i < root.childCount; i++)
        {
            Transform c = root.GetChild(i);
            if (c.name == name) return c;
            Transform nested = FindChildNamed(c, name);
            if (nested != null) return nested;
        }
        return null;
    }

    static void SetPhotoQuadVisible(bool on)
    {
        Camera cam = ResolveMainCamera();
        if (cam == null) return;
        Transform q2 = FindChildNamed(cam.transform, "Quad2");
        if (q2 == null) return;
        if (q2.gameObject.activeSelf != on)
            q2.gameObject.SetActive(on);
        var mr = q2.GetComponent<MeshRenderer>();
        if (mr != null)
            mr.enabled = on;
    }

    static void SetVideoQuadVisible(bool on)
    {
        Camera cam = ResolveMainCamera();
        if (cam == null) return;
        // 只动名为 Quad 的节点，不动 Quad2 / Quad (1) 等
        Transform q = cam.transform.Find("Quad");
        if (q == null)
        {
            for (int i = 0; i < cam.transform.childCount; i++)
            {
                Transform c = cam.transform.GetChild(i);
                if (c.name == "Quad")
                {
                    q = c;
                    break;
                }
            }
        }
        if (q == null) return;
        if (q.gameObject.activeSelf != on)
            q.gameObject.SetActive(on);
        var mr = q.GetComponent<MeshRenderer>();
        if (mr != null)
            mr.enabled = on;
    }

    void OnDestroy()
    {
        if (instance == this) instance = null;
    }
}
