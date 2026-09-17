// SPDX-License-Identifier: MIT
using TMPro;
using UnityEngine;
using UnityEngine.UI;

/// <summary>
/// 蒙层提示「继续」按钮的唯一样式：圆角描边、底边居中、带 Enter 提示。
/// </summary>
public static class GuideContinueButtonStyle
{
    public const float Width = 208f;
    public const float Height = 52f;
    public const float BottomY = 64f;
    public const int LabelFont = 20;
    public const int HintFont = 13;

    static readonly Color FillColor = new Color(0.06f, 0.78f, 0.90f, 1f);
    static readonly Color BorderColor = new Color(0.82f, 0.98f, 1f, 0.95f);
    static readonly Color LabelColor = Color.white;
    static readonly Color HintColor = new Color(0.84f, 0.97f, 1f, 0.82f);

    static Sprite roundSprite;

    public static void PlaceAndStyle(RectTransform btnRt)
    {
        ApplyChrome(btnRt, Width, "Button_Continue", "继续");
        if (btnRt == null)
            return;
        btnRt.anchorMin = btnRt.anchorMax = btnRt.pivot = new Vector2(0.5f, 0f);
        btnRt.anchoredPosition = new Vector2(0f, BottomY);
        btnRt.SetAsLastSibling();
    }

    /// <summary>只上色/圆角/文案，不改锚点，给弹窗内按钮用。</summary>
    public static void ApplyChrome(
        RectTransform btnRt,
        float width,
        string labelKey,
        string labelFallback)
    {
        if (btnRt == null)
            return;

        StripLayout(btnRt);

        btnRt.sizeDelta = new Vector2(width, Height);
        btnRt.localScale = Vector3.one;
        btnRt.localRotation = Quaternion.identity;

        var cg = btnRt.GetComponent<CanvasGroup>();
        if (cg != null)
        {
            cg.alpha = 1f;
            cg.interactable = true;
            cg.blocksRaycasts = true;
        }

        var uiBtn = btnRt.GetComponent<Button>();
        if (uiBtn == null)
            uiBtn = btnRt.gameObject.AddComponent<Button>();
        uiBtn.enabled = true;
        uiBtn.transition = Selectable.Transition.ColorTint;
        var colors = uiBtn.colors;
        colors.normalColor = Color.white;
        colors.highlightedColor = new Color(0.92f, 1f, 1f, 1f);
        colors.pressedColor = new Color(0.78f, 0.92f, 0.96f, 1f);
        colors.selectedColor = Color.white;
        colors.disabledColor = new Color(0.7f, 0.7f, 0.7f, 0.5f);
        colors.colorMultiplier = 1f;
        colors.fadeDuration = 0.08f;
        uiBtn.colors = colors;

        Image border = btnRt.GetComponent<Image>();
        if (border == null)
            border = btnRt.gameObject.AddComponent<Image>();
        border.enabled = true;
        border.sprite = RoundSprite();
        border.type = Image.Type.Sliced;
        border.pixelsPerUnitMultiplier = 1.15f;
        border.preserveAspect = false;
        border.color = BorderColor;
        border.raycastTarget = true;
        uiBtn.targetGraphic = border;

        Image fill = ChildImage(btnRt, "Fill", FillColor, new Vector2(2.5f, 2.5f), new Vector2(-2.5f, -2.5f));
        fill.raycastTarget = false;

        Text label = ChildText(btnRt, "Label", LabelFont, LabelColor, FontStyle.Bold, stretch: true);
        label.text = Loc(labelKey, labelFallback);
        RectTransform lrt = label.rectTransform;
        lrt.offsetMin = Vector2.zero;
        lrt.offsetMax = Vector2.zero;

        Text hint = ChildText(
            btnRt, "EnterHint", HintFont, HintColor, FontStyle.Normal, stretch: false,
            new Vector2(0.5f, 0f), new Vector2(0.5f, 0f), new Vector2(0.5f, 1f),
            new Vector2(0f, -6f), new Vector2(280f, 18f));
        hint.text = Loc("Button_ContinueEnterHint", "（按Enter键）");

        HideForeignChildren(btnRt, fill.transform, label.transform, hint.transform);

        var locBtn = btnRt.GetComponent<LocalizedButtonText>();
        if (locBtn != null)
            locBtn.enabled = false;
        var locTxt = btnRt.GetComponent<LocalizedText>();
        if (locTxt != null)
            locTxt.enabled = false;
        var tmpLoc = label.GetComponent<LocalizedText>();
        if (tmpLoc != null)
            tmpLoc.enabled = false;

        DialogButtonVisual.BindPrimary(uiBtn, fill, label, FillColor, LabelColor);
    }

