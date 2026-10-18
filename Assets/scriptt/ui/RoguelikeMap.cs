// SPDX-License-Identifier: MIT
using System;
using System.Collections.Generic;
using UnityEngine;

public enum RoguelikeNodeKind
{
    Start,
    Fight,
    Elite,
    Rest,
    Shop,
    Event,
    Boss
}

[Serializable]
public class RoguelikeNode
{
    public int id;
    public int floor;
    public int slot;
    public float nx;
    public float ny;
    public RoguelikeNodeKind kind;
    public List<int> next = new List<int>();
}

/// <summary>选关第二 / 三章肉鸽：分层节点图 + 本局路线进度。进度分征途存。</summary>
public static class RoguelikeMap
{
    public const int FloorCount = 5;
    public const int NodeCount = 20;
    public const int Cols = 4;
    public const int CampaignChapter2 = 2;
    public const int CampaignChapter3 = 3;
    public const int CampaignChapter4 = 4;
    const string PrefActiveCampaign = "BoomCube.Rogue.ActiveCampaign";

    /// <summary>2/4=曲线征途，3=静图压力征途。2/3 玩法 21–40，4 玩法 41–60。</summary>
    public static int Campaign { get; private set; } = CampaignChapter2;

    public static bool IsCurveCampaign =>
        Campaign == CampaignChapter2 || Campaign == CampaignChapter4;
    public static bool IsPhotoCampaign => Campaign == CampaignChapter3;

    /// <summary>当前小节关卡号。未开打时视为征途第 1 关。</summary>
    public static int EncounterLevelId => LevelIdForNode(Mathf.Max(0, pendingId));

    public static int LevelIdForNode(int nodeId)
    {
        int idx = Mathf.Clamp(nodeId, 0, NodeCount - 1);
        int first = Campaign == CampaignChapter4
            ? ChapterUtil.Chapter3FirstLevelId
            : ChapterUtil.Chapter2FirstLevelId;
        return first + idx;
    }

    static string PrefKey(string name) => PrefKey(Campaign, name);

    static string PrefKey(int campaign, string name)
    {
        string prefix = campaign == CampaignChapter4 ? "BoomCube.Rogue4."
            : campaign == CampaignChapter3 ? "BoomCube.Rogue3."
            : "BoomCube.Rogue2.";
        return prefix + name;
    }

    public static int NormalizeCampaign(int campaign)
    {
        if (campaign == CampaignChapter3) return CampaignChapter3;
        if (campaign == CampaignChapter4) return CampaignChapter4;
        return CampaignChapter2;
    }

    static bool campaignReady;
    static RoguelikeNode[] nodes;
    static int seed;
    static int currentId = -1;
    static int pendingId = -1;
    static readonly HashSet<int> cleared = new HashSet<int>();

    public static bool ActiveEncounter => pendingId >= 0;

    /// <summary>本局尚未打过任何节点：第一节战斗。</summary>
    public static bool IsFirstEncounter
    {
        get
        {
            Ensure();
            return pendingId >= 0 && cleared.Count == 0;
        }
    }

    /// <summary>肉鸽当前小节下标（0=第一节）。仅征途进行中为真。</summary>
    public static bool IsEncounterSection(int sectionIndex)
    {
        Ensure();
        return pendingId >= 0 && pendingId == sectionIndex;
    }

    public static IReadOnlyList<RoguelikeNode> Nodes
    {
        get
        {
            Ensure();
            return nodes;
        }
    }

    public static int CurrentId
    {
        get
        {
            Ensure();
            return currentId;
        }
    }

    /// <summary>正在打的节点。未开打为 -1。</summary>
    public static int PendingId
    {
        get
        {
            Ensure();
            return pendingId;
        }
    }

    public static int SelectedId { get; set; } = -1;

    public static int Seed
    {
        get
        {
            Ensure();
            return seed;
        }
    }

    public static float Progress01
    {
        get
        {
            Ensure();
            if (nodes == null || nodes.Length == 0) return 0f;
            return Mathf.Clamp01(cleared.Count / (float)nodes.Length);
        }
    }

