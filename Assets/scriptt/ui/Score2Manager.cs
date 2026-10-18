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
    private bool pendingVictory;

    void Awake()
    {
        Instance = this;
        HideLegacyScoreText();
    }

    public void resetScore()
    {
        if (scoreTween != null && scoreTween.IsActive())
            scoreTween.Kill();

        displayScore = 0;
        targetScore = 0;
        pendingVictory = false;
        CubeParticleBurstFx.ResetVictoryBurst();
        LevelClearPass.Reset();
        if (!(RoguelikeMap.ActiveEncounter && !RoguelikeMap.IsFirstEncounter))
            GoldWallet.BeginRun();
        HideLegacyScoreText();
        SkillLoadout.CommitForPlay();
        UpdateScoreUI();
        ClearFogScatterVideo.ResetProgress();
        GameUtils.ApplyLandingBounceFromScore(PlayerController.Instance);
    }

    /// <summary>通关分数换成金币时 HUD 归零。飞出金额须在调用前已经读走。</summary>
    public void ZeroHudForGoldConvert()
    {
        if (scoreTween != null && scoreTween.IsActive())
            scoreTween.Kill();
        displayScore = 0;
        targetScore = 0;
        HideLegacyScoreText();
        UpdateScoreUI();
    }

    /// <summary>第二章下一小节：清本节分，不重置金币/技能。</summary>
    public void BeginNextSection()
    {
        if (scoreTween != null && scoreTween.IsActive())
            scoreTween.Kill();
        displayScore = 0;
        targetScore = 0;
        pendingVictory = false;
        CubeParticleBurstFx.ResetVictoryBurst();
        LevelClearPass.Reset();
        HideLegacyScoreText();
        UpdateScoreUI();
        GameUtils.ApplyLandingBounceFromScore(PlayerController.Instance);
    }

    public void ClearPendingVictory()
    {
        pendingVictory = false;
    }

    /// <summary>UI 显示分（达线后可加到过关分+200）。</summary>
    public int getScore()
    {
        return displayScore;
    }

    /// <summary>已结算累计分（达线后可超过过关分）。</summary>
    public int LogicalScore => targetScore;

    public bool HasPendingVictory => pendingVictory;

    /// <summary>飞分落地前就能判断这次加分会不会过关。</summary>
    public static bool WouldReachGoal(int add)
    {
        if (EndlessMode.Active) return false;
        if (LevelClearPass.BlocksScoreVictory) return false;
        if (StatusContant.FLAG == 2 || StatusContant.UPDATEFLAG == 2) return true;
        Score2Manager inst = Instance;
        if (inst == null) return false;
        if (inst.pendingVictory) return true;
        int goal = LevelGoalUtil.GetTargetScore();
        if (goal <= 0) return false;
        return inst.targetScore + Mathf.Max(0, add) >= goal;
    }

    /// <summary>通关爆炸剩余块：FLAG 已锁仍要加分；HUD 用独立时间，避免卡在暂停上。</summary>
    public void AddScore(int value, bool allowDuringVictory = false, bool animate = true)
    {
        if (value == 0) return;
        if (Level1.IsTutorialFlowActive || Level1.IsClearTutorialRunning)
            return;
        if (!allowDuringVictory && (StatusContant.FLAG == 2 || StatusContant.UPDATEFLAG == 2))
            return;

        int before = targetScore;
        try
        {
            if (value < 0 && targetScore + value < 0)
                value = -targetScore;
            if (value == 0)
                return;

            if (Level2StageReveal.CapsScoreUntilSecondRow)
            {
                int room = Level2StageReveal.ActiveScoreCap - targetScore;
                if (room <= 0)
                    return;
                if (value > room)
                    value = room;
            }

            if (allowDuringVictory)
            {
                int next = CapScore(targetScore + value);
                if (next == targetScore)
                {
                    UpdateScoreUI();
                    return;
                }
                targetScore = next;
                if (animate)
                    AnimateDisplayTo(targetScore, unscaled: true, duration: 0.18f);
                else
                    UpdateScoreUI();
                return;
            }

            // 无限模式：只累加，不封顶、不通关
            if (EndlessMode.Active)
            {
                targetScore = Mathf.Max(0, targetScore + value);
                AnimateDisplayTo(targetScore);
                ClearFogScatterVideo.SyncFromScore(targetScore);
                GameUtils.ApplyLandingBounceFromScore(PlayerController.Instance);
                return;
            }

            // 消除次数通关：分数只按规则累加，不封顶、不靠得分过关
            if (LevelClearPass.BlocksScoreVictory)
            {
                targetScore = Mathf.Max(0, targetScore + value);
                AnimateDisplayTo(targetScore);
                ClearFogScatterVideo.SyncFromScore(targetScore);
                GameUtils.ApplyLandingBounceFromScore(PlayerController.Instance);
                return;
            }

            int goal = LevelGoalUtil.GetTargetScore();
            targetScore = CapScore(targetScore + value);

            bool reachedGoal = goal > 0 && targetScore >= goal;
            if (reachedGoal)
                pendingVictory = true;

            ClearFogScatterVideo.SyncFromScore(targetScore);
            Level1.NotifyScoreChanged(targetScore);

            AnimateDisplayTo(targetScore);
            GameUtils.ApplyLandingBounceFromScore(PlayerController.Instance);
        }
        finally
        {
            NotifyScoreDeduct(before);
            int gained = targetScore - before;
            if (gained > 0)
                HighlightRecorder.NoteScore(gained);
        }
    }

    void NotifyScoreDeduct(int before)
    {
        int lost = before - targetScore;
        if (lost <= 0)
            return;
        MitBitSfxRuntime.PlayScoreDeduct();
    }

    static int CapScore(int score)
    {
        if (score < 0)
            score = 0;
        int cap = LevelGoalUtil.GetScoreCap();
        if (cap <= 0)
            return score;
        return score > cap ? cap : score;
    }

    /// <summary>飞分前把 HUD 钉到已结算总分，避免还在 tween 时读到半截。</summary>
    public void SnapDisplayToLogical()
    {
        if (scoreTween != null && scoreTween.IsActive())
            scoreTween.Kill();
        displayScore = targetScore;
        UpdateScoreUI();
    }

    void AnimateDisplayTo(int endScore, bool unscaled = false, float duration = -1f)
    {
        if (scoreTween != null && scoreTween.IsActive())
            scoreTween.Kill();

        float dur = duration > 0f ? duration : animDuration;
        int startScore = displayScore;
        scoreTween = DOTween.To(() => startScore, x =>
            {
                displayScore = x;
                UpdateScoreUI();
            }, endScore, dur)
            .SetEase(ease)
            .OnComplete(() =>
            {
                displayScore = endScore;
                UpdateScoreUI();
            });
        if (unscaled)
            scoreTween.SetUpdate(true);

        PulseScoreText(unscaled);
    }

    void PulseScoreText(bool unscaled = false)
    {
        if (!HasScoreText()) return;
        Tween t = scoreText.transform
            .DOScale(1.2f, 0.1f)
            .OnComplete(() =>
            {
                if (HasScoreText())
                    scoreText.transform.DOScale(1f, 0.1f).SetUpdate(unscaled);
            });
        if (unscaled)
            t.SetUpdate(true);
    }

    /// <summary>等本次消除方块回收后再通关，避免最后一行被 FLAG 挡掉。</summary>
    public void FlushPendingVictory()
    {
        if (HintOverlayAudio.IsHolding)
            return;
        if (Level2StageReveal.ShouldHoldVictory)
            return;
        if (Chapter2SectionComplete.IsOpen || Chapter2UpgradeUi.IsOpen)
        {
            pendingVictory = false;
            return;
        }
        if (!pendingVictory)
            return;
        pendingVictory = false;
        HouseSupplyUi.CancelForVictory();
        SnapDisplayToLogical();
        int goal = LevelGoalUtil.GetTargetScore();
        TriggerGoalVictory(goal > 0 ? goal : targetScore);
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
        return false;
    }

    void UpdateScoreUI()
    {
        HideLegacyScoreText();

        LevelScorePanel.EnsureVisible();
        LevelScorePanel.Instance?.Refresh();
    }

    void HideLegacyScoreText()
    {
        if (scoreText == null)
            return;
        if (scoreText.gameObject.activeSelf)
            scoreText.gameObject.SetActive(false);
        Transform p = scoreText.transform.parent;
        if (p != null && p != transform && p.childCount <= 2)
            p.gameObject.SetActive(false);
    }
}
