// SPDX-License-Identifier: MIT
// Copyright (c) 2026 boom-cube contributors
using UnityEngine;

/// <summary>
/// 关卡气氛隔离。
/// 第一章：第 1 关黑底 / 第 2 关雾林视频 / 第 3 关雨滴玻璃。
/// 第二章第 1 关（11）：静图轮换 + 原第 5 关环境根 house（scenes[1]），藏 house4。
/// 第二章其它关：纯黑背景并藏环境。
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
            // 第三/二章不走第一章雾林（即便玩法复用第 2 关）
            if (ChapterUtil.IsChapter3 || ChapterUtil.IsChapter2)
                return false;
            if (ChapterUtil.UsesEnergyGroveAtmosphere)
                return false;
            if (UsesRainGlassAtmosphere || UsesLevel5PhotoAtmosphere)
                return false;
            if (ChapterUtil.PlaysLikeChapter1Level2)
                return true;
            if (!ChapterUtil.IsChapter1)
                return false;
            return StatusContant.levelIndex > 1;
        }
    }

    public static bool UsesEnergyGroveAtmosphere =>
        !EndlessMode.Active && ChapterUtil.UsesEnergyGroveAtmosphere;

    public static bool UsesClassicHouse4 =>
        !EndlessMode.Active && StatusContant.levelIndex == 1;

    public static bool UsesBlackVoidBackdrop =>
        !EndlessMode.Active && ChapterUtil.UsesBlackVoidBackdrop;

    /// <summary>第一章第 3 关：背景 Quad 雨滴玻璃。</summary>
    public static bool UsesRainGlassAtmosphere =>
        !EndlessMode.Active && ChapterUtil.IsChapter1 && StatusContant.levelIndex == 3;

    /// <summary>第二章第 1 关（11）：背景静图轮换（原第 5 关效果）。</summary>
    public static bool UsesLevel5PhotoAtmosphere =>
        !EndlessMode.Active && StatusContant.levelIndex == ChapterUtil.Chapter2FirstLevelId;

    /// <summary>进关 / 切关时同步整套气氛开关。</summary>
    public static void ApplyForCurrentLevel()
    {
        if (EndlessMode.Active)
        {
            Debug.Log($"[LevelAtmosphereGate] EndlessMode skin={EndlessMode.SkinIndex}");
            VictoryScreenFx.Hide();
            AtmosphereOverlayFx.ResumeForGameplay();
            ScreenWaterRippleFx.ResumeForGameplay();
            EndlessMode.ApplyCurrentSkin(reloadMusic: true);
            GameUtils.ApplyPlayColorForCurrentLevel();
            return;
        }

        bool fog = UsesDawnFogAtmosphere;
        bool grove = UsesEnergyGroveAtmosphere;
        bool black = UsesBlackVoidBackdrop;
        bool rainGlass = UsesRainGlassAtmosphere;
        bool photoCycle = UsesLevel5PhotoAtmosphere;

        // 与原第 5 关一致：静图关藏 house4，但 SceneSwitcher 切到 house（scenes[1]）保持显示。
        // 第二/三章：藏第一章 house4 环境。
        bool hideEnv = fog || grove || rainGlass || photoCycle
            || (ChapterUtil.IsChapter2 && !photoCycle)
            || ChapterUtil.IsChapter3;

        Debug.Log($"[LevelAtmosphereGate] chapter={ChapterUtil.GetChapter()} level={StatusContant.levelIndex} dawnFog={fog} grove={grove} blackVoid={black} rainGlass={rainGlass} photoCycle={photoCycle} hideEnv={hideEnv}");

        // 始终切到本关环境根（不能只靠 3-2-1 预热；第一章跳过倒计时 UI 时也必须切）
        if (StatusContant.levelConfig != null)
            ChapterSceneRouter.SwitchForCurrentLevel(StatusContant.levelConfig.scene);
        else if (photoCycle)
            ChapterSceneRouter.SwitchForCurrentLevel(ChapterSceneRouter.PhotoCycleSceneIndex);

        HideHouse4Visuals.SetHidden(hideEnv);

        // 藏完 house4 后，确保当前激活的环境根（house）网格是开的，并接管音乐/灯光互动
        if (photoCycle)
        {
            HideHouse4Visuals.EnsureActiveSceneRenderersEnabled();
            PhotoCycleHouseSync.Activate();
        }

        if (fog)
            CyberGameplayRestyle.SetEnabled(true);
        else
            CyberGameplayRestyle.ForceClassicLook();

        if (black && !rainGlass && !photoCycle)
            Level1BlackBackdrop.Apply();
        else
            Level1BlackBackdrop.Clear();

        ClearFogScatterVideo.SetPackageActive(fog);
        // 第三章用 Quad3，不要把第一章视频板刷成黑底盖住
        if (!fog && !rainGlass && !photoCycle && !ChapterUtil.IsChapter3)
            ClearFogScatterVideo.ApplySolidBlackBackdrop();

        GameUtils.ApplyPlayColorForCurrentLevel();

        VictoryScreenFx.Hide();
        AtmosphereOverlayFx.ResumeForGameplay();
        ScreenWaterRippleFx.ResumeForGameplay();
        bool waterRippleAuto = fog
            || (ChapterUtil.IsChapter1 && StatusContant.levelIndex == 3);
        ScreenWaterRippleFx.SetAutoEnabled(waterRippleAuto);

        ScreenRainGlassFx.SetEnabled(false);

        MistyForestAmbientBgm.MuteOriginalBgm = fog;
        if (!fog)
        {
            MistyForestAmbientBgm.NotifyGameplayEnded();
            try { AtmosphereProxy.RestoreMasterVolume(0.35f); } catch { /* ignore */ }
        }

        EnergyGroveAtmosphere.SetActive(grove);

        if (ChapterUtil.IsChapter2 && !photoCycle)
        {
            AtmosphereLightCycle.CycleEnabled = true;
            AtmosphereLightCycle.EnsureReadyForChapter2();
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

        if (photoCycle)
        {
            Level5PhotoBackdrop.Apply();
            // Apply 末尾再加载一次，保证注册的是 house 上的 FourStem
            PhotoCycleHouseSync.LoadTracksIfReady();
        }
        else
            Level5PhotoBackdrop.Clear();

        // 第三章：相机下 Quad3 曲线画布 + 关掉第二章压力倒计时
        if (ChapterUtil.IsChapter3)
        {
            HousePanelClearPressure.StopAndRestore();
            Chapter3CurveBackdrop.Apply();
        }
        else
            Chapter3CurveBackdrop.Clear();
    }
}
