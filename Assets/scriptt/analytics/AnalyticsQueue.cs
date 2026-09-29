using System;
using System.Collections.Generic;
using System.IO;
using System.Text;
using UnityEngine;

/// <summary>本地事件队列 + persistentDataPath 持久化。超过上限时优先丢掉最旧的非关键事件。</summary>
public class AnalyticsQueue
{
    const string FileName = "analytics_queue.json";
    readonly List<AnalyticsEvent> items = new List<AnalyticsEvent>(64);

    public int Count => items.Count;

    public static string FilePath =>
        Path.Combine(Application.persistentDataPath, FileName);

    public void Enqueue(AnalyticsEvent evt)
    {
        if (evt == null) return;
        items.Add(evt);
        TrimIfNeeded();
        Save();
    }

    public List<AnalyticsEvent> Peek(int maxCount)
    {
        int n = Mathf.Clamp(maxCount, 0, items.Count);
        var batch = new List<AnalyticsEvent>(n);
        for (int i = 0; i < n; i++)
            batch.Add(items[i]);
        return batch;
    }

    public void RemovePrefix(int count)
    {
        if (count <= 0) return;
        if (count >= items.Count)
            items.Clear();
        else
            items.RemoveRange(0, count);
        Save();
    }

    public void FillSteamId(string steamId)
    {
        if (string.IsNullOrEmpty(steamId)) return;
        bool changed = false;
        for (int i = 0; i < items.Count; i++)
        {
            if (items[i] == null) continue;
            if (string.IsNullOrEmpty(items[i].steam_id))
            {
                items[i].steam_id = steamId;
                changed = true;
            }
        }
        if (changed) Save();
    }

    public void Load()
    {
        items.Clear();
        string path = FilePath;
        try
        {
            if (!File.Exists(path))
                return;
            string json = File.ReadAllText(path, Encoding.UTF8);
            if (string.IsNullOrEmpty(json))
                return;
            ParseArray(json, items);
        }
        catch (Exception e)
        {
            Debug.LogWarning("[Analytics] Failed to load queue: " + e.Message);
            items.Clear();
        }
    }

    public void Save()
    {
        try
        {
            string path = FilePath;
            string dir = Path.GetDirectoryName(path);
            if (!string.IsNullOrEmpty(dir) && !Directory.Exists(dir))
                Directory.CreateDirectory(dir);
            File.WriteAllText(path, AnalyticsEvent.ToBatchJson(items), Encoding.UTF8);
        }
        catch (Exception e)
        {
            Debug.LogWarning("[Analytics] Failed to save queue: " + e.Message);
        }
    }

    void TrimIfNeeded()
    {
        int max = AnalyticsConfig.MaxQueueSize;
        if (items.Count <= max) return;
        while (items.Count > max)
        {
            int drop = IndexOfOldestNonCritical();
            if (drop < 0)
                drop = 0;
            items.RemoveAt(drop);
        }
    }

    int IndexOfOldestNonCritical()
    {
        for (int i = 0; i < items.Count; i++)
        {
            if (items[i] == null || !items[i].IsCritical)
                return i;
        }
        return -1;
    }

    static void ParseArray(string json, List<AnalyticsEvent> dest)
    {
        int eventsKey = json.IndexOf("\"events\"", StringComparison.Ordinal);
        int start = json.IndexOf('[', eventsKey >= 0 ? eventsKey : 0);
        if (start < 0) return;
        int i = start + 1;
        while (i < json.Length)
        {
            SkipWs(json, ref i);
            if (i >= json.Length || json[i] == ']') break;
            if (json[i] == ',') { i++; continue; }
            if (json[i] != '{') break;
            if (!TryReadObject(json, ref i, out var evt) || evt == null)
                break;
            if (!string.IsNullOrEmpty(evt.event_id) && !string.IsNullOrEmpty(evt.event_name))
                dest.Add(evt);
        }
    }

    static bool TryReadObject(string json, ref int i, out AnalyticsEvent evt)
    {
        evt = new AnalyticsEvent();
        evt.data = new Dictionary<string, object>();
        if (!Expect(json, ref i, '{')) return false;
        while (i < json.Length)
        {
            SkipWs(json, ref i);
            if (i < json.Length && json[i] == '}') { i++; break; }
            if (json[i] == ',') { i++; continue; }
            if (!TryReadString(json, ref i, out string key)) return false;
            SkipWs(json, ref i);
            if (!Expect(json, ref i, ':')) return false;
            SkipWs(json, ref i);
            if (!TryReadValue(json, ref i, out object value)) return false;
            Assign(evt, key, value);
        }
        if (evt.data.Count == 0) evt.data = null;
        return true;
    }

