// SPDX-License-Identifier: MIT
// Copyright (c) 2026 boom-cube contributors
using UnityEngine;

/// <summary>
/// 按章节解析环境场景索引。
/// 第一章用 LevelConfig.scene；第二/三章先共用 scenes[0]（house4 视觉会被藏掉，只留 Quad3）。
/// </summary>
public static class ChapterSceneRouter
{
    /// <summary>原第 5 关 / 现第 11 关环境根：SceneSwitcher.scenes[1] → house。</summary>
    public const int PhotoCycleSceneIndex = 1;

    public static int ResolveSceneIndex(int levelIndex, int configScene)
    {
        if (ChapterUtil.UsesChapter3SceneForLevel(levelIndex))
            return 0;
        // 静图轮换关：强制与原第 5 关同一套 house 节点
        if (ChapterUtil.PlaysLikeChapter2FirstLevel(levelIndex))
            return PhotoCycleSceneIndex;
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
