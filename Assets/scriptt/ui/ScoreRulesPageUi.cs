// SPDX-License-Identifier: MIT
// Copyright (c) 2026 boom-cube contributors
using DG.Tweening;
using TMPro;
using UnityEngine;
using UnityEngine.UI;
#if UNITY_EDITOR
using UnityEditor;
#endif

/// <summary>
/// 得分说明全页：版式同语言设置；正文用 UI.Text + 按语言系统字体，避免 TMP 图集缺字。
/// </summary>
public class ScoreRulesPageUi : MonoBehaviour
{
    public static ScoreRulesPageUi Instance { get; private set; }

    const int CanvasSort = 5700;
    const string OrbitronResource = "Fonts/Orbitron SDF";
    const string BodyFontResource = "Fonts/AlibabaPuHuiTi-3-55-Regular SDF";

    static readonly Color Ink = new Color(0.910f, 0.969f, 1f, 1f);
    static readonly Color Muted = new Color(0.420f, 0.518f, 0.600f, 1f);
    static readonly Color Cyan = new Color(0f, 0.941f, 1f, 1f);
    static readonly Color Yellow = new Color(1f, 0.922f, 0.016f, 1f);

    Canvas canvas;
    CanvasGroup group;
    Text titleText;
    Text bodyText;
    TextMeshProUGUI backLabelTmp;
    float ignoreInputUntil;

    // 正文 OS 字体缓存见 ResolveLocaleOsFont
    static TMP_FontAsset s_orbitron, s_body;

    public static bool IsVisible =>
        Instance != null && Instance.canvas != null && Instance.canvas.gameObject.activeInHierarchy;

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
    static void Boot() => Ensure();

    public static ScoreRulesPageUi Ensure()
    {
        if (Instance != null) return Instance;
        var go = new GameObject(nameof(ScoreRulesPageUi));
        DontDestroyOnLoad(go);
        Instance = go.AddComponent<ScoreRulesPageUi>();
        return Instance;
    }

    public static void Show() => Ensure().ShowInternal();

    public static void Hide()
    {
        if (Instance != null) Instance.SetVisible(false);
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
        LocalizationManager.OnLanguageChanged -= OnLangChanged;
    }

    void Update()
    {
        if (!IsVisible) return;
        if (Time.unscaledTime < ignoreInputUntil) return;
        if (Input.GetKeyDown(KeyCode.Escape))
        {
            UiButtonClickSfx.PlayClick();
            CloseToMain();
        }
    }

    void ShowInternal()
    {
        ignoreInputUntil = Time.unscaledTime + 0.25f;

        if (canvas != null)
        {
            Destroy(canvas.gameObject);
            canvas = null;
            titleText = null;
            bodyText = null;
            backLabelTmp = null;
            group = null;
        }

        Build();
        RefreshTexts();
        SetVisible(true);

        LocalizationManager.OnLanguageChanged -= OnLangChanged;
        LocalizationManager.OnLanguageChanged += OnLangChanged;

        if (group != null)
        {
            DOTween.Kill(group);
            group.alpha = 0f;
            group.DOFade(1f, 0.28f).SetUpdate(true);
        }

        Debug.Log("[ScoreRulesPageUi] body=" + (bodyText != null ? bodyText.text : "null")
            + " font=" + (bodyText != null && bodyText.font != null ? bodyText.font.name : "null"));
    }

    void OnLangChanged()
    {
        if (canvas == null || !canvas.gameObject.activeInHierarchy) return;
        RefreshTexts();
    }

