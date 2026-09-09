// SPDX-License-Identifier: MIT
using DG.Tweening;
using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

/// <summary>
/// 游戏中右下：按住放大镜拉近 + 拉近距离滑条。避开左上分数、左下金币/技能、右侧设置齿轮。
/// </summary>
public class HoldZoomHud : MonoBehaviour
{
    const int CanvasSort = 880;
    const float PanelW = 220f;
    const float PanelH = 52f;
    const float BtnSize = 52f;
    const string PulseId = "HoldZoomIconPulse";

    static readonly Color Cyan = new Color(0f, 0.941f, 1f, 1f);
    static readonly Color Hot = new Color(1f, 0.922f, 0.016f, 1f);
    static readonly Color Ink = new Color(0.91f, 0.97f, 1f, 1f);
    static readonly Color Fill = new Color(0.04f, 0.08f, 0.13f, 0.88f);
    static readonly Color OffBg = new Color(0.04f, 0.08f, 0.13f, 0.88f);
    static readonly Color OnBg = new Color(0f, 0.55f, 0.62f, 0.95f);

    static HoldZoomHud instance;
    Canvas canvas;
    TextMeshProUGUI labelTmp;
    TextMeshProUGUI valueTmp;
    RectTransform fillRt;
    RectTransform trackRt;
    RectTransform btnRt;
    Image btnBg;
    Image btnIcon;
    Outline btnOutline;
    Sprite white;
    Sprite magnifier;
    bool built;
    bool shownOn;

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
    static void Boot() => Ensure();

    public static HoldZoomHud Ensure()
    {
        if (instance != null) return instance;
        var go = new GameObject(nameof(HoldZoomHud));
        Object.DontDestroyOnLoad(go);
        instance = go.AddComponent<HoldZoomHud>();
        return instance;
    }

    void Awake()
    {
        if (instance != null && instance != this)
        {
            Destroy(gameObject);
            return;
        }
        instance = this;
        Build();
        LocalizationManager.OnLanguageChanged -= RefreshLabel;
        LocalizationManager.OnLanguageChanged += RefreshLabel;
    }

    void OnDestroy()
    {
        if (instance == this)
            instance = null;
        LocalizationManager.OnLanguageChanged -= RefreshLabel;
        DOTween.Kill(PulseId);
    }

    void Update()
    {
        bool show = HoldZoomCamera.ShouldShowHud();
        if (canvas != null && canvas.gameObject.activeSelf != show)
            canvas.gameObject.SetActive(show);
        if (show)
        {
            RefreshValue();
            RefreshToggle(HoldZoomCamera.IsHeld);
        }
        else if (shownOn)
            RefreshToggle(false);
    }

    void Build()
    {
        if (built) return;
        built = true;

        var root = new GameObject("HoldZoomCanvas", typeof(RectTransform));
        root.transform.SetParent(transform, false);
        canvas = root.AddComponent<Canvas>();
        canvas.renderMode = RenderMode.ScreenSpaceOverlay;
        canvas.overrideSorting = true;
        canvas.sortingOrder = CanvasSort;
        var scaler = root.AddComponent<CanvasScaler>();
        scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
        scaler.referenceResolution = new Vector2(1920f, 1080f);
        scaler.matchWidthOrHeight = 0.5f;
        root.AddComponent<GraphicRaycaster>();

        var dock = new GameObject("Dock", typeof(RectTransform), typeof(HorizontalLayoutGroup));
        dock.transform.SetParent(root.transform, false);
        var dockRt = dock.GetComponent<RectTransform>();
        dockRt.anchorMin = dockRt.anchorMax = dockRt.pivot = new Vector2(1f, 0f);
        dockRt.sizeDelta = new Vector2(BtnSize + 8f + PanelW, BtnSize);
        dockRt.anchoredPosition = new Vector2(-18f, 18f);
        var hlg = dock.GetComponent<HorizontalLayoutGroup>();
        hlg.spacing = 8f;
        hlg.childAlignment = TextAnchor.MiddleRight;
        hlg.childControlWidth = false;
        hlg.childControlHeight = false;
        hlg.childForceExpandWidth = false;
        hlg.childForceExpandHeight = false;

        BuildButton(dock.transform);
        BuildPanel(dock.transform);

        RefreshLabel();
        RefreshValue();
        RefreshToggle(false);
        canvas.gameObject.SetActive(false);
    }