    static void Assign(AnalyticsEvent evt, string key, object value)
    {
        switch (key)
        {
            case "event_id": evt.event_id = value as string; break;
            case "steam_id": evt.steam_id = value as string; break;
            case "session_id": evt.session_id = value as string; break;
            case "run_id": evt.run_id = value as string; break;
            case "event_name": evt.event_name = value as string; break;
            case "client_time": evt.client_time = value as string; break;
            case "game_version": evt.game_version = value as string; break;
            case "chapter": evt.chapter = AsInt(value); break;
            case "level": evt.level = AsInt(value); break;
            case "data":
                evt.data = value as Dictionary<string, object>;
                break;
        }
        if (AnalyticsEvent.IsCriticalName(evt.event_name))
            evt.important = true;
    }

    static int? AsInt(object value)
    {
        if (value == null) return null;
        if (value is long l) return (int)l;
        if (value is int i) return i;
        if (value is double d) return (int)d;
        if (int.TryParse(Convert.ToString(value), out int n)) return n;
        return null;
    }

    static bool TryReadValue(string json, ref int i, out object value)
    {
        value = null;
        SkipWs(json, ref i);
        if (i >= json.Length) return false;
        char c = json[i];
        if (c == '"')
        {
            if (!TryReadString(json, ref i, out string s)) return false;
            value = s;
            return true;
        }
        if (c == '{')
        {
            var dict = new Dictionary<string, object>();
            i++;
            while (i < json.Length)
            {
                SkipWs(json, ref i);
                if (i < json.Length && json[i] == '}') { i++; break; }
                if (json[i] == ',') { i++; continue; }
                if (!TryReadString(json, ref i, out string key)) return false;
                SkipWs(json, ref i);
                if (!Expect(json, ref i, ':')) return false;
                if (!TryReadValue(json, ref i, out object inner)) return false;
                if (!string.IsNullOrEmpty(key))
                    dict[key] = inner;
            }
            value = dict;
            return true;
        }
        if (c == 'n' && Match(json, ref i, "null")) { value = null; return true; }
        if (c == 't' && Match(json, ref i, "true")) { value = true; return true; }
        if (c == 'f' && Match(json, ref i, "false")) { value = false; return true; }
        int start = i;
        if (c == '-') i++;
        while (i < json.Length && (char.IsDigit(json[i]) || json[i] == '.')) i++;
        string num = json.Substring(start, i - start);
        if (num.IndexOf('.') >= 0)
        {
            if (double.TryParse(num, System.Globalization.NumberStyles.Float,
                System.Globalization.CultureInfo.InvariantCulture, out double d))
            {
                value = d;
                return true;
            }
        }
        else if (long.TryParse(num, out long l))
        {
            value = l;
            return true;
        }
        return false;
    }

    static bool TryReadString(string json, ref int i, out string value)
    {
        value = null;
        SkipWs(json, ref i);
        if (!Expect(json, ref i, '"')) return false;
        var sb = new StringBuilder();
        while (i < json.Length)
        {
            char c = json[i++];
            if (c == '"') { value = sb.ToString(); return true; }
            if (c != '\\') { sb.Append(c); continue; }
            if (i >= json.Length) return false;
            char e = json[i++];
            switch (e)
            {
                case '"': sb.Append('"'); break;
                case '\\': sb.Append('\\'); break;
                case 'n': sb.Append('\n'); break;
                case 'r': sb.Append('\r'); break;
                case 't': sb.Append('\t'); break;
                case 'u':
                    if (i + 4 > json.Length) return false;
                    if (int.TryParse(json.Substring(i, 4), System.Globalization.NumberStyles.HexNumber,
                        null, out int code))
                        sb.Append((char)code);
                    i += 4;
                    break;
                default: sb.Append(e); break;
            }
        }
        return false;
    }

    static bool Expect(string json, ref int i, char c)
    {
        SkipWs(json, ref i);
        if (i >= json.Length || json[i] != c) return false;
        i++;
        return true;
    }

    static bool Match(string json, ref int i, string token)
    {
        if (i + token.Length > json.Length) return false;
        if (json.Substring(i, token.Length) != token) return false;
        i += token.Length;
        return true;
    }

    static void SkipWs(string json, ref int i)
    {
        while (i < json.Length && char.IsWhiteSpace(json[i])) i++;
    }
}
