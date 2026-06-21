using UnityEngine;
using DG.Tweening;
using UnityEngine.UI;
public class SlowBorderController : MonoBehaviour
{
    public static SlowBorderController Instance;
    public RectTransform top;
    public RectTransform bottom;
    public RectTransform left;
    public RectTransform right;
    public Image dialog;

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
    public void FadeInImage(float targetAlpha = 0.5f, float duration = 0.5f)
    {
        // 取当前颜色
        Color c = dialog.color;
        c.a = 0f;
        dialog.color = c;

        // 防止叠加
        dialog.DOKill();

        dialog.DOFade(targetAlpha, duration)
            .SetEase(Ease.OutCubic)
            .SetUpdate(true);
    }
    public void Play(int num)
    {
        if (StatusContant.UPDATEFLAG==2)
        {
            return;
        }
        status=2;
        float duration = num*5f;
        // float duration = 5f;
        StatusContant.down1_speed = 0.01f;
        StatusContant.down2_speed = 50;
        AtmosphereProxy.SetTracksPitch(.5f);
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
        FadeInImage();
        tween?.Kill();

        float screenW = ((RectTransform)transform).rect.width;
        float screenH = ((RectTransform)transform).rect.height;

        // 初始位置（贴边）
        top.anchoredPosition = Vector2.zero;
        bottom.anchoredPosition = Vector2.zero;
        left.anchoredPosition = Vector2.zero;
        right.anchoredPosition = Vector2.zero;

        float offset =40f; // 扩散像素距离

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
                AtmosphereProxy.SetTracksPitch(1f);
                StatusContant.down1_speed = StatusContant.down1_speedTemp;
            });
        // DOVirtual.DelayedCall(duration/3*2, () =>
        // {
            
        // });  
    }
}
