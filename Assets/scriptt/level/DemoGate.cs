// SPDX-License-Identifier: MIT
// Copyright (c) 2026 boom-cube contributors
using UnityEngine;

/// <summary>
/// 试玩 / Demo 构建开关。
/// 开放前 <see cref="OpenChapterCount"/> 章；第一章前 <see cref="Chapter1DemoLevels"/> 关，
/// 其余开放章前 <see cref="LevelsPerOpenChapter"/> 关；未开放关引导 Steam 收藏。
/// </summary>
public static class DemoGate
{
    /// <summary>正式版改为 false。</summary>
    public const bool IsDemo = true;

    public const int OpenChapterCount = 2;
    public const int LevelsPerOpenChapter = 3;
    /// <summary>第一章试玩开放前几关，其余显示完整版并引导收藏。第 8 关锁住。</summary>
    public const int Chapter1DemoLevels = 7;
    /// <summary>第二章肉鸽试玩开放前几节（21–30）。</summary>
    public const int Chapter2DemoSections = 10;
    public const int EndlessUnlockLevelId = 5;

    public const string SteamStoreUrl =
        "https://store.steampowered.com/app/3716020/Boom_Cube/";

    public static bool IsChapterOpen(int chapterIndex0)
    {
        if (!IsDemo) return true;
        return chapterIndex0 >= 0 && chapterIndex0 < OpenChapterCount;
    }

    /// <summary>
    /// 选关 UI 蒙层：第三章起未开放，点选引导 Steam。
    /// 第一章前 7 关、第二章肉鸽前 10 节可玩。第 8 关起锁定。
    /// </summary>
    public static bool IsChapterComingSoon(int chapterIndex0)
    {
        if (!IsDemo) return false;
        return chapterIndex0 >= OpenChapterCount;
    }

    public static bool IsLevelInDemo(int levelId)
    {
        if (!IsDemo) return true;
        if (RoguelikeMap.ActiveEncounter)
            return IsRoguelikeNodeInDemo(RoguelikeMap.PendingId);
        if (levelId < 1) return false;
        int ch = (levelId - 1) / ChapterUtil.LevelsPerChapter;
        int slot = (levelId - 1) % ChapterUtil.LevelsPerChapter;
        if (ch == 0)
            return slot < Chapter1DemoLevels;
        if (ch == 1)
            return slot < Chapter2DemoSections;
        return ch < OpenChapterCount && slot < LevelsPerOpenChapter;
    }

    /// <summary>肉鸽节点 0–9 为第 21–30 节。</summary>
    public static bool IsRoguelikeNodeInDemo(int nodeId)
    {
        if (!IsDemo) return true;
        return nodeId >= 0 && nodeId < Chapter2DemoSections;
    }

    /// <summary>刚打完试玩最后一节（30）。</summary>
    public static bool IsChapter2DemoLastSection(int nodeId)
    {
        return IsDemo && nodeId == Chapter2DemoSections - 1;
    }

    public static bool IsChapter2DemoFinished()
    {
        if (!IsDemo) return false;
        return RoguelikeMap.IsCleared(Chapter2DemoSections - 1);
    }

    /// <summary>试玩已打完 30，或下一节已是 31 及之后：点继续应出体验结束弹窗。</summary>
    public static bool ShouldPromptChapter2DemoEnd()
    {
        if (!IsDemo) return false;
        if (IsChapter2DemoFinished()) return true;
        int next = RoguelikeMap.PeekNextNodeId();
        return next >= 0 && !IsRoguelikeNodeInDemo(next);
    }

    /// <summary>开章节内、但不在试玩关卡列表（完整版内容，点选引导收藏）。</summary>
    public static bool IsFullGameOnlyLevel(int levelId)
    {
        if (!IsDemo || levelId < 1) return false;
        int ch = (levelId - 1) / ChapterUtil.LevelsPerChapter;
        int slot = (levelId - 1) % ChapterUtil.LevelsPerChapter;
        if (ch == 0)
            return slot >= Chapter1DemoLevels;
        if (ch == 1)
            return slot >= Chapter2DemoSections;
        return ch < OpenChapterCount && slot >= LevelsPerOpenChapter;
    }

    public static int GetNextPlayableLevelId(int cleared)
    {
        const int MaxLevelId = 60;
        for (int id = 1; id <= MaxLevelId; id++)
        {
            if (!CanEnterLevel(id)) continue;
            if (!IsLevelCleared(id)) return id;
        }
        return -1;
    }

    public static bool IsChapterFirstLevel(int levelId)
    {
        if (levelId < 1) return false;
        return (levelId - 1) % ChapterUtil.LevelsPerChapter == 0;
    }

    public static bool IsLevelCleared(int levelId)
    {
        LevelData data = SaveManager.GetLevelData(levelId);
        return data != null && data.stars > 0;
    }

    /// <summary>通关页「下一关」：试玩未开放的下一关则隐藏。</summary>
    public static bool ShouldShowVictoryNextButton(int currentLevelId)
    {
        if (RoguelikeMap.ActiveEncounter)
            return false;
        int nextId = currentLevelId + 1;
        if (IsDemo && !IsLevelInDemo(nextId))
            return false;
        return CanEnterLevel(nextId);
    }

    /// <summary>
    /// 选关/通关：每章第 1 关可直接进；同章后续关需通关上一关；已通关可重玩。
    /// </summary>
    public static bool CanEnterLevel(int levelId)
    {
        if (RoguelikeMap.ActiveEncounter)
            return IsRoguelikeNodeInDemo(RoguelikeMap.PendingId);
        if (levelId < 1) return false;
        if (LevelConfigLoader.Instance != null && !LevelConfigLoader.Instance.HasLevel(levelId))
            return false;
        int ch = (levelId - 1) / ChapterUtil.LevelsPerChapter;
        if (IsDemo)
        {
            if (!IsChapterOpen(ch) || !IsLevelInDemo(levelId))
                return false;
        }

        if (IsChapterFirstLevel(levelId)) return true;
        if (IsLevelCleared(levelId)) return true;
        return IsLevelCleared(levelId - 1);
    }

    /// <summary>无限模式：通关原第 7 关（现第 5 关）后才可进。</summary>
    public static bool IsEndlessUnlocked()
    {
        return IsLevelCleared(EndlessUnlockLevelId);
    }

    public static void OpenSteamPage()
    {
        Application.OpenURL(SteamStoreUrl);
    }

    /// <summary>成就页：Steam 已启动则在客户端打开商店页，否则打开浏览器。</summary>
    public static void OpenWishlistPage()
    {
        SteamWishlist.OpenStorePage();
    }
}
