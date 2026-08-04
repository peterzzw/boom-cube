using DG.Tweening;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

/// <summary>
/// 消除压力：消一行 → housePanel 变随机鲜艳色 → 等 5 秒 → 30 秒渐变到黑；
/// 渐黑期间音阶气氛按原 PowerUI 能量档位（≥75%→4 … →0）同步下降；到黑则失败。
/// </summary>
public class HousePanelClearPressure : MonoBehaviour
{
    public static HousePanelClearPressure Instance { get; private set; }

    public const float GraceSeconds = 5f;
    public const float FadeSeconds = 30f;
    const string TweenId = "HousePanelClearPressure";
    const string FontResourcePath = "Fonts/AlibabaPuHuiTi-3-55-Regular SDF";

    enum Phase
    {
        Idle,
        Grace,
        Fading
    }

    Phase phase = Phase.Idle;
    float phaseElapsed;
    Color vividColor = Color.white;
    readonly System.Collections.Generic.List<Material> panelMats = new System.Collections.Generic.List<Material>();
    string colorProp = "_BaseColor";
    Color restBase = Color.white;
    bool restCaptured;
    bool failing;

    /// <summary>进入渐黑时的音阶档位上限（与 PowerUI 能量档一致 0~4）。</summary>
    int fadeStartMusicLevel;
    int lastSyncedMusicTier = -1;

    Canvas canvas;
    TextMeshProUGUI countdownText;
    int lastShownSec = -1;

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
    static void Bootstrap()
    {
        if (Instance != null) return;
        var go = new GameObject("HousePanelClearPressure");
        DontDestroyOnLoad(go);
        go.AddComponent<HousePanelClearPressure>();
    }

    void Awake()
    {
        if (Instance != null && Instance != this)
        {
            Destroy(gameObject);
            return;
        }
        Instance = this;
        EnsureUi();
        HideCountdownUi();
    }

    void OnDestroy()
    {
        if (Instance == this)
            Instance = null;
    }

    /// <summary>压力周期进行中（宽限或渐黑）。</summary>
    public static bool OwnsFailCondition =>
        Instance != null && Instance.phase != Phase.Idle;

    public static void NotifyClear()
    {
        if (Instance == null) Bootstrap();
        Instance.OnClearInternal();
    }

    public static void StopAndRestore()
    {
        if (Instance == null) return;
        Instance.StopInternal(restore: true);
    }

    void OnClearInternal()
    {
        if (!CanArmPressure())
            return;

        bool entering = phase == Phase.Idle;
        EnsureMaterialsCached();
        if (panelMats.Count == 0)
            return;

        if (entering && !restCaptured)
        {
            restBase = panelMats[0].GetColor(colorProp);
            restCaptured = true;
        }

        failing = false;
        KillTweens();
        lastSyncedMusicTier = -1;

        vividColor = RandomHueSameBrightness(restCaptured ? restBase : panelMats[0].GetColor(colorProp));
        ApplyBaseColorOnly(vividColor);

        phase = Phase.Grace;
        phaseElapsed = 0f;
        lastShownSec = -1;
        EnsureUi();
        ShowCountdownUi(Mathf.CeilToInt(GraceSeconds), grace: true);
    }

    void StopInternal(bool restore)
    {
        phase = Phase.Idle;
        phaseElapsed = 0f;
        failing = false;
        lastSyncedMusicTier = -1;
        fadeStartMusicLevel = 0;
        KillTweens();
        if (restore && restCaptured && panelMats.Count > 0)
            ApplyBaseColorOnly(restBase);
        // 保留缓存的材质引用，下一消不用再解析
        restCaptured = false;
        HideCountdownUi();
        lastShownSec = -1;
    }

    void LateUpdate()
    {
        if (phase == Phase.Idle || failing)
            return;

        if (!CanKeepPressure())
        {
            StopInternal(restore: true);
            return;
        }

        if (panelMats.Count == 0)
        {
            EnsureMaterialsCached();
            if (panelMats.Count == 0) return;
        }

        float dt = Time.deltaTime;
        if (dt <= 0f) return;

        if (phase == Phase.Grace)
        {
            // 宽限期只计时 + UI，颜色已在 OnClear 设好，勿每帧 SetColor
            phaseElapsed += dt;
            float left = Mathf.Max(0f, GraceSeconds - phaseElapsed);
            ShowCountdownUi(Mathf.CeilToInt(left), grace: true);

            if (phaseElapsed >= GraceSeconds)
            {
                phase = Phase.Fading;
                phaseElapsed = 0f;
                lastShownSec = -1;
                BeginAtmosphereFadeSync();
                StartFadeTween();
                ShowCountdownUi(Mathf.CeilToInt(FadeSeconds), grace: false);
            }
            return;
        }

        // 渐黑：颜色交给 DOTween；UI + 音阶档位与剩余「能量」同步下降
        phaseElapsed += dt;
        float fadeLeft = Mathf.Max(0f, FadeSeconds - phaseElapsed);
        ShowCountdownUi(Mathf.CeilToInt(fadeLeft), grace: false);
        SyncAtmosphereWithFadeProgress();

        if (phaseElapsed >= FadeSeconds)
            TriggerFail();
    }

