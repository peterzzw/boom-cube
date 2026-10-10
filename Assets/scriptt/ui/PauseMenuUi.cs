// SPDX-License-Identifier: MIT
// Copyright (c) 2026 boom-cube contributors
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

/// <summary>
/// 游戏中 Esc：只保留「返回主页 / 继续」。
/// Loading、倒计时、对局中点返回主页会再确认：不退还金币。
/// </summary>
public class PauseMenuUi : MonoBehaviour
{
    public static PauseMenuUi Instance { get; private set; }

    public static bool IsOpen => Instance != null && Instance.open;
    public static bool IsHeld => IsOpen;
    public static bool ConfirmOpen => Instance != null && Instance.confirmOn;

    const int CanvasSort = 30120;
    static readonly Color Boom = new Color(0f, 0.941f, 1f, 1f);
    static readonly Color Ink = new Color(0.918f, 0.965f, 1f, 1f);
    static readonly Color Muted = new Color(0.745f, 0.843f, 0.922f, 0.82f);
    static readonly Color DimColor = new Color(0.008f, 0.016f, 0.039f, 0.78f);
    static readonly Color CardFill = new Color(0.016f, 0.039f, 0.071f, 0.98f);
    static readonly Color ConfirmFill = new Color(1f, 0.902f, 0.290f, 1f);
    static readonly Color ConfirmInk = new Color(0.086f, 0.071f, 0f, 1f);
    static readonly Color GhostFill = new Color(0f, 0.941f, 1f, 0.12f);
    static readonly Color GhostLine = new Color(0f, 0.941f, 1f, 0.40f);

    Canvas canvas;
    GameObject pauseRoot;
    GameObject confirmRoot;
    Text pauseTitle;
    Text homeLabel;
    Text continueLabel;
    Text confirmTitle;
    Text confirmBody;
    Text confirmCancelLabel;
    Text confirmOkLabel;
    Button homeBtn;
    Button continueBtn;
    Button confirmCancelBtn;
    Button confirmOkBtn;

    bool open;
    bool confirmOn;
    bool frozen;
    int savedUpdateFlag = 2;
    float savedTimeScale = 1f;
    bool savedListenerPause;
    bool savedNavEvents;
    bool leaving;

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
    static void Bootstrap()
    {
        if (Instance != null) return;
        var go = new GameObject(nameof(PauseMenuUi));
        Object.DontDestroyOnLoad(go);
        go.AddComponent<PauseMenuUi>();
    }

    void Awake()
    {
        if (Instance != null && Instance != this)
        {
            Destroy(gameObject);
            return;
        }
        Instance = this;
        Build();
        SetPauseVisible(false);
        SetConfirmVisible(false);
    }

    void OnEnable()
    {
        LocalizationManager.OnLanguageChanged += ApplyTexts;
    }

    void OnDisable()
    {
        LocalizationManager.OnLanguageChanged -= ApplyTexts;
    }

    void OnDestroy()
    {
        if (Instance == this) Instance = null;
    }

    public static bool CanOpen()
    {
        if (IsOpen) return false;
        if (SkillPickPageUi.IsVisible) return false;
        if (HouseSupplyUi.IsOpen) return false;
        if (SkillUseOverlayUi.IsOpen) return false;
        if (InGameKeyBindPopupUi.IsOpen) return false;
        if (Level5ExpertDemoUi.IsOpen) return false;
        if (HtmlStyleLevelSelect.Instance != null && HtmlStyleLevelSelect.Instance.IsOpen)
            return false;
        if (Chapter2DefeatUi.IsOpen) return false;
        if (Chapter2SectionComplete.IsOpen) return false;
        if (Chapter2UpgradeUi.IsOpen) return false;
        if (DemoExperienceEndUi.IsVisible) return false;
        if (EndlessGameOverUi.IsVisible) return false;
        if (PanelOn("main") || PanelOn("level") || PanelOn("victory") || PanelOn("defeat"))
            return false;
        if (FakeLoadingBarManager.Instance != null && FakeLoadingBarManager.IsSplash)
            return false;
        if (FakeLoadingBarManager.IsLevelEntry)
            return true;
        if (LevelStartCountdown.IsBusy)
            return true;
        if (StatusContant.FLAG == 1)
            return true;
        if (PanelOn("ready") || PanelOn("pause"))
            return true;
        return false;
    }

