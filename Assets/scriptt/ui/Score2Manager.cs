using UnityEngine;
using TMPro;
using DG.Tweening;

public class Score2Manager : MonoBehaviour
{
    public static Score2Manager Instance;

    [Header("UI")]
    public TextMeshProUGUI scoreText;

    [Header("参数")]
    public float animDuration = 0.3f;
    public Ease ease = Ease.OutCubic;

    private int displayScore = 0;
    private int targetScore = 0;

    private Tween scoreTween;

    void Awake()
    {
        Instance = this;
    }

    public void resetScore()
    {
        if (scoreTween != null && scoreTween.IsActive())
            scoreTween.Kill();

        displayScore = 0;
        targetScore = 0;
        UpdateScoreUI();
    }

    public int getScore()
    {
        return displayScore;
    }

    public void AddScore(int value)
    {
        targetScore += value;

        if (scoreTween != null && scoreTween.IsActive())
            scoreTween.Kill();

        int startScore = displayScore;
        int endScore = targetScore;

        scoreTween = DOTween.To(() => startScore, x =>
        {
            displayScore = x;
            UpdateScoreUI();
        }, endScore, animDuration)
        .SetEase(ease);

        if (HasScoreText())
        {
            scoreText.transform
                .DOScale(1.2f, 0.1f)
                .OnComplete(() =>
                {
                    if (HasScoreText())
                        scoreText.transform.DOScale(1f, 0.1f);
                });
        }
    }

    bool HasScoreText()
    {
        return scoreText != null;
    }

    void UpdateScoreUI()
    {
        if (HasScoreText())
            scoreText.text = displayScore.ToString();

        LevelScorePanel.Instance?.Refresh();
    }
}