    public static void RefreshTexts(
        RectTransform btnRt,
        string labelKey = "Button_Continue",
        string labelFallback = "继续")
    {
        if (btnRt == null)
            return;
        Text label = FindChildText(btnRt, "Label");
        if (label != null)
        {
            label.font = LocalizationManager.GetCurrentOsFont(LabelFont);
            label.fontSize = LabelFont;
            label.fontStyle = FontStyle.Bold;
            label.text = Loc(labelKey, labelFallback);
        }
        Text hint = FindChildText(btnRt, "EnterHint");
        if (hint != null)
        {
            hint.font = LocalizationManager.GetCurrentOsFont(HintFont);
            hint.fontSize = HintFont;
            hint.text = Loc("Button_ContinueEnterHint", "（按Enter键）");
        }
    }

    public static Text GetLabel(RectTransform btnRt) => FindChildText(btnRt, "Label");
    public static Text GetHint(RectTransform btnRt) => FindChildText(btnRt, "EnterHint");

    static void HideForeignChildren(RectTransform btnRt, params Transform[] keep)
    {
        TextMeshProUGUI[] tmps = btnRt.GetComponentsInChildren<TextMeshProUGUI>(true);
        for (int i = 0; i < tmps.Length; i++)
        {
            if (tmps[i] != null)
                tmps[i].gameObject.SetActive(false);
        }

        for (int i = 0; i < btnRt.childCount; i++)
        {
            Transform child = btnRt.GetChild(i);
            if (child == null)
                continue;
            bool kept = false;
            for (int k = 0; k < keep.Length; k++)
            {
                if (child == keep[k])
                {
                    kept = true;
                    break;
                }
            }
            if (!kept)
                child.gameObject.SetActive(false);
        }
    }

    static Image ChildImage(RectTransform parent, string name, Color color, Vector2 offsetMin, Vector2 offsetMax)
    {
        Transform t = parent.Find(name);
        Image img = t != null ? t.GetComponent<Image>() : null;
        if (img == null)
        {
            var go = new GameObject(name, typeof(RectTransform), typeof(CanvasRenderer), typeof(Image));
            go.transform.SetParent(parent, false);
            img = go.GetComponent<Image>();
        }
        img.gameObject.SetActive(true);
        img.sprite = RoundSprite();
        img.type = Image.Type.Sliced;
        img.pixelsPerUnitMultiplier = 1.15f;
        img.color = color;
        RectTransform rt = img.rectTransform;
        rt.anchorMin = Vector2.zero;
        rt.anchorMax = Vector2.one;
        rt.pivot = new Vector2(0.5f, 0.5f);
        rt.offsetMin = offsetMin;
        rt.offsetMax = offsetMax;
        rt.localScale = Vector3.one;
        rt.localRotation = Quaternion.identity;
        return img;
    }

    static Text ChildText(
        RectTransform parent,
        string name,
        int fontSize,
        Color color,
        FontStyle style,
        bool stretch,
        Vector2? anchorMin = null,
        Vector2? anchorMax = null,
        Vector2? pivot = null,
        Vector2? anchoredPos = null,
        Vector2? size = null)
    {
        Transform t = parent.Find(name);
        Text label = t != null ? t.GetComponent<Text>() : null;
        if (label == null)
        {
            var go = new GameObject(name, typeof(RectTransform), typeof(CanvasRenderer), typeof(Text));
            go.transform.SetParent(parent, false);
            label = go.GetComponent<Text>();
        }
        label.gameObject.SetActive(true);
        label.font = LocalizationManager.GetCurrentOsFont(fontSize);
        label.fontSize = fontSize;
        label.fontStyle = style;
        label.alignment = TextAnchor.MiddleCenter;
        label.color = color;
        label.raycastTarget = false;
        label.horizontalOverflow = HorizontalWrapMode.Overflow;
        label.verticalOverflow = VerticalWrapMode.Overflow;
        label.supportRichText = false;

        RectTransform rt = label.rectTransform;
        rt.localScale = Vector3.one;
        rt.localRotation = Quaternion.identity;
        if (stretch)
        {
            rt.anchorMin = Vector2.zero;
            rt.anchorMax = Vector2.one;
            rt.pivot = new Vector2(0.5f, 0.5f);
            rt.offsetMin = Vector2.zero;
            rt.offsetMax = Vector2.zero;
        }
        else
        {
            rt.anchorMin = anchorMin ?? new Vector2(0.5f, 0.5f);
            rt.anchorMax = anchorMax ?? new Vector2(0.5f, 0.5f);
            rt.pivot = pivot ?? new Vector2(0.5f, 0.5f);
            rt.anchoredPosition = anchoredPos ?? Vector2.zero;
            rt.sizeDelta = size ?? new Vector2(200f, 18f);
        }
        return label;
    }

