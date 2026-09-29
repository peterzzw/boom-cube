// SPDX-License-Identifier: MIT
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

/// <summary>
/// 局内调试：拖动调节 Enter 按住加速下落速度。
/// </summary>
public class SoftDropDebugUi : MonoBehaviour
{
    public static SoftDropDebugUi Instance { get; private set; }

    const int CanvasSort = 5320;
    static readonly Color Cyan = new Color(0f, 0.94f, 1f, 1f);
    static readonly Color Yellow = new Color(1f, 0.922f, 0.016f, 1f);
    static readonly Color PanelBg = new Color(0.05f, 0.07f, 0.12f, 0.92f);

    Canvas canvas;
    Text valueLabel;
    Slider slider;
    bool dragging;
    static Sprite whiteSprite;
    static Font cachedOsFont;

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
    static void Bootstrap()
    {
        // 速度已定稿，不再弹出调试滑条
    }

    public static SoftDropDebugUi Ensure()
    {
        if (Instance != null) return Instance;
        var go = new GameObject(nameof(SoftDropDebugUi));
        DontDestroyOnLoad(go);
        Instance = go.AddComponent<SoftDropDebugUi>();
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

        bool show = StatusContant.FLAG == 1 && StatusContant.UPDATEFLAG == 1
            && !Level2KeysIntroUi.IsBlocking
            && !Level3RotateUnlock.IsBlocking
            && !InGameKeyBindPopupUi.IsOpen
            && !Level2ClearHintUi.IsVisible
            && !PauseMenuUi.IsOpen;
        if (canvas.gameObject.activeSelf != show)
            canvas.gameObject.SetActive(show);
        if (!show || dragging) return;

        float v = PlayerController.SoftDropSpeed;
        SetLabel($"Enter加速  {v:0.00}");
        if (slider != null)
            slider.SetValueWithoutNotify(v);
    }

    void OnSliderChanged(float v)
    {
        PlayerController.SoftDropSpeed = v;
        SetLabel($"Enter加速  {PlayerController.SoftDropSpeed:0.00}");
    }

    void SetLabel(string text)
    {
        if (valueLabel != null)
            valueLabel.text = text;
    }

    void BuildIfNeeded()
    {
        if (canvas != null) return;

        var root = new GameObject("SoftDropDebugCanvasKeepAlive", typeof(RectTransform));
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
        valueLabel.text = "Enter加速  —";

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
        slider.minValue = PlayerController.SoftDropMin;
        slider.maxValue = PlayerController.SoftDropMax;
        slider.wholeNumbers = false;
        slider.value = PlayerController.SoftDropSpeed;
        slider.onValueChanged.AddListener(OnSliderChanged);

        var trigger = sliderGo.AddComponent<EventTrigger>();
        AddTrigger(trigger, EventTriggerType.BeginDrag, () => dragging = true);
        AddTrigger(trigger, EventTriggerType.EndDrag, () => { dragging = false; PlayerPrefs.Save(); });
        AddTrigger(trigger, EventTriggerType.PointerDown, () => dragging = true);
        AddTrigger(trigger, EventTriggerType.PointerUp, () => { dragging = false; PlayerPrefs.Save(); });

        canvas.gameObject.SetActive(false);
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
