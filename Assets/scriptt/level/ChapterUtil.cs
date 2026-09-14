// SPDX-License-Identifier: MIT
// Copyright (c) 2026 boom-cube contributors

/// <summary>
/// 章节约定：每章 20 关。levelIndex 1–20 → 第 1 章，21–40 → 第 2 章玩法，41–60 → 第 3 章。
/// 选关页：第三章进入 21–40；第四章进入 41–60；第二章为肉鸽节点图。
/// </summary>
public static class ChapterUtil
{
    public const int LevelsPerChapter = 20;

    /// <summary>选关页「第二章」下标（0 起）。</summary>
    public const int UiChapter2Index = 1;

    /// <summary>选关页「第三章」下标（0 起）：进入 21–40。</summary>
    public const int UiChapter3Index = 2;

    /// <summary>选关页「第四章」下标（0 起）：进入 41–60。</summary>
    public const int UiChapter4Index = 3;

    /// <summary>实际玩法第 3 章（0 起）：关卡 41–60。</summary>
    public const int PlayChapter3Index = 2;

    /// <summary>
    /// 选关页章节 → 实际关卡章节（0 起）。
    /// 第三章 → 21–40；第四章 → 41–60。
    /// </summary>
    public static int GetPlayChapterIndex(int uiChapterIndex0)
    {
        if (uiChapterIndex0 == UiChapter3Index)
            return UiChapter2Index;
        if (uiChapterIndex0 == UiChapter4Index)
            return PlayChapter3Index;
        return uiChapterIndex0;
    }

    public static int LevelIdOf(int uiChapterIndex0, int slot)
    {
        int play = GetPlayChapterIndex(uiChapterIndex0);
        return play * LevelsPerChapter + slot + 1;
    }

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

    public static bool IsChapter1 => IsChapter(1) || IsRoguelikeEncounter;

    public static bool IsRoguelikeEncounter =>
        StatusContant.levelIndex == RoguelikeMap.EncounterLevelId;

    public static bool IsChapter2 => IsChapter(2);

    public static bool IsChapter3 => IsChapter(3);

    /// <summary>
    /// 场景跟 Quad3 曲线套：画布、藏 house4。
    /// 选关第四章（41–60）与肉鸽遇遇。选关第三章（21–40）走 house 静图。
    /// </summary>
    public static bool UsesChapter3Scene => UsesChapter3SceneForLevel(StatusContant.levelIndex);

    public static bool UsesChapter3SceneForLevel(int levelIndex)
    {
        if (levelIndex == RoguelikeMap.EncounterLevelId)
            return true;
        return GetChapter(levelIndex) == 3;
    }

    /// <summary>
    /// 第二章前三关（21–23）：玩法仍跟第 21 关一套，仅过关分不同。场景已改跟第三章。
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

    /// <summary>第二章第 1 关，或肉鸽征途第一节战斗。</summary>
    public static bool IsChapter2Section1 =>
        StatusContant.levelIndex == Chapter2FirstLevelId
        || (IsRoguelikeEncounter && RoguelikeMap.IsFirstEncounter);

    /// <summary>第二章已改为纯黑背景，不再启用能量林地。</summary>
    public static bool UsesEnergyGroveAtmosphere => false;

    /// <summary>纯黑相机背景：仅第 1 关。选关第四章走曲线画布，选关第三章走 house 静图。</summary>
    public static bool UsesBlackVoidBackdrop =>
        StatusContant.levelIndex == 1;

    /// <summary>
    /// 第二章已改跟第三章：Cube1 +「普通」。不再保留 Cube0 预制体材质。
    /// </summary>
    public static bool KeepsPrefabBlockMaterial => false;
}
