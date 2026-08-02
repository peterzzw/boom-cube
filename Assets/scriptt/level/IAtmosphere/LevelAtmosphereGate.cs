// SPDX-License-Identifier: MIT
// Copyright (c) 2026 boom-cube contributors
using UnityEngine;

/// <summary>
/// 关卡气氛隔离。
/// 第一章：第 1 关黑底 / 第 2 关起雾林。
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

    /// <summary>进关 / 切关时同步整套气氛开关。</summary>
    public static void ApplyForCurrentLevel()
    {
        bool fog = UsesDawnFogAtmosphere;
        bool grove = UsesEnergyGroveAtmosphere;
        bool black = UsesBlackVoidBackdrop;
        bool hideEnv = fog || grove || ChapterUtil.IsChapter2;
        Debug.Log($"[LevelAtmosphereGate] chapter={ChapterUtil.GetChapter()} level={StatusContant.levelIndex} dawnFog={fog} grove={grove} blackVoid={black} hideEnv={hideEnv}");

        // 雾林藏 house4；第二章藏 house4 / house_ch2，只要纯黑底
        HideHouse4Visuals.SetHidden(hideEnv);

        if (fog)
            CyberGameplayRestyle.SetEnabled(true);
        else
            CyberGameplayRestyle.ForceClassicLook();

        if (black)
            Level1BlackBackdrop.Apply();
        else
            Level1BlackBackdrop.Clear();

        ClearFogScatterVideo.SetPackageActive(fog);
        if (!fog)
            ClearFogScatterVideo.ApplySolidBlackBackdrop();

        // 玩法色：第 1 关银白，其它关不在这里强改（由各自逻辑刷）
        GameUtils.ApplyPlayColorForCurrentLevel();

        // 通关结冰静帧在进关时清掉
        VictoryScreenFx.Hide();
        // 通关曾 StopAll，进关时恢复允许再生成
        AtmosphereOverlayFx.ResumeForGameplay();
        ScreenWaterRippleFx.ResumeForGameplay();
        ScreenWaterRippleFx.SetAutoEnabled(fog);

        MistyForestAmbientBgm.MuteOriginalBgm = fog;
        if (!fog)
        {
            MistyForestAmbientBgm.NotifyGameplayEnded();
            // L2 雾林曾把主 BGM 压到 0，回第 1 关要拉回
            try { AtmosphereProxy.RestoreMasterVolume(0.35f); } catch { /* ignore */ }
        }

        EnergyGroveAtmosphere.SetActive(grove);

        // 第二章：方块落地时随机转 Directional Light (3) + 亮度
        AtmosphereLightCycle.CycleEnabled = ChapterUtil.IsChapter2;
        if (ChapterUtil.IsChapter2)
            AtmosphereLightCycle.EnsureReadyForChapter2();
    }
}
