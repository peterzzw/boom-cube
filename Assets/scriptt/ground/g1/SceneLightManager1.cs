using UnityEngine;
using DG.Tweening;

public class SceneLightManager1 : MonoBehaviour
{
    public static SceneLightManager1 Instance;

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
    public float brightEmissionIntensity = 2.8f;
    public float darkEmissionIntensity = 0f;

    [Header("墙面材质")]
    public Material wallMaterial;

    [Header("墙面亮度档位（0~4）")]
    private float[] wallIntensityLevels = { 0f, 0.05f, 0.1f, 0.15f, 0.2f };

    /// <summary>house 倒计时：1=30秒最亮，0=0秒最暗。只改墙/面板材质。</summary>
    float photoWallRemain = 1f;

    [Header("墙面颜色维度（到顶切换）")]
    public Color[] wallBaseColors;

    [Header("过渡时间")]
    public float transitionDuration = 1f;

    // 当前状态
    private int wallLevel = 2;      // 0~4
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
    }

    /*──────────────────────
     * 对外调用
     *──────────────────────*/

    public void EnterIntense()
    {
        if (LevelAtmosphereGate.UsesLevel5PhotoAtmosphere)
        {
            ApplyAtmosphereTier(Mathf.Min(4, wallLevel + 1));
            return;
        }

        if (wallLevel < 4) // 改为 4 档
        {
            wallLevel++;
            
            ApplyWall();
        }
        else
        {
            SwitchColorDimension();
        }

        SetLightBright();
        SetEmission(brightEmissionColor, brightEmissionIntensity);
    }

    public void ExitIntense()
    {
        if (LevelAtmosphereGate.UsesLevel5PhotoAtmosphere)
        {
            ApplyAtmosphereTier(Mathf.Max(0, wallLevel - 1));
            return;
        }

        wallLevel = Mathf.Max(0, wallLevel - 1);
        ApplyWall();

        if (wallLevel == 0)
        {
            SetLightDark();
            SetEmission(darkEmissionColor, darkEmissionIntensity);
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
        if (!LevelAtmosphereGate.UsesLevel5PhotoAtmosphere
            && HousePanelClearPressure.OwnsFailCondition)
            return;
        if (wallMaterial == null) return;
        if (wallBaseColors == null || wallBaseColors.Length == 0) return;
    
        // wallLevel = Mathf.Clamp(wallLevel, 0, 4);
        Debug.Log("------55555-------");
        Debug.Log(wallLevel);
        Debug.Log(string.Join(", ", wallIntensityLevels));
        
        wallLevel= Mathf.Clamp(wallLevel, 0, 4);
        float intensity = LevelAtmosphereGate.UsesLevel5PhotoAtmosphere
            ? photoWallRemain
            : wallIntensityLevels[wallLevel];
        Debug.Log("-----------------");
        Debug.Log(colorIndex);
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

    private void ApplyWallImmediate()
    {
        if (!LevelAtmosphereGate.UsesLevel5PhotoAtmosphere
            && HousePanelClearPressure.OwnsFailCondition)
            return;
        if (wallMaterial == null) return;
        if (wallBaseColors == null || wallBaseColors.Length == 0) return;

        float mul = LevelAtmosphereGate.UsesLevel5PhotoAtmosphere
            ? photoWallRemain
            : wallIntensityLevels[Mathf.Clamp(wallLevel, 0, wallIntensityLevels.Length - 1)];
        Color color = wallBaseColors[colorIndex] * mul;

        if (wallMaterial.HasProperty("_BaseColor"))
            wallMaterial.SetColor("_BaseColor", color);
        else if (wallMaterial.HasProperty("_Color"))
            wallMaterial.SetColor("_Color", color);
    }

    /*──────────────────────
     * 灯光 & 发光
     *──────────────────────*/

    /// <summary>开局墙面最亮。</summary>
    public void ForceBright()
    {
        ApplyWallBrightness01(1f);
    }

    /// <summary>倒计时剩余 1=30秒最亮，0=0秒最暗。只改墙/面板，不改场景灯。</summary>
    public void ApplyWallBrightness01(float remain01)
    {
        photoWallRemain = Mathf.Clamp01(remain01);
        wallLevel = Mathf.RoundToInt(photoWallRemain * 4f);
        if (wallMaterial != null)
            DOTween.Kill(wallMaterial);
        if (emissiveMaterial != null)
            DOTween.Kill(emissiveMaterial);

        ApplyWallImmediate();

        if (emissiveMaterial != null && emissiveMaterial.HasProperty("_EmissionColor"))
        {
            emissiveMaterial.EnableKeyword("_EMISSION");
            Color emit = Color.Lerp(darkEmissionColor, brightEmissionColor, photoWallRemain);
            emissiveMaterial.SetColor("_EmissionColor", emit * brightEmissionIntensity * photoWallRemain);
        }
    }

    /// <summary>兼容旧档位调用：4→最亮，0→最暗。</summary>
    public void ApplyAtmosphereTier(int tier)
    {
        ApplyWallBrightness01(Mathf.Clamp(tier, 0, 4) / 4f);
    }

    private void SetLightBright()
    {
        if (mainLight1 != null)
            mainLight1.DOIntensity(lightBrightIntensity, transitionDuration);
        if (mainLight2 != null)
            mainLight2.DOIntensity(lightBrightIntensity, transitionDuration);
    }

    private void SetLightDark()
    {
        if (mainLight1 != null)
            mainLight1.DOIntensity(lightDarkIntensity, transitionDuration);
        if (mainLight2 != null)
            mainLight2.DOIntensity(lightDarkIntensity, transitionDuration);
    }

    private void SetEmission(Color color, float intensity)
    {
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

    public void FlashEnergy(float breathDuration)
    {
        if (mainLight1 != null)
        {
            mainLight1.DOIntensity(flashLightIntensity, breathDuration)
                    .SetLoops(-1, LoopType.Yoyo)
                    .SetEase(Ease.InOutSine);
        }
        if (mainLight2 != null)
        {
            mainLight2.DOIntensity(flashLightIntensity, breathDuration)
                    .SetLoops(-1, LoopType.Yoyo)
                    .SetEase(Ease.InOutSine);
        }

        if (emissiveMaterial != null && emissiveMaterial.HasProperty("_EmissionColor"))
        {
            emissiveMaterial.EnableKeyword("_EMISSION");
            Color targetColor = brightEmissionColor * flashEmissionIntensity;
            emissiveMaterial.DOColor(targetColor, "_EmissionColor", breathDuration)
                            .SetLoops(-1, LoopType.Yoyo)
                            .SetEase(Ease.InOutSine);
        }
    }

    public void StopFlashEnergy()
    {
        if (mainLight1 != null) mainLight1.DOKill();
        if (mainLight2 != null) mainLight2.DOKill();
        if (emissiveMaterial != null) emissiveMaterial.DOKill();

        if (LevelAtmosphereGate.UsesLevel5PhotoAtmosphere)
        {
            ApplyAtmosphereTier(wallLevel);
            return;
        }

        SetLightDark();
        SetEmission(darkEmissionColor, darkEmissionIntensity);
    }

    /*──────────────────────
     * 档位直接设置
     *──────────────────────*/

    public void SetWallLevel(int level)
    {
        if (LevelAtmosphereGate.UsesLevel5PhotoAtmosphere)
        {
            ApplyAtmosphereTier(level);
            return;
        }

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

    /// <summary>方块撞墙：墙面短暂闪红后恢复。</summary>
    public void FlashWallHitRed(float duration = 0.28f)
    {
        if (wallMaterial == null) return;
        duration = Mathf.Max(0.12f, duration);

        string prop = null;
        if (wallMaterial.HasProperty("_BaseColor")) prop = "_BaseColor";
        else if (wallMaterial.HasProperty("_Color")) prop = "_Color";
        if (prop == null) return;

        DOTween.Kill(wallMaterial, "WallHitRed");
        Color rest = wallMaterial.GetColor(prop);
        Color flash = new Color(1f, 0.05f, 0.05f, Mathf.Max(rest.a, 0.9f));
        wallMaterial.SetColor(prop, flash);

        if (wallMaterial.HasProperty("_EmissionColor"))
        {
            wallMaterial.EnableKeyword("_EMISSION");
            Color e0 = wallMaterial.GetColor("_EmissionColor");
            wallMaterial.SetColor("_EmissionColor", new Color(1.4f, 0.08f, 0.08f, 1f));
            wallMaterial.DOColor(e0, "_EmissionColor", duration)
                .SetEase(Ease.OutQuad)
                .SetId("WallHitRed")
                .SetTarget(wallMaterial)
                .SetUpdate(true);
        }

        wallMaterial.DOColor(rest, prop, duration)
            .SetEase(Ease.OutQuad)
            .SetId("WallHitRed")
            .SetTarget(wallMaterial)
            .SetUpdate(true)
            .OnComplete(ApplyWallImmediate);
    }
}
