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

/// <summary>第二章肉鸽：分层节点图 + 本局路线进度。</summary>
public static class RoguelikeMap
{
    public const int FloorCount = 5;
    public const int NodeCount = 30;
    public const int Cols = 6;
    public const int EncounterLevelId = 2001;

    const string PrefSeed = "BoomCube.Rogue2.Seed";
    const string PrefCurrent = "BoomCube.Rogue2.Current";
    const string PrefCleared = "BoomCube.Rogue2.Cleared";
    const string PrefPending = "BoomCube.Rogue2.Pending";

    static RoguelikeNode[] nodes;
    static int seed;
    static int currentId = -1;
    static int pendingId = -1;
    static readonly HashSet<int> cleared = new HashSet<int>();

    public static bool ActiveEncounter => pendingId >= 0;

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
            if (nodes == null || nodes.Length <= 1) return 0f;
            return Mathf.Clamp01(cleared.Count / (float)(nodes.Length - 1));
        }
    }

    public static void Ensure()
    {
        if (nodes != null && nodes.Length > 0) return;
        seed = PlayerPrefs.GetInt(PrefSeed, 0);
        if (seed == 0)
        {
            seed = UnityEngine.Random.Range(1, int.MaxValue);
            PlayerPrefs.SetInt(PrefSeed, seed);
            PlayerPrefs.Save();
        }
        nodes = Build(seed);
        currentId = PlayerPrefs.GetInt(PrefCurrent, nodes[0].id);
        pendingId = PlayerPrefs.GetInt(PrefPending, -1);
        cleared.Clear();
        string raw = PlayerPrefs.GetString(PrefCleared, "");
        if (!string.IsNullOrEmpty(raw))
        {
            string[] parts = raw.Split(',');
            for (int i = 0; i < parts.Length; i++)
            {
                if (int.TryParse(parts[i], out int id))
                    cleared.Add(id);
            }
        }
        if (SelectedId < 0)
            SelectedId = FirstReachableId();
    }

    public static void ResetRun()
    {
        PlayerPrefs.DeleteKey(PrefSeed);
        PlayerPrefs.DeleteKey(PrefCurrent);
        PlayerPrefs.DeleteKey(PrefCleared);
        PlayerPrefs.DeleteKey(PrefPending);
        PlayerPrefs.Save();
        nodes = null;
        currentId = -1;
        pendingId = -1;
        SelectedId = -1;
        cleared.Clear();
        RunScore = 0;
        SectionStartGold = 0;
        Ensure();
    }

    /// <summary>失败后整次征途作废，从第一节战斗重新开始。</summary>
    public static bool TryRestartFromFirst(out int levelId)
    {
        ResetRun();
        Ensure();
        for (int n = 0; n < NodeCount + 2; n++)
        {
            int id = FirstReachableId();
            RoguelikeNode node = Get(id);
            if (node == null)
            {
                levelId = 0;
                return false;
            }
            if (node.kind == RoguelikeNodeKind.Rest
                || node.kind == RoguelikeNodeKind.Shop
                || node.kind == RoguelikeNodeKind.Event)
            {
                if (!IsReachable(id))
                {
                    levelId = 0;
                    return false;
                }
                CompleteNode(id);
                continue;
            }
            if (node.kind == RoguelikeNodeKind.Start)
            {
                levelId = 0;
                return false;
            }
            SelectedId = id;
            return TryBeginNode(id, out levelId);
        }
        levelId = 0;
        return false;
    }

    public static RoguelikeNode Get(int id)
    {
        Ensure();
        for (int i = 0; i < nodes.Length; i++)
        {
            if (nodes[i].id == id)
                return nodes[i];
        }
        return nodes[0];
    }

    public static bool IsCleared(int id) => cleared.Contains(id);

    public static bool IsReachable(int id)
    {
        Ensure();
        if (IsCleared(id)) return false;
        RoguelikeNode cur = Get(currentId);
        if (cur.kind == RoguelikeNodeKind.Start && cur.id == id)
            return false;
        if (cur.next != null)
        {
            for (int i = 0; i < cur.next.Count; i++)
            {
                if (cur.next[i] == id)
                    return true;
            }
        }
        return false;
    }

    public static int FirstReachableId()
    {
        Ensure();
        RoguelikeNode cur = Get(currentId);
        if (cur.next != null && cur.next.Count > 0)
            return cur.next[0];
        return cur.id;
    }

    public static bool TryBeginSelected(out int levelId)
    {
        levelId = 0;
        Ensure();
        int id = SelectedId;
        if (id < 0) id = FirstReachableId();
        if (!IsReachable(id))
            return false;
        return TryBeginNode(id, out levelId);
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
            || node.kind == RoguelikeNodeKind.Event)
        {
            CompleteNode(id);
            return false;
        }

        pendingId = id;
        PlayerPrefs.SetInt(PrefPending, pendingId);
        PlayerPrefs.Save();
        levelId = EncounterLevelId;
        InstallEncounterConfig(node.kind);
        return true;
    }

    public static bool IsBossPending()
    {
        if (pendingId < 0) return false;
        return Get(pendingId).kind == RoguelikeNodeKind.Boss;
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
    }

    /// <summary>结束当前遇遇，跳过憩/店/事，装上下一战/精/首领配置。没有下一战返回 false。</summary>
    public static bool TryAdvanceToNextEncounter()
    {
        CompletePendingIfAny();
        Ensure();
        for (int n = 0; n < NodeCount + 2; n++)
        {
            int id = FirstReachableId();
            RoguelikeNode node = Get(id);
            if (node == null) return false;
            if (node.kind == RoguelikeNodeKind.Rest
                || node.kind == RoguelikeNodeKind.Shop
                || node.kind == RoguelikeNodeKind.Event)
            {
                if (!IsReachable(id)) return false;
                CompleteNode(id);
                continue;
            }
            if (node.kind == RoguelikeNodeKind.Start)
                return false;
            if (!IsReachable(id)) return false;
            pendingId = id;
            SelectedId = id;
            PlayerPrefs.SetInt(PrefPending, pendingId);
            PlayerPrefs.Save();
            InstallEncounterConfig(node.kind);
            ApplyInstalledConfigToStatus();
            return true;
        }
        return false;
    }

    static void ApplyInstalledConfigToStatus()
    {
        if (LevelConfigLoader.Instance == null) return;
        LevelConfig cfg = LevelConfigLoader.Instance.GetLevel(EncounterLevelId);
        StatusContant.levelConfig = cfg;
        if (cfg != null && cfg.difficultyObject != null && cfg.difficultyObject.paramsData != null)
            StatusContant.colorTypes = GameUtils.ConvertTypes(cfg.difficultyObject.paramsData.colorTypes);
    }

    public static void CompletePendingIfAny()
    {
        if (pendingId < 0) return;
        CompleteNode(pendingId);
    }

    static void CompleteNode(int id)
    {
        Ensure();
        cleared.Add(id);
        currentId = id;
        pendingId = -1;
        SelectedId = FirstReachableId();
        PlayerPrefs.SetInt(PrefCurrent, currentId);
        PlayerPrefs.SetInt(PrefPending, -1);
        PlayerPrefs.SetString(PrefCleared, string.Join(",", cleared));
        PlayerPrefs.Save();
    }

    static void InstallEncounterConfig(RoguelikeNodeKind kind)
    {
        if (LevelConfigLoader.Instance == null) return;
        int srcId = 4;
        int score = 40;
        if (kind == RoguelikeNodeKind.Elite)
        {
            srcId = 6;
            score = 90;
        }
        else if (kind == RoguelikeNodeKind.Boss)
        {
            srcId = 10;
            score = 250;
        }

        LevelConfig src = null;
        if (LevelConfigLoader.Instance.HasLevel(srcId))
            src = LevelConfigLoader.Instance.GetLevel(srcId);
        if (src == null && LevelConfigLoader.Instance.HasLevel(4))
            src = LevelConfigLoader.Instance.GetLevel(4);
        if (src == null) return;

        LevelConfig copy = JsonUtility.FromJson<LevelConfig>(JsonUtility.ToJson(src));
        copy.levelId = EncounterLevelId;
        copy.num = "R";
        if (copy.difficultyObject?.paramsData != null)
        {
            copy.difficultyObject.paramsData.targetScore = score;
            copy.difficultyObject.paramsData.timeLimitSeconds = 0f;
        }
        LevelConfigLoader.Instance.PutLevel(copy);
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
        if (index == 0) return RoguelikeNodeKind.Start;
        if (index == NodeCount - 1) return RoguelikeNodeKind.Boss;
        int r = rng.Next(100);
        if (index == 7 || index == 15 || index == 23)
            return RoguelikeNodeKind.Elite;
        if (index == 5 || index == 12 || index == 20)
            return r < 50 ? RoguelikeNodeKind.Rest : RoguelikeNodeKind.Shop;
        if (index == 9 || index == 18)
            return RoguelikeNodeKind.Event;
        if (r < 8) return RoguelikeNodeKind.Event;
        if (r < 14) return RoguelikeNodeKind.Rest;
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
