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
    static SteamManager s_instance;
    static bool s_nativeAlive;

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

    /// <summary>打开排行榜时再试一次 Init，避免 Steam 比 Unity 晚启动。</summary>
    public static bool TryInit()
    {
        EnsureSteamAppIdFiles();
        EnsureExists();
        if (s_instance == null) return false;
        if (s_instance.m_bInitialized) return true;
        s_instance.InitSteam();
        return s_instance.m_bInitialized;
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
        s_instance = null;
        s_nativeAlive = false;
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
        InitSteam();
        if (!m_bInitialized)
            StartCoroutine(RetryInitRoutine());
    }

    System.Collections.IEnumerator RetryInitRoutine()
    {
        for (int i = 0; i < 8; i++)
        {
            yield return new WaitForSecondsRealtime(1f);
            if (m_bInitialized) yield break;
            InitSteam();
            if (m_bInitialized) yield break;
        }
    }

    void InitSteam()
    {
        if (m_bInitialized) return;

        EnsureSteamAppIdFiles();

        if (!Packsize.Test())
            Debug.LogWarning("[Steamworks.NET] Packsize Test returned false.", this);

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
            Debug.LogWarning("[SteamDiag] " + LastInitError, this);
            return;
        }

        bool steamRunning = false;
        try { steamRunning = SteamAPI.IsSteamRunning(); }
        catch (System.Exception e)
        {
            Debug.LogWarning("[SteamDiag] IsSteamRunning 异常: " + e.Message);
        }

        if (TryAdoptExistingSteam())
            return;

        string errMsg = "";
        ESteamAPIInitResult result;
        try
        {
            result = SteamAPI.InitEx(out errMsg);
        }
        catch (System.DllNotFoundException e)
        {
            LastInitError = "找不到 steam_api 库: " + e.Message;
            Debug.LogWarning("[SteamDiag] " + LastInitError, this);
            return;
        }
        catch (System.Exception e)
        {
            LastInitError = "SteamAPI_InitEx 异常: " + e.Message;
            Debug.LogWarning("[SteamDiag] " + LastInitError, this);
            return;
        }

        if (result == ESteamAPIInitResult.k_ESteamAPIInitResult_OK)
        {
            MarkInitialized();
            return;
        }

        if (TryAdoptExistingSteam())
            return;

        if (result == ESteamAPIInitResult.k_ESteamAPIInitResult_NoSteamClient || !steamRunning)
            LastInitError = "Steam 客户端未运行。请先打开 Steam 并登录账号，再停掉 Play 重新进入。";
        else if (result == ESteamAPIInitResult.k_ESteamAPIInitResult_VersionMismatch)
            LastInitError = "Steam 客户端过旧，请更新 Steam 后再试。 " + errMsg;
        else
            LastInitError = string.IsNullOrEmpty(errMsg)
                ? ("SteamAPI_Init 失败(" + result + ")。请确认已登录且库里有 App " + SteamAppConfig.AppId)
                : errMsg;
        Debug.LogWarning("[SteamDiag] " + LastInitError);
    }

    bool TryAdoptExistingSteam()
    {
        if (!s_nativeAlive) return false;
        if (!CallbackDispatcher.IsInitialized) return false;
        try
        {
            var pipe = SteamAPI.GetHSteamPipe();
            if (pipe == (HSteamPipe)0) return false;
            MarkInitialized();
            return true;
        }
        catch (System.Exception e)
        {
            Debug.LogWarning("[SteamDiag] 复用 Steam 连接失败: " + e.Message);
            return false;
        }
    }

    void MarkInitialized()
    {
        m_bInitialized = true;
        s_nativeAlive = true;
        LastInitError = null;
        try
        {
            SteamUserStats.RequestCurrentStats();
        }
        catch (System.Exception e)
        {
            Debug.LogWarning("[SteamDiag] Init 后读用户信息失败: " + e.Message);
        }
    }

    void OnEnable()
    {
        if (s_instance == null)
            s_instance = this;
        if (!m_bInitialized) return;
        if (m_SteamAPIWarningMessageHook == null)
        {
            m_SteamAPIWarningMessageHook = new SteamAPIWarningMessageHook_t(SteamAPIDebugTextHook);
            try { SteamClient.SetWarningMessageHook(m_SteamAPIWarningMessageHook); }
            catch (System.Exception e) { Debug.LogWarning("[SteamDiag] SetWarningMessageHook: " + e.Message); }
        }
    }

    void OnDestroy()
    {
        if (s_instance != this) return;
        s_instance = null;
#if UNITY_EDITOR
        // Editor 里 Shutdown 后再 Init 经常失败，Play 停止时保持 native 连接
        m_bInitialized = false;
#else
        ShutdownNative();
#endif
    }

    void OnApplicationQuit()
    {
        ShutdownNative();
    }

    void ShutdownNative()
    {
        if (!s_nativeAlive && !m_bInitialized) return;
        try { SteamAPI.Shutdown(); }
        catch (System.Exception e) { Debug.LogWarning("[SteamDiag] SteamAPI.Shutdown: " + e.Message); }
        m_bInitialized = false;
        s_nativeAlive = false;
    }

    public static bool CanRunCallbacks()
    {
        return s_instance != null && s_instance.m_bInitialized && CallbackDispatcher.IsInitialized;
    }

    void Update()
    {
        if (!m_bInitialized) return;
        if (!CallbackDispatcher.IsInitialized)
        {
            m_bInitialized = false;
            s_nativeAlive = false;
            return;
        }
        SteamAPI.RunCallbacks();
    }

#else
    public static bool Initialized => false;
    public static string LastInitError => "DISABLESTEAMWORKS";
    public static bool TryInit() => false;
    public static bool CanRunCallbacks() => false;
#endif
}