    void BuildButton(Transform parent)
    {
        var btn = new GameObject(
            "ZoomBtn",
            typeof(RectTransform),
            typeof(CanvasRenderer),
            typeof(Image),
            typeof(Outline),
            typeof(LayoutElement),
            typeof(HoldZoomHoldPress));
        btn.transform.SetParent(parent, false);
        btnRt = btn.GetComponent<RectTransform>();
        btnRt.sizeDelta = new Vector2(BtnSize, BtnSize);
        var le = btn.GetComponent<LayoutElement>();
        le.preferredWidth = le.minWidth = BtnSize;
        le.preferredHeight = le.minHeight = BtnSize;

        btnBg = btn.GetComponent<Image>();
        btnBg.sprite = WhiteSprite();
        btnBg.color = OffBg;
        btnBg.raycastTarget = true;
        btnOutline = btn.GetComponent<Outline>();
        btnOutline.effectColor = new Color(Cyan.r, Cyan.g, Cyan.b, 0.55f);
        btnOutline.effectDistance = new Vector2(1.4f, -1.4f);

        var iconGo = new GameObject("Icon", typeof(RectTransform), typeof(CanvasRenderer), typeof(Image));
        iconGo.transform.SetParent(btn.transform, false);
        var iconRt = iconGo.GetComponent<RectTransform>();
        iconRt.anchorMin = iconRt.anchorMax = iconRt.pivot = new Vector2(0.5f, 0.5f);
        iconRt.sizeDelta = new Vector2(34f, 34f);
        btnIcon = iconGo.GetComponent<Image>();
        btnIcon.sprite = MagnifierSprite();
        btnIcon.color = Cyan;
        btnIcon.preserveAspect = true;
        btnIcon.raycastTarget = false;

        var hold = btn.GetComponent<HoldZoomHoldPress>();
        hold.hud = this;
    }

    void BuildPanel(Transform parent)
    {
        var panel = new GameObject("Panel", typeof(RectTransform), typeof(CanvasRenderer), typeof(Image), typeof(Outline), typeof(LayoutElement));
        panel.transform.SetParent(parent, false);
        var prt = panel.GetComponent<RectTransform>();
        prt.sizeDelta = new Vector2(PanelW, PanelH);
        var le = panel.GetComponent<LayoutElement>();
        le.preferredWidth = le.minWidth = PanelW;
        le.preferredHeight = le.minHeight = PanelH;
        var bg = panel.GetComponent<Image>();
        bg.sprite = WhiteSprite();
        bg.color = Fill;
        bg.raycastTarget = true;
        var ol = panel.GetComponent<Outline>();
        ol.effectColor = new Color(Cyan.r, Cyan.g, Cyan.b, 0.45f);
        ol.effectDistance = new Vector2(1.2f, -1.2f);

        labelTmp = MakeTmp(panel.transform, "Label", 13f, Ink, TextAlignmentOptions.MidlineLeft);
        var lrt = labelTmp.rectTransform;
        lrt.anchorMin = new Vector2(0f, 0.48f);
        lrt.anchorMax = new Vector2(0.62f, 1f);
        lrt.offsetMin = new Vector2(10f, 0f);
        lrt.offsetMax = new Vector2(0f, -4f);

        valueTmp = MakeTmp(panel.transform, "Value", 13f, Cyan, TextAlignmentOptions.MidlineRight);
        UiNumberFont.Apply(valueTmp);
        var vrt = valueTmp.rectTransform;
        vrt.anchorMin = new Vector2(0.58f, 0.48f);
        vrt.anchorMax = new Vector2(1f, 1f);
        vrt.offsetMin = new Vector2(0f, 0f);
        vrt.offsetMax = new Vector2(-10f, -4f);

        var track = new GameObject("Track", typeof(RectTransform), typeof(CanvasRenderer), typeof(Image));
        track.transform.SetParent(panel.transform, false);
        trackRt = track.GetComponent<RectTransform>();
        trackRt.anchorMin = new Vector2(0f, 0f);
        trackRt.anchorMax = new Vector2(1f, 0.48f);
        trackRt.offsetMin = new Vector2(10f, 8f);
        trackRt.offsetMax = new Vector2(-10f, -2f);
        var trackImg = track.GetComponent<Image>();
        trackImg.sprite = WhiteSprite();
        trackImg.color = new Color(1f, 1f, 1f, 0.1f);
        trackImg.raycastTarget = true;

        var fill = new GameObject("Fill", typeof(RectTransform), typeof(CanvasRenderer), typeof(Image));
        fill.transform.SetParent(track.transform, false);
        fillRt = fill.GetComponent<RectTransform>();
        fillRt.anchorMin = Vector2.zero;
        fillRt.anchorMax = new Vector2(0.4f, 1f);
        fillRt.offsetMin = Vector2.zero;
        fillRt.offsetMax = Vector2.zero;
        var fillImg = fill.GetComponent<Image>();
        fillImg.sprite = WhiteSprite();
        fillImg.color = Cyan;
        fillImg.raycastTarget = false;

        var drag = track.AddComponent<HoldZoomSliderDrag>();
        drag.hud = this;
    }