    /// <summary>
    /// 与 PowerUI.GetMusicLevelByPower 同一套阈值：
    /// 剩余亮度/时间 ≥0.75→4 … &gt;0→1 →0，再经 ExitIntense 降灯光。
    /// </summary>
    void BeginAtmosphereFadeSync()
    {
        fadeStartMusicLevel = Mathf.Clamp(ResolveCurrentMusicLevel(), 1, 4);
        lastSyncedMusicTier = -1;
        SyncAtmosphereWithFadeProgress();
    }

    void SyncAtmosphereWithFadeProgress()
    {
        float remain = 1f - Mathf.Clamp01(phaseElapsed / FadeSeconds);
        int tier = MusicLevelFromRemain(remain);
        // 不超过进入渐黑时的档位（消除只升到 2 时，不会无故跳到 4）
        tier = Mathf.Min(tier, fadeStartMusicLevel);
        if (tier == lastSyncedMusicTier) return;

        lastSyncedMusicTier = tier;
        AtmosphereProxy.SetMusicLevel(tier);
        PowerUI.Instance?.SyncAtmosphereLevel(tier);
    }

    /// <summary>与 PowerUI.GetMusicLevelByPower 一致。</summary>
    static int MusicLevelFromRemain(float remain01)
    {
        if (remain01 >= 0.75f) return 4;
        if (remain01 >= 0.5f) return 3;
        if (remain01 >= 0.25f) return 2;
        if (remain01 > 0f) return 1;
        return 0;
    }

    static int ResolveCurrentMusicLevel()
    {
        if (FourStemMusicController.Instance != null)
            return FourStemMusicController.Instance.musicLevel;
        if (FourStemMusicController4.Instance != null)
            return FourStemMusicController4.Instance.musicLevel;
        if (PowerUI.Instance != null)
            return PowerUI.Instance.GetAtmosphereLevel();
        return 1;
    }

    void StartFadeTween()
    {
        KillTweens();
        for (int i = 0; i < panelMats.Count; i++)
        {
            Material mat = panelMats[i];
            if (mat == null) continue;
            // 只渐变底色，不动自发光亮度
            mat.DOColor(Color.black, colorProp, FadeSeconds)
                .SetEase(Ease.Linear)
                .SetId(TweenId)
                .SetTarget(mat)
                .SetUpdate(true);
        }
    }

    void TriggerFail()
    {
        if (failing) return;
        if (!CanKeepPressure()) return;

        failing = true;
        phase = Phase.Idle;
        KillTweens();
        ApplyBaseColorOnly(Color.black);
        HideCountdownUi();

        Debug.Log("[HousePanelClearPressure] 30s 渐黑结束 → 失败");
        if (MainManager.ile != null)
            MainManager.ile.Defeat();
        else if (LevelManager.Instance != null)
            LevelManager.Instance.Defeat();
    }

    /// <summary>允许在消除链（GAMESTATUS=2）中武装压力。</summary>
    static bool CanArmPressure()
    {
        if (Level1.IsTutorialFlowActive || Level1.IsClearTutorialRunning)
            return false;
        if (Level1ChallengeOffer.IsVisible)
            return false;
        if (StatusContant.FLAG == 2 || StatusContant.UPDATEFLAG == 2)
            return false;
        return true;
    }

    /// <summary>宽限/渐黑期间：只在真正结算时停。</summary>
    static bool CanKeepPressure()
    {
        if (Level1.IsTutorialFlowActive || Level1.IsClearTutorialRunning)
            return false;
        if (StatusContant.FLAG == 2 || StatusContant.UPDATEFLAG == 2)
            return false;
        return true;
    }

