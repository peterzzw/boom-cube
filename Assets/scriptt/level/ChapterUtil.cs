// SPDX-License-Identifier: MIT
// Copyright (c) 2026 boom-cube contributors

using UnityEngine;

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
    /// <summary>深度教学已删除，不再对应任何关。</summary>
    public const int TeachDepthLevelId = 0;
    /// <summary>旋转教学已删除，不再对应任何关。</summary>
    public const int TeachRotateLevelId = 0;
    /// <summary>平躺教学：原第 5 关，现第 3 关。</summary>
    public const int TeachFlatLevelId = 3;
    /// <summary>原第 6 关开局铺块，现第 4 关。</summary>
    public const int OpenBoard6LevelId = 4;
    /// <summary>原第 7 关散点金币与开局铺块，现第 5 关。第 6 关是它的复制。</summary>
    public const int OpenBoard7LevelId = 5;
    /// <summary>第 6 关：整关复制第 5 关。</summary>
    public const int OpenBoard7CopyLevelId = 6;
    /// <summary>推墙宽台：原第 8 关，现第 7 关。</summary>
    public const int PushWallLevelId = 7;
    /// <summary>10×10 侧堆：原第 9 关，现第 8 关。第 2 关共用这套玩法。</summary>
    public const int SidePileLevelId = 8;

    /// <summary>Demo 第 1 关：全屏高手演示视频。</summary>
    public static bool IsDemoVideoLevel =>
        !EndlessMode.Active && StatusContant.levelIndex == DemoVideoLevelId;

    /// <summary>原教学「消排」。第 2 关已改成第 9 关玩法，不再走这套。</summary>
    public static bool IsChapter1Level1 => false;

    /// <summary>深度教学已删除。</summary>
    public static bool IsChapter1Level2Only =>
        !EndlessMode.Active && StatusContant.levelIndex == TeachDepthLevelId;

    /// <summary>旋转教学已删除。</summary>
    public static bool IsChapter1Level3 =>
        !EndlessMode.Active && StatusContant.levelIndex == TeachRotateLevelId;

    /// <summary>平躺教学：第 3 关。第 4 关整关复制这一套，另外带右侧仓库。</summary>
    public static bool IsChapter1Level4 =>
        !EndlessMode.Active
        && (StatusContant.levelIndex == TeachFlatLevelId
            || StatusContant.levelIndex == OpenBoard6LevelId);

    /// <summary>第 4 关：右侧仓库开局 150，下落消耗，消除回收，到顶按第二章扣分。用尽则失败。</summary>
    public static bool UsesLevel4Warehouse =>
        !EndlessMode.Active && StatusContant.levelIndex == OpenBoard6LevelId;

    /// <summary>堆到顶不直接失败：块收走并扣分，连续到顶扣分翻倍。第二章、第四关、第五关和它的复制关。高度与第四关相同。</summary>
    public static bool UsesOverflowRecycle =>
        UsesSidePilePlay || UsesLevel4Warehouse || IsChapter1Level7;

    /// <summary>第 5 关，以及复制它的第 6 关。右侧仓库开局 200，用尽失败，消除回收。</summary>
    public static bool IsChapter1Level7 =>
        !EndlessMode.Active
        && (StatusContant.levelIndex == OpenBoard7LevelId
            || StatusContant.levelIndex == OpenBoard7CopyLevelId);

    /// <summary>推墙宽台：原第 8 关，现第 7 关。</summary>
    public static bool IsChapter1Level8 =>
        !EndlessMode.Active && StatusContant.levelIndex == PushWallLevelId;

    /// <summary>10×10 侧堆玩法。现第 8 关，第 2 关使用同一套。</summary>
    public static bool IsChapter1Level9 =>
        !EndlessMode.Active
        && (StatusContant.levelIndex == SidePileLevelId
            || StatusContant.levelIndex == TeachMoveLevelId);

    /// <summary>第 3 关起的指针操作：鼠标、影子立柱、只留 WASD。第 5 关及之后同样。不含无尽。</summary>
    public static bool UsesLevel4PointerPlay =>
        !EndlessMode.Active && StatusContant.levelIndex >= TeachFlatLevelId;

    /// <summary>第五关键鼠：WASD、按住左键看、右键换形、左键拖尾落。无限模式同样。不含影子立柱。</summary>
    public static bool UsesLevel5PointerPlay =>
        EndlessMode.Active || UsesLevel4PointerPlay;

    /// <summary>按住左键拖视角、右键换形、左键单击拖尾下落。第 2 关、第 3 关起、侧堆关、无限模式。</summary>
    public static bool UsesLevel9Mouse =>
        IsChapter1Level9 || UsesLevel5PointerPlay;

    /// <summary>影子换格 100 毫秒滑过去，并带下落半透明立柱。第 2 关、第 3 关起、侧堆关。</summary>
    public static bool UsesLevel9Ghost =>
        IsChapter1Level9 || UsesLevel4PointerPlay;

    /// <summary>第 8 / 9 关与肉鸽征途：右堆回收、超高飞回、连消不变色。静图关不藏四周 house 墙。</summary>
    public static bool UsesSidePilePlay =>
        IsChapter1Level8 || IsChapter1Level9 || IsRoguelikeEncounter;

    /// <summary>第 5、6 关与侧堆关、第二章同款方块色：灰绿底、满 5 连变色；下落件不跟 5 连色，连消不整场换色。</summary>
    public static bool UsesChapter2BlockColors =>
        UsesSidePilePlay || IsChapter1Level7;

    /// <summary>已落块达到该高度（含）收到右边回收堆。第 8 关 / 第二章 10，第 9 关 15。</summary>
    public static int SidePileOverflowY =>
        IsChapter1Level9 ? 15 : 10;

    /// <summary>第 8 关 16×16 开局铺块、外圈金币堆、房子落位。第 9 关平台是 10×10。</summary>
    public static bool UsesLevel8BoardExtras =>
        IsChapter1Level8 || IsChapter1Level9;

    /// <summary>肉鸽平台升过级：10×10 以外按第 8 关外圈（白圈、推平台）。</summary>
    public static bool UsesExpandedPlatform =>
        IsRoguelikeEncounter && Chapter2RunUpgrades.PlatformSize > 10;

    /// <summary>宽平台：第 8 关 16×16，第 9 关仍走同一套但不放大台面，或第二章升级后的 12 / 14 / 16。</summary>
    public static bool UsesWidePlatform =>
        UsesLevel8BoardExtras || UsesExpandedPlatform;

    /// <summary>第一章开局关：自定义键位条，关掉原来的按键说明面板。</summary>
    public static bool UsesOpeningKeyDock =>
        IsChapter1Level2 || IsChapter1Level3;

    /// <summary>按键说明保持展开。第 3 关起面板已关掉，这里不再落到后面的关。</summary>
    public static bool KeepsKeyPanelExpanded =>
        !EndlessMode.Active
        && !HidesSettingKeyPanel
        && StatusContant.levelIndex >= OpenBoard7LevelId
        && StatusContant.levelIndex <= PushWallLevelId;

    /// <summary>不开按键说明面板。第 3 关起，含第 5 关及之后。无限模式不在这里。</summary>
    public static bool HidesSettingKeyPanel =>
        UsesOpeningKeyDock || UsesLevel4PointerPlay;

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

    /// <summary>第三章/四前三关仍走盘面挑障碍；第二章肉鸽改由 StampChapter2IndestructiblePresets 按档铺柱。</summary>
    public static int Chapter2IndestructibleCount => 0;

    /// <summary>第二章肉鸽：按小节难度在开局铺扣血数字块。</summary>
    public static bool UsesClearHpPresets =>
        IsRoguelikeEncounter && RoguelikeMap.Campaign == RoguelikeMap.CampaignChapter2;

    public static bool UsesIndestructiblePresets => UsesClearHpPresets;

    /// <summary>count / 层高 / 最低血 / 最高血。每两节一档。</summary>
    static readonly int[][] Chapter2ClearHpPreset =
    {
        new[] { 2, 1, 2, 2 },
        new[] { 2, 1, 2, 2 },
        new[] { 3, 1, 2, 2 },
        new[] { 3, 1, 2, 2 },
        new[] { 3, 2, 2, 2 },
        new[] { 3, 2, 2, 2 },
        new[] { 4, 2, 2, 3 },
        new[] { 4, 2, 2, 3 },
        new[] { 4, 2, 3, 3 },
        new[] { 4, 2, 3, 3 },
        new[] { 5, 3, 3, 3 },
        new[] { 5, 3, 3, 3 },
        new[] { 5, 3, 3, 4 },
        new[] { 5, 3, 3, 4 },
        new[] { 6, 3, 4, 4 },
        new[] { 6, 3, 4, 4 },
        new[] { 6, 4, 4, 4 },
        new[] { 6, 4, 4, 4 },
        new[] { 7, 4, 4, 5 },
        new[] { 7, 4, 4, 5 }
    };

    /// <summary>count / 层高 / 可占落位柱数（最多 2，不含中心出生柱）。</summary>
    static readonly int[][] Chapter2IndestructiblePreset =
    {
        new[] { 0, 1, 0 },
        new[] { 0, 1, 0 },
        new[] { 1, 1, 1 },
        new[] { 1, 1, 1 },
        new[] { 1, 2, 1 },
        new[] { 1, 2, 1 },
        new[] { 2, 2, 2 },
        new[] { 2, 2, 2 },
        new[] { 2, 3, 1 },
        new[] { 2, 3, 1 },
        new[] { 2, 3, 1 },
        new[] { 2, 3, 1 },
        new[] { 3, 3, 2 },
        new[] { 3, 3, 2 },
        new[] { 3, 4, 2 },
        new[] { 3, 4, 2 },
        new[] { 3, 4, 2 },
        new[] { 3, 4, 2 },
        new[] { 4, 4, 2 },
        new[] { 4, 4, 2 }
    };

    public static void GetClearHpPreset(out int count, out int height, out int hpMin, out int hpMax)
    {
        count = 0;
        height = 1;
        hpMin = 2;
        hpMax = 2;
        if (!UsesClearHpPresets)
            return;
        int node = Mathf.Clamp(RoguelikeMap.PendingId, 0, Chapter2ClearHpPreset.Length - 1);
        int[] row = Chapter2ClearHpPreset[node];
        count = row[0];
        height = Mathf.Max(1, row[1]);
        hpMin = row[2];
        hpMax = row[3];
    }

    public static void GetIndestructiblePreset(out int count, out int height, out int landingCols)
    {
        count = 0;
        height = 1;
        landingCols = 0;
        if (!UsesIndestructiblePresets)
            return;
        int node = Mathf.Clamp(RoguelikeMap.PendingId, 0, Chapter2IndestructiblePreset.Length - 1);
        int[] row = Chapter2IndestructiblePreset[node];
        count = row[0];
        height = Mathf.Max(1, row[1]);
        landingCols = Mathf.Clamp(row[2], 0, 2);
        if (landingCols > count)
            landingCols = count;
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
