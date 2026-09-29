// SPDX-License-Identifier: MIT
// Copyright (c) 2026 boom-cube contributors
using UnityEngine;

/// <summary>
/// 第三章倒计时：顶部进度条走限时；超时失败。
/// 通关可以是目标分，也可以是消除次数（未配 targetScore 时）。
/// </summary>
public static class Chapter3TimedClearMode
{
    public const float DefaultTimeLimitSeconds = 200f;
    public const int DefaultClearTarget = 30;

    static bool running;
    static bool pendingVictory;
    static int clearCount;
    static int clearTarget;
    static float timeLimit = DefaultTimeLimitSeconds;
    static float timeLeft;
    static bool timedOut;
    static Chapter3TimedClearRunner runner;
    static int lastMusicTier = -1;

    static bool frozenForGuide;

    public static bool Active => running && ChapterUtil.IsChapter3 && !EndlessMode.Active;

    /// <summary>本关是否显示倒计时条并在超时失败。</summary>
    public static bool UsesTimer
    {
        get
        {
            if (!ChapterUtil.IsChapter3 || EndlessMode.Active)
                return false;
            return GetConfiguredTimeLimit() > 0.01f;
        }
    }

    /// <summary>是否靠消除次数通关（配了 targetScore 则改走得分）。</summary>
    public static bool UsesClearCountVictory
    {
        get
        {
            if (!ChapterUtil.IsChapter3 || EndlessMode.Active)
                return false;
            var p = StatusContant.levelConfig?.difficultyObject?.paramsData;
            if (p != null && p.targetScore > 0)
                return false;
            return GetConfiguredClearTarget() > 0;
        }
    }

    /// <summary>兼容旧名：有倒计时就要开第三章时钟。</summary>
    public static bool UsesTimedClear => UsesTimer || UsesClearCountVictory;

    public static bool BlocksScoreVictory => UsesClearCountVictory;

    public static int ClearCount => clearCount;
    public static int ClearTarget => clearTarget;
    public static float TimeLimit => timeLimit;
    public static float TimeLeft => timeLeft;

    /// <summary>第 23 关：倒计时过半后自然下落速度 ×2。</summary>
    public static float FallSpeedMultiplier
    {
        get
        {
            if (!Active || StatusContant.levelIndex != ChapterUtil.Chapter3ThirdLevelId)
                return 1f;
            if (timeLimit <= 0.01f)
                return 1f;
            return timeLeft <= timeLimit * 0.5f ? 2f : 1f;
        }
    }

    public static void BeginForCurrentLevel()
    {
        if (!UsesTimer && !UsesClearCountVictory)
        {
            End();
            return;
        }

        clearTarget = UsesClearCountVictory ? GetConfiguredClearTarget() : 0;
        if (UsesClearCountVictory && clearTarget <= 0)
            clearTarget = DefaultClearTarget;

        timeLimit = GetConfiguredTimeLimit();
        if (UsesTimer && timeLimit <= 0.01f)
            timeLimit = DefaultTimeLimitSeconds;

        clearCount = 0;
        pendingVictory = false;
        timeLeft = timeLimit;
        timedOut = false;
        running = true;
        lastMusicTier = -1;
        SyncCountdownMusic();

        EnsureRunner();

        // 顺带藏旧数字倒计时（有的话）
        if (TimerManager.Instance != null)
        {
            TimerManager.Instance.SetClassicTimerTextVisible(false);
            // 不再依赖它的 Update；避免双重超时
            TimerManager.Instance.StopTimer();
        }

        if (UsesTimer)
            Chapter3TimerBar.Show();
        else
            Chapter3TimerBar.Hide();
        RefreshProgressUi();
        Debug.Log($"[Chapter3TimedClearMode] begin time={timeLimit}s scoreWin={!UsesClearCountVictory} clears={clearTarget}");
    }

    public static void OnClearEvent(int rows = 1)
    {
        if (!Active) return;
        if (StatusContant.FLAG == 2 || StatusContant.UPDATEFLAG == 2) return;

        int add = Mathf.Max(0, rows);
        if (add <= 0) return;

        clearCount += add;
        RefreshProgressUi();
        LevelScorePanel.Instance?.Refresh();

        if (clearTarget > 0 && clearCount >= clearTarget)
            pendingVictory = true;
    }