    void RefreshTexts()
    {
        LocalizationManager.ReloadFallbackDictionaries();

        string title = Loc("ScoreRules_Title", "得分说明");
        string body = Loc("ScoreRules_Body",
            "- 单排消除：该排高度基数 x 10\n\n" +
            "- 多排消除：每排（高度基数 x 20）再相加\n\n" +
            "- 连消：第 1/2/3 次倍数为 1 / 2 / 4 ...\n\n" +
            "- 高度基数为消除所在层高（1-10），越高分越多\n\n" +
            "- 合并数字：合并当场不加分。吸入块有数字用数字、没有算 1；核心写下吸入面值之和。之后消除：基础分 x（面值合计 / 块数）\n\n" +
            "- 清场爆炸：过关后剩余块逐层爆炸仍加分。单块 = 层高基数 x 10（不乘面上数字）。最高到过关分 +200");
        string back = Loc("Button_Back", "返回");

        if (titleText != null)
        {
            titleText.font = ResolveLocaleOsFont();
            titleText.text = title;
        }
        if (bodyText != null)
        {
            bodyText.font = ResolveLocaleOsFont();
            bodyText.text = body;
        }
        if (backLabelTmp != null)
        {
            LocalizationManager.ApplyFont(backLabelTmp, ResolveBody());
            backLabelTmp.text = back;
            backLabelTmp.fontStyle = FontStyles.Bold;
        }
    }

    void Build()
    {
        var root = new GameObject("ScoreRulesCanvas", typeof(RectTransform));
        root.transform.SetParent(transform, false);
        canvas = root.AddComponent<Canvas>();
        canvas.renderMode = RenderMode.ScreenSpaceOverlay;
        canvas.sortingOrder = CanvasSort;
        var scaler = root.AddComponent<CanvasScaler>();
        scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
        scaler.referenceResolution = new Vector2(1920, 1080);
        scaler.matchWidthOrHeight = 0.5f;
        root.AddComponent<GraphicRaycaster>();
        group = root.AddComponent<CanvasGroup>();
        Stretch(root.GetComponent<RectTransform>());

        Stretch(Img(root.transform, "HtmlSolidBackdrop", Color.black).rectTransform);

        var worldGo = new GameObject("HtmlWorldLayer", typeof(RectTransform), typeof(CanvasRenderer), typeof(RawImage));
        worldGo.transform.SetParent(root.transform, false);
        Stretch(worldGo.GetComponent<RectTransform>());
        var worldRaw = worldGo.GetComponent<RawImage>();
        worldRaw.raycastTarget = false;
        worldRaw.color = Color.white;
        worldRaw.texture = HtmlStyleHomeMenu.BuildHtmlWorldTexture(640, 360);

        var page = new GameObject("Page", typeof(RectTransform));
        page.transform.SetParent(root.transform, false);
        var pageRt = page.GetComponent<RectTransform>();
        pageRt.anchorMin = pageRt.anchorMax = new Vector2(0.5f, 1f);
        pageRt.pivot = new Vector2(0.5f, 1f);
        pageRt.sizeDelta = new Vector2(720f, 980f);
        pageRt.anchoredPosition = new Vector2(0f, -24f);

        // 标题仍用 Orbitron（仅英文）——与排行榜同款 Tmp
        var boomCyan = Tmp(page.transform, "BoomCyan", 64f, Cyan, true);
        boomCyan.text = "BOOM";
        boomCyan.alignment = TextAlignmentOptions.Center;
        boomCyan.characterSpacing = 8f;
        Place(boomCyan.rectTransform, 0.5f, 1f, 0.5f, 1f, -130f, -8f, 280f, 70f);

        var boomYellow = Tmp(page.transform, "BoomYellow", 64f, Yellow, true);
        boomYellow.text = "CUBE";
        boomYellow.alignment = TextAlignmentOptions.Center;
        boomYellow.characterSpacing = 8f;
        Place(boomYellow.rectTransform, 0.5f, 1f, 0.5f, 1f, 130f, -8f, 280f, 70f);

        // 说明块下移，拉开与顶部距离
        const float contentTop = -200f;
        titleText = UiText(page.transform, "Sub", 22, Muted, TextAnchor.MiddleCenter);
        Place(titleText.rectTransform, 0.5f, 1f, 0.5f, 1f, 0f, contentTop, 700f, 28f);

        var board = new GameObject("Board", typeof(RectTransform));
        board.transform.SetParent(page.transform, false);
        const float boardH = 620f;
        Place(board.GetComponent<RectTransform>(), 0.5f, 1f, 0.5f, 1f, 0f, contentTop - 40f, 720f, boardH);

        Stretch(Img(board.transform, "BoardBg", new Color(0.02f, 0.03f, 0.05f, 0.82f)).rectTransform);
        Edge(board.transform, true);
        Edge(board.transform, false);
        Rail(board.transform, true);
        Rail(board.transform, false);

        // 正文：UI.Text + 动态中文字体（一定能出字）
        bodyText = UiText(board.transform, "Body", 24, Ink, TextAnchor.UpperLeft);
        bodyText.horizontalOverflow = HorizontalWrapMode.Wrap;
        bodyText.verticalOverflow = VerticalWrapMode.Overflow;
        bodyText.lineSpacing = 1.12f;
        Place(bodyText.rectTransform, 0.5f, 1f, 0.5f, 1f, 0f, -28f, 640f, 560f);
        bodyText.transform.SetAsLastSibling();

        var back = new GameObject("Back", typeof(RectTransform), typeof(CanvasRenderer), typeof(Image), typeof(Button));
        back.transform.SetParent(page.transform, false);
        Place(back.GetComponent<RectTransform>(), 0.5f, 1f, 0.5f, 1f, 0f, contentTop - 40f - boardH - 32f, 200f, 46f);
        var bImg = back.GetComponent<Image>();
        bImg.color = new Color(0f, 0.941f, 1f, 0.08f);
        var ol = back.AddComponent<Outline>();
        ol.effectColor = Cyan;
        ol.effectDistance = new Vector2(1.5f, -1.5f);
        var btn = back.GetComponent<Button>();
        btn.targetGraphic = bImg;
        btn.transition = Selectable.Transition.None;
        btn.onClick.AddListener(() =>
        {
            UiButtonClickSfx.PlayClick();
            CloseToMain();
        });
        // 返回：与排行榜完全同款
        backLabelTmp = Tmp(back.transform, "L", 22f, Cyan, false);
        Stretch(backLabelTmp.rectTransform);
        LocalizationManager.ApplyFont(backLabelTmp, ResolveBody());
        backLabelTmp.fontStyle = FontStyles.Bold;
        backLabelTmp.alignment = TextAlignmentOptions.Center;
        backLabelTmp.raycastTarget = false;
    }

