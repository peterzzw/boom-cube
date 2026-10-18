// SPDX-License-Identifier: MIT
using DG.Tweening;
using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

/// <summary>
/// 主菜单设置入口：语言设置 / 按键设置 / 高光录制。
/// </summary>
public class SettingsHubPageUi : MonoBehaviour
{
    public static SettingsHubPageUi Instance { get; private set; }

    const int CanvasSort = 5690;
    const string OrbitronResource = "Fonts/Orbitron SDF";

    static readonly Color Ink = new Color(0.910f, 0.969f, 1f, 1f);
    static readonly Color Muted = new Color(0.420f, 0.518f, 0.600f, 1f);
    static readonly Color Cyan = new Color(0f, 0.941f, 1f, 1f);
    static readonly Color Yellow = new Color(1f, 0.922f, 0.016f, 1f);
    static readonly Color Line = new Color(0f, 0.941f, 1f, 0.22f);

    Canvas canvas;
    CanvasGroup group;
    TextMeshProUGUI subTmp;
    TextMeshProUGUI backLabelTmp;
    TextMeshProUGUI langLabelTmp;
    TextMeshProUGUI keyLabelTmp;
    TextMeshProUGUI highlightLabelTmp;

    public static SettingsHubPageUi Ensure()
    {
        if (Instance != null) return Instance;
        var go = new GameObject(nameof(SettingsHubPageUi));
        DontDestroyOnLoad(go);
        Instance = go.AddComponent<SettingsHubPageUi>();
        return Instance;
    }

    public static void Show() => Ensure().ShowInternal();
    public static void Hide() { if (Instance != null) Instance.SetVisible(false); }

    void Awake()
    {
        if (Instance != null && Instance != this) { Destroy(gameObject); return; }
        Instance = this;
    }

    void OnDestroy()
    {
        if (Instance == this) Instance = null;
        LocalizationManager.OnLanguageChanged -= OnLangChanged;
    }

    void ShowInternal()
    {
        if (canvas != null)
        {
            Destroy(canvas.gameObject);
            canvas = null;
            subTmp = null;
            backLabelTmp = null;
            langLabelTmp = null;
            keyLabelTmp = null;
            highlightLabelTmp = null;
            group = null;
        }

        Build();
        RefreshLabels();
        SetVisible(true);

        LocalizationManager.OnLanguageChanged -= OnLangChanged;
        LocalizationManager.OnLanguageChanged += OnLangChanged;

        if (group != null)
        {
            DOTween.Kill(group);
            group.alpha = 0f;
            group.DOFade(1f, 0.28f).SetUpdate(true);
        }
    }

    void OnLangChanged()
    {
        if (canvas == null || !canvas.gameObject.activeInHierarchy) return;
        RefreshLabels();
    }

    void RefreshLabels()
    {
        var font = LocalizationManager.GetCurrentFont();
        if (subTmp != null)
        {
            LocalizationManager.ApplyFont(subTmp, font);
            subTmp.text = Loc("Button_Settings", "设置");
        }
        if (langLabelTmp != null)
        {
            LocalizationManager.ApplyFont(langLabelTmp, font);
            langLabelTmp.text = Loc("Button_LanguageSettings", "语言设置");
        }
        if (keyLabelTmp != null)
        {
            LocalizationManager.ApplyFont(keyLabelTmp, font);
            keyLabelTmp.text = Loc("Button_KeySettings", "按键说明");
        }
        if (highlightLabelTmp != null)
        {
            LocalizationManager.ApplyFont(highlightLabelTmp, font);
            string state = HighlightRecorder.RecordingEnabled
                ? Loc("Settings_On", "开")
                : Loc("Settings_Off", "关");
            highlightLabelTmp.text = Loc("Settings_Highlight", "高光录制") + "    " + state;
        }
        if (backLabelTmp != null)
        {
            LocalizationManager.ApplyFont(backLabelTmp, font);
            backLabelTmp.text = Loc("Button_Back", "返回");
        }
    }

