// SPDX-License-Identifier: MIT
// Copyright (c) 2026 boom-cube contributors
#if !(UNITY_STANDALONE_WIN || UNITY_STANDALONE_LINUX || UNITY_STANDALONE_OSX || UNITY_EDITOR || STEAMWORKS_WIN || STEAMWORKS_LIN_OSX)
#define DISABLESTEAMWORKS
#endif

using System;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;
#if !DISABLESTEAMWORKS
using Steamworks;
#endif

/// <summary>
/// 无限模式 Steam 排行榜。只走 Steamworks.NET 官方 CallResult，等 UserStats 就绪后再 Find。
/// </summary>
public class SteamEndlessLeaderboard : MonoBehaviour
{
    static SteamEndlessLeaderboard s_instance;

    public static string LastError { get; private set; }
    public static void ClearLastError() => LastError = null;

    static void SetError(string msg)
    {
        LastError = msg;
        Debug.LogWarning("[SteamLB] " + msg);
    }

    public static SteamEndlessLeaderboard Ensure()
    {
        if (s_instance != null) return s_instance;
        var go = new GameObject(nameof(SteamEndlessLeaderboard));
        DontDestroyOnLoad(go);
        s_instance = go.AddComponent<SteamEndlessLeaderboard>();
        return s_instance;
    }

    public static bool Available => SteamManager.Initialized;

    public static string GetSteamPersonaName()
    {
#if !DISABLESTEAMWORKS
        if (!SteamManager.Initialized) return null;
        try
        {
            string n = SteamFriends.GetPersonaName();
            return string.IsNullOrWhiteSpace(n) ? null : n.Trim();
        }
        catch { return null; }
#else
        return null;
#endif
    }

#if !DISABLESTEAMWORKS
    CallResult<LeaderboardFindResult_t> m_findResult;
    CallResult<LeaderboardScoreUploaded_t> m_uploadResult;
    CallResult<LeaderboardScoresDownloaded_t> m_downloadResult;
    CallResult<LeaderboardScoresDownloaded_t> m_selfStandingResult;
    Callback<UserStatsReceived_t> m_statsReceived;

    SteamLeaderboard_t m_board;
    bool m_hasBoard;
    bool m_finding;
    bool m_statsReady;
    bool m_triedCreate;
    bool m_uploadRetried;
    readonly Queue<Action> m_pendingAfterFind = new Queue<Action>();

    Action<bool, int> m_uploadCb;
    Action<bool, List<EndlessScoreEntry>> m_downloadCb;
    Action<bool, int, int> m_selfStandingCb;
    int m_pendingUploadScore;
    int m_pendingUploadSeconds;
    int m_pendingDownloadCount;

    void Awake()
    {
        if (s_instance != null && s_instance != this)
        {
            Destroy(gameObject);
            return;
        }
        s_instance = this;
        m_findResult = CallResult<LeaderboardFindResult_t>.Create(OnFind);
        m_uploadResult = CallResult<LeaderboardScoreUploaded_t>.Create(OnUpload);
        m_downloadResult = CallResult<LeaderboardScoresDownloaded_t>.Create(OnDownload);
        m_selfStandingResult = CallResult<LeaderboardScoresDownloaded_t>.Create(OnSelfStanding);
        m_statsReceived = Callback<UserStatsReceived_t>.Create(OnStatsReceived);
        if (SteamManager.Initialized)
        {
            SteamUserStats.RequestCurrentStats();
        }
    }

    void OnDestroy()
    {
        if (s_instance == this) s_instance = null;
    }

    void Update()
    {
        if (SteamManager.CanRunCallbacks())
            SteamAPI.RunCallbacks();
    }

    void OnStatsReceived(UserStatsReceived_t p)
    {
        m_statsReady = true;
    }

    public void UploadScore(int score, Action<bool, int> onDone) => UploadScore(score, 0, onDone);

    public void UploadScore(int score, int playSeconds, Action<bool, int> onDone)
    {
        ClearLastError();
        score = Mathf.Max(0, score);
        playSeconds = Mathf.Max(0, playSeconds);
        if (score <= 0)
        {
            SetError("分数为 0，跳过上传");
            onDone?.Invoke(false, 0);
            return;
        }
        if (!SteamManager.Initialized)
        {
            SetError(string.IsNullOrEmpty(SteamManager.LastInitError)
                ? "SteamAPI 未初始化"
                : SteamManager.LastInitError);
            onDone?.Invoke(false, 0);
            return;
        }

        m_uploadCb = onDone;
        m_pendingUploadScore = score;
        m_pendingUploadSeconds = playSeconds;
        m_uploadRetried = false;
        m_hasBoard = false;
        EnsureBoard(() => BeginUpload(ELeaderboardUploadScoreMethod.k_ELeaderboardUploadScoreMethodForceUpdate));
    }