    void CloseToMain()
    {
        SetVisible(false);
        HtmlStyleHomeMenu.Instance?.ShowAchRankSelect();
    }

    void SetVisible(bool on)
    {
        if (canvas != null)
            canvas.gameObject.SetActive(on);
        if (!on && group != null)
            DOTween.Kill(group);
    }

    /// <summary>与 EndlessLeaderboardPageUi.Tmp 相同：默认 Bold，orbitron 失败则回落到正文中文字体。</summary>
    static TextMeshProUGUI Tmp(Transform parent, string name, float size, Color c, bool orbitron)
    {
        var go = new GameObject(name, typeof(RectTransform), typeof(CanvasRenderer), typeof(TextMeshProUGUI));
        go.transform.SetParent(parent, false);
        var tmp = go.GetComponent<TextMeshProUGUI>();
        tmp.fontSize = size;
        tmp.color = c;
        tmp.fontStyle = FontStyles.Bold;
        tmp.raycastTarget = false;
        tmp.enableWordWrapping = false;
        tmp.overflowMode = TextOverflowModes.Overflow;
        tmp.richText = false;
        var font = orbitron ? ResolveOrbitron() : ResolveBody();
        if (font == null) font = ResolveBody();
        if (font == null) font = TMP_Settings.defaultFontAsset;
        if (font != null) tmp.font = font;
        return tmp;
    }

