// SPDX-License-Identifier: MIT
// Copyright (c) 2026 boom-cube contributors
using DG.Tweening;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

/// <summary>
/// 无限模式专用结算页（不复用章节 defeat 面板）。
/// 标题 Game Over，展示总分与游玩时长，带重试 / 返回主页。
/// 全文 UI.Text + 系统字体，避免 TMP Fallback NRE。
/// </summary>
public class EndlessGameOverUi : MonoBehaviour
{
    public static EndlessGameOverUi Instance { get; private set; }
    public static bool IsVisible =>
        Instance != null && Instance.canvas != null && Instance.canvas.gameObject.activeInHierarchy;

    const int CanvasSort = 5600;
    static readonly Color ButtonYellow = new Color(1f, 0.922f, 0.016f, 1f);
    static readonly Color ButtonTextBlack = new Color(0.08f, 0.08f, 0.08f, 1f);

    Canvas canvas;
    CanvasGroup group;
    Text titleLabel;
    Text scoreLabel;
    Text scoreValue;
    Text timeLabel;
    Text timeValue;
    Text retryLabel;
    Text homeLabel;
    Button retryBtn;
    Button homeBtn;
    bool built;
    int pendingScore;
    int pendingPlaySeconds;
    bool uploadedThisRun;
    // OS font via LocalizationManager.GetCurrentOsFont


    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
    static void Bootstrap()
    {
        Ensure();
    }

    public static EndlessGameOverUi Ensure()
    {
        if (Instance != null) return Instance;
        var go = new GameObject("EndlessGameOverUi");
        DontDestroyOnLoad(go);
        Instance = go.AddComponent<EndlessGameOverUi>();
        return Instance;
    }

    public static void Show(int totalScore, float durationSeconds)
    {
        Ensure().ShowInternal(totalScore, durationSeconds);
        HighlightOfferUi.TryPresent();
    }

    public static void Hide()
    {
        if (Instance != null)
            Instance.SetVisible(false);
    }

    void Awake()
    {
        if (Instance != null && Instance != this)
        {
            Destroy(gameObject);
            return;
        }
        Instance = this;
    }

    void OnDestroy()
    {
        if (Instance == this) Instance = null;
    }

    void ShowInternal(int totalScore, float durationSeconds)
    {
        if (canvas != null)
        {
            Destroy(canvas.gameObject);
            canvas = null;
            group = null;
            built = false;
            titleLabel = null;
            scoreLabel = null;
            scoreValue = null;
            timeLabel = null;
            timeValue = null;
            retryLabel = null;
            homeLabel = null;
        }

        pendingScore = totalScore;
        pendingPlaySeconds = Mathf.Max(0, Mathf.FloorToInt(durationSeconds));
        uploadedThisRun = false;
        EndlessFallSpeedHud.Hide();
        EndlessSchemeDebugUi.Hide();
        EndlessFaceOverlayUi.Hide();
        EndlessClassicBgm.Stop();
        BuildIfNeeded();
        SilenceBackgroundMusic();
        ApplyTexts(totalScore, durationSeconds);
        SetVisible(true);
        StartAutoUpload();
        StartCoroutine(SilenceNextFrame());

        if (group != null)
        {
            DOTween.Kill(group);
            group.alpha = 0f;
            group.DOFade(1f, 0.35f).SetUpdate(true).SetEase(Ease.OutQuad);
        }
    }

    System.Collections.IEnumerator SilenceNextFrame()
    {
        yield return null;
        SilenceBackgroundMusic();
    }

    void ApplyTexts(int totalScore, float durationSeconds)
    {
        SetLabel(titleLabel, L("Endless_GameOver_Title", "游戏结束"), new Color(1f, 0.94f, 0.35f), 56, FontStyle.Bold);
        SetLabel(scoreLabel, L("Endless_GameOver_ScoreLabel", "得分"), new Color(0.65f, 0.75f, 0.85f), 22, FontStyle.Normal);
        SetLabel(scoreValue, totalScore.ToString(), new Color(0.15f, 0.95f, 1f), 44, FontStyle.Bold, numbers: true);
        SetLabel(timeLabel, L("Endless_GameOver_TimeLabel", "时长"), new Color(0.65f, 0.75f, 0.85f), 22, FontStyle.Normal);
        SetLabel(timeValue, FormatDuration(durationSeconds), new Color(1f, 0.85f, 0.25f), 40, FontStyle.Bold, numbers: true);

        string retry = L("Endless_GameOver_Retry", "再来一局");
        string home = L("Endless_GameOver_Home", "主页");
        PaintUiLabel(retryLabel, retry);
        PaintUiLabel(homeLabel, home);
    }

