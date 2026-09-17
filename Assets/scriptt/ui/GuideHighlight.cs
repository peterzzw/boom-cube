using UnityEngine;
using System.Collections.Generic;
using UnityEngine.UI;
using TMPro;
[ExecuteAlways]
public class GuideHighlight : MonoBehaviour
{
    [Header("目标 Panel（高亮对象）")]
    public RectTransform target;
    public List<RectTransform> targetList;
    public int index=0;
    [Header("Hole 与遮罩")]
    public RectTransform hole;
    public RectTransform maskTop;
    public RectTransform maskBottom;
    public RectTransform maskLeft;
    public RectTransform maskRight;

    [Header("额外空隙")]
    public Vector2 padding = new Vector2(10, 10);

    private RectTransform canvasRect;
    public List<TextMeshProUGUI> tishiTexts;

    void Awake()
    {
        canvasRect = GetComponent<RectTransform>();
        // UpdateMask();
    }

    void OnValidate()
    {
        // 编辑器中也能实时更新
        if (canvasRect == null)
            canvasRect = GetComponent<RectTransform>();
        // if (target != null && hole != null && maskTop != null)
            // UpdateMask();
    }
    public void FocusTargetRect(RectTransform newTarget)
    {
        if (newTarget == null)
            return;

        target = newTarget;
        Canvas.ForceUpdateCanvases();
        UpdateMask();
    }

    public void initSatr()
    {
        index = 0;
        Canvas.ForceUpdateCanvases();
        SwitchTarget();
    }
    public void SwitchTarget()
    {
        
        if (targetList == null || targetList.Count == 0)
        {
            Debug.LogWarning("[GuideHighlight] targetList 为空");
            return;
        }
        if (index < 0 || index >= targetList.Count)
            index = 0;
        target = targetList[index];
        UpdateMask(); // 直接复用 FocusTarget
        showText();
        index++;
    }
    public void showText()
    {
        for (int i = 0; i < tishiTexts.Count; i++)
        {
            if (i==index)
            {
                tishiTexts[i].gameObject.SetActive(true);
            }
            else
            {
                tishiTexts[i].gameObject.SetActive(false);
            }
            
        }
    }
    static readonly Color MaskColor = new Color(0f, 0f, 0f, 0.72f);
    Color currentMaskColor = MaskColor;
    const float MaskEdgeBleed = 8f;
    static Sprite maskSprite;

    public void UpdateMask()
    {
        if (target == null || hole == null || maskTop == null || maskBottom == null
            || maskLeft == null || maskRight == null)
            return;

        RectTransform maskRoot = hole.parent as RectTransform;
        if (maskRoot == null)
            return;

        Canvas.ForceUpdateCanvases();

        Bounds bounds = RectTransformUtility.CalculateRelativeRectTransformBounds(maskRoot, target);
        ApplyHoleFromLocalBounds(maskRoot, bounds, target);
    }

    /// <summary>把多个 Rect 合成一个挖洞，用于整块按键说明面板。</summary>
    public void FocusUnion(IList<RectTransform> targets)
    {
        if (targets == null || targets.Count == 0)
            return;
        if (hole == null || maskTop == null || maskBottom == null
            || maskLeft == null || maskRight == null)
            return;

        RectTransform maskRoot = hole.parent as RectTransform;
        if (maskRoot == null)
            return;

        Canvas.ForceUpdateCanvases();
        bool any = false;
        Bounds bounds = default;
        RectTransform first = null;
        for (int i = 0; i < targets.Count; i++)
        {
            RectTransform t = targets[i];
            if (t == null || !t.gameObject.activeInHierarchy)
                continue;
            Bounds b = RectTransformUtility.CalculateRelativeRectTransformBounds(maskRoot, t);
            if (!any)
            {
                bounds = b;
                first = t;
                any = true;
            }
            else
                bounds.Encapsulate(b);
        }
        if (!any)
            return;
        target = first;
        ApplyHoleFromLocalBounds(maskRoot, bounds, first);
    }

