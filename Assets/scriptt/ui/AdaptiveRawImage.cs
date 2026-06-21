using UnityEngine;
using UnityEngine.UI;

[RequireComponent(typeof(RawImage))]
public class AdaptiveRawImage : MonoBehaviour
{
    [Range(0.1f, 1f)]
    public float heightRatio = 0.8f;

    private RectTransform rect;
    private RectTransform parentRect;
    private RawImage rawImage;

    void Start()
    {
        rect = GetComponent<RectTransform>();
        rawImage = GetComponent<RawImage>();
        parentRect = rect.parent as RectTransform;

        ApplySize();
    }

    void ApplySize()
    {
        if (parentRect == null)
        {
            Debug.LogError("父节点不是 RectTransform");
            return;
        }

        if (rawImage.texture == null)
        {
            Debug.LogWarning("RawImage 没有 Texture");
            return;
        }

        // 1️⃣ 父节点高度
        float parentHeight = parentRect.rect.height;

        // 2️⃣ 目标高度 = 父高度 × 80%
        float targetHeight = parentHeight * heightRatio;

        // 3️⃣ 图片宽高比
        float aspect =
            (float)rawImage.texture.width / rawImage.texture.height;

        // 4️⃣ 目标宽度
        float targetWidth = targetHeight * aspect;

        // 5️⃣ 设置尺寸
        rect.SetSizeWithCurrentAnchors(
            RectTransform.Axis.Vertical, targetHeight);

        rect.SetSizeWithCurrentAnchors(
            RectTransform.Axis.Horizontal, targetWidth);
    }
}
