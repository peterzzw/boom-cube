using UnityEngine;
using DG.Tweening;

public class SceneLightManager4 : MonoBehaviour
{
    public static SceneLightManager4 Instance;

    [Header("闪烁效果")]
    public float flashLightIntensity = 3.5f;
    public float flashEmissionIntensity = 4.5f;
    public float flashDuration = 0.12f;

    [Header("灯光")]
    public Light mainLight1;
    public Light mainLight2;
    public float lightBrightIntensity = 2f;
    public float lightDarkIntensity = 0f;

    [Header("能量发光材质（直接拖 Material）")]
    public Material emissiveMaterial;
    public Color brightEmissionColor = Color.magenta;
    public Color darkEmissionColor = Color.black;
    public float[] brightEmissionIntensitys = { 0f,1f, 20f, 3f, 10f };
    public float darkEmissionIntensity = 0f;

    [Header("墙面材质")]
    public Material wallMaterial;

    public Material panelMaterial;

    [Header("墙面亮度档位（0~4）")]
    private float[] wallIntensityLevels = { 0f,.1f, .1f, .5f, .6f };

    [Header("墙面颜色维度（到顶切换）")]
    public Color[] wallBaseColors;
    public Light[] lights;

    [Header("过渡时间")]
    public float transitionDuration = 1f;

    // 当前状态
    public int wallLevel = 2;      // 0~4
    private int colorIndex = 0;     // 当前颜色维度

    private void Awake()
    {
        // 单例
        if (Instance != null && Instance != this)
        {
            Destroy(gameObject);
            return;
        }
        Instance = this;

        ApplyWallImmediate();
        OffLight();
        SetEmission(brightEmissionColor);
    }

    void OnDisable()
    {
        if (Instance == this)
            Instance = null;
    }

    void OnDestroy()
    {
        if (Instance == this)
            Instance = null;
    }
    void Update()
    {
        if (Input.GetKeyDown(KeyCode.G))
        {
            // Vector3 targetPos = new Vector3(5f, 0f, 5f);
            // FlyingBlockManager.Instance.SpawnAndFly(targetPos, Vector3.one);
            // SlowBorderController.Instance.Play(3f);
            // AtmosphereProxy.SetTracksPitch(1f);
            // ParticleBreath.Instance.AddParticles(10);
            // SceneLightManager.Instance.SetBright();
            // AtmosphereProxy.VictoryFinish();
           EnterIntense();
        }
        if (Input.GetKeyDown(KeyCode.M))
        {
            // Vector3 targetPos = new Vector3(5f, 0f, 5f);
            // FlyingBlockManager.Instance.SpawnAndFly(targetPos, Vector3.one);
            // SlowBorderController.Instance.Play(3f);
            // AtmosphereProxy.SetTracksPitch(1f);
            // ParticleBreath.Instance.AddParticles(10);
            // SceneLightManager.Instance.SetBright();
            // AtmosphereProxy.VictoryFinish();
           ExitIntense();
        }
    }
    /*──────────────────────
     * 对外调用
     *──────────────────────*/

    public void EnterIntense()
    {
        if (wallLevel < 4) // 改为 4 档
        {
            wallLevel++;
            
            ApplyWall();
        }
        if (wallLevel >= 2)
        {
            OnLight();
        }
        SetEmission(brightEmissionColor);
    }
    
    public void ExitIntense()
    {
        wallLevel = Mathf.Max(0, wallLevel - 1);
        ApplyWall();
        SetEmission(brightEmissionColor);
        if (wallLevel < 2)
        {
            OffLight();
        }
    }

    /*──────────────────────
     * 核心逻辑
     *──────────────────────*/

    private void SwitchColorDimension()
    {
        if (wallBaseColors == null || wallBaseColors.Length == 0) return;

        colorIndex++;
        if (colorIndex >= wallBaseColors.Length)
            colorIndex = 0;

        wallLevel = 4; // 保持最亮档位
        ApplyWall();
    }

    private void ApplyWall()
    {
        if (HousePanelClearPressure.OwnsFailCondition) return;
        if (wallMaterial == null) return;
        if (wallBaseColors == null || wallBaseColors.Length == 0) return;
    
       
        
        wallLevel= Mathf.Clamp(wallLevel, 0, 4);
        float intensity = wallIntensityLevels[wallLevel];
        
        Color baseColor = wallBaseColors[colorIndex];
        Color targetColor = baseColor * intensity;

        if (wallMaterial.HasProperty("_BaseColor"))
        {
            wallMaterial.DOColor(targetColor, "_BaseColor", transitionDuration)
                        .SetEase(Ease.OutSine);
        }
        else if (wallMaterial.HasProperty("_Color"))
        {
            wallMaterial.DOColor(targetColor, "_Color", transitionDuration)
                        .SetEase(Ease.OutSine);
        }
    }

