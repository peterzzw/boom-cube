// SPDX-License-Identifier: MIT
// Copyright (c) 2026 boom-cube contributors
using UnityEngine;
using UnityEngine.UI;

/// <summary>
/// 无限模式局内右上角：下落方式 / 速度档（下落+歌曲同步） / 掉落高度。
/// 用 UI.Text + 系统字体，避免 TMP Fallback NRE。
/// </summary>
public class EndlessFallSpeedHud : MonoBehaviour
{
    public static EndlessFallSpeedHud Instance { get; private set; }

    const int CanvasSort = 5200;
    const int HudVersion = 8;
    static readonly Color Cyan = new Color(0f, 0.94f, 1f, 1f);
    static readonly Color Yellow = new Color(1f, 0.922f, 0.016f, 1f);
    static readonly Color PanelBg = new Color(0.05f, 0.07f, 0.12f, 0.88f);

    Canvas canvas;
    int builtVersion;
    Toggle classicToggle;
    Text modeLabel;
    Text modeState;
    Slider tierSlider;
    Slider heightSlider;
    Text tierValue;
    Text heightValue;
    Text tierLabel;
    Text heightLabel;
    static Sprite whiteSprite;
    static Font cachedOsFont;

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
    static void Bootstrap()
    {
        Ensure();
    }

