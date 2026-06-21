using UnityEngine;

using DG.Tweening;



/// <summary>

/// 方块落地时循环方向光气氛（冷淡/热烈/科技/柔和），灯光旋转角度在预设基础上随机偏移。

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

            name = "冷淡",

            localEulerAngles = new Vector3(38f, -32f, 0f),

            color = new Color(0.72f, 0.86f, 1f),

            intensity = 1.45f

        },

        new LightPreset

        {

            name = "热烈",

            localEulerAngles = new Vector3(58f, 128f, 0f),

            color = new Color(1f, 0.68f, 0.42f),

            intensity = 2.25f

        },

        new LightPreset

        {

            name = "科技",

            localEulerAngles = new Vector3(62f, 52f, -12f),

            color = new Color(0.52f, 0.82f, 1f),

            intensity = 1.85f

        },

        new LightPreset

        {

            name = "柔和",

            localEulerAngles = new Vector3(44f, 18f, 0f),

            color = new Color(1f, 0.94f, 0.86f),

            intensity = 1.15f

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



    public static void CycleNext()

    {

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


