using UnityEngine;
using UnityEngine.UI; // 用于显示倒计时（可选）
using TMPro;
using DG.Tweening;
public class TimerManager : MonoBehaviour
{
    public float timeLimit = 300f; // 5分钟 = 300秒
    public float timeLeft;
    public bool levelActive = false;
    private bool isCountdown = false;
    public TextMeshProUGUI timerText;
    private Vector3 originalScale;
    public float interval = 1f;        // 每次循环间隔1秒
    public float animationDuration = 0.5f; // 动画时长
    public static TimerManager Instance;

    /// <summary>第三章用矩形条时隐藏经典数字；其它章节保持原样。</summary>
    bool classicTextForcedHidden;

    void Awake()
    {
        Instance = this;
    }

    /// <summary>仅第三章调用：隐藏/恢复场景里绑定的 timerText，不影响计时逻辑。</summary>
    public void SetClassicTimerTextVisible(bool visible)
    {
        classicTextForcedHidden = !visible;
        if (timerText == null) return;
        if (!visible)
        {
            timerText.color = new Color(timerText.color.r, timerText.color.g, timerText.color.b, 0f);
            DOTween.Kill(timerText);
            DOTween.Kill(timerText.transform);
        }
        else if (!levelActive)
        {
            timerText.color = new Color(1f, 0f, 0f, 0f);
        }
    }

    bool UseChapter3Bar => Chapter3TimedClearMode.Active || classicTextForcedHidden;

    void Update()
    {
        if (!levelActive) return;

        timeLeft -= Time.deltaTime;

        // 第三章：数字倒计时交给 Chapter3TimerBar，这里不改 timerText、不播旧抖动
        if (!UseChapter3Bar && timerText != null)
        {
            timerText.text = Mathf.CeilToInt(timeLeft).ToString();
        }

        if (timeLeft < 9f && !isCountdown)
        {
            isCountdown = true;
            MainManager.CountdownMusic();
            if (!UseChapter3Bar && timerText != null)
            {
                timerText.color = Color.red;
                PlayShakeAnimation();
            }
        }
        if (timeLeft <= 0f)
        {
            levelActive = false;
            OnTimeOut();
        }
    }
    void PlayShakeAnimation()
    {
        if (!levelActive) return;
        if (UseChapter3Bar || timerText == null) return;
        if(timeLeft<1){
            timerText.DOColor(new Color(1f, 0f, 0f, 0f), 0.5f);
            return;
        }
        RectTransform rectTransform = timerText.GetComponent<RectTransform>();
        originalScale = rectTransform.localScale;
        Sequence seq = DOTween.Sequence();
        seq.SetUpdate(false);
        Vector3 enlargedScale = originalScale * 1.5f;

        // 1. 放大
        seq.Append(rectTransform.DOScale(enlargedScale, animationDuration * 0.2f).SetEase(Ease.OutBack));

        // 2. 左右晃动
        seq.Append(rectTransform.DOAnchorPosX(rectTransform.anchoredPosition.x + 20f, animationDuration * 0.1f).SetEase(Ease.InOutSine));
        seq.Append(rectTransform.DOAnchorPosX(rectTransform.anchoredPosition.x - 20f, animationDuration * 0.1f).SetEase(Ease.InOutSine));
        seq.Append(rectTransform.DOAnchorPosX(rectTransform.anchoredPosition.x, animationDuration * 0.1f).SetEase(Ease.InOutSine));

        // 3. 缩回原样
        seq.Append(rectTransform.DOScale(originalScale, animationDuration * 0.2f).SetEase(Ease.InBack));

        // 4. 等间隔后递归循环
        seq.AppendInterval(interval - animationDuration);
        seq.OnComplete(() =>
        {
            PlayShakeAnimation();
        });
    }
    public void PauseGame()
    {
        Time.timeScale = 0f;
        // 此时动画也会自动暂停
    }

    public void ResumeGame()
    {
        Time.timeScale = 1f;
        // 动画继续
    }
    public void StartTimer()
    {
        timeLeft = timeLimit;
        levelActive = true;
        isCountdown=false;
        if (timerText != null && !UseChapter3Bar)
            timerText.color = new Color(1f, 1f, 1f, 1f);
    }

    public void StopTimer()
    {
        levelActive = false;
        if (timerText != null)
            timerText.color = new Color(1f, 0f, 0f, 0f);
    }

    public void OnTimeOut()
    {
        MainManager.ile.Defeat();
        
        // 调用你的失败逻辑，比如 UIManager.Show("FailPanel") 或 LevelManager.GameOver()
    }
}
