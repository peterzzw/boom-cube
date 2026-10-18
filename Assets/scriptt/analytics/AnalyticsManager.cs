using System;
using System.Collections.Generic;
using UnityEngine;
#if !(UNITY_STANDALONE_WIN || UNITY_STANDALONE_LINUX || UNITY_STANDALONE_OSX || UNITY_EDITOR || STEAMWORKS_WIN || STEAMWORKS_LIN_OSX)
#define DISABLESTEAMWORKS
#endif
#if !DISABLESTEAMWORKS
using Steamworks;
#endif

/// <summary>
/// 独立埋点入口。玩法脚本只调用 Track / 计数，不发 HTTP。
/// </summary>
public class AnalyticsManager : MonoBehaviour
{
    public static AnalyticsManager Instance { get; private set; }

    public static bool EnableDebugLog
    {
        get => forceDebug || AnalyticsConfig.DebugLog;
        set => forceDebug = value;
    }

    static bool forceDebug;
    static readonly string[] SkillIds =
    {
        "double_drop", "range_clear", "azimuth_merge", "azimuth_clear",
        "range_merge", "global_collapse", "smart_fill", "passive_range_clear",
        "passive_azimuth_clear", "passive_azimuth_merge", "passive_range_merge", "passive_smart_fill",
        "chain_clear"
    };

    const string AttemptPref = "BoomCube.Analytics.Attempt.";
    const string RogueRunPref = "BoomCube.Analytics.RogueRunId";
    const string RogueRunStartPref = "BoomCube.Analytics.RogueRunStart";

    AnalyticsQueue queue;
    AnalyticsUploader uploader;
    string sessionId;
    string steamId;
    string runId;
    float sessionStartUnscaled;
    bool gameStartSent;
    bool quitting;

    bool levelActive;
    bool levelFinished;
    int levelAttempt;
    int levelChapter;
    int levelNo;
    float levelElapsed;
    string failReason = "unknown";
    int blocksPlaced;
    int lineClearCount;
    int hardDropCount;
    int rotateCount;
    int moveCount;
    int skillUseCount;

    readonly HashSet<int> chaptersEntered = new HashSet<int>();
    readonly HashSet<int> chaptersCompleted = new HashSet<int>();
    readonly HashSet<int> nodesCompleted = new HashSet<int>();
    bool runStarted;
    bool runFinished;
    float rogueRunStartUnscaled;

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
    static void Boot()
    {
        Ensure();
    }

    public static AnalyticsManager Ensure()
    {
        if (Instance != null) return Instance;
        var go = new GameObject(nameof(AnalyticsManager));
        DontDestroyOnLoad(go);
        return go.AddComponent<AnalyticsManager>();
    }

    void Awake()
    {
        if (Instance != null && Instance != this)
        {
            Destroy(gameObject);
            return;
        }
        Instance = this;
        DontDestroyOnLoad(gameObject);
        sessionId = Guid.NewGuid().ToString();
        sessionStartUnscaled = Time.unscaledTime;
        queue = new AnalyticsQueue();
        queue.Load();
        steamId = ReadSteamIdSafe();
        if (!string.IsNullOrEmpty(steamId))
            queue.FillSteamId(steamId);
        RestoreRoguelikeRun();
        uploader = new AnalyticsUploader(this, queue);
        uploader.Start();
        SendGameStart();
    }

    void OnDestroy()
    {
        if (Instance == this)
            Instance = null;
        uploader?.Stop();
        queue?.Save();
    }

    void Update()
    {
        if (levelActive && !levelFinished)
            levelElapsed += Time.deltaTime;

        if (string.IsNullOrEmpty(steamId) && Time.frameCount % 60 == 0)
        {
            steamId = ReadSteamIdSafe();
            if (!string.IsNullOrEmpty(steamId))
                queue.FillSteamId(steamId);
        }
    }

    void OnApplicationQuit()
    {
        if (quitting) return;
        quitting = true;
        NotifyQuitIfPlaying();
        SendGameExit("quit");
        queue?.Save();
        uploader?.RequestImmediate();
    }