    public static bool ShouldConfirmQuit()
    {
        if (Instance != null && Instance.leaving) return false;
        if (IsOpen) return true;
        if (FakeLoadingBarManager.IsLevelEntry) return true;
        if (LevelStartCountdown.IsBusy) return true;
        if (StatusContant.FLAG == 1) return true;
        if (PanelOn("ready") || PanelOn("pause")) return true;
        return false;
    }

    public static void Show()
    {
        if (Instance == null) Bootstrap();
        if (Instance.open) return;
        if (!CanOpen() && !Instance.open) return;
        Instance.ShowInternal();
        AnalyticsManager.Instance?.NotifyEscPress("open_pause");
    }

    public static void Resume()
    {
        if (Instance == null || !Instance.open) return;
        Instance.HideInternal(restoreGameplay: true);
    }

    public static void HandleEscape()
    {
        if (Instance == null || !Instance.open) return;
        if (Instance.confirmOn)
        {
            AnalyticsManager.Instance?.NotifyEscPress("cancel_quit");
            Instance.HideConfirm();
            return;
        }
        AnalyticsManager.Instance?.NotifyEscPress("resume");
        Resume();
    }

    public static void ShowQuitConfirm()
    {
        if (Instance == null) Bootstrap();
        if (!Instance.open)
            Instance.ShowInternal();
        Instance.ShowConfirm();
    }

    public static void AbortAndHide()
    {
        if (Instance == null) return;
        Instance.leaving = true;
        LevelStartCountdown.Abort();
        FakeLoadingBarManager.AbortLevelEntry();
        Instance.ReleaseForLeave();
        Instance.leaving = false;
    }

    void ShowInternal()
    {
        Build();
        FreezeWorld();
        confirmOn = false;
        SetConfirmVisible(false);
        SetPauseVisible(true);
        open = true;
        ApplyTexts();
        Cursor.visible = true;
        BindPauseButtons(preferContinue: true);
    }

    void HideInternal(bool restoreGameplay)
    {
        confirmOn = false;
        SetConfirmVisible(false);
        SetPauseVisible(false);
        open = false;
        ButtonTabNavigator.Clear();
        if (restoreGameplay)
            UnfreezeWorld();
    }

    void ReleaseForLeave()
    {
        confirmOn = false;
        SetConfirmVisible(false);
        SetPauseVisible(false);
        open = false;
        ButtonTabNavigator.Clear();
        if (frozen)
        {
            frozen = false;
            Time.timeScale = 1f;
            if (EventSystem.current != null)
                EventSystem.current.sendNavigationEvents = savedNavEvents;
            FakeLoadingBarManager.SetMenuPaused(false);
            LevelStartCountdown.SetMenuPaused(false);
        }
        HintOverlayAudio.ClearSilent();
        MainManager.StopAll();
        AudioListener.pause = false;
    }

    void ShowConfirm()
    {
        confirmOn = true;
        SetConfirmVisible(true);
        ApplyTexts();
        BindConfirmButtons();
    }

    void HideConfirm()
    {
        confirmOn = false;
        SetConfirmVisible(false);
        BindPauseButtons(preferContinue: false);
    }

    void OnContinue()
    {
        Resume();
    }

    void OnHome()
    {
        ShowConfirm();
    }

    void OnConfirmCancel()
    {
        HideConfirm();
    }

    void OnConfirmLeave()
    {
        leaving = true;
        LevelStartCountdown.Abort();
        FakeLoadingBarManager.AbortLevelEntry();
        ReleaseForLeave();
        leaving = false;
        if (UIManager.Instance != null)
            UIManager.Instance.LeaveToMainMenu("pause");
        else
            MainManager.OverGame();
    }

