// SPDX-License-Identifier: MIT
// Copyright (c) 2026 boom-cube contributors
using System.Collections;
using DG.Tweening;
using UnityEngine;
using UnityEngine.SceneManagement;

/// <summary>
/// 玩法场景运行时赛博风对齐：雾 / 环境光 / 天空 / 主光 / 墙 / 环光。
/// 不改 SampleScene，不动 house4 层级。
/// </summary>
public class CyberGameplayRestyle : MonoBehaviour
{
    // 更暗环境，让方块投影更沉
    static readonly Color FogAmbient = new Color(0.004f, 0.008f, 0.01f, 1f);

    static CyberGameplayRestyle instance;
    static bool packageEnabled;
    Coroutine retryRoutine;

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
    static void Bootstrap()
    {
        if (instance != null) return;
        var go = new GameObject("CyberGameplayRestyle");
        Object.DontDestroyOnLoad(go);
        instance = go.AddComponent<CyberGameplayRestyle>();
        SceneManager.sceneLoaded += OnSceneLoaded;
        // 默认不改环境；进雾林关再 Apply
    }

    /// <summary>仅雾林关启用赛博环境覆写；经典 house4 关不碰灯光/雾。</summary>
    public static void SetEnabled(bool on)
    {
        packageEnabled = on;
        if (instance == null) Bootstrap();
        if (on)
            instance.BeginApply();
    }

    static void OnSceneLoaded(Scene scene, LoadSceneMode mode)
    {
        if (instance != null && packageEnabled)
            instance.BeginApply();
    }

    void OnDestroy()
    {
        if (instance == this)
        {
            SceneManager.sceneLoaded -= OnSceneLoaded;
            instance = null;
        }
    }

    void BeginApply()
    {
        ApplyAll();
        if (retryRoutine != null)
            StopCoroutine(retryRoutine);
        retryRoutine = StartCoroutine(RetryApply());
    }

    IEnumerator RetryApply()
    {
        // SceneLightManager / 主光常在首帧后才就绪；多刷几次盖住 Awake 默认黄/品红
        for (int i = 0; i < 8; i++)
        {
            yield return null;
            ApplyAll();
        }
        yield return new WaitForSeconds(0.35f);
        ApplyAll();
        retryRoutine = null;
    }

    public void ApplyAll()
    {
        if (!packageEnabled) return;
        ApplyEnvironment();
        ApplySkybox();
        ApplyLightCycle();
        ApplyWallManagers();
    }

    static void ApplyEnvironment()
    {
        RenderSettings.ambientMode = UnityEngine.Rendering.AmbientMode.Flat;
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
        // 默认白光，不强制赛博绿/青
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
        var cycle = AtmosphereLightCycle.Instance != null
            ? AtmosphereLightCycle.Instance
            : Object.FindObjectOfType<AtmosphereLightCycle>(true);
        if (cycle == null) return;

        cycle.presets = BuildCyberPresets();
        if (cycle.presets == null || cycle.presets.Length == 0) return;

        // 只用中性默认档，不切花哨颜色
        cycle.ApplyPreset(cycle.presets[0], false);
        if (cycle.targetLight != null)
        {
            cycle.targetLight.enabled = true;
            cycle.targetLight.color = Color.white;
            cycle.targetLight.shadows = LightShadows.Soft;
            // 阴影尽量压暗（1=最深）
            cycle.targetLight.shadowStrength = 1f;
            cycle.targetLight.shadowBias = 0.05f;
            cycle.targetLight.shadowNormalBias = 0.2f;
            if (cycle.targetLight.intensity < 2f)
                cycle.targetLight.intensity = 2.5f;
        }
    }

    static void ApplyWallManagers()
    {
        // 白色半透明墙（不再用酸绿）
        Color wallWhite = new Color(1f, 1f, 1f, 0.32f);
        Color wallWhiteOpaqueBoost = new Color(1f, 1f, 1f, 1f);

        var m4 = SceneLightManager4.Instance != null
            ? SceneLightManager4.Instance
            : Object.FindObjectOfType<SceneLightManager4>(true);
        if (m4 != null)
        {
            if (!m4.enabled)
                m4.enabled = true;
            if (m4.wallLevel < 2)
                m4.wallLevel = 2;
            EnsureWallColors(ref m4.wallBaseColors, wallWhiteOpaqueBoost);
            m4.brightEmissionColor = new Color(0.85f, 0.9f, 1f, 1f);
            if (m4.panelMaterial != null && m4.wallBaseColors != null && m4.wallBaseColors.Length >= 4)
                m4.changeColor(wallWhiteOpaqueBoost);
            m4.OnLight();
            m4.OnDrum(wallWhiteOpaqueBoost);
            if (m4.emissiveMaterial != null)
                DOTween.Kill(m4.emissiveMaterial);
            ForceEmission(m4.emissiveMaterial, new Color(0.7f, 0.75f, 0.85f, 1f), 0.6f);
            // 最后再涂白色半透明，避免 OnDrum/ApplyWall 盖掉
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

    /// <summary>墙：白色 + 半透明（URP Lit Surface=Transparent）。</summary>
    static void TintWallSemiTransparent(Material mat, Color color)
    {
        if (mat == null) return;
        TintMaterial(mat, color);

        if (mat.HasProperty("_Surface"))
        {
            mat.SetFloat("_Surface", 1f); // Transparent
            if (mat.HasProperty("_Blend"))
                mat.SetFloat("_Blend", 0f); // Alpha
            mat.SetOverrideTag("RenderType", "Transparent");
            mat.SetInt("_SrcBlend", (int)UnityEngine.Rendering.BlendMode.SrcAlpha);
            mat.SetInt("_DstBlend", (int)UnityEngine.Rendering.BlendMode.OneMinusSrcAlpha);
            mat.SetInt("_ZWrite", 0);
            mat.renderQueue = (int)UnityEngine.Rendering.RenderQueue.Transparent;
            mat.EnableKeyword("_SURFACE_TYPE_TRANSPARENT");
            mat.DisableKeyword("_ALPHAPREMULTIPLY_ON");
        }

        // 压低自发光，避免半透明墙发绿光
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
