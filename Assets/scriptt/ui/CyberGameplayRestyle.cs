// SPDX-License-Identifier: MIT
// Copyright (c) 2026 boom-cube contributors
using System.Collections;
using DG.Tweening;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.SceneManagement;

/// <summary>
/// 雾林关运行时赛博覆写。改的是材质副本，关闭 / 回第 1 关时还原共享材质并不透明化。
/// </summary>
public class CyberGameplayRestyle : MonoBehaviour
{
    static readonly Color FogAmbient = new Color(0.004f, 0.008f, 0.01f, 1f);
    static readonly Color ClassicWallColor = new Color(0.55f, 0.58f, 0.62f, 1f);

    static CyberGameplayRestyle instance;
    static bool packageEnabled;
    static bool everAppliedCyber;
    Coroutine retryRoutine;
    Coroutine coldCaptureRoutine;

    // 环境冷快照（进 Play 后、首次赛博覆写前）
    bool envColdCaptured;
    AmbientMode coldAmbientMode;
    Color coldAmbientLight;
    bool coldFog;
    Color coldFogColor;
    Material coldSkybox;
    Color coldSkyTint;
    Color coldSkySkyTint;
    float coldSkyExposure;
    bool coldSkyHadTint;
    bool coldSkyHadSkyTint;
    bool coldSkyHadExposure;

    Color coldLightColor = Color.white;
    float coldLightIntensity = 1f;
    bool coldLightEnabled = true;
    LightShadows coldLightShadows = LightShadows.Soft;
    float coldLightShadowStrength = 1f;
    bool coldLightCaptured;

    // 共享材质引用（绝不被 Tint 半透明）
    Material sharedWall4;
    Material sharedPanel4;
    Material sharedEmis4;
    Material sharedWall1;
    Material sharedEmis1;
    Color[] coldWallColors4;
    Color[] coldWallColors1;
    Color coldBright4;
    Color coldBright1;
    int coldWallLevel4 = 2;
    bool coldM4Captured;
    bool coldM1Captured;

    // 雾林期间用的实例（只改这些）
    Material instWall4;
    Material instPanel4;
    Material instEmis4;
    Material instWall1;
    Material instEmis1;
    bool instancesBound;

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
    static void Bootstrap()
    {
        if (instance != null) return;
        var go = new GameObject("CyberGameplayRestyle");
        Object.DontDestroyOnLoad(go);
        instance = go.AddComponent<CyberGameplayRestyle>();
        SceneManager.sceneLoaded += OnSceneLoaded;
        instance.BeginColdCapture();
    }

    /// <summary>雾林开/关。关闭时还原；未进过雾林则不改墙，避免第一次进第 1 关被刷灰。</summary>
    public static void SetEnabled(bool on)
    {
        if (instance == null) Bootstrap();
        if (on)
        {
            packageEnabled = true;
            instance.BeginApply();
            return;
        }

        packageEnabled = false;
        instance.DisableAndRestore(force: false);
    }

    /// <summary>第 1 关 / 非雾林：若进过雾林或墙已被改成半透明，则强制还原经典外观。</summary>
    public static void ForceClassicLook()
    {
        if (instance == null) Bootstrap();
        packageEnabled = false;
        instance.DisableAndRestore(force: true);
    }

    static void OnSceneLoaded(Scene scene, LoadSceneMode mode)
    {
        if (instance == null) return;
        instance.BeginColdCapture();
        if (packageEnabled)
            instance.BeginApply();
    }

    void OnDestroy()
    {
        if (instance == this)
        {
            SceneManager.sceneLoaded -= OnSceneLoaded;
            instance = null;
        }
        DestroyInst(ref instWall4);
        DestroyInst(ref instPanel4);
        DestroyInst(ref instEmis4);
        DestroyInst(ref instWall1);
        DestroyInst(ref instEmis1);
    }

    static void DestroyInst(ref Material m)
    {
        if (m != null)
        {
            Object.Destroy(m);
            m = null;
        }
    }