    void OnApplicationPause(bool pause)
    {
        if (pause)
            queue?.Save();
    }

    public void Track(string eventName)
    {
        Track(eventName, null);
    }

    public void Track(string eventName, object data)
    {
        Dictionary<string, object> dict = data as Dictionary<string, object>;
        Track(eventName, dict);
    }

    public void Track(string eventName, Dictionary<string, object> data)
    {
        if (string.IsNullOrEmpty(eventName) || queue == null)
            return;
        try
        {
            if (string.IsNullOrEmpty(steamId))
                steamId = ReadSteamIdSafe();

            var evt = new AnalyticsEvent
            {
                event_id = Guid.NewGuid().ToString(),
                steam_id = steamId ?? "",
                session_id = sessionId,
                run_id = string.IsNullOrEmpty(runId) ? null : runId,
                chapter = eventName == "game_start" || eventName == "game_exit" ? null : CurrentChapter(),
                level = eventName == "game_start" || eventName == "game_exit" ? null : CurrentLevel(),
                event_name = eventName,
                client_time = NowClientTime(),
                game_version = Application.version,
                data = data,
                important = eventName == "level_complete"
                    || eventName == "level_fail"
                    || eventName == "game_exit"
            };
            queue.Enqueue(evt);
            if (EnableDebugLog)
                Debug.Log("[Analytics] Track " + eventName);
            if (evt.important)
                uploader?.RequestImmediate();
        }
        catch (Exception e)
        {
            Debug.LogWarning("[Analytics] Track failed: " + e.Message);
        }
    }

    public static string SkillId(int index)
    {
        if (index >= 0 && index < SkillIds.Length)
            return SkillIds[index];
        return "skill_" + index;
    }

    public static string NodeId(int nodeId)
    {
        return "node_" + nodeId.ToString("00");
    }

    public void NotifyChapterEnter(int chapter)
    {
        if (chapter < 1 || !chaptersEntered.Add(chapter))
            return;
        Track("chapter_enter", new Dictionary<string, object> { { "chapter", chapter } });
    }

    public void NotifyChapterComplete(int chapter)
    {
        if (chapter < 1 || !chaptersCompleted.Add(chapter))
            return;
        Track("chapter_complete", new Dictionary<string, object> { { "chapter", chapter } });
    }

    public void NotifyLevelStart()
    {
        if (levelActive && !levelFinished)
            return;
        levelChapter = ChapterUtil.GetChapter();
        levelNo = Mathf.Max(1, StatusContant.levelIndex);
        levelAttempt = NextAttempt(levelChapter, levelNo);
        levelActive = true;
        levelFinished = false;
        levelElapsed = 0f;
        failReason = "unknown";
        blocksPlaced = 0;
        lineClearCount = 0;
        hardDropCount = 0;
        rotateCount = 0;
        moveCount = 0;
        skillUseCount = 0;
        NotifyChapterEnter(levelChapter);
        Track("level_start", new Dictionary<string, object> { { "attempt", levelAttempt } });
    }

    public void NotifyLevelComplete()
    {
        if (!levelActive || levelFinished)
            return;
        levelFinished = true;
        levelActive = false;
        var data = BuildLevelEndData();
        Track("level_complete", data);
        int lastInChapter = levelChapter * ChapterUtil.LevelsPerChapter;
        if (levelNo == lastInChapter)
            NotifyChapterComplete(levelChapter);
    }

    public void NotifyLevelFail(string reason)
    {
        if (!string.IsNullOrEmpty(reason))
            failReason = reason;
        if (!levelActive || levelFinished)
            return;
        levelFinished = true;
        levelActive = false;
        if (failReason != "height" && failReason != "quit")
            failReason = "unknown";
        var data = BuildLevelEndData();
        data["fail_reason"] = failReason;
        Track("level_fail", data);
        if (RoguelikeMap.ActiveEncounter)
        {
            NotifyRoguelikeNodeFail(RoguelikeMap.PendingId);
            NotifyRoguelikeRunFail(failReason);
        }
    }

