// SPDX-License-Identifier: MIT
// Copyright (c) 2026 boom-cube contributors
using System;
using System.Collections;
using DG.Tweening;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

/// <summary>
/// 第 1 关引导结束后：「开启挑战」弹窗 → 屏幕破碎 → 加载第 2 关。
/// 使用 UI.Text + 系统字体；碎屏/倒计时失败时强制开打，避免卡死。
/// </summary>
public class Level1ChallengeOffer : MonoBehaviour
{
    static Level1ChallengeOffer instance;
    // OS font via LocalizationManager.GetCurrentOsFont

    const int UiVersion = 2;
    const float CardW = 560f;
    const float CardH = 348f;
    static readonly Color DimColor = new Color(0f, 0f, 0f, 0.78f);
    static readonly Color CardFill = new Color(0.055f, 0.078f, 0.145f, 0.97f);
    static readonly Color CardLine = new Color(0.45f, 0.92f, 1f, 0.95f);
    static readonly Color TitleColor = new Color(0.92f, 0.98f, 1f, 1f);
    static readonly Color BodyColor = new Color(0.82f, 0.91f, 0.96f, 0.78f);
    static readonly Color AccentColor = new Color(0.45f, 0.92f, 1f, 1f);

    static Sprite round22;
    static Sprite whiteSprite;

    GameObject root;
    CanvasGroup group;
    RectTransform cardRt;
    Text titleLabel;
    Text bodyLabel;
    Text buttonLabel;
    Button startBtn;
    int builtVersion;
    bool busy;
    bool visible;
    bool overlayAudioHeld;
    float ignoreInputUntil;
    Coroutine safetyStart;

    /// <summary>「准备就绪」弹窗是否正在显示。</summary>
    public static bool IsVisible =>
        instance != null && instance.visible && instance.root != null && instance.root.activeInHierarchy;

    public static void Show()
    {
        if (instance == null)
        {
            var go = new GameObject("Level1ChallengeOffer");
            DontDestroyOnLoad(go);
            instance = go.AddComponent<Level1ChallengeOffer>();
        }
        instance.busy = false;
        instance.BuildAndShow();
        instance.HoldOverlayAudio();
    }

    public static void Hide()
    {
        if (instance == null)
            return;
        instance.ForceHide();
    }

    void ForceHide()
    {
        if (safetyStart != null)
        {
            StopCoroutine(safetyStart);
            safetyStart = null;
        }
        busy = false;
        visible = false;
        if (group != null)
            group.DOKill();
        if (cardRt != null)
            cardRt.DOKill();
        if (root != null)
            root.SetActive(false);
        ReleaseOverlayAudio();
    }

    void OnEnable()
    {
        LocalizationManager.OnLanguageChanged += ApplyLocalizedTexts;
    }

    void OnDisable()
    {
        LocalizationManager.OnLanguageChanged -= ApplyLocalizedTexts;
    }

    void Update()
    {
        if (!visible || busy || root == null || !root.activeInHierarchy)
            return;
        // 引导最后一步也是 Enter：同帧会误触「开启挑战」
        if (Time.unscaledTime < ignoreInputUntil)
            return;
        if (!Input.GetKeyDown(KeyCode.Return)
            && !Input.GetKeyDown(KeyCode.KeypadEnter)
            && !Input.GetKeyDown(KeyCode.Space))
            return;

        OnStartChallenge();
    }

