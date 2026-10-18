// SPDX-License-Identifier: MIT
using UnityEngine;

/// <summary>
/// 第二章征途内升级：仓库 / 技能卡槽 / 平台 / 金币区 / 金币倍率 / 分数倍率。
/// 仓库与其余均为 L0–L3。每小节只能升一项。
/// </summary>
public static class Chapter2RunUpgrades
{
    public const int MaxLevel = 3;
    public const int WarehouseMaxLevel = 3;
    public const int KindCount = 6;
    static readonly int[] WarehouseAmounts = { 80, 100, 150, 200 };
    static readonly int[] SkillSlotAmounts = { 5, 7, 10, 15 };

    public enum Kind
    {
        Warehouse = 0,
        Recycle = 1,
        Platform = 2,
        GoldZone = 3,
        GoldRate = 4,
        ScoreRate = 5
    }

    static readonly int[] levels = new int[KindCount];
    static bool loaded;
    static int loadedCampaign = -1;

    static string PrefKey =>
        RoguelikeMap.Campaign == RoguelikeMap.CampaignChapter4 ? "BoomCube.Rogue4.Upgrades"
        : RoguelikeMap.Campaign == RoguelikeMap.CampaignChapter3 ? "BoomCube.Rogue3.Upgrades"
        : "BoomCube.Rogue2.Upgrades";

    public static int Get(Kind kind)
    {
        Load();
        return levels[Mathf.Clamp((int)kind, 0, KindCount - 1)];
    }

    public static int MaxLevelOf(Kind kind) =>
        kind == Kind.Warehouse ? WarehouseMaxLevel : MaxLevel;

    public static bool CanUpgrade(Kind kind) => Get(kind) < MaxLevelOf(kind);

    public static bool AllMaxed
    {
        get
        {
            Load();
            for (int i = 0; i < KindCount; i++)
            {
                if (levels[i] < MaxLevelOf((Kind)i))
                    return false;
            }
            return true;
        }
    }

    public static void Upgrade(Kind kind)
    {
        Load();
        int i = (int)kind;
        if (i < 0 || i >= KindCount)
            return;
        if (levels[i] < MaxLevelOf(kind))
            levels[i]++;
        Save();
    }

    public static void Invalidate()
    {
        loaded = false;
        loadedCampaign = -1;
    }

    public static void Reset()
    {
        for (int i = 0; i < KindCount; i++)
            levels[i] = 0;
        loaded = true;
        loadedCampaign = RoguelikeMap.Campaign;
        PlayerPrefs.DeleteKey(PrefKey);
        PlayerPrefs.Save();
    }

    public static void Load()
    {
        int campaign = RoguelikeMap.Campaign;
        if (loaded && loadedCampaign == campaign)
            return;
        loaded = true;
        loadedCampaign = campaign;
        for (int i = 0; i < KindCount; i++)
            levels[i] = 0;
        string raw = PlayerPrefs.GetString(PrefKey, "");
        if (string.IsNullOrEmpty(raw))
            return;
        string[] parts = raw.Split(',');
        for (int i = 0; i < KindCount && i < parts.Length; i++)
        {
            if (int.TryParse(parts[i], out int lv))
                levels[i] = Mathf.Clamp(lv, 0, MaxLevelOf((Kind)i));
        }
    }

    static void Save()
    {
        loaded = true;
        loadedCampaign = RoguelikeMap.Campaign;
        PlayerPrefs.SetString(PrefKey, string.Join(",", levels));
        PlayerPrefs.Save();
    }

    public static int WarehouseSlots => 5;

    /// <summary>L0–L3：5 / 7 / 10 / 15。本局可携带、购买的技能数。</summary>
    public static int SkillSlots => SkillSlotsAt(Get(Kind.Recycle));

    public static int SkillSlotsAt(int lv)
    {
        lv = Mathf.Clamp(lv, 0, MaxLevel);
        return SkillSlotAmounts[lv];
    }

    /// <summary>L0–L3：80 / 100 / 150 / 200。开局库存与回收上限。</summary>
    public static int WarehouseStock => WarehouseStockAt(Get(Kind.Warehouse));

    public static int WarehouseStockAt(int lv)
    {
        lv = Mathf.Clamp(lv, 0, WarehouseMaxLevel);
        return WarehouseAmounts[lv];
    }

