using DG.Tweening;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

/// <summary>
/// 消除压力：开局/消除 → 分数旁圆进度满→5 秒空 → 圈内倒计时渐黑；
/// 选关第三章前五关 60 秒，其余 30 秒。末 5 秒全屏大数字 + 音效；音阶按倒计时掉档。
/// </summary>
public class HousePanelClearPressure : MonoBehaviour
{
    public static HousePanelClearPressure Instance { get; private set; }

    public const float GraceSeconds = 5f;
    public const float DefaultFadeSeconds = 30f;
    public const float EarlyFadeSeconds = 60f;

    float armedFadeSeconds;

    /// <summary>选关第三章前五关（内部 21–25）1 分钟，其余 30 秒。开局锁定，避免关卡号晚到仍显示 30。</summary>
    public static float FadeSeconds =>
        Instance != null && Instance.armedFadeSeconds > 0.01f
            ? Instance.armedFadeSeconds
            : ResolveFadeSeconds();

    static float ResolveFadeSeconds()
    {
        return GetFadeSecondsForLevel(StatusContant.levelIndex);
    }

    /// <summary>选关第三章前五关 60 秒，其余 30 秒。</summary>
    public static float GetFadeSecondsForLevel(int levelId)
    {
        return ChapterUtil.IsEarlyAtmosphereCountdownLevel(levelId)
            ? EarlyFadeSeconds
            : DefaultFadeSeconds;
    }
    const string TweenId = "HousePanelClearPressure";
    const string UrgentTweenId = "HousePanelPressureUrgent";
    const float RingSize = 72f;
    const float RingGapFromScore = 14f;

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
    bool frozenForGuide;

    int fadeStartMusicLevel;
    int lastSyncedMusicTier = -1;

    Canvas canvas;
    RectTransform ringRoot;
    Image ringTrack;
    Image ringFill;
    TextMeshProUGUI ringNumber;
    TextMeshProUGUI urgentNumber;
    int lastShownSec = -1;
    static Sprite softCircleSprite;
    static Sprite ringSprite;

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

    public static bool OwnsFailCondition =>
        Instance != null && Instance.phase != Phase.Idle;

    public static void NotifyClear()
    {
        if (Instance == null) Bootstrap();
        if (ChapterUtil.IsChapter1)
        {
            Instance.StopInternal(restore: true);
            return;
        }
        // 消除后重新拉满圆进度，圈内回到本关秒数，再走 5 秒宽限 → 倒计时
        Instance.ArmCycle(resetPanelColor: true);
    }

    /// <summary>开局：分数旁圆进度立刻开始（满→5 秒空，圈内显示本关倒计时秒数）。</summary>
    public static void NotifyGameplayStarted()
    {
        if (Instance == null) Bootstrap();
        if (ChapterUtil.IsChapter1)
        {
            Instance.StopInternal(restore: true);
            return;
        }
        Instance.ArmCycle(resetPanelColor: true);
    }

    public static RectTransform GetRingHighlightRect()
    {
        if (Instance == null) Bootstrap();
        Instance.EnsureUi();
        Instance.DockBesideScore();
        if (Instance.ringRoot != null)
            Instance.ringRoot.gameObject.SetActive(true);
        return Instance.ringRoot;
    }

    /// <summary>引导蒙层期间：圆圈停在满进度，倒计时不走。</summary>
    public static void SetFrozenForGuide(bool frozen)
    {
        if (Instance == null) Bootstrap();
        // 第一/三章没有压力圈；蒙层期间绝不能把第二章的「30」硬拉出来。
        if (!UsesPressureUi())
        {
            Instance.frozenForGuide = false;
            if (Instance.phase != Phase.Idle)
                Instance.StopInternal(restore: true);
            else
                Instance.HideCountdownUi();
            return;
        }

        Instance.frozenForGuide = frozen;
        if (!frozen) return;
        Instance.failing = false;
        if (Instance.phase == Phase.Idle)
            Instance.ArmCycle(resetPanelColor: false);
        Instance.phase = Phase.Grace;
        Instance.phaseElapsed = 0f;
        Instance.ShowRingUi(fill: 1f, numberVisible: true, number: Mathf.CeilToInt(FadeSeconds));
    }

    public static void RestoreRingAfterGuide()
    {
        if (Instance == null) return;
        Instance.DockBesideScore();
    }

    public static void StopAndRestore()
    {
        if (Instance == null) return;
        Instance.StopInternal(restore: true);
    }

