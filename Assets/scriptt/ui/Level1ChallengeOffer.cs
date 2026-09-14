// SPDX-License-Identifier: MIT
// Copyright (c) 2026 boom-cube contributors
using System;
using System.Collections;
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

    GameObject root;
    Text titleLabel;
    Text bodyLabel;
    Text buttonLabel;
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

        if (root != null)
        {
            root.SetActive(true);
            visible = true;
            ApplyLocalizedTexts();
            return;
        }

        root = new GameObject("ChallengeOfferUI", typeof(RectTransform), typeof(Canvas), typeof(CanvasScaler), typeof(GraphicRaycaster));
        DontDestroyOnLoad(root);
        var canvas = root.GetComponent<Canvas>();
        canvas.renderMode = RenderMode.ScreenSpaceOverlay;
        canvas.sortingOrder = 30000;
        var scaler = root.GetComponent<CanvasScaler>();
        scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
        scaler.referenceResolution = new Vector2(1920, 1080);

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
        dimImg.color = new Color(0f, 0f, 0f, 0.72f);
        dimImg.raycastTarget = true;

        var panelGo = new GameObject("Panel", typeof(RectTransform), typeof(CanvasRenderer), typeof(Image));
        panelGo.transform.SetParent(root.transform, false);
        var panelRt = panelGo.GetComponent<RectTransform>();
        panelRt.anchorMin = new Vector2(0.5f, 0.5f);
        panelRt.anchorMax = new Vector2(0.5f, 0.5f);
        panelRt.pivot = new Vector2(0.5f, 0.5f);
        panelRt.sizeDelta = new Vector2(520f, 280f);
        panelRt.anchoredPosition = Vector2.zero;
        var panelImg = panelGo.GetComponent<Image>();
        panelImg.color = new Color(0.06f, 0.08f, 0.1f, 0.96f);
        panelImg.raycastTarget = true;

        titleLabel = CreateLabel(panelGo.transform, "Title", 36, new Vector2(0f, -36f), new Vector2(460f, 48f),
            new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), new Color(0.85f, 0.95f, 1f, 1f), FontStyle.Bold);

        bodyLabel = CreateLabel(panelGo.transform, "Body", 22, new Vector2(0f, 12f), new Vector2(460f, 80f),
            new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Color(1f, 1f, 1f, 0.7f), FontStyle.Normal, wrap: true);

        var btnGo = new GameObject("StartBtn", typeof(RectTransform), typeof(CanvasRenderer), typeof(Image), typeof(Button));
        btnGo.transform.SetParent(panelGo.transform, false);
        var btnRt = btnGo.GetComponent<RectTransform>();
        btnRt.anchorMin = new Vector2(0.5f, 0f);
        btnRt.anchorMax = new Vector2(0.5f, 0f);
        btnRt.pivot = new Vector2(0.5f, 0f);
        btnRt.anchoredPosition = new Vector2(0f, 36f);
        btnRt.sizeDelta = new Vector2(360f, 64f);
        var btnImg = btnGo.GetComponent<Image>();
        btnImg.color = new Color(0f, 0.75f, 0.85f, 1f);
        var btn = btnGo.GetComponent<Button>();
        btn.targetGraphic = btnImg;
        btn.onClick.AddListener(OnStartChallenge);

        buttonLabel = CreateLabel(btnGo.transform, "Label", 28, Vector2.zero, Vector2.zero,
            Vector2.zero, Vector2.one, Color.white, FontStyle.Bold, stretch: true);

        visible = true;
        ApplyLocalizedTexts();
    }

    void ApplyLocalizedTexts()
    {
        Font font = ResolveOsFont();
        if (titleLabel != null)
        {
            titleLabel.font = font;
            titleLabel.text = Loc("Info_ChallengeOffer_Title", "准备就绪");
        }
        if (bodyLabel != null)
        {
            bodyLabel.font = font;
            bodyLabel.text = Loc("Info_ChallengeOffer_Body", "教程已完成，进入真正的挑战");
        }
        if (buttonLabel != null)
        {
            buttonLabel.font = font;
            buttonLabel.text = Loc("Info_ChallengeOffer_Button", "开启挑战");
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
        Color color,
        FontStyle style,
        bool stretch = false,
        bool wrap = false)
    {
        var go = new GameObject(name, typeof(RectTransform), typeof(CanvasRenderer), typeof(Text));
        go.transform.SetParent(parent, false);
        var rt = go.GetComponent<RectTransform>();
        if (stretch)
        {
            rt.anchorMin = Vector2.zero;
            rt.anchorMax = Vector2.one;
            rt.offsetMin = Vector2.zero;
            rt.offsetMax = Vector2.zero;
        }
        else
        {
            rt.anchorMin = anchorMin;
            rt.anchorMax = anchorMax;
            rt.pivot = anchorMin;
            rt.anchoredPosition = anchoredPos;
            rt.sizeDelta = size;
        }

        var label = go.GetComponent<Text>();
        label.font = ResolveOsFont();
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

    static Font ResolveOsFont()
    {
        return LocalizationManager.GetCurrentOsFont(36);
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
        busy = true;
        visible = false;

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
            Debug.LogWarning("[Level1ChallengeOffer] 碎屏失败，直接进第 2 关: " + e.Message);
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
        if (!busy && StatusContant.levelIndex == 2 && StatusContant.GAMESTATUS == 1)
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
            SaveManager.UpdateLevelData(1, 10f, 3, 20f, recordClearTime: false);

            StatusContant.levelIndex = 2;
            StatusContant.FILDTYPE = 1;
            LevelConfig config = LevelConfigLoader.Instance != null
                ? LevelConfigLoader.Instance.GetLevel(2)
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
                        Debug.LogError("[Level1ChallengeOffer] LevelManager.Instance 为空，无法 LoadLevel(2)");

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
                    LevelManager.Instance.LoadLevel(2);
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
