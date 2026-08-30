using UnityEngine;

/// <summary>本局正式开打后的通关计时（不受 timeScale 暂停影响）。</summary>
public static class LevelPlayTimer
{
    static float startUnscaled = -1f;
    static float captured = -1f;
    static bool stopped;

    public static void StartRun()
    {
        if (EndlessMode.Active)
        {
            Reset();
            return;
        }
        startUnscaled = Time.unscaledTime;
        captured = -1f;
        stopped = false;
    }

    public static void Reset()
    {
        startUnscaled = -1f;
        captured = -1f;
        stopped = false;
    }

    /// <summary>通关瞬间记下用时；重复调用返回同一结果。</summary>
    public static float CaptureIfNeeded()
    {
        if (stopped && captured >= 0f)
            return captured;
        if (startUnscaled < 0f)
        {
            captured = 0f;
            stopped = true;
            return captured;
        }
        captured = Mathf.Max(0f, Time.unscaledTime - startUnscaled);
        stopped = true;
        return captured;
    }

    public static float LastDuration
    {
        get
        {
            if (captured >= 0f)
                return captured;
            if (startUnscaled < 0f)
                return 0f;
            return Mathf.Max(0f, Time.unscaledTime - startUnscaled);
        }
    }

    public static string Format(float seconds)
    {
        int t = Mathf.Max(0, Mathf.RoundToInt(seconds));
        int h = t / 3600;
        int m = (t % 3600) / 60;
        int s = t % 60;
        if (h > 0)
            return h.ToString() + ":" + m.ToString("00") + ":" + s.ToString("00");
        return m.ToString() + ":" + s.ToString("00");
    }
}