    public static float Progress01Of(int campaign)
    {
        int c = NormalizeCampaign(campaign);
        if (c == Campaign)
            return Progress01;
        string raw = PlayerPrefs.GetString(PrefKey(c, "Cleared"), "");
        if (string.IsNullOrEmpty(raw))
            return 0f;
        int n = 0;
        string[] parts = raw.Split(',');
        for (int i = 0; i < parts.Length; i++)
        {
            if (int.TryParse(parts[i], out int id) && id >= 0 && id < NodeCount)
                n++;
        }
        return Mathf.Clamp01(n / (float)NodeCount);
    }

    public static void SetCampaign(int campaign)
    {
        int c = NormalizeCampaign(campaign);
        if (campaignReady && Campaign == c && nodes != null && nodes.Length == NodeCount)
            return;
        BindCampaign(c);
        nodes = null;
        Chapter2RunUpgrades.Invalidate();
        Ensure();
    }

    static void BindCampaign(int campaign)
    {
        Campaign = NormalizeCampaign(campaign);
        campaignReady = true;
        PlayerPrefs.SetInt(PrefActiveCampaign, Campaign);
        PlayerPrefs.Save();
    }

    public static void Ensure()
    {
        if (!campaignReady)
        {
            Campaign = NormalizeCampaign(PlayerPrefs.GetInt(PrefActiveCampaign, CampaignChapter2));
            campaignReady = true;
        }
        if (nodes != null && nodes.Length != NodeCount)
            nodes = null;
        if (nodes != null && nodes.Length > 0) return;
        seed = PlayerPrefs.GetInt(PrefKey("Seed"), 0);
        if (seed == 0)
        {
            seed = UnityEngine.Random.Range(1, int.MaxValue);
            PlayerPrefs.SetInt(PrefKey("Seed"), seed);
            PlayerPrefs.Save();
        }
        nodes = Build(seed);
        if (!PlayerPrefs.HasKey(PrefKey("Current")))
            currentId = -1;
        else
            currentId = PlayerPrefs.GetInt(PrefKey("Current"), -1);
        pendingId = PlayerPrefs.GetInt(PrefKey("Pending"), -1);
        cleared.Clear();
        string raw = PlayerPrefs.GetString(PrefKey("Cleared"), "");
        if (!string.IsNullOrEmpty(raw))
        {
            string[] parts = raw.Split(',');
            for (int i = 0; i < parts.Length; i++)
            {
                if (int.TryParse(parts[i], out int id))
                    cleared.Add(id);
            }
        }
        // 旧存档把未开打的当前位置写成起点 0，继续会跳进第二节
        if (currentId == 0 && cleared.Count == 0)
            currentId = -1;
        RunScore = Mathf.Max(0, PlayerPrefs.GetInt(PrefKey("RunScore"), 0));
        Chapter2RunUpgrades.Load();
        if (currentId >= NodeCount)
            currentId = -1;
        if (pendingId >= NodeCount)
            pendingId = -1;
        if (cleared.Count > 0)
        {
            var drop = new List<int>();
            foreach (int id in cleared)
            {
                if (id < 0 || id >= NodeCount)
                    drop.Add(id);
            }
            for (int i = 0; i < drop.Count; i++)
                cleared.Remove(drop[i]);
        }
        if (SelectedId < 0)
            SelectedId = FirstReachableId();
    }

    public static void ResetRun(bool clearSkills = true)
    {
        Chapter2RunUpgrades.Reset();
        PlayerPrefs.DeleteKey(PrefKey("Seed"));
        PlayerPrefs.DeleteKey(PrefKey("Current"));
        PlayerPrefs.DeleteKey(PrefKey("Cleared"));
        PlayerPrefs.DeleteKey(PrefKey("Pending"));
        PlayerPrefs.DeleteKey(PrefKey("RunScore"));
        PlayerPrefs.Save();
        nodes = null;
        currentId = -1;
        pendingId = -1;
        SelectedId = -1;
        cleared.Clear();
        RunScore = 0;
        SectionStartGold = 0;
        if (clearSkills)
            SkillLoadout.Clear();
        else
            SkillLoadout.KeepPicksOnNextStart();
        AnalyticsManager.Instance?.ClearRoguelikeRun();
        Ensure();
    }