    static Text FindChildText(RectTransform parent, string name)
    {
        Transform t = parent.Find(name);
        return t != null ? t.GetComponent<Text>() : null;
    }

    static void StripLayout(RectTransform btnRt)
    {
        var fitter = btnRt.GetComponent<ContentSizeFitter>();
        if (fitter != null)
            fitter.enabled = false;
        var layout = btnRt.GetComponent<LayoutElement>();
        if (layout != null)
            layout.ignoreLayout = true;
        var hg = btnRt.GetComponent<HorizontalLayoutGroup>();
        if (hg != null)
            hg.enabled = false;
        var vg = btnRt.GetComponent<VerticalLayoutGroup>();
        if (vg != null)
            vg.enabled = false;
        var glg = btnRt.GetComponent<GridLayoutGroup>();
        if (glg != null)
            glg.enabled = false;
        var mask = btnRt.GetComponent<Mask>();
        if (mask != null)
            mask.enabled = false;
        var rectMask = btnRt.GetComponent<RectMask2D>();
        if (rectMask != null)
            rectMask.enabled = false;
        var nestedCanvas = btnRt.GetComponent<Canvas>();
        if (nestedCanvas != null)
            nestedCanvas.enabled = false;
        var nestedRaycaster = btnRt.GetComponent<GraphicRaycaster>();
        if (nestedRaycaster != null)
            nestedRaycaster.enabled = false;
    }

    static Sprite RoundSprite()
    {
        if (roundSprite != null)
            return roundSprite;
        const int size = 64;
        const int radius = 28;
        var tex = new Texture2D(size, size, TextureFormat.RGBA32, false);
        tex.wrapMode = TextureWrapMode.Clamp;
        tex.filterMode = FilterMode.Bilinear;
        var px = new Color32[size * size];
        float r = radius;
        float max = size - 1f;
        for (int y = 0; y < size; y++)
        {
            for (int x = 0; x < size; x++)
            {
                float dx = 0f;
                float dy = 0f;
                if (x < r && y < r)
                {
                    dx = r - x;
                    dy = r - y;
                }
                else if (x > max - r && y < r)
                {
                    dx = x - (max - r);
                    dy = r - y;
                }
                else if (x < r && y > max - r)
                {
                    dx = r - x;
                    dy = y - (max - r);
                }
                else if (x > max - r && y > max - r)
                {
                    dx = x - (max - r);
                    dy = y - (max - r);
                }
                byte a = 255;
                if (dx != 0f || dy != 0f)
                {
                    float d = Mathf.Sqrt(dx * dx + dy * dy);
                    a = d <= r - 0.6f
                        ? (byte)255
                        : d >= r + 0.6f
                            ? (byte)0
                            : (byte)Mathf.Clamp(Mathf.RoundToInt((r + 0.6f - d) / 1.2f * 255f), 0, 255);
                }
                px[y * size + x] = new Color32(255, 255, 255, a);
            }
        }
        tex.SetPixels32(px);
        tex.Apply(false, true);
        roundSprite = Sprite.Create(
            tex, new Rect(0, 0, size, size), new Vector2(0.5f, 0.5f), 100f, 0,
            SpriteMeshType.FullRect, new Vector4(radius, radius, radius, radius));
        roundSprite.name = "GuideContinueRound";
        return roundSprite;
    }

    static string Loc(string key, string fallback)
    {
        string t = LocalizationManager.GetText(key);
        return string.IsNullOrEmpty(t) || t == key ? fallback : t;
    }
}