    void BeginUpload(ELeaderboardUploadScoreMethod method)
    {
        if (!m_hasBoard)
        {
            SetError("找不到排行榜 \"" + SteamAppConfig.ResolveEndlessLeaderboardName() + "\"");
            FinishUpload(false, 0);
            return;
        }

        int[] details = { m_pendingUploadSeconds };
        var handle = SteamUserStats.UploadLeaderboardScore(
            m_board, method, m_pendingUploadScore, details, details.Length);
        if (handle == SteamAPICall_t.Invalid)
        {
            SetError("UploadLeaderboardScore 返回 Invalid");
            FinishUpload(false, 0);
            return;
        }
        m_uploadResult.Set(handle);
    }

    public void DownloadTop(int count, Action<bool, List<EndlessScoreEntry>> onDone)
    {
        count = Mathf.Clamp(count, 1, 100);
        if (!SteamManager.Initialized)
        {
            onDone?.Invoke(false, null);
            return;
        }

        m_downloadCb = onDone;
        m_pendingDownloadCount = count;
        EnsureBoard(() =>
        {
            if (!m_hasBoard)
            {
                FinishDownload(false, null);
                return;
            }

            var handle = SteamUserStats.DownloadLeaderboardEntries(
                m_board,
                ELeaderboardDataRequest.k_ELeaderboardDataRequestGlobal,
                1,
                m_pendingDownloadCount);
            if (handle == SteamAPICall_t.Invalid)
            {
                FinishDownload(false, null);
                return;
            }
            m_downloadResult.Set(handle);
        });
    }

    public void DownloadSelfStanding(Action<bool, int, int> onDone)
    {
        if (!SteamManager.Initialized)
        {
            onDone?.Invoke(false, 0, 0);
            return;
        }

        m_selfStandingCb = onDone;
        EnsureBoard(() =>
        {
            if (!m_hasBoard)
            {
                FinishSelfStanding(false, 0, 0);
                return;
            }

            var me = new[] { SteamUser.GetSteamID() };
            var handle = SteamUserStats.DownloadLeaderboardEntriesForUsers(m_board, me, me.Length);
            if (handle == SteamAPICall_t.Invalid)
            {
                FinishSelfStanding(false, 0, 0);
                return;
            }
            m_selfStandingResult.Set(handle);
        });
    }

    void EnsureBoard(Action next)
    {
        if (m_hasBoard)
        {
            next?.Invoke();
            return;
        }

        m_pendingAfterFind.Enqueue(next);
        if (m_finding) return;
        m_finding = true;
        StartCoroutine(FindBoardRoutine());
    }

    IEnumerator FindBoardRoutine()
    {
        float wait = 0f;
        while (!m_statsReady && wait < 2.5f && SteamManager.CanRunCallbacks())
        {
            SteamAPI.RunCallbacks();
            wait += Time.unscaledDeltaTime;
            yield return null;
        }
        m_triedCreate = false;
        BeginFind(false);
    }

    void BeginFind(bool create)
    {
        string apiName = SteamAppConfig.ResolveEndlessLeaderboardName();
        SteamAPICall_t handle;
        if (create)
        {
            handle = SteamUserStats.FindOrCreateLeaderboard(
                apiName,
                ELeaderboardSortMethod.k_ELeaderboardSortMethodDescending,
                ELeaderboardDisplayType.k_ELeaderboardDisplayTypeNumeric);
        }
        else
        {
            handle = SteamUserStats.FindLeaderboard(apiName);
        }

        if (handle == SteamAPICall_t.Invalid)
        {
            m_finding = false;
            SetError((create ? "FindOrCreate" : "Find") + " 返回 Invalid");
            FlushFindQueue();
            return;
        }
        m_findResult.Set(handle);
        StartCoroutine(WatchFind(8f));
    }

    IEnumerator WatchFind(float seconds)
    {
        float t = 0f;
        while (m_finding && t < seconds)
        {
            if (SteamManager.CanRunCallbacks())
                SteamAPI.RunCallbacks();
            t += Time.unscaledDeltaTime;
            yield return null;
        }
        if (m_finding)
        {
            SetError("查找排行榜超时: " + SteamAppConfig.ResolveEndlessLeaderboardName());
            m_finding = false;
            FlushFindQueue();
        }
    }

