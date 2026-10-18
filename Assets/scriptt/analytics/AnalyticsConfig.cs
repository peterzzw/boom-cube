using System;
using System.IO;
using UnityEngine;

/// <summary>埋点 API 地址与批量参数。生产 URL 只放配置，不散落在玩法脚本里。</summary>
public static class AnalyticsConfig
{
    public const string DefaultApiUrl = "http://112.124.6.253/api/events";
    public const int DefaultBatchSize = 10;
    public const float DefaultFlushInterval = 10f;
    public const int MaxQueueSize = 5000;

    static bool loaded;
    static string apiUrl = DefaultApiUrl;
    static int batchSize = DefaultBatchSize;
    static float flushInterval = DefaultFlushInterval;
    static bool debug;

    public static string ApiUrl
    {
        get
        {
            EnsureLoaded();
            return string.IsNullOrEmpty(apiUrl) ? DefaultApiUrl : apiUrl;
        }
    }

    public static string ApiOrigin
    {
        get
        {
            string u = ApiUrl;
            int i = u.LastIndexOf("/api/", StringComparison.OrdinalIgnoreCase);
            if (i >= 0)
                return u.Substring(0, i);
            return u.TrimEnd('/');
        }
    }

    public static int BatchSize
    {
        get
        {
            EnsureLoaded();
            return Mathf.Clamp(batchSize, 1, 100);
        }
    }

    public static float FlushInterval
    {
        get
        {
            EnsureLoaded();
            return Mathf.Clamp(flushInterval, 1f, 120f);
        }
    }

    public static bool DebugLog
    {
        get
        {
            EnsureLoaded();
#if UNITY_EDITOR
            return true;
#else
            return debug;
#endif
        }
    }

    static void EnsureLoaded()
    {
        if (loaded) return;
        loaded = true;
        debug = false;
        TryLoadFile(Path.Combine(Application.streamingAssetsPath, "analytics.json"));
    }

    static void TryLoadFile(string path)
    {
        try
        {
            if (string.IsNullOrEmpty(path) || !File.Exists(path))
                return;
            string json = File.ReadAllText(path);
            if (string.IsNullOrEmpty(json))
                return;
            var cfg = JsonUtility.FromJson<FileConfig>(json);
            if (cfg == null) return;
            if (!string.IsNullOrEmpty(cfg.api_url))
                apiUrl = cfg.api_url.Trim();
            if (cfg.batch_size > 0)
                batchSize = cfg.batch_size;
            if (cfg.flush_interval > 0)
                flushInterval = cfg.flush_interval;
            debug = cfg.debug;
        }
        catch (Exception e)
        {
            Debug.LogWarning("[Analytics] Failed to load config: " + e.Message);
        }
    }

    [Serializable]
    class FileConfig
    {
        public string api_url;
        public int batch_size;
        public float flush_interval;
        public bool debug;
    }
}