    void FreezeWorld()
    {
        if (frozen) return;
        frozen = true;
        savedUpdateFlag = StatusContant.UPDATEFLAG;
        savedTimeScale = Time.timeScale;
        savedListenerPause = AudioListener.pause;
        savedNavEvents = EventSystem.current != null && EventSystem.current.sendNavigationEvents;

        StatusContant.UPDATEFLAG = 2;
        Time.timeScale = 0f;
        AudioListener.pause = true;
        if (EventSystem.current != null)
            EventSystem.current.sendNavigationEvents = true;

        try
        {
            if (MusicManager.Instance != null && MusicManager.Instance.musicMain != null)
                MusicManager.Instance.musicMain.PauseGame();
        }
        catch { /* ignore */ }
        try { AtmosphereProxy.PauseAllStems(); } catch { /* ignore */ }

        FakeLoadingBarManager.SetMenuPaused(true);
        LevelStartCountdown.SetMenuPaused(true);
    }

    void UnfreezeWorld()
    {
        if (!frozen) return;
        frozen = false;
        StatusContant.UPDATEFLAG = savedUpdateFlag;
        Time.timeScale = savedTimeScale > 0.0001f ? savedTimeScale : 1f;
        AudioListener.pause = savedListenerPause;
        if (EventSystem.current != null)
            EventSystem.current.sendNavigationEvents = savedNavEvents;

        try
        {
            if (MusicManager.Instance != null && MusicManager.Instance.musicMain != null)
                MusicManager.Instance.musicMain.ResumeGame();
        }
        catch { /* ignore */ }
        try { AtmosphereProxy.UnpauseAllStems(); } catch { /* ignore */ }

        FakeLoadingBarManager.SetMenuPaused(false);
        LevelStartCountdown.SetMenuPaused(false);
    }

    void BindPauseButtons(bool preferContinue)
    {
        var list = new List<Button>();
        if (homeBtn != null) list.Add(homeBtn);
        if (continueBtn != null) list.Add(continueBtn);
        ButtonTabNavigator.Bind(list);
        SelectButton(preferContinue ? continueBtn : homeBtn);
    }

    void BindConfirmButtons()
    {
        var list = new List<Button>();
        if (confirmCancelBtn != null) list.Add(confirmCancelBtn);
        if (confirmOkBtn != null) list.Add(confirmOkBtn);
        ButtonTabNavigator.Bind(list);
        SelectButton(confirmCancelBtn);
    }

    static void SelectButton(Button btn)
    {
        if (btn == null || EventSystem.current == null) return;
        EventSystem.current.SetSelectedGameObject(btn.gameObject);
    }

    void ApplyTexts()
    {
        Font titleFont = LocalizationManager.GetCurrentOsFont(28);
        Font bodyFont = LocalizationManager.GetCurrentOsFont(20);
        Font btnFont = LocalizationManager.GetCurrentOsFont(18);
        if (pauseTitle != null)
        {
            if (titleFont != null) pauseTitle.font = titleFont;
            pauseTitle.text = Loc("Pause_Title", "暂停");
        }
        if (homeLabel != null)
        {
            if (btnFont != null) homeLabel.font = btnFont;
            homeLabel.text = Loc("Pause_Home", "返回主页");
        }
        if (continueLabel != null)
        {
            if (btnFont != null) continueLabel.font = btnFont;
            continueLabel.text = Loc("Button_Continue", "继续");
        }
        if (confirmTitle != null)
        {
            if (titleFont != null) confirmTitle.font = titleFont;
            confirmTitle.text = Loc("Pause_QuitTitle", "返回主页");
        }
        if (confirmBody != null)
        {
            if (bodyFont != null) confirmBody.font = bodyFont;
            confirmBody.text = Loc("Pause_QuitBody", "返回不退还金币，是否继续返回？");
        }
        if (confirmCancelLabel != null)
        {
            if (btnFont != null) confirmCancelLabel.font = btnFont;
            confirmCancelLabel.text = Loc("SkillPick_DlgCancel", "取消");
        }
        if (confirmOkLabel != null)
        {
            if (btnFont != null) confirmOkLabel.font = btnFont;
            confirmOkLabel.text = Loc("Pause_QuitConfirm", "继续返回");
        }
    }