    /// <summary>消除后按 1:1 还回库存。卡槽升级不再改回收率。</summary>
    public static float RecycleRate => 1f;

    public static int ApplyRecycle(int cleared)
    {
        return Mathf.Max(0, cleared);
    }

    public static int PlatformSize => 10 + Get(Kind.Platform) * 2;

    public static int BoardMin
    {
        get
        {
            int size = PlatformSize;
            return -((size - 1) / 2);
        }
    }

    public static int BoardMax => BoardMin + PlatformSize - 1;

    /// <summary>L0–L3：金币区占当前平台格子的 10% / 15% / 20% / 30%。</summary>
    static readonly float[] GoldZoneFrac = { 0.10f, 0.15f, 0.20f, 0.30f };

    public static float GoldZoneFracAt(int lv)
    {
        lv = Mathf.Clamp(lv, 0, MaxLevel);
        return GoldZoneFrac[lv];
    }

    public static int GoldZonePercentAt(int lv) =>
        Mathf.RoundToInt(GoldZoneFracAt(lv) * 100f);

    public static int GoldZoneCells => GoldZoneCellsAt(Get(Kind.GoldZone));

    public static int GoldZoneCellsAt(int lv)
    {
        int n = Mathf.Max(1, PlatformSize);
        int cells = n * n;
        return Mathf.Clamp(Mathf.RoundToInt(cells * GoldZoneFracAt(lv)), 1, cells);
    }

    public static float GoldMultiplier => 1 + Get(Kind.GoldRate);

    public static int ApplyGold(int amount)
    {
        if (amount <= 0)
            return 0;
        float m = GoldMultiplier;
        if (m <= 1.001f)
            return amount;
        return Mathf.Max(1, Mathf.FloorToInt(amount * m + 0.5f));
    }

    /// <summary>L0–L3：×1 / ×2 / ×3 / ×4。仅肉鸽小节乘到消行和技能分上。</summary>
    public static int ScoreMultiplier =>
        ChapterUtil.IsRoguelikeEncounter ? 1 + Get(Kind.ScoreRate) : 1;

    public static int ApplyScore(int amount)
    {
        if (amount <= 0)
            return 0;
        int m = ScoreMultiplier;
        if (m <= 1)
            return amount;
        return amount * m;
    }

    public static string Name(Kind kind)
    {
        switch (kind)
        {
            case Kind.Warehouse:
                return Loc("Chapter2_UpgradeWarehouse", "仓库");
            case Kind.Recycle:
                return Loc("Chapter2_UpgradeRecycle", "技能卡槽");
            case Kind.Platform:
                return Loc("Chapter2_UpgradePlatform", "平台");
            case Kind.GoldZone:
                return Loc("Chapter2_UpgradeGold", "金币区");
            case Kind.GoldRate:
                return Loc("Chapter2_UpgradeGoldRate", "金币倍率");
            default:
                return Loc("Chapter2_UpgradeScoreRate", "分数倍率");
        }
    }

    public static string Glyph(Kind kind)
    {
        switch (kind)
        {
            case Kind.Warehouse: return "仓";
            case Kind.Recycle: return "槽";
            case Kind.Platform: return "平";
            case Kind.GoldZone: return "区";
            case Kind.GoldRate: return "金";
            default: return "分";
        }
    }

    public static string HelpBlurb(Kind kind)
    {
        switch (kind)
        {
            case Kind.Warehouse:
                return Loc("Chapter2_UpgradeWarehouseBlurb", "右侧仓库容量。开局库存和回收上限随等级提高。倍率回收也不能超过上限。");
            case Kind.Recycle:
                return Loc("Chapter2_UpgradeRecycleBlurb", "本局可携带、购买的技能数量。升一级，槽位更多。");
            case Kind.Platform:
                return Loc("Chapter2_UpgradePlatformBlurb", "落块场地边长。越大越好走位、越好规划。");
            case Kind.GoldZone:
                return Loc("Chapter2_UpgradeGoldBlurb", "随机铺若干块 5–7 格连片的金币区，合计占当前平台的一定百分比。位置每局随机。");
            case Kind.GoldRate:
                return Loc("Chapter2_UpgradeGoldRateBlurb", "本局入账金币倍率。升一级，赚得更多。");
            default:
                return Loc("Chapter2_UpgradeScoreRateBlurb", "消除得分再乘这一档。和块数档位分开，升一级消行和技能分都更快。");
        }
    }