    void Build()
    {
        var root = new GameObject("SettingsHubCanvas", typeof(RectTransform));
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
        pageRt.sizeDelta = new Vector2(720f, 820f);
        pageRt.anchoredPosition = new Vector2(0f, -24f);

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

        subTmp = Tmp(page.transform, "Sub", 18f, Muted, false);
        subTmp.alignment = TextAlignmentOptions.Center;
        Place(subTmp.rectTransform, 0.5f, 1f, 0.5f, 1f, 0f, -88f, 700f, 24f);

        var board = new GameObject("Board", typeof(RectTransform));
        board.transform.SetParent(page.transform, false);
        Place(board.GetComponent<RectTransform>(), 0.5f, 1f, 0.5f, 1f, 0f, -128f, 720f, 372f);
        Stretch(Img(board.transform, "BoardBg", new Color(0.02f, 0.03f, 0.05f, 0.82f)).rectTransform);
        Edge(board.transform, true);
        Edge(board.transform, false);
        Rail(board.transform, true);
        Rail(board.transform, false);

        langLabelTmp = CreateHubButton(board.transform, "LangBtn", -48f, () =>
        {
            UiButtonClickSfx.PlayClick();
            Hide();
            LanguageSettingsPageUi.Show();
        });

        keyLabelTmp = CreateHubButton(board.transform, "KeyBtn", -140f, () =>
        {
            UiButtonClickSfx.PlayClick();
            Hide();
            KeyBindSettingsPageUi.Show();
        });

        highlightLabelTmp = CreateHubButton(board.transform, "HighlightBtn", -232f, () =>
        {
            UiButtonClickSfx.PlayClick();
            HighlightRecorder.RecordingEnabled = !HighlightRecorder.RecordingEnabled;
            RefreshLabels();
        });

        var back = new GameObject("Back", typeof(RectTransform), typeof(CanvasRenderer), typeof(Image), typeof(Button));
        back.transform.SetParent(page.transform, false);
        Place(back.GetComponent<RectTransform>(), 0.5f, 1f, 0.5f, 1f, 0f, -560f, 200f, 46f);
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
            SetVisible(false);
            HtmlStyleHomeMenu.Instance?.ShowMainMenuButtons();
        });
        backLabelTmp = Tmp(back.transform, "L", 22f, Cyan, false);
        Stretch(backLabelTmp.rectTransform);
        backLabelTmp.fontStyle = FontStyles.Bold;
        backLabelTmp.alignment = TextAlignmentOptions.Center;
        backLabelTmp.raycastTarget = false;
    }

    TextMeshProUGUI CreateHubButton(Transform board, string name, float yFromTop, UnityEngine.Events.UnityAction onClick)
    {
        var go = new GameObject(name, typeof(RectTransform), typeof(CanvasRenderer), typeof(Image), typeof(Button), typeof(Outline));
        go.transform.SetParent(board, false);
        Place(go.GetComponent<RectTransform>(), 0.5f, 1f, 0.5f, 1f, 0f, yFromTop, 640f, 72f);

        var bg = go.GetComponent<Image>();
        bg.color = new Color(1f, 1f, 1f, 0.03f);
        bg.raycastTarget = true;

        var outline = go.GetComponent<Outline>();
        outline.effectColor = Cyan;
        outline.effectDistance = new Vector2(1.2f, -1.2f);

        var label = Tmp(go.transform, "Label", 28f, Ink, false);
        label.alignment = TextAlignmentOptions.Center;
        Stretch(label.rectTransform);

        var btn = go.GetComponent<Button>();
        btn.targetGraphic = bg;
        btn.transition = Selectable.Transition.None;
        btn.onClick.AddListener(onClick);
        return label;
    }

    void SetVisible(bool on)
    {
        if (canvas != null) canvas.gameObject.SetActive(on);
        if (on && EventSystem.current != null)
            EventSystem.current.SetSelectedGameObject(null);
        if (!on)
            LocalizationManager.OnLanguageChanged -= OnLangChanged;
    }

    static void Edge(Transform parent, bool top)
    {
        var e = Img(parent, top ? "TopEdge" : "BotEdge", Line);
        var rt = e.rectTransform;
        rt.anchorMin = top ? new Vector2(0f, 1f) : new Vector2(0f, 0f);
        rt.anchorMax = top ? new Vector2(1f, 1f) : new Vector2(1f, 0f);
        rt.pivot = top ? new Vector2(0.5f, 1f) : new Vector2(0.5f, 0f);
        rt.sizeDelta = new Vector2(0f, 1f);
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

    static Image Img(Transform parent, string name, Color c)
    {
        var go = new GameObject(name, typeof(RectTransform), typeof(CanvasRenderer), typeof(Image));
        go.transform.SetParent(parent, false);
        var img = go.GetComponent<Image>();
        img.color = c;
        img.raycastTarget = false;
        return img;
    }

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

    static TMP_FontAsset s_orbitron;

    static TMP_FontAsset ResolveOrbitron()
    {
        if (s_orbitron != null) return s_orbitron;
        s_orbitron = Resources.Load<TMP_FontAsset>(OrbitronResource);
#if UNITY_EDITOR
        if (s_orbitron == null)
            s_orbitron = UnityEditor.AssetDatabase.LoadAssetAtPath<TMP_FontAsset>(
                "Assets/Fonts/N/Orbitron-VariableFont_wght SDF.asset");
#endif
        if (s_orbitron == null)
        {
            foreach (var a in Resources.FindObjectsOfTypeAll<TMP_FontAsset>())
            {
                if (a != null && a.name.IndexOf("Orbitron", System.StringComparison.OrdinalIgnoreCase) >= 0)
                { s_orbitron = a; break; }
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

    static string Loc(string key, string fallback)
    {
        string t = LocalizationManager.GetText(key);
        return string.IsNullOrEmpty(t) || t == key ? fallback : t;
    }
}
