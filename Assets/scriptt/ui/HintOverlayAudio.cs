// SPDX-License-Identifier: MIT
using UnityEngine;

/// <summary>
/// 引导 / 提示蒙层期间暂停背景音乐（四分轨、主 BGM），关掉后从暂停处继续。
/// </summary>
public static class HintOverlayAudio
{
    static int depth;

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
        if (SkillUseOverlayUi.IsOpen)
            return;
        ApplyResume();
    }

    /// <summary>进关重置，避免上一关蒙层没关干净把 BGM 卡死。</summary>
    public static void Reset()
    {
        if (depth <= 0)
            return;
        depth = 0;
        if (SkillUseOverlayUi.IsOpen)
            return;
        ApplyResume();
    }

    static void ApplyPause()
    {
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