    void BeginColdCapture()
    {
        CaptureEnvColdOnce();
        TryCaptureManagersCold();
        if (coldCaptureRoutine != null)
            StopCoroutine(coldCaptureRoutine);
        coldCaptureRoutine = StartCoroutine(ColdCaptureRetry());
    }

    IEnumerator ColdCaptureRetry()
    {
        for (int i = 0; i < 60; i++)
        {
            if (coldM4Captured && coldM1Captured && coldLightCaptured)
                break;
            TryCaptureManagersCold();
            yield return null;
        }
        // 仅当墙已呈半透明（上次 Play 残留）时才修，避免把正常第 1 关墙刷灰
        if (AnyWallLooksTransparent())
            ForceSharedMatsOpaque();
        coldCaptureRoutine = null;
    }

    void CaptureEnvColdOnce()
    {
        if (envColdCaptured) return;
        coldAmbientMode = RenderSettings.ambientMode;
        coldAmbientLight = RenderSettings.ambientLight;
        coldFog = RenderSettings.fog;
        coldFogColor = RenderSettings.fogColor;
        coldSkybox = RenderSettings.skybox;
        if (coldSkybox != null)
        {
            coldSkyHadTint = coldSkybox.HasProperty("_Tint");
            if (coldSkyHadTint) coldSkyTint = coldSkybox.GetColor("_Tint");
            coldSkyHadSkyTint = coldSkybox.HasProperty("_SkyTint");
            if (coldSkyHadSkyTint) coldSkySkyTint = coldSkybox.GetColor("_SkyTint");
            coldSkyHadExposure = coldSkybox.HasProperty("_Exposure");
            if (coldSkyHadExposure) coldSkyExposure = coldSkybox.GetFloat("_Exposure");
        }
        envColdCaptured = true;
    }

    void TryCaptureManagersCold()
    {
        var cycle = AtmosphereLightCycle.Instance != null
            ? AtmosphereLightCycle.Instance
            : Object.FindObjectOfType<AtmosphereLightCycle>(true);
        if (!coldLightCaptured && cycle != null && cycle.targetLight != null
            && !AtmosphereLightCycle.CycleEnabled)
        {
            Light lit = cycle.targetLight;
            coldLightColor = lit.color;
            coldLightIntensity = AtmosphereLightCycle.Chapter1Intensity;
            coldLightEnabled = lit.enabled;
            coldLightShadows = lit.shadows;
            coldLightShadowStrength = lit.shadowStrength;
            coldLightCaptured = true;
        }

        if (!coldM4Captured)
        {
            var m4 = SceneLightManager4.Instance != null
                ? SceneLightManager4.Instance
                : Object.FindObjectOfType<SceneLightManager4>(true);
            if (m4 != null)
            {
                // 若当前已是实例，取回共享引用
                sharedWall4 = PreferShared(sharedWall4, m4.wallMaterial);
                sharedPanel4 = PreferShared(sharedPanel4, m4.panelMaterial);
                sharedEmis4 = PreferShared(sharedEmis4, m4.emissiveMaterial);
                if (m4.wallBaseColors != null)
                    coldWallColors4 = (Color[])m4.wallBaseColors.Clone();
                coldBright4 = m4.brightEmissionColor;
                coldWallLevel4 = m4.wallLevel;
                coldM4Captured = true;
            }
        }

        if (!coldM1Captured)
        {
            var m1 = SceneLightManager1.Instance != null
                ? SceneLightManager1.Instance
                : Object.FindObjectOfType<SceneLightManager1>(true);
            if (m1 != null)
            {
                sharedWall1 = PreferShared(sharedWall1, m1.wallMaterial);
                sharedEmis1 = PreferShared(sharedEmis1, m1.emissiveMaterial);
                if (m1.wallBaseColors != null)
                    coldWallColors1 = (Color[])m1.wallBaseColors.Clone();
                coldBright1 = m1.brightEmissionColor;
                coldM1Captured = true;
            }
        }
    }

    static Material PreferShared(Material existing, Material current)
    {
        if (existing != null) return existing;
        return current;
    }

