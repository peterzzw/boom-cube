using UnityEngine;
using DG.Tweening;

/// <summary>
/// 方块落地时驱动 Directional Light (3)：随机旋转 + 亮度过渡。
/// 第二章由 LevelAtmosphereGate 打开 CycleEnabled。
/// </summary>
public class AtmosphereLightCycle : MonoBehaviour
{
    public static AtmosphereLightCycle Instance { get; private set; }

    [System.Serializable]
    public struct LightPreset
    {
        public string name;
        public Vector3 localEulerAngles;
        public Color color;
        [Min(0f)] public float intensity;
    }

    [Header("目标灯光")]
    public Light targetLight;
    public Transform lightTransform;

    [Header("灯光随机偏移（基于场景初始角度）")]
    public float lightPitchRange = 22f;
    public float lightYawRange = 55f;
    public float lightRollRange = 12f;

    [Header("亮度随机")]
    public float intensityMin = 1.4f;
    public float intensityMax = 4.2f;

    [Header("过渡")]
    public float transitionDuration = 0.55f;
    public Ease transitionEase = Ease.OutSine;

    [Header("四种气氛（兼容旧调用；第二章改为完全随机）")]
    public LightPreset[] presets = new LightPreset[]
    {
        new LightPreset
        {
            name = "默认",
            localEulerAngles = new Vector3(68f, 0.7f, 0.25f),
            color = new Color(0.33f, 0.33f, 0.33f, 1f),
            intensity = 1f
        },
        new LightPreset
        {
            name = "默认2",
            localEulerAngles = new Vector3(68f, 0.7f, 0.25f),
            color = new Color(0.33f, 0.33f, 0.33f, 1f),
            intensity = 1.5f
        },
        new LightPreset
        {
            name = "默认3",
            localEulerAngles = new Vector3(68f, 0.7f, 0.25f),
            color = new Color(0.33f, 0.33f, 0.33f, 1f),
            intensity = 2f
        },
        new LightPreset
        {
            name = "默认4",
            localEulerAngles = new Vector3(68f, 0.7f, 0.25f),
            color = new Color(0.33f, 0.33f, 0.33f, 1f),
            intensity = 2.5f
        }
    };

    int currentIndex = -1;
    Sequence transitionSequence;
    Vector3 baseEuler = new Vector3(68.162f, 0.662f, 0.25f);
    Color baseColor = new Color(0.33f, 0.33f, 0.33f, 1f);
    bool capturedBase;
    int lastColorIndex = -1;

    /// <summary>落地切色板：冷暖交替，避免总是灰白。</summary>
    static readonly Color[] LandLightColors =
    {
        new Color(1.00f, 0.92f, 0.82f), // 暖白
        new Color(0.78f, 0.90f, 1.00f), // 冰蓝
        new Color(1.00f, 0.72f, 0.55f), // 琥珀
        new Color(0.70f, 1.00f, 0.88f), // 薄荷
        new Color(0.92f, 0.70f, 1.00f), // 淡紫
        new Color(1.00f, 0.55f, 0.62f), // 玫瑰
        new Color(0.55f, 0.95f, 1.00f), // 青蓝
        new Color(1.00f, 0.95f, 0.45f), // 电黄
        new Color(0.85f, 0.85f, 1.00f), // 月光蓝白
        new Color(1.00f, 0.82f, 0.70f), // 肤暖橙
    };

    /// <summary>落地切灯光。第二章开启。</summary>
    public static bool CycleEnabled = false;

    void Awake()
    {
        Instance = this;
        ResolveLightReference();
    }

    void OnDestroy()
    {
        transitionSequence?.Kill();
        if (Instance == this)
            Instance = null;
    }

    /// <summary>进第二章时点亮主光，避免黑底上看不见方块。</summary>
    public static void EnsureReadyForChapter2()
    {
        if (Instance == null)
        {
            GameObject host = new GameObject("AtmosphereLightCycle");
            DontDestroyOnLoad(host);
            Instance = host.AddComponent<AtmosphereLightCycle>();
        }

        if (!Instance.ResolveLightReference())
            return;

        EnsureLightCastsShadows(Instance.targetLight);
        Instance.targetLight.enabled = true;
        if (Instance.targetLight.intensity < 1.2f)
            Instance.targetLight.intensity = 2.2f;
        if (Instance.targetLight.color.maxColorComponent < 0.2f)
            Instance.targetLight.color = new Color(0.92f, 0.92f, 0.94f, 1f);
    }

    public static void CycleNext()
    {
        if (!CycleEnabled)
            return;

        if (Instance == null)
        {
            GameObject host = new GameObject("AtmosphereLightCycle");
            DontDestroyOnLoad(host);
            Instance = host.AddComponent<AtmosphereLightCycle>();
        }

        Instance.DoCycleNext();
    }

