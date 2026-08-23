// SPDX-License-Identifier: MIT
// Copyright (c) 2026 boom-cube contributors
#if !(UNITY_STANDALONE_WIN || UNITY_STANDALONE_LINUX || UNITY_STANDALONE_OSX || UNITY_EDITOR || STEAMWORKS_WIN || STEAMWORKS_LIN_OSX)
#define DISABLESTEAMWORKS
#endif

using System;
using System.Collections;
using System.Collections.Generic;
using System.Runtime.InteropServices;
using UnityEngine;
#if !DISABLESTEAMWORKS
using Steamworks;
#endif

/// <summary>
/// 无限模式 Steam 排行榜。
/// Find/Download 同时挂 CallResult + IsAPICallCompleted 轮询，避免回调丢了一直 loading。
/// </summary>
public class SteamEndlessLeaderboard : MonoBehaviour
{
    static SteamEndlessLeaderboard s_instance;

    public static string LastError { get; private set; }
    public static void ClearLastError() => LastError = null;

    static void SetError(string msg)
    {
        LastError = msg;
        Debug.LogError("[SteamLB] " + msg);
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
    CallResult<LeaderboardScoresDownloaded_t> m_selfDownloadResult;
    CallResult<LeaderboardScoresDownloaded_t> m_selfStandingResult;

    SteamLeaderboard_t m_board;
    bool m_hasBoard;
    bool m_finding;
    bool m_uploadRetried;
    readonly Queue<Action> m_pendingAfterFind = new Queue<Action>();

    Action<bool, int> m_uploadCb;
    Action<bool, List<EndlessScoreEntry>> m_downloadCb;
    Action<bool, int, int> m_selfStandingCb;
    int m_pendingUploadScore;
    int m_pendingUploadSeconds;
    int m_pendingDownloadCount;
    SteamAPICall_t m_pendingFindCall = SteamAPICall_t.Invalid;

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
        m_selfDownloadResult = CallResult<LeaderboardScoresDownloaded_t>.Create(OnSelfDownload);
        m_selfStandingResult = CallResult<LeaderboardScoresDownloaded_t>.Create(OnSelfStanding);
    }

    void OnDestroy()
    {
        if (s_instance == this) s_instance = null;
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
            SetError(string.IsNullOrEmpty(SteamManager.LastInitError) ? "SteamAPI 未初始化" : SteamManager.LastInitError);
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
        var handle = SteamUserStats.UploadLeaderboardScore(m_board, method, m_pendingUploadScore, details, details.Length);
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
            StartCoroutine(PollDownload(handle, false));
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
            StartCoroutine(PollDownload(handle, true));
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

        string apiName = SteamAppConfig.ResolveEndlessLeaderboardName();
        m_finding = true;
        Debug.Log("[SteamLB] FindOrCreateLeaderboard: " + apiName);

        // 优先 Find（后台已建好的榜）；失败再 Create
        var handle = SteamUserStats.FindLeaderboard(apiName);
        if (handle == SteamAPICall_t.Invalid)
            handle = SteamUserStats.FindOrCreateLeaderboard(
                apiName,
                ELeaderboardSortMethod.k_ELeaderboardSortMethodDescending,
                ELeaderboardDisplayType.k_ELeaderboardDisplayTypeNumeric);

        if (handle == SteamAPICall_t.Invalid)
        {
            m_finding = false;
            SetError("FindLeaderboard/FindOrCreate 返回 Invalid");
            FlushFindQueue();
            return;
        }

        m_pendingFindCall = handle;
        m_findResult.Set(handle);
        StartCoroutine(PollFind(handle));
    }

