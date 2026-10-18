using System;
using System.Collections;
using System.Text;
using UnityEngine;
using UnityEngine.Networking;

/// <summary>
/// 回首页、以及金币不足去领验证码时，把上次对齐后的差额写上服务器。
/// 从没对齐过则只拉服务器余额，不把本地默认金币传上去。
/// </summary>
public static class GoldSync
{
    const string SyncIdKey = "BoomCube.Gold.SyncId";
    const string SyncDeltaKey = "BoomCube.Gold.SyncDelta";

    static bool busy;
    static bool again;
    static bool lastOk;
    static Runner runner;

    [Serializable]
    class PullBody
    {
        public string steam_id;
    }

    [Serializable]
    class SyncBody
    {
        public string steam_id;
        public int delta;
        public string sync_id;
    }

    [Serializable]
    class GoldData
    {
        public int gold;
        public long last_seq;
        public bool created;
        public bool applied;
    }

    [Serializable]
    class GoldEnvelope
    {
        public bool success;
        public string message;
        public GoldData data;
    }

    class HttpResult
    {
        public bool ok;
        public string text;
        public GoldEnvelope env;
    }

    public static void PullOnHome(MonoBehaviour host)
    {
        again = true;
        EnsureRunner().Kick();
    }

    public static IEnumerator AlignToServer(Action<bool> done)
    {
        again = true;
        EnsureRunner().Kick();
        while (busy || again)
            yield return null;
        if (done != null)
            done(lastOk);
    }

    static Runner EnsureRunner()
    {
        if (runner != null)
            return runner;
        var go = new GameObject("GoldSyncRunner");
        UnityEngine.Object.DontDestroyOnLoad(go);
        runner = go.AddComponent<Runner>();
        return runner;
    }

    sealed class Runner : MonoBehaviour
    {
        public void Kick()
        {
            if (!busy)
                StartCoroutine(Drive());
        }
    }

    static IEnumerator Drive()
    {
        if (busy)
            yield break;
        busy = true;
        try
        {
            do
            {
                again = false;
                lastOk = false;
                string steamId = "";
                for (int i = 0; i < 40 && string.IsNullOrEmpty(steamId); i++)
                {
                    steamId = AnalyticsManager.CurrentSteamId();
                    if (!string.IsNullOrEmpty(steamId))
                        break;
                    yield return null;
                }
                if (string.IsNullOrEmpty(steamId))
                    continue;
                bool ok = false;
                var step = AlignOnce(steamId, v => ok = v);
                while (step.MoveNext())
                    yield return step.Current;
                lastOk = ok;
            }
            while (again);
        }
        finally
        {
            busy = false;
            if (again)
                EnsureRunner().Kick();
        }
    }

    static IEnumerator AlignOnce(string steamId, Action<bool> done)
    {
        if (!GoldWallet.HasAckedBalance())
        {
            bool pulled = false;
            var pull = Pull(steamId, v => pulled = v);
            while (pull.MoveNext())
                yield return pull.Current;
            done(pulled);
            yield break;
        }

        EnsureSnapshot();
        HttpResult sent = null;
        var body = new SyncBody
        {
            steam_id = steamId,
            delta = PlayerPrefs.GetInt(SyncDeltaKey, 0),
            sync_id = PlayerPrefs.GetString(SyncIdKey, "")
        };
        yield return Post(AnalyticsConfig.ApiOrigin + "/api/gold/sync", JsonUtility.ToJson(body), r => sent = r);
        if (sent == null || !sent.ok || sent.env == null || !sent.env.success || sent.env.data == null)
        {
            done(false);
            yield break;
        }
        ClearSnapshot();
        GoldWallet.ApplyServerBalance(Mathf.Max(0, sent.env.data.gold));
        done(true);
    }

    static void EnsureSnapshot()
    {
        if (!string.IsNullOrEmpty(PlayerPrefs.GetString(SyncIdKey, "")))
            return;
        int delta = GoldWallet.Get() - GoldWallet.GetAcked();
        PlayerPrefs.SetString(SyncIdKey, Guid.NewGuid().ToString("N"));
        PlayerPrefs.SetInt(SyncDeltaKey, delta);
        PlayerPrefs.Save();
    }

    static void ClearSnapshot()
    {
        PlayerPrefs.DeleteKey(SyncIdKey);
        PlayerPrefs.DeleteKey(SyncDeltaKey);
        PlayerPrefs.Save();
    }

    static IEnumerator Pull(string steamId, Action<bool> done)
    {
        HttpResult pulled = null;
        yield return Post(AnalyticsConfig.ApiOrigin + "/api/gold/balance",
            JsonUtility.ToJson(new PullBody { steam_id = steamId }),
            r => pulled = r);
        if (pulled == null || !pulled.ok || pulled.env == null || !pulled.env.success || pulled.env.data == null)
        {
            done(false);
            yield break;
        }
        GoldWallet.ApplyServerBalance(Mathf.Max(0, pulled.env.data.gold));
        done(true);
    }

    static IEnumerator Post(string url, string json, Action<HttpResult> done)
    {
        byte[] raw = Encoding.UTF8.GetBytes(json);
        var req = new UnityWebRequest(url, UnityWebRequest.kHttpVerbPOST);
        req.uploadHandler = new UploadHandlerRaw(raw);
        req.downloadHandler = new DownloadHandlerBuffer();
        req.SetRequestHeader("Content-Type", "application/json");
        req.timeout = 8;
        yield return req.SendWebRequest();
        var result = new HttpResult();
        result.ok = IsSuccess(req);
        result.text = req.downloadHandler != null ? req.downloadHandler.text : "";
        try
        {
            if (!string.IsNullOrEmpty(result.text))
                result.env = JsonUtility.FromJson<GoldEnvelope>(result.text);
        }
        catch (Exception)
        {
            result.env = null;
        }
        req.Dispose();
        done(result);
    }

    static bool IsSuccess(UnityWebRequest req)
    {
        if (req == null)
            return false;
#if UNITY_2020_1_OR_NEWER
        if (req.result != UnityWebRequest.Result.Success)
            return false;
#else
        if (req.isNetworkError || req.isHttpError)
            return false;
#endif
        return req.responseCode >= 200 && req.responseCode < 300;
    }
}
