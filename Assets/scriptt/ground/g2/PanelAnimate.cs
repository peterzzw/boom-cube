using UnityEngine;
using DG.Tweening;

public class PanelAnimate : MonoBehaviour
{
    private Material mat;
    private Vector3 originalScale;
    private Color originalColor;

    void  Awake()
    {
        Renderer renderer = GetComponent<Renderer>();
        if (renderer != null)
        {
            mat = renderer.material;
            originalColor = mat.color;
        }
        Vector3 temp = new Vector3();
        temp.x = transform.localScale.x;
        temp.y = transform.localScale.y;
        temp.z = transform.localScale.z;
        originalScale =temp;
    }
    private Color GetRandomBrightColor()
    {
        Color[] colors = new Color[]
        {
            new Color(1f, 0f, 0f),   // 红色
            new Color(0f, 0f, 1f),   // 蓝色
            new Color(1f, 1f, 0f),   // 黄色
            new Color(1f, 0f, 1f),   // 品红
            new Color(0f, 1f, 1f)    // 青色
        };

        int index = Random.Range(0, colors.Length);
        return colors[index];
    }
    public void Play()
    {
        transform.rotation = Quaternion.Euler(
            0, 
            Random.Range(0f, 360f), 
            0
        );
        // 先还原
        transform.localScale = originalScale;
        if (mat != null) mat.color = GetRandomBrightColor();

        // 停止已有动画
        transform.DOKill();
        if (mat != null) mat.DOKill();

        // 执行缩放和颜色动画
        transform.DOScale(originalScale * 0.5f, 1f);  // 缩小一半
        if (mat != null)
        {
            Color targetColor = new Color(0f / 255f, 0f / 255f, 0f / 255f);
            mat.DOColor(targetColor, 1f);  // 1秒变色
        }
    }
}