    void FlushFindQueue()
    {
        while (m_pendingAfterFind.Count > 0)
        {
            var a = m_pendingAfterFind.Dequeue();
            try { a?.Invoke(); }
            catch (Exception e) { Debug.LogException(e); }
        }
    }

    void OnFind(LeaderboardFindResult_t p, bool ioFailure)
    {
        if (!m_finding && m_hasBoard) return;

        if (!ioFailure && p.m_bLeaderboardFound == 0 && !m_triedCreate)
        {
            m_triedCreate = true;
            BeginFind(true);
            return;
        }

        m_finding = false;
        m_hasBoard = !ioFailure && p.m_bLeaderboardFound != 0;
        if (m_hasBoard)
        {
            m_board = p.m_hSteamLeaderboard;
        }
        else
        {
            SetError("FindOrCreate 失败 io=" + ioFailure + " found=" + p.m_bLeaderboardFound);
        }
        FlushFindQueue();
    }

    void OnUpload(LeaderboardScoreUploaded_t p, bool ioFailure)
    {
        bool ok = !ioFailure && p.m_bSuccess != 0;
        if (ok)
        {
            FinishUpload(true, (int)p.m_nGlobalRankNew);
            return;
        }
        if (!m_uploadRetried && !ioFailure)
        {
            m_uploadRetried = true;
            BeginUpload(ELeaderboardUploadScoreMethod.k_ELeaderboardUploadScoreMethodKeepBest);
            return;
        }
        SetError("上传失败");
        FinishUpload(false, 0);
    }

    void OnSelfStanding(LeaderboardScoresDownloaded_t p, bool ioFailure)
    {
        if (m_selfStandingCb == null) return;
        if (ioFailure || p.m_cEntryCount <= 0)
        {
            FinishSelfStanding(true, 0, 0);
            return;
        }
        LeaderboardEntry_t entry;
        if (!SteamUserStats.GetDownloadedLeaderboardEntry(p.m_hSteamLeaderboardEntries, 0, out entry, null, 0))
        {
            FinishSelfStanding(false, 0, 0);
            return;
        }
        FinishSelfStanding(true, entry.m_nGlobalRank, entry.m_nScore);
    }

    void OnDownload(LeaderboardScoresDownloaded_t p, bool ioFailure)
    {
        if (m_downloadCb == null) return;
        if (ioFailure || p.m_cEntryCount < 0)
        {
            FinishDownload(false, null);
            return;
        }

        var list = new List<EndlessScoreEntry>();
        int count = Mathf.Min(p.m_cEntryCount, m_pendingDownloadCount);
        int[] details = new int[1];
        for (int i = 0; i < count; i++)
        {
            LeaderboardEntry_t entry;
            details[0] = 0;
            bool got = SteamUserStats.GetDownloadedLeaderboardEntry(
                p.m_hSteamLeaderboardEntries, i, out entry, details, details.Length);
            if (!got)
                got = SteamUserStats.GetDownloadedLeaderboardEntry(
                    p.m_hSteamLeaderboardEntries, i, out entry, details, 0);
            if (!got)
                continue;

            string name = null;
            try { name = SteamFriends.GetFriendPersonaName(entry.m_steamIDUser); }
            catch { /* ignore */ }
            if (string.IsNullOrWhiteSpace(name))
                name = entry.m_steamIDUser.ToString();

            list.Add(new EndlessScoreEntry
            {
                playerName = name,
                score = entry.m_nScore,
                playSeconds = Mathf.Max(0, details[0]),
                unixTime = 0
            });
        }
        FinishDownload(true, list);
    }

    void FinishSelfStanding(bool ok, int rank, int score)
    {
        var cb = m_selfStandingCb;
        m_selfStandingCb = null;
        cb?.Invoke(ok, rank, score);
    }

    void FinishUpload(bool ok, int rank)
    {
        var cb = m_uploadCb;
        m_uploadCb = null;
        cb?.Invoke(ok, rank);
    }

    void FinishDownload(bool ok, List<EndlessScoreEntry> list)
    {
        var cb = m_downloadCb;
        m_downloadCb = null;
        cb?.Invoke(ok, list);
    }
#else
    public void UploadScore(int score, Action<bool, int> onDone) => UploadScore(score, 0, onDone);
    public void UploadScore(int score, int playSeconds, Action<bool, int> onDone) => onDone?.Invoke(false, 0);
    public void DownloadTop(int count, Action<bool, List<EndlessScoreEntry>> onDone) => onDone?.Invoke(false, null);
    public void DownloadSelfStanding(Action<bool, int, int> onDone) => onDone?.Invoke(false, 0, 0);
#endif
}
