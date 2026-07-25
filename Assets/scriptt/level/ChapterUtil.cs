// SPDX-License-Identifier: MIT
// Copyright (c) 2026 boom-cube contributors

/// <summary>
/// 章节约定：每章 10 关。levelIndex 1–10 → 第 1 章，11–20 → 第 2 章。
/// </summary>
public static class ChapterUtil
{
    public const int LevelsPerChapter = 10;

    /// <summary>第二章第 1 关（levelId=11），暂与第一章第 2 关完全同款。</summary>
    public const int Chapter2FirstLevelId = 11;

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

    /// <summary>是否应按第一章第 2 关那套表现跑（含 2 与暂替的 11）。</summary>
    public static bool PlaysLikeChapter1Level2 =>
        StatusContant.levelIndex == 2 || StatusContant.levelIndex == Chapter2FirstLevelId;
}