    IEnumerator PollFind(SteamAPICall_t handle)
    {
        float t = 0f;
        while (m_finding && t < 10f)
        {
            if (SteamManager.Initialized)
                SteamAPI.RunCallbacks();

            bool failed;
            if (SteamUtils.IsAPICallCompleted(handle, out failed))
            {
                // 先给 CallResult 一帧机会
                SteamAPI.RunCallbacks();
                yield return null;
                if (SteamManager.Initialized)
                    SteamAPI.RunCallbacks();
                if (!m_finding) yield break;

                LeaderboardFindResult_t result = default(LeaderboardFindResult_t);
                bool got = TryGetCallResult(handle, out result, LeaderboardFindResult_t.k_iCallback);
                OnFind(result, failed || !got);
                yield break;
            }

            t += Time.unscaledDeltaTime;
            yield return null;
        }

        if (m_finding)
        {
            m_finding = false;
            SetError("查找排行榜超时: " + SteamAppConfig.ResolveEndlessLeaderboardName());
            FlushFindQueue();
        }
    }

    IEnumerator PollDownload(SteamAPICall_t handle, bool selfStanding)
    {
        float t = 0f;
        while (t < 10f)
        {
            if (SteamManager.Initialized)
                SteamAPI.RunCallbacks();

            // 若 CallResult 已清掉回调字段，说明已处理完
            if (selfStanding && m_selfStandingCb == null) yield break;
            if (!selfStanding && m_downloadCb == null) yield break;

            bool failed;
            if (SteamUtils.IsAPICallCompleted(handle, out failed))
            {
                if (selfStanding && m_selfStandingCb == null) yield break;
                if (!selfStanding && m_downloadCb == null) yield break;

                // 让 RunCallbacks 再试一次；再不行就直接失败回退
                yield return null;
                if (SteamManager.Initialized)
                    SteamAPI.RunCallbacks();
                yield return null;

                if (selfStanding && m_selfStandingCb != null)
                    FinishSelfStanding(false, 0, 0);
                if (!selfStanding && m_downloadCb != null)
                    FinishDownload(false, null);
                yield break;
            }

            t += Time.unscaledDeltaTime;
            yield return null;
        }
    }

    static bool TryGetCallResult<T>(SteamAPICall_t handle, out T result, int callbackId) where T : struct
    {
        result = default(T);
        int size = Marshal.SizeOf(typeof(T));
        IntPtr mem = Marshal.AllocHGlobal(size);
        try
        {
            bool failed;
            bool ok = SteamUtils.GetAPICallResult(handle, mem, size, callbackId, out failed);
            if (!ok || failed) return false;
            result = (T)Marshal.PtrToStructure(mem, typeof(T));
            return true;
        }
        finally
        {
            Marshal.FreeHGlobal(mem);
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
        if (!m_finding && m_hasBoard) return; // 已由轮询/回调处理过
        m_finding = false;
        m_pendingFindCall = SteamAPICall_t.Invalid;
        m_hasBoard = !ioFailure && p.m_bLeaderboardFound != 0;
        if (m_hasBoard)
        {
            m_board = p.m_hSteamLeaderboard;
            Debug.Log("[SteamLB] Board OK name=" + SteamAppConfig.ResolveEndlessLeaderboardName() +
                      " entries=" + SteamUserStats.GetLeaderboardEntryCount(m_board));
        }
        else
        {
            // Find 失败时再试一次 Create
            if (!ioFailure && p.m_bLeaderboardFound == 0)
            {
                Debug.Log("[SteamLB] Find 未找到，改用 FindOrCreate…");
                m_finding = true;
                string apiName = SteamAppConfig.ResolveEndlessLeaderboardName();
                var handle = SteamUserStats.FindOrCreateLeaderboard(
                    apiName,
                    ELeaderboardSortMethod.k_ELeaderboardSortMethodDescending,
                    ELeaderboardDisplayType.k_ELeaderboardDisplayTypeNumeric);
                if (handle != SteamAPICall_t.Invalid)
                {
                    m_pendingFindCall = handle;
                    m_findResult.Set(handle);
                    StartCoroutine(PollFind(handle));
                    return;
                }
            }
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

    void OnSelfDownload(LeaderboardScoresDownloaded_t p, bool ioFailure)
    {
        // upload verify path unused in simplified flow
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
            if (!SteamUserStats.GetDownloadedLeaderboardEntry(
                    p.m_hSteamLeaderboardEntries, i, out entry, details, details.Length))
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