    void ArmCycle(bool resetPanelColor)
    {
        if (!CanArmPressure())
            return;

        bool photo = LevelAtmosphereGate.UsesLevel5PhotoAtmosphere;
        bool entering = phase == Phase.Idle;
        EnsureMaterialsCached();
        if (panelMats.Count == 0 && !photo)
            return;

        if (entering && !restCaptured && panelMats.Count > 0)
        {
            restBase = panelMats[0].GetColor(colorProp);
            restCaptured = true;
        }

        failing = false;
        KillTweens();
        lastSyncedMusicTier = -1;
        armedFadeSeconds = ResolveFadeSeconds();

        if (resetPanelColor && panelMats.Count > 0 && !photo)
        {
            vividColor = RandomHueSameBrightness(restCaptured ? restBase : panelMats[0].GetColor(colorProp));
            ApplyBaseColorOnly(vividColor);
        }

        phase = Phase.Grace;
        phaseElapsed = 0f;
        lastShownSec = -1;
        EnsureUi();
        DockBesideScore();
        ShowRingUi(fill: 1f, numberVisible: true, number: Mathf.CeilToInt(FadeSeconds));
        SetUrgentVisible(false);

        fadeStartMusicLevel = 4;
        AtmosphereProxy.SetMusicLevel(4);
        PowerUI.Instance?.SyncAtmosphereLevel(4);
        SceneLightManager1.Instance?.ApplyWallBrightness01(1f);
    }

    void StopInternal(bool restore)
    {
        phase = Phase.Idle;
        phaseElapsed = 0f;
        failing = false;
        frozenForGuide = false;
        lastSyncedMusicTier = -1;
        fadeStartMusicLevel = 0;
        armedFadeSeconds = 0f;
        KillTweens();
        if (restore && restCaptured && panelMats.Count > 0)
            ApplyBaseColorOnly(restBase);
        restCaptured = false;
        HideCountdownUi();
        lastShownSec = -1;
    }

    void LateUpdate()
    {
        if (failing)
            return;

        // Tab 选技能：整段倒计时停住，关掉后再从剩余时间继续
        if (SkillUseOverlayUi.IsOpen)
            return;

        if (frozenForGuide)
        {
            if (!UsesPressureUi())
            {
                HideCountdownUi();
                return;
            }
            ShowRingUi(fill: 1f, numberVisible: true, number: Mathf.CeilToInt(FadeSeconds));
            return;
        }

        if (phase == Phase.Idle)
            return;

        float resolved = ResolveFadeSeconds();
        if (resolved > armedFadeSeconds)
            armedFadeSeconds = resolved;

        if (!CanKeepPressure())
        {
            StopInternal(restore: true);
            return;
        }

        if (panelMats.Count == 0)
        {
            EnsureMaterialsCached();
            if (panelMats.Count == 0 && !LevelAtmosphereGate.UsesLevel5PhotoAtmosphere)
                return;
        }

        float dt = Time.deltaTime;
        if (dt <= 0f) return;

        if (phase == Phase.Grace)
        {
            phaseElapsed += dt;
            float fill = 1f - Mathf.Clamp01(phaseElapsed / GraceSeconds);
            // 宽限期：圆进度往 0 走，圈内一直显示即将开始的倒计时秒数
            ShowRingUi(fill, numberVisible: true, number: Mathf.CeilToInt(FadeSeconds));
            DockBesideScore();

            if (phaseElapsed >= GraceSeconds)
            {
                phase = Phase.Fading;
                phaseElapsed = 0f;
                lastShownSec = -1;
                BeginAtmosphereFadeSync();
                StartFadeTween();
                ShowRingUi(fill: 0f, numberVisible: true, number: Mathf.CeilToInt(FadeSeconds));
                SetUrgentVisible(false);
            }
            return;
        }

        phaseElapsed += dt;
        float fadeLeft = Mathf.Max(0f, FadeSeconds - phaseElapsed);
        int sec = Mathf.CeilToInt(fadeLeft);
        bool urgent = sec <= 5 && sec > 0;

        DockBesideScore();
        ShowRingUi(fill: 0f, numberVisible: !urgent, number: sec);
        if (urgent)
            ShowUrgentSecond(sec);
        else
            SetUrgentVisible(false);

        SyncAtmosphereWithFadeProgress();
        if (LevelAtmosphereGate.UsesLevel5PhotoAtmosphere)
            SceneLightManager1.Instance?.ApplyWallBrightness01(fadeLeft / FadeSeconds);

        if (phaseElapsed >= FadeSeconds)
            TriggerFail();
    }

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
        tier = Mathf.Min(tier, fadeStartMusicLevel);
        if (tier == lastSyncedMusicTier) return;

