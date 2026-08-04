// SPDX-License-Identifier: MIT
// Copyright (c) 2026 boom-cube contributors
using System.Collections;
using UnityEngine;
using UnityEngine.Rendering;

/// <summary>
/// 第一章第 3 / 5 关背景：与雾林视频同一套路——URP/Unlit 贴在主相机 Quad 上。
/// 窗外图经 CG Blit 叠雨滴进 RT；Blit 失败时直接贴静图，避免再出纯黑。
/// </summary>
public class QuadRainGlassBackdrop : MonoBehaviour
{
    const string WindowTexResource = "Backgrounds/quad_rain_window_view";

    static QuadRainGlassBackdrop instance;
    static bool wantActive;

    Texture2D windowTex;
    RenderTexture rt;
    Material blitMat;
    Material displayMat;
    MeshRenderer boundQuad;
    Coroutine bindRoutine;
    bool loggedOk;
    bool blitOk;

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
    static void Bootstrap()
    {
        if (instance != null) return;
        var go = new GameObject("QuadRainGlassBackdrop");
        Object.DontDestroyOnLoad(go);
        instance = go.AddComponent<QuadRainGlassBackdrop>();
    }

    public static void Apply()
    {
        Bootstrap();
        wantActive = true;
        instance.loggedOk = false;
        instance.KickBind();
    }

    /// <summary>进关加载时把窗外静图读进内存。</summary>
    public static void PreloadForGameplay()
    {
        Bootstrap();
        instance.EnsureAssets();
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
        Debug.Log("[QuadRainGlassBackdrop] Clear");
    }

    void KickBind()
    {
        BindAndDraw();
        if (bindRoutine != null)
            StopCoroutine(bindRoutine);
        bindRoutine = StartCoroutine(BindFrames());
    }

    IEnumerator BindFrames()
    {
        // 多帧重绑，盖过 ClearFog / 其它系统晚一帧刷黑
        for (int i = 0; i < 30; i++)
        {
            if (!wantActive) yield break;
            BindAndDraw();
            yield return null;
        }
        bindRoutine = null;
    }

    void LateUpdate()
    {
        if (!wantActive) return;
        BindAndDraw();
    }

    void BindAndDraw()
    {
        if (!EnsureAssets())
            return;

        MeshRenderer quad = ResolveMainBackdropQuad();
        if (quad == null)
        {
            if (!loggedOk)
                Debug.LogWarning("[QuadRainGlassBackdrop] 找不到主相机背景 Quad（FitQuadToCamera）");
            return;
        }

        Texture showTex = windowTex;

        // 雨滴 Blit：必须用 CG Blit Shader；失败则退回静图，绝不拿黑 RT 糊脸
        if (blitMat != null && windowTex != null && rt != null)
        {
            blitMat.SetFloat("_RainTime", Time.unscaledTime);
            blitMat.SetFloat("_Amount", 0.92f);
            blitMat.SetFloat("_Refract", 0.032f);
            blitMat.SetFloat("_Speed", 0.42f);
            Graphics.Blit(windowTex, rt, blitMat);
            showTex = rt;
            blitOk = true;
        }
        else
        {
            blitOk = false;
        }

        FitQuad(quad);
        quad.gameObject.SetActive(true);
        if (!quad.gameObject.activeInHierarchy)
            Debug.LogWarning("[QuadRainGlassBackdrop] Quad 所在层级未激活: " + GetPath(quad.transform));

        quad.enabled = true;
        quad.shadowCastingMode = ShadowCastingMode.Off;
        quad.receiveShadows = false;
        quad.lightProbeUsage = LightProbeUsage.Off;
        quad.reflectionProbeUsage = ReflectionProbeUsage.Off;

        // 夜景贴图偏暗，略提亮色乘，避免看起来像「纯黑没效果」
        Color lift = new Color(1.55f, 1.55f, 1.65f, 1f);
        if (displayMat.HasProperty("_BaseColor"))
            displayMat.SetColor("_BaseColor", lift);
        if (displayMat.HasProperty("_Color"))
            displayMat.SetColor("_Color", lift);
        if (displayMat.HasProperty("_BaseMap"))
            displayMat.SetTexture("_BaseMap", showTex);
        if (displayMat.HasProperty("_MainTex"))
            displayMat.SetTexture("_MainTex", showTex);
        displayMat.mainTexture = showTex;

        // 强制覆盖，避免 sharedMaterial 被黑底材质抢走后不同步
        quad.sharedMaterial = displayMat;
        quad.material = displayMat;
        boundQuad = quad;

        Camera cam = quad.GetComponentInParent<Camera>();
        if (cam == null) cam = Camera.main;
        if (cam != null)
        {
            cam.clearFlags = CameraClearFlags.SolidColor;
            // 略亮于纯黑，便于区分「没贴图」vs「贴了夜景」
            cam.backgroundColor = new Color(0.05f, 0.07f, 0.1f, 1f);
        }

        if (!loggedOk)
        {
            loggedOk = true;
            Debug.Log(
                "[QuadRainGlassBackdrop] 已绑定 Quad=" + quad.name +
                " path=" + GetPath(quad.transform) +
                " display=" + displayMat.shader.name +
                " tex=" + (windowTex != null ? windowTex.name : "NULL") +
                " blit=" + blitOk +
                " level=" + StatusContant.levelIndex);
        }
    }