    public void NotifyPress()
    {
        UiButtonClickSfx.PlayClick();
        if (btnRt == null) return;
        btnRt.DOKill(false);
        btnRt.localScale = Vector3.one;
        btnRt.DOPunchScale(Vector3.one * 0.12f, 0.16f, 6, 0.55f).SetUpdate(true);
    }

    void RefreshToggle(bool on)
    {
        if (shownOn == on)
            return;
        shownOn = on;
        if (btnBg != null)
            btnBg.color = on ? OnBg : OffBg;
        if (btnIcon != null)
            btnIcon.color = on ? Hot : Cyan;
        if (btnOutline != null)
        {
            btnOutline.effectColor = on
                ? new Color(Hot.r, Hot.g, Hot.b, 0.95f)
                : new Color(Cyan.r, Cyan.g, Cyan.b, 0.55f);
            btnOutline.effectDistance = on ? new Vector2(2.2f, -2.2f) : new Vector2(1.4f, -1.4f);
        }

        DOTween.Kill(PulseId);
        if (btnRt == null)
            return;
        btnRt.DOKill(false);
        if (on)
        {
            btnRt.localScale = Vector3.one;
            btnRt.DOScale(1.08f, 0.42f)
                .SetEase(Ease.InOutSine)
                .SetLoops(-1, LoopType.Yoyo)
                .SetUpdate(true)
                .SetId(PulseId);
        }
        else
            btnRt.localScale = Vector3.one;
    }

    public void SetFromScreen(Vector2 screen)
    {
        if (trackRt == null) return;
        Camera uiCam = canvas != null && canvas.renderMode != RenderMode.ScreenSpaceOverlay
            ? canvas.worldCamera
            : null;
        if (!RectTransformUtility.ScreenPointToLocalPointInRectangle(trackRt, screen, uiCam, out Vector2 local))
            return;
        float w = Mathf.Max(1f, trackRt.rect.width);
        float t = Mathf.InverseLerp(-w * 0.5f, w * 0.5f, local.x);
        HoldZoomCamera.Distance = Mathf.Lerp(HoldZoomCamera.MinDistance, HoldZoomCamera.MaxDistance, t);
        RefreshValue();
    }

    void RefreshLabel()
    {
        if (labelTmp == null) return;
        LocalizationManager.ApplyFont(labelTmp, LocalizationManager.GetCurrentFont());
        string t = LocalizationManager.GetText("HoldZoom_Label");
        labelTmp.text = string.IsNullOrEmpty(t) || t == "HoldZoom_Label" ? "拉近距离" : t;
    }

    void RefreshValue()
    {
        if (valueTmp != null)
            valueTmp.text = HoldZoomCamera.Distance.ToString("0.0");
        if (fillRt != null)
        {
            float t = Mathf.InverseLerp(
                HoldZoomCamera.MinDistance,
                HoldZoomCamera.MaxDistance,
                HoldZoomCamera.Distance);
            fillRt.anchorMax = new Vector2(Mathf.Clamp01(t), 1f);
        }
    }

    TextMeshProUGUI MakeTmp(Transform parent, string name, float size, Color color, TextAlignmentOptions align)
    {
        var go = new GameObject(name, typeof(RectTransform), typeof(CanvasRenderer), typeof(TextMeshProUGUI));
        go.transform.SetParent(parent, false);
        var tmp = go.GetComponent<TextMeshProUGUI>();
        tmp.fontSize = size;
        tmp.color = color;
        tmp.alignment = align;
        tmp.enableAutoSizing = false;
        tmp.raycastTarget = false;
        tmp.enableWordWrapping = false;
        tmp.overflowMode = TextOverflowModes.Overflow;
        tmp.fontStyle = FontStyles.Bold;
        return tmp;
    }

    Sprite WhiteSprite()
    {
        if (white != null) return white;
        var tex = new Texture2D(1, 1, TextureFormat.RGBA32, false);
        tex.SetPixel(0, 0, Color.white);
        tex.Apply(false, true);
        white = Sprite.Create(tex, new Rect(0f, 0f, 1f, 1f), new Vector2(0.5f, 0.5f), 1f);
        white.name = "HoldZoomWhite";
        return white;
    }

