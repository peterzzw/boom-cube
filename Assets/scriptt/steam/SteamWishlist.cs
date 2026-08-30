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
/// 成就页「加入心愿单」：Steam 已启动则在客户端打开商店页，否则用浏览器打开。
/// </summary>
public static class SteamWishlist
{
    public static void OpenStorePage()
    {
#if !DISABLESTEAMWORKS
        if (IsSteamClientRunning())
        {
            Application.OpenURL("steam://store/" + SteamAppConfig.AppId);
            return;
        }
#endif
        Application.OpenURL(DemoGate.SteamStoreUrl);
    }

    static bool IsSteamClientRunning()
    {
#if !DISABLESTEAMWORKS
        try
        {
            if (SteamAPI.IsSteamRunning()) return true;
        }
        catch { }
        return SteamManager.Initialized;
#else
        return false;
#endif
    }
}
