// SPDX-License-Identifier: MIT
// Copyright (c) 2026 boom-cube contributors

/// <summary>
/// Steam App / 排行榜配置。LeaderboardApiName 必须与合作伙伴后台「API Name」完全一致。
/// </summary>
public static class SteamAppConfig
{
    public const uint AppId = 3716020;

    /// <summary>
    /// 排行榜 API Name。旧的 INFINITE_SCORE 若是「升序」请在后台删除；
    /// 本名称用 FindOrCreate 按「降序·越高越好」创建。
    /// </summary>
    public const string EndlessLeaderboardApiName = "INFINITE_HIGH_SCORE";

    public const int TopCount = 20;

    public static string ResolveEndlessLeaderboardName()
    {
        string overrideName = UnityEngine.PlayerPrefs.GetString("SteamEndlessLb", "");
        if (!string.IsNullOrWhiteSpace(overrideName))
            return overrideName.Trim();
        return EndlessLeaderboardApiName;
    }
}
