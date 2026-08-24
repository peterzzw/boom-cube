// SPDX-License-Identifier: MIT
// Copyright (c) 2026 boom-cube contributors
#if !(UNITY_STANDALONE_WIN || UNITY_STANDALONE_LINUX || UNITY_STANDALONE_OSX || UNITY_EDITOR || STEAMWORKS_WIN || STEAMWORKS_LIN_OSX)
#define DISABLESTEAMWORKS
#endif

using UnityEngine;
#if !DISABLESTEAMWORKS
using Steamworks;
#endif

/// <summary>
/// Steam 排行榜自检：按 F8 跑上传测试。平时不打日志。
/// </summary>
public class SteamLeaderboardDiag : MonoBehaviour
{
    static SteamLeaderboardDiag s_instance;
    static bool s_loggedBoot;

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
    static void Boot()
    {
        if (!s_loggedBoot)
            s_loggedBoot = true;

        if (s_instance != null) return;
        var go = new GameObject(nameof(SteamLeaderboardDiag));
        DontDestroyOnLoad(go);
        s_instance = go.AddComponent<SteamLeaderboardDiag>();
    }

    void Start()
    {
        SteamManager.TryInit();
    }

    void Update()
    {
        // 旧 Input + 新 Input 都尽量兼容
        bool f8 = false;
        try { f8 = Input.GetKeyDown(KeyCode.F8); }
        catch { /* new input only */ }
        if (f8)
            RunSelfTest();
    }

    /// <summary>保留给手动排查；打开排行榜不再自动打日志。</summary>
    public static void LogStatusNow(string reason)
    {
    }

    public static string BuildStatusReport()
    {
        var sb = new System.Text.StringBuilder();
        sb.AppendLine("[SteamDiag] ——— Steam 排行榜状态 ———");
        sb.AppendLine("DiagVer=4");
        sb.AppendLine("AppId(配置)=" + SteamAppConfig.AppId);
        sb.AppendLine("Leaderboard API Name=" + SteamAppConfig.ResolveEndlessLeaderboardName());
        sb.AppendLine("SteamManager.Initialized=" + SteamManager.Initialized);
        sb.AppendLine("LastInitError=" + (SteamManager.LastInitError ?? "(空)"));
#if !DISABLESTEAMWORKS
        try { sb.AppendLine("IsSteamRunning=" + SteamAPI.IsSteamRunning()); }
        catch (System.Exception e) { sb.AppendLine("IsSteamRunning 异常=" + e.Message); }
        if (SteamManager.Initialized)
        {
            try
            {
                sb.AppendLine("Steam 用户=" + SteamFriends.GetPersonaName());
                sb.AppendLine("SteamID=" + SteamUser.GetSteamID());
                sb.AppendLine("AppID(运行时)=" + SteamUtils.GetAppID());
            }
            catch (System.Exception e)
            {
                sb.AppendLine("读用户信息失败: " + e.Message);
            }
        }
        else
        {
            sb.AppendLine("→ Steam 未初始化");
        }
#else
        sb.AppendLine("→ 当前编译 DISABLESTEAMWORKS=true");
#endif
        sb.AppendLine("按 F8：Find → 上传测试分 1 → 拉 Top10");
        return sb.ToString();
    }

    public void RunSelfTest()
    {
        Debug.Log(BuildStatusReport());
        if (!SteamManager.Initialized)
        {
            Debug.LogWarning("[SteamDiag] 跳过自检：Steam 未 Init。");
            return;
        }

        Debug.Log("[SteamDiag] 开始自检 Upload(1) + DownloadTop…");
        SteamEndlessLeaderboard.Ensure().UploadScore(1, (ok, rank) =>
        {
            if (ok)
                Debug.Log($"[SteamDiag] 上传测试分成功 → 全球名次={rank}");
            else
                Debug.LogWarning("[SteamDiag] 上传失败: " + SteamEndlessLeaderboard.LastError);

            SteamEndlessLeaderboard.Ensure().DownloadTop(10, (dlOk, list) =>
            {
                if (!dlOk)
                {
                    Debug.LogWarning("[SteamDiag] 拉榜失败: " + SteamEndlessLeaderboard.LastError);
                    return;
                }
                int n = list != null ? list.Count : 0;
                Debug.Log($"[SteamDiag] 拉榜成功，共 {n} 条");
                if (list == null) return;
                for (int i = 0; i < list.Count; i++)
                {
                    var e = list[i];
                    if (e == null) continue;
                    Debug.Log($"[SteamDiag]   #{i + 1} {e.playerName} = {e.score}");
                }
            });
        });
    }
}