    void BeginApply()
    {
        everAppliedCyber = true;
        CaptureEnvColdOnce();
        TryCaptureManagersCold();
        BindInstancesToManagers();
        ApplyAll();
        if (retryRoutine != null)
            StopCoroutine(retryRoutine);
        retryRoutine = StartCoroutine(RetryApply());
    }

    void DisableAndRestore(bool force)
    {
        if (retryRoutine != null)
        {
            StopCoroutine(retryRoutine);
            retryRoutine = null;
        }

        // 从未进过雾林：不要动墙/环境，否则第一次进第 1 关会被刷成灰墙
        if (!force && !everAppliedCyber && !AnyWallLooksTransparent())
            return;
        if (force && !everAppliedCyber && !AnyWallLooksTransparent())
            return;

        RestoreClassic();
    }

    bool AnyWallLooksTransparent()
    {
        return LooksTransparent(sharedWall4)
            || LooksTransparent(sharedPanel4)
            || LooksTransparent(sharedWall1)
            || LooksTransparent(SceneLightManager4.Instance != null ? SceneLightManager4.Instance.wallMaterial : null)
            || LooksTransparent(SceneLightManager4.Instance != null ? SceneLightManager4.Instance.panelMaterial : null);
    }

    static bool LooksTransparent(Material mat)
    {
        if (mat == null) return false;
        if (mat.HasProperty("_Surface") && mat.GetFloat("_Surface") > 0.5f)
            return true;
        if (mat.IsKeywordEnabled("_SURFACE_TYPE_TRANSPARENT"))
            return true;
        if (mat.HasProperty("_BaseColor") && mat.GetColor("_BaseColor").a < 0.95f)
            return true;
        if (mat.HasProperty("_Color") && mat.GetColor("_Color").a < 0.95f)
            return true;
        return false;
    }

    IEnumerator RetryApply()
    {
        for (int i = 0; i < 8; i++)
        {
            yield return null;
            if (!packageEnabled) yield break;
            TryCaptureManagersCold();
            BindInstancesToManagers();
            ApplyAll();
        }
        yield return new WaitForSecondsRealtime(0.35f);
        if (!packageEnabled) yield break;
        ApplyAll();
        retryRoutine = null;
    }

    void BindInstancesToManagers()
    {
        var m4 = SceneLightManager4.Instance != null
            ? SceneLightManager4.Instance
            : Object.FindObjectOfType<SceneLightManager4>(true);
        if (m4 != null)
        {
            if (sharedWall4 == null) sharedWall4 = m4.wallMaterial;
            if (sharedPanel4 == null) sharedPanel4 = m4.panelMaterial;
            if (sharedEmis4 == null) sharedEmis4 = m4.emissiveMaterial;

            instWall4 = EnsureInst(ref instWall4, sharedWall4);
            instPanel4 = EnsureInst(ref instPanel4, sharedPanel4);
            instEmis4 = EnsureInst(ref instEmis4, sharedEmis4);
            if (instWall4 != null) m4.wallMaterial = instWall4;
            if (instPanel4 != null) m4.panelMaterial = instPanel4;
            if (instEmis4 != null) m4.emissiveMaterial = instEmis4;
        }

        var m1 = SceneLightManager1.Instance != null
            ? SceneLightManager1.Instance
            : Object.FindObjectOfType<SceneLightManager1>(true);
        if (m1 != null)
        {
            if (sharedWall1 == null) sharedWall1 = m1.wallMaterial;
            if (sharedEmis1 == null) sharedEmis1 = m1.emissiveMaterial;
            instWall1 = EnsureInst(ref instWall1, sharedWall1);
            instEmis1 = EnsureInst(ref instEmis1, sharedEmis1);
            if (instWall1 != null) m1.wallMaterial = instWall1;
            if (instEmis1 != null) m1.emissiveMaterial = instEmis1;
        }

        instancesBound = true;
    }

    static Material EnsureInst(ref Material inst, Material shared)
    {
        if (shared == null) return null;
        if (inst == null)
            inst = new Material(shared);
        return inst;
    }

