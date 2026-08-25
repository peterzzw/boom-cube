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
        LevelClearPass.Reset();
        SkillLoadout.CommitForPlay();
        UpdateScoreUI();
        ClearFogScatterVideo.ResetProgress();
        GameUtils.ApplyLandingBounceFromScore(PlayerController.Instance);
    }

    /// <summary>UI 显示分（不超过过关分）。</summary>
    public int getScore()
    {
        return displayScore;
    }

    /// <summary>已结算累计分（钳制在过关分内）。</summary>
    public int LogicalScore => targetScore;

    public void AddScore(int value)
    {
        if (value == 0) return;
        if (StatusContant.FLAG == 2 || StatusContant.UPDATEFLAG == 2)
            return;
        if (Level1.IsTutorialFlowActive || Level1.IsClearTutorialRunning)
            return;

        // 无限模式：只累加，不封顶、不通关
        if (EndlessMode.Active)
        {
            targetScore += value;
            AnimateDisplayTo(targetScore);
            ClearFogScatterVideo.SyncFromScore(targetScore);
            GameUtils.ApplyLandingBounceFromScore(PlayerController.Instance);
            return;
        }

        // 消除次数通关：分数只按规则累加，不封顶、不靠得分过关
        if (LevelClearPass.BlocksScoreVictory)
        {
            targetScore += value;
            AnimateDisplayTo(targetScore);
            ClearFogScatterVideo.SyncFromScore(targetScore);
            GameUtils.ApplyLandingBounceFromScore(PlayerController.Instance);
            return;
        }

        int goal = LevelGoalUtil.GetTargetScore();
        targetScore += value;

        bool reachedGoal = goal > 0 && targetScore >= goal;
        if (reachedGoal)
            targetScore = goal;

        ClearFogScatterVideo.SyncFromScore(targetScore);

        if (reachedGoal)
        {
            displayScore = goal;
            UpdateScoreUI();
            PulseScoreText();
            GameUtils.ApplyLandingBounceFromScore(PlayerController.Instance);
            TriggerGoalVictory(goal);
            return;
        }

        AnimateDisplayTo(targetScore);
        GameUtils.ApplyLandingBounceFromScore(PlayerController.Instance);
    }

    void AnimateDisplayTo(int endScore)
    {
        if (scoreTween != null && scoreTween.IsActive())
            scoreTween.Kill();

        int startScore = displayScore;
        scoreTween = DOTween.To(() => startScore, x =>
            {
                displayScore = x;
                UpdateScoreUI();
            }, endScore, animDuration)
            .SetEase(ease)
            .OnComplete(() =>
            {
                displayScore = endScore;
                UpdateScoreUI();
            });

        PulseScoreText();
    }

    void PulseScoreText()
    {
        if (!HasScoreText()) return;
        scoreText.transform
            .DOScale(1.2f, 0.1f)
            .OnComplete(() =>
            {
                if (HasScoreText())
                    scoreText.transform.DOScale(1f, 0.1f);
            });
    }

    void TriggerGoalVictory(int goal)
    {
        Debug.Log($"[Score2Manager] 得分达线 {goal}/{goal}，启动通关");
        LevelScorePanel.EnsureVisible();
        UpdateScoreUI();

        if (PowerUI.Instance != null)
        {
            PowerUI.Instance.TryVictoryByTargetScore();
            return;
        }

        // 无 PowerUI 时仍走毛玻璃→炸块→成功界面
        VictoryScreenFx.PlayFullVictoryFallback();
    }

    /// <summary>调试：强制完整通关演出。</summary>
    public void DebugForceClear()
    {
        Debug.Log("[Score2Manager] 调试 → 完整通关");
        if (PowerUI.Instance != null)
            PowerUI.Instance.DebugForceVictory();
        else
            VictoryScreenFx.PlayFullVictoryFallback();
    }

    bool HasScoreText()
    {
        return scoreText != null;
    }

    void UpdateScoreUI()
    {
        int goal = LevelGoalUtil.GetTargetScore();
        int shown = displayScore;
        if (!EndlessMode.Active && !LevelClearPass.BlocksScoreVictory && goal > 0 && shown > goal)
            shown = goal;

        if (HasScoreText())
            scoreText.text = shown.ToString();

        LevelScorePanel.EnsureVisible();
        LevelScorePanel.Instance?.Refresh();
    }
}
