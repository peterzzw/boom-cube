using UnityEngine;
using DG.Tweening;
using UnityEngine.UI;

public class SlowBorderPowerController : MonoBehaviour
{
    public static SlowBorderPowerController Instance;
    /// <summary>测试关闭：四周边框收窄/脉冲动画先不播。</summary>
    public static bool AnimationsEnabled = false;

    public RectTransform top;
    public RectTransform bottom;
    public RectTransform left;
    public RectTransform right;

    Tween tween;
    public float startScale = 1f;
    public float endScale = 1.05f;

    Tween scaleTween;
    public int status = 1;

    const float NarrowOffset = 28f;
    const float MinDuration = 0.35f;
    /// <summary>边框收窄结束时音乐保留的音量倍率。</summary>
    const float QuietVolumeScale = 0.2f;

    void Awake()
    {
        Instance = this;
        transform.localScale = Vector3.one * startScale;
        gameObject.SetActive(false);
    }

    public void ForceEndSlowTime()
    {
        status = 1;
        tween?.Kill();
        tween = null;
        scaleTween?.Kill();
        scaleTween = null;
        DOTween.Kill("ClearBorderPulse");

        gameObject.SetActive(false);

        DOTween.Kill("PitchTween");
        AtmosphereProxy.SetTracksPitch(1f);
        AtmosphereProxy.RestoreMasterVolume(0.35f);

        StatusContant.down1_speed = StatusContant.down1_speedTemp;
        StatusContant.down2_speed = StatusContant.down2_speedTemp;
    }

    public void SetColor(Color color)
    {
        if (!AnimationsEnabled) return;
        if (top == null || bottom == null || left == null || right == null) return;
        top.GetComponent<Image>().color = color;
        bottom.GetComponent<Image>().color = color;
        left.GetComponent<Image>().color = color;
        right.GetComponent<Image>().color = color;
    }

    /// <summary>消行时短促边框缩放脉冲（不触发慢动作收窄）。</summary>
    public void PulseReact(float peakScale, float duration)
    {
        if (!AnimationsEnabled) return;
        peakScale = Mathf.Clamp(peakScale, 1.01f, 1.15f);
        duration = Mathf.Max(0.1f, duration);
        bool wasActive = gameObject.activeSelf;
        if (!wasActive)
            gameObject.SetActive(true);

        scaleTween?.Kill();
        transform.localScale = Vector3.one * startScale;
        scaleTween = DOTween.Sequence()
            .SetUpdate(true)
            .SetId("ClearBorderPulse")
            .Append(transform.DOScale(peakScale, duration * 0.35f).SetEase(Ease.OutQuad))
            .Append(transform.DOScale(startScale, duration * 0.65f).SetEase(Ease.InOutSine))
            .OnComplete(() =>
            {
                if (!wasActive && status != 2)
                    gameObject.SetActive(false);
            });
    }

    public void Play(float duration)
    {
        if (!AnimationsEnabled) return;
        if (StatusContant.UPDATEFLAG == 2)
            return;

        duration = Mathf.Max(MinDuration, duration);
        status = 2;

        bool wasHidden = !gameObject.activeSelf;
        gameObject.SetActive(true);

        Vector2 topEnd = new Vector2(0f, NarrowOffset);
        Vector2 bottomEnd = new Vector2(0f, -NarrowOffset);
        Vector2 leftEnd = new Vector2(-NarrowOffset, 0f);
        Vector2 rightEnd = new Vector2(NarrowOffset, 0f);

        bool restartFromEdge = wasHidden || tween == null || !tween.IsActive();
        if (restartFromEdge)
        {
            top.anchoredPosition = Vector2.zero;
            bottom.anchoredPosition = Vector2.zero;
            left.anchoredPosition = Vector2.zero;
            right.anchoredPosition = Vector2.zero;
            FadeBordersIn();
        }

        // 与边框同步：音量慢慢降到 QuietVolumeScale
        AtmosphereProxy.FadeMasterVolume(QuietVolumeScale, duration);

        tween?.Kill(false);

        tween = DOTween.Sequence()
            .SetUpdate(true)
            .SetLink(gameObject, LinkBehaviour.KillOnDisable)
            .Join(top.DOAnchorPos(topEnd, duration).SetEase(Ease.InOutSine).SetUpdate(true))
            .Join(bottom.DOAnchorPos(bottomEnd, duration).SetEase(Ease.InOutSine).SetUpdate(true))
            .Join(left.DOAnchorPos(leftEnd, duration).SetEase(Ease.InOutSine).SetUpdate(true))
            .Join(right.DOAnchorPos(rightEnd, duration).SetEase(Ease.InOutSine).SetUpdate(true))
            .OnComplete(() =>
            {
                status = 1;
                gameObject.SetActive(false);
                tween = null;
                AtmosphereProxy.RestoreMasterVolume(0.45f);
            });
    }

    void FadeBordersIn()
    {
        Image[] images =
        {
            top.GetComponent<Image>(),
            bottom.GetComponent<Image>(),
            left.GetComponent<Image>(),
            right.GetComponent<Image>()
        };
        for (int i = 0; i < images.Length; i++)
        {
            Image img = images[i];
            if (img == null) continue;
            Color c = img.color;
            float targetA = c.a > 0.01f ? c.a : 1f;
            c.a = 0f;
            img.color = c;
            img.DOKill();
            img.DOFade(targetA, 0.25f).SetEase(Ease.OutSine).SetUpdate(true);
        }
    }
}
