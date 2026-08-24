using UnityEngine;

/// <summary>
/// 按「消除次数」通关：每次消除 +1。第二关默认 20 次。
/// 得分仍走 n×m 规则，只用于下方面板与视频进度，不作为这类关的通关条件。
/// </summary>
public static class LevelClearPass
{
    static int count;

    public static int Count => count;

    /// <summary>本关是否靠消除次数通关（配了 clearTarget，或第二关默认 20）。</summary>
    public static bool UsesClearPassVictory
    {
        get
        {
            if (EndlessMode.Active)
                return false;
            if (Chapter3TimedClearMode.UsesClearCountVictory)
                return true;
            if (ChapterUtil.IsChapter3)
                return false;
            return GetTarget() > 0;
        }
    }

    /// <summary>走消除次数通关时，得分只累加、不触发通关。</summary>
    public static bool BlocksScoreVictory => UsesClearPassVictory;

    public static int GetTarget()
    {
        if (EndlessMode.Active)
            return 0;

        var p = StatusContant.levelConfig?.difficultyObject?.paramsData;
        if (p != null && p.clearTarget > 0)
            return p.clearTarget;

        int levelId = StatusContant.levelConfig != null
            ? StatusContant.levelConfig.levelId
            : StatusContant.levelIndex;
        if (levelId == 2)
            return 20;

        return 0;
    }

    public static void Reset()
    {
        count = 0;
    }

    public static void OnClearEvent()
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

        count++;
        LevelScorePanel.EnsureVisible();
        LevelScorePanel.Instance?.Refresh();

        int goal = GetTarget();
        if (goal > 0 && count >= goal)
            TriggerVictory(goal);
    }

    static void TriggerVictory(int goal)
    {
        Debug.Log($"[LevelClearPass] 消除达线 {count}/{goal}，启动通关");
        if (PowerUI.Instance != null)
            PowerUI.Instance.BeginVictory("消除次数");
        else
            VictoryScreenFx.PlayFullVictoryFallback();
    }
}
