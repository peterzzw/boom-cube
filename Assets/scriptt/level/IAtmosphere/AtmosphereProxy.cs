using System;
using System.Collections.Generic;
using UnityEngine;
using System.Collections;
using DG.Tweening;
public static class AtmosphereProxy
{
    // 当前激活的气氛实例
    private static IAtmosphereController current;

    // 场景里气氛类注册自己
    public static void Register(IAtmosphereController instance)
    {
        current = instance;
    }

    public static bool IsLoadingTracks =>
        (FourStemMusicController.Instance != null && FourStemMusicController.Instance.IsLoadingTracks)
        || (FourStemMusicController4.Instance != null && FourStemMusicController4.Instance.IsLoadingTracks);

    /// <summary>等到分轨 Resources.LoadAsync / 赋 clip 结束，避免倒计时数字时卡一帧。</summary>
    public static IEnumerator CoWaitTracksIdle()
    {
        float t = 0f;
        while (IsLoadingTracks && t < 1.2f)
        {
            t += Time.unscaledDeltaTime;
            yield return null;
        }
        yield return null;
    }

    public static void LoadLevelTracks(int index)
    {
        // 无限模式全程无 BGM，避免加载后被消除升档拉响
        if (EndlessMode.Active || ChapterUtil.UsesBlackVoidBackdrop || ChapterUtil.SilencesAtmosphereBgm)
        {
            HardSilence();
            return;
        }
        if(current != null)
            current.LoadLevelTracks(index);
        else
            Debug.Log("没有注册任何气氛类");
    }
    public static void SetMusicLevel(int level)
    {
        if (EndlessMode.Active || ChapterUtil.UsesBlackVoidBackdrop || ChapterUtil.SilencesAtmosphereBgm)
            return;
        if (current != null)
            current.SetMusicLevel(level);
        else
            Debug.Log("没有注册任何气氛类");
    }
    public static void OnDrum()
    {
        if (current != null)
            current.OnDrum();
        else
            Debug.Log("没有注册任何气氛类");
    }
    public static void SetTracksPitch(float pitch)
    {
        if (current != null)
            current.SetTracksPitch(pitch);
        else
            Debug.Log("没有注册任何气氛类");
        
    }
    public static void VictoryFinish()
    {
        if (current != null)
            current.VictoryFinish();
        else
            Debug.Log("没有注册任何气氛类");
    }
    public static void SetTheme(Color color)
    {
        if (current != null)
            current.SetTheme(color);
        else
            Debug.Log("没有注册任何气氛类");
    }

    public static void FadeMasterVolume(float targetScale, float duration)
    {
        if (current != null)
            current.FadeMasterVolume(targetScale, duration);
    }

    public static void RestoreMasterVolume(float duration = 0.35f)
    {
        if (current != null)
            current.RestoreMasterVolume(duration);
    }

    public static void PauseAllStems()
    {
        PauseSources(FourStemMusicController.Instance != null ? FourStemMusicController.Instance.tracks : null);
        if (FourStemMusicController4.Instance != null)
            PauseSources(FourStemMusicController4.Instance.tracks);
        try
        {
            var stems = UnityEngine.Object.FindObjectsOfType<FourStemMusicController>(true);
            for (int i = 0; i < stems.Length; i++)
                PauseSources(stems[i] != null ? stems[i].tracks : null);
            var stems4 = UnityEngine.Object.FindObjectsOfType<FourStemMusicController4>(true);
            for (int i = 0; i < stems4.Length; i++)
                PauseSources(stems4[i] != null ? stems4[i].tracks : null);
        }
        catch { /* ignore */ }
    }

    public static void UnpauseAllStems()
    {
        UnpauseSources(FourStemMusicController.Instance != null ? FourStemMusicController.Instance.tracks : null);
        if (FourStemMusicController4.Instance != null)
            UnpauseSources(FourStemMusicController4.Instance.tracks);
        try
        {
            var stems = UnityEngine.Object.FindObjectsOfType<FourStemMusicController>(true);
            for (int i = 0; i < stems.Length; i++)
                UnpauseSources(stems[i] != null ? stems[i].tracks : null);
            var stems4 = UnityEngine.Object.FindObjectsOfType<FourStemMusicController4>(true);
            for (int i = 0; i < stems4.Length; i++)
                UnpauseSources(stems4[i] != null ? stems4[i].tracks : null);
        }
        catch { /* ignore */ }
    }

