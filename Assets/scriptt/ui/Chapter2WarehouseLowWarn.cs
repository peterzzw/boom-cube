// SPDX-License-Identifier: MIT
using UnityEngine;
using UnityEngine.UI;

/// <summary>
/// 仓库库存少于 10：平台上方硬闪「仓库方块不足」（demo 默认 strobe）。
/// </summary>
public class Chapter2WarehouseLowWarn : MonoBehaviour
{
    public static Chapter2WarehouseLowWarn Instance { get; private set; }

    public const int LowThreshold = 10;
    const int CanvasSort = 540;
    const float StrobeStep = 0.23f;
    const float DimAlpha = 0.08f;
    const float ScreenY = 0.68f;

    static readonly Color Fail = new Color(1f, 0.231f, 0.18f, 1f);
    static readonly Color Fail2 = new Color(1f, 0.541f, 0.227f, 1f);
    static readonly Color TitleInk = new Color(1f, 0.914f, 0.894f, 1f);
    static readonly Color PanelFill = new Color(0.071f, 0.016f, 0.016f, 0.72f);

    Canvas canvas;
    CanvasGroup group;
    RectTransform warn;
    Text title;
    Text stockLine;
    Image bang;
    bool shown;
    int lastStock = int.MinValue;

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
    static void Boot() => Ensure();

    public static Chapter2WarehouseLowWarn Ensure()
    {
        if (Instance != null) return Instance;
        var go = new GameObject(nameof(Chapter2WarehouseLowWarn));
        DontDestroyOnLoad(go);
        Instance = go.AddComponent<Chapter2WarehouseLowWarn>();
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
        LocalizationManager.OnLanguageChanged += RefreshCopy;
    }

    void OnDestroy()
    {
        if (Instance == this)
            Instance = null;
        LocalizationManager.OnLanguageChanged -= RefreshCopy;
        Chapter2WarehouseLowSfx.Stop();
    }

    void LateUpdate()
    {
        if (!WantShow(out int stock))
        {
            SetShown(false);
            return;
        }

        BuildIfNeeded();
        if (stock != lastStock || title == null || title.text.Length == 0)
            ApplyCopy(stock);
        lastStock = stock;
        SetShown(true);
        bool on = (Mathf.FloorToInt(Time.unscaledTime / StrobeStep) & 1) == 0;
        group.alpha = on ? 1f : DimAlpha;
    }

    static bool WantShow(out int stock)
    {
        stock = 0;
        if (!ChapterUtil.UsesSidePilePlay)
            return false;
        if (StatusContant.FLAG != 1 || StatusContant.UPDATEFLAG == 2)
            return false;
        if (PauseMenuUi.IsOpen)
            return false;
        if (Chapter2DefeatUi.IsOpen || Chapter2UpgradeUi.IsOpen || Chapter2SectionComplete.IsOpen)
            return false;
        if (SkillPickPageUi.IsVisible)
            return false;
        Level9RightPile.Ensure();
        if (!Level9RightPile.IsReady)
            return false;
        stock = Level9RightPile.LiveCount;
        return stock < LowThreshold;
    }

    void SetShown(bool on)
    {
        if (!on)
            Chapter2WarehouseLowSfx.Stop();
        if (canvas == null)
            return;
        if (shown == on && canvas.gameObject.activeSelf == on)
            return;
        shown = on;
        canvas.gameObject.SetActive(on);
        if (!on && group != null)
            group.alpha = 0f;
        if (!on)
            lastStock = int.MinValue;
        else
            Chapter2WarehouseLowSfx.Start();
    }

    void RefreshCopy()
    {
        if (shown)
            ApplyCopy(lastStock == int.MinValue ? Level9RightPile.LiveCount : lastStock);
    }

    void ApplyCopy(int stock)
    {
        if (title == null)
            return;
        title.font = LocalizationManager.GetCurrentOsFont(28);
        title.text = Loc("Chapter2_WarehouseLow", "仓库方块不足");
        stock = Mathf.Max(0, stock);
        string fmt = Loc("Chapter2_WarehouseLowStock", "STOCK {0} / 10");
        stockLine.text = string.Format(fmt, stock.ToString("00"));
        UiNumberFont.Apply(stockLine);
        stockLine.fontSize = 12;
        stockLine.alignment = TextAnchor.MiddleCenter;
        stockLine.color = Fail2;
        Sprite sp = Chapter2UpgradeIcons.Bang();
        if (bang != null)
        {
            bang.sprite = sp;
            bang.enabled = sp != null;
            bang.color = Fail;
        }
    }