    /// <summary>清空第二 / 三 / 四章肉鸽进度，回到未开打。</summary>
    public static void ResetAllRuns()
    {
        int[] all = { CampaignChapter2, CampaignChapter3, CampaignChapter4 };
        for (int i = 0; i < all.Length; i++)
        {
            BindCampaign(all[i]);
            nodes = null;
            Chapter2RunUpgrades.Invalidate();
            ResetRun();
        }
        BindCampaign(CampaignChapter2);
        PlayerPrefs.DeleteKey(PrefActiveCampaign);
        PlayerPrefs.Save();
        campaignReady = false;
        nodes = null;
    }

    /// <summary>失败后整次征途作废，从第一节战斗重新开始。</summary>
    public static bool TryRestartFromFirst(out int levelId)
    {
        ResetRun(clearSkills: false);
        return TryBeginNextEncounter(out levelId);
    }

    public static RoguelikeNode Get(int id)
    {
        RoguelikeNode n = FindNode(id);
        if (n != null) return n;
        Ensure();
        return nodes != null && nodes.Length > 0 ? nodes[0] : null;
    }

    static RoguelikeNode FindNode(int id)
    {
        Ensure();
        if (nodes == null || id < 0) return null;
        for (int i = 0; i < nodes.Length; i++)
        {
            if (nodes[i].id == id)
                return nodes[i];
        }
        return null;
    }

    public static bool IsCleared(int id) => cleared.Contains(id);

    public static bool IsReachable(int id)
    {
        Ensure();
        if (id < 0 || IsCleared(id)) return false;
        if (!DemoGate.IsRoguelikeNodeInDemo(id)) return false;
        if (currentId < 0)
            return nodes != null && nodes.Length > 0 && id == nodes[0].id;
        RoguelikeNode cur = FindNode(currentId);
        if (cur == null || cur.next == null) return false;
        for (int i = 0; i < cur.next.Count; i++)
        {
            if (cur.next[i] == id)
                return true;
        }
        return false;
    }

    public static int FirstReachableId()
    {
        Ensure();
        if (nodes == null || nodes.Length == 0) return -1;
        if (currentId < 0)
            return nodes[0].id;
        RoguelikeNode cur = FindNode(currentId);
        if (cur != null && cur.next != null && cur.next.Count > 0)
        {
            int next = cur.next[0];
            return DemoGate.IsRoguelikeNodeInDemo(next) ? next : -1;
        }
        return -1;
    }

    /// <summary>当前进度的下一节点，含试玩未开放的 31 及之后。</summary>
    public static int PeekNextNodeId()
    {
        Ensure();
        if (nodes == null || nodes.Length == 0) return -1;
        if (currentId < 0)
            return nodes[0].id;
        RoguelikeNode cur = FindNode(currentId);
        if (cur != null && cur.next != null && cur.next.Count > 0)
            return cur.next[0];
        return -1;
    }

    public static bool TryBeginSelected(out int levelId)
    {
        return TryBeginNextEncounter(out levelId);
    }

    /// <summary>从当前进度继续：跳过憩/店/事，进入下一场战斗。新开局从第一节开始。</summary>
    public static bool TryBeginNextEncounter(out int levelId)
    {
        levelId = 0;
        Ensure();
        for (int n = 0; n < NodeCount + 2; n++)
        {
            int id = FirstReachableId();
            if (id < 0) return false;
            RoguelikeNode node = FindNode(id);
            if (node == null || !IsReachable(id)) return false;
            if (node.kind == RoguelikeNodeKind.Rest
                || node.kind == RoguelikeNodeKind.Shop
                || node.kind == RoguelikeNodeKind.Event
                || node.kind == RoguelikeNodeKind.Start)
            {
                CompleteNode(id);
                continue;
            }
            return TryBeginNode(id, out levelId);
        }
        return false;
    }

