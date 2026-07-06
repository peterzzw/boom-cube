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
    public void initSatr()
    {
        index = 0;
        Canvas.ForceUpdateCanvases();
        SwitchTarget();
    }
    public void SwitchTarget()
    {
        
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
    public void UpdateMask()
    {
        // 1️⃣ 设置 hole 尺寸
        hole.sizeDelta = target.sizeDelta + padding;

        // 2️⃣ 设置 hole 位置（精确对齐 target，不管 Anchor/Pivot）
        Vector3 targetCenter = target.TransformPoint(target.rect.center);
        hole.localPosition = hole.parent.InverseTransformPoint(targetCenter);

        // 3️⃣ 获取 Canvas 尺寸（假设遮罩父节点是 Canvas 或满屏 Panel）
        RectTransform canvasRect = hole.parent as RectTransform;
        float canvasW = canvasRect.rect.width;
        float canvasH = canvasRect.rect.height;

        // 4️⃣ Hole 的局部边界
        float holeLeft = hole.localPosition.x - hole.sizeDelta.x / 2;
        float holeRight = hole.localPosition.x + hole.sizeDelta.x / 2;
        float holeTop = hole.localPosition.y + hole.sizeDelta.y / 2;
        float holeBottom = hole.localPosition.y - hole.sizeDelta.y / 2;

        // 5️⃣ Top 遮罩
        float topHeight = canvasH / 2 - holeTop;
        maskTop.sizeDelta = new Vector2(canvasW, topHeight);
        maskTop.localPosition = new Vector3(0, holeTop + topHeight / 2, 0);

        // 6️⃣ Bottom 遮罩
         float bottomHeight = holeBottom + (canvasH / 2);
        maskBottom.sizeDelta = new Vector2(canvasW, bottomHeight);
        maskBottom.localPosition = new Vector3(0, holeBottom - bottomHeight / 2, 0);

        // 7️⃣ Left 遮罩
        float leftWidth = holeLeft + canvasW / 2;
        maskLeft.sizeDelta = new Vector2(leftWidth, canvasH);
        maskLeft.localPosition = new Vector3(holeLeft - leftWidth / 2, 0, 0);

        // 8️⃣ Right 遮罩
        float rightWidth = canvasW / 2 - holeRight;
        maskRight.sizeDelta = new Vector2(rightWidth, canvasH);
        maskRight.localPosition = new Vector3(holeRight + rightWidth / 2, 0, 0);
    }
}