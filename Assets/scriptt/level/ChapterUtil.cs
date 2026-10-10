// SPDX-License-Identifier: MIT
// Copyright (c) 2026 boom-cube contributors

/// <summary>
/// 章节约定：每章 20 关。1–20 第一章；21–40 给第二/三章肉鸽共用玩法关卡。
/// 选关第二章：曲线肉鸽。选关第三章：静图 + 30 秒新消除压力肉鸽，显示 41–60。
/// 选关第四章：曲线肉鸽，玩法 41–60，显示 61–80。内部 levelId 不变。
/// </summary>
public static class ChapterUtil
{
    public const int LevelsPerChapter = 20;

    /// <summary>选关页「第二章」下标（0 起）。</summary>
    public const int UiChapter2Index = 1;

    /// <summary>选关页「第三章」下标（0 起）：静图压力肉鸽，玩法关卡仍是 21–40。</summary>
    public const int UiChapter3Index = 2;

    public static bool IsRogueUiChapter(int uiChapterIndex0) =>
        uiChapterIndex0 == UiChapter2Index
        || uiChapterIndex0 == UiChapter3Index
        || uiChapterIndex0 == UiChapter4Index;

    /// <summary>选关页「第四章」下标（0 起）：曲线肉鸽，玩法 41–60。</summary>
    public const int UiChapter4Index = 3;

    /// <summary>实际玩法第 3 章（0 起）：关卡 41–60。</summary>
    public const int PlayChapter3Index = 2;

    /// <summary>
    /// 选关页章节 → 实际关卡章节（0 起）。
    /// 第三章玩法 → 21–40；第四章玩法 → 41–60。第二章地图不走格子。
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

    /// <summary>选关页显示编号：第 1 章 1–20，第 2 章 21–40，第 3 章 41–60，第 4 章 61–80。</summary>
    public static int DisplayNumberOf(int uiChapterIndex0, int slot)
    {
        return uiChapterIndex0 * LevelsPerChapter + slot + 1;
    }

    /// <summary>局内 HUD 显示编号。第二章 21–40；第三章 41–60；第四章 61–80。</summary>
    public static int DisplayNumberForLevel(int levelId)
    {
        if (levelId < 1)
            return 1;
        if (IsRoguelikeEncounter)
        {
            if (RoguelikeMap.IsPhotoCampaign || RoguelikeMap.Campaign == RoguelikeMap.CampaignChapter4)
                return levelId + LevelsPerChapter;
            return levelId;
        }
        int ch = GetChapter(levelId);
        if (ch >= 2)
            return levelId + LevelsPerChapter;
        return levelId;
    }

    /// <summary>第二章第 1 关（levelId=21）。</summary>
    public const int Chapter2FirstLevelId = 21;

    /// <summary>第二章第 2 关（levelId=22）。</summary>
    public const int Chapter2SecondLevelId = 22;

    /// <summary>第二章第 3 关（levelId=23）。</summary>
    public const int Chapter2ThirdLevelId = 23;

    /// <summary>第二章最后一关（levelId=40）。</summary>
    public const int Chapter2LastLevelId = 40;

    /// <summary>第三章第 1 关（levelId=41）。</summary>
    public const int Chapter3FirstLevelId = 41;

    /// <summary>第三章第 2 关（levelId=42）。</summary>
    public const int Chapter3SecondLevelId = 42;

    /// <summary>第三章第 3 关（levelId=43）。</summary>
    public const int Chapter3ThirdLevelId = 43;

    /// <summary>选关第三章前五关（内部 21–25 / 征途前 5 节）：气氛圆圈 1 分钟。</summary>
    public static bool IsEarlyAtmosphereCountdownLevel(int levelIndex)
    {
        if (RoguelikeMap.ActiveEncounter)
            return RoguelikeMap.IsPhotoCampaign
                && RoguelikeMap.PendingId >= 0
                && RoguelikeMap.PendingId < 5;
        if (levelIndex < 1)
            return false;
        for (int s = 0; s < 5; s++)
        {
            if (levelIndex == LevelIdOf(UiChapter3Index, s))
                return true;
        }
        return false;
    }

    public static bool IsEarlyAtmosphereCountdownLevel() =>
        IsEarlyAtmosphereCountdownLevel(StatusContant.levelIndex);

    /// <summary>
    /// 选关第三章 / 第四章各自前三关（内部 21–23、41–43）：
    /// 预设盘带回收、技能房子、不可消除。第三章肉鸽前 3 节仍走这套。
    /// </summary>
    public static bool IsEarlyChapter34SpecialLevel() =>
        IsEarlyChapter34SpecialLevel(StatusContant.levelIndex);

    public static bool IsEarlyChapter34SpecialLevel(int levelIndex)
    {
        if (RoguelikeMap.ActiveEncounter)
            return RoguelikeMap.IsPhotoCampaign
                && RoguelikeMap.PendingId >= 0
                && RoguelikeMap.PendingId < 3;
        if (levelIndex < 1)
            return false;
        for (int s = 0; s < 3; s++)
        {
            if (levelIndex == LevelIdOf(UiChapter3Index, s)
                || levelIndex == LevelIdOf(UiChapter4Index, s))
                return true;
        }
        return false;
    }