    void BuildAndShow()
    {
        if (busy) return;
        ignoreInputUntil = Time.unscaledTime + 0.35f;
        EnsureEventSystem();

        if (root != null && builtVersion != UiVersion)
        {
            Destroy(root);
            root = null;
        }

        if (root != null)
        {
            root.SetActive(true);
            visible = true;
            ApplyLocalizedTexts();
            PlayIntro();
            SelectStartButton();
            return;
        }

        root = new GameObject("ChallengeOfferUI", typeof(RectTransform), typeof(Canvas), typeof(CanvasScaler), typeof(GraphicRaycaster), typeof(CanvasGroup));
        DontDestroyOnLoad(root);
        var canvas = root.GetComponent<Canvas>();
        canvas.renderMode = RenderMode.ScreenSpaceOverlay;
        canvas.sortingOrder = 30000;
        var scaler = root.GetComponent<CanvasScaler>();
        scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
        scaler.referenceResolution = new Vector2(1920, 1080);
        group = root.GetComponent<CanvasGroup>();
        group.alpha = 0f;

        var rt = root.GetComponent<RectTransform>();
        rt.anchorMin = Vector2.zero;
        rt.anchorMax = Vector2.one;
        rt.offsetMin = Vector2.zero;
        rt.offsetMax = Vector2.zero;

        var dimGo = new GameObject("Dim", typeof(RectTransform), typeof(CanvasRenderer), typeof(Image));
        dimGo.transform.SetParent(root.transform, false);
        var dimRt = dimGo.GetComponent<RectTransform>();
        dimRt.anchorMin = Vector2.zero;
        dimRt.anchorMax = Vector2.one;
        dimRt.offsetMin = Vector2.zero;
        dimRt.offsetMax = Vector2.zero;
        var dimImg = dimGo.GetComponent<Image>();
        dimImg.sprite = WhiteSprite();
        dimImg.color = DimColor;
        dimImg.raycastTarget = true;

        var frameGo = new GameObject("CardFrame", typeof(RectTransform), typeof(CanvasRenderer), typeof(Image));
        frameGo.transform.SetParent(root.transform, false);
        cardRt = frameGo.GetComponent<RectTransform>();
        cardRt.anchorMin = cardRt.anchorMax = cardRt.pivot = new Vector2(0.5f, 0.5f);
        cardRt.sizeDelta = new Vector2(CardW + 4f, CardH + 4f);
        cardRt.anchoredPosition = Vector2.zero;
        var frameImg = frameGo.GetComponent<Image>();
        frameImg.sprite = Round22();
        frameImg.type = Image.Type.Sliced;
        frameImg.color = CardLine;
        frameImg.raycastTarget = true;

        var panelGo = new GameObject("Panel", typeof(RectTransform), typeof(CanvasRenderer), typeof(Image));
        panelGo.transform.SetParent(frameGo.transform, false);
        var panelRt = panelGo.GetComponent<RectTransform>();
        panelRt.anchorMin = Vector2.zero;
        panelRt.anchorMax = Vector2.one;
        panelRt.offsetMin = new Vector2(2.5f, 2.5f);
        panelRt.offsetMax = new Vector2(-2.5f, -2.5f);
        var panelImg = panelGo.GetComponent<Image>();
        panelImg.sprite = Round22();
        panelImg.type = Image.Type.Sliced;
        panelImg.color = CardFill;
        panelImg.raycastTarget = true;

        var accentGo = new GameObject("Accent", typeof(RectTransform), typeof(CanvasRenderer), typeof(Image));
        accentGo.transform.SetParent(panelGo.transform, false);
        var accentRt = accentGo.GetComponent<RectTransform>();
        accentRt.anchorMin = new Vector2(0.5f, 1f);
        accentRt.anchorMax = new Vector2(0.5f, 1f);
        accentRt.pivot = new Vector2(0.5f, 1f);
        accentRt.anchoredPosition = new Vector2(0f, -22f);
        accentRt.sizeDelta = new Vector2(72f, 3f);
        var accentImg = accentGo.GetComponent<Image>();
        accentImg.sprite = WhiteSprite();
        accentImg.color = AccentColor;
        accentImg.raycastTarget = false;

        titleLabel = CreateLabel(panelGo.transform, "Title", 40, new Vector2(0f, -48f), new Vector2(480f, 52f),
            new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), TitleColor, FontStyle.Bold);