    public static bool TryBeginNode(int id, out int levelId)
    {
        levelId = 0;
        Ensure();
        if (!IsReachable(id))
            return false;

        RoguelikeNode node = Get(id);
        SelectedId = id;
        if (node.kind == RoguelikeNodeKind.Rest
            || node.kind == RoguelikeNodeKind.Shop
            || node.kind == RoguelikeNodeKind.Event
            || node.kind == RoguelikeNodeKind.Start)
        {
            CompleteNode(id);
            return false;
        }

        pendingId = id;
        PlayerPrefs.SetInt(PrefKey("Pending"), pendingId);
        PlayerPrefs.Save();
        levelId = LevelIdForNode(id);
        InstallEncounterConfig(node.kind, levelId);
        var analytics = AnalyticsManager.Instance;
        if (analytics != null)
        {
            if (cleared.Count == 0)
                analytics.NotifyRoguelikeRunStart();
            analytics.NotifyRoguelikeNodeEnter(id);
        }
        return true;
    }

    /// <summary>离开肉鸽去打其它章时，丢掉未完成的遇遇，不记通关。</summary>
    public static void CancelPendingEncounter()
    {
        if (pendingId < 0)
            return;
        pendingId = -1;
        PlayerPrefs.SetInt(PrefKey("Pending"), -1);
        PlayerPrefs.Save();
    }

    public static bool IsBossPending()
    {
        if (pendingId < 0) return false;
        RoguelikeNode n = FindNode(pendingId);
        return n != null && n.kind == RoguelikeNodeKind.Boss;
    }

    public static bool IsRunCleared()
    {
        Ensure();
        if (nodes == null || nodes.Length == 0) return false;
        return IsCleared(nodes[nodes.Length - 1].id);
    }

    /// <summary>第二章肉鸽遇遇达线且不是 Boss：走小节完成，不是 Run 结束。</summary>
    public static bool ShouldSectionComplete()
    {
        if (!ChapterUtil.IsRoguelikeEncounter)
            return false;
        return ActiveEncounter && !IsBossPending();
    }

    public static int SectionStartGold { get; private set; }
    public static int RunScore { get; private set; }

    public static void MarkSectionStart()
    {
        SectionStartGold = GoldWallet.GetRun();
        Chapter2SectionComplete.ClearLatch();
    }

    public static int SectionGoldEarned()
    {
        return Mathf.Max(0, GoldWallet.GetRun() - SectionStartGold);
    }

    public static void AddSectionScoreToRun(int sectionScore)
    {
        RunScore += Mathf.Max(0, sectionScore);
        PlayerPrefs.SetInt(PrefKey("RunScore"), RunScore);
        PlayerPrefs.Save();
    }

    /// <summary>结束当前遇遇，跳过憩/店/事，装上下一战/精/首领配置。没有下一战返回 false。</summary>
    public static bool TryAdvanceToNextEncounter()
    {
        CompletePendingIfAny();
        if (!TryBeginNextEncounter(out _))
            return false;
        ApplyInstalledConfigToStatus();
        return true;
    }

    static void ApplyInstalledConfigToStatus()
    {
        StatusContant.levelIndex = EncounterLevelId;
        if (LevelConfigLoader.Instance == null) return;
        LevelConfig cfg = LevelConfigLoader.Instance.GetLevel(EncounterLevelId);
        StatusContant.levelConfig = cfg;
        if (cfg != null && cfg.difficultyObject != null && cfg.difficultyObject.paramsData != null)
            StatusContant.colorTypes = GameUtils.ConvertTypes(cfg.difficultyObject.paramsData.colorTypes);
    }

    public static void CompletePendingIfAny()
    {
        if (pendingId < 0) return;
        int id = pendingId;
        bool boss = IsBossPending();
        CompleteNode(pendingId);
        var analytics = AnalyticsManager.Instance;
        analytics?.NotifyRoguelikeNodeComplete(id);
        if (boss || IsRunCleared())
            analytics?.NotifyRoguelikeRunComplete();
    }

