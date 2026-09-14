// SPDX-License-Identifier: MIT
// Copyright (c) 2026 boom-cube contributors
using UnityEngine;

/// <summary>
/// 按章节解析环境场景索引。
/// 第一章用 LevelConfig.scene；选关第四章 scenes[0] + Quad3；选关第三章 scenes[1] house 静图面板。
/// </summary>
public static class ChapterSceneRouter
{
    /// <summary>四周墙壁 + 前面面板静图：SceneSwitcher.scenes[1] → house。</summary>
    public const int PhotoCycleSceneIndex = 1;

    public static int ResolveSceneIndex(int levelIndex, int configScene)
    {
        if (LevelAtmosphereGate.UsesLevel5PhotoAtmosphereForLevel(levelIndex))
            return PhotoCycleSceneIndex;
        if (ChapterUtil.UsesChapter3SceneForLevel(levelIndex))
            return 0;
        return configScene;
    }

    public static void SwitchForCurrentLevel(int configScene)
    {
        if (SceneSwitcher.Instance == null)
            return;
        int idx = ResolveSceneIndex(StatusContant.levelIndex, configScene);
        SceneSwitcher.Instance.SwitchScene(idx);
    }
}
