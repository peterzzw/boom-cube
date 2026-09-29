using System;
using System.Collections;
using System.Collections.Generic;
using System.Text;
using UnityEngine;
using UnityEngine.Networking;

/// <summary>批量 HTTPS 上报。失败留在队列，按 10/30/60/120/300 秒退避，不阻塞玩法。</summary>
public class AnalyticsUploader
{
    static readonly int[] BackoffSeconds = { 10, 30, 60, 120, 300 };

    readonly MonoBehaviour runner;
    readonly AnalyticsQueue queue;
    Coroutine loop;
    bool uploading;
    int failStreak;
    float nextAllowedUnscaled = -1f;

    public AnalyticsUploader(MonoBehaviour runner, AnalyticsQueue queue)
    {
        this.runner = runner;
        this.queue = queue;
    }

    public void Start()
    {
        if (loop != null || runner == null) return;
        loop = runner.StartCoroutine(FlushLoop());
    }

    public void Stop()
    {
        if (loop != null && runner != null)
            runner.StopCoroutine(loop);
        loop = null;
    }

    public void RequestImmediate()
    {
        nextAllowedUnscaled = -1f;
        if (!uploading && runner != null && runner.isActiveAndEnabled)
            runner.StartCoroutine(UploadOnce());
    }

    IEnumerator FlushLoop()
    {
        var wait = new WaitForSecondsRealtime(1f);
        float elapsed = 0f;
        while (true)
        {
            yield return wait;
            elapsed += 1f;
            if (uploading) continue;
            if (queue.Count <= 0)
            {
                elapsed = 0f;
                continue;
            }
            bool sizeReady = queue.Count >= AnalyticsConfig.BatchSize;
            bool timeReady = elapsed >= AnalyticsConfig.FlushInterval;
            if (sizeReady || timeReady)
            {
                elapsed = 0f;
                yield return UploadOnce();
            }
        }
    }

    IEnumerator UploadOnce()
    {
        if (uploading) yield break;
        if (queue.Count <= 0) yield break;
        if (Time.unscaledTime < nextAllowedUnscaled) yield break;

        List<AnalyticsEvent> batch = queue.Peek(AnalyticsConfig.BatchSize);
        if (batch.Count <= 0) yield break;
        if (HasEmptySteamId(batch))
        {
            if (AnalyticsManager.EnableDebugLog)
                Debug.Log("[Analytics] Upload skipped: steam_id not ready");
            yield break;
        }

        uploading = true;
        string json = AnalyticsEvent.ToBatchJson(batch);
        byte[] body = Encoding.UTF8.GetBytes(json);
        string url = AnalyticsConfig.ApiUrl;

        if (AnalyticsManager.EnableDebugLog)
            Debug.Log("[Analytics] Upload " + batch.Count + " events");

        using (var req = new UnityWebRequest(url, UnityWebRequest.kHttpVerbPOST))
        {
            req.uploadHandler = new UploadHandlerRaw(body);
            req.downloadHandler = new DownloadHandlerBuffer();
            req.SetRequestHeader("Content-Type", "application/json");
            req.timeout = 15;
            yield return req.SendWebRequest();

            bool ok = IsSuccess(req);
            if (ok)
            {
                failStreak = 0;
                nextAllowedUnscaled = -1f;
                queue.RemovePrefix(batch.Count);
                if (AnalyticsManager.EnableDebugLog)
                    Debug.Log("[Analytics] Upload success");
            }
            else
            {
                failStreak++;
                int idx = Mathf.Clamp(failStreak - 1, 0, BackoffSeconds.Length - 1);
                int wait = BackoffSeconds[idx];
                nextAllowedUnscaled = Time.unscaledTime + wait;
                if (AnalyticsManager.EnableDebugLog)
                {
                    string err = req.error;
                    string resp = req.downloadHandler != null ? req.downloadHandler.text : "";
                    Debug.LogWarning("[Analytics] Upload failed wait=" + wait + "s " + err + " " + resp);
                }
            }
        }
        uploading = false;
    }

    static bool HasEmptySteamId(List<AnalyticsEvent> batch)
    {
        for (int i = 0; i < batch.Count; i++)
        {
            if (batch[i] != null && string.IsNullOrEmpty(batch[i].steam_id))
                return true;
        }
        return false;
    }

    static bool IsSuccess(UnityWebRequest req)
    {
        if (req == null) return false;
#if UNITY_2020_1_OR_NEWER
        if (req.result != UnityWebRequest.Result.Success) return false;
#else
        if (req.isNetworkError || req.isHttpError) return false;
#endif
        if (req.responseCode < 200 || req.responseCode >= 300) return false;
        string text = req.downloadHandler != null ? req.downloadHandler.text : "";
        if (string.IsNullOrEmpty(text)) return true;
        return text.IndexOf("\"success\":false", StringComparison.OrdinalIgnoreCase) < 0;
    }
}