    public static Color GetCurrentLightColor(Color fallback = default)
    {
        if (Instance != null)
        {
            Instance.ResolveLightReference();
            if (Instance.targetLight != null)
                return Instance.targetLight.color;
        }

        if (SceneLightManager4.Instance != null)
        {
            SceneLightManager4 mgr = SceneLightManager4.Instance;
            if (mgr.lights != null)
            {
                foreach (Light light in mgr.lights)
                {
                    if (light != null && light.enabled)
                        return light.color;
                }
            }
            if (mgr.mainLight1 != null && mgr.mainLight1.enabled)
                return mgr.mainLight1.color;
            if (mgr.emissiveMaterial != null && mgr.emissiveMaterial.HasProperty("_EmissionColor"))
            {
                Color emission = mgr.emissiveMaterial.GetColor("_EmissionColor");
                if (emission.maxColorComponent > 0.01f)
                    return emission;
            }
        }

        return fallback.a > 0f ? fallback : Color.white;
    }

    void DoCycleNext()
    {
        if (!ResolveLightReference())
            return;

        CaptureBaseOnce();

        // 第二章：每次落地随机朝向 + 随机亮度 + 色板换色
        Vector3 angles = RandomizeLightAngles(baseEuler);
        float intensity = Random.Range(intensityMin, intensityMax);
        Color color = PickLandLightColor();
        // 亮度高时略提饱和感，低时略压暗
        float colorMul = Mathf.Lerp(0.85f, 1.2f, Mathf.InverseLerp(intensityMin, intensityMax, intensity));
        color *= colorMul;
        color.a = 1f;

        ApplyPreset(new LightPreset
        {
            name = "land-pulse",
            localEulerAngles = angles,
            color = color,
            intensity = intensity
        }, true);
    }

    Color PickLandLightColor()
    {
        if (LandLightColors == null || LandLightColors.Length == 0)
            return baseColor.maxColorComponent > 0.05f ? baseColor : Color.white;

        int index = Random.Range(0, LandLightColors.Length);
        if (LandLightColors.Length > 1 && index == lastColorIndex)
            index = (index + 1 + Random.Range(0, LandLightColors.Length - 1)) % LandLightColors.Length;
        lastColorIndex = index;
        return LandLightColors[index];
    }

    void CaptureBaseOnce()
    {
        if (capturedBase || lightTransform == null || targetLight == null)
            return;

        baseEuler = lightTransform.localEulerAngles;
        baseColor = targetLight.color;
        if (baseColor.maxColorComponent < 0.05f)
            baseColor = new Color(0.33f, 0.33f, 0.33f, 1f);
        capturedBase = true;
    }

    Vector3 RandomizeLightAngles(Vector3 angles)
    {
        return new Vector3(
            angles.x + Random.Range(-lightPitchRange, lightPitchRange),
            angles.y + Random.Range(-lightYawRange, lightYawRange),
            angles.z + Random.Range(-lightRollRange, lightRollRange));
    }

    public void ApplyPreset(LightPreset preset, bool animate)
    {
        if (!ResolveLightReference())
            return;

        transitionSequence?.Kill();
        EnsureLightCastsShadows(targetLight);

        if (!animate || transitionDuration <= 0f)
        {
            lightTransform.localEulerAngles = preset.localEulerAngles;
            targetLight.color = preset.color;
            targetLight.intensity = preset.intensity;
            return;
        }

        Vector3 startEuler = lightTransform.localEulerAngles;
        Color startColor = targetLight.color;
        float startIntensity = targetLight.intensity;

        transitionSequence = DOTween.Sequence();
        transitionSequence.Join(
            DOVirtual.Float(0f, 1f, transitionDuration, t =>
            {
                lightTransform.localEulerAngles = new Vector3(
                    Mathf.LerpAngle(startEuler.x, preset.localEulerAngles.x, t),
                    Mathf.LerpAngle(startEuler.y, preset.localEulerAngles.y, t),
                    Mathf.LerpAngle(startEuler.z, preset.localEulerAngles.z, t));
            }).SetEase(transitionEase));

        transitionSequence.Join(
            DOTween.To(() => startColor, c => targetLight.color = c, preset.color, transitionDuration)
                .SetEase(transitionEase));

        transitionSequence.Join(
            DOTween.To(() => startIntensity, v => targetLight.intensity = v, preset.intensity, transitionDuration)
                .SetEase(transitionEase));
    }

    static void EnsureLightCastsShadows(Light light)
    {
        if (light == null) return;
        light.enabled = true;
        if (light.shadows == LightShadows.None)
            light.shadows = LightShadows.Soft;
        light.shadowStrength = 1f;
        if (light.shadowBias > 0.15f)
            light.shadowBias = 0.05f;
        if (light.shadowNormalBias > 0.35f)
            light.shadowNormalBias = 0.2f;
    }

    bool ResolveLightReference()
    {
        if (targetLight != null && lightTransform != null)
            return true;

        Transform lightTr = null;

        GameObject cMain = GameObject.FindWithTag("cMain");
        if (cMain != null)
        {
            Transform c1 = cMain.transform.Find("c1");
            if (c1 != null)
                lightTr = c1.Find("Directional Light (3)");
        }

        if (lightTr == null)
        {
            var lights = Object.FindObjectsOfType<Light>(true);
            for (int i = 0; i < lights.Length; i++)
            {
                if (lights[i] != null && lights[i].type == LightType.Directional
                    && lights[i].name == "Directional Light (3)")
                {
                    lightTr = lights[i].transform;
                    break;
                }
            }
        }

        if (lightTr == null)
            return false;

        lightTransform = lightTr;
        targetLight = lightTr.GetComponent<Light>();
        return targetLight != null;
    }
}
