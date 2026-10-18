using UnityEngine;

/// <summary>读取本关独立目标总分（JSON <c>paramsData.targetScore</c>）。</summary>
public static class LevelGoalUtil
{
    /// <summary>通关后清屏加分上限：比过关分最多再高这么多分。</summary>
    public const int OverflowBonus = 200;
    const int FallbackDefault = 100;

    /// <summary>第一章设计表：关卡 → 目标总分。</summary>
    static readonly int[] Chapter1TargetScores =
    {
        0,
        20,  // 1
        100, // 2
        50,  // 3
        50,  // 4 复制第 3 关
        150, // 5 原第 7 关
        150, // 6 复制第 5 关
        150, // 7 原第 8 关，推墙
        180, // 8 原第 9 关，侧堆
        250, // 9 原第 10 关
        280, // 10
        320, // 11
        360, // 12
        400, // 13
        450, // 14
        500, // 15
        560, // 16
        620, // 17
        700, // 18
        800  // 19 原第 20 关
    };

    public static int GetTargetScore()
    {
        // 无限模式：无过关分，只累计得分
        if (EndlessMode.Active)
            return 0;

        // 按消除次数通关时：总分仍给视频进度，但 Score2Manager 不再用它触发通关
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

    /// <summary>选关预览用：按关卡 JSON 读过关分，不依赖当前局。</summary>
    public static int GetTargetScoreForLevel(int levelId)
    {
        if (levelId < 1)
            return 0;
        int rogueNode = RoguelikeMap.NodeIdForLevel(levelId);
        if (rogueNode >= 0)
            return RoguelikeMap.TargetScoreForSection(rogueNode);
        DifficultyParams p = null;
        if (LevelConfigLoader.Instance != null && LevelConfigLoader.Instance.HasLevel(levelId))
            p = LevelConfigLoader.Instance.GetLevel(levelId)?.difficultyObject?.paramsData;
        if (p != null && p.targetScore > 0)
            return p.targetScore;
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
        return 0;
    }

    /// <summary>得分显示/累计上限。无过关分时不封顶。</summary>
    public static int GetScoreCap()
    {
        int goal = GetTargetScore();
        if (goal <= 0)
            return 0;
        return goal + OverflowBonus;
    }

    public static int GetChapter1DesignedTarget(int levelId)
    {
        if (levelId <= 0 || levelId >= Chapter1TargetScores.Length)
            return 0;
        return Chapter1TargetScores[levelId];
    }
}
