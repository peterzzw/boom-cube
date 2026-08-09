// SPDX-License-Identifier: MIT
// Copyright (c) 2026 boom-cube contributors

/// <summary>
/// 章节约定：每章 10 关。levelIndex 1–10 → 第 1 章，11–20 → 第 2 章，21–30 → 第 3 章。
/// </summary>
public static class ChapterUtil
{
    public const int LevelsPerChapter = 10;

    /// <summary>第二章第 1 关（levelId=11）。</summary>
    public const int Chapter2FirstLevelId = 11;

    /// <summary>第二章第 2 关（levelId=12）。</summary>
    public const int Chapter2SecondLevelId = 12;

    /// <summary>第三章第 1 关（levelId=21），暂与第一章第 2 关完全同款。</summary>
    public const int Chapter3FirstLevelId = 21;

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
    /// 玩法是否按第一章第 2 关那套跑（颜色/下落等）。
    /// 含 level 2、11、12、21；气氛由 LevelAtmosphereGate 另行分支。
    /// </summary>
    public static bool PlaysLikeChapter1Level2 =>
        StatusContant.levelIndex == 2
        || StatusContant.levelIndex == Chapter2FirstLevelId
        || StatusContant.levelIndex == Chapter2SecondLevelId
        || StatusContant.levelIndex == Chapter3FirstLevelId;

    /// <summary>第二章已改为纯黑背景，不再启用能量林地。</summary>
    public static bool UsesEnergyGroveAtmosphere => false;

    /// <summary>纯黑相机背景：第 1 关 + 第二章（第 11 关静图轮换除外）。</summary>
    public static bool UsesBlackVoidBackdrop =>
        StatusContant.levelIndex == 1
        || (IsChapter2 && StatusContant.levelIndex != Chapter2FirstLevelId);

    /// <summary>
    /// 第二/三章不换「普通」材质。
    /// 第二章外观由 Chapter2BlockStyle（glossy SoftCube）负责；第三章用 Cube0 默认材质且不刷玩法色。
    /// </summary>
    public static bool KeepsPrefabBlockMaterial => IsChapter2 || IsChapter3;
}
