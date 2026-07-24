using UnityEngine;

using DG.Tweening;



/// <summary>
/// 方块落地时循环方向光气氛（赛博冷霓虹四档），灯光旋转角度在预设基础上随机偏移。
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



    [Header("灯光随机偏移（基于各预设角度）")]

    public float lightPitchRange = 12f;

    public float lightYawRange = 30f;

    public float lightRollRange = 8f;



    [Header("过渡")]

    public float transitionDuration = 0.75f;

    public Ease transitionEase = Ease.InOutSine;



    [Header("四种气氛")]

    public LightPreset[] presets = new LightPreset[]
    {
        new LightPreset
        {
            name = "默认",
            localEulerAngles = new Vector3(50f, -35f, 0f),
            color = Color.white,
            intensity = 2.5f
        },
        new LightPreset
        {
            name = "默认2",
            localEulerAngles = new Vector3(50f, -35f, 0f),
            color = Color.white,
            intensity = 2.5f
        },
        new LightPreset
        {
            name = "默认3",
            localEulerAngles = new Vector3(50f, -35f, 0f),
            color = Color.white,
            intensity = 2.5f
        },
        new LightPreset
        {
            name = "默认4",
            localEulerAngles = new Vector3(50f, -35f, 0f),
            color = Color.white,
            intensity = 2.5f
        }
    };



    int currentIndex = -1;

    Sequence transitionSequence;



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



    /// <summary>落地/消行切灯光。本关先关，只保留开场那一档。</summary>
    public static bool CycleEnabled = false;

    public static void CycleNext()
    {
        if (!CycleEnabled)
            return;

        if (Instance == null)
        {
            GameObject host = new GameObject("AtmosphereLightCycle");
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

        if (!ResolveLightReference() || presets == null || presets.Length == 0)

            return;



        currentIndex = (currentIndex + 1) % presets.Length;

        LightPreset preset = presets[currentIndex];

        preset.localEulerAngles = RandomizeLightAngles(preset.localEulerAngles);

        ApplyPreset(preset, true);

    }



    Vector3 RandomizeLightAngles(Vector3 baseAngles)

    {

        return new Vector3(

            baseAngles.x + Random.Range(-lightPitchRange, lightPitchRange),

            baseAngles.y + Random.Range(-lightYawRange, lightYawRange),

            baseAngles.z + Random.Range(-lightRollRange, lightRollRange));

    }



    public void ApplyPreset(LightPreset preset, bool animate)

    {

        if (!ResolveLightReference())

            return;



        transitionSequence?.Kill();



        if (!animate || transitionDuration <= 0f)

        {

            lightTransform.localEulerAngles = preset.localEulerAngles;

            targetLight.color = preset.color;

            targetLight.intensity = preset.intensity;
            EnsureLightCastsShadows(targetLight);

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

        EnsureLightCastsShadows(targetLight);

    }

    static void EnsureLightCastsShadows(Light light)
    {
        if (light == null) return;
        light.enabled = true;
        if (light.shadows == LightShadows.None)
            light.shadows = LightShadows.Soft;
        // 阴影要够暗，避免发灰发亮
        light.shadowStrength = 1f;
        // 场景默认 bias 过大时，白块投影容易糊掉/看不见
        if (light.shadowBias > 0.15f)
            light.shadowBias = 0.05f;
        if (light.shadowNormalBias > 0.35f)
            light.shadowNormalBias = 0.2f;
    }



    bool ResolveLightReference()

    {

        if (targetLight != null && lightTransform != null)

            return true;



        GameObject cMain = GameObject.FindWithTag("cMain");

        if (cMain == null)

            return false;



        Transform c1 = cMain.transform.Find("c1");

        if (c1 == null)

            return false;



        Transform lightTr = c1.Find("Directional Light (3)");

        if (lightTr == null)

            return false;



        lightTransform = lightTr;

        targetLight = lightTr.GetComponent<Light>();

        return targetLight != null;

    }

}


