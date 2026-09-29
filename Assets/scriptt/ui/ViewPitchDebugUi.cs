// SPDX-License-Identifier: MIT
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

/// <summary>
/// 局内调试：显示并拖动当前视角俯仰（c1，0–80°）。
/// </summary>
public class ViewPitchDebugUi : MonoBehaviour
{
    public static ViewPitchDebugUi Instance { get; private set; }

    const int CanvasSort = 5305;
    static readonly Color Cyan = new Color(0f, 0.94f, 1f, 1f);
    static readonly Color Yellow = new Color(1f, 0.922f, 0.016f, 1f);
    static readonly Color PanelBg = new Color(0.05f, 0.07f, 0.12f, 0.92f);

    Canvas canvas;
    Text valueLabel;
    Slider slider;
    PlayerController cachedPlayer;
    bool dragging;
    static Sprite whiteSprite;
    static Font cachedOsFont;

    public static ViewPitchDebugUi Ensure()
    {
        if (Instance != null) return Instance;
        var go = new GameObject(nameof(ViewPitchDebugUi));
        DontDestroyOnLoad(go);
        Instance = go.AddComponent<ViewPitchDebugUi>();
        return Instance;
    }

    void Awake()
    {
        if (Instance != null && Instance != this)
        {
            Destroy(gameObject);
            return;
        }
        Instance = this;
        BuildIfNeeded();
    }

    void OnDestroy()
    {
        if (Instance == this) Instance = null;
    }

    void Update()
    {
        if (canvas == null) return;
        if (dragging) return;

        PlayerController player = ResolvePlayer();
        if (player == null)
        {
            SetLabel("俯仰  —");
            return;
        }

        float pitch = player.GetViewPitchDegrees();
        if (float.IsNaN(pitch))
        {
            SetLabel("俯仰  —");
            return;
        }

        SetLabel($"俯仰  {pitch:0.0}°");
        if (slider != null)
            slider.SetValueWithoutNotify(Mathf.Clamp(pitch, PlayerController.ViewPitchMin, PlayerController.ViewPitchMax));
    }

    PlayerController ResolvePlayer()
    {
        if (cachedPlayer != null) return cachedPlayer;
        cachedPlayer = FindObjectOfType<PlayerController>();
        return cachedPlayer;
    }

    void OnSliderChanged(float v)
    {
        PlayerController player = ResolvePlayer();
        if (player == null) return;
        player.DebugSetViewPitchDegrees(v);
        SetLabel($"俯仰  {v:0.0}°");
    }

    void SetLabel(string text)
    {
        if (valueLabel != null)
            valueLabel.text = text;
    }

