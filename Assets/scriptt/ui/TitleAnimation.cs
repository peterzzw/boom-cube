using UnityEngine;
using DG.Tweening;
using TMPro;

public class TitleAnimation : MonoBehaviour
{
    public RectTransform boomText; // "Boom" 文字的RectTransform
    public RectTransform cubeText; // "Cube" 文字的RectTransform
    public float dropHeight = 800f; // 初始下落高度
    public float dropDuration = 0.8f; // 下落时间
    public float bounceStrength = 0.3f; // 回弹幅度

    void Start()
    {
        // 初始化在屏幕上方
        Vector2 boomStartPos = boomText.anchoredPosition + Vector2.up * dropHeight;
        Vector2 cubeStartPos = cubeText.anchoredPosition + Vector2.up * dropHeight;

        boomText.anchoredPosition = boomStartPos;
        cubeText.anchoredPosition = cubeStartPos;

        // 播放动画
        boomText.DOAnchorPosY(0, dropDuration)
            .SetEase(Ease.OutBounce);

        cubeText.DOAnchorPosY(0, dropDuration)
            .SetDelay(0.2f) // 稍微延迟，让它一个接一个下来
            .SetEase(Ease.OutBounce).OnComplete(()=>{
                UIManager.Instance.HideAlpha("init");
                UIManager.Instance.ShowAdditive("main");
            });
    }
}