    public static EndlessFallSpeedHud Ensure()
    {
        if (Instance != null) return Instance;
        var go = new GameObject(nameof(EndlessFallSpeedHud));
        DontDestroyOnLoad(go);
        Instance = go.AddComponent<EndlessFallSpeedHud>();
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

    /// <summary>崩塌切方案后刷新右上角滑杆显示。</summary>
    public static void RefreshAfterSchemeChange()
    {
        if (Instance == null) return;
        if (Instance.canvas == null || !Instance.canvas.gameObject.activeInHierarchy) return;
        Instance.SyncFromPrefs();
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

    void ShowInternal()
    {
        if (canvas != null && builtVersion != HudVersion)
        {
            Destroy(canvas.gameObject);
            canvas = null;
            classicToggle = null;
            tierSlider = null;
            heightSlider = null;
        }
        BuildIfNeeded();
        SyncFromPrefs();
        SetVisible(true);
    }

    void SetVisible(bool on)
    {
        if (canvas != null)
            canvas.gameObject.SetActive(on);
    }

    void SyncFromPrefs()
    {
        bool classic = EndlessMode.UseClassicFall;
        if (classicToggle != null)
            classicToggle.SetIsOnWithoutNotify(classic);
        if (tierSlider != null)
            tierSlider.SetValueWithoutNotify(EndlessMode.FallSpeedTier);
        if (heightSlider != null)
            heightSlider.SetValueWithoutNotify(EndlessMode.SpawnHeight);

        RefreshMode(classic);
        RefreshTier(EndlessMode.FallSpeedTier);
        RefreshHeight(EndlessMode.SpawnHeight);
        EndlessMode.ApplyFallModeToStatus();
    }

    void RefreshMode(bool classic)
    {
        if (modeLabel != null)
            modeLabel.text = Loc("Endless_Lobby_FallMode", "下落方式");
        if (modeState != null)
        {
            modeState.text = classic
                ? Loc("Endless_Lobby_FallModeClassic", "经典")
                : Loc("Endless_Lobby_FallModeSoft", "连续");
            modeState.color = classic ? Yellow : Cyan;
        }
    }

    void RefreshTier(int tier)
    {
        if (tierLabel != null)
            tierLabel.text = Loc("Endless_Lobby_FallSpeed", "速度档");
        if (tierValue == null) return;

        tierValue.text = EndlessMode.UseClassicFall
            ? $"{tier}/{EndlessMode.FallSpeedTierCount} · {EndlessMode.ClassicFallIntervalFrames}f"
            : $"{tier}/{EndlessMode.FallSpeedTierCount} · {EndlessMode.FallSpeed:0.00}";
    }

    void RefreshHeight(float v)
    {
        if (heightValue != null)
            heightValue.text = Mathf.RoundToInt(v).ToString();
        if (heightLabel != null)
            heightLabel.text = Loc("Endless_Lobby_SpawnHeight", "掉落高度");
    }

    void OnClassicToggle(bool on)
    {
        EndlessMode.UseClassicFall = on;
        RefreshMode(on);
        RefreshTier(EndlessMode.FallSpeedTier);
    }

    void OnTierChanged(float v)
    {
        EndlessMode.FallSpeedTier = Mathf.RoundToInt(v);
        if (tierSlider != null)
            tierSlider.SetValueWithoutNotify(EndlessMode.FallSpeedTier);
        RefreshTier(EndlessMode.FallSpeedTier);
    }

    void OnHeightChanged(float v)
    {
        EndlessMode.SpawnHeight = v;
        RefreshHeight(EndlessMode.SpawnHeight);
    }

    void BuildIfNeeded()
    {
        if (canvas != null) return;

        var root = new GameObject("EndlessFallSpeedCanvas", typeof(RectTransform));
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
        panelRt.sizeDelta = new Vector2(300f, 220f);
        var outline = panel.gameObject.AddComponent<Outline>();
        outline.effectColor = new Color(0f, 0.9f, 1f, 0.45f);
        outline.effectDistance = new Vector2(1.5f, -1.5f);

        BuildModeRow(panel.transform, 0.70f, 1f);

        BuildSliderRow(panel.transform, "TierRow", 0.36f, 0.66f,
            out tierLabel, out tierValue, out tierSlider,
            1f, EndlessMode.FallSpeedTierCount, true, OnTierChanged);

        BuildSliderRow(panel.transform, "HeightRow", 0.02f, 0.32f,
            out heightLabel, out heightValue, out heightSlider,
            EndlessMode.SpawnHeightMin, EndlessMode.SpawnHeightMax, true, OnHeightChanged);

        builtVersion = HudVersion;
        SetVisible(false);
    }

    void BuildModeRow(Transform parent, float anchorMinY, float anchorMaxY)
    {
        var row = new GameObject("ModeRow", typeof(RectTransform));
        row.transform.SetParent(parent, false);
        var rowRt = row.GetComponent<RectTransform>();
        rowRt.anchorMin = new Vector2(0f, anchorMinY);
        rowRt.anchorMax = new Vector2(1f, anchorMaxY);
        rowRt.offsetMin = new Vector2(8f, 4f);
        rowRt.offsetMax = new Vector2(-8f, -4f);

        modeLabel = CreateLabel(row.transform, "Label", 18, Color.white);
        var labelRt = modeLabel.rectTransform;
        labelRt.anchorMin = new Vector2(0f, 0.15f);
        labelRt.anchorMax = new Vector2(0.42f, 0.85f);
        labelRt.offsetMin = labelRt.offsetMax = Vector2.zero;
        modeLabel.alignment = TextAnchor.MiddleLeft;

        modeState = CreateLabel(row.transform, "State", 18, Cyan);
        var stateRt = modeState.rectTransform;
        stateRt.anchorMin = new Vector2(0.42f, 0.15f);
        stateRt.anchorMax = new Vector2(0.72f, 0.85f);
        stateRt.offsetMin = stateRt.offsetMax = Vector2.zero;
        modeState.alignment = TextAnchor.MiddleCenter;

        var toggleGo = new GameObject("Toggle", typeof(RectTransform), typeof(Toggle));
        toggleGo.transform.SetParent(row.transform, false);
        var toggleRt = toggleGo.GetComponent<RectTransform>();
        toggleRt.anchorMin = new Vector2(0.76f, 0.2f);
        toggleRt.anchorMax = new Vector2(0.98f, 0.8f);
        toggleRt.offsetMin = toggleRt.offsetMax = Vector2.zero;

        var bg = CreateImage(toggleGo.transform, "Background", new Color(0.15f, 0.2f, 0.28f, 1f));
        Stretch(bg.rectTransform);

        var checkGo = new GameObject("Checkmark", typeof(RectTransform), typeof(CanvasRenderer), typeof(Image));
        checkGo.transform.SetParent(toggleGo.transform, false);
        var check = checkGo.GetComponent<Image>();
        check.sprite = WhiteSprite();
        check.color = Yellow;
        check.raycastTarget = false;
        var checkRt = check.rectTransform;
        checkRt.anchorMin = new Vector2(0.18f, 0.18f);
        checkRt.anchorMax = new Vector2(0.82f, 0.82f);
        checkRt.offsetMin = checkRt.offsetMax = Vector2.zero;

        classicToggle = toggleGo.GetComponent<Toggle>();
        classicToggle.targetGraphic = bg;
        classicToggle.graphic = check;
        classicToggle.isOn = false;
        classicToggle.onValueChanged.AddListener(OnClassicToggle);
    }

    void BuildSliderRow(
        Transform parent,
        string name,
        float anchorMinY,
        float anchorMaxY,
        out Text label,
        out Text value,
        out Slider slider,
        float min,
        float max,
        bool wholeNumbers,
        UnityEngine.Events.UnityAction<float> onChanged)
    {
        var row = new GameObject(name, typeof(RectTransform));
        row.transform.SetParent(parent, false);
        var rowRt = row.GetComponent<RectTransform>();
        rowRt.anchorMin = new Vector2(0f, anchorMinY);
        rowRt.anchorMax = new Vector2(1f, anchorMaxY);
        rowRt.offsetMin = new Vector2(8f, 2f);
        rowRt.offsetMax = new Vector2(-8f, -2f);

        label = CreateLabel(row.transform, "Label", 17, Color.white);
        var labelRt = label.rectTransform;
        labelRt.anchorMin = new Vector2(0f, 0.55f);
        labelRt.anchorMax = new Vector2(0.55f, 1f);
        labelRt.offsetMin = labelRt.offsetMax = Vector2.zero;
        label.alignment = TextAnchor.MiddleLeft;

        value = CreateLabel(row.transform, "Value", 17, Cyan);
        UiNumberFont.Apply(value);
        var valueRt = value.rectTransform;
        valueRt.anchorMin = new Vector2(0.55f, 0.55f);
        valueRt.anchorMax = new Vector2(1f, 1f);
        valueRt.offsetMin = valueRt.offsetMax = Vector2.zero;
        value.alignment = TextAnchor.MiddleRight;

        var sliderGo = new GameObject("Slider", typeof(RectTransform), typeof(Slider));
        sliderGo.transform.SetParent(row.transform, false);
        var sliderRt = sliderGo.GetComponent<RectTransform>();
        sliderRt.anchorMin = new Vector2(0f, 0.05f);
        sliderRt.anchorMax = new Vector2(1f, 0.5f);
        sliderRt.offsetMin = sliderRt.offsetMax = Vector2.zero;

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
        slider.minValue = min;
        slider.maxValue = max;
        slider.wholeNumbers = wholeNumbers;
        slider.onValueChanged.AddListener(onChanged);
    }

    static string Loc(string key, string fallback)
    {
        string t = LocalizationManager.GetText(key);
        return string.IsNullOrEmpty(t) || t == key ? fallback : t;
    }

    static void Stretch(RectTransform rt)
    {
        rt.anchorMin = Vector2.zero;
        rt.anchorMax = Vector2.one;
        rt.offsetMin = rt.offsetMax = Vector2.zero;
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

    static Sprite WhiteSprite()
    {
        if (whiteSprite != null) return whiteSprite;
        var tex = Texture2D.whiteTexture;
        whiteSprite = Sprite.Create(tex, new Rect(0f, 0f, tex.width, tex.height), new Vector2(0.5f, 0.5f), 100f);
        return whiteSprite;
    }
}