    void BuildIfNeeded()
    {
        if (canvas != null) return;

        var root = new GameObject("ViewPitchDebugCanvasKeepAlive", typeof(RectTransform));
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
        panelRt.anchorMin = panelRt.anchorMax = new Vector2(1f, 1f);
        panelRt.pivot = new Vector2(1f, 1f);
        panelRt.anchoredPosition = new Vector2(-28f, -24f);
        panelRt.sizeDelta = new Vector2(280f, 92f);
        var outline = panel.gameObject.AddComponent<Outline>();
        outline.effectColor = new Color(0f, 0.9f, 1f, 0.45f);
        outline.effectDistance = new Vector2(1.5f, -1.5f);

        valueLabel = CreateLabel(panel.transform, "Value", 20, Cyan);
        var valueRt = valueLabel.rectTransform;
        valueRt.anchorMin = new Vector2(0f, 0.52f);
        valueRt.anchorMax = new Vector2(1f, 1f);
        valueRt.offsetMin = new Vector2(12f, 0f);
        valueRt.offsetMax = new Vector2(-12f, -6f);
        valueLabel.alignment = TextAnchor.MiddleLeft;
        valueLabel.fontStyle = FontStyle.Bold;
        valueLabel.text = "俯仰  —";

        var sliderGo = new GameObject("Slider", typeof(RectTransform), typeof(Slider));
        sliderGo.transform.SetParent(panel.transform, false);
        var sliderRt = sliderGo.GetComponent<RectTransform>();
        sliderRt.anchorMin = new Vector2(0f, 0.08f);
        sliderRt.anchorMax = new Vector2(1f, 0.52f);
        sliderRt.offsetMin = new Vector2(12f, 6f);
        sliderRt.offsetMax = new Vector2(-12f, -2f);

        Sprite white = WhiteSprite();

        var bgGo = new GameObject("Background", typeof(RectTransform), typeof(CanvasRenderer), typeof(Image));
        bgGo.transform.SetParent(sliderGo.transform, false);
        var bg = bgGo.GetComponent<Image>();
        bg.sprite = white;
        bg.color = new Color(0.12f, 0.16f, 0.22f, 0.95f);
        var bgRt = bg.rectTransform;
        bgRt.anchorMin = new Vector2(0f, 0.28f);
        bgRt.anchorMax = new Vector2(1f, 0.72f);
        bgRt.offsetMin = bgRt.offsetMax = Vector2.zero;

        var fillArea = new GameObject("Fill Area", typeof(RectTransform));
        fillArea.transform.SetParent(sliderGo.transform, false);
        var fillAreaRt = fillArea.GetComponent<RectTransform>();
        fillAreaRt.anchorMin = new Vector2(0f, 0.28f);
        fillAreaRt.anchorMax = new Vector2(1f, 0.72f);
        fillAreaRt.offsetMin = new Vector2(5f, 0f);
        fillAreaRt.offsetMax = new Vector2(-5f, 0f);

        var fillGo = new GameObject("Fill", typeof(RectTransform), typeof(CanvasRenderer), typeof(Image));
        fillGo.transform.SetParent(fillArea.transform, false);
        var fill = fillGo.GetComponent<Image>();
        fill.sprite = white;
        fill.color = Cyan;
        var fillRt = fill.rectTransform;
        fillRt.anchorMin = Vector2.zero;
        fillRt.anchorMax = Vector2.one;
        fillRt.offsetMin = fillRt.offsetMax = Vector2.zero;

        var handleArea = new GameObject("Handle Slide Area", typeof(RectTransform));
        handleArea.transform.SetParent(sliderGo.transform, false);
        var handleAreaRt = handleArea.GetComponent<RectTransform>();
        handleAreaRt.anchorMin = Vector2.zero;
        handleAreaRt.anchorMax = Vector2.one;
        handleAreaRt.offsetMin = new Vector2(8f, 0f);
        handleAreaRt.offsetMax = new Vector2(-8f, 0f);

        var handleGo = new GameObject("Handle", typeof(RectTransform), typeof(CanvasRenderer), typeof(Image));
        handleGo.transform.SetParent(handleArea.transform, false);
        var handle = handleGo.GetComponent<Image>();
        handle.sprite = white;
        handle.color = Yellow;
        var handleRt = handle.rectTransform;
        handleRt.sizeDelta = new Vector2(18f, 26f);

        slider = sliderGo.GetComponent<Slider>();
        slider.fillRect = fillRt;
        slider.handleRect = handleRt;
        slider.targetGraphic = handle;
        slider.direction = Slider.Direction.LeftToRight;
        slider.minValue = PlayerController.ViewPitchMin;
        slider.maxValue = PlayerController.ViewPitchMax;
        slider.wholeNumbers = false;
        slider.onValueChanged.AddListener(OnSliderChanged);

        var trigger = sliderGo.AddComponent<EventTrigger>();
        AddTrigger(trigger, EventTriggerType.BeginDrag, () => dragging = true);
        AddTrigger(trigger, EventTriggerType.EndDrag, () => dragging = false);
        AddTrigger(trigger, EventTriggerType.PointerDown, () => dragging = true);
        AddTrigger(trigger, EventTriggerType.PointerUp, () => dragging = false);
    }

    static void AddTrigger(EventTrigger trigger, EventTriggerType type, System.Action action)
    {
        var entry = new EventTrigger.Entry { eventID = type };
        entry.callback.AddListener(_ => action());
        trigger.triggers.Add(entry);
    }

    static Image CreateImage(Transform parent, string name, Color color)
    {
        var go = new GameObject(name, typeof(RectTransform), typeof(CanvasRenderer), typeof(Image));
        go.transform.SetParent(parent, false);
        var img = go.GetComponent<Image>();
        img.sprite = WhiteSprite();
        img.color = color;
        img.raycastTarget = true;
        return img;
    }

    static Text CreateLabel(Transform parent, string name, int size, Color color)
    {
        var go = new GameObject(name, typeof(RectTransform), typeof(Text));
        go.transform.SetParent(parent, false);
        var label = go.GetComponent<Text>();
        label.font = ResolveOsFont();
        label.fontSize = size;
        label.color = color;
        label.raycastTarget = false;
        label.horizontalOverflow = HorizontalWrapMode.Overflow;
        label.verticalOverflow = VerticalWrapMode.Overflow;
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

    static Sprite WhiteSprite()
    {
        if (whiteSprite != null) return whiteSprite;
        var tex = Texture2D.whiteTexture;
        whiteSprite = Sprite.Create(tex, new Rect(0f, 0f, tex.width, tex.height), new Vector2(0.5f, 0.5f), 100f);
        return whiteSprite;
    }
}