    Sprite MagnifierSprite()
    {
        if (magnifier != null)
            return magnifier;

        const int size = 64;
        var tex = new Texture2D(size, size, TextureFormat.RGBA32, false);
        tex.wrapMode = TextureWrapMode.Clamp;
        tex.filterMode = FilterMode.Bilinear;
        var px = new Color32[size * size];
        Color32 clear = new Color32(0, 0, 0, 0);
        Color32 ink = new Color32(255, 255, 255, 255);
        for (int i = 0; i < px.Length; i++)
            px[i] = clear;

        StampRing(px, size, 24f, 40f, 15.2f, 3.4f, ink);
        StampLine(px, size, 34.5f, 28.5f, 54f, 10f, 4.2f, ink);

        tex.SetPixels32(px);
        tex.Apply(false, true);
        magnifier = Sprite.Create(tex, new Rect(0f, 0f, size, size), new Vector2(0.5f, 0.5f), 64f);
        magnifier.name = "HoldZoomMagnifier";
        return magnifier;
    }

    static void StampRing(Color32[] px, int size, float cx, float cy, float radius, float thickness, Color32 color)
    {
        float r0 = radius - thickness * 0.5f;
        float r1 = radius + thickness * 0.5f;
        int x0 = Mathf.Max(0, Mathf.FloorToInt(cx - r1 - 1f));
        int x1 = Mathf.Min(size - 1, Mathf.CeilToInt(cx + r1 + 1f));
        int y0 = Mathf.Max(0, Mathf.FloorToInt(cy - r1 - 1f));
        int y1 = Mathf.Min(size - 1, Mathf.CeilToInt(cy + r1 + 1f));
        for (int y = y0; y <= y1; y++)
        {
            for (int x = x0; x <= x1; x++)
            {
                float dx = x + 0.5f - cx;
                float dy = y + 0.5f - cy;
                float d = Mathf.Sqrt(dx * dx + dy * dy);
                float a = Mathf.Clamp01(Mathf.Min(d - r0 + 0.6f, r1 - d + 0.6f));
                if (a <= 0f) continue;
                int i = y * size + x;
                byte alpha = (byte)Mathf.RoundToInt(color.a * a);
                if (alpha > px[i].a)
                    px[i] = new Color32(color.r, color.g, color.b, alpha);
            }
        }
    }

    static void StampLine(Color32[] px, int size, float x0, float y0, float x1, float y1, float thickness, Color32 color)
    {
        float vx = x1 - x0;
        float vy = y1 - y0;
        float len = Mathf.Sqrt(vx * vx + vy * vy);
        if (len < 0.01f) return;
        vx /= len;
        vy /= len;
        float hx = -vy;
        float hy = vx;
        float half = thickness * 0.5f;
        int minX = Mathf.Max(0, Mathf.FloorToInt(Mathf.Min(x0, x1) - half - 1f));
        int maxX = Mathf.Min(size - 1, Mathf.CeilToInt(Mathf.Max(x0, x1) + half + 1f));
        int minY = Mathf.Max(0, Mathf.FloorToInt(Mathf.Min(y0, y1) - half - 1f));
        int maxY = Mathf.Min(size - 1, Mathf.CeilToInt(Mathf.Max(y0, y1) + half + 1f));
        for (int y = minY; y <= maxY; y++)
        {
            for (int x = minX; x <= maxX; x++)
            {
                float pxX = x + 0.5f - x0;
                float pxY = y + 0.5f - y0;
                float along = pxX * vx + pxY * vy;
                if (along < -0.4f || along > len + 0.4f) continue;
                float across = Mathf.Abs(pxX * hx + pxY * hy);
                float a = Mathf.Clamp01(half + 0.55f - across);
                if (a <= 0f) continue;
                int i = y * size + x;
                byte alpha = (byte)Mathf.RoundToInt(color.a * a);
                if (alpha > px[i].a)
                    px[i] = new Color32(color.r, color.g, color.b, alpha);
            }
        }
    }
}

public class HoldZoomHoldPress : MonoBehaviour, IPointerDownHandler, IPointerUpHandler
{
    public HoldZoomHud hud;

    public void OnPointerDown(PointerEventData eventData)
    {
        if (eventData.button != PointerEventData.InputButton.Left) return;
        hud?.NotifyPress();
        HoldZoomCamera.SetUiHeld(true);
    }

    public void OnPointerUp(PointerEventData eventData)
    {
        HoldZoomCamera.SetUiHeld(false);
    }
}

public class HoldZoomSliderDrag : MonoBehaviour, IPointerDownHandler, IDragHandler
{
    public HoldZoomHud hud;

    public void OnPointerDown(PointerEventData eventData)
    {
        hud?.SetFromScreen(eventData.position);
    }

    public void OnDrag(PointerEventData eventData)
    {
        hud?.SetFromScreen(eventData.position);
    }
}