    static void CompleteNode(int id)
    {
        Ensure();
        cleared.Add(id);
        currentId = id;
        pendingId = -1;
        SelectedId = FirstReachableId();
        PlayerPrefs.SetInt(PrefKey("Current"), currentId);
        PlayerPrefs.SetInt(PrefKey("Pending"), -1);
        PlayerPrefs.SetString(PrefKey("Cleared"), string.Join(",", cleared));
        PlayerPrefs.Save();
    }

    /// <summary>
    /// 每两节一档：档内 +50，换档约 +300。
    /// 150 200 · 500 550 · 800 850 · 1100 1150 · …
    /// </summary>
    static readonly int[] SectionTargetScores =
    {
        150, 200, 500, 550, 800,
        850, 1100, 1150, 1400, 1450,
        1700, 1750, 2000, 2050, 2300,
        2350, 2600, 2650, 2900, 2950
    };

    /// <summary>
    /// 第二章前十节朝向：躺地越多越难。Y躺地 / X竖板 / Z侧墙。精英、首领跟小节走。
    /// </summary>
    static readonly float[][] Chapter2SectionShape =
    {
        new[] { 0.00f, 0.50f, 0.50f },
        new[] { 0.00f, 0.45f, 0.55f },
        new[] { 0.10f, 0.45f, 0.45f },
        new[] { 0.15f, 0.42f, 0.43f },
        new[] { 0.20f, 0.40f, 0.40f },
        new[] { 0.25f, 0.38f, 0.37f },
        new[] { 0.30f, 0.35f, 0.35f },
        new[] { 0.35f, 0.32f, 0.33f },
        new[] { 0.40f, 0.30f, 0.30f },
        new[] { 0.45f, 0.28f, 0.27f }
    };

    public static int TargetScoreForSection(int nodeId)
    {
        int i = Mathf.Clamp(nodeId, 0, SectionTargetScores.Length - 1);
        return SectionTargetScores[i];
    }

    static bool TryGetChapter2Shape(int nodeId, out float[] weights)
    {
        weights = null;
        if (Campaign != CampaignChapter2)
            return false;
        if (nodeId < 0 || nodeId >= Chapter2SectionShape.Length)
            return false;
        float[] src = Chapter2SectionShape[nodeId];
        weights = new[] { src[0], src[1], src[2] };
        return true;
    }

    public static int NodeIdForLevel(int levelId)
    {
        if (levelId >= ChapterUtil.Chapter3FirstLevelId
            && levelId < ChapterUtil.Chapter3FirstLevelId + NodeCount)
            return levelId - ChapterUtil.Chapter3FirstLevelId;
        if (levelId >= ChapterUtil.Chapter2FirstLevelId
            && levelId <= ChapterUtil.Chapter2LastLevelId)
            return levelId - ChapterUtil.Chapter2FirstLevelId;
        return -1;
    }

    static void InstallEncounterConfig(RoguelikeNodeKind kind, int levelId)
    {
        if (LevelConfigLoader.Instance == null) return;
        int srcId = 4;
        if (kind == RoguelikeNodeKind.Elite)
            srcId = 6;
        else if (kind == RoguelikeNodeKind.Boss)
            srcId = 10;

        LevelConfig src = null;
        if (LevelConfigLoader.Instance.HasLevel(srcId))
            src = LevelConfigLoader.Instance.GetLevel(srcId);
        if (src == null && LevelConfigLoader.Instance.HasLevel(4))
            src = LevelConfigLoader.Instance.GetLevel(4);
        if (src == null) return;

        LevelConfig copy = JsonUtility.FromJson<LevelConfig>(JsonUtility.ToJson(src));
        copy.levelId = levelId;
        copy.num = ((levelId - 1) % ChapterUtil.LevelsPerChapter + 1).ToString();
        if (copy.difficultyObject?.paramsData != null)
        {
            int first = Campaign == CampaignChapter4
                ? ChapterUtil.Chapter3FirstLevelId
                : ChapterUtil.Chapter2FirstLevelId;
            int nodeId = levelId - first;
            copy.difficultyObject.paramsData.targetScore = TargetScoreForSection(nodeId);
            copy.difficultyObject.paramsData.timeLimitSeconds = Campaign == CampaignChapter4
                ? Chapter3TimedClearMode.PeekTimeLimitForLevel(levelId)
                : 0f;
            if (TryGetChapter2Shape(nodeId, out float[] shape))
                copy.difficultyObject.paramsData.shapeProbability = shape;
        }
        LevelConfigLoader.Instance.PutEncounterOverride(copy);
    }

