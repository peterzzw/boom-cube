using System;
using System.Collections.Generic;
using System.Globalization;
using System.Text;

/// <summary>一条待上报埋点。event_id 在入队时生成，重试不得更换。</summary>
public class AnalyticsEvent
{
    public string event_id;
    public string steam_id;
    public string session_id;
    public string run_id;
    public int? chapter;
    public int? level;
    public string event_name;
    public string client_time;
    public string game_version;
    public Dictionary<string, object> data;
    public bool important;

    public static bool IsCriticalName(string eventName)
    {
        return eventName == "level_complete"
            || eventName == "level_fail"
            || eventName == "game_start"
            || eventName == "game_exit";
    }

    public bool IsCritical => IsCriticalName(event_name);

    public string ToJsonObject()
    {
        var sb = new StringBuilder(256);
        sb.Append('{');
        WriteString(sb, "event_id", event_id);
        sb.Append(',');
        WriteString(sb, "steam_id", steam_id);
        sb.Append(',');
        WriteString(sb, "session_id", session_id);
        sb.Append(',');
        WriteString(sb, "run_id", run_id);
        sb.Append(',');
        WriteInt(sb, "chapter", chapter);
        sb.Append(',');
        WriteInt(sb, "level", level);
        sb.Append(',');
        WriteString(sb, "event_name", event_name);
        sb.Append(',');
        WriteString(sb, "client_time", client_time);
        sb.Append(',');
        WriteString(sb, "game_version", game_version);
        sb.Append(",\"data\":");
        WriteData(sb, data);
        sb.Append('}');
        return sb.ToString();
    }

    public static string ToBatchJson(IList<AnalyticsEvent> events)
    {
        var sb = new StringBuilder(512);
        sb.Append("{\"events\":[");
        if (events != null)
        {
            for (int i = 0; i < events.Count; i++)
            {
                if (i > 0) sb.Append(',');
                if (events[i] != null)
                    sb.Append(events[i].ToJsonObject());
            }
        }
        sb.Append("]}");
        return sb.ToString();
    }

    static void WriteString(StringBuilder sb, string key, string value)
    {
        sb.Append('"').Append(key).Append("\":");
        if (value == null)
            sb.Append("null");
        else
            Quote(sb, value);
    }

    static void WriteInt(StringBuilder sb, string key, int? value)
    {
        sb.Append('"').Append(key).Append("\":");
        if (value == null)
            sb.Append("null");
        else
            sb.Append(value.Value.ToString(CultureInfo.InvariantCulture));
    }

    static void WriteData(StringBuilder sb, Dictionary<string, object> data)
    {
        if (data == null || data.Count == 0)
        {
            sb.Append("null");
            return;
        }
        sb.Append('{');
        bool first = true;
        foreach (var kv in data)
        {
            if (string.IsNullOrEmpty(kv.Key)) continue;
            if (!first) sb.Append(',');
            first = false;
            Quote(sb, kv.Key);
            sb.Append(':');
            WriteValue(sb, kv.Value);
        }
        sb.Append('}');
    }

    static void WriteValue(StringBuilder sb, object value)
    {
        if (value == null)
        {
            sb.Append("null");
            return;
        }
        if (value is string s)
        {
            Quote(sb, s);
            return;
        }
        if (value is bool b)
        {
            sb.Append(b ? "true" : "false");
            return;
        }
        if (value is int i)
        {
            sb.Append(i.ToString(CultureInfo.InvariantCulture));
            return;
        }
        if (value is long l)
        {
            // 禁止把 SteamID 一类标识写成 JSON number；调用方应传 string。
            sb.Append(l.ToString(CultureInfo.InvariantCulture));
            return;
        }
        if (value is float f)
        {
            sb.Append(f.ToString("0.###", CultureInfo.InvariantCulture));
            return;
        }
        if (value is double d)
        {
            sb.Append(d.ToString("0.###", CultureInfo.InvariantCulture));
            return;
        }
        if (value is Dictionary<string, object> nested)
        {
            WriteData(sb, nested);
            return;
        }
        Quote(sb, Convert.ToString(value, CultureInfo.InvariantCulture) ?? "");
    }

    static void Quote(StringBuilder sb, string value)
    {
        sb.Append('"');
        if (value != null)
        {
            for (int i = 0; i < value.Length; i++)
            {
                char c = value[i];
                switch (c)
                {
                    case '\\': sb.Append("\\\\"); break;
                    case '"': sb.Append("\\\""); break;
                    case '\n': sb.Append("\\n"); break;
                    case '\r': sb.Append("\\r"); break;
                    case '\t': sb.Append("\\t"); break;
                    default:
                        if (c < 32)
                            sb.Append("\\u").Append(((int)c).ToString("x4"));
                        else
                            sb.Append(c);
                        break;
                }
            }
        }
        sb.Append('"');
    }
}