    public void SetFailReason(string reason)
    {
        if (!string.IsNullOrEmpty(reason))
            failReason = reason;
    }

    public void NotifyQuitIfPlaying()
    {
        if (levelActive && !levelFinished)
            NotifyLevelFail("quit");
    }

    public void NotifyEscPress(string action)
    {
        string screen = "other";
        if (FakeLoadingBarManager.IsLevelEntry)
            screen = "loading";
        else if (LevelStartCountdown.IsBusy)
            screen = "countdown";
        else if (StatusContant.FLAG == 1)
            screen = "game";
        else if (PauseMenuUi.IsOpen)
            screen = "pause";
        Track("esc_press", new Dictionary<string, object>
        {
            { "action", string.IsNullOrEmpty(action) ? "unknown" : action },
            { "screen", screen }
        });
    }

    public void NotifyReturnHome(string source)
    {
        Track("return_home", new Dictionary<string, object>
        {
            { "source", string.IsNullOrEmpty(source) ? "unknown" : source }
        });
    }

    public void CountBlockPlaced()
    {
        if (levelActive && !levelFinished) blocksPlaced++;
    }

    public void CountLineClear(int lines)
    {
        if (!levelActive || levelFinished) return;
        lineClearCount += Mathf.Max(1, lines);
    }

    public void CountHardDrop()
    {
        if (levelActive && !levelFinished) hardDropCount++;
    }

    public void CountRotate()
    {
        if (levelActive && !levelFinished) rotateCount++;
    }

    public void CountMove()
    {
        if (levelActive && !levelFinished) moveCount++;
    }

    public void CountSkillUse()
    {
        if (levelActive && !levelFinished) skillUseCount++;
    }

    public void NotifySkillShopOpen(string source)
    {
        Track("skill_shop_open", new Dictionary<string, object>
        {
            { "source", string.IsNullOrEmpty(source) ? "level_start" : source }
        });
    }

    public void NotifySkillBuy(int skillIndex, int price)
    {
        Track("skill_buy", new Dictionary<string, object>
        {
            { "skill_id", SkillId(skillIndex) },
            { "price", Mathf.Max(0, price) }
        });
    }

    public void NotifySkillEquip(int skillIndex, int slot)
    {
        Track("skill_equip", new Dictionary<string, object>
        {
            { "skill_id", SkillId(skillIndex) },
            { "slot", slot }
        });
    }

    public void NotifySkillRemove(int skillIndex, int slot)
    {
        Track("skill_remove", new Dictionary<string, object>
        {
            { "skill_id", SkillId(skillIndex) },
            { "slot", slot }
        });
    }

    public void NotifySkillUse(int skillIndex, int slot)
    {
        CountSkillUse();
        Track("skill_use", new Dictionary<string, object>
        {
            { "skill_id", SkillId(skillIndex) },
            { "slot", slot }
        });
    }

    public void NotifyCoinEarn(int amount, string source)
    {
        if (amount <= 0) return;
        Track("coin_earn", new Dictionary<string, object>
        {
            { "amount", amount },
            { "source", NormalizeCoinSource(source) }
        });
    }

    public void NotifyCoinSpend(int amount, string source, string skillId)
    {
        if (amount <= 0) return;
        var data = new Dictionary<string, object>
        {
            { "amount", amount },
            { "source", string.IsNullOrEmpty(source) ? "other" : source }
        };
        if (!string.IsNullOrEmpty(skillId))
            data["skill_id"] = skillId;
        Track("coin_spend", data);
    }

    public void NotifyCoinSettle(int amount)
    {
        if (amount <= 0) return;
        Track("coin_settle", new Dictionary<string, object> { { "amount", amount } });
    }