    void ApplyHoleFromLocalBounds(RectTransform maskRoot, Bounds bounds, RectTransform fallback)
    {
        Vector2 holeSize = bounds.size;
        if (holeSize.x < 1f || holeSize.y < 1f)
        {
            if (fallback == null)
                return;
            Vector2 rectSize = fallback.rect.size;
            Vector3 scale = fallback.lossyScale;
            holeSize = new Vector2(
                Mathf.Abs(rectSize.x * scale.x),
                Mathf.Abs(rectSize.y * scale.y));
        }

        Vector2 paddedSize = holeSize + padding;
        SetCenteredRect(hole, paddedSize, bounds.center);
        ClearHoleOverlay(hole);

        float canvasW = maskRoot.rect.width;
        float canvasH = maskRoot.rect.height;
        float halfW = canvasW * 0.5f;
        float halfH = canvasH * 0.5f;

        float holeLeft = hole.localPosition.x - hole.sizeDelta.x / 2f;
        float holeRight = hole.localPosition.x + hole.sizeDelta.x / 2f;
        float holeTop = hole.localPosition.y + hole.sizeDelta.y / 2f;
        float holeBottom = hole.localPosition.y - hole.sizeDelta.y / 2f;
        float holeCenterY = (holeTop + holeBottom) * 0.5f;
        float holeHeight = Mathf.Max(0f, holeTop - holeBottom);

        // 四块互不重叠：上下通栏，左右只填洞高；外沿多铺一点盖住屏幕缝。
        float topHeight = Mathf.Max(0f, halfH - holeTop) + MaskEdgeBleed;
        SetCenteredRect(maskTop, new Vector2(canvasW + MaskEdgeBleed * 2f, topHeight),
            new Vector3(0f, holeTop + topHeight * 0.5f, 0f));

        float bottomHeight = Mathf.Max(0f, holeBottom + halfH) + MaskEdgeBleed;
        SetCenteredRect(maskBottom, new Vector2(canvasW + MaskEdgeBleed * 2f, bottomHeight),
            new Vector3(0f, holeBottom - bottomHeight * 0.5f, 0f));

        float leftWidth = Mathf.Max(0f, holeLeft + halfW) + MaskEdgeBleed;
        SetCenteredRect(maskLeft, new Vector2(leftWidth, holeHeight),
            new Vector3(holeLeft - leftWidth * 0.5f, holeCenterY, 0f));

        float rightWidth = Mathf.Max(0f, halfW - holeRight) + MaskEdgeBleed;
        SetCenteredRect(maskRight, new Vector2(rightWidth, holeHeight),
            new Vector3(holeRight + rightWidth * 0.5f, holeCenterY, 0f));

        UnifyMaskAppearance();
    }

    public void UnifyMaskAppearance()
    {
        ApplyMaskStyle(maskTop);
        ApplyMaskStyle(maskBottom);
        ApplyMaskStyle(maskLeft);
        ApplyMaskStyle(maskRight);
    }

    public void SetMaskAlpha(float alpha)
    {
        currentMaskColor = new Color(0f, 0f, 0f, Mathf.Clamp01(alpha));
        UnifyMaskAppearance();
    }

    public void ResetMaskColor()
    {
        currentMaskColor = MaskColor;
        UnifyMaskAppearance();
    }

    static void SetCenteredRect(RectTransform rt, Vector2 size, Vector3 localPos)
    {
        if (rt == null)
            return;
        rt.anchorMin = rt.anchorMax = new Vector2(0.5f, 0.5f);
        rt.pivot = new Vector2(0.5f, 0.5f);
        rt.sizeDelta = new Vector2(Mathf.Max(0f, size.x), Mathf.Max(0f, size.y));
        rt.localPosition = localPos;
        rt.localScale = Vector3.one;
        rt.localRotation = Quaternion.identity;
    }

    void ApplyMaskStyle(RectTransform rt)
    {
        if (rt == null)
            return;
        Image img = rt.GetComponent<Image>();
        if (img != null)
        {
            img.sprite = MaskSprite();
            img.type = Image.Type.Simple;
            img.preserveAspect = false;
            img.fillCenter = true;
            img.material = null;
            img.color = currentMaskColor;
            img.raycastTarget = true;
            img.maskable = false;
        }
        Shadow[] shadows = rt.GetComponents<Shadow>();
        for (int i = 0; i < shadows.Length; i++)
        {
            if (shadows[i] != null)
                shadows[i].enabled = false;
        }
        Canvas extra = rt.GetComponent<Canvas>();
        if (extra != null)
            extra.overrideSorting = false;
        CanvasGroup group = rt.GetComponent<CanvasGroup>();
        if (group != null)
        {
            group.alpha = 1f;
            group.blocksRaycasts = true;
        }
    }

    static Sprite MaskSprite()
    {
        if (maskSprite != null)
            return maskSprite;
        Texture2D tex = Texture2D.whiteTexture;
        maskSprite = Sprite.Create(
            tex,
            new Rect(0f, 0f, tex.width, tex.height),
            new Vector2(0.5f, 0.5f),
            100f,
            0,
            SpriteMeshType.FullRect);
        return maskSprite;
    }

    /// <summary>挖洞节点不能自带黑色 Image，否则高亮目标上会叠一层更深的蒙层。</summary>
    static void ClearHoleOverlay(RectTransform hole)
    {
        if (hole == null)
            return;
        Image img = hole.GetComponent<Image>();
        if (img != null)
        {
            img.color = Color.clear;
            img.raycastTarget = false;
        }
    }
}