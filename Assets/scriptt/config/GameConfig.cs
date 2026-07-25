using UnityEngine;

public static class GameConfig
{
    // 下标 = levelIndex-1；值 = LevelManager.allLevelObjects 槽（0=lev1）。
    // 拉长到 20：第 1 章 1–10 + 第 2 章 11–20，暂共用 lev1 玩法脚本。
    public static readonly int[] LEVEL_STAR_LEVEL =
    {
        0, 0, 0, 0, 0, 0, 0, 0, 0, 0,
        0, 0, 0, 0, 0, 0, 0, 0, 0, 0
    };
    public static readonly int[] LEVEL_STAR_REQUIREMENTS =
    {
        1, 1, 1, 1, 1, 1, 1, 1, 1, 1,
        1, 1, 1, 1, 1, 1, 1, 1, 1, 1
    };

    public static int GetLevelScriptSlot(int levelIndex)
    {
        if (LEVEL_STAR_LEVEL == null || LEVEL_STAR_LEVEL.Length == 0)
            return 0;
        int i = Mathf.Clamp(levelIndex - 1, 0, LEVEL_STAR_LEVEL.Length - 1);
        return LEVEL_STAR_LEVEL[i];
    }
}