// SPDX-License-Identifier: MIT
// Copyright (c) 2026 boom-cube contributors
using UnityEngine;

/// <summary>
/// 第三章玩法：固定时间内完成指定消除次数，否则失败。
/// 第 1 关默认 200 秒 / 30 次（可由 JSON clearTarget、timeLimitSeconds 覆盖）。
/// </summary>
public static class Chapter3TimedClearMode
{
    public const float DefaultTimeLimitSeconds = 200f;
    public const int DefaultClearTarget = 30;

    static bool running;
    static int clearCount;
    static int clearTarget = DefaultClearTarget;

    public static bool Active => running && ChapterUtil.IsChapter3;

    /// <summary>走消除次数通关时，屏蔽得分达线通关。</summary>
    public static bool BlocksScoreVictory =>
        ChapterUtil.IsChapter3 && GetConfiguredClearTarget() > 0;

    public static int ClearCount => clearCount;
    public static int ClearTarget => clearTarget;

    public static void BeginForCurrentLevel()
    {
        if (!ChapterUtil.IsChapter3)
        {
            End();
            return;
        }

        clearTarget = GetConfiguredClearTarget();
        if (clearTarget <= 0)
            clearTarget = DefaultClearTarget;

        float timeLimit = GetConfiguredTimeLimit();
        if (timeLimit <= 0.01f)
            timeLimit = DefaultTimeLimitSeconds;

        clearCount = 0;
        running = true;

        if (TimerManager.Instance != null)
        {
            TimerManager.Instance.timeLimit = timeLimit;
            TimerManager.Instance.StartTimer();
            // 第三章用矩形进度条，隐藏旧的纯数字倒计时
            TimerManager.Instance.SetClassicTimerTextVisible(false);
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
        if (!running)
        {
            Chapter3TimerBar.Hide();
            return;
        }
        running = false;
        if (TimerManager.Instance != null && TimerManager.Instance.levelActive)
            TimerManager.Instance.StopTimer();
        // 恢复其它章节可用的经典倒计时文本（默认藏着也无）
        if (TimerManager.Instance != null)
            TimerManager.Instance.SetClassicTimerTextVisible(true);
        Chapter3TimerBar.Hide();
    }

    static void TriggerVictory()
    {
        if (!running) return;
        running = false;

        if (TimerManager.Instance != null)
            TimerManager.Instance.StopTimer();
        if (TimerManager.Instance != null)
            TimerManager.Instance.SetClassicTimerTextVisible(true);
        Chapter3TimerBar.Hide();

        StatusContant.FLAG = 2;
        Debug.Log($"[Chapter3TimedClearMode] victory clears={clearCount}/{clearTarget}");

        if (LevelManager.Instance != null)
            LevelManager.Instance.Victory();
        else
            VictoryScreenFx.PlayFullVictoryFallback();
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
        // 第三章第 1 关默认 30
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