        bodyLabel = CreateLabel(panelGo.transform, "Body", 20, new Vector2(0f, 18f), new Vector2(460f, 88f),
            new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), BodyColor, FontStyle.Normal, wrap: true);

        var btnGo = new GameObject("StartBtn", typeof(RectTransform), typeof(CanvasRenderer), typeof(Image), typeof(Button));
        btnGo.transform.SetParent(panelGo.transform, false);
        var btnRt = btnGo.GetComponent<RectTransform>();
        btnRt.anchorMin = btnRt.anchorMax = new Vector2(0.5f, 0f);
        btnRt.pivot = new Vector2(0.5f, 0f);
        btnRt.anchoredPosition = new Vector2(0f, 54f);
        GuideContinueButtonStyle.ApplyChrome(btnRt, 280f, "Info_ChallengeOffer_Button", "开启挑战");
        startBtn = btnGo.GetComponent<Button>();
        startBtn.onClick.AddListener(OnStartChallenge);
        UiButtonClickSfx.Bind(startBtn);
        buttonLabel = GuideContinueButtonStyle.GetLabel(btnRt);

        builtVersion = UiVersion;
        visible = true;
        ApplyLocalizedTexts();
        PlayIntro();
        SelectStartButton();
    }

    void PlayIntro()
    {
        if (group == null)
            group = root != null ? root.GetComponent<CanvasGroup>() : null;
        if (group != null)
        {
            group.DOKill();
            group.alpha = 0f;
            group.DOFade(1f, 0.22f).SetUpdate(true).SetEase(Ease.OutQuad);
        }
        if (cardRt != null)
        {
            cardRt.DOKill();
            cardRt.localScale = Vector3.one * 0.92f;
            cardRt.DOScale(1f, 0.32f).SetUpdate(true).SetEase(Ease.OutBack);
        }
    }

    void SelectStartButton()
    {
        if (EventSystem.current == null || startBtn == null || !startBtn.gameObject.activeInHierarchy)
            return;
        EventSystem.current.SetSelectedGameObject(null);
        EventSystem.current.SetSelectedGameObject(startBtn.gameObject);
    }

    void ApplyLocalizedTexts()
    {
        Font titleFont = LocalizationManager.GetCurrentOsFont(40);
        Font bodyFont = LocalizationManager.GetCurrentOsFont(20);
        if (titleLabel != null)
        {
            titleLabel.font = titleFont;
            titleLabel.fontSize = 40;
            titleLabel.text = Loc("Info_ChallengeOffer_Title", "准备就绪");
        }
        if (bodyLabel != null)
        {
            bodyLabel.font = bodyFont;
            bodyLabel.fontSize = 20;
            bodyLabel.text = Loc("Info_ChallengeOffer_Body", "教程已完成，进入真正的挑战");
        }
        if (startBtn != null)
        {
            GuideContinueButtonStyle.RefreshTexts(
                startBtn.transform as RectTransform,
                "Info_ChallengeOffer_Button",
                "开启挑战");
            buttonLabel = GuideContinueButtonStyle.GetLabel(startBtn.transform as RectTransform);
        }
    }

    static string Loc(string key, string fallback)
    {
        string t = LocalizationManager.GetText(key);
        return string.IsNullOrEmpty(t) || t == key ? fallback : t;
    }

    static void EnsureEventSystem()
    {
        if (EventSystem.current != null)
            return;
        var es = new GameObject("EventSystem", typeof(EventSystem), typeof(StandaloneInputModule));
        DontDestroyOnLoad(es);
    }

    static Text CreateLabel(
        Transform parent,
        string name,
        int fontSize,
        Vector2 anchoredPos,
        Vector2 size,
        Vector2 anchorMin,
        Vector2 anchorMax,
        Vector2 pivot,
        Color color,
        FontStyle style,
        bool wrap = false)
    {
        var go = new GameObject(name, typeof(RectTransform), typeof(CanvasRenderer), typeof(Text));
        go.transform.SetParent(parent, false);
        var rt = go.GetComponent<RectTransform>();
        rt.anchorMin = anchorMin;
        rt.anchorMax = anchorMax;
        rt.pivot = pivot;
        rt.anchoredPosition = anchoredPos;
        rt.sizeDelta = size;

        var label = go.GetComponent<Text>();
        label.font = LocalizationManager.GetCurrentOsFont(fontSize);
        label.fontSize = fontSize;
        label.fontStyle = style;
        label.alignment = TextAnchor.MiddleCenter;
        label.color = color;
        label.raycastTarget = false;
        label.horizontalOverflow = wrap ? HorizontalWrapMode.Wrap : HorizontalWrapMode.Overflow;
        label.verticalOverflow = VerticalWrapMode.Overflow;
        label.supportRichText = false;
        return label;
    }

    static Sprite WhiteSprite()
    {
        if (whiteSprite != null)
            return whiteSprite;
        var tex = new Texture2D(1, 1, TextureFormat.RGBA32, false);
        tex.SetPixel(0, 0, Color.white);
        tex.Apply(false, true);
        whiteSprite = Sprite.Create(tex, new Rect(0f, 0f, 1f, 1f), new Vector2(0.5f, 0.5f), 100f);
        return whiteSprite;
    }

    static Sprite Round22()
    {
        if (round22 != null)
            return round22;
        const int size = 64;
        const int radius = 18;
        var tex = new Texture2D(size, size, TextureFormat.RGBA32, false);
        tex.wrapMode = TextureWrapMode.Clamp;
        tex.filterMode = FilterMode.Bilinear;
        var px = new Color32[size * size];
        float r = radius;
        float max = size - 1f;
        for (int y = 0; y < size; y++)
        {
            for (int x = 0; x < size; x++)
            {
                float dx = 0f;
                float dy = 0f;
                if (x < r && y < r) { dx = r - x; dy = r - y; }
                else if (x > max - r && y < r) { dx = x - (max - r); dy = r - y; }
                else if (x < r && y > max - r) { dx = r - x; dy = y - (max - r); }
                else if (x > max - r && y > max - r) { dx = x - (max - r); dy = y - (max - r); }
                byte a = 255;
                if (dx != 0f || dy != 0f)
                {
                    float d = Mathf.Sqrt(dx * dx + dy * dy);
                    a = d <= r - 0.6f
                        ? (byte)255
                        : d >= r + 0.6f
                            ? (byte)0
                            : (byte)Mathf.Clamp(Mathf.RoundToInt((r + 0.6f - d) / 1.2f * 255f), 0, 255);
                }
                px[y * size + x] = new Color32(255, 255, 255, a);
            }
        }
        tex.SetPixels32(px);
        tex.Apply(false, true);
        round22 = Sprite.Create(
            tex, new Rect(0, 0, size, size), new Vector2(0.5f, 0.5f), 100f, 0,
            SpriteMeshType.FullRect, new Vector4(radius, radius, radius, radius));
        round22.name = "ChallengeOfferRound22";
        return round22;
    }

    void HoldOverlayAudio()
    {
        if (overlayAudioHeld) return;
        overlayAudioHeld = true;
        HintOverlayAudio.Pause();
    }

    void ReleaseOverlayAudio()
    {
        if (!overlayAudioHeld) return;
        overlayAudioHeld = false;
        HintOverlayAudio.Resume();
    }

    void OnStartChallenge()
    {
        if (busy) return;
        UiButtonClickSfx.PlayClickShort();
        busy = true;
        visible = false;

        if (group != null)
            group.DOKill();
        if (cardRt != null)
            cardRt.DOKill();

        if (root != null)
            root.SetActive(false);

        ReleaseOverlayAudio();

        if (UIManager.Instance != null)
            UIManager.Instance.ShowOnly("no");

        if (safetyStart != null)
            StopCoroutine(safetyStart);
        safetyStart = StartCoroutine(SafetyStartLevel2());

        try
        {
            ScreenShatterFx.Play(BeginLevel2Load);
        }
        catch (Exception e)
        {
            Debug.LogWarning("[Level1ChallengeOffer] 碎屏失败，直接进第 3 关: " + e.Message);
            BeginLevel2Load();
        }
    }

    IEnumerator SafetyStartLevel2()
    {
        // 碎屏回调若异常中断，约 3 秒后强制开打
        yield return new WaitForSecondsRealtime(3.2f);
        if (busy)
            BeginLevel2Load();
    }

    void BeginLevel2Load()
    {
        if (!busy && StatusContant.levelIndex == ChapterUtil.TeachFlatLevelId && StatusContant.GAMESTATUS == 1)
            return; // 已开打，防重复

        busy = false;
        if (safetyStart != null)
        {
            StopCoroutine(safetyStart);
            safetyStart = null;
        }

        try
        {
            Level1.MarkLevel1TutorialFlowDone();
            SaveManager.UpdateLevelData(ChapterUtil.TeachMoveLevelId, 10f, 3, 20f, recordClearTime: false);

            StatusContant.levelIndex = ChapterUtil.TeachFlatLevelId;
            StatusContant.FILDTYPE = 1;
            LevelConfig config = LevelConfigLoader.Instance != null
                ? LevelConfigLoader.Instance.GetLevel(ChapterUtil.TeachFlatLevelId)
                : null;
            if (config != null)
            {
                StatusContant.levelConfig = config;
                StatusContant.colorTypes = GameUtils.ConvertTypes(config.difficultyObject.paramsData.colorTypes);
            }

            if (LevelDataGenerator.LevelGenerators != null && LevelDataGenerator.LevelGenerators.Length > 0)
            {
                int index = GameConfig.GetLevelScriptSlot(StatusContant.levelIndex);
                if (index >= 0 && index < LevelDataGenerator.LevelGenerators.Length)
                    LevelDataGenerator.LevelGenerators[index]();
            }

            StatusContant.cubeColor = GameUtils.UnifiedBlockColor;
            StatusContant.isToFuck = 1;
            StatusContant.isAutogenerate = 0;
            StatusContant.UPDATEFLAG = 1;
            StatusContant.FLAG = 1;
            StatusContant.GAMESTATUS = 1;
            StatusContant.moveType = 1;
            Score2Manager.Instance?.resetScore();
            AchievementManager.Instance?.ResetPerGameAchievements();

            var pc = LevelManager.Instance != null
                ? LevelManager.Instance.playerController
                : PlayerController.Instance;
            if (pc != null)
            {
                pc.clearTutorialPauseAutoFall = false;
                pc.InterceptBoomChainFinish = null;
                pc.downType = 1;
            }

            Level1BlackBackdrop.Clear();
            InputStatus.SetAll(true);
            Time.timeScale = 1f;
            Time.fixedDeltaTime = 0.02f;

            if (PowerUI.Instance != null)
            {
                PowerUI.Instance.reset();
                PowerUI.Instance.gameObject.SetActive(true);
                if (PowerUI.Instance.transform.root != null)
                    PowerUI.Instance.transform.root.gameObject.SetActive(true);
            }

            LevelScorePanel.EnsureVisible();

            if (UIManager.Instance != null)
                UIManager.Instance.ShowOnly("ready");

            if (SceneSwitcher.Instance != null && StatusContant.levelConfig != null)
                ChapterSceneRouter.SwitchForCurrentLevel(StatusContant.levelConfig.scene);

            LevelAtmosphereGate.ApplyForCurrentLevel();
            GameUtils.ApplyLevelDownSpeed(0f, pc);
            if (StatusContant.down1_speed <= 0.0001f)
                StatusContant.down1_speed = 0.02f;
            PowerUI.Instance?.setDownSpeed();

            // 用 Forced：打断可能卡住的旧倒计时，保证一定会进 LoadLevel
            LevelStartCountdown.PlayThenForced(() =>
            {
                try
                {
                    if (UIManager.Instance != null)
                    {
                        UIManager.Instance.ShowOnly("no");
                        UIManager.Instance.PrepareSettingPanelForGameplay();
                    }

                    GameUtils.ResetPlayColorsForNewGame(
                        LevelManager.Instance != null
                            ? LevelManager.Instance.playerController
                            : PlayerController.Instance);

                    if (LevelManager.Instance != null)
                        LevelManager.Instance.LoadLevel(StatusContant.levelIndex);
                    else
                        Debug.LogError("[Level1ChallengeOffer] LevelManager.Instance 为空，无法 LoadLevel(3)");

                    LevelScorePanel.EnsureVisible();
                    HousePanelClearPressure.NotifyGameplayStarted();
                }
                catch (Exception e)
                {
                    Debug.LogError("[Level1ChallengeOffer] LoadLevel 失败: " + e);
                    StatusContant.GAMESTATUS = 1;
                    InputStatus.SetAll(true);
                }
            });
        }
        catch (Exception e)
        {
            Debug.LogError("[Level1ChallengeOffer] BeginLevel2Load 失败: " + e);
            StatusContant.GAMESTATUS = 1;
            InputStatus.SetAll(true);
            try
            {
                if (LevelManager.Instance != null)
                    LevelManager.Instance.LoadLevel(ChapterUtil.TeachFlatLevelId);
            }
            catch { /* ignore */ }
        }
        finally
        {
            if (root != null)
            {
                Destroy(root);
                root = null;
            }
        }
    }
}
