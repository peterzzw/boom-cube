// SPDX-License-Identifier: MIT
using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// 所有关：同一排或同一列连续挨着 ≥5 个才变色。
/// 进关随机亮紫 / 亮绿 / 亮红 / 亮蓝，本局固定；5–10 个在当前色与该亮色之间走 5 档，越长越亮并带辉光。
/// </summary>
public static class Level9LinePressure
{
    const int MinCount = 5;
    const int MaxCount = 10;
    const int GradeCount = 5;
    const float BrightGlow = 2.15f;

    static readonly Color[] Palette =
    {
        new Color(1.12f, 0.28f, 1.38f, 1f),
        new Color(0.28f, 1.38f, 0.42f, 1f),
        new Color(1.2f, 0.12f, 0.08f, 1f),
        new Color(0.2f, 0.55f, 1.42f, 1f)
    };

    static Color sessionBright = Palette[2];
    static int lastIndex = -1;
    static bool picked;
    static bool refreshing;

    public static void Begin()
    {
        int i = Random.Range(0, Palette.Length);
        if (Palette.Length > 1 && i == lastIndex)
            i = (i + 1 + Random.Range(0, Palette.Length - 1)) % Palette.Length;
        lastIndex = i;
        sessionBright = Palette[i];
        picked = true;
    }

    public static void Clear()
    {
        picked = false;
    }

    public static void Refresh(PlayerController pc)
    {
        if (refreshing || pc == null || pc.blocks == null)
            return;
        if (!picked)
            Begin();

        refreshing = true;
        try
        {
            RefreshBody(pc);
        }
        finally
        {
            refreshing = false;
        }
    }

    static void RefreshBody(PlayerController pc)
    {
        var xy = new Dictionary<(int x, int y), HashSet<int>>();
        var zy = new Dictionary<(int z, int y), HashSet<int>>();
        var settled = new List<GameObject>(pc.blocks.Count);

        for (int i = 0; i < pc.blocks.Count; i++)
        {
            GameObject b = pc.blocks[i];
            if (b == null)
                continue;
            if (pc.clones != null && pc.clones.Contains(b))
                continue;
            if (pc.PreviewBlocks != null && pc.PreviewBlocks.Contains(b))
                continue;

            Vector3 p = b.transform.position;
            int x = Mathf.RoundToInt(p.x);
            int y = Mathf.RoundToInt(p.y);
            int z = Mathf.RoundToInt(p.z);
            if (Level8PushWall.Active && !Level8PushWall.IsInsideClearField(x, z))
            {
                settled.Add(b);
                continue;
            }

            var kxy = (x, y);
            if (!xy.TryGetValue(kxy, out HashSet<int> zs))
            {
                zs = new HashSet<int>();
                xy[kxy] = zs;
            }
            zs.Add(z);

            var kzy = (z, y);
            if (!zy.TryGetValue(kzy, out HashSet<int> xs))
            {
                xs = new HashSet<int>();
                zy[kzy] = xs;
            }
            xs.Add(x);
            settled.Add(b);
        }

        var xyRun = new Dictionary<(int x, int y), Dictionary<int, int>>(xy.Count);
        foreach (var kv in xy)
            xyRun[kv.Key] = RunLengths(kv.Value);

        var zyRun = new Dictionary<(int z, int y), Dictionary<int, int>>(zy.Count);
        foreach (var kv in zy)
            zyRun[kv.Key] = RunLengths(kv.Value);

        Color rest = GameUtils.GetActivePlayColor();
        float restEmis = (GameUtils.ForceGrayBlocks || ChapterUtil.UsesChapter2BlockColors)
            ? GameUtils.ThemeEmissionScale
            : 0f;

        for (int i = 0; i < settled.Count; i++)
        {
            GameObject b = settled[i];
            if (b == null)
                continue;
            Vector3 p = b.transform.position;
            int x = Mathf.RoundToInt(p.x);
            int y = Mathf.RoundToInt(p.y);
            int z = Mathf.RoundToInt(p.z);

            int n = 0;
            if (xyRun.TryGetValue((x, y), out Dictionary<int, int> zRuns)
                && zRuns.TryGetValue(z, out int nz) && nz > n)
                n = nz;
            if (zyRun.TryGetValue((z, y), out Dictionary<int, int> xRuns)
                && xRuns.TryGetValue(x, out int nx) && nx > n)
                n = nx;

            GameUtils.KillBlockColorTweens(b.transform);
            Color c;
            float glow;
            if (n >= MinCount && Level8PushWall.IsInsideClearField(x, z))
            {
                int grade = Mathf.Clamp(n, MinCount, MaxCount) - MinCount;
                float t = (grade + 1) / (float)GradeCount;
                if (t > 1f) t = 1f;
                c = Color.Lerp(rest, sessionBright, t);
                glow = Mathf.Lerp(restEmis, BrightGlow, t * t);
            }
            else
            {
                c = rest;
                glow = restEmis;
            }
            GameUtils.HeightLayerTint(ref c, ref glow, y);
            GameUtils.ForceSetBlockVisualColor(b.transform, c, glow);
            if (GameUtils.ShouldHighStackRedBlink(y) && Level8PushWall.IsInsideClearField(x, z))
                GameUtils.ApplyHighStackRedBlink(b, c, glow);
        }
    }

    static Dictionary<int, int> RunLengths(HashSet<int> occupied)
    {
        var map = new Dictionary<int, int>(occupied.Count);
        if (occupied.Count == 0)
            return map;
        var sorted = new List<int>(occupied);
        sorted.Sort();
        int i = 0;
        while (i < sorted.Count)
        {
            int start = i;
            while (i + 1 < sorted.Count && sorted[i + 1] == sorted[i] + 1)
                i++;
            int len = i - start + 1;
            for (int k = start; k <= i; k++)
                map[sorted[k]] = len;
            i++;
        }
        return map;
    }
}
