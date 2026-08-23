// SPDX-License-Identifier: MIT
// Copyright (c) 2026 boom-cube contributors
using UnityEngine;
using UnityEngine.UI;

/// <summary>
/// 无限模式调试：一键切换下落方案 1–4（同步速度档、外观、BGM）。
/// 键盘：数字键 1 / 2 / 3 / 4。
/// 用 UI.Text + 系统字体，避免 TMP Fallback NRE。
/// </summary>
public class EndlessSchemeDebugUi : MonoBehaviour
{
    public static EndlessSchemeDebugUi Instance { get; private set; }

    const int CanvasSort = 5210;
    const int UiVersion = 5;
    const int SchemeCount = 4;

    static readonly Color PanelBg = new Color(0.05f, 0.07f, 0.12f, 0.92f);
    static readonly Color Idle = new Color(0.16f, 0.2f, 0.28f, 1f);
    static readonly Color[] ActiveColors =
    {
        new Color(0.2f, 0.55f, 0.95f, 1f),
        new Color(1f, 0.35f, 0.65f, 1f),
        new Color(0.2f, 0.85f, 0.55f, 1f),
        new Color(1f, 0.72f, 0.2f, 1f),
    };
    static readonly Color Cyan = new Color(0f, 0.94f, 1f, 1f);

    Canvas canvas;
    int builtVersion;
    Text titleLabel;
    Text statusLabel;
    readonly Button[] schemeButtons = new Button[SchemeCount];
    readonly Image[] schemeImages = new Image[SchemeCount];
    readonly Text[] schemeLabels = new Text[SchemeCount];
    static Sprite whiteSprite;
    static Font cachedOsFont;

    static readonly string[] SchemeTitles = { "方案1", "方案2", "方案3", "方案4" };
    static readonly string[] SchemeHints =
    {
        "经典 档2",
        "经典 档4",
        "连续 档4",
        "经典 档3"
    };

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
    static void Bootstrap()
    {
        Ensure();
    }

    public static EndlessSchemeDebugUi Ensure()
    {
        if (Instance != null) return Instance;
        var go = new GameObject(nameof(EndlessSchemeDebugUi));
        DontDestroyOnLoad(go);
        Instance = go.AddComponent<EndlessSchemeDebugUi>();
        return Instance;
    }

