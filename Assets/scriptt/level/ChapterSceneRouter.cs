// SPDX-License-Identifier: MIT
// Copyright (c) 2026 boom-cube contributors
using UnityEngine;

/// <summary>
/// 按章节解析环境场景索引。
/// 暂：第二章第 1 关与第一章第 2 关相同，沿用 LevelConfig.scene（house4），不切 house_ch2。
/// </summary>
public static class ChapterSceneRouter
{
    public static int ResolveSceneIndex(int levelIndex, int configScene)
    {
        // 第二章独立场景暂未启用；与第一章第 2 关一样走 config.scene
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
