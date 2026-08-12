// SPDX-License-Identifier: MIT
// Copyright (c) 2026 boom-cube contributors
using System;
using DG.Tweening;
using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

/// <summary>
/// 无限模式专用结算页（不复用章节 defeat 面板）。
/// 标题 Game Over，展示总分与游玩时长，带重试 / 返回主页。
/// </summary>
public class EndlessGameOverUi : MonoBehaviour
{
    public static EndlessGameOverUi Instance { get; private set; }

    const string FontResourcePath = "Fonts/AlibabaPuHuiTi-3-55-Regular SDF";
    const int CanvasSort = 5600;

    Canvas canvas;
    CanvasGroup group;
    TextMeshProUGUI titleTmp;
    TextMeshProUGUI scoreLabelTmp;
    TextMeshProUGUI scoreValueTmp;
    TextMeshProUGUI timeLabelTmp;
    TextMeshProUGUI timeValueTmp;
    Button retryBtn;
    Button homeBtn;
    bool built;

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
        BuildIfNeeded();
        ApplyTexts(totalScore, durationSeconds);
        SetVisible(true);

        if (group != null)
        {
            DOTween.Kill(group);
            group.alpha = 0f;
            group.DOFade(1f, 0.35f).SetUpdate(true).SetEase(Ease.OutQuad);
        }
    }

    void ApplyTexts(int totalScore, float durationSeconds)
    {
        var font = ResolveFont();
        LocalizationManager.SafeSetText(titleTmp, L("Endless_GameOver_Title"), font);
        LocalizationManager.SafeSetText(scoreLabelTmp, L("Endless_GameOver_ScoreLabel"), font);
        LocalizationManager.SafeSetText(timeLabelTmp, L("Endless_GameOver_TimeLabel"), font);
        LocalizationManager.SafeSetText(scoreValueTmp, totalScore.ToString(), font);
        LocalizationManager.SafeSetText(timeValueTmp, FormatDuration(durationSeconds), font);

        var retryLabel = retryBtn != null ? retryBtn.GetComponentInChildren<TextMeshProUGUI>(true) : null;
        var homeLabel = homeBtn != null ? homeBtn.GetComponentInChildren<TextMeshProUGUI>(true) : null;
        LocalizationManager.SafeSetText(retryLabel, L("Endless_GameOver_Retry"), font);
        LocalizationManager.SafeSetText(homeLabel, L("Endless_GameOver_Home"), font);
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

        // 全屏暗底
        var dim = CreateImage(root.transform, "Dim", new Color(0.02f, 0.03f, 0.06f, 0.88f));
        Stretch(dim.rectTransform);

        // 中央卡片
        var card = CreateImage(root.transform, "Card", new Color(0.07f, 0.1f, 0.16f, 0.98f));
        var cardRt = card.rectTransform;
        cardRt.anchorMin = cardRt.anchorMax = new Vector2(0.5f, 0.5f);
        cardRt.pivot = new Vector2(0.5f, 0.5f);
        cardRt.sizeDelta = new Vector2(640f, 520f);
        var cardOutline = card.gameObject.AddComponent<Outline>();
        cardOutline.effectColor = new Color(0f, 0.9f, 1f, 0.55f);
        cardOutline.effectDistance = new Vector2(2f, -2f);

        // 顶部分割亮线
        var accent = CreateImage(card.transform, "Accent", new Color(1f, 0.92f, 0.15f, 1f));
        var accentRt = accent.rectTransform;
        accentRt.anchorMin = new Vector2(0.12f, 1f);
        accentRt.anchorMax = new Vector2(0.88f, 1f);
        accentRt.pivot = new Vector2(0.5f, 1f);
        accentRt.anchoredPosition = new Vector2(0f, -28f);
        accentRt.sizeDelta = new Vector2(0f, 4f);

        titleTmp = CreateTmp(card.transform, "Title", 56f, new Color(1f, 0.94f, 0.35f), FontStyles.Bold);
        var titleRt = titleTmp.rectTransform;
        titleRt.anchorMin = new Vector2(0.08f, 0.72f);
        titleRt.anchorMax = new Vector2(0.92f, 0.9f);
        titleRt.offsetMin = titleRt.offsetMax = Vector2.zero;
        titleTmp.alignment = TextAlignmentOptions.Center;

        // 得分块
        var scoreBlock = CreateImage(card.transform, "ScoreBlock", new Color(0.04f, 0.06f, 0.1f, 0.92f));
        var sbRt = scoreBlock.rectTransform;
        sbRt.anchorMin = new Vector2(0.1f, 0.48f);
        sbRt.anchorMax = new Vector2(0.9f, 0.68f);
        sbRt.offsetMin = sbRt.offsetMax = Vector2.zero;

        scoreLabelTmp = CreateTmp(scoreBlock.transform, "ScoreLabel", 22f, new Color(0.65f, 0.75f, 0.85f), FontStyles.Normal);
        var slRt = scoreLabelTmp.rectTransform;
        slRt.anchorMin = new Vector2(0.06f, 0.55f);
        slRt.anchorMax = new Vector2(0.94f, 0.95f);
        slRt.offsetMin = slRt.offsetMax = Vector2.zero;
        scoreLabelTmp.alignment = TextAlignmentOptions.Center;

        scoreValueTmp = CreateTmp(scoreBlock.transform, "ScoreValue", 44f, Color.white, FontStyles.Bold);
        var svRt = scoreValueTmp.rectTransform;
        svRt.anchorMin = new Vector2(0.06f, 0.05f);
        svRt.anchorMax = new Vector2(0.94f, 0.6f);
        svRt.offsetMin = svRt.offsetMax = Vector2.zero;
        scoreValueTmp.alignment = TextAlignmentOptions.Center;
        scoreValueTmp.color = new Color(0.15f, 0.95f, 1f);

        // 时长块
        var timeBlock = CreateImage(card.transform, "TimeBlock", new Color(0.04f, 0.06f, 0.1f, 0.92f));
        var tbRt = timeBlock.rectTransform;
        tbRt.anchorMin = new Vector2(0.1f, 0.28f);
        tbRt.anchorMax = new Vector2(0.9f, 0.46f);
        tbRt.offsetMin = tbRt.offsetMax = Vector2.zero;

        timeLabelTmp = CreateTmp(timeBlock.transform, "TimeLabel", 22f, new Color(0.65f, 0.75f, 0.85f), FontStyles.Normal);
        var tlRt = timeLabelTmp.rectTransform;
        tlRt.anchorMin = new Vector2(0.06f, 0.55f);
        tlRt.anchorMax = new Vector2(0.94f, 0.95f);
        tlRt.offsetMin = tlRt.offsetMax = Vector2.zero;
        timeLabelTmp.alignment = TextAlignmentOptions.Center;

        timeValueTmp = CreateTmp(timeBlock.transform, "TimeValue", 40f, Color.white, FontStyles.Bold);
        var tvRt = timeValueTmp.rectTransform;
        tvRt.anchorMin = new Vector2(0.06f, 0.05f);
        tvRt.anchorMax = new Vector2(0.94f, 0.6f);
        tvRt.offsetMin = tvRt.offsetMax = Vector2.zero;
        timeValueTmp.alignment = TextAlignmentOptions.Center;
        timeValueTmp.color = new Color(1f, 0.85f, 0.25f);

        // 按钮行
        retryBtn = CreateButton(card.transform, "Retry", new Color(1f, 0.92f, 0.12f, 1f));
        var rRt = retryBtn.GetComponent<RectTransform>();
        rRt.anchorMin = rRt.anchorMax = new Vector2(0.28f, 0.12f);
        rRt.pivot = new Vector2(0.5f, 0.5f);
        rRt.sizeDelta = new Vector2(200f, 56f);
        CreateTmp(retryBtn.transform, "Label", 24f, new Color(0.06f, 0.07f, 0.09f), FontStyles.Bold).alignment = TextAlignmentOptions.Center;
        Stretch(retryBtn.transform.Find("Label").GetComponent<RectTransform>());
        retryBtn.onClick.AddListener(OnRetry);

        homeBtn = CreateButton(card.transform, "Home", new Color(0.12f, 0.55f, 0.72f, 1f));
        var hRt = homeBtn.GetComponent<RectTransform>();
        hRt.anchorMin = hRt.anchorMax = new Vector2(0.72f, 0.12f);
        hRt.pivot = new Vector2(0.5f, 0.5f);
        hRt.sizeDelta = new Vector2(200f, 56f);
        CreateTmp(homeBtn.transform, "Label", 24f, Color.white, FontStyles.Bold).alignment = TextAlignmentOptions.Center;
        Stretch(homeBtn.transform.Find("Label").GetComponent<RectTransform>());
        homeBtn.onClick.AddListener(OnHome);

        built = true;
        SetVisible(false);
    }

    void OnRetry()
    {
        SetVisible(false);
        if (UIManager.Instance != null)
        {
            // 保持无限模式，重开一局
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
        SetVisible(false);
        if (UIManager.Instance != null)
            UIManager.Instance.OnMainMenuButtonClicked();
        else
            EndlessMode.End();
    }

    void SetVisible(bool on)
    {
        if (canvas != null)
            canvas.gameObject.SetActive(on);
        if (on && EventSystem.current != null)
            EventSystem.current.SetSelectedGameObject(null);
    }

    static string L(string key) => LocalizationManager.GetText(key);

    static TMP_FontAsset ResolveFont()
    {
        var font = Resources.Load<TMP_FontAsset>(FontResourcePath);
        if (font == null)
            font = LocalizationManager.GetChineseUiFont();
        if (font == null)
            font = TMP_Settings.defaultFontAsset;
        return font;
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

    static Button CreateButton(Transform parent, string name, Color color)
    {
        var go = new GameObject(name, typeof(RectTransform), typeof(CanvasRenderer), typeof(Image), typeof(Button));
        go.transform.SetParent(parent, false);
        var img = go.GetComponent<Image>();
        img.color = color;
        var btn = go.GetComponent<Button>();
        var nav = btn.navigation;
        nav.mode = Navigation.Mode.None;
        btn.navigation = nav;
        var colors = btn.colors;
        colors.highlightedColor = Color.Lerp(color, Color.white, 0.18f);
        colors.pressedColor = Color.Lerp(color, Color.black, 0.2f);
        btn.colors = colors;
        return btn;
    }

    static TextMeshProUGUI CreateTmp(Transform parent, string name, float size, Color color, FontStyles style)
    {
        var go = new GameObject(name, typeof(RectTransform), typeof(TextMeshProUGUI));
        go.transform.SetParent(parent, false);
        var tmp = go.GetComponent<TextMeshProUGUI>();
        tmp.fontSize = size;
        tmp.color = color;
        tmp.fontStyle = style;
        tmp.raycastTarget = false;
        tmp.enableWordWrapping = false;
        tmp.overflowMode = TextOverflowModes.Overflow;
        return tmp;
    }

    static void Stretch(RectTransform rt)
    {
        rt.anchorMin = Vector2.zero;
        rt.anchorMax = Vector2.one;
        rt.offsetMin = Vector2.zero;
        rt.offsetMax = Vector2.zero;
    }
}
