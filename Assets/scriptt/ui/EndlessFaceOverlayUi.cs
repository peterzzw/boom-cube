using UnityEngine;
using UnityEngine.UI;

/// <summary>
/// 无限模式：点击切换方块表面贴图（数字 / 不可消除）。
/// 放在方案调试面板上方。用 UI.Text + 系统字体，避免 TMP Fallback NRE。
/// </summary>
public class EndlessFaceOverlayUi : MonoBehaviour
{
    public static EndlessFaceOverlayUi Instance { get; private set; }

    const int CanvasSort = 5211;
    const int UiVersion = 3;

    static readonly Color PanelBg = new Color(0.05f, 0.07f, 0.12f, 0.9f);
    static readonly Color Idle = new Color(0.16f, 0.2f, 0.28f, 1f);
    static readonly Color ActiveDigit = new Color(0.25f, 0.75f, 1f, 1f);
    static readonly Color ActiveAn = new Color(1f, 0.45f, 0.35f, 1f);
    static readonly Color Cyan = new Color(0f, 0.94f, 1f, 1f);

    Canvas canvas;
    int builtVersion;
    Text titleLabel;
    Text statusLabel;
    readonly Button[] buttons = new Button[2];
    readonly Image[] images = new Image[2];
    readonly Text[] labels = new Text[2];
    static Sprite whiteSprite;
    // OS font via LocalizationManager.GetCurrentOsFont


    static readonly string[] Titles = { "数字", "禁止符" };
    static readonly string[] Hints = { "表面 0–9", "禁止符贴图" };

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
    static void Bootstrap()
    {
        Ensure();
    }

    public static EndlessFaceOverlayUi Ensure()
    {
        if (Instance != null) return Instance;
        var go = new GameObject(nameof(EndlessFaceOverlayUi));
        DontDestroyOnLoad(go);
        Instance = go.AddComponent<EndlessFaceOverlayUi>();
        return Instance;
    }

    public static void Show()
    {
        if (!EndlessMode.ShowDebugUi)
        {
            Hide();
            return;
        }
        Ensure().ShowInternal();
    }

    public static void Hide()
    {
        if (Instance != null)
            Instance.SetVisible(false);
    }