    /// <summary>
    /// 只取灯光管理器上的墙/面板材质（每次消除 O(1)）。
    /// 禁止 FindObjectsOfType / renderer.material（全场景实例化会卡死）。
    /// </summary>
    void EnsureMaterialsCached()
    {
        panelMats.Clear();
        var seen = new System.Collections.Generic.HashSet<Material>();

        void Add(Material m)
        {
            if (m == null || seen.Contains(m)) return;
            if (!m.HasProperty("_BaseColor") && !m.HasProperty("_Color")) return;
            seen.Add(m);
            panelMats.Add(m);
        }

        if (SceneLightManager4.Instance != null)
        {
            Add(SceneLightManager4.Instance.wallMaterial);
            Add(SceneLightManager4.Instance.panelMaterial);
        }
        if (SceneLightManager1.Instance != null)
            Add(SceneLightManager1.Instance.wallMaterial);

        if (panelMats.Count == 0)
            return;

        Material probe = panelMats[0];
        colorProp = probe.HasProperty("_BaseColor") ? "_BaseColor" : "_Color";
    }

    /// <summary>只改底色；不碰自发光、不改 Surface/亮度参数。</summary>
    void ApplyBaseColorOnly(Color baseColor)
    {
        for (int i = 0; i < panelMats.Count; i++)
        {
            Material mat = panelMats[i];
            if (mat == null) continue;
            if (mat.HasProperty(colorProp))
                mat.SetColor(colorProp, baseColor);
        }
    }

    /// <summary>随机色相/饱和，明度与透明度与原色一致。</summary>
    static Color RandomHueSameBrightness(Color rest)
    {
        Color.RGBToHSV(rest, out _, out _, out float v);
        float h = Random.value;
        float s = Random.Range(0.75f, 1f);
        Color c = Color.HSVToRGB(h, s, v);
        c.a = rest.a;
        return c;
    }

    void KillTweens()
    {
        DOTween.Kill(TweenId);
        for (int i = 0; i < panelMats.Count; i++)
        {
            if (panelMats[i] != null)
                DOTween.Kill(panelMats[i]);
        }
    }

    // ─── Countdown UI ───

    void EnsureUi()
    {
        if (canvas != null) return;

        var root = new GameObject("HousePanelPressureCanvas");
        root.transform.SetParent(transform, false);
        canvas = root.AddComponent<Canvas>();
        canvas.renderMode = RenderMode.ScreenSpaceOverlay;
        canvas.sortingOrder = 4200;
        var scaler = root.AddComponent<CanvasScaler>();
        scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
        scaler.referenceResolution = new Vector2(1920, 1080);
        root.AddComponent<GraphicRaycaster>();

        var textGo = new GameObject("Countdown");
        textGo.transform.SetParent(root.transform, false);
        countdownText = textGo.AddComponent<TextMeshProUGUI>();
        countdownText.font = ResolveFont();
        countdownText.fontSize = 96;
        countdownText.alignment = TextAlignmentOptions.Center;
        countdownText.fontStyle = FontStyles.Bold;
        countdownText.raycastTarget = false;
        countdownText.enableWordWrapping = false;
        countdownText.outlineWidth = 0.22f;
        countdownText.outlineColor = new Color(0f, 0f, 0f, 0.85f);
        var rt = countdownText.rectTransform;
        rt.anchorMin = new Vector2(0.5f, 0.78f);
        rt.anchorMax = new Vector2(0.5f, 0.78f);
        rt.pivot = new Vector2(0.5f, 0.5f);
        rt.sizeDelta = new Vector2(480f, 140f);
        rt.anchoredPosition = Vector2.zero;

        root.SetActive(false);
    }

    static TMP_FontAsset ResolveFont()
    {
        var font = Resources.Load<TMP_FontAsset>(FontResourcePath);
        if (font != null) return font;
        return TMP_Settings.defaultFontAsset;
    }

    void ShowCountdownUi(int seconds, bool grace)
    {
        EnsureUi();
        if (canvas == null || countdownText == null) return;

        seconds = Mathf.Max(0, seconds);
        if (!canvas.gameObject.activeSelf)
            canvas.gameObject.SetActive(true);

        if (seconds == lastShownSec)
            return;

        lastShownSec = seconds;
        countdownText.text = seconds.ToString();

        if (grace)
            countdownText.color = new Color(0.75f, 0.92f, 1f, 1f);
        else if (seconds <= 5)
            countdownText.color = new Color(1f, 0.28f, 0.32f, 1f);
        else
            countdownText.color = new Color(1f, 0.92f, 0.2f, 1f);
    }

    void HideCountdownUi()
    {
        if (canvas != null)
            canvas.gameObject.SetActive(false);
        if (countdownText != null)
            countdownText.transform.DOKill();
    }
}