    void StartAutoUpload()
    {
        if (pendingScore <= 0 || uploadedThisRun) return;

        try { EndlessLeaderboardService.Submit(pendingScore, pendingPlaySeconds); }
        catch (System.Exception e) { Debug.LogWarning("[EndlessGameOverUi] Submit: " + e.Message); }

        uploadedThisRun = true;
        try { SteamEndlessLeaderboard.Ensure().UploadScore(pendingScore, pendingPlaySeconds, null); }
        catch (System.Exception e) { Debug.LogWarning("[EndlessGameOverUi] UploadScore: " + e.Message); }
    }

    static void SetLabel(Text label, string text, Color color, int size, FontStyle style, bool numbers = false)
    {
        if (label == null) return;
        if (numbers)
            UiNumberFont.Apply(label);
        else
            label.font = ResolveOsFont();
        label.text = text ?? "";
        label.color = color;
        label.fontSize = size;
        label.fontStyle = style;
        label.enabled = true;
        label.gameObject.SetActive(true);
    }

    static void PaintUiLabel(Text label, string text)
    {
        if (label == null) return;
        label.gameObject.SetActive(true);
        label.enabled = true;
        label.font = ResolveOsFont();
        label.text = text ?? "";
        label.color = ButtonTextBlack;
        label.fontSize = 34;
        label.fontStyle = FontStyle.Bold;
        label.alignment = TextAnchor.MiddleCenter;
        label.horizontalOverflow = HorizontalWrapMode.Overflow;
        label.verticalOverflow = VerticalWrapMode.Overflow;
        label.resizeTextForBestFit = false;
        label.raycastTarget = false;
    }

    static Font ResolveOsFont()
    {
        return LocalizationManager.GetCurrentOsFont(36);
    }

    static string FormatDuration(float seconds)
    {
        seconds = Mathf.Max(0f, seconds);
        int total = Mathf.FloorToInt(seconds);
        int h = total / 3600;
        int m = (total % 3600) / 60;
        int s = total % 60;
        if (h > 0)
            return $"{h:0}:{m:00}:{s:00}";
        return $"{m:00}:{s:00}";
    }