    bool EnsureAssets()
    {
        if (windowTex == null)
        {
            windowTex = Resources.Load<Texture2D>(WindowTexResource);
            if (windowTex == null)
            {
                Debug.LogError(
                    "[QuadRainGlassBackdrop] 缺少贴图 Resources/" + WindowTexResource +
                    ".png —— 请确认 Assets/Resources/Backgrounds/quad_rain_window_view.png 存在并被 Unity 导入");
                // 运行时造一张可见的深蓝灰，避免继续纯黑
                windowTex = new Texture2D(4, 4, TextureFormat.RGBA32, false);
                Color c = new Color(0.12f, 0.16f, 0.28f, 1f);
                var px = new Color[16];
                for (int i = 0; i < 16; i++) px[i] = c;
                windowTex.SetPixels(px);
                windowTex.Apply();
                windowTex.name = "QuadRainGlass_Fallback";
            }
        }

        if (rt == null)
        {
            rt = new RenderTexture(Mathf.Max(8, Screen.width), Mathf.Max(8, Screen.height), 0, RenderTextureFormat.ARGB32);
            rt.name = "QuadRainGlass_RT";
            rt.Create();
        }
        else if (rt.width != Screen.width || rt.height != Screen.height)
        {
            if (Screen.width > 8 && Screen.height > 8)
            {
                rt.Release();
                Destroy(rt);
                rt = new RenderTexture(Screen.width, Screen.height, 0, RenderTextureFormat.ARGB32);
                rt.name = "QuadRainGlass_RT";
                rt.Create();
            }
        }

        if (blitMat == null)
        {
            // CG Blit 专用；不要用 BoomCube/ScreenRainGlass（URP HLSL + Graphics.Blit 会出黑图）
            Shader blitSh = Shader.Find("BoomCube/RainGlassBlit");
            if (blitSh != null)
                blitMat = new Material(blitSh) { name = "QuadRainGlass_Blit", hideFlags = HideFlags.DontSave };
            else
                Debug.LogWarning("[QuadRainGlassBackdrop] BoomCube/RainGlassBlit 未找到，将只显示窗外静图");
        }

        if (displayMat == null)
        {
            Shader sh = Shader.Find("Universal Render Pipeline/Unlit");
            if (sh == null) sh = Shader.Find("Custom/UnlitTextureNoFog");
            if (sh == null) sh = Shader.Find("Unlit/Texture");
            if (sh == null) sh = Shader.Find("Sprites/Default");
            if (sh == null)
            {
                Debug.LogError("[QuadRainGlassBackdrop] 找不到任何 Unlit Shader");
                return false;
            }

            displayMat = new Material(sh)
            {
                name = "QuadRainGlass_Display",
                hideFlags = HideFlags.DontSave
            };
            Debug.Log("[QuadRainGlassBackdrop] display shader=" + sh.name + " tex=" + windowTex.name);
        }

        return true;
    }

    static void FitQuad(MeshRenderer quad)
    {
        Camera cam = quad.GetComponentInParent<Camera>();
        if (cam == null) cam = Camera.main;
        if (cam == null) return;

        var fit = quad.GetComponent<FitQuadToCamera>();
        float d = 80f;
        if (fit != null)
        {
            if (fit.cam == null) fit.cam = cam;
            if (fit.distance > 1f) d = fit.distance;
        }
        else
        {
            d = Mathf.Abs(quad.transform.localPosition.z);
            if (d < 1f) d = 80f;
        }

        float h = 2f * d * Mathf.Tan(cam.fieldOfView * 0.5f * Mathf.Deg2Rad);
        float w = h * cam.aspect;
        // 防止 scale 异常导致看不见
        if (w < 0.01f || h < 0.01f || float.IsNaN(w) || float.IsNaN(h))
        {
            w = 160f;
            h = 90f;
        }
        quad.transform.localScale = new Vector3(w, h, 1f);

        Vector3 lp = quad.transform.localPosition;
        if (Mathf.Abs(lp.z) < 1f)
            quad.transform.localPosition = new Vector3(lp.x, lp.y, d);
        // 朝向保持场景里 FitQuad 原样（与第 2 关视频一致），不要每帧扭旋转
    }

    static MeshRenderer ResolveMainBackdropQuad()
    {
        MeshRenderer cached = ClearFogScatterVideo.TryGetBackdropQuad();
        if (IsUsableBackdrop(cached))
            return cached;

        Camera cam = Camera.main;
        if (cam == null)
        {
            foreach (var c in Object.FindObjectsOfType<Camera>(true))
            {
                if (c != null && c.CompareTag("MainCamera"))
                {
                    cam = c;
                    break;
                }
            }
        }
        if (cam == null) return null;

        var fits = cam.GetComponentsInChildren<FitQuadToCamera>(true);
        FitQuadToCamera best = null;
        for (int i = 0; i < fits.Length; i++)
        {
            if (fits[i] == null) continue;
            if (best == null || fits[i].distance > best.distance)
                best = fits[i];
        }
        if (best != null)
        {
            var mr = best.GetComponent<MeshRenderer>();
            if (mr != null) return mr;
        }

        Transform t = cam.transform.Find("Quad");
        return t != null ? t.GetComponent<MeshRenderer>() : null;
    }

    static bool IsUsableBackdrop(MeshRenderer mr)
    {
        if (mr == null) return false;
        // 允许 inactive，我们会 SetActive(true)
        return mr.GetComponent<FitQuadToCamera>() != null || mr.name.IndexOf("Quad", System.StringComparison.OrdinalIgnoreCase) >= 0;
    }

    static string GetPath(Transform t)
    {
        if (t == null) return "";
        string p = t.name;
        while (t.parent != null)
        {
            t = t.parent;
            p = t.name + "/" + p;
        }
        return p;
    }

    void OnDestroy()
    {
        if (rt != null)
        {
            rt.Release();
            Destroy(rt);
        }
        if (blitMat != null) Destroy(blitMat);
        if (displayMat != null) Destroy(displayMat);
        if (instance == this) instance = null;
    }
}