    void RestoreClassic()
    {
        // 把 manager 指回共享材质，并强制不透明（修脏资产）
        var m4 = SceneLightManager4.Instance != null
            ? SceneLightManager4.Instance
            : Object.FindObjectOfType<SceneLightManager4>(true);
        if (m4 != null)
        {
            if (m4.wallMaterial != null) DOTween.Kill(m4.wallMaterial);
            if (m4.panelMaterial != null) DOTween.Kill(m4.panelMaterial);
            if (m4.emissiveMaterial != null) DOTween.Kill(m4.emissiveMaterial);
            if (sharedWall4 != null) m4.wallMaterial = sharedWall4;
            if (sharedPanel4 != null) m4.panelMaterial = sharedPanel4;
            if (sharedEmis4 != null) m4.emissiveMaterial = sharedEmis4;
            if (coldWallColors4 != null)
                m4.wallBaseColors = (Color[])coldWallColors4.Clone();
            m4.brightEmissionColor = coldBright4;
            m4.wallLevel = coldWallLevel4;
        }

        var m1 = SceneLightManager1.Instance != null
            ? SceneLightManager1.Instance
            : Object.FindObjectOfType<SceneLightManager1>(true);
        if (m1 != null)
        {
            if (sharedWall1 != null) m1.wallMaterial = sharedWall1;
            if (sharedEmis1 != null) m1.emissiveMaterial = sharedEmis1;
            if (coldWallColors1 != null)
                m1.wallBaseColors = (Color[])coldWallColors1.Clone();
            m1.brightEmissionColor = coldBright1;
        }

        // 共享材质在雾林期间不应被改；若仍呈半透明（历史脏资产）再修
        if (AnyWallLooksTransparent())
            ForceSharedMatsOpaque();

        if (envColdCaptured)
        {
            RenderSettings.ambientMode = coldAmbientMode;
            RenderSettings.ambientLight = coldAmbientLight;
            RenderSettings.fog = coldFog;
            RenderSettings.fogColor = coldFogColor;
            RenderSettings.skybox = coldSkybox;
            if (coldSkybox != null)
            {
                if (coldSkyHadTint) coldSkybox.SetColor("_Tint", coldSkyTint);
                if (coldSkyHadSkyTint) coldSkybox.SetColor("_SkyTint", coldSkySkyTint);
                if (coldSkyHadExposure) coldSkybox.SetFloat("_Exposure", coldSkyExposure);
            }
        }

        if (coldLightCaptured || ChapterUtil.IsChapter1)
        {
            Light lit = AtmosphereLightCycle.FindDirectionalLight3();
            if (lit != null)
            {
                lit.color = AtmosphereLightCycle.Chapter1Color;
                lit.intensity = AtmosphereLightCycle.Chapter1Intensity;
                lit.enabled = true;
                if (coldLightCaptured)
                {
                    lit.shadows = coldLightShadows;
                    lit.shadowStrength = coldLightShadowStrength;
                }
            }
        }

        if (m4 != null)
            m4.ApplyWallImmediatePublic();

        instancesBound = false;
        Debug.Log("[CyberGameplayRestyle] restored classic look");
    }

    void ForceSharedMatsOpaque()
    {
        ForceOpaque(sharedWall4, ClassicWallColor);
        ForceOpaque(sharedPanel4, ClassicWallColor);
        ForceOpaque(sharedWall1, ClassicWallColor);
        // 也扫当前 manager 上的引用（可能仍指着脏共享材质）
        var m4 = SceneLightManager4.Instance;
        if (m4 != null)
        {
            ForceOpaque(m4.wallMaterial, ClassicWallColor);
            ForceOpaque(m4.panelMaterial, ClassicWallColor);
        }
        var m1 = SceneLightManager1.Instance;
        if (m1 != null)
            ForceOpaque(m1.wallMaterial, ClassicWallColor);
    }

