// SPDX-License-Identifier: MIT
// Copyright (c) 2026 boom-cube contributors
using UnityEngine;

/// <summary>
/// 第三章玩法：固定时间内完成指定消除次数，否则失败。
/// 自带计时驱动（不依赖场景 TimerManager 是否存在/是否在跑）。
/// </summary>
public static class Chapter3TimedClearMode
{
    public const float DefaultTimeLimitSeconds = 200f;
    public const int DefaultClearTarget = 30;

    static bool running;
    static int clearCount;
    static int clearTarget = DefaultClearTarget;
    static float timeLimit = DefaultTimeLimitSeconds;
    static float timeLeft;
    static bool timedOut;
    static Chapter3TimedClearRunner runner;

    public static bool Active => running && ChapterUtil.IsChapter3 && !EndlessMode.Active;

    public static bool BlocksScoreVictory =>
        ChapterUtil.IsChapter3 && !EndlessMode.Active && GetConfiguredClearTarget() > 0;

    public static int ClearCount => clearCount;
    public static int ClearTarget => clearTarget;
    public static float TimeLimit => timeLimit;
    public static float TimeLeft => timeLeft;

    public static void BeginForCurrentLevel()
    {
        if (!ChapterUtil.IsChapter3 || EndlessMode.Active)
        {
            End();
            return;
        }

        clearTarget = GetConfiguredClearTarget();
        if (clearTarget <= 0)
            clearTarget = DefaultClearTarget;

        timeLimit = GetConfiguredTimeLimit();
        if (timeLimit <= 0.01f)
            timeLimit = DefaultTimeLimitSeconds;

        clearCount = 0;
        timeLeft = timeLimit;
        timedOut = false;
        running = true;

        EnsureRunner();

        // 顺带藏旧数字倒计时（有的话）
        if (TimerManager.Instance != null)
        {
            TimerManager.Instance.SetClassicTimerTextVisible(false);
            // 不再依赖它的 Update；避免双重超时
            TimerManager.Instance.StopTimer();
        }

        Chapter3TimerBar.Show();
        RefreshProgressUi();
        Debug.Log($"[Chapter3TimedClearMode] begin time={timeLimit}s clears={clearTarget}");
    }

    public static void OnClearEvent()
    {
        if (!Active) return;
        if (StatusContant.FLAG == 2 || StatusContant.UPDATEFLAG == 2) return;

        clearCount++;
        RefreshProgressUi();

        if (clearCount >= clearTarget)
            TriggerVictory();
    }

    public static void End()
    {
        running = false;
        timedOut = false;
        if (TimerManager.Instance != null)
            TimerManager.Instance.SetClassicTimerTextVisible(true);
        Chapter3TimerBar.Hide();
    }

    /// <summary>由 Runner 每帧调用。</summary>
    public static void Tick(float dt)
    {
        if (!Active || timedOut) return;
        if (StatusContant.FLAG == 2 || StatusContant.UPDATEFLAG == 2) return;

        timeLeft -= dt;
        if (timeLeft > 0f) return;

        timeLeft = 0f;
        timedOut = true;
        running = false;
        Chapter3TimerBar.Hide();
        Debug.Log("[Chapter3TimedClearMode] time out → defeat");

        if (LevelManager.Instance != null)
            LevelManager.Instance.Defeat();
        else if (MainManager.ile != null)
            MainManager.ile.Defeat();
    }

    static void TriggerVictory()
    {
        if (!running) return;
        running = false;
        Chapter3TimerBar.Hide();
        if (TimerManager.Instance != null)
            TimerManager.Instance.SetClassicTimerTextVisible(true);

        StatusContant.FLAG = 2;
        Debug.Log($"[Chapter3TimedClearMode] victory clears={clearCount}/{clearTarget}");

        if (LevelManager.Instance != null)
            LevelManager.Instance.Victory();
        else
            VictoryScreenFx.PlayFullVictoryFallback();
    }

    static void EnsureRunner()
    {
        if (runner != null) return;
        var go = new GameObject("Chapter3TimedClearRunner");
        Object.DontDestroyOnLoad(go);
        runner = go.AddComponent<Chapter3TimedClearRunner>();
    }

    static void RefreshProgressUi()
    {
        if (ProgressUI.Instance == null) return;
        float t = clearTarget <= 0 ? 0f : Mathf.Clamp01(clearCount / (float)clearTarget);
        ProgressUI.Instance.SetProgress(t, clearCount, clearTarget);
    }

    static int GetConfiguredClearTarget()
    {
        var p = StatusContant.levelConfig?.difficultyObject?.paramsData;
        if (p != null && p.clearTarget > 0)
            return p.clearTarget;
        if (StatusContant.levelIndex == ChapterUtil.Chapter3FirstLevelId)
            return DefaultClearTarget;
        return p != null ? p.clearTarget : DefaultClearTarget;
    }

    static float GetConfiguredTimeLimit()
    {
        var p = StatusContant.levelConfig?.difficultyObject?.paramsData;
        if (p != null && p.timeLimitSeconds > 0.01f)
            return p.timeLimitSeconds;
        if (StatusContant.levelIndex == ChapterUtil.Chapter3FirstLevelId)
            return DefaultTimeLimitSeconds;
        return p != null ? p.timeLimitSeconds : DefaultTimeLimitSeconds;
    }
}

/// <summary>第三章限时心跳：用 unscaledDeltaTime，不受 timeScale 卡死影响。</summary>
public class Chapter3TimedClearRunner : MonoBehaviour
{
    void Update()
    {
        if (!Chapter3TimedClearMode.Active) return;
        Chapter3TimedClearMode.Tick(Time.unscaledDeltaTime);
    }
}
