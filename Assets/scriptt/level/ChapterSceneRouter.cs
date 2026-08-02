// SPDX-License-Identifier: MIT

// Copyright (c) 2026 boom-cube contributors

using UnityEngine;



/// <summary>

/// 按章节解析环境场景索引。

/// 第一章用 LevelConfig.scene（house4）；第二章不切 house_ch2，气氛走纯黑底并藏环境。

/// </summary>

public static class ChapterSceneRouter

{

    public static int ResolveSceneIndex(int levelIndex, int configScene)

    {

        // 第二章不再克隆/切换 house_ch2，沿用配置索引（随后由 LevelAtmosphereGate 藏掉外观）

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