    void Build()
    {
        if (canvas != null) return;

        var root = new GameObject("PauseMenuCanvas", typeof(RectTransform));
        root.transform.SetParent(transform, false);
        canvas = root.AddComponent<Canvas>();
        canvas.renderMode = RenderMode.ScreenSpaceOverlay;
        canvas.sortingOrder = CanvasSort;
        var scaler = root.AddComponent<CanvasScaler>();
        scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
        scaler.referenceResolution = new Vector2(1920, 1080);
        scaler.matchWidthOrHeight = 0.5f;
        root.AddComponent<GraphicRaycaster>();

        pauseRoot = MakeDim(root.transform, "PauseRoot");
        var pauseCard = MakeCard(pauseRoot.transform, 520f, 220f);
        pauseTitle = UiText(pauseCard.transform, "Title", 28, Ink, TextAnchor.MiddleCenter);
        pauseTitle.fontStyle = FontStyle.Bold;
        Place(pauseTitle.rectTransform, 0.5f, 1f, 0.5f, 1f, 0f, -28f, 460f, 40f);
        homeLabel = MakeGhost(pauseCard.transform, "Home", 0.5f, 0f, 0.5f, 0f, -110f, 28f, 188f, 48f, OnHome, out homeBtn);
        continueLabel = MakeHot(pauseCard.transform, "Continue", 0.5f, 0f, 0.5f, 0f, 110f, 28f, 188f, 48f, OnContinue, out continueBtn);

        confirmRoot = MakeDim(root.transform, "ConfirmRoot");
        var confirmCard = MakeCard(confirmRoot.transform, 560f, 260f);
        confirmTitle = UiText(confirmCard.transform, "Title", 26, Ink, TextAnchor.MiddleCenter);
        confirmTitle.fontStyle = FontStyle.Bold;
        Place(confirmTitle.rectTransform, 0.5f, 1f, 0.5f, 1f, 0f, -28f, 500f, 36f);
        confirmBody = UiText(confirmCard.transform, "Body", 20, Muted, TextAnchor.MiddleCenter);
        confirmBody.horizontalOverflow = HorizontalWrapMode.Wrap;
        confirmBody.verticalOverflow = VerticalWrapMode.Overflow;
        Place(confirmBody.rectTransform, 0.5f, 0.5f, 0.5f, 0.5f, 0f, 12f, 480f, 80f);
        confirmCancelLabel = MakeGhost(confirmCard.transform, "Cancel", 0.5f, 0f, 0.5f, 0f, -110f, 28f, 188f, 48f, OnConfirmCancel, out confirmCancelBtn);
        confirmOkLabel = MakeHot(confirmCard.transform, "Ok", 0.5f, 0f, 0.5f, 0f, 110f, 28f, 188f, 48f, OnConfirmLeave, out confirmOkBtn);
    }

    void SetPauseVisible(bool on)
    {
        if (pauseRoot != null)
            pauseRoot.SetActive(on);
        if (canvas != null)
            canvas.gameObject.SetActive(on || confirmOn);
    }

    void SetConfirmVisible(bool on)
    {
        if (confirmRoot != null)
            confirmRoot.SetActive(on);
        if (canvas != null)
            canvas.gameObject.SetActive(open || on);
    }

    static bool PanelOn(string key)
    {
        if (UIManager.Instance == null) return false;
        var p = UIManager.Instance.GetPanel(key);
        return p != null && p.activeInHierarchy;
    }

    GameObject MakeDim(Transform parent, string name)
    {
        var go = new GameObject(name, typeof(RectTransform), typeof(CanvasRenderer), typeof(Image));
        go.transform.SetParent(parent, false);
        Stretch(go.GetComponent<RectTransform>());
        var img = go.GetComponent<Image>();
        img.color = DimColor;
        img.raycastTarget = true;
        return go;
    }

    GameObject MakeCard(Transform parent, float w, float h)
    {
        var go = new GameObject("Card", typeof(RectTransform), typeof(CanvasRenderer), typeof(Image));
        go.transform.SetParent(parent, false);
        Place(go.GetComponent<RectTransform>(), 0.5f, 0.5f, 0.5f, 0.5f, 0f, 0f, w, h);
        var img = go.GetComponent<Image>();
        img.color = CardFill;
        img.raycastTarget = true;
        var ol = go.AddComponent<Outline>();
        ol.effectColor = new Color(Boom.r, Boom.g, Boom.b, 0.55f);
        ol.effectDistance = new Vector2(1.6f, -1.6f);
        return go;
    }

