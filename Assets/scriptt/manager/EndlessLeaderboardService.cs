// SPDX-License-Identifier: MIT
// Copyright (c) 2026 boom-cube contributors
using System;
using System.Collections;
using System.Collections.Generic;
using System.Text;
using UnityEngine;
using UnityEngine.Networking;

/// <summary>无限模式排行榜一条记录。</summary>
[Serializable]
public class EndlessScoreEntry
{
    public string playerName;
    public int score;
    public long unixTime;
}

/// <summary>
/// 无限模式排行榜：本地存档 + 可选 HTTP 上传。
/// 未配置 RemoteSubmitUrl 时仅写本地；配置后异步 POST JSON。
/// </summary>
public static class EndlessLeaderboardService
{
    const string PlayerNameKey = "EndlessPlayerName";
    const int MaxEntries = 10;

    /// <summary>可选：成绩上传地址。空则只写本地排行榜。</summary>
    public static string RemoteSubmitUrl = "";

    public static string GetPlayerName()
    {
        string n = PlayerPrefs.GetString(PlayerNameKey, "");
        if (!string.IsNullOrWhiteSpace(n))
            return n.Trim();
        return LocalizationManager.GetText("Leaderboard_DefaultName") == "Leaderboard_DefaultName"
            ? "玩家"
            : LocalizationManager.GetText("Leaderboard_DefaultName");
    }

    public static void SetPlayerName(string name)
    {
        if (string.IsNullOrWhiteSpace(name)) return;
        PlayerPrefs.SetString(PlayerNameKey, name.Trim());
        PlayerPrefs.Save();
    }

    public static void TouchBestScore(int score)
    {
        if (SaveManager.CurrentData == null)
            SaveManager.CurrentData = new SaveData();
        score = Mathf.Max(0, score);
        if (score > SaveManager.CurrentData.endlessBestScore)
        {
            SaveManager.CurrentData.endlessBestScore = score;
            SaveManager.Save();
        }
    }

    /// <summary>
    /// 上传/记入排行榜。返回本成绩在榜中的名次（1-based）；失败返回 0。
    /// </summary>
    public static int Submit(int score, string playerName = null)
    {
        if (SaveManager.CurrentData == null)
            SaveManager.CurrentData = new SaveData();
        EnsureEntries();

        score = Mathf.Max(0, score);
        if (score <= 0)
            return 0;

        if (string.IsNullOrWhiteSpace(playerName))
            playerName = GetPlayerName();
        else
            SetPlayerName(playerName);

        TouchBestScore(score);

        var entry = new EndlessScoreEntry
        {
            playerName = playerName.Trim(),
            score = score,
            unixTime = DateTimeOffset.UtcNow.ToUnixTimeSeconds()
        };
        SaveManager.CurrentData.endlessEntries.Add(entry);

        // 兼容旧纯分数列表
        if (SaveManager.CurrentData.endlessLeaderboard == null)
            SaveManager.CurrentData.endlessLeaderboard = new List<int>();
        SaveManager.CurrentData.endlessLeaderboard.Add(score);

        SortAndTrim();
        SaveManager.Save();

        int rank = RankOf(entry);
        return rank;
    }

    public static IReadOnlyList<EndlessScoreEntry> GetEntries()
    {
        EnsureEntries();
        MigrateLegacyScores();
        return SaveManager.CurrentData.endlessEntries;
    }

    public static int RankOfLatest(int score)
    {
        var list = GetEntries();
        for (int i = 0; i < list.Count; i++)
        {
            if (list[i] != null && list[i].score == score)
                return i + 1;
        }
        return 0;
    }

    static int RankOf(EndlessScoreEntry entry)
    {
        var list = SaveManager.CurrentData.endlessEntries;
        for (int i = 0; i < list.Count; i++)
        {
            if (ReferenceEquals(list[i], entry) ||
                (list[i] != null && list[i].unixTime == entry.unixTime && list[i].score == entry.score))
                return i + 1;
        }
        // 按分数估名次
        int rank = 1;
        for (int i = 0; i < list.Count; i++)
        {
            if (list[i] != null && list[i].score > entry.score)
                rank++;
        }
        return rank;
    }

    static void EnsureEntries()
    {
        if (SaveManager.CurrentData == null)
            SaveManager.CurrentData = new SaveData();
        if (SaveManager.CurrentData.endlessEntries == null)
            SaveManager.CurrentData.endlessEntries = new List<EndlessScoreEntry>();
    }

    static void MigrateLegacyScores()
    {
        var data = SaveManager.CurrentData;
        if (data?.endlessLeaderboard == null || data.endlessLeaderboard.Count == 0)
            return;
        if (data.endlessEntries != null && data.endlessEntries.Count > 0)
            return;

        string name = GetPlayerName();
        for (int i = 0; i < data.endlessLeaderboard.Count; i++)
        {
            int s = data.endlessLeaderboard[i];
            if (s <= 0) continue;
            data.endlessEntries.Add(new EndlessScoreEntry
            {
                playerName = name,
                score = s,
                unixTime = 0
            });
        }
        SortAndTrim();
        SaveManager.Save();
    }

    static void SortAndTrim()
    {
        var list = SaveManager.CurrentData.endlessEntries;
        list.Sort((a, b) =>
        {
            if (a == null && b == null) return 0;
            if (a == null) return 1;
            if (b == null) return -1;
            int c = b.score.CompareTo(a.score);
            if (c != 0) return c;
            return b.unixTime.CompareTo(a.unixTime);
        });
        while (list.Count > MaxEntries)
            list.RemoveAt(list.Count - 1);

        if (SaveManager.CurrentData.endlessLeaderboard == null)
            SaveManager.CurrentData.endlessLeaderboard = new List<int>();
        SaveManager.CurrentData.endlessLeaderboard.Clear();
        for (int i = 0; i < list.Count; i++)
        {
            if (list[i] != null)
                SaveManager.CurrentData.endlessLeaderboard.Add(list[i].score);
        }
    }

    /// <summary>可选远程上传；无 URL 时立刻结束。</summary>
    public static IEnumerator UploadRemoteCoroutine(int score, string playerName, Action<bool, string> onDone)
    {
        if (string.IsNullOrEmpty(RemoteSubmitUrl))
        {
            onDone?.Invoke(true, "local");
            yield break;
        }

        string json = JsonUtility.ToJson(new EndlessScoreEntry
        {
            playerName = playerName,
            score = score,
            unixTime = DateTimeOffset.UtcNow.ToUnixTimeSeconds()
        });

        using (var req = new UnityWebRequest(RemoteSubmitUrl, "POST"))
        {
            byte[] body = Encoding.UTF8.GetBytes(json);
            req.uploadHandler = new UploadHandlerRaw(body);
            req.downloadHandler = new DownloadHandlerBuffer();
            req.SetRequestHeader("Content-Type", "application/json");
            yield return req.SendWebRequest();
            bool ok = req.result == UnityWebRequest.Result.Success;
            onDone?.Invoke(ok, ok ? req.downloadHandler.text : req.error);
        }
    }
}