    public static int GetChapter(int levelIndex)
    {
        if (levelIndex <= 0)
            return 1;
        return (levelIndex - 1) / LevelsPerChapter + 1;
    }

    public static int GetChapter() => GetChapter(StatusContant.levelIndex);

    public static bool IsChapter(int chapter) => GetChapter() == chapter;

    public static bool IsChapter1 =>
        IsChapter(1) || (IsRoguelikeEncounter && RoguelikeMap.IsCurveCampaign);

    public static bool IsRoguelikeEncounter => RoguelikeMap.ActiveEncounter;

    public static bool IsChapter2 => IsChapter(2) && !IsRoguelikeEncounter;

    public static bool IsChapter3 => IsChapter(3) && !IsRoguelikeEncounter;

    /// <summary>选关第四章限时条：格子关，以及第四章肉鸽小节。</summary>
    public static bool UsesChapter3TimedClear =>
        !EndlessMode.Active && (
            IsChapter3
            || (IsRoguelikeEncounter && RoguelikeMap.Campaign == RoguelikeMap.CampaignChapter4));

    /// <summary>
    /// 场景跟 Quad3 曲线套：画布、藏 house4。
    /// 选关第四章（41–60）与第二章肉鸽小节。选关第三章肉鸽走 house 静图。
    /// </summary>
    public static bool UsesChapter3Scene => UsesChapter3SceneForLevel(StatusContant.levelIndex);

    public static bool UsesChapter3SceneForLevel(int levelIndex)
    {
        if (RoguelikeMap.ActiveEncounter)
            return RoguelikeMap.IsCurveCampaign;
        return GetChapter(levelIndex) == 3;
    }

    /// <summary>
    /// 选关第三章前三关（21–23 / 征途前 3 节）：玩法跟第 21 关一套。
    /// </summary>
    public static bool PlaysLikeChapter2First => PlaysLikeChapter2FirstLevel(StatusContant.levelIndex);

    public static bool PlaysLikeChapter2FirstLevel(int levelIndex)
    {
        if (RoguelikeMap.ActiveEncounter)
            return RoguelikeMap.IsPhotoCampaign
                && RoguelikeMap.PendingId >= 0
                && RoguelikeMap.PendingId < 3;
        return levelIndex == Chapter2FirstLevelId
            || levelIndex == Chapter2SecondLevelId
            || levelIndex == Chapter2ThirdLevelId;
    }

    public const int DemoVideoLevelId = 1;
    public const int TeachMoveLevelId = 2;
    public const int TeachDepthLevelId = 3;
    public const int TeachRotateLevelId = 4;
    public const int TeachFlatLevelId = 5;
    public const int PushWallLevelId = 8;
    public const int SidePileLevelId = 9;

    /// <summary>Demo 第 1 关：全屏高手演示视频。</summary>
    public static bool IsDemoVideoLevel =>
        !EndlessMode.Active && StatusContant.levelIndex == DemoVideoLevelId;

    /// <summary>第一章教学「消排」（现第 2 关，原第 1 关）：30 分解锁第二排、开场按键弹窗。</summary>
    public static bool IsChapter1Level1 =>
        !EndlessMode.Active && StatusContant.levelIndex == TeachMoveLevelId;

    /// <summary>第一章教学「深度」（现第 3 关，原第 2 关）：每消除解锁一排、第三排俯仰。</summary>
    public static bool IsChapter1Level2Only =>
        !EndlessMode.Active && StatusContant.levelIndex == TeachDepthLevelId;

    /// <summary>第一章教学「旋转」（现第 4 关，原第 3 关）：首次消除后解锁左右旋转。</summary>
    public static bool IsChapter1Level3 =>
        !EndlessMode.Active && StatusContant.levelIndex == TeachRotateLevelId;

    /// <summary>第一章教学「平躺」（现第 5 关，原第 4 关）。</summary>
    public static bool IsChapter1Level4 =>
        !EndlessMode.Active && StatusContant.levelIndex == TeachFlatLevelId;

    /// <summary>第一章第 7 关。</summary>
    public static bool IsChapter1Level7 =>
        !EndlessMode.Active && StatusContant.levelIndex == 7;

    /// <summary>第一章第 8 关。</summary>
    public static bool IsChapter1Level8 =>
        !EndlessMode.Active && StatusContant.levelIndex == PushWallLevelId;

    /// <summary>第一章第 9 关。</summary>
    public static bool IsChapter1Level9 =>
        !EndlessMode.Active && StatusContant.levelIndex == SidePileLevelId;

    /// <summary>第 8 / 9 关与肉鸽征途：右堆回收、超高飞回、连消不变色。静图关不藏四周 house 墙。</summary>
    public static bool UsesSidePilePlay =>
        IsChapter1Level8 || IsChapter1Level9 || IsRoguelikeEncounter;

