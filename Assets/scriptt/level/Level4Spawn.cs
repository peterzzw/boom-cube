// SPDX-License-Identifier: MIT
using UnityEngine;

/// <summary>
/// 第 4 关：空场；前 10 块平躺，之后竖板/侧墙各连出 3–5 个循环。
/// </summary>
public static class Level4Spawn
{
    const int FlatCount = 10;
    const int AxisFlat = 1;
    const int AxisPlate = 2;
    const int AxisWall = 3;

    static int spawned;
    static int streakAxis;
    static int streakLeft;

    public static void Reset()
    {
        spawned = 0;
        streakAxis = 0;
        streakLeft = 0;
    }

    public static bool TryGetSpawn(out int forcedAxis, out float[] weights)
    {
        forcedAxis = 0;
        weights = null;
        if (EndlessMode.Active || StatusContant.levelIndex != ChapterUtil.TeachFlatLevelId)
            return false;

        spawned++;
        if (spawned <= FlatCount)
        {
            forcedAxis = AxisFlat;
            return true;
        }

        if (streakLeft <= 0)
        {
            streakAxis = streakAxis == AxisPlate ? AxisWall : AxisPlate;
            streakLeft = Random.Range(3, 6);
        }
        forcedAxis = streakAxis;
        streakLeft--;
        return true;
    }
}