    static TMP_FontAsset ResolveOrbitron()
    {
        if (s_orbitron != null) return s_orbitron;
        s_orbitron = Resources.Load<TMP_FontAsset>(OrbitronResource);
#if UNITY_EDITOR
        if (s_orbitron == null)
            s_orbitron = AssetDatabase.LoadAssetAtPath<TMP_FontAsset>(
                "Assets/Fonts/N/Orbitron-VariableFont_wght SDF.asset");
#endif
        if (s_orbitron == null)
        {
            foreach (var a in Resources.FindObjectsOfTypeAll<TMP_FontAsset>())
            {
                if (a != null && a.name.IndexOf("Orbitron", System.StringComparison.OrdinalIgnoreCase) >= 0)
                {
                    s_orbitron = a;
                    break;
                }
            }
        }
        return s_orbitron;
    }

    static TMP_FontAsset ResolveBody()
    {
        return LocalizationManager.GetCurrentFont()
            ?? LocalizationManager.GetChineseUiFont()
            ?? TMP_Settings.defaultFontAsset;
    }

    static Font s_localeOsFont;
    static Language s_localeOsLang;

    static Text UiText(Transform parent, string name, int size, Color c, TextAnchor anchor)
    {
        var go = new GameObject(name, typeof(RectTransform), typeof(CanvasRenderer), typeof(Text));
        go.transform.SetParent(parent, false);
        var t = go.GetComponent<Text>();
        t.font = ResolveLocaleOsFont();
        t.fontSize = size;
        t.color = c;
        t.alignment = anchor;
        t.horizontalOverflow = HorizontalWrapMode.Overflow;
        t.verticalOverflow = VerticalWrapMode.Overflow;
        t.raycastTarget = false;
        t.supportRichText = false;
        return t;
    }

    /// <summary>正文 UI.Text：按当前语言选系统字体（日/韩/俄不能用纯中文字体）。</summary>
    static Font ResolveLocaleOsFont()
    {
        var lang = LocalizationManager.CurrentLanguage;
        if (s_localeOsFont != null && s_localeOsLang == lang)
            return s_localeOsFont;
        s_localeOsLang = lang;
        s_localeOsFont = LocalizationManager.GetOsFontForLanguage(lang, 32);
        return s_localeOsFont;
    }

    static Image Img(Transform parent, string name, Color c)
    {
        var go = new GameObject(name, typeof(RectTransform), typeof(CanvasRenderer), typeof(Image));
        go.transform.SetParent(parent, false);
        var img = go.GetComponent<Image>();
        img.color = c;
        img.raycastTarget = false;
        return img;
    }

    static void Edge(Transform parent, bool top)
    {
        var e = Img(parent, top ? "EdgeT" : "EdgeB", new Color(0f, 0.941f, 1f, 0.55f));
        var rt = e.rectTransform;
        rt.anchorMin = top ? new Vector2(0f, 1f) : new Vector2(0f, 0f);
        rt.anchorMax = top ? new Vector2(1f, 1f) : new Vector2(1f, 0f);
        rt.pivot = top ? new Vector2(0.5f, 1f) : new Vector2(0.5f, 0f);
        rt.sizeDelta = new Vector2(0f, 2f);
        rt.anchoredPosition = Vector2.zero;
    }

    static void Rail(Transform parent, bool left)
    {
        var e = Img(parent, left ? "RailL" : "RailR", new Color(0f, 0.941f, 1f, 0.3f));
        var rt = e.rectTransform;
        rt.anchorMin = left ? new Vector2(0f, 0f) : new Vector2(1f, 0f);
        rt.anchorMax = left ? new Vector2(0f, 1f) : new Vector2(1f, 1f);
        rt.pivot = left ? new Vector2(0f, 0.5f) : new Vector2(1f, 0.5f);
        rt.sizeDelta = new Vector2(1f, 0f);
        rt.anchoredPosition = Vector2.zero;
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