    void BuildIfNeeded()
    {
        if (built && canvas != null) return;

        var root = new GameObject("EndlessGameOverCanvas", typeof(RectTransform));
        root.transform.SetParent(transform, false);
        canvas = root.AddComponent<Canvas>();
        canvas.renderMode = RenderMode.ScreenSpaceOverlay;
        canvas.sortingOrder = CanvasSort;
        var scaler = root.AddComponent<CanvasScaler>();
        scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
        scaler.referenceResolution = new Vector2(1920f, 1080f);
        scaler.matchWidthOrHeight = 0.5f;
        root.AddComponent<GraphicRaycaster>();
        group = root.AddComponent<CanvasGroup>();

        var dim = CreateImage(root.transform, "Dim", new Color(0.02f, 0.03f, 0.06f, 0.88f));
        Stretch(dim.rectTransform);

        var card = CreateImage(root.transform, "Card", new Color(0.07f, 0.1f, 0.16f, 0.98f));
        var cardRt = card.rectTransform;
        cardRt.anchorMin = cardRt.anchorMax = new Vector2(0.5f, 0.5f);
        cardRt.pivot = new Vector2(0.5f, 0.5f);
        cardRt.sizeDelta = new Vector2(640f, 520f);
        var cardOutline = card.gameObject.AddComponent<Outline>();
        cardOutline.effectColor = new Color(0f, 0.9f, 1f, 0.55f);
        cardOutline.effectDistance = new Vector2(2f, -2f);

        var accent = CreateImage(card.transform, "Accent", new Color(1f, 0.92f, 0.15f, 1f));
        var accentRt = accent.rectTransform;
        accentRt.anchorMin = new Vector2(0.12f, 1f);
        accentRt.anchorMax = new Vector2(0.88f, 1f);
        accentRt.pivot = new Vector2(0.5f, 1f);
        accentRt.anchoredPosition = new Vector2(0f, -28f);
        accentRt.sizeDelta = new Vector2(0f, 4f);

        titleLabel = CreateLabel(card.transform, "Title", 56, new Color(1f, 0.94f, 0.35f), FontStyle.Bold, TextAnchor.MiddleCenter);
        var titleRt = titleLabel.rectTransform;
        titleRt.anchorMin = new Vector2(0.08f, 0.72f);
        titleRt.anchorMax = new Vector2(0.92f, 0.9f);
        titleRt.offsetMin = titleRt.offsetMax = Vector2.zero;

        var scoreBlock = CreateImage(card.transform, "ScoreBlock", new Color(0.04f, 0.06f, 0.1f, 0.92f));
        var sbRt = scoreBlock.rectTransform;
        sbRt.anchorMin = new Vector2(0.08f, 0.38f);
        sbRt.anchorMax = new Vector2(0.48f, 0.68f);
        sbRt.offsetMin = sbRt.offsetMax = Vector2.zero;

        scoreLabel = CreateLabel(scoreBlock.transform, "ScoreLabel", 20, new Color(0.65f, 0.75f, 0.85f), FontStyle.Normal, TextAnchor.MiddleCenter);
        var slRt = scoreLabel.rectTransform;
        slRt.anchorMin = new Vector2(0.06f, 0.58f);
        slRt.anchorMax = new Vector2(0.94f, 0.95f);
        slRt.offsetMin = slRt.offsetMax = Vector2.zero;

        scoreValue = CreateLabel(scoreBlock.transform, "ScoreValue", 40, new Color(0.15f, 0.95f, 1f), FontStyle.Bold, TextAnchor.MiddleCenter);
        var svRt = scoreValue.rectTransform;
        svRt.anchorMin = new Vector2(0.06f, 0.08f);
        svRt.anchorMax = new Vector2(0.94f, 0.62f);
        svRt.offsetMin = svRt.offsetMax = Vector2.zero;

        var timeBlock = CreateImage(card.transform, "TimeBlock", new Color(0.04f, 0.06f, 0.1f, 0.92f));
        var tbRt = timeBlock.rectTransform;
        tbRt.anchorMin = new Vector2(0.52f, 0.38f);
        tbRt.anchorMax = new Vector2(0.92f, 0.68f);
        tbRt.offsetMin = tbRt.offsetMax = Vector2.zero;

        timeLabel = CreateLabel(timeBlock.transform, "TimeLabel", 20, new Color(0.65f, 0.75f, 0.85f), FontStyle.Normal, TextAnchor.MiddleCenter);
        var tlRt = timeLabel.rectTransform;
        tlRt.anchorMin = new Vector2(0.06f, 0.58f);
        tlRt.anchorMax = new Vector2(0.94f, 0.95f);
        tlRt.offsetMin = tlRt.offsetMax = Vector2.zero;

        timeValue = CreateLabel(timeBlock.transform, "TimeValue", 36, new Color(1f, 0.85f, 0.25f), FontStyle.Bold, TextAnchor.MiddleCenter);
        var tvRt = timeValue.rectTransform;
        tvRt.anchorMin = new Vector2(0.06f, 0.08f);
        tvRt.anchorMax = new Vector2(0.94f, 0.62f);
        tvRt.offsetMin = tvRt.offsetMax = Vector2.zero;

        retryBtn = CreateLabeledButton(card.transform, "BtnRetry", out retryLabel);
        PlaceButton(retryBtn.GetComponent<RectTransform>(), 0.28f, 0.10f);
        retryBtn.onClick.AddListener(OnRetry);
        DialogButtonVisual.BindPrimary(retryBtn, retryBtn.GetComponent<Image>(), retryLabel, ButtonYellow, ButtonTextBlack);

        homeBtn = CreateLabeledButton(card.transform, "BtnHome", out homeLabel);
        PlaceButton(homeBtn.GetComponent<RectTransform>(), 0.72f, 0.10f);
        homeBtn.onClick.AddListener(OnHome);
        DialogButtonVisual.BindGhost(homeBtn, homeBtn.GetComponent<Image>(), homeLabel, ButtonYellow, ButtonTextBlack, null);

        built = true;
        SetVisible(false);
    }

