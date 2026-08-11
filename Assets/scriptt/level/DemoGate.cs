// SPDX-License-Identifier: MIT
// Copyright (c) 2026 boom-cube contributors
using UnityEngine;

/// <summary>
/// 试玩 / Demo 构建开关。
/// 开放前 <see cref="OpenChapterCount"/> 章，每章前 <see cref="LevelsPerOpenChapter"/> 关；
/// 其余章节选关页蒙层「未开放」并引导 Steam。
/// </summary>
public static class DemoGate
{
    /// <summary>正式版改为 false。</summary>
    public const bool IsDemo = true;

    public const int OpenChapterCount = 3;
    public const int LevelsPerOpenChapter = 3;

    public const string SteamStoreUrl =
        "https://store.steampowered.com/app/3687010/Boom_Cube?utm_source=demo";

    public static bool IsChapterOpen(int chapterIndex0)
    {
        if (!IsDemo) return true;
        return chapterIndex0 >= 0 && chapterIndex0 < OpenChapterCount;
    }

    /// <summary>选关 UI 里第 4、5 章等：显示蒙层。</summary>
    public static bool IsChapterComingSoon(int chapterIndex0)
    {
        if (!IsDemo) return false;
        return chapterIndex0 >= OpenChapterCount;
    }

    public static bool IsLevelInDemo(int levelId)
    {
        if (!IsDemo) return true;
        if (levelId < 1) return false;
        int ch = (levelId - 1) / ChapterUtil.LevelsPerChapter;
        int slot = (levelId - 1) % ChapterUtil.LevelsPerChapter;
        return ch < OpenChapterCount && slot < LevelsPerOpenChapter;
    }

    /// <summary>开章节内、但不在试玩关卡列表（完整版内容）。</summary>
    public static bool IsFullGameOnlyLevel(int levelId)
    {
        if (!IsDemo || levelId < 1) return false;
        int ch = (levelId - 1) / ChapterUtil.LevelsPerChapter;
        int slot = (levelId - 1) % ChapterUtil.LevelsPerChapter;
        return ch < OpenChapterCount && slot >= LevelsPerOpenChapter;
    }

    public static int GetNextPlayableLevelId(int cleared)
    {
        const int MaxLevelId = 50;
        for (int id = 1; id <= MaxLevelId; id++)
        {
            if (!IsLevelInDemo(id)) continue;
            if (id > cleared) return id;
        }
        return -1;
    }

    public static void OpenSteamPage()
    {
        Application.OpenURL(SteamStoreUrl);
    }
}
