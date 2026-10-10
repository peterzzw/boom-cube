// SPDX-License-Identifier: MIT
using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// 第 5 关：空场。空地超过 50% 全出躺地型；空地 ≤50% 用第 4 关类型比例（竖板 0.3 / 侧墙 0.7）。
/// </summary>
public static class Level4Spawn
{
    const int AxisFlat = 1;
    const int BoardMin = -4;
    const int BoardMax = 5;
    const int BoardCells = (BoardMax - BoardMin + 1) * (BoardMax - BoardMin + 1);
    static readonly float[] Level4Weights = { 0f, 0.3f, 0.7f };

    public static void Reset()
    {
    }

    public static bool TryGetSpawn(out int forcedAxis, out float[] weights)
    {
        forcedAxis = 0;
        weights = null;
        if (EndlessMode.Active || StatusContant.levelIndex != ChapterUtil.TeachFlatLevelId)
            return false;

        if (EmptyRatio() > 0.5f)
        {
            forcedAxis = AxisFlat;
            return true;
        }

        weights = Level4Weights;
        return true;
    }

    static float EmptyRatio()
    {
        return 1f - OccupiedColumns() / (float)BoardCells;
    }

    static int OccupiedColumns()
    {
        PlayerController pc = PlayerController.Instance;
        if (pc == null || pc.blocks == null)
            return 0;
        var cols = new HashSet<(int x, int z)>();
        for (int i = 0; i < pc.blocks.Count; i++)
        {
            GameObject b = pc.blocks[i];
            if (b == null) continue;
            if (pc.clones != null && pc.clones.Contains(b)) continue;
            if (pc.clonesFront != null && pc.clonesFront.Contains(b)) continue;
            Vector3 p = b.transform.position;
            int x = Mathf.RoundToInt(p.x);
            int z = Mathf.RoundToInt(p.z);
            if (x < BoardMin || x > BoardMax || z < BoardMin || z > BoardMax)
                continue;
            cols.Add((x, z));
        }
        return cols.Count;
    }
}
