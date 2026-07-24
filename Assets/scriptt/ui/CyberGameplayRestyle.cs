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
    static readonly Color CyanNeon = new Color(0f, 0.94f, 1f, 1f);

    static CyberGameplayRestyle instance;
    Coroutine retryRoutine;

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
    static void Bootstrap()
    {
        if (instance != null) return;
        var go = new GameObject("CyberGameplayRestyle");
        Object.DontDestroyOnLoad(go);
        instance = go.AddComponent<CyberGameplayRestyle>();
        SceneManager.sceneLoaded += OnSceneLoaded;
        instance.BeginApply();
    }

    static void OnSceneLoaded(Scene scene, LoadSceneMode mode)
    {
        if (instance != null)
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
        Color acid = GameUtils.UnifiedBlockColor;

        var m4 = SceneLightManager4.Instance != null
            ? SceneLightManager4.Instance
            : Object.FindObjectOfType<SceneLightManager4>(true);
        if (m4 != null)
        {
            if (!m4.enabled)
                m4.enabled = true;
            // 场景 wallLevel=0 时强度全 0；档位乘子约 0.1，底色需抬高才看得见
            if (m4.wallLevel < 2)
                m4.wallLevel = 2;
            Color wallBase = acid * 5f;
            EnsureWallColors(ref m4.wallBaseColors, wallBase);
            m4.brightEmissionColor = acid;
            if (m4.panelMaterial != null && m4.wallBaseColors != null && m4.wallBaseColors.Length >= 4)
                m4.changeColor(wallBase);
            if (m4.wallMaterial != null)
            {
                DOTween.Kill(m4.wallMaterial);
                TintMaterial(m4.wallMaterial, acid * 0.55f);
            }
            if (m4.panelMaterial != null)
            {
                DOTween.Kill(m4.panelMaterial);
                TintMaterial(m4.panelMaterial, acid);
            }
            // Awake 里 OffLight 会把灯压暗：强制拉亮
            m4.OnLight();
            m4.OnDrum(acid);
            if (m4.emissiveMaterial != null)
                DOTween.Kill(m4.emissiveMaterial);
            ForceEmission(m4.emissiveMaterial, acid, 1.6f);
        }

        var m1 = SceneLightManager1.Instance != null
            ? SceneLightManager1.Instance
            : Object.FindObjectOfType<SceneLightManager1>(true);
        if (m1 != null)
        {
            EnsureWallColors(ref m1.wallBaseColors, acid);
            m1.brightEmissionColor = CyanNeon;
            TintMaterial(m1.wallMaterial, acid * 0.45f);
            ForceEmission(m1.emissiveMaterial, CyanNeon, 1.4f);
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

    static void ForceEmission(Material mat, Color color, float intensity)
    {
        if (mat == null || !mat.HasProperty("_EmissionColor")) return;
        mat.EnableKeyword("_EMISSION");
        mat.SetColor("_EmissionColor", color * intensity);
    }
}