    public static void Refresh()
    {
        if (Instance == null) return;
        if (Instance.canvas == null || !Instance.canvas.gameObject.activeInHierarchy) return;
        Instance.RefreshHighlight();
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

    void Update()
    {
        if (!EndlessMode.ShowDebugUi) return;
        if (!EndlessMode.Active) return;
        if (canvas == null || !canvas.gameObject.activeInHierarchy) return;

        if (Input.GetKeyDown(KeyCode.N))
            EndlessFaceOverlay.SetMode(EndlessFaceOverlayMode.Digit);
        else if (Input.GetKeyDown(KeyCode.B))
            EndlessFaceOverlay.SetMode(EndlessFaceOverlayMode.Indestructible);
    }

    void ShowInternal()
    {
        if (canvas != null && builtVersion != UiVersion)
        {
            Destroy(canvas.gameObject);
            canvas = null;
        }
        BuildIfNeeded();
        RefreshHighlight();
        SetVisible(true);
    }

    void SetVisible(bool on)
    {
        if (canvas != null)
            canvas.gameObject.SetActive(on);
    }

    void RefreshHighlight()
    {
        var cur = EndlessFaceOverlay.Mode;

        if (titleLabel != null)
            titleLabel.text = "表面贴图";

        if (statusLabel != null)
        {
            int idx = cur == EndlessFaceOverlayMode.Indestructible ? 1 : 0;
            statusLabel.text = "当前：" + Titles[idx] + " · " + Hints[idx] + "  (N/B)";
            statusLabel.color = Cyan;
        }

        for (int i = 0; i < 2; i++)
        {
            bool on = (i == 0 && cur == EndlessFaceOverlayMode.Digit)
                || (i == 1 && cur == EndlessFaceOverlayMode.Indestructible);
            if (images[i] != null)
                images[i].color = on ? (i == 0 ? ActiveDigit : ActiveAn) : Idle;
            if (labels[i] != null)
            {
                labels[i].text = Titles[i] + "\n" + Hints[i];
                labels[i].color = on ? Color.white : new Color(0.75f, 0.8f, 0.88f, 1f);
            }
        }
    }

    void BuildIfNeeded()
    {
        if (canvas != null) return;

        var root = new GameObject("EndlessFaceOverlayCanvas", typeof(RectTransform));
        root.transform.SetParent(transform, false);
        canvas = root.AddComponent<Canvas>();
        canvas.renderMode = RenderMode.ScreenSpaceOverlay;
        canvas.sortingOrder = CanvasSort;
        var scaler = root.AddComponent<CanvasScaler>();
        scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
        scaler.referenceResolution = new Vector2(1920f, 1080f);
        scaler.matchWidthOrHeight = 0.5f;
        root.AddComponent<GraphicRaycaster>();

        var panel = CreateImage(root.transform, "Panel", PanelBg);
        var panelRt = panel.rectTransform;
        panelRt.anchorMin = panelRt.anchorMax = new Vector2(0f, 0f);
        panelRt.pivot = new Vector2(0f, 0f);
        panelRt.anchoredPosition = new Vector2(28f, 240f);
        panelRt.sizeDelta = new Vector2(360f, 140f);
        var outline = panel.gameObject.AddComponent<Outline>();
        outline.effectColor = new Color(0.35f, 0.85f, 1f, 0.45f);
        outline.effectDistance = new Vector2(1.5f, -1.5f);

        titleLabel = CreateLabel(panel.transform, "Title", 18, Color.white, FontStyle.Bold);
        var titleRt = titleLabel.rectTransform;
        titleRt.anchorMin = new Vector2(0f, 0.72f);
        titleRt.anchorMax = new Vector2(1f, 1f);
        titleRt.offsetMin = new Vector2(12f, 0f);
        titleRt.offsetMax = new Vector2(-12f, -6f);
        titleLabel.alignment = TextAnchor.MiddleLeft;

        statusLabel = CreateLabel(panel.transform, "Status", 14, Cyan, FontStyle.Normal);
        var statusRt = statusLabel.rectTransform;
        statusRt.anchorMin = new Vector2(0f, 0.52f);
        statusRt.anchorMax = new Vector2(1f, 0.72f);
        statusRt.offsetMin = new Vector2(12f, 0f);
        statusRt.offsetMax = new Vector2(-12f, 0f);
        statusLabel.alignment = TextAnchor.MiddleLeft;

        for (int i = 0; i < 2; i++)
        {
            int modeIndex = i;
            float x0 = 0.04f + i * 0.48f;
            float x1 = x0 + 0.44f;

            var btnGo = new GameObject("Overlay" + i, typeof(RectTransform), typeof(Image), typeof(Button));
            btnGo.transform.SetParent(panel.transform, false);
            var btnRt = btnGo.GetComponent<RectTransform>();
            btnRt.anchorMin = new Vector2(x0, 0.08f);
            btnRt.anchorMax = new Vector2(x1, 0.48f);
            btnRt.offsetMin = btnRt.offsetMax = Vector2.zero;

            var img = btnGo.GetComponent<Image>();
            img.sprite = WhiteSprite();
            img.color = Idle;
            img.raycastTarget = true;
            images[i] = img;

            var btn = btnGo.GetComponent<Button>();
            btn.targetGraphic = img;
            int captured = modeIndex;
            btn.onClick.AddListener(() =>
            {
                EndlessFaceOverlay.SetMode(captured == 0
                    ? EndlessFaceOverlayMode.Digit
                    : EndlessFaceOverlayMode.Indestructible);
            });
            buttons[i] = btn;

            var label = CreateLabel(btnGo.transform, "Label", 14, Color.white, FontStyle.Normal);
            Stretch(label.rectTransform);
            label.alignment = TextAnchor.MiddleCenter;
            label.horizontalOverflow = HorizontalWrapMode.Wrap;
            label.verticalOverflow = VerticalWrapMode.Overflow;
            labels[i] = label;
        }

        builtVersion = UiVersion;
        SetVisible(false);
    }

    static Image CreateImage(Transform parent, string name, Color color)
    {
        var go = new GameObject(name, typeof(RectTransform), typeof(Image));
        go.transform.SetParent(parent, false);
        var img = go.GetComponent<Image>();
        img.sprite = WhiteSprite();
        img.color = color;
        img.raycastTarget = false;
        return img;
    }

    static Text CreateLabel(Transform parent, string name, int size, Color color, FontStyle style)
    {
        var go = new GameObject(name, typeof(RectTransform), typeof(Text));
        go.transform.SetParent(parent, false);
        var label = go.GetComponent<Text>();
        label.font = ResolveOsFont();
        label.fontSize = size;
        label.fontStyle = style;
        label.color = color;
        label.raycastTarget = false;
        label.horizontalOverflow = HorizontalWrapMode.Overflow;
        label.verticalOverflow = VerticalWrapMode.Overflow;
        label.text = "";
        return label;
    }

    static Font ResolveOsFont()
    {
        return LocalizationManager.GetCurrentOsFont(28);
    }

    static void Stretch(RectTransform rt)
    {
        rt.anchorMin = Vector2.zero;
        rt.anchorMax = Vector2.one;
        rt.offsetMin = rt.offsetMax = Vector2.zero;
    }

    static Sprite WhiteSprite()
    {
        if (whiteSprite != null) return whiteSprite;
        var tex = Texture2D.whiteTexture;
        whiteSprite = Sprite.Create(tex, new Rect(0, 0, tex.width, tex.height), new Vector2(0.5f, 0.5f), 100f);
        return whiteSprite;
    }
}
