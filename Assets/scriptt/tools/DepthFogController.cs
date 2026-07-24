using UnityEngine;

/// <summary>
/// 线性雾：写入 RenderSettings。Fog Start/End 为设计值，Density 控制实际雾浓（会拉大有效 End）。
/// </summary>
[DisallowMultipleComponent]
[ExecuteAlways]
[AddComponentMenu("Rendering/Depth Fog Controller")]
public class DepthFogController : MonoBehaviour
{
    public static DepthFogController Instance { get; private set; }

    [Header("开关")]
    public bool enableFog = true;

    [Header("雾参数")]
    [Tooltip("雾颜色")]
    public Color fogColor = new Color(0.1f, 0.12f, 0.2f, 1f);

    [Tooltip("开始起雾距离")]
    [Min(0f)]
    public float fogStart = 30f;

    [Tooltip("Density=1 时的参考结束距离")]
    [Min(0.1f)]
    public float fogEnd = 88f;

    [Tooltip("0=使用 Fog End 作参考；>0 则覆盖参考距离")]
    [Min(0f)]
    public float referenceDistance = 0f;

    [Header("浓度")]
    [Range(0f, 1f)]
    [Tooltip("0 无雾；越小雾越淡（有效 End 越远）")]
    public float density = 0.113f;

    [Header("预览")]
    [Tooltip("Play 模式下改参数时实时刷新")]
    public bool livePreviewInPlayMode = true;

    [Header("运行时（只读）")]
    [Tooltip("实际写入 RenderSettings.fogEndDistance")]
    [SerializeField]
    float appliedFogEnd;

    float lastFogStart;
    float lastFogEnd;
    float lastDensity;
    float lastReferenceDistance;
    Color lastFogColor;
    bool lastEnableFog;

    void OnEnable()
    {
        Instance = this;
        // 运行时关掉深度雾，避免洗背景视频；编辑器里仍可预览
        if (Application.isPlaying)
            enableFog = false;
        ApplyFog();
        CacheSnapshot();
    }

    void OnDisable()
    {
        if (Instance == this)
            Instance = null;
    }

    void Update()
    {
        if (!Application.isPlaying || !livePreviewInPlayMode)
            return;

        if (ValuesChanged())
        {
            ApplyFog();
            CacheSnapshot();
        }
    }

    void OnValidate()
    {
        fogEnd = Mathf.Max(fogStart + 1f, fogEnd);
        density = Mathf.Clamp01(density);

        if (isActiveAndEnabled)
            ApplyFog();

        CacheSnapshot();
    }

    public void ApplyFog()
    {
        if (!enableFog || density <= 0f)
        {
            RenderSettings.fog = false;
            appliedFogEnd = fogEnd;
            return;
        }

        appliedFogEnd = ComputeAppliedFogEnd();

        RenderSettings.fog = true;
        RenderSettings.fogMode = FogMode.Linear;
        RenderSettings.fogColor = fogColor;
        RenderSettings.fogStartDistance = fogStart;
        RenderSettings.fogEndDistance = appliedFogEnd;
    }

    float ComputeAppliedFogEnd()
    {
        float refDistance = referenceDistance > 0f ? referenceDistance : fogEnd;
        refDistance = Mathf.Max(refDistance, fogStart + 1f);
        float band = refDistance - fogStart;
        float strength = Mathf.Max(density, 0.001f);
        return fogStart + band / strength;
    }

    bool ValuesChanged()
    {
        return enableFog != lastEnableFog
            || fogColor != lastFogColor
            || !Mathf.Approximately(fogStart, lastFogStart)
            || !Mathf.Approximately(fogEnd, lastFogEnd)
            || !Mathf.Approximately(density, lastDensity)
            || !Mathf.Approximately(referenceDistance, lastReferenceDistance);
    }

    void CacheSnapshot()
    {
        lastEnableFog = enableFog;
        lastFogColor = fogColor;
        lastFogStart = fogStart;
        lastFogEnd = fogEnd;
        lastDensity = density;
        lastReferenceDistance = referenceDistance;
    }

    [ContextMenu("Apply Fog Now")]
    void ApplyFogNow()
    {
        ApplyFog();
        CacheSnapshot();
    }
}
