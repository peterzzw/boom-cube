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
    // 关卡页「再次挑战」同款：黄底黑字，对比最稳
    static readonly Color ButtonYellow = new Color(1f, 0.922f, 0.016f, 1f);
    static readonly Color ButtonTextBlack = new Color(0.08f, 0.08f, 0.08f, 1f);

    Canvas canvas;
    CanvasGroup group;
    TextMeshProUGUI titleTmp;
    TextMeshProUGUI scoreLabelTmp;
    TextMeshProUGUI scoreValueTmp;
    TextMeshProUGUI timeLabelTmp;
    TextMeshProUGUI timeValueTmp;
    Text retryLabel;
    Text homeLabel;
    Text uploadLabel;
    TextMeshProUGUI uploadStatusTmp;
    Button retryBtn;
    Button homeBtn;
    Button uploadBtn;
    bool built;
    int pendingScore;
    bool uploadedThisRun;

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
            retryLabel = null;
            homeLabel = null;
            uploadLabel = null;
            uploadStatusTmp = null;
        }

        pendingScore = totalScore;
        uploadedThisRun = false;
        BuildIfNeeded();
        SilenceBackgroundMusic();
        ApplyTexts(totalScore, durationSeconds);
        ResetUploadUi();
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

        // 按钮不用 TMP：系统动态字体保证中文/英文一定画得出来
        string retry = L("Endless_GameOver_Retry");
        if (string.IsNullOrEmpty(retry) || retry == "Endless_GameOver_Retry")
            retry = "再来一局";
        string home = L("Endless_GameOver_Home");
        if (string.IsNullOrEmpty(home) || home == "Endless_GameOver_Home")
            home = "主页";

        PaintUiLabel(retryLabel, retry);
        PaintUiLabel(homeLabel, home);

        string upload = L("Endless_GameOver_Upload");
        if (string.IsNullOrEmpty(upload) || upload == "Endless_GameOver_Upload")
            upload = "上传排行榜";
        PaintUiLabel(uploadLabel, upload);
    }

    void ResetUploadUi()
    {
        if (uploadBtn != null)
        {
            uploadBtn.interactable = pendingScore > 0;
            uploadBtn.gameObject.SetActive(true);
        }
        if (uploadStatusTmp != null)
        {
            uploadStatusTmp.gameObject.SetActive(pendingScore <= 0);
            if (pendingScore <= 0)
            {
                LocalizationManager.SafeSetText(uploadStatusTmp,
                    LocStatus("Endless_GameOver_UploadZero", "本局无得分，无法上传"),
                    ResolveFont());
                uploadStatusTmp.color = new Color(0.7f, 0.75f, 0.8f);
            }
            else
            {
                uploadStatusTmp.text = "";
            }
        }
    }

    static string LocStatus(string key, string fallback)
    {
        string t = LocalizationManager.GetText(key);
        return string.IsNullOrEmpty(t) || t == key ? fallback : t;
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
        return Font.CreateDynamicFontFromOSFont(new[]
        {
            "Microsoft YaHei UI",
            "Microsoft YaHei",
            "PingFang SC",
            "Noto Sans CJK SC",
            "SimHei",
            "Arial"
        }, 36);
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
        cardRt.sizeDelta = new Vector2(640f, 580f);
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
        tbRt.anchorMin = new Vector2(0.1f, 0.34f);
        tbRt.anchorMax = new Vector2(0.9f, 0.50f);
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

        uploadStatusTmp = CreateTmp(card.transform, "UploadStatus", 22f, new Color(0.5f, 0.95f, 0.7f), FontStyles.Normal);
        var usRt = uploadStatusTmp.rectTransform;
        usRt.anchorMin = new Vector2(0.1f, 0.26f);
        usRt.anchorMax = new Vector2(0.9f, 0.33f);
        usRt.offsetMin = usRt.offsetMax = Vector2.zero;
        uploadStatusTmp.alignment = TextAlignmentOptions.Center;
        uploadStatusTmp.text = "";

        uploadBtn = CreateLabeledButton(card.transform, "BtnUpload", out uploadLabel);
        PlaceButton(uploadBtn.GetComponent<RectTransform>(), 0.5f, 0.20f);
        uploadBtn.GetComponent<RectTransform>().sizeDelta = new Vector2(280f, 56f);
        uploadBtn.onClick.AddListener(OnUpload);

        // 黄底黑字 + 系统 UI.Text（不用 TMP），避免右侧缺字形/描边把字吃掉
        retryBtn = CreateLabeledButton(card.transform, "BtnRetry", out retryLabel);
        PlaceButton(retryBtn.GetComponent<RectTransform>(), 0.28f, 0.09f);
        retryBtn.onClick.AddListener(OnRetry);

        homeBtn = CreateLabeledButton(card.transform, "BtnHome", out homeLabel);
        PlaceButton(homeBtn.GetComponent<RectTransform>(), 0.72f, 0.09f);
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

    void OnUpload()
    {
        if (uploadedThisRun || pendingScore <= 0) return;

        int rank = EndlessLeaderboardService.Submit(pendingScore);
        uploadedThisRun = true;
        if (uploadBtn != null)
            uploadBtn.interactable = false;

        string fmt = LocStatus("Endless_GameOver_UploadOk", "已上传 · 第 {0} 名");
        if (uploadStatusTmp != null)
        {
            uploadStatusTmp.gameObject.SetActive(true);
            LocalizationManager.SafeSetText(uploadStatusTmp,
                string.Format(fmt, Mathf.Max(1, rank)),
                ResolveFont());
            uploadStatusTmp.color = new Color(0.45f, 1f, 0.7f);
        }

        // 可选远程；未配置 URL 时立刻回调成功
        StartCoroutine(EndlessLeaderboardService.UploadRemoteCoroutine(
            pendingScore,
            EndlessLeaderboardService.GetPlayerName(),
            (ok, msg) =>
            {
                if (uploadStatusTmp == null || !uploadedThisRun) return;
                if (!ok)
                {
                    LocalizationManager.SafeSetText(uploadStatusTmp,
                        LocStatus("Endless_GameOver_UploadRemoteFail", "已记入本地榜（云端暂不可用）"),
                        ResolveFont());
                    uploadStatusTmp.color = new Color(1f, 0.85f, 0.4f);
                }
            }));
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
