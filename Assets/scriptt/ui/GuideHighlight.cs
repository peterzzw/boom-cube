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
    const float MaskEdgeBleed = 2f;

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

        hole.sizeDelta = holeSize + padding;
        hole.localPosition = bounds.center;

        float canvasW = maskRoot.rect.width;
        float canvasH = maskRoot.rect.height;

        float holeLeft = hole.localPosition.x - hole.sizeDelta.x / 2f;
        float holeRight = hole.localPosition.x + hole.sizeDelta.x / 2f;
        float holeTop = hole.localPosition.y + hole.sizeDelta.y / 2f;
        float holeBottom = hole.localPosition.y - hole.sizeDelta.y / 2f;
        float holeCenterX = (holeLeft + holeRight) / 2f;
        float holeWidth = holeRight - holeLeft;

        float topHeight = Mathf.Max(0f, canvasH / 2f - holeTop);
        maskTop.sizeDelta = new Vector2(holeWidth + MaskEdgeBleed, topHeight + MaskEdgeBleed);
        maskTop.localPosition = new Vector3(holeCenterX, holeTop + topHeight / 2f, 0f);

        float bottomHeight = Mathf.Max(0f, holeBottom + canvasH / 2f);
        maskBottom.sizeDelta = new Vector2(holeWidth + MaskEdgeBleed, bottomHeight + MaskEdgeBleed);
        maskBottom.localPosition = new Vector3(holeCenterX, holeBottom - bottomHeight / 2f, 0f);

        float leftWidth = Mathf.Max(0f, holeLeft + canvasW / 2f);
        maskLeft.sizeDelta = new Vector2(leftWidth + MaskEdgeBleed, canvasH + MaskEdgeBleed);
        maskLeft.localPosition = new Vector3(holeLeft - leftWidth / 2f, 0f, 0f);

        float rightWidth = Mathf.Max(0f, canvasW / 2f - holeRight);
        maskRight.sizeDelta = new Vector2(rightWidth + MaskEdgeBleed, canvasH + MaskEdgeBleed);
        maskRight.localPosition = new Vector3(holeRight + rightWidth / 2f, 0f, 0f);
    }
}