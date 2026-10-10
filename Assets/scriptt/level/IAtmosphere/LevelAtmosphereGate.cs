// SPDX-License-Identifier: MIT
// Copyright (c) 2026 boom-cube contributors
using System.Collections;
using UnityEngine;

/// <summary>
/// 关卡气氛隔离。
/// 第一章：第 1 关黑底 / 第 2、3 关雾林视频（同款场景）。
/// 选关第三章（21–40）：四周墙壁 house，前面面板消除后切静图；四分轨跟气氛走。
/// 选关第四章（41–60）：Quad3 曲线画布。第二章肉鸽小节同曲线场景。
/// </summary>
public static class LevelAtmosphereGate
{
    /// <summary>当前关是否启用雾林视频 / 迷雾配乐 / 水滴 / 藏 house4。</summary>
    public static bool UsesDawnFogAtmosphere
    {
        get
        {
            // 无限模式：仅雾林皮肤走雾林套件
            if (EndlessMode.Active)
                return EndlessMode.IsFogSkin;
            // 第三/二章（含肉鸽遇遇）不走第一章雾林
            if (ChapterUtil.UsesChapter3Scene)
                return false;
            if (ChapterUtil.UsesEnergyGroveAtmosphere)
                return false;
            if (UsesLevel5PhotoAtmosphere)
                return false;
            if (ChapterUtil.UsesWidePlatform)
                return false;
            if (ChapterUtil.PlaysLikeChapter1Level2)
                return true;
            if (!ChapterUtil.IsChapter1)
                return false;
            // 第 2、3 关共用雾林场景
            return StatusContant.levelIndex >= 2;
        }
    }

    public static bool UsesEnergyGroveAtmosphere =>
        !EndlessMode.Active && ChapterUtil.UsesEnergyGroveAtmosphere;

    public static bool UsesClassicHouse4 =>
        !EndlessMode.Active && ChapterUtil.UsesBlackVoidBackdrop;

    public static bool UsesBlackVoidBackdrop =>
        !EndlessMode.Active && ChapterUtil.UsesBlackVoidBackdrop;

    /// <summary>雨滴玻璃已停用：第 3 关场景与第 2 关一致走雾林。</summary>
    public static bool UsesRainGlassAtmosphere => false;

    /// <summary>选关第三章：四周墙壁 house + 前面面板静图，消除后切下一张。第二章肉鸽不用。</summary>
    public static bool UsesLevel5PhotoAtmosphere =>
        UsesLevel5PhotoAtmosphereForLevel(StatusContant.levelIndex);

    public static bool UsesLevel5PhotoAtmosphereForLevel(int levelIndex)
    {
        if (EndlessMode.Active)
            return false;
        if (RoguelikeMap.ActiveEncounter)
            return RoguelikeMap.IsPhotoCampaign;
        return ChapterUtil.GetChapter(levelIndex) == 2;
    }

    static bool appliedThisEntry;
    static bool audioStartedThisEntry;

    /// <summary>每次点进关时重置，避免倒计时再切一遍气氛。</summary>
    public static void BeginLevelEntry()
    {
        appliedThisEntry = false;
        audioStartedThisEntry = false;
        LevelStartCountdown.ResetWarm();
        HintOverlayAudio.Reset();
    }

    /// <summary>进关 / 切关时同步整套气氛开关。</summary>
    public static void ApplyForCurrentLevel()
    {
        ApplyCore();
    }

    /// <summary>分帧切气氛，避免和 3-2-1 数字挤在同一帧。</summary>
    public static IEnumerator CoApplyForCurrentLevel()
    {
        if (appliedThisEntry)
            yield break;
        if (EndlessMode.Active)
        {
            ApplyCore();
            yield break;
        }

        bool fog = UsesDawnFogAtmosphere;
        bool grove = UsesEnergyGroveAtmosphere;
        bool black = UsesBlackVoidBackdrop;
        bool rainGlass = UsesRainGlassAtmosphere;
        bool photoCycle = UsesLevel5PhotoAtmosphere;
        bool hideEnv = fog || grove || rainGlass || photoCycle || black
            || ChapterUtil.UsesChapter3Scene;

        Debug.Log($"[LevelAtmosphereGate] chapter={ChapterUtil.GetChapter()} level={StatusContant.levelIndex} dawnFog={fog} grove={grove} blackVoid={black} rainGlass={rainGlass} photoCycle={photoCycle} hideEnv={hideEnv}");

        ApplySceneSwitch(photoCycle);
        yield return null;

        HideHouse4Visuals.SetHidden(hideEnv);
        if (photoCycle)
        {
            HideHouse4Visuals.EnsureActiveSceneRenderersEnabled();
            PhotoCycleHouseSync.Activate();
        }
        yield return null;

        if (fog)
            CyberGameplayRestyle.SetEnabled(true);
        else if (!photoCycle)
            CyberGameplayRestyle.ForceClassicLook();
        yield return null;

        ApplyBackdropAndVideo(fog, black, rainGlass, photoCycle);
        yield return null;

        ApplyHudFx(fog, black);
        yield return null;

        ApplyGroveLightAndChapter3(grove, rainGlass, photoCycle);
        appliedThisEntry = true;
    }

    static void ApplyCore()
    {
        if (EndlessMode.Active)
        {
            Debug.Log($"[LevelAtmosphereGate] EndlessMode skin={EndlessMode.SkinIndex}");
            VictoryScreenFx.Hide();
            AtmosphereOverlayFx.ResumeForGameplay();
            ScreenWaterRippleFx.ResumeForGameplay();
            EndlessMode.ApplyCurrentSkin(reloadMusic: true);
            GameUtils.ApplyPlayColorForCurrentLevel();
            appliedThisEntry = true;
            return;
        }

        bool fog = UsesDawnFogAtmosphere;
        bool grove = UsesEnergyGroveAtmosphere;
        bool black = UsesBlackVoidBackdrop;
        bool rainGlass = UsesRainGlassAtmosphere;
        bool photoCycle = UsesLevel5PhotoAtmosphere;
        bool hideEnv = fog || grove || rainGlass || photoCycle || black
            || ChapterUtil.UsesChapter3Scene;

        Debug.Log($"[LevelAtmosphereGate] chapter={ChapterUtil.GetChapter()} level={StatusContant.levelIndex} dawnFog={fog} grove={grove} blackVoid={black} rainGlass={rainGlass} photoCycle={photoCycle} hideEnv={hideEnv}");

        ApplySceneSwitch(photoCycle);
        HideHouse4Visuals.SetHidden(hideEnv);
        if (photoCycle)
        {
            HideHouse4Visuals.EnsureActiveSceneRenderersEnabled();
            PhotoCycleHouseSync.Activate();
        }
        if (fog)
            CyberGameplayRestyle.SetEnabled(true);
        else if (!photoCycle)
            CyberGameplayRestyle.ForceClassicLook();
        ApplyBackdropAndVideo(fog, black, rainGlass, photoCycle);
        ApplyHudFx(fog, black);
        ApplyGroveLightAndChapter3(grove, rainGlass, photoCycle);
        appliedThisEntry = true;
    }

    public static void StartLevelAudioIfNeeded()
    {
        if (audioStartedThisEntry)
            return;
        audioStartedThisEntry = true;
        if (EndlessMode.Active || UsesBlackVoidBackdrop || ChapterUtil.SilencesAtmosphereBgm)
        {
            AtmosphereProxy.HardSilence();
            MistyForestAmbientBgm.NotifyGameplayEnded();
            return;
        }
        if (StatusContant.levelConfig != null && !UsesLevel5PhotoAtmosphere)
            AtmosphereProxy.LoadLevelTracks(StatusContant.levelConfig.music);
        if (UsesDawnFogAtmosphere)
            MistyForestAmbientBgm.NotifyGameplayStarted();
    }

    static void ApplySceneSwitch(bool photoCycle)
    {
        if (StatusContant.levelConfig != null)
            ChapterSceneRouter.SwitchForCurrentLevel(StatusContant.levelConfig.scene);
        else if (photoCycle)
            ChapterSceneRouter.SwitchForCurrentLevel(ChapterSceneRouter.PhotoCycleSceneIndex);
    }

    static void ApplyBackdropAndVideo(bool fog, bool black, bool rainGlass, bool photoCycle)
    {
        if (black && !rainGlass && !photoCycle)
            Level1BlackBackdrop.Apply();
        else
            Level1BlackBackdrop.Clear();

        ClearFogScatterVideo.SetPackageActive(fog);
        if (fog)
            ClearFogScatterVideo.ResetProgress();
        if (!fog && !rainGlass && !photoCycle && !ChapterUtil.UsesChapter3Scene)
            ClearFogScatterVideo.ApplySolidBlackBackdrop();

        GameUtils.ApplyPlayColorForCurrentLevel();
    }

    static void ApplyHudFx(bool fog, bool black = false)
    {
        VictoryScreenFx.Hide();
        AtmosphereOverlayFx.ResumeForGameplay();
        ScreenWaterRippleFx.ResumeForGameplay();
        ScreenWaterRippleFx.SetAutoEnabled(fog);
        ScreenRainGlassFx.SetEnabled(false);

        MistyForestAmbientBgm.MuteOriginalBgm = fog;
        if (black || ChapterUtil.SilencesAtmosphereBgm)
        {
            MistyForestAmbientBgm.NotifyGameplayEnded();
            AtmosphereProxy.HardSilence();
            return;
        }
        if (!fog)
        {
            MistyForestAmbientBgm.NotifyGameplayEnded();
            try
            {
                AtmosphereProxy.RestoreMasterVolume(
                    UsesLevel5PhotoAtmosphere ? 1f : 0.35f);
            }
            catch { /* ignore */ }
        }
    }

    static void ApplyGroveLightAndChapter3(bool grove, bool rainGlass, bool photoCycle)
    {
        EnergyGroveAtmosphere.SetActive(grove);

        if (ChapterUtil.IsChapter2 && !photoCycle && !ChapterUtil.UsesChapter3Scene)
        {
            AtmosphereLightCycle.CycleEnabled = true;
            AtmosphereLightCycle.EnsureReadyForChapter2();
        }
        else if (photoCycle)
        {
            AtmosphereLightCycle.EnsureBrightForHousePhoto();
        }
        else
        {
            AtmosphereLightCycle.CycleEnabled = false;
            AtmosphereLightCycle.RestoreChapter1Light();
        }

        if (rainGlass)
            QuadRainGlassBackdrop.Apply();
        else
            QuadRainGlassBackdrop.Clear();

        // 先关静图再开曲线，避免 Clear 把视频 Quad 盖在 Quad3 上
        if (photoCycle)
        {
            Chapter3CurveBackdrop.Clear();
            Level5PhotoBackdrop.Apply();
            PhotoCycleHouseSync.Activate();
            PhotoCycleHouseSync.LoadTracksIfReady();
        }
        else
        {
            Level5PhotoBackdrop.Clear();
            if (ChapterUtil.UsesChapter3Scene)
                Chapter3CurveBackdrop.Apply();
            else
                Chapter3CurveBackdrop.Clear();
        }
    }
}