    Text MakeGhost(Transform parent, string name, float ax, float ay, float px, float py, float x, float y, float w, float h, UnityEngine.Events.UnityAction onClick, out Button btn)
    {
        var go = new GameObject(name, typeof(RectTransform), typeof(CanvasRenderer), typeof(Image), typeof(Button));
        go.transform.SetParent(parent, false);
        Place(go.GetComponent<RectTransform>(), ax, ay, px, py, x, y, w, h);
        var img = go.GetComponent<Image>();
        img.color = GhostFill;
        var ol = go.AddComponent<Outline>();
        ol.effectColor = GhostLine;
        ol.effectDistance = new Vector2(1.4f, -1.4f);
        btn = go.GetComponent<Button>();
        btn.targetGraphic = img;
        btn.transition = Selectable.Transition.None;
        btn.onClick.AddListener(() =>
        {
            UiButtonClickSfx.PlayClick();
            onClick?.Invoke();
        });
        var t = UiText(go.transform, "L", 18, Boom, TextAnchor.MiddleCenter);
        Stretch(t.rectTransform);
        DialogButtonVisual.BindGhost(btn, img, t, GhostFill, Boom, ol);
        return t;
    }

    Text MakeHot(Transform parent, string name, float ax, float ay, float px, float py, float x, float y, float w, float h, UnityEngine.Events.UnityAction onClick, out Button btn)
    {
        var go = new GameObject(name, typeof(RectTransform), typeof(CanvasRenderer), typeof(Image), typeof(Button));
        go.transform.SetParent(parent, false);
        Place(go.GetComponent<RectTransform>(), ax, ay, px, py, x, y, w, h);
        var img = go.GetComponent<Image>();
        img.color = ConfirmFill;
        var ol = go.AddComponent<Outline>();
        ol.effectColor = new Color(ConfirmFill.r, ConfirmFill.g, ConfirmFill.b, 0.7f);
        ol.effectDistance = new Vector2(1.4f, -1.4f);
        btn = go.GetComponent<Button>();
        btn.targetGraphic = img;
        btn.transition = Selectable.Transition.None;
        btn.onClick.AddListener(() =>
        {
            UiButtonClickSfx.PlayClick();
            onClick?.Invoke();
        });
        var t = UiText(go.transform, "L", 18, ConfirmInk, TextAnchor.MiddleCenter);
        t.fontStyle = FontStyle.Bold;
        Stretch(t.rectTransform);
        DialogButtonVisual.BindPrimary(btn, img, t, ConfirmFill, ConfirmInk);
        return t;
    }

    static Text UiText(Transform parent, string name, int size, Color c, TextAnchor anchor)
    {
        var go = new GameObject(name, typeof(RectTransform), typeof(CanvasRenderer), typeof(Text));
        go.transform.SetParent(parent, false);
        var t = go.GetComponent<Text>();
        t.font = LocalizationManager.GetCurrentOsFont(size);
        t.fontSize = size;
        t.color = c;
        t.alignment = anchor;
        t.horizontalOverflow = HorizontalWrapMode.Overflow;
        t.verticalOverflow = VerticalWrapMode.Overflow;
        t.raycastTarget = false;
        t.supportRichText = false;
        return t;
    }

    static void Place(RectTransform rt, float ax, float ay, float px, float py, float x, float y, float w, float h)
    {
        rt.anchorMin = rt.anchorMax = new Vector2(ax, ay);
        rt.pivot = new Vector2(px, py);
        rt.anchoredPosition = new Vector2(x, y);
        rt.sizeDelta = new Vector2(w, h);
    }

    static void Stretch(RectTransform rt)
    {
        rt.anchorMin = Vector2.zero;
        rt.anchorMax = Vector2.one;
        rt.offsetMin = rt.offsetMax = Vector2.zero;
    }

    static string Loc(string key, string fallback)
    {
        string t = LocalizationManager.GetText(key);
        if (string.IsNullOrEmpty(t) || t == key) return fallback;
        return t;
    }
}
