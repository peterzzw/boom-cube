// SPDX-License-Identifier: MIT
using DG.Tweening;
using UnityEngine;

/// <summary>
/// 引导 / 提示蒙层期间：暂停 BGM，并冻结背后玩法（含飞分），关掉后从暂停处继续。
/// </summary>
public static class HintOverlayAudio
{
    static int depth;
    static float savedTimeScale = 1f;

    public static bool IsHolding => depth > 0;

    public static void Pause()
    {
        depth++;
        if (depth != 1)
            return;
        ApplyPause();
    }

    public static void Resume()
    {
        if (depth <= 0)
            return;
        depth--;
        if (depth > 0)
            return;
        if (SkillUseOverlayUi.IsOpen || InGameKeyBindPopupUi.IsOpen)
            return;
        ApplyResume();
    }

    /// <summary>进关重置，避免上一关蒙层没关干净把 BGM 卡死。</summary>
    public static void Reset()
    {
        if (depth <= 0)
            return;
        depth = 0;
        if (SkillUseOverlayUi.IsOpen || InGameKeyBindPopupUi.IsOpen)
            return;
        ApplyResume();
    }

    /// <summary>回首页：清掉蒙层计数，不要把游戏 BGM / 分轨再 UnPause 出来。</summary>
    public static void ClearSilent()
    {
        depth = 0;
        Chapter3TimedClearMode.SetFrozenForGuide(false);
        HousePanelClearPressure.SetFrozenForGuide(false);
        ScoreNumberBurstFx.ResumeWorld();
        GoldCoinBurstFx.ResumeWorld();
        GoldRecycleCollectFx.ResumeWorld();
        CubeParticleBurstFx.ResumeWorld();
        LevelScorePanel.ResumeWorldFx();
        PlayGameplayTweens();
    }

    static readonly string[] GameplayTweenIds =
    {
        "ChainClear",
        "ChainClearPulse",
        "OmniClearFx",
        "RangeBlast",
        "RangeBlastPreview",
        "OmniClearPreview",
        "LineClearFx",
        "ClearColumnFall",
        "CamClearMove",
        "CamClearHold",
        "ClearStyleFlash",
        "ClearBurstBloom",
        "LandingFallback",
        "BoomFallback",
        "BlockMerge",
        "DoubleDropSettle",
    };

    static void PauseGameplayTweens()
    {
        for (int i = 0; i < GameplayTweenIds.Length; i++)
            DOTween.Pause(GameplayTweenIds[i]);
    }

    static void PlayGameplayTweens()
    {
        for (int i = 0; i < GameplayTweenIds.Length; i++)
            DOTween.Play(GameplayTweenIds[i]);
    }

    static void ApplyPause()
    {
        savedTimeScale = Time.timeScale > 0.01f ? Time.timeScale : 1f;
        Time.timeScale = 0f;
        ScoreNumberBurstFx.PauseWorld();
        GoldCoinBurstFx.PauseWorld();
        GoldRecycleCollectFx.PauseWorld();
        CubeParticleBurstFx.PauseWorld();
        LevelScorePanel.PauseWorldFx();
        PauseGameplayTweens();
        Chapter3TimedClearMode.SetFrozenForGuide(true);
        HousePanelClearPressure.SetFrozenForGuide(true);

        AudioListener.pause = true;
        try
        {
            if (MusicManager.Instance != null && MusicManager.Instance.musicMain != null)
                MusicManager.Instance.musicMain.PauseGame();
        }
        catch { /* ignore */ }
        PauseStems(FourStemMusicController.Instance != null ? FourStemMusicController.Instance.tracks : null);
        if (FourStemMusicController4.Instance != null)
            PauseStems(FourStemMusicController4.Instance.tracks);
    }

    static void ApplyResume()
    {
        Time.timeScale = savedTimeScale > 0.01f ? savedTimeScale : 1f;
        ScoreNumberBurstFx.ResumeWorld();
        GoldCoinBurstFx.ResumeWorld();
        GoldRecycleCollectFx.ResumeWorld();
        CubeParticleBurstFx.ResumeWorld();
        LevelScorePanel.ResumeWorldFx();
        PlayGameplayTweens();
        Chapter3TimedClearMode.SetFrozenForGuide(false);
        HousePanelClearPressure.SetFrozenForGuide(false);

        AudioListener.pause = false;
        try
        {
            if (MusicManager.Instance != null && MusicManager.Instance.musicMain != null)
                MusicManager.Instance.musicMain.ResumeGame();
        }
        catch { /* ignore */ }
        UnpauseStems(FourStemMusicController.Instance != null ? FourStemMusicController.Instance.tracks : null);
        if (FourStemMusicController4.Instance != null)
            UnpauseStems(FourStemMusicController4.Instance.tracks);

        ScoreNumberBurstFx.WaitUntilIdle(FlushHeldVictory);
    }

    static void FlushHeldVictory()
    {
        LevelClearPass.FlushPendingVictory();
        Chapter3TimedClearMode.FlushPendingVictory();
        Score2Manager.Instance?.FlushPendingVictory();
    }

    static void PauseStems(AudioSource[] tracks)
    {
        if (tracks == null) return;
        for (int i = 0; i < tracks.Length; i++)
        {
            if (tracks[i] != null && tracks[i].isPlaying)
                tracks[i].Pause();
        }
    }

    static void UnpauseStems(AudioSource[] tracks)
    {
        if (tracks == null) return;
        for (int i = 0; i < tracks.Length; i++)
        {
            if (tracks[i] != null)
                tracks[i].UnPause();
        }
    }
}
