using UnityEngine;

/// <summary>
/// 第三章「消除次数通关」关卡：本次进度 = 消除方块数 / 10。
/// 第一章/第二章改为目标分通关；本类不再拦得分、也不再靠排数过关。
/// </summary>
public static class LevelClearPass
{
    public const int DefaultTarget = 20;

    static int count;
    static bool pendingVictory;

    public static int Count => count;

    /// <summary>本关是否靠消除排数/次数通关（目前仅第三章未配 targetScore 的限时关）。</summary>
    public static bool UsesClearPassVictory
    {
        get
        {
            if (EndlessMode.Active)
                return false;
            return Chapter3TimedClearMode.UsesClearCountVictory;
        }
    }

    /// <summary>走消除次数通关时，得分 / 能量满格都不触发通关。</summary>
    public static bool BlocksScoreVictory => UsesClearPassVictory;

    public static int GetTarget()
    {
        if (EndlessMode.Active)
            return 0;
        if (ChapterUtil.IsChapter3 && !Chapter3TimedClearMode.UsesClearCountVictory)
            return 0;

        var p = StatusContant.levelConfig?.difficultyObject?.paramsData;
        if (p != null && p.clearTarget > 0)
            return p.clearTarget;

        int levelId = StatusContant.levelConfig != null
            ? StatusContant.levelConfig.levelId
            : StatusContant.levelIndex;
        if (levelId == 10)
            return 20;

        return DefaultTarget;
    }

    public static void Reset()
    {
        count = 0;
        pendingVictory = false;
    }

    public static void OnClearEvent(int rows = 1)
    {
        if (EndlessMode.Active)
            return;
        if (Chapter3TimedClearMode.UsesClearCountVictory)
            return;
        if (!UsesClearPassVictory)
            return;
        if (StatusContant.FLAG == 2 || StatusContant.UPDATEFLAG == 2)
            return;
        if (Level1.IsTutorialFlowActive || Level1.IsClearTutorialRunning)
            return;

        int add = Mathf.Max(0, rows);
        if (add <= 0)
            return;

        count += add;
        LevelScorePanel.EnsureVisible();
        LevelScorePanel.Instance?.Refresh();
        ClearFogScatterVideo.SyncFromLevelProgress();

        int goal = GetTarget();
        if (goal > 0 && count >= goal)
            pendingVictory = true;
    }

    /// <summary>等本次消除 n×m 加完分后再通关，避免最后一行分数被 FLAG 挡掉。</summary>
    public static void FlushPendingVictory()
    {
        if (HintOverlayAudio.IsHolding)
            return;
        if (!pendingVictory)
            return;
        pendingVictory = false;
        int goal = GetTarget();
        TriggerVictory(goal);
    }

    static void TriggerVictory(int goal)
    {
        Debug.Log($"[LevelClearPass] 消除达线 {count}/{goal}，启动通关");
        if (PowerUI.Instance != null)
            PowerUI.Instance.BeginVictory("消除排数");
        else
            VictoryScreenFx.PlayFullVictoryFallback();
    }
}