    /// <summary>等本次消除加分后再通关。</summary>
    public static void FlushPendingVictory()
    {
        if (HintOverlayAudio.IsHolding)
            return;
        if (!pendingVictory)
            return;
        pendingVictory = false;
        TriggerVictory();
    }

    public static void End()
    {
        running = false;
        timedOut = false;
        frozenForGuide = false;
        lastMusicTier = -1;
        if (TimerManager.Instance != null)
            TimerManager.Instance.SetClassicTimerTextVisible(true);
        Chapter3TimerBar.Hide();
    }

    /// <summary>由 Runner 每帧调用。</summary>
    public static void Tick(float dt)
    {
        if (!Active || timedOut) return;
        if (frozenForGuide) return;
        if (SkillUseOverlayUi.IsOpen) return;
        if (StatusContant.FLAG == 2 || StatusContant.UPDATEFLAG == 2) return;

        float before = timeLeft;
        timeLeft -= dt;
        RefreshHalfwayFallSpeed(before);
        SyncCountdownMusic();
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

    /// <summary>引导蒙层期间暂停倒计时。</summary>
    public static void SetFrozenForGuide(bool frozen)
    {
        frozenForGuide = frozen;
    }

    static void RefreshHalfwayFallSpeed(float timeLeftBeforeTick)
    {
        if (StatusContant.levelIndex != ChapterUtil.Chapter3ThirdLevelId)
            return;
        if (timeLimit <= 0.01f)
            return;
        float half = timeLimit * 0.5f;
        if (timeLeftBeforeTick > half && timeLeft <= half)
            GameUtils.ApplyLevelDownSpeed(0f, PlayerController.Instance);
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
        if (p != null && p.targetScore > 0)
            return 0;
        if (StatusContant.levelIndex == ChapterUtil.Chapter3FirstLevelId)
            return DefaultClearTarget;
        return p != null ? p.clearTarget : DefaultClearTarget;
    }

    static float GetConfiguredTimeLimit()
    {
        var p = StatusContant.levelConfig?.difficultyObject?.paramsData;
        if (p != null && p.timeLimitSeconds > 0.01f)
            return p.timeLimitSeconds;
        if (ChapterUtil.IsChapter3)
            return DefaultTimeLimitSeconds;
        return p != null ? p.timeLimitSeconds : DefaultTimeLimitSeconds;
    }

    /// <summary>选关预览：读该关 JSON 限时，缺省 200 秒。</summary>
    public static float PeekTimeLimitForLevel(int levelId)
    {
        DifficultyParams p = PeekParams(levelId);
        if (p != null && p.timeLimitSeconds > 0.01f)
            return p.timeLimitSeconds;
        return DefaultTimeLimitSeconds;
    }

    static DifficultyParams PeekParams(int levelId)
    {
        if (LevelConfigLoader.Instance == null || !LevelConfigLoader.Instance.HasLevel(levelId))
            return null;
        return LevelConfigLoader.Instance.GetLevel(levelId)?.difficultyObject?.paramsData;
    }

    /// <summary>倒计时剩余 → 四分轨音阶档 4/3/2/1（满时最厚，时间越少层越少）。</summary>
    public static int MusicTierFromTime()
    {
        if (!running || !UsesTimer || timeLimit <= 0.01f)
            return 4;
        float remain = Mathf.Clamp01(timeLeft / timeLimit);
        if (remain >= 0.75f) return 4;
        if (remain >= 0.5f) return 3;
        if (remain >= 0.25f) return 2;
        if (remain > 0f) return 1;
        return 0;
    }

    /// <summary>音轨刚加载完 / PowerUI.reset 后强制按倒计时再套一档。</summary>
    public static void ForceResyncMusic()
    {
        lastMusicTier = -1;
        SyncCountdownMusic();
    }

    static void SyncCountdownMusic()
    {
        // 倒计时音阶只跟 house 四分轨走；曲线关不抢档
        if (!Active || !UsesTimer)
            return;
        if (!LevelAtmosphereGate.UsesLevel5PhotoAtmosphere)
            return;
        int tier = MusicTierFromTime();
        int current = FourStemMusicController.Instance != null
            ? FourStemMusicController.Instance.musicLevel
            : lastMusicTier;
        if (tier == lastMusicTier && tier == current)
            return;
        lastMusicTier = tier;
        AtmosphereProxy.SetMusicLevel(tier);
        PowerUI.Instance?.SyncAtmosphereLevel(tier);
        if (SceneLightManager1.Instance != null)
            SceneLightManager1.Instance.ForceBright();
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
