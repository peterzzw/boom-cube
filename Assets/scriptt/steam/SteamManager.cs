// SPDX-License-Identifier: MIT
// Based on Steamworks.NET SteamManager (public domain / perpetual license).
#if !(UNITY_STANDALONE_WIN || UNITY_STANDALONE_LINUX || UNITY_STANDALONE_OSX || UNITY_EDITOR || STEAMWORKS_WIN || STEAMWORKS_LIN_OSX)
#define DISABLESTEAMWORKS
#endif

using System.IO;
using UnityEngine;
#if !DISABLESTEAMWORKS
using Steamworks;
#endif

/// <summary>Steamworks.NET 初始化与 RunCallbacks。</summary>
[DisallowMultipleComponent]
public class SteamManager : MonoBehaviour
{
#if !DISABLESTEAMWORKS
    static bool s_EverInitialized;
    static SteamManager s_instance;

    bool m_bInitialized;
    SteamAPIWarningMessageHook_t m_SteamAPIWarningMessageHook;

    public static string LastInitError { get; private set; }

    public static bool Initialized
    {
        get
        {
            EnsureExists();
            return s_instance != null && s_instance.m_bInitialized;
        }
    }

    static void EnsureExists()
    {
        if (s_instance != null) return;
        new GameObject(nameof(SteamManager)).AddComponent<SteamManager>();
    }

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
    static void EarlyBoot() => EnsureSteamAppIdFiles();

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
    static void Boot()
    {
        EnsureSteamAppIdFiles();
        EnsureExists();
    }

#if UNITY_2019_3_OR_NEWER
    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
    static void InitOnPlayMode()
    {
        s_EverInitialized = false;
        s_instance = null;
        LastInitError = null;
    }
#endif

    public static void EnsureSteamAppIdFiles()
    {
        string id = SteamAppConfig.AppId.ToString();
        string[] dirs =
        {
            Directory.GetCurrentDirectory(),
            Path.GetFullPath(Path.Combine(Application.dataPath, "..")),
#if UNITY_EDITOR
            Path.GetFullPath(Path.Combine(Application.dataPath, "..", "..")),
#endif
        };

        for (int i = 0; i < dirs.Length; i++)
        {
            try
            {
                if (string.IsNullOrEmpty(dirs[i]) || !Directory.Exists(dirs[i])) continue;
                File.WriteAllText(Path.Combine(dirs[i], "steam_appid.txt"), id + "\n");
            }
            catch (System.Exception e)
            {
                Debug.LogWarning("[SteamDiag] 写 steam_appid.txt 失败: " + e.Message);
            }
        }
    }

    [AOT.MonoPInvokeCallback(typeof(SteamAPIWarningMessageHook_t))]
    static void SteamAPIDebugTextHook(int nSeverity, System.Text.StringBuilder pchDebugText)
    {
        Debug.LogWarning(pchDebugText);
    }

    void Awake()
    {
        EnsureSteamAppIdFiles();

        if (s_instance != null)
        {
            Destroy(gameObject);
            return;
        }

        s_instance = this;
        DontDestroyOnLoad(gameObject);

        if (s_EverInitialized)
        {
            // 绝不能在未 Init 时把 Initialized 设为 true（会导致 Find 发出去但回调永不回来）
            LastInitError = "SteamAPI 本会话状态异常，请停止 Play 后再进一次";
            Debug.LogError("[SteamDiag] " + LastInitError);
            m_bInitialized = false;
            return;
        }

        if (!Packsize.Test())
            Debug.LogError("[Steamworks.NET] Packsize Test returned false.", this);
        if (!DllCheck.Test())
            Debug.LogError("[Steamworks.NET] DllCheck Test returned false.", this);

        try
        {
#if !UNITY_EDITOR
            if (SteamAPI.RestartAppIfNecessary(new AppId_t(SteamAppConfig.AppId)))
            {
                Application.Quit();
                return;
            }
#endif
        }
        catch (System.DllNotFoundException e)
        {
            LastInitError = "找不到 steam_api 库: " + e.Message;
            Debug.LogError("[SteamDiag] " + LastInitError, this);
            return;
        }

        if (!SteamAPI.IsSteamRunning())
        {
            LastInitError = "Steam 客户端未运行。请先打开 Steam 并登录，再进 Play。";
            Debug.LogError("[SteamDiag] " + LastInitError);
            m_bInitialized = false;
            return;
        }

        m_bInitialized = SteamAPI.Init();
        if (!m_bInitialized)
        {
            LastInitError =
                "SteamAPI_Init 失败。请确认库里有 App " + SteamAppConfig.AppId +
                "，且 steam_appid.txt 生效。";
            Debug.LogError("[SteamDiag] " + LastInitError);
            return;
        }

        s_EverInitialized = true;
        LastInitError = null;
        Debug.Log("[SteamDiag] SteamAPI_Init OK user=" + SteamFriends.GetPersonaName() +
                  " app=" + SteamUtils.GetAppID());
        SteamUserStats.RequestCurrentStats();
    }

    void OnEnable()
    {
        if (s_instance == null)
            s_instance = this;
        if (!m_bInitialized) return;
        if (m_SteamAPIWarningMessageHook == null)
        {
            m_SteamAPIWarningMessageHook = new SteamAPIWarningMessageHook_t(SteamAPIDebugTextHook);
            SteamClient.SetWarningMessageHook(m_SteamAPIWarningMessageHook);
        }
    }

    void OnDestroy()
    {
        if (s_instance != this) return;
        s_instance = null;
        if (m_bInitialized)
        {
            SteamAPI.Shutdown();
            m_bInitialized = false;
        }
        s_EverInitialized = false;
    }

    void Update()
    {
        if (!m_bInitialized) return;
        SteamAPI.RunCallbacks();
    }
#else
    public static bool Initialized => false;
    public static string LastInitError => "DISABLESTEAMWORKS";
#endif
}
