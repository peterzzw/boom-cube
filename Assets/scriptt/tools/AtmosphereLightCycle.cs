using UnityEngine;
using DG.Tweening;
using System.Collections;
using System.Text;

/// <summary>
/// 方块落地时驱动 cMain/c1/Directional Light (3)：随机旋转 + 亮度过渡。
/// 第二章由 LevelAtmosphereGate 打开 CycleEnabled；回第一章强制还原 intensity=1。
/// </summary>
public class AtmosphereLightCycle : MonoBehaviour
{
    public static AtmosphereLightCycle Instance { get; private set; }

    public const string LightObjectName = "Directional Light (3)";
    public const float Chapter1Intensity = 1f;
    public static readonly Vector3 Chapter1Euler = new Vector3(68.162f, 0.662f, 0.25f);
    public static readonly Color Chapter1Color = new Color(0.3301887f, 0.3301887f, 0.3301887f, 1f);

    [System.Serializable]
    public struct LightPreset
    {
        public string name;
        public Vector3 localEulerAngles;
        public Color color;
        [Min(0f)] public float intensity;
    }

    [Header("目标灯光（运行时自动绑 cMain/c1/Directional Light (3)）")]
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
            name = "第一章默认",
            localEulerAngles = Chapter1Euler,
            color = Chapter1Color,
            intensity = Chapter1Intensity
        },
        new LightPreset
        {
            name = "默认2",
            localEulerAngles = Chapter1Euler,
            color = Chapter1Color,
            intensity = 1.5f
        },
        new LightPreset
        {
            name = "默认3",
            localEulerAngles = Chapter1Euler,
            color = Chapter1Color,
            intensity = 2f
        },
        new LightPreset
        {
            name = "默认4",
            localEulerAngles = Chapter1Euler,
            color = Chapter1Color,
            intensity = 2.5f
        }
    };

    int currentIndex = -1;
    Sequence transitionSequence;
    Vector3 baseEuler = Chapter1Euler;
    Color baseColor = Chapter1Color;
    bool capturedBase;
    int lastColorIndex = -1;
    Coroutine restoreRoutine;

    /// <summary>非第二章时 LateUpdate 持续把 Directional Light (3) 锁回预设。</summary>
    public static bool LockToChapter1Preset;

    static readonly Color[] LandLightColors =
    {
        new Color(1.00f, 0.92f, 0.82f),
        new Color(0.78f, 0.90f, 1.00f),
        new Color(1.00f, 0.72f, 0.55f),
        new Color(0.70f, 1.00f, 0.88f),
        new Color(0.92f, 0.70f, 1.00f),
        new Color(1.00f, 0.55f, 0.62f),
        new Color(0.55f, 0.95f, 1.00f),
        new Color(1.00f, 0.95f, 0.45f),
        new Color(0.85f, 0.85f, 1.00f),
        new Color(1.00f, 0.82f, 0.70f),
    };

    public static bool CycleEnabled = false;

    void Awake()
    {
        Instance = this;
        ResolveLightReference(true);
    }

    void LateUpdate()
    {
        // 第四章 house：方块主光跟第一章相同；墙面明暗另走材质
        if (LevelAtmosphereGate.UsesLevel5PhotoAtmosphere)
        {
            ApplyChapter1PresetNow(silent: true);
            return;
        }

        if (!LockToChapter1Preset || CycleEnabled || ChapterUtil.IsChapter2)
            return;

        ApplyChapter1PresetNow(silent: true);
    }

    void OnDestroy()
    {
        transitionSequence?.Kill(false);
        if (Instance == this)
            Instance = null;
    }

    public static LightPreset GetChapter1Preset()
    {
        return new LightPreset
        {
            name = "第一章默认",
            localEulerAngles = Chapter1Euler,
            color = Chapter1Color,
            intensity = Chapter1Intensity
        };
    }

    /// <summary>第四章 house：方块主光锁成第一章灰光；墙面倒计时另改材质。</summary>
    public static void EnsureBrightForHousePhoto()
    {
        CycleEnabled = false;
        LockToChapter1Preset = true;
        EnsureInstance();
        if (Instance.restoreRoutine != null)
        {
            Instance.StopCoroutine(Instance.restoreRoutine);
            Instance.restoreRoutine = null;
        }
        Instance.transitionSequence?.Kill(false);
        Instance.transitionSequence = null;
        Instance.ApplyChapter1PresetNow(silent: false);
    }

    public static void ReleaseChapter1Lock()
    {
        CycleEnabled = false;
        LockToChapter1Preset = false;
        EnsureInstance();
        if (Instance.restoreRoutine != null)
        {
            Instance.StopCoroutine(Instance.restoreRoutine);
            Instance.restoreRoutine = null;
        }
        Instance.transitionSequence?.Kill(false);
        Instance.transitionSequence = null;
    }

    /// <summary>回第一章：锁死 cMain/c1/Directional Light (3)，intensity=1。</summary>
    public static void RestoreChapter1Light()
    {
        CycleEnabled = false;
        LockToChapter1Preset = true;
        EnsureInstance();
        Instance.ApplyChapter1PresetNow(silent: false);
        if (Instance.restoreRoutine != null)
            Instance.StopCoroutine(Instance.restoreRoutine);
        Instance.restoreRoutine = Instance.StartCoroutine(Instance.RestoreChapter1NextFrames());
    }

    IEnumerator RestoreChapter1NextFrames()
    {
        for (int i = 0; i < 8; i++)
        {
            ApplyChapter1PresetNow(silent: i > 0);
            yield return null;
        }
        restoreRoutine = null;
    }

    void ApplyChapter1PresetNow(bool silent)
    {
        Light lit = FindDirectionalLight3();
        if (lit == null)
        {
            if (!silent)
                Debug.LogWarning("[AtmosphereLightCycle] 找不到节点 cMain/c1/Directional Light (3)");
            return;
        }

        targetLight = lit;
        lightTransform = lit.transform;

        // Kill(false)：不要 complete 到二章动画终点（高 intensity）
        transitionSequence?.Kill(false);
        transitionSequence = null;
        lightTransform.DOKill(false);
        DOTween.Kill(lit, false);
        DOTween.Kill(lightTransform, false);

        lightTransform.localEulerAngles = Chapter1Euler;
        lit.enabled = true;
        lit.color = Chapter1Color;
        lit.intensity = Chapter1Intensity;

        baseEuler = Chapter1Euler;
        baseColor = Chapter1Color;
        capturedBase = true;
        currentIndex = 0;
        lastColorIndex = -1;

        if (!silent)
        {
            Debug.Log(
                $"[AtmosphereLightCycle] 已还原 {GetTransformPath(lightTransform)} " +
                $"intensity={lit.intensity} (目标={Chapter1Intensity}) id={lit.GetInstanceID()}");
        }
    }

    static void EnsureInstance()
    {
        if (Instance != null)
            return;

        GameObject host = new GameObject("AtmosphereLightCycle");
        DontDestroyOnLoad(host);
        Instance = host.AddComponent<AtmosphereLightCycle>();
    }

    public static void EnsureReadyForChapter2()
    {
        LockToChapter1Preset = false;
        EnsureInstance();

        Light lit = FindDirectionalLight3();
        if (lit == null)
            return;

        Instance.targetLight = lit;
        Instance.lightTransform = lit.transform;
        EnsureLightCastsShadows(lit);
        lit.enabled = true;
        if (lit.intensity < 1.2f)
            lit.intensity = 2.2f;
        if (lit.color.maxColorComponent < 0.2f)
            lit.color = new Color(0.92f, 0.92f, 0.94f, 1f);
    }

    public static void CycleNext()
    {
        if (!CycleEnabled)
            return;

        EnsureInstance();
        Instance.DoCycleNext();
    }

    public static Color GetCurrentLightColor(Color fallback = default)
    {
        Light lit = FindDirectionalLight3();
        if (lit != null)
            return lit.color;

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
        }

        return fallback.a > 0f ? fallback : Color.white;
    }

    /// <summary>专门找 Hierarchy 里用户指的那个节点：cMain → c1 → Directional Light (3)。</summary>
    public static Light FindDirectionalLight3()
    {
        // 1) 标签 cMain / 子节点 c1 / Directional Light (3)
        GameObject cMain = null;
        try { cMain = GameObject.FindWithTag("cMain"); } catch { /* tag 未定义 */ }
        if (cMain == null)
            cMain = GameObject.Find("cMain");

        if (cMain != null)
        {
            Transform c1 = cMain.transform.Find("c1");
            if (c1 != null)
            {
                Transform lightTr = c1.Find(LightObjectName);
                if (lightTr != null)
                {
                    Light lit = lightTr.GetComponent<Light>();
                    if (lit != null)
                        return lit;
                }

                // 容错：c1 下深度搜索同名
                lightTr = FindChildRecursive(c1, LightObjectName);
                if (lightTr != null)
                {
                    Light lit = lightTr.GetComponent<Light>();
                    if (lit != null)
                        return lit;
                }
            }
        }

        // 2) 全场景含未激活：只要名字完全匹配的 Directional
        var lights = Object.FindObjectsOfType<Light>(true);
        for (int i = 0; i < lights.Length; i++)
        {
            Light lit = lights[i];
            if (lit == null || lit.type != LightType.Directional)
                continue;
            if (lit.gameObject.name != LightObjectName)
                continue;
            // 优先挂在 c1 下的那盏
            if (lit.transform.parent != null && lit.transform.parent.name == "c1")
                return lit;
        }

        for (int i = 0; i < lights.Length; i++)
        {
            Light lit = lights[i];
            if (lit != null && lit.type == LightType.Directional && lit.gameObject.name == LightObjectName)
                return lit;
        }

        return null;
    }

    static Transform FindChildRecursive(Transform root, string name)
    {
        if (root == null)
            return null;
        for (int i = 0; i < root.childCount; i++)
        {
            Transform child = root.GetChild(i);
            if (child.name == name)
                return child;
            Transform nested = FindChildRecursive(child, name);
            if (nested != null)
                return nested;
        }
        return null;
    }

    static string GetTransformPath(Transform t)
    {
        if (t == null)
            return "(null)";
        var sb = new StringBuilder(t.name);
        Transform p = t.parent;
        while (p != null)
        {
            sb.Insert(0, p.name + "/");
            p = p.parent;
        }
        return sb.ToString();
    }

    void DoCycleNext()
    {
        Light lit = FindDirectionalLight3();
        if (lit == null)
            return;

        targetLight = lit;
        lightTransform = lit.transform;
        CaptureBaseOnce();

        Vector3 angles = RandomizeLightAngles(baseEuler);
        float intensity = Random.Range(intensityMin, intensityMax);
        Color color = PickLandLightColor();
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

        baseEuler = Chapter1Euler;
        baseColor = Chapter1Color;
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
        Light lit = FindDirectionalLight3();
        if (lit == null)
            return;

        targetLight = lit;
        lightTransform = lit.transform;

        transitionSequence?.Kill(false);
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
        Transform tf = lightTransform;
        Light light = targetLight;

        transitionSequence = DOTween.Sequence();
        transitionSequence.Join(
            DOVirtual.Float(0f, 1f, transitionDuration, t =>
            {
                if (tf == null) return;
                tf.localEulerAngles = new Vector3(
                    Mathf.LerpAngle(startEuler.x, preset.localEulerAngles.x, t),
                    Mathf.LerpAngle(startEuler.y, preset.localEulerAngles.y, t),
                    Mathf.LerpAngle(startEuler.z, preset.localEulerAngles.z, t));
            }).SetEase(transitionEase));

        transitionSequence.Join(
            DOTween.To(() => startColor, c => { if (light != null) light.color = c; }, preset.color, transitionDuration)
                .SetEase(transitionEase));

        transitionSequence.Join(
            DOTween.To(() => startIntensity, v => { if (light != null) light.intensity = v; }, preset.intensity, transitionDuration)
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

    bool ResolveLightReference(bool forceRefresh = false)
    {
        if (!forceRefresh && targetLight != null && lightTransform != null)
            return true;

        Light lit = FindDirectionalLight3();
        if (lit == null)
        {
            targetLight = null;
            lightTransform = null;
            return false;
        }

        targetLight = lit;
        lightTransform = lit.transform;
        return true;
    }
}
