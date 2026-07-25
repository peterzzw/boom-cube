// SPDX-License-Identifier: MIT
// Copyright (c) 2026 boom-cube contributors
using UnityEngine;

/// <summary>
/// 关卡气氛隔离。
/// 第二章第 1 关暂与第一章第 2 关相同：雾林套件 / 同场景，不启用独立章气氛。
/// </summary>
public static class LevelAtmosphereGate
{
    /// <summary>当前关是否启用雾林视频 / 迷雾配乐 / 水滴 / 藏 house4。</summary>
    public static bool UsesDawnFogAtmosphere
    {
        get
        {
            // 与第一章第 2 关同款
            if (ChapterUtil.PlaysLikeChapter1Level2)
                return true;
            if (!ChapterUtil.IsChapter1)
                return false;
            return StatusContant.levelIndex > 1;
        }
    }

    public static bool UsesClassicHouse4 => StatusContant.levelIndex == 1;

    public static bool UsesBlackVoidBackdrop => StatusContant.levelIndex == 1;

    /// <summary>进关 / 切关时同步整套气氛开关。</summary>
    public static void ApplyForCurrentLevel()
    {
        bool fog = UsesDawnFogAtmosphere;
        bool black = UsesBlackVoidBackdrop;
        Debug.Log($"[LevelAtmosphereGate] chapter={ChapterUtil.GetChapter()} level={StatusContant.levelIndex} dawnFog={fog} blackVoid={black}");

        HideHouse4Visuals.SetHidden(fog);
        CyberGameplayRestyle.SetEnabled(fog);

        if (black)
            Level1BlackBackdrop.Apply();
        else
            Level1BlackBackdrop.Clear();

        ClearFogScatterVideo.SetPackageActive(fog);
        ScreenWaterRippleFx.SetAutoEnabled(fog);

        MistyForestAmbientBgm.MuteOriginalBgm = fog;
        if (!fog)
            MistyForestAmbientBgm.NotifyGameplayEnded();
    }
}