        lastSyncedMusicTier = tier;
        AtmosphereProxy.SetMusicLevel(tier);
        PowerUI.Instance?.SyncAtmosphereLevel(tier);
    }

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
        // 第四章 house：灯光按 4 档跳，不把墙连续刷成黑
        if (LevelAtmosphereGate.UsesLevel5PhotoAtmosphere)
            return;

        KillTweens();
        for (int i = 0; i < panelMats.Count; i++)
        {
            Material mat = panelMats[i];
            if (mat == null) continue;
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

        Debug.Log("[HousePanelClearPressure] 倒计时结束 → 失败");
        SceneLightManager1.Instance?.ApplyWallBrightness01(0f);
        if (MainManager.ile != null)
            MainManager.ile.Defeat();
        else if (LevelManager.Instance != null)
            LevelManager.Instance.Defeat();
    }

    static bool UsesPressureUi()
    {
        return !ChapterUtil.IsChapter1 && !ChapterUtil.IsChapter3 && !EndlessMode.Active;
    }

    static bool CanArmPressure()
    {
        // 第一章 / 无限模式：没有压力倒计时 UI
        if (!UsesPressureUi())
            return false;
        if (Level1.IsTutorialFlowActive || Level1.IsClearTutorialRunning)
            return false;
        if (Level1ChallengeOffer.IsVisible)
            return false;
        if (Chapter2GoldRecycleIntroUi.IsVisible)
            return false;
        if (Chapter3IntroUi.IsVisible)
            return false;
        if (StatusContant.FLAG == 2 || StatusContant.UPDATEFLAG == 2)
            return false;
        return true;
    }

    static bool CanKeepPressure()
    {
        if (!UsesPressureUi())
            return false;
        if (Level1.IsTutorialFlowActive || Level1.IsClearTutorialRunning)
            return false;
        if (StatusContant.FLAG == 2 || StatusContant.UPDATEFLAG == 2)
            return false;
        return true;
    }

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
        DOTween.Kill(UrgentTweenId);
        for (int i = 0; i < panelMats.Count; i++)
        {
            if (panelMats[i] != null)
                DOTween.Kill(panelMats[i]);
        }
    }

    // ─── Circular UI ───

    void EnsureUi()
    {
        if (canvas != null) return;

        EnsureSprites();

        var root = new GameObject("HousePanelPressureCanvas");
        root.transform.SetParent(transform, false);
        canvas = root.AddComponent<Canvas>();
        canvas.renderMode = RenderMode.ScreenSpaceOverlay;
        canvas.sortingOrder = 4200;
        var scaler = root.AddComponent<CanvasScaler>();
        scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
        scaler.referenceResolution = new Vector2(1920, 1080);
        root.AddComponent<GraphicRaycaster>();

        // 顶部圆进度（运行时会 Dock 到分数旁）
        var ringGo = new GameObject("Ring");
        ringGo.transform.SetParent(root.transform, false);
        ringRoot = ringGo.AddComponent<RectTransform>();
        ringRoot.anchorMin = new Vector2(0f, 1f);
        ringRoot.anchorMax = new Vector2(0f, 1f);
        ringRoot.pivot = new Vector2(0f, 1f);
        ringRoot.sizeDelta = new Vector2(RingSize, RingSize);
        ringRoot.anchoredPosition = new Vector2(210f, -24f);

        ringTrack = MakeImage(ringGo.transform, "Track", ringSprite,
            new Color(0.22f, 0.72f, 1f, 1f), stretch: true);
        ringFill = MakeImage(ringGo.transform, "Fill", softCircleSprite,
            new Color(0.2f, 0.95f, 1f, 0.95f), stretch: true);
        ringFill.type = Image.Type.Filled;
        ringFill.fillMethod = Image.FillMethod.Radial360;
        ringFill.fillOrigin = (int)Image.Origin360.Top;
        ringFill.fillClockwise = true;
        ringFill.fillAmount = 1f;

        // 用遮罩挖空成环：中心实心盖住
        var hole = MakeImage(ringGo.transform, "Hole", softCircleSprite,
            Color.black, stretch: false);
        var holeRt = hole.rectTransform;
        holeRt.anchorMin = holeRt.anchorMax = new Vector2(0.5f, 0.5f);
        holeRt.pivot = new Vector2(0.5f, 0.5f);
        holeRt.sizeDelta = new Vector2(RingSize * 0.62f, RingSize * 0.62f);

        var numGo = new GameObject("RingNumber");
        numGo.transform.SetParent(ringGo.transform, false);
        ringNumber = numGo.AddComponent<TextMeshProUGUI>();
        ringNumber.font = ResolveFont();
        ringNumber.enableAutoSizing = true;
        ringNumber.fontSizeMin = 10f;
        ringNumber.fontSizeMax = 16f;
        ringNumber.fontSize = 15f;
        ringNumber.alignment = TextAlignmentOptions.Center;
        ringNumber.fontStyle = FontStyles.Bold;
        ringNumber.raycastTarget = false;
        ringNumber.enableWordWrapping = false;
        ringNumber.overflowMode = TextOverflowModes.Overflow;
        ringNumber.outlineWidth = 0.1f;
        ringNumber.outlineColor = new Color(0f, 0f, 0f, 0.8f);
        ringNumber.color = new Color(1f, 0.95f, 0.35f, 1f);
        ringNumber.margin = new Vector4(1f, 1f, 1f, 1f);
        var nRt = ringNumber.rectTransform;
        nRt.anchorMin = nRt.anchorMax = new Vector2(0.5f, 0.5f);
        nRt.pivot = new Vector2(0.5f, 0.5f);
        float numberBox = RingSize * 0.46f;
        nRt.sizeDelta = new Vector2(numberBox, numberBox);
        nRt.anchoredPosition = Vector2.zero;

        // 末 5 秒全屏大数字
        var urgentGo = new GameObject("UrgentNumber");
        urgentGo.transform.SetParent(root.transform, false);
        urgentNumber = urgentGo.AddComponent<TextMeshProUGUI>();
        urgentNumber.font = ResolveFont();
        urgentNumber.fontSize = 220f;
        urgentNumber.alignment = TextAlignmentOptions.Center;
        urgentNumber.fontStyle = FontStyles.Bold;
        urgentNumber.raycastTarget = false;
        urgentNumber.enableWordWrapping = false;
        urgentNumber.outlineWidth = 0.28f;
        urgentNumber.outlineColor = new Color(0.12f, 0f, 0f, 0.95f);
        var uRt = urgentNumber.rectTransform;
        uRt.anchorMin = new Vector2(0.5f, 0.52f);
        uRt.anchorMax = new Vector2(0.5f, 0.52f);
        uRt.pivot = new Vector2(0.5f, 0.5f);
        uRt.sizeDelta = new Vector2(900f, 320f);
        uRt.anchoredPosition = Vector2.zero;
        urgentGo.SetActive(false);

        root.SetActive(false);
    }

    void DockBesideScore()
    {
        EnsureUi();
        if (ringRoot == null) return;

        LevelScorePanel.EnsureVisible();
        if (LevelScorePanel.Instance == null) return;

        var scoreRt = LevelScorePanel.GetScoreBoxRect();
        if (scoreRt == null) return;

        // 与分数同级改为分数子节点：开局 Strip UI 不会把圆圈 Destroy 掉
        if (ringRoot.parent != scoreRt)
            ringRoot.SetParent(scoreRt, false);

        ringRoot.SetAsLastSibling();
        ringRoot.anchorMin = new Vector2(1f, 0.5f);
        ringRoot.anchorMax = new Vector2(1f, 0.5f);
        ringRoot.pivot = new Vector2(0f, 0.5f);
        ringRoot.sizeDelta = new Vector2(RingSize, RingSize);
        ringRoot.anchoredPosition = new Vector2(RingGapFromScore, 0f);
    }

    static Image MakeImage(Transform parent, string name, Sprite sprite, Color color, bool stretch)
    {
        var go = new GameObject(name);
        go.transform.SetParent(parent, false);
        var img = go.AddComponent<Image>();
        img.sprite = sprite;
        img.color = color;
        img.raycastTarget = false;
        var rt = img.rectTransform;
        if (stretch)
        {
            rt.anchorMin = Vector2.zero;
            rt.anchorMax = Vector2.one;
            rt.offsetMin = Vector2.zero;
            rt.offsetMax = Vector2.zero;
        }
        return img;
    }

    static void EnsureSprites()
    {
        if (softCircleSprite == null)
            softCircleSprite = BuildCircleSprite(128, 0f, "PressureSoftCircle");
        if (ringSprite == null)
            ringSprite = BuildCircleSprite(128, 0.28f, "PressureRingTrack");
    }

    /// <summary>innerRatio&gt;0 时画成空心环（仅轨道用）。</summary>
    static Sprite BuildCircleSprite(int size, float innerRatio, string name)
    {
        var tex = new Texture2D(size, size, TextureFormat.RGBA32, false);
        tex.name = name;
        tex.wrapMode = TextureWrapMode.Clamp;
        tex.filterMode = FilterMode.Bilinear;
        float r = (size - 1) * 0.5f;
        float inner = r * Mathf.Clamp01(innerRatio);
        float soft = 1.2f;
        for (int y = 0; y < size; y++)
        {
            for (int x = 0; x < size; x++)
            {
                float dx = x - r;
                float dy = y - r;
                float d = Mathf.Sqrt(dx * dx + dy * dy);
                float a = Mathf.Clamp01(r - d + soft);
                if (inner > 0.5f)
                {
                    float hole = Mathf.Clamp01(d - inner + soft);
                    a = Mathf.Min(a, hole);
                }
                tex.SetPixel(x, y, new Color(1f, 1f, 1f, a));
            }
        }
        tex.Apply(false, true);
        return Sprite.Create(tex, new Rect(0, 0, size, size), new Vector2(0.5f, 0.5f), 100f);
    }

    static TMP_FontAsset ResolveFont()
    {
        return UiNumberFont.GetTmp() ?? TMP_Settings.defaultFontAsset;
    }

    void ShowRingUi(float fill, bool numberVisible, int number)
    {
        EnsureUi();
        if (ringRoot == null) return;
        if (!ringRoot.gameObject.activeSelf)
            ringRoot.gameObject.SetActive(true);

        // 末 5 秒大数字仍挂在独立 canvas 上
        if (canvas != null && !canvas.gameObject.activeSelf)
            canvas.gameObject.SetActive(true);

        if (ringFill != null)
        {
            ringFill.fillAmount = Mathf.Clamp01(fill);
            // 满：青；将近空：橙红
            ringFill.color = Color.Lerp(
                new Color(1f, 0.35f, 0.2f, 0.95f),
                new Color(0.2f, 0.95f, 1f, 0.95f),
                fill);
        }

        if (ringNumber != null)
        {
            ringNumber.gameObject.SetActive(numberVisible);
            if (numberVisible)
            {
                ringNumber.text = Mathf.Max(0, number).ToString();
                if (number <= 5)
                    ringNumber.color = new Color(1f, 0.35f, 0.3f, 1f);
                else
                    ringNumber.color = new Color(1f, 0.95f, 0.35f, 1f);
            }
        }
    }

    void ShowUrgentSecond(int seconds)
    {
        EnsureUi();
        if (urgentNumber == null) return;

        seconds = Mathf.Max(0, seconds);
        if (seconds == lastShownSec)
            return;

        lastShownSec = seconds;
        SetUrgentVisible(true);
        urgentNumber.text = seconds.ToString();

        float t = 1f - seconds / 5f;
        urgentNumber.color = Color.Lerp(
            new Color(1f, 0.5f, 0.15f, 1f),
            new Color(1f, 0.1f, 0.16f, 1f),
            t);

        urgentNumber.transform.DOKill();
        DOTween.Kill(UrgentTweenId);
        urgentNumber.rectTransform.localScale = Vector3.one * 1.6f;
        urgentNumber.rectTransform
            .DOScale(1f, 0.34f)
            .SetEase(Ease.OutBack)
            .SetId(UrgentTweenId)
            .SetUpdate(true);

        PlayUrgentTickSfx(seconds);
    }

    void SetUrgentVisible(bool on)
    {
        if (urgentNumber == null) return;
        if (urgentNumber.gameObject.activeSelf == on) return;
        urgentNumber.gameObject.SetActive(on);
        if (!on)
        {
            urgentNumber.transform.DOKill();
            DOTween.Kill(UrgentTweenId);
        }
    }

    void PlayUrgentTickSfx(int secondsLeft)
    {
        float pitch = 0.92f + 0.06f * Mathf.Clamp(5 - secondsLeft, 0, 5);
        try
        {
            if (MusicManager.Instance != null)
                MusicManager.Instance.CountdownTickMusic(pitch);
            else
                MainManager.CountdownMusic();
        }
        catch
        {
            // ignore
        }
    }

    void HideCountdownUi()
    {
        SetUrgentVisible(false);
        if (ringRoot != null)
        {
            ringRoot.gameObject.SetActive(false);
            if (canvas != null)
                ringRoot.SetParent(canvas.transform, false);
        }
        if (canvas != null)
            canvas.gameObject.SetActive(false);
        if (urgentNumber != null)
            urgentNumber.transform.DOKill();
        DOTween.Kill(UrgentTweenId);
    }
}