    public static string HelpLevel(Kind kind, int level)
    {
        level = Mathf.Clamp(level, 0, MaxLevelOf(kind));
        string key;
        string fallback;
        switch (kind)
        {
            case Kind.Warehouse:
                key = "Chapter2_UpgradeWarehouseL" + level;
                fallback = level == 0 ? "仓库 80。开局右侧 80 块，回收不能超过这个上限。"
                    : level == 1 ? "仓库 100。"
                    : level == 2 ? "仓库 150。"
                    : "满级 200。回收不能超过这个上限。";
                break;
            case Kind.Recycle:
                key = "Chapter2_UpgradeRecycleL" + level;
                fallback = level == 0 ? "卡槽 5。本局最多携带、购买 5 个技能。"
                    : level == 1 ? "卡槽 7。"
                    : level == 2 ? "卡槽 10。"
                    : "满级 15。本局最多携带、购买 15 个技能。";
                break;
            case Kind.Platform:
                key = "Chapter2_UpgradePlatformL" + level;
                fallback = level == 0 ? "10×10 场地。"
                    : level == 1 ? "12×12，外面 1 圈。按第 8 关：可落、加速、平台会推。"
                    : level == 2 ? "14×14，外面 2 圈。规则同第 8 关外圈。"
                    : "满级 16×16，外面 3 圈，和第 8 关一样大。";
                break;
            case Kind.GoldZone:
                key = "Chapter2_UpgradeGoldL" + level;
                fallback = level == 0 ? "金币区占当前平台的 {0}%。"
                    : level == 1 ? "占当前平台的 {0}%。"
                    : level == 2 ? "占当前平台的 {0}%。"
                    : "满级占当前平台的 {0}%。";
                break;
            case Kind.GoldRate:
                key = "Chapter2_UpgradeGoldRateL" + level;
                fallback = level == 0 ? "按原价入账，倍率 ×1。"
                    : level == 1 ? "本局金币 ×2。"
                    : level == 2 ? "本局金币 ×3。"
                    : "满级 ×4，这一征途金币最肥。";
                break;
            default:
                key = "Chapter2_UpgradeScoreRateL" + level;
                fallback = level == 0 ? "得分 ×1，按块数档位原价入账。"
                    : level == 1 ? "得分 ×2。"
                    : level == 2 ? "得分 ×3。"
                    : "满级 ×4，消行和技能分都乘四。";
                break;
        }
        string text = Loc(key, fallback);
        if (kind == Kind.GoldZone)
            return string.Format(text, GoldZonePercentAt(level));
        return text;
    }

    public static string MaxedText(Kind kind)
    {
        return string.Format(Loc("Chapter2_UpgradeMaxFmt", "已满级 L{0}"), MaxLevelOf(kind));
    }

    public static string ValueText(Kind kind, int level)
    {
        level = Mathf.Clamp(level, 0, MaxLevelOf(kind));
        switch (kind)
        {
            case Kind.Warehouse:
                return string.Format(Loc("Chapter2_UpgradeWarehouseVal", "{0}"), WarehouseStockAt(level));
            case Kind.Recycle:
                return string.Format(Loc("Chapter2_UpgradeRecycleVal", "{0}"), SkillSlotsAt(level));
            case Kind.Platform:
                int n = 10 + level * 2;
                return string.Format(Loc("Chapter2_UpgradePlatformVal", "{0}×{0}"), n);
            case Kind.GoldZone:
                return string.Format(
                    Loc("Chapter2_UpgradeGoldVal", "{0}%"),
                    GoldZonePercentAt(level));
            case Kind.GoldRate:
                return string.Format(Loc("Chapter2_UpgradeGoldRateVal", "×{0}"), 1 + level);
            default:
                return string.Format(Loc("Chapter2_UpgradeScoreRateVal", "×{0}"), 1 + level);
        }
    }

    static string Loc(string key, string fallback)
    {
        string t = LocalizationManager.GetText(key);
        if (string.IsNullOrEmpty(t) || t == key)
            return fallback;
        return t;
    }
}
