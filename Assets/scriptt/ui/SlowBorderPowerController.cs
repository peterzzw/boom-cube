using UnityEngine;
using DG.Tweening;
using UnityEngine.UI;
public class SlowBorderPowerController : MonoBehaviour
{
    public static SlowBorderPowerController Instance;
    public RectTransform top;
    public RectTransform bottom;
    public RectTransform left;
    public RectTransform right;

    Tween tween;
    public float startScale = 1f;
    public float endScale = 1.05f;

    Tween scaleTween;
    public int status = 1;

    void Awake()
    {
        Instance = this;
        transform.localScale = Vector3.one * startScale;
        gameObject.SetActive(false);
        
    }
    public void ForceEndSlowTime()
    {
        status=1;
        // 1️⃣ 停止边框动画
        tween?.Kill();
        tween = null;

        // 2️⃣ 立刻隐藏蒙层
        gameObject.SetActive(false);

        // 3️⃣ 恢复音高（瞬间）
        DOTween.Kill("PitchTween");
        AtmosphereProxy.SetTracksPitch(1f);

        // 4️⃣ 恢复下落速度
        StatusContant.down1_speed = StatusContant.down1_speedTemp;
        StatusContant.down2_speed = StatusContant.down2_speedTemp;
    }
    public void SetColor(Color color)
    {
        top.GetComponent<Image>().color = color;
        bottom.GetComponent<Image>().color = color;
        left.GetComponent<Image>().color = color;
        right.GetComponent<Image>().color = color;
    }
    public void Play(float duration)
    {
        if (StatusContant.UPDATEFLAG==2)
        {
            return;
        }
        status=2;
        // float duration = 5f;
        // float pitch = 1f;
        // DOTween.Kill("PitchTween");

        // DOTween.To(
        //     () => pitch,
        //     x =>
        //     {
        //         pitch = x;
        //         AtmosphereProxy.SetTracksPitch(pitch);
        //     },
        //     0.5f,   // 目标值
        //     0.2f    // 过渡时间
        // )
        // .SetEase(Ease.OutCubic)
        // .SetId("PitchTween")
        // .SetUpdate(true);
        gameObject.SetActive(true);
        tween?.Kill();

        float screenW = ((RectTransform)transform).rect.width;
        float screenH = ((RectTransform)transform).rect.height;

        // 初始位置（贴边）
        top.anchoredPosition = Vector2.zero;
        bottom.anchoredPosition = Vector2.zero;
        left.anchoredPosition = Vector2.zero;
        right.anchoredPosition = Vector2.zero;

        float offset =20f; // 扩散像素距离

        tween = DOTween.Sequence()
            .SetUpdate(true)
            .SetEase(Ease.Linear)
            .Join(top.DOAnchorPosY(top.anchoredPosition.y + offset, duration))
            .Join(bottom.DOAnchorPosY(bottom.anchoredPosition.y - offset, duration))
            .Join(left.DOAnchorPosX(left.anchoredPosition.x - offset, duration))
            .Join(right.DOAnchorPosX(right.anchoredPosition.x + offset, duration))
            .OnComplete(() =>
            {
                status=1;
                gameObject.SetActive(false);
            });
        // DOVirtual.DelayedCall(duration/3*2, () =>
        // {
            
        // });  
    }
}
