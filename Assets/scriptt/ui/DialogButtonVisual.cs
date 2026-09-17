using DG.Tweening;
using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

/// <summary>
/// 弹窗按钮：键盘选中 / 鼠标划过都有描边与轻微反馈，并播选中音。
/// </summary>
public class DialogButtonVisual : MonoBehaviour,
    ISelectHandler, IDeselectHandler, IPointerEnterHandler, IPointerExitHandler,
    IPointerDownHandler, IPointerUpHandler
{
    Image bg;
    Text label;
    TextMeshProUGUI tmp;
    Outline outline;
    Color fillOff;
    Color fillOn;
    Color inkOff;
    Color inkOn;
    Color lineOff;
    Color lineOn;
    Vector3 baseScale = Vector3.one;
    bool hovering;
    bool selected;
    bool pressed;
    float hoverScale = 1.05f;
    bool growOutline = true;
    float outlineOnDist = 2f;

    public static DialogButtonVisual BindPrimary(Button btn, Image bg, Text label, Color fill, Color ink)
    {
        return BindPrimary(btn, bg, label, null, fill, ink);
    }

    public static DialogButtonVisual BindPrimary(Button btn, Image bg, TextMeshProUGUI tmp, Color fill, Color ink)
    {
        return BindPrimary(btn, bg, null, tmp, fill, ink);
    }

    static DialogButtonVisual BindPrimary(Button btn, Image bg, Text label, TextMeshProUGUI tmp, Color fill, Color ink)
    {
        Outline ol = EnsureOutline(btn);
        Color fillOn = Color.Lerp(fill, Color.white, 0.22f);
        Color lineOff = new Color(1f, 1f, 1f, 0f);
        Color lineOn = Color.white;
        DialogButtonVisual vis = Bind(btn, bg, label, tmp, fill, fillOn, ink, ink, ol, lineOff, lineOn);
        if (vis != null)
        {
            vis.hoverScale = 1.02f;
            vis.growOutline = true;
            vis.outlineOnDist = 2.6f;
            vis.Apply();
        }
        return vis;
    }

    static Outline EnsureOutline(Button btn)
    {
        if (btn == null) return null;
        Outline ol = btn.GetComponent<Outline>();
        if (ol == null)
            ol = btn.gameObject.AddComponent<Outline>();
        ol.effectColor = new Color(1f, 1f, 1f, 0f);
        ol.effectDistance = new Vector2(1.4f, -1.4f);
        ol.useGraphicAlpha = false;
        return ol;
    }

    public static DialogButtonVisual BindGhost(Button btn, Image bg, Text label, Color fill, Color ink, Outline outline)
    {
        return BindGhost(btn, bg, label, null, fill, ink, outline);
    }

    public static DialogButtonVisual BindGhost(Button btn, Image bg, TextMeshProUGUI tmp, Color fill, Color ink, Outline outline)
    {
        return BindGhost(btn, bg, null, tmp, fill, ink, outline);
    }

    static DialogButtonVisual BindGhost(
        Button btn, Image bg, Text label, TextMeshProUGUI tmp, Color fill, Color ink, Outline outline)
    {
        Color fillOn = new Color(
            Mathf.Min(1f, fill.r + 0.08f),
            Mathf.Min(1f, fill.g + 0.1f),
            Mathf.Min(1f, fill.b + 0.14f),
            Mathf.Max(fill.a, 0.94f));
        Color lineOff = outline != null ? outline.effectColor : new Color(1f, 1f, 1f, 0.22f);
        Color lineOn = new Color(1f, 0.902f, 0.29f, 0.95f);
        return Bind(btn, bg, label, tmp, fill, fillOn, ink, Color.white, outline, lineOff, lineOn);
    }

    public static DialogButtonVisual Bind(
        Button btn,
        Image bg,
        Text label,
        Color fillOff,
        Color fillOn,
        Color inkOff,
        Color inkOn,
        Outline outline,
        Color lineOff,
        Color lineOn)
    {
        return Bind(btn, bg, label, null, fillOff, fillOn, inkOff, inkOn, outline, lineOff, lineOn);
    }

    static DialogButtonVisual Bind(
        Button btn,
        Image bg,
        Text label,
        TextMeshProUGUI tmp,
        Color fillOff,
        Color fillOn,
        Color inkOff,
        Color inkOn,
        Outline outline,
        Color lineOff,
        Color lineOn)
    {
        if (btn == null) return null;
        var vis = btn.GetComponent<DialogButtonVisual>();
        if (vis == null)
            vis = btn.gameObject.AddComponent<DialogButtonVisual>();
        vis.bg = bg;
        vis.label = label;
        vis.tmp = tmp;
        vis.outline = outline;
        vis.fillOff = fillOff;
        vis.fillOn = fillOn;
        vis.inkOff = inkOff;
        vis.inkOn = inkOn;
        vis.lineOff = lineOff;
        vis.lineOn = lineOn;
        vis.baseScale = vis.transform.localScale;
        if (vis.baseScale.sqrMagnitude < 0.01f)
            vis.baseScale = Vector3.one;
        btn.transition = Selectable.Transition.None;
        vis.Apply();
        return vis;
    }

    public DialogButtonVisual WithoutGrow()
    {
        hoverScale = 1f;
        growOutline = false;
        Apply();
        return this;
    }

    public DialogButtonVisual WithStrongFocus()
    {
        hoverScale = 1.02f;
        growOutline = true;
        outlineOnDist = 2f;
        Apply();
        return this;
    }

    public void Refresh()
    {
        Apply();
    }

    public void OnSelect(BaseEventData eventData)
    {
        selected = true;
        Apply();
    }

    public void OnDeselect(BaseEventData eventData)
    {
        selected = false;
        Apply();
    }

    public void OnPointerEnter(PointerEventData eventData)
    {
        if (!hovering)
            UiButtonClickSfx.PlayHover();
        hovering = true;
        Apply();
        if (EventSystem.current != null)
            EventSystem.current.SetSelectedGameObject(gameObject);
    }

    public void OnPointerExit(PointerEventData eventData)
    {
        hovering = false;
        pressed = false;
        Apply();
    }

    public void OnPointerDown(PointerEventData eventData)
    {
        pressed = true;
        Apply();
    }

    public void OnPointerUp(PointerEventData eventData)
    {
        pressed = false;
        Apply();
    }

    void Apply()
    {
        bool on = hovering || selected;
        if (bg != null)
        {
            Color fill = fillOff;
            if (pressed)
                fill = Color.Lerp(fillOff, new Color(0.35f, 0.22f, 0f), 0.28f);
            else if (on)
                fill = fillOn;
            bg.color = fill;
        }
        if (label != null)
            label.color = on ? inkOn : inkOff;
        if (tmp != null)
        {
            tmp.color = on ? inkOn : inkOff;
            tmp.faceColor = Color.white;
        }
        if (outline != null)
        {
            outline.effectColor = on ? lineOn : lineOff;
            float d = on && growOutline ? outlineOnDist : 1.2f;
            outline.effectDistance = new Vector2(d, -d);
        }
        transform.DOKill();
        float s = pressed ? 0.98f : (on ? hoverScale : 1f);
        transform.DOScale(baseScale * s, 0.1f).SetEase(Ease.OutQuad).SetUpdate(true);
    }
}
