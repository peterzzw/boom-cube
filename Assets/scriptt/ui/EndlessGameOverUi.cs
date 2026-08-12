// SPDX-License-Identifier: MIT
// Copyright (c) 2026 boom-cube contributors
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
    static readonly Color ButtonTextYellow = new Color(1f, 0.922f, 0.016f, 1f);

    Canvas canvas;
    CanvasGroup group;
    TextMeshProUGUI titleTmp;
    TextMeshProUGUI scoreLabelTmp;
    TextMeshProUGUI scoreValueTmp;
    TextMeshProUGUI timeLabelTmp;
    TextMeshProUGUI timeValueTmp;
    TextMeshProUGUI retryLabelTmp;
    TextMeshProUGUI homeLabelTmp;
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
        if (canvas != null)
        {
            Destroy(canvas.gameObject);
            canvas = null;
            group = null;
            built = false;
            retryLabelTmp = null;
            homeLabelTmp = null;
        }

        BuildIfNeeded();
        SilenceBackgroundMusic();
        ApplyTexts(totalScore, durationSeconds);
        SetVisible(true);

        // 再补一帧硬静音：消除脉冲 / Fade 协程可能同帧晚一步又抬音量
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
        var font = ResolveFont();
        LocalizationManager.SafeSetText(titleTmp, L("Endless_GameOver_Title"), font);
        LocalizationManager.SafeSetText(scoreLabelTmp, L("Endless_GameOver_ScoreLabel"), font);
        LocalizationManager.SafeSetText(timeLabelTmp, L("Endless_GameOver_TimeLabel"), font);
        LocalizationManager.SafeSetText(scoreValueTmp, totalScore.ToString(), font);
        LocalizationManager.SafeSetText(timeValueTmp, FormatDuration(durationSeconds), font);

        string retry = L("Endless_GameOver_Retry");
        if (string.IsNullOrEmpty(retry) || retry == "Endless_GameOver_Retry")
            retry = "再来一局";
        string home = L("Endless_GameOver_Home");
        if (string.IsNullOrEmpty(home) || home == "Endless_GameOver_Home")
            home = "返回主页";

        PaintButtonLabel(retryLabelTmp, retry, font);
        PaintButtonLabel(homeLabelTmp, home, font);
    }

    static void PaintButtonLabel(TextMeshProUGUI tmp, string text, TMP_FontAsset font)
    {
        if (tmp == null) return;
        tmp.gameObject.SetActive(true);
        tmp.enabled = true;
        LocalizationManager.SafeSetText(tmp, text, font);
        tmp.text = text ?? "";
        tmp.color = ButtonTextYellow;
        tmp.fontSize = 30f;
        tmp.fontStyle = FontStyles.Bold;
        tmp.alignment = TextAlignmentOptions.Center;
        tmp.verticalAlignment = VerticalAlignmentOptions.Middle;
        tmp.enableWordWrapping = false;
        tmp.overflowMode = TextOverflowModes.Overflow;
        tmp.characterSpacing = 0f;
        tmp.margin = Vector4.zero;
        tmp.outlineWidth = 0.22f;
        tmp.outlineColor = new Color(0f, 0f, 0f, 1f);
        tmp.ForceMeshUpdate(true);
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

        titleTmp = CreateTmp(card.transform, "Title", 56f, new Color(1f, 0.94f, 0.35f), FontStyles.Bold);
        var titleRt = titleTmp.rectTransform;
        titleRt.anchorMin = new Vector2(0.08f, 0.72f);
        titleRt.anchorMax = new Vector2(0.92f, 0.9f);
        titleRt.offsetMin = titleRt.offsetMax = Vector2.zero;
        titleTmp.alignment = TextAlignmentOptions.Center;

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

        // 按钮：文字做子节点，铺满按钮；Transition.None，避免 Tint 把字冲掉
        retryBtn = CreateLabeledButton(card.transform, "Retry", new Color(0.55f, 0.12f, 0.08f, 1f), out retryLabelTmp);
        PlaceButton(retryBtn.GetComponent<RectTransform>(), 0.28f, 0.12f);
        retryBtn.onClick.AddListener(OnRetry);

        homeBtn = CreateLabeledButton(card.transform, "Home", new Color(0.06f, 0.35f, 0.48f, 1f), out homeLabelTmp);
        PlaceButton(homeBtn.GetComponent<RectTransform>(), 0.72f, 0.12f);
        homeBtn.onClick.AddListener(OnHome);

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
        StopDefeatAndUiAudio();
        SetVisible(false);
        if (UIManager.Instance != null)
            UIManager.Instance.OnMainMenuButtonClicked();
        else
            EndlessMode.End();
    }

    /// <summary>结算页关掉 BGM；失败音效保留到点按钮再停。</summary>
    static void SilenceBackgroundMusic()
    {
        try { MistyForestAmbientBgm.NotifyGameplayEnded(); } catch { /* ignore */ }

        try { AtmosphereProxy.HardSilence(); } catch { /* ignore */ }

        // 兜底：场景里可能还有未注册为 current 的分轨
        var stems4 = UnityEngine.Object.FindObjectsOfType<FourStemMusicController4>(true);
        for (int i = 0; i < stems4.Length; i++)
            stems4[i]?.HardSilence();

        var stems = UnityEngine.Object.FindObjectsOfType<FourStemMusicController>(true);
        for (int i = 0; i < stems.Length; i++)
            stems[i]?.HardSilence();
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

    static Button CreateLabeledButton(Transform parent, string name, Color bg, out TextMeshProUGUI label)
    {
        var go = new GameObject(name, typeof(RectTransform), typeof(CanvasRenderer), typeof(Image), typeof(Button));
        go.transform.SetParent(parent, false);
        var img = go.GetComponent<Image>();
        img.color = bg;
        var btn = go.GetComponent<Button>();
        var nav = btn.navigation;
        nav.mode = Navigation.Mode.None;
        btn.navigation = nav;
        btn.targetGraphic = img;
        btn.transition = Selectable.Transition.None;

        label = CreateTmp(go.transform, "Label", 30f, ButtonTextYellow, FontStyles.Bold);
        Stretch(label.rectTransform);
        label.alignment = TextAlignmentOptions.Center;
        label.verticalAlignment = VerticalAlignmentOptions.Middle;
        label.raycastTarget = false;
        label.outlineWidth = 0.22f;
        label.outlineColor = Color.black;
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
        rt.localScale = Vector3.one;
    }
}