    public void NotifyRoguelikeRunStart()
    {
        if (runStarted && !runFinished && !string.IsNullOrEmpty(runId))
            return;
        runId = Guid.NewGuid().ToString();
        runStarted = true;
        runFinished = false;
        nodesCompleted.Clear();
        rogueRunStartUnscaled = Time.unscaledTime;
        PlayerPrefs.SetString(RogueRunPref, runId);
        PlayerPrefs.SetFloat(RogueRunStartPref, rogueRunStartUnscaled);
        PlayerPrefs.Save();
        Track("roguelike_run_start", new Dictionary<string, object> { { "run_id", runId } });
    }

    public void NotifyRoguelikeNodeEnter(int nodeId)
    {
        if (nodeId < 0) return;
        if (!runStarted)
            NotifyRoguelikeRunStart();
        Track("roguelike_node_enter", new Dictionary<string, object> { { "node_id", NodeId(nodeId) } });
    }

    public void NotifyRoguelikeNodeComplete(int nodeId)
    {
        if (nodeId < 0 || !nodesCompleted.Add(nodeId))
            return;
        Track("roguelike_node_complete", new Dictionary<string, object> { { "node_id", NodeId(nodeId) } });
    }

    public void NotifyRoguelikeNodeFail(int nodeId)
    {
        if (nodeId < 0) return;
        Track("roguelike_node_fail", new Dictionary<string, object> { { "node_id", NodeId(nodeId) } });
    }

    public void NotifyRoguelikeRunComplete()
    {
        if (!runStarted || runFinished) return;
        runFinished = true;
        int duration = Mathf.Max(0, Mathf.RoundToInt(Time.unscaledTime - rogueRunStartUnscaled));
        Track("roguelike_run_complete", new Dictionary<string, object> { { "duration", duration } });
        ClearRoguelikeRunPrefs();
    }

    public void NotifyRoguelikeRunFail(string reason)
    {
        if (!runStarted || runFinished) return;
        runFinished = true;
        if (reason != "height" && reason != "quit")
            reason = "unknown";
        int duration = Mathf.Max(0, Mathf.RoundToInt(Time.unscaledTime - rogueRunStartUnscaled));
        Track("roguelike_run_fail", new Dictionary<string, object>
        {
            { "duration", duration },
            { "fail_reason", reason }
        });
        ClearRoguelikeRunPrefs();
    }

    public void ClearRoguelikeRun()
    {
        runId = null;
        runStarted = false;
        runFinished = false;
        nodesCompleted.Clear();
        ClearRoguelikeRunPrefs();
    }

    public void NotifySupplyStationOpen(int nodeId)
    {
        if (!RoguelikeMap.ActiveEncounter) return;
        var data = new Dictionary<string, object>();
        if (nodeId >= 0)
            data["node_id"] = NodeId(nodeId);
        Track("supply_station_open", data.Count > 0 ? data : null);
    }

    public void NotifySupplyBuy(string itemId, int price)
    {
        if (!RoguelikeMap.ActiveEncounter) return;
        Track("supply_buy", new Dictionary<string, object>
        {
            { "item_id", itemId ?? "" },
            { "price", Mathf.Max(0, price) }
        });
    }

    public void NotifyRecoveryTrigger(int amount)
    {
        if (!RoguelikeMap.ActiveEncounter && ChapterUtil.GetChapter() != 2) return;
        Track("recovery_trigger", new Dictionary<string, object> { { "amount", Mathf.Max(0, amount) } });
    }

    public void NotifyDemoOpen()
    {
        Track("demo_open");
    }

    public void NotifyDemoStart()
    {
        Track("demo_start");
    }

    public void NotifyDemoSkip(int videoTime, int videoLength, float progress)
    {
        Track("demo_skip", DemoWatchPayload("skip", videoTime, videoLength, progress));
    }

    public void NotifyDemoEnd(string reason, int videoTime, int videoLength, float progress)
    {
        string r = reason == "skip" || reason == "fail" ? reason : "complete";
        Track("demo_end", DemoWatchPayload(r, videoTime, videoLength, progress));
    }

    public void NotifyDemoConfirm(string endReason)
    {
        string r = endReason == "skip" || endReason == "fail" ? endReason : "complete";
        Track("demo_confirm", new Dictionary<string, object> { { "end_reason", r } });
    }