    static void PauseSources(AudioSource[] tracks)
    {
        if (tracks == null) return;
        for (int i = 0; i < tracks.Length; i++)
        {
            if (tracks[i] != null && tracks[i].isPlaying)
                tracks[i].Pause();
        }
    }

    static void UnpauseSources(AudioSource[] tracks)
    {
        if (tracks == null) return;
        for (int i = 0; i < tracks.Length; i++)
        {
            if (tracks[i] != null)
                tracks[i].UnPause();
        }
    }

    /// <summary>结算等场景：打断消除脉冲并硬静音当前气氛 BGM。</summary>
    public static void HardSilence()
    {
        DOTween.Kill(AtmosphereClearReact.TweenId);
        DOTween.Kill("AtmosphereMasterVolume");
        if (current != null)
            current.HardSilence();
    }

    /// <summary>
    /// 通关 / 失败结算：停掉当前气氛，以及场景里所有四分轨。
    /// 第二章 house 与 house4 可能同时有源，只静音 current 会漏。
    /// </summary>
    public static void HardSilenceAll()
    {
        HardSilence();
        try
        {
            var stems4 = UnityEngine.Object.FindObjectsOfType<FourStemMusicController4>(true);
            for (int i = 0; i < stems4.Length; i++)
                stems4[i]?.HardSilence();

            var stems = UnityEngine.Object.FindObjectsOfType<FourStemMusicController>(true);
            for (int i = 0; i < stems.Length; i++)
                stems[i]?.HardSilence();
        }
        catch { /* ignore */ }
    }

    /// <summary>单排 / 多排 / 连消步进 → BGM 反应。过关进度按消除排数（方块数/10）累加。</summary>
    public static void OnClearReact(int lineCount, int comboStep, int blockCount = -1)
    {
        // 无限模式不要第一章/分轨消除升档 BGM，只保留视觉特效
        if (!EndlessMode.Active && current != null
            && !ChapterUtil.UsesBlackVoidBackdrop && !ChapterUtil.SilencesAtmosphereBgm)
            current.OnClearReact(lineCount, comboStep);
        ClearBackgroundFx.React(lineCount, comboStep);

        // 第二章曲线 / 无限模式：每次消除追加一条曲线
        if (ChapterUtil.UsesChapter3Scene || EndlessMode.Active)
            Chapter3CurveBackdrop.OnClear(lineCount, comboStep);

        int rows = blockCount >= 0 ? blockCount / 10 : lineCount;
        if (rows < 0)
            rows = 0;

        // 第三章限时 / 第一二章：累计消除排数（无限模式不开）
        if (ChapterUtil.UsesChapter3TimedClear)
            Chapter3TimedClearMode.OnClearEvent(rows);
        else
            LevelClearPass.OnClearEvent(rows);

        // 第三章：每次消除切一张前面面板静图
        if (LevelAtmosphereGate.UsesLevel5PhotoAtmosphere)
            Level5PhotoBackdrop.AdvanceOnClear();

        // 雾林套件仅在对应关卡生效；第 1 关等经典关只用 house4 分轨反应
        if (!LevelAtmosphereGate.UsesDawnFogAtmosphere)
            return;

        // 已过 60% 关卡进度进入视频高潮循环：不升气氛，偶尔出彩色拖尾
        // 视频进度跟消除排数（LevelClearPass → ClearFogScatterVideo）
        if (ClearFogScatterVideo.IsPeakLooping)
        {
            float chance = comboStep >= 2 ? 0.38f : 0.22f;
            if (UnityEngine.Random.value < chance)
                AtmosphereOverlayFx.PlayColorfulBurst();
            return;
        }

        if (comboStep >= 2)
            MistyForestAmbientBgm.OnClearRise();
    }

    /// <summary>连消链结束 → BGM 收尾。</summary>
    public static void OnClearComboEnd(int totalCombo)
    {
        if (!EndlessMode.Active && current != null && !ChapterUtil.UsesBlackVoidBackdrop)
            current.OnClearComboEnd(totalCombo);
        ClearBackgroundFx.ComboEnd(totalCombo);
    }
    
}
