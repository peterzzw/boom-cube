// SPDX-License-Identifier: MIT
// Copyright (c) 2026 boom-cube contributors
using UnityEngine;

/// <summary>
/// 关卡气氛隔离。
/// 第一章：第 1 关黑底 / 第 2 关雾林视频 / 第 3 关背景 Quad 雨滴玻璃。
/// 第二章：去掉环境场景，纯黑背景（不启用能量林地）。
/// </summary>
public static class LevelAtmosphereGate
{
    /// <summary>当前关是否启用雾林视频 / 迷雾配乐 / 水滴 / 藏 house4。</summary>
    public static bool UsesDawnFogAtmosphere
    {
        get
        {
            // 第二章纯黑底，不套雾林
            if (ChapterUtil.IsChapter2)
                return false;
            if (ChapterUtil.UsesEnergyGroveAtmosphere)
                return false;
            // 第 3 关用 Quad 雨滴玻璃，不用雾林视频
            if (UsesRainGlassAtmosphere)
                return false;
            if (ChapterUtil.PlaysLikeChapter1Level2)
                return true;
            if (!ChapterUtil.IsChapter1)
                return false;
            return StatusContant.levelIndex > 1;
        }
    }

    public static bool UsesEnergyGroveAtmosphere => ChapterUtil.UsesEnergyGroveAtmosphere;

    public static bool UsesClassicHouse4 => StatusContant.levelIndex == 1;

    public static bool UsesBlackVoidBackdrop => ChapterUtil.UsesBlackVoidBackdrop;

    /// <summary>第一章第 3 关：背景 Quad 用雨滴玻璃材质。不影响第 1 / 2 关。</summary>
    public static bool UsesRainGlassAtmosphere =>
        ChapterUtil.IsChapter1 && StatusContant.levelIndex == 3;

    /// <summary>进关 / 切关时同步整套气氛开关。</summary>
    public static void ApplyForCurrentLevel()
    {
        bool fog = UsesDawnFogAtmosphere;
        bool grove = UsesEnergyGroveAtmosphere;
        bool black = UsesBlackVoidBackdrop;
        bool rainGlass = UsesRainGlassAtmosphere;
        // 第 3 关也藏环境，只要雨夜感 + Quad 雨滴
        bool hideEnv = fog || grove || rainGlass || ChapterUtil.IsChapter2;
        Debug.Log($"[LevelAtmosphereGate] chapter={ChapterUtil.GetChapter()} level={StatusContant.levelIndex} dawnFog={fog} grove={grove} blackVoid={black} rainGlass={rainGlass} hideEnv={hideEnv}");

        // 雾林藏 house4；第二章藏 house4 / house_ch2，只要纯黑底
        HideHouse4Visuals.SetHidden(hideEnv);

        if (fog)
            CyberGameplayRestyle.SetEnabled(true);
        else
            CyberGameplayRestyle.ForceClassicLook();

        if (black && !rainGlass)
            Level1BlackBackdrop.Apply();
        else
            Level1BlackBackdrop.Clear();

        ClearFogScatterVideo.SetPackageActive(fog);
        if (!fog && !rainGlass)
            ClearFogScatterVideo.ApplySolidBlackBackdrop();

        // 玩法色：第 1 关银白，其它关不在这里强改（由各自逻辑刷）
        GameUtils.ApplyPlayColorForCurrentLevel();

        // 通关结冰静帧在进关时清掉
        VictoryScreenFx.Hide();
        // 通关曾 StopAll，进关时恢复允许再生成
        AtmosphereOverlayFx.ResumeForGameplay();
        ScreenWaterRippleFx.ResumeForGameplay();
        ScreenWaterRippleFx.SetAutoEnabled(fog);

        // 全屏雨滴后处理关闭
        ScreenRainGlassFx.SetEnabled(false);

        MistyForestAmbientBgm.MuteOriginalBgm = fog;
        if (!fog)
        {
            MistyForestAmbientBgm.NotifyGameplayEnded();
            try { AtmosphereProxy.RestoreMasterVolume(0.35f); } catch { /* ignore */ }
        }

        EnergyGroveAtmosphere.SetActive(grove);

        if (ChapterUtil.IsChapter2)
        {
            AtmosphereLightCycle.CycleEnabled = true;
            AtmosphereLightCycle.EnsureReadyForChapter2();
        }
        else
        {
            AtmosphereLightCycle.CycleEnabled = false;
            AtmosphereLightCycle.RestoreChapter1Light();
        }

        // 最后再绑第 3 关 Quad，避免被黑底/视频逻辑盖掉
        if (rainGlass)
            QuadRainGlassBackdrop.Apply();
        else
            QuadRainGlassBackdrop.Clear();
    }
}