    static Dictionary<string, object> DemoWatchPayload(string reason, int videoTime, int videoLength, float progress)
    {
        return new Dictionary<string, object>
        {
            { "reason", reason ?? "complete" },
            { "video_time", Mathf.Max(0, videoTime) },
            { "video_length", Mathf.Max(0, videoLength) },
            { "progress", Math.Round((double)Mathf.Clamp01(progress), 3) }
        };
    }

    Dictionary<string, object> BuildLevelEndData()
    {
        int score = Score2Manager.Instance != null ? Score2Manager.Instance.LogicalScore : 0;
        int target = 0;
        try { target = LevelGoalUtil.GetTargetScore(); } catch { /* ignore */ }
        return new Dictionary<string, object>
        {
            { "attempt", levelAttempt },
            { "duration", Mathf.Max(0, Mathf.RoundToInt(levelElapsed)) },
            { "score", score },
            { "target_score", target },
            { "blocks_placed", blocksPlaced },
            { "line_clear_count", lineClearCount },
            { "hard_drop_count", hardDropCount },
            { "rotate_count", rotateCount },
            { "move_count", moveCount },
            { "skill_use_count", skillUseCount }
        };
    }

    int NextAttempt(int chapter, int level)
    {
        string key = AttemptPref + chapter + "." + level;
        int n = PlayerPrefs.GetInt(key, 0) + 1;
        PlayerPrefs.SetInt(key, n);
        PlayerPrefs.Save();
        return n;
    }

    void SendGameStart()
    {
        if (gameStartSent) return;
        gameStartSent = true;
        Track("game_start", new Dictionary<string, object>
        {
            { "platform", "steam" },
            { "unity_version", Application.unityVersion },
            { "screen_width", Screen.width },
            { "screen_height", Screen.height }
        });
    }

    void SendGameExit(string reason)
    {
        int duration = Mathf.Max(0, Mathf.RoundToInt(Time.unscaledTime - sessionStartUnscaled));
        Track("game_exit", new Dictionary<string, object>
        {
            { "duration", duration },
            { "exit_reason", string.IsNullOrEmpty(reason) ? "quit" : reason }
        });
    }

    void RestoreRoguelikeRun()
    {
        if (!RoguelikeMap.ActiveEncounter) return;
        string saved = PlayerPrefs.GetString(RogueRunPref, "");
        if (string.IsNullOrEmpty(saved)) return;
        runId = saved;
        runStarted = true;
        runFinished = false;
        rogueRunStartUnscaled = PlayerPrefs.GetFloat(RogueRunStartPref, Time.unscaledTime);
    }

    void ClearRoguelikeRunPrefs()
    {
        PlayerPrefs.DeleteKey(RogueRunPref);
        PlayerPrefs.DeleteKey(RogueRunStartPref);
        PlayerPrefs.Save();
        runId = null;
        runStarted = false;
    }

    static string NormalizeCoinSource(string source)
    {
        if (source == "block_clear" || source == "line_clear")
            return source;
        return "other";
    }

    int? CurrentChapter()
    {
        int n = ChapterUtil.GetChapter();
        return n > 0 ? n : (int?)null;
    }

    int? CurrentLevel()
    {
        int n = StatusContant.levelIndex;
        return n > 0 ? n : (int?)null;
    }

    static string NowClientTime()
    {
        return DateTime.UtcNow.ToString("yyyy-MM-dd HH:mm:ss");
    }

    public static string CurrentSteamId()
    {
        if (Instance != null && !string.IsNullOrEmpty(Instance.steamId))
            return Instance.steamId;
        return ReadSteamIdSafe();
    }

    static string ReadSteamIdSafe()
    {
        try
        {
#if !DISABLESTEAMWORKS
            if (!SteamManager.Initialized) return "";
            return SteamUser.GetSteamID().m_SteamID.ToString();
#else
            return "";
#endif
        }
        catch
        {
            return "";
        }
    }
}