    /// <summary>第 7 关与第二章同款方块色：灰绿底、满 5 连变色；下落件不跟 5 连色，连消不整场换色。</summary>
    public static bool UsesChapter2BlockColors =>
        UsesSidePilePlay || IsChapter1Level7;

    /// <summary>已落块达到该高度（含）收到右边回收堆。第 8 关 / 第二章 10，第 9 关 15。</summary>
    public static int SidePileOverflowY =>
        IsChapter1Level9 ? 15 : 10;

    /// <summary>第 8 / 9 关：16×16 开局铺块、外圈金币堆、房子落位。</summary>
    public static bool UsesLevel8BoardExtras =>
        IsChapter1Level8 || IsChapter1Level9;

    /// <summary>肉鸽平台升过级：10×10 以外按第 8 关外圈（白圈、推平台）。</summary>
    public static bool UsesExpandedPlatform =>
        IsRoguelikeEncounter && Chapter2RunUpgrades.PlatformSize > 10;

    /// <summary>宽平台：第 8 / 9 关 16×16，或第二章升级后的 12 / 14 / 16。</summary>
    public static bool UsesWidePlatform =>
        UsesLevel8BoardExtras || UsesExpandedPlatform;

    /// <summary>第一章开局关：自定义键位条，关掉原来的按键说明面板。</summary>
    public static bool UsesOpeningKeyDock =>
        IsChapter1Level2 || IsChapter1Level3;

    /// <summary>第一章第 1、2 关共用：0°、墙、自定义键位条、空场开局。</summary>
    public static bool IsChapter1Level2 =>
        IsChapter1Level1 || IsChapter1Level2Only;

    /// <summary>
    /// 玩法是否按第一章第 2 关那套跑（颜色/下落等）。
    /// 含第 1/2 关、第二章前三关、整章第三章；气氛由 LevelAtmosphereGate 另行分支。
    /// </summary>
    public static bool PlaysLikeChapter1Level2 =>
        IsChapter1Level2
        || PlaysLikeChapter2First
        || IsChapter3;

    /// <summary>选关第三章第 1 关，或第二章肉鸽第一节战斗。</summary>
    public static bool IsChapter2Section1 =>
        (!IsRoguelikeEncounter && StatusContant.levelIndex == Chapter2FirstLevelId)
        || (IsRoguelikeEncounter && RoguelikeMap.IsCurveCampaign && RoguelikeMap.IsFirstEncounter);

    /// <summary>第二章肉鸽第二节。不套选关第三章 22。</summary>
    public static bool IsChapter2Section2 =>
        IsRoguelikeEncounter && RoguelikeMap.IsCurveCampaign && RoguelikeMap.IsEncounterSection(1);

    /// <summary>第二章肉鸽第三节。不套选关第三章 23。</summary>
    public static bool IsChapter2Section3 =>
        IsRoguelikeEncounter && RoguelikeMap.IsCurveCampaign && RoguelikeMap.IsEncounterSection(2);

    /// <summary>第二章不再用地板落位，改开局盖房子/回收预设块。</summary>
    public static bool UsesChapter2EncounterPads => false;

    public static int Chapter2HousePadCount
    {
        get
        {
            if (IsChapter2Section3) return 2;
            if (IsChapter2Section1 || IsChapter2Section2) return 1;
            return 0;
        }
    }

    public static int Chapter2RecyclePadCount
    {
        get
        {
            if (IsChapter2Section3) return 2;
            if (IsChapter2Section1 || IsChapter2Section2) return 1;
            return 0;
        }
    }

    /// <summary>第二节 1 块、第三节 2 块；第一节不放障碍。</summary>
    public static int Chapter2IndestructibleCount
    {
        get
        {
            if (IsChapter2Section2) return 1;
            if (IsChapter2Section3) return 2;
            return 0;
        }
    }

    public static int HousePadCount =>
        IsEarlyChapter34SpecialLevel() ? 1
        : (IsRoguelikeEncounter ? 0 : Chapter2HousePadCount);

    public static int RecyclePadCount =>
        IsEarlyChapter34SpecialLevel() ? 1
        : (IsRoguelikeEncounter ? 0 : Chapter2RecyclePadCount);

    public static int BoardIndestructibleCount =>
        IsEarlyChapter34SpecialLevel() ? 1 : Chapter2IndestructibleCount;

    /// <summary>第二章已改为纯黑背景，不再启用能量林地。</summary>
    public static bool UsesEnergyGroveAtmosphere => false;

    /// <summary>纯黑相机背景：第一章第 8、9 关。</summary>
    public static bool UsesBlackVoidBackdrop =>
        IsChapter1Level8 || IsChapter1Level9;

    /// <summary>第二章肉鸽：曲线场景但不要气氛 BGM。</summary>
    public static bool SilencesAtmosphereBgm =>
        IsRoguelikeEncounter && RoguelikeMap.Campaign == RoguelikeMap.CampaignChapter2;

    /// <summary>
    /// 第二章已改跟第三章：Cube1 +「普通」。不再保留 Cube0 预制体材质。
    /// </summary>
    public static bool KeepsPrefabBlockMaterial => false;
}
