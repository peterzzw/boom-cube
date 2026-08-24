// SPDX-License-Identifier: MIT
// Copyright (c) 2026 boom-cube contributors

/// <summary>
/// 章节约定：每章 20 关。levelIndex 1–20 → 第 1 章，21–40 → 第 2 章，41–60 → 第 3 章。
/// </summary>
public static class ChapterUtil
{
    public const int LevelsPerChapter = 20;

    /// <summary>第二章第 1 关（levelId=21）。</summary>
    public const int Chapter2FirstLevelId = 21;

    /// <summary>第二章第 2 关（levelId=22）。</summary>
    public const int Chapter2SecondLevelId = 22;

    /// <summary>第二章第 3 关（levelId=23）。</summary>
    public const int Chapter2ThirdLevelId = 23;

    /// <summary>第三章第 1 关（levelId=41）。</summary>
    public const int Chapter3FirstLevelId = 41;

    /// <summary>第三章第 2 关（levelId=42）。</summary>
    public const int Chapter3SecondLevelId = 42;

    /// <summary>第三章第 3 关（levelId=43）。</summary>
    public const int Chapter3ThirdLevelId = 43;

    public static int GetChapter(int levelIndex)
    {
        if (levelIndex <= 0)
            return 1;
        return (levelIndex - 1) / LevelsPerChapter + 1;
    }

    public static int GetChapter() => GetChapter(StatusContant.levelIndex);

    public static bool IsChapter(int chapter) => GetChapter() == chapter;

    public static bool IsChapter1 => IsChapter(1);

    public static bool IsChapter2 => IsChapter(2);

    public static bool IsChapter3 => IsChapter(3);

    /// <summary>
    /// 第二章前三关（11–13）：与第 11 关同一套方块 / 气氛 / 玩法，仅过关分不同。
    /// </summary>
    public static bool PlaysLikeChapter2First => PlaysLikeChapter2FirstLevel(StatusContant.levelIndex);

    public static bool PlaysLikeChapter2FirstLevel(int levelIndex)
    {
        return levelIndex == Chapter2FirstLevelId
            || levelIndex == Chapter2SecondLevelId
            || levelIndex == Chapter2ThirdLevelId;
    }

    /// <summary>
    /// 玩法是否按第一章第 2 关那套跑（颜色/下落等）。
    /// 含 level 2、第二章前三关、整章第三章；气氛由 LevelAtmosphereGate 另行分支。
    /// </summary>
    public static bool PlaysLikeChapter1Level2 =>
        StatusContant.levelIndex == 2
        || PlaysLikeChapter2First
        || IsChapter3;

    /// <summary>第二章已改为纯黑背景，不再启用能量林地。</summary>
    public static bool UsesEnergyGroveAtmosphere => false;

    /// <summary>纯黑相机背景：第 1 关 + 第二章（前三关静图轮换除外）。</summary>
    public static bool UsesBlackVoidBackdrop =>
        StatusContant.levelIndex == 1
        || (IsChapter2 && !PlaysLikeChapter2First);

    /// <summary>
    /// 第二章 Cube0：不换「普通」材质。第三章跟第一章一样：Cube1 +「普通」。
    /// </summary>
    public static bool KeepsPrefabBlockMaterial => IsChapter2;
}
