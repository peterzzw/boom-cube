using UnityEngine;

/// <summary>读取本关独立目标总分（JSON <c>paramsData.targetScore</c>）。</summary>
public static class LevelGoalUtil
{
    const int FallbackDefault = 100;

    /// <summary>第一章设计表：关卡 → 目标总分。</summary>
    static readonly int[] Chapter1TargetScores =
    {
        0,
        20,  // 1
        30,  // 2
        40,  // 3
        50,  // 4
        70,  // 5
        90,  // 6
        120, // 7
        150, // 8
        180, // 9
        250  // 10
    };

    public static int GetTargetScore()
    {
        // 无限模式：无过关分，只累计得分
        if (EndlessMode.Active)
            return 0;

        // 第三章限时消除关：不通关看总分，避免误触得分胜利
        if (Chapter3TimedClearMode.BlocksScoreVictory)
            return 0;

        var cfg = StatusContant.levelConfig;
        var p = cfg?.difficultyObject?.paramsData;

        if (p != null && p.targetScore > 0)
            return p.targetScore;

        int levelId = cfg != null ? cfg.levelId : StatusContant.levelIndex;
        int designed = GetChapter1DesignedTarget(levelId);
        if (designed > 0)
            return designed;

        if (p?.segmentCounts != null && p.segmentCounts.Length > 0)
        {
            int sum = 0;
            for (int i = 0; i < p.segmentCounts.Length; i++)
                sum += Mathf.Max(0, p.segmentCounts[i]);
            if (sum > 0)
                return sum * 10;
        }

        return FallbackDefault;
    }

    public static int GetChapter1DesignedTarget(int levelId)
    {
        if (levelId <= 0 || levelId >= Chapter1TargetScores.Length)
            return 0;
        return Chapter1TargetScores[levelId];
    }
}