    static void ForceOpaque(Material mat, Color color)
    {
        if (mat == null) return;
        if (mat.HasProperty("_BaseColor"))
            mat.SetColor("_BaseColor", color);
        else if (mat.HasProperty("_Color"))
            mat.SetColor("_Color", color);

        if (mat.HasProperty("_Surface"))
        {
            mat.SetFloat("_Surface", 0f); // Opaque
            if (mat.HasProperty("_Blend"))
                mat.SetFloat("_Blend", 0f);
            mat.SetOverrideTag("RenderType", "Opaque");
            mat.SetInt("_SrcBlend", (int)BlendMode.One);
            mat.SetInt("_DstBlend", (int)BlendMode.Zero);
            mat.SetInt("_ZWrite", 1);
            mat.renderQueue = (int)RenderQueue.Geometry;
            mat.DisableKeyword("_SURFACE_TYPE_TRANSPARENT");
            mat.DisableKeyword("_ALPHAPREMULTIPLY_ON");
        }

        if (mat.HasProperty("_EmissionColor"))
        {
            mat.EnableKeyword("_EMISSION");
            mat.SetColor("_EmissionColor", Color.black);
        }
    }

    void ApplyAll()
    {
        if (!packageEnabled) return;
        ApplyEnvironment();
        ApplySkybox();
        ApplyLightCycle();
        ApplyWallManagers();
    }

    static void ApplyEnvironment()
    {
        RenderSettings.ambientMode = AmbientMode.Flat;
        RenderSettings.ambientLight = FogAmbient;
        RenderSettings.fogColor = FogAmbient;

        var fog = Object.FindObjectOfType<DepthFogController>(true);
        if (fog != null)
        {
            fog.enableFog = false;
            fog.fogColor = FogAmbient;
            fog.ApplyFog();
        }
        else if (RenderSettings.fog)
        {
            RenderSettings.fog = false;
        }
    }

    static void ApplySkybox()
    {
        Material sky = RenderSettings.skybox;
        if (sky == null) return;
        if (sky.HasProperty("_Tint"))
            sky.SetColor("_Tint", new Color(0.01f, 0.04f, 0.05f, 1f));
        if (sky.HasProperty("_SkyTint"))
            sky.SetColor("_SkyTint", new Color(0.01f, 0.04f, 0.05f, 1f));
        if (sky.HasProperty("_Exposure"))
            sky.SetFloat("_Exposure", 0.55f);
    }

    public static AtmosphereLightCycle.LightPreset[] BuildCyberPresets()
    {
        Color white = Color.white;
        return new[]
        {
            new AtmosphereLightCycle.LightPreset
            {
                name = "默认",
                localEulerAngles = new Vector3(50f, -35f, 0f),
                color = white,
                intensity = 2.5f
            },
            new AtmosphereLightCycle.LightPreset
            {
                name = "默认2",
                localEulerAngles = new Vector3(50f, -35f, 0f),
                color = white,
                intensity = 2.5f
            },
            new AtmosphereLightCycle.LightPreset
            {
                name = "默认3",
                localEulerAngles = new Vector3(50f, -35f, 0f),
                color = white,
                intensity = 2.5f
            },
            new AtmosphereLightCycle.LightPreset
            {
                name = "默认4",
                localEulerAngles = new Vector3(50f, -35f, 0f),
                color = white,
                intensity = 2.5f
            }
        };
    }

    static void ApplyLightCycle()
    {
        Light lit = AtmosphereLightCycle.FindDirectionalLight3();
        var cycle = AtmosphereLightCycle.Instance != null
            ? AtmosphereLightCycle.Instance
            : Object.FindObjectOfType<AtmosphereLightCycle>(true);
        if (cycle != null)
        {
            cycle.presets = BuildCyberPresets();
            if (cycle.presets != null && cycle.presets.Length > 0)
                cycle.ApplyPreset(cycle.presets[0], false);
        }

        // 雾林可以临时提亮；若当前是第一章锁定模式，由 AtmosphereLightCycle.LateUpdate 再压回 1
        if (lit != null)
        {
            lit.enabled = true;
            lit.color = Color.white;
            lit.shadows = LightShadows.Soft;
            lit.shadowStrength = 1f;
            lit.shadowBias = 0.05f;
            lit.shadowNormalBias = 0.2f;
            if (!AtmosphereLightCycle.LockToChapter1Preset && lit.intensity < 2f)
                lit.intensity = 2.5f;
        }
    }