    static void PlaceButton(RectTransform rt, float anchorX, float anchorY)
    {
        rt.anchorMin = rt.anchorMax = new Vector2(anchorX, anchorY);
        rt.pivot = new Vector2(0.5f, 0.5f);
        rt.anchoredPosition = Vector2.zero;
        rt.sizeDelta = new Vector2(230f, 64f);
    }

    void OnRetry()
    {
        UiButtonClickSfx.PlayClick();
        StopDefeatAndUiAudio();
        SetVisible(false);
        if (UIManager.Instance != null)
        {
            Score2Manager.Instance?.resetScore();
            UIManager.Instance.StartEndlessMode();
            return;
        }

        var node = FindObjectOfType<NodeController>(true);
        if (node != null)
            node.restartGame();
    }

    void OnHome()
    {
        UiButtonClickSfx.PlayClick();
        StopDefeatAndUiAudio();
        SetVisible(false);
        if (UIManager.Instance != null)
            UIManager.Instance.OnMainMenuButtonClicked();
        else
            EndlessMode.End();
    }

    static void SilenceBackgroundMusic()
    {
        try { MistyForestAmbientBgm.NotifyGameplayEnded(); } catch { /* ignore */ }
        try { AtmosphereProxy.HardSilenceAll(); } catch { /* ignore */ }
    }

    static void StopDefeatAndUiAudio()
    {
        try
        {
            if (MusicManager.Instance != null)
                MusicManager.Instance.StopAll();
        }
        catch { /* ignore */ }
    }

    void SetVisible(bool on)
    {
        if (canvas != null)
            canvas.gameObject.SetActive(on);
        if (!on)
        {
            ButtonTabNavigator.Clear();
            return;
        }
        ButtonTabNavigator.Bind(retryBtn, homeBtn);
    }

    static string L(string key, string fallback)
    {
        string t = LocalizationManager.GetText(key);
        return string.IsNullOrEmpty(t) || t == key ? fallback : t;
    }

    static Image CreateImage(Transform parent, string name, Color color)
    {
        var go = new GameObject(name, typeof(RectTransform), typeof(CanvasRenderer), typeof(Image));
        go.transform.SetParent(parent, false);
        var img = go.GetComponent<Image>();
        img.color = color;
        img.raycastTarget = true;
        return img;
    }

    static Text CreateLabel(Transform parent, string name, int size, Color color, FontStyle style, TextAnchor align)
    {
        var go = new GameObject(name, typeof(RectTransform), typeof(CanvasRenderer), typeof(Text));
        go.transform.SetParent(parent, false);
        var label = go.GetComponent<Text>();
        label.font = ResolveOsFont();
        label.fontSize = size;
        label.color = color;
        label.fontStyle = style;
        label.alignment = align;
        label.raycastTarget = false;
        label.horizontalOverflow = HorizontalWrapMode.Overflow;
        label.verticalOverflow = VerticalWrapMode.Overflow;
        label.text = "";
        return label;
    }

    static Button CreateLabeledButton(Transform parent, string name, out Text label)
    {
        var go = new GameObject(name, typeof(RectTransform), typeof(CanvasRenderer), typeof(Image), typeof(Button));
        go.transform.SetParent(parent, false);
        var img = go.GetComponent<Image>();
        img.color = ButtonYellow;
        var btn = go.GetComponent<Button>();
        var nav = btn.navigation;
        nav.mode = Navigation.Mode.None;
        btn.navigation = nav;
        btn.targetGraphic = img;
        btn.transition = Selectable.Transition.None;

        var labelGo = new GameObject("Label", typeof(RectTransform), typeof(CanvasRenderer), typeof(Text));
        labelGo.transform.SetParent(go.transform, false);
        label = labelGo.GetComponent<Text>();
        Stretch(label.rectTransform);
        label.font = ResolveOsFont();
        label.color = ButtonTextBlack;
        label.fontSize = 34;
        label.fontStyle = FontStyle.Bold;
        label.alignment = TextAnchor.MiddleCenter;
        label.horizontalOverflow = HorizontalWrapMode.Overflow;
        label.verticalOverflow = VerticalWrapMode.Overflow;
        label.raycastTarget = false;
        return btn;
    }

    static void Stretch(RectTransform rt)
    {
        rt.anchorMin = Vector2.zero;
        rt.anchorMax = Vector2.one;
        rt.offsetMin = Vector2.zero;
        rt.offsetMax = Vector2.zero;
        rt.localScale = Vector3.one;
    }
}