    public static RoguelikeNode[] Build(int mapSeed)
    {
        var rng = new System.Random(mapSeed);
        int rows = NodeCount / Cols;
        var all = new RoguelikeNode[NodeCount];
        for (int i = 0; i < NodeCount; i++)
        {
            int row = i / Cols;
            int colInRow = i % Cols;
            int col = (row % 2 == 1) ? Cols - 1 - colInRow : colInRow;
            float x = (col + 0.5f) / Cols;
            float y = rows <= 1 ? 0f : row / (float)(rows - 1);
            all[i] = NewNode(i, row, col, x, y, PickKind(rng, i));
            if (i > 0)
                all[i - 1].next.Add(all[i].id);
        }
        return all;
    }

    static RoguelikeNode NewNode(int id, int floor, int slot, float x, float y, RoguelikeNodeKind kind)
    {
        return new RoguelikeNode
        {
            id = id,
            floor = floor,
            slot = slot,
            nx = x,
            ny = y,
            kind = kind,
            next = new List<int>()
        };
    }

    static RoguelikeNodeKind PickKind(System.Random rng, int index)
    {
        _ = rng;
        if (index == 0) return RoguelikeNodeKind.Fight;
        if (index == NodeCount - 1) return RoguelikeNodeKind.Boss;
        if (index == 4 || index == 9 || index == 14)
            return RoguelikeNodeKind.Elite;
        return RoguelikeNodeKind.Fight;
    }

    public static string KindName(RoguelikeNodeKind kind)
    {
        switch (kind)
        {
            case RoguelikeNodeKind.Start: return Loc("Rogue_Kind_Start", "起点");
            case RoguelikeNodeKind.Fight: return Loc("Rogue_Kind_Fight", "战斗");
            case RoguelikeNodeKind.Elite: return Loc("Rogue_Kind_Elite", "精英");
            case RoguelikeNodeKind.Rest: return Loc("Rogue_Kind_Rest", "休整");
            case RoguelikeNodeKind.Shop: return Loc("Rogue_Kind_Shop", "商店");
            case RoguelikeNodeKind.Event: return Loc("Rogue_Kind_Event", "事件");
            case RoguelikeNodeKind.Boss: return Loc("Rogue_Kind_Boss", "首领");
            default: return "";
        }
    }

    public static string KindTip(RoguelikeNodeKind kind)
    {
        switch (kind)
        {
            case RoguelikeNodeKind.Start: return Loc("Rogue_Tip_Start", "从这里出发，选择相连的下一站。");
            case RoguelikeNodeKind.Fight: return Loc("Rogue_Tip_Fight", "进入一场方块对局。");
            case RoguelikeNodeKind.Elite: return Loc("Rogue_Tip_Elite", "更难的对局，过关分更高。");
            case RoguelikeNodeKind.Rest: return Loc("Rogue_Tip_Rest", "稍作停留，直接通往下一层。");
            case RoguelikeNodeKind.Shop: return Loc("Rogue_Tip_Shop", "商店稍后开放，先记入路线。");
            case RoguelikeNodeKind.Event: return Loc("Rogue_Tip_Event", "随机事件稍后开放，先记入路线。");
            case RoguelikeNodeKind.Boss: return Loc("Rogue_Tip_Boss", "本章终点。");
            default: return "";
        }
    }

    static string Loc(string key, string fallback)
    {
        string t = LocalizationManager.GetText(key);
        if (string.IsNullOrEmpty(t) || t == key) return fallback;
        return t;
    }
}