    static void ApplyWallManagers()
    {
        Color wallWhite = new Color(1f, 1f, 1f, 0.32f);
        Color wallWhiteOpaqueBoost = new Color(1f, 1f, 1f, 1f);

        var m4 = SceneLightManager4.Instance != null
            ? SceneLightManager4.Instance
            : Object.FindObjectOfType<SceneLightManager4>(true);
        if (m4 != null)
        {
            if (!m4.enabled) m4.enabled = true;
            if (m4.wallLevel < 2) m4.wallLevel = 2;
            EnsureWallColors(ref m4.wallBaseColors, wallWhiteOpaqueBoost);
            m4.brightEmissionColor = new Color(0.85f, 0.9f, 1f, 1f);
            if (m4.panelMaterial != null && m4.wallBaseColors != null && m4.wallBaseColors.Length >= 4)
                m4.changeColor(wallWhiteOpaqueBoost);
            m4.OnLight();
            m4.OnDrum(wallWhiteOpaqueBoost);
            if (m4.emissiveMaterial != null)
                DOTween.Kill(m4.emissiveMaterial);
            ForceEmission(m4.emissiveMaterial, new Color(0.7f, 0.75f, 0.85f, 1f), 0.6f);
            if (m4.wallMaterial != null)
            {
                DOTween.Kill(m4.wallMaterial);
                TintWallSemiTransparent(m4.wallMaterial, wallWhite);
            }
            if (m4.panelMaterial != null)
            {
                DOTween.Kill(m4.panelMaterial);
                TintWallSemiTransparent(m4.panelMaterial, wallWhite);
            }
        }

        var m1 = SceneLightManager1.Instance != null
            ? SceneLightManager1.Instance
            : Object.FindObjectOfType<SceneLightManager1>(true);
        if (m1 != null)
        {
            EnsureWallColors(ref m1.wallBaseColors, wallWhiteOpaqueBoost);
            m1.brightEmissionColor = new Color(0.85f, 0.9f, 1f, 1f);
            TintWallSemiTransparent(m1.wallMaterial, wallWhite);
            ForceEmission(m1.emissiveMaterial, new Color(0.7f, 0.75f, 0.85f, 1f), 0.5f);
        }
    }

    static void EnsureWallColors(ref Color[] colors, Color fill)
    {
        if (colors == null || colors.Length == 0)
            colors = new Color[4];
        for (int i = 0; i < colors.Length; i++)
            colors[i] = fill;
    }

    static void TintMaterial(Material mat, Color color)
    {
        if (mat == null) return;
        if (mat.HasProperty("_BaseColor"))
            mat.SetColor("_BaseColor", color);
        if (mat.HasProperty("_Color"))
            mat.SetColor("_Color", color);
    }

    static void TintWallSemiTransparent(Material mat, Color color)
    {
        if (mat == null) return;
        TintMaterial(mat, color);
        if (mat.HasProperty("_Surface"))
        {
            mat.SetFloat("_Surface", 1f);
            if (mat.HasProperty("_Blend"))
                mat.SetFloat("_Blend", 0f);
            mat.SetOverrideTag("RenderType", "Transparent");
            mat.SetInt("_SrcBlend", (int)BlendMode.SrcAlpha);
            mat.SetInt("_DstBlend", (int)BlendMode.OneMinusSrcAlpha);
            mat.SetInt("_ZWrite", 0);
            mat.renderQueue = (int)RenderQueue.Transparent;
            mat.EnableKeyword("_SURFACE_TYPE_TRANSPARENT");
            mat.DisableKeyword("_ALPHAPREMULTIPLY_ON");
        }
        if (mat.HasProperty("_EmissionColor"))
        {
            mat.EnableKeyword("_EMISSION");
            mat.SetColor("_EmissionColor", new Color(0.15f, 0.17f, 0.2f, 1f));
        }
    }

    static void ForceEmission(Material mat, Color color, float intensity)
    {
        if (mat == null || !mat.HasProperty("_EmissionColor")) return;
        mat.EnableKeyword("_EMISSION");
        mat.SetColor("_EmissionColor", color * intensity);
    }
}