    void BuildIfNeeded()
    {
        if (canvas != null)
            return;

        var root = new GameObject("WarehouseLowCanvas", typeof(RectTransform));
        root.transform.SetParent(transform, false);
        canvas = root.AddComponent<Canvas>();
        canvas.renderMode = RenderMode.ScreenSpaceOverlay;
        canvas.sortingOrder = CanvasSort;
        var scaler = root.AddComponent<CanvasScaler>();
        scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
        scaler.referenceResolution = new Vector2(1920, 1080);
        scaler.matchWidthOrHeight = 0.5f;
        root.AddComponent<GraphicRaycaster>();
        Stretch(root.GetComponent<RectTransform>());

        var warnGo = new GameObject("Warn", typeof(RectTransform));
        warnGo.transform.SetParent(root.transform, false);
        warn = warnGo.GetComponent<RectTransform>();
        warn.anchorMin = warn.anchorMax = new Vector2(0.5f, ScreenY);
        warn.pivot = new Vector2(0.5f, 0.5f);
        warn.anchoredPosition = Vector2.zero;
        warn.sizeDelta = new Vector2(420f, 86f);
        group = warnGo.AddComponent<CanvasGroup>();
        group.blocksRaycasts = false;
        group.interactable = false;

        var rowGo = new GameObject("Row", typeof(RectTransform), typeof(CanvasRenderer), typeof(Image));
        rowGo.transform.SetParent(warn, false);
        var row = rowGo.GetComponent<RectTransform>();
        row.anchorMin = row.anchorMax = new Vector2(0.5f, 0.5f);
        row.pivot = new Vector2(0.5f, 0.5f);
        row.anchoredPosition = new Vector2(0f, 12f);
        row.sizeDelta = new Vector2(380f, 48f);
        var fill = rowGo.GetComponent<Image>();
        fill.color = PanelFill;
        fill.raycastTarget = false;
        var ol = rowGo.AddComponent<Outline>();
        ol.effectColor = Fail;
        ol.effectDistance = new Vector2(2f, -2f);

        var layout = rowGo.AddComponent<HorizontalLayoutGroup>();
        layout.padding = new RectOffset(16, 16, 8, 9);
        layout.spacing = 10f;
        layout.childAlignment = TextAnchor.MiddleCenter;
        layout.childControlWidth = true;
        layout.childControlHeight = true;
        layout.childForceExpandWidth = false;
        layout.childForceExpandHeight = false;
        var fitter = rowGo.AddComponent<ContentSizeFitter>();
        fitter.horizontalFit = ContentSizeFitter.FitMode.PreferredSize;
        fitter.verticalFit = ContentSizeFitter.FitMode.PreferredSize;

        var bangGo = new GameObject("Bang", typeof(RectTransform), typeof(CanvasRenderer), typeof(Image));
        bangGo.transform.SetParent(row, false);
        bang = bangGo.GetComponent<Image>();
        bang.raycastTarget = false;
        bang.preserveAspect = true;
        bang.color = Fail;
        var bangLe = bangGo.AddComponent<LayoutElement>();
        bangLe.preferredWidth = 22f;
        bangLe.preferredHeight = 22f;
        bangLe.minWidth = 22f;
        bangLe.minHeight = 22f;

        title = MakeText(row, "Title", 28, TitleInk, TextAnchor.MiddleLeft);
        title.fontStyle = FontStyle.Bold;
        var titleLe = title.gameObject.AddComponent<LayoutElement>();
        titleLe.flexibleWidth = 0f;
        var glow = title.gameObject.AddComponent<Outline>();
        glow.effectColor = new Color(1f, 0.2f, 0.16f, 0.85f);
        glow.effectDistance = new Vector2(1.2f, -1.2f);

        stockLine = MakeText(warn, "Stock", 12, Fail2, TextAnchor.MiddleCenter);
        var sub = stockLine.rectTransform;
        sub.anchorMin = sub.anchorMax = new Vector2(0.5f, 0.5f);
        sub.pivot = new Vector2(0.5f, 0.5f);
        sub.anchoredPosition = new Vector2(0f, -28f);
        sub.sizeDelta = new Vector2(380f, 22f);
        UiNumberFont.Apply(stockLine);

        root.SetActive(false);
        shown = false;
    }

    static Text MakeText(Transform parent, string name, int size, Color c, TextAnchor anchor)
    {
        var go = new GameObject(name, typeof(RectTransform), typeof(CanvasRenderer), typeof(Text));
        go.transform.SetParent(parent, false);
        var t = go.GetComponent<Text>();
        t.font = LocalizationManager.GetCurrentOsFont(size);
        t.fontSize = size;
        t.color = c;
        t.alignment = anchor;
        t.horizontalOverflow = HorizontalWrapMode.Overflow;
        t.verticalOverflow = VerticalWrapMode.Overflow;
        t.raycastTarget = false;
        t.supportRichText = false;
        return t;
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
        if (string.IsNullOrEmpty(t) || t == key)
            return fallback;
        return t;
    }
}