    public void ApplyWallImmediatePublic()
    {
        ApplyWallImmediate();
    }

    private void ApplyWallImmediate()
    {
        if (HousePanelClearPressure.OwnsFailCondition) return;
        if (wallMaterial == null) return;
        if (wallBaseColors == null || wallBaseColors.Length == 0) return;

        Color color = wallBaseColors[colorIndex] * wallIntensityLevels[wallLevel];

        if (wallMaterial.HasProperty("_BaseColor"))
            wallMaterial.SetColor("_BaseColor", color);
        else if (wallMaterial.HasProperty("_Color"))
            wallMaterial.SetColor("_Color", color);
    }
    public void OnLight()
    {
        foreach (Light l in lights)
        {
            l.enabled = true;
        }
    }
    public void OffLight()
    {
        foreach (Light l in lights)
        {
            l.enabled = false;
        }
    }
    /*──────────────────────
     * 灯光 & 发光
     *──────────────────────*/
    public void OnDrum(Color color)
    {
        brightEmissionColor = color;
        SetEmission(color);
    }

    private void SetEmission(Color color)
    {
        float intensity = brightEmissionIntensitys[wallLevel];
        if (emissiveMaterial == null) return;
        if (!emissiveMaterial.HasProperty("_EmissionColor")) return;

        emissiveMaterial.EnableKeyword("_EMISSION");
        Color target = color * intensity;
        emissiveMaterial.DOColor(target, "_EmissionColor", transitionDuration)
                        .SetEase(Ease.OutSine);
    }

    /*──────────────────────
     * 能量呼吸效果
     *──────────────────────*/



    /*──────────────────────
     * 档位直接设置
     *──────────────────────*/

    public void SetWallLevel(int level)
    {
        level = Mathf.Clamp(level, 0, 4);

        while (wallLevel < level)
            EnterIntense();

        while (wallLevel > level)
            ExitIntense();
    }

    public void SetBright()
    {    
        EnterIntense();
    }

    public void SetDark()
    {
        ExitIntense();
    }
    public void OnBeat()
    {
        
    }
    public void changeColor(Color color)
    {
        wallBaseColors[0] = color;
        wallBaseColors[1] = color;
        wallBaseColors[2] = color;
        wallBaseColors[3] = color;
        if (panelMaterial != null)
            panelMaterial.DOColor(color, 0.2f);
        ApplyWall();
    }

    /// <summary>方块撞墙：墙面 / 面板短暂闪红后恢复。</summary>
    public void FlashWallHitRed(float duration = 0.28f)
    {
        duration = Mathf.Max(0.12f, duration);
        FlashMatRed(wallMaterial, duration, restoreWall: true);
        FlashMatRed(panelMaterial, duration, restoreWall: false);
    }

    void FlashMatRed(Material mat, float duration, bool restoreWall)
    {
        if (mat == null) return;

        string prop = null;
        if (mat.HasProperty("_BaseColor")) prop = "_BaseColor";
        else if (mat.HasProperty("_Color")) prop = "_Color";
        if (prop == null) return;

        DOTween.Kill(mat, "WallHitRed");
        Color rest = mat.GetColor(prop);
        Color flash = new Color(1f, 0.05f, 0.05f, Mathf.Max(rest.a, 0.9f));
        mat.SetColor(prop, flash);

        if (mat.HasProperty("_EmissionColor"))
        {
            mat.EnableKeyword("_EMISSION");
            Color e0 = mat.GetColor("_EmissionColor");
            mat.SetColor("_EmissionColor", new Color(1.4f, 0.08f, 0.08f, 1f));
            mat.DOColor(e0, "_EmissionColor", duration)
                .SetEase(Ease.OutQuad)
                .SetId("WallHitRed")
                .SetTarget(mat)
                .SetUpdate(true);
        }

        mat.DOColor(rest, prop, duration)
            .SetEase(Ease.OutQuad)
            .SetId("WallHitRed")
            .SetTarget(mat)
            .SetUpdate(true)
            .OnComplete(() =>
            {
                if (restoreWall)
                    ApplyWallImmediate();
            });
    }
}