    public static void Show()
    {
        // 调试面板总闸：EndlessMode.ShowDebugUi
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

        if (Input.GetKeyDown(KeyCode.Alpha1) || Input.GetKeyDown(KeyCode.Keypad1))
            SwitchTo(1);
        else if (Input.GetKeyDown(KeyCode.Alpha2) || Input.GetKeyDown(KeyCode.Keypad2))
            SwitchTo(2);
        else if (Input.GetKeyDown(KeyCode.Alpha3) || Input.GetKeyDown(KeyCode.Keypad3))
            SwitchTo(3);
        else if (Input.GetKeyDown(KeyCode.Alpha4) || Input.GetKeyDown(KeyCode.Keypad4))
            SwitchTo(4);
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

    void SwitchTo(int scheme)
    {
        if (!EndlessMode.Active) return;
        if (scheme < 1 || scheme > SchemeCount) return;
        // 切到已激活方案时也强制再跑「恢复+新增」（避免场上已有块却未补抽）
        EndlessMode.ApplyFallScheme(scheme);
        EndlessFallSpeedHud.RefreshAfterSchemeChange();
        RefreshHighlight();
        Debug.Log("[EndlessSchemeDebugUi] 切换方案 → " + scheme);
    }

    void RefreshHighlight()
    {
        int cur = EndlessMode.FallScheme;

        if (titleLabel != null)
            titleLabel.text = "方案调试";

        if (statusLabel != null)
        {
            int idx = Mathf.Clamp(cur, 1, SchemeCount) - 1;
            statusLabel.text = "当前：" + SchemeTitles[idx] + " · " + SchemeHints[idx] + "  (键1-4)";
            statusLabel.color = Cyan;
        }

        for (int i = 0; i < SchemeCount; i++)
        {
            int scheme = i + 1;
            bool on = cur == scheme;
            if (schemeImages[i] != null)
                schemeImages[i].color = on ? ActiveColors[i] : Idle;
            if (schemeLabels[i] != null)
            {
                schemeLabels[i].text = SchemeTitles[i] + "\n" + SchemeHints[i];
                schemeLabels[i].color = on ? Color.white : new Color(0.85f, 0.88f, 0.92f, 1f);
            }
        }
    }

    void BuildIfNeeded()
    {
        if (canvas != null) return;

        var root = new GameObject("EndlessSchemeDebugCanvas", typeof(RectTransform));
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
        panelRt.anchoredPosition = new Vector2(28f, 24f);
        panelRt.sizeDelta = new Vector2(520f, 200f);
        var outline = panel.gameObject.AddComponent<Outline>();
        outline.effectColor = new Color(1f, 0.45f, 0.75f, 0.45f);
        outline.effectDistance = new Vector2(1.5f, -1.5f);

        titleLabel = CreateLabel(panel.transform, "Title", 20, Color.white, FontStyle.Bold);
        var titleRt = titleLabel.rectTransform;
        titleRt.anchorMin = new Vector2(0f, 0.82f);
        titleRt.anchorMax = new Vector2(1f, 1f);
        titleRt.offsetMin = new Vector2(14f, 0f);
        titleRt.offsetMax = new Vector2(-14f, -8f);
        titleLabel.alignment = TextAnchor.MiddleLeft;

        statusLabel = CreateLabel(panel.transform, "Status", 15, Cyan, FontStyle.Normal);
        var statusRt = statusLabel.rectTransform;
        statusRt.anchorMin = new Vector2(0f, 0.64f);
        statusRt.anchorMax = new Vector2(1f, 0.82f);
        statusRt.offsetMin = new Vector2(14f, 0f);
        statusRt.offsetMax = new Vector2(-14f, 0f);
        statusLabel.alignment = TextAnchor.MiddleLeft;

        for (int i = 0; i < SchemeCount; i++)
        {
            int scheme = i + 1;
            float gap = 0.015f;
            float slot = (1f - gap * (SchemeCount + 1)) / SchemeCount;
            float x0 = gap + i * (slot + gap);
            float x1 = x0 + slot;

            var btnGo = new GameObject("Scheme" + scheme, typeof(RectTransform), typeof(Image), typeof(Button));
            btnGo.transform.SetParent(panel.transform, false);
            var btnRt = btnGo.GetComponent<RectTransform>();
            btnRt.anchorMin = new Vector2(x0, 0.08f);
            btnRt.anchorMax = new Vector2(x1, 0.58f);
            btnRt.offsetMin = btnRt.offsetMax = Vector2.zero;

            var img = btnGo.GetComponent<Image>();
            img.sprite = WhiteSprite();
            img.color = Idle;
            img.raycastTarget = true;
            schemeImages[i] = img;

            var btn = btnGo.GetComponent<Button>();
            btn.targetGraphic = img;
            int captured = scheme;
            btn.onClick.AddListener(() => SwitchTo(captured));
            schemeButtons[i] = btn;

            var label = CreateLabel(btnGo.transform, "Label", 15, Color.white, FontStyle.Normal);
            Stretch(label.rectTransform);
            label.alignment = TextAnchor.MiddleCenter;
            label.horizontalOverflow = HorizontalWrapMode.Wrap;
            label.verticalOverflow = VerticalWrapMode.Overflow;
            schemeLabels[i] = label;
        }

        builtVersion = UiVersion;
        RefreshHighlight();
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
        if (cachedOsFont != null) return cachedOsFont;
        cachedOsFont = Font.CreateDynamicFontFromOSFont(new[]
        {
            "Microsoft YaHei UI",
            "Microsoft YaHei",
            "PingFang SC",
            "Noto Sans CJK SC",
            "Arial"
        }, 28);
        return cachedOsFont;
    }

    static void Stretch(RectTransform rt)
    {
        rt.anchorMin = Vector2.zero;
        rt.anchorMax = Vector2.one;
        rt.offsetMin = new Vector2(4f, 4f);
        rt.offsetMax = new Vector2(-4f, -4f);
    }

    static Sprite WhiteSprite()
    {
        if (whiteSprite != null) return whiteSprite;
        var tex = Texture2D.whiteTexture;
        whiteSprite = Sprite.Create(tex, new Rect(0, 0, tex.width, tex.height), new Vector2(0.5f, 0.5f), 100f);
        return whiteSprite;
    }
}
