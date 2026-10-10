// SPDX-License-Identifier: MIT
using UnityEngine;

/// <summary>
/// 第二章升级卡图标：iconfont 白底透明 Sprite，用 Image.color 上色。
/// </summary>
public static class Chapter2UpgradeIcons
{
    const int N = 64;
    static Sprite[] kinds;
    static Sprite bang;
    static Sprite disc;

    static readonly string[] ResNames =
    {
        "UI/ch2_upgrade_warehouse",
        "UI/ch2_upgrade_recycle",
        "UI/ch2_upgrade_platform",
        "UI/ch2_upgrade_gold",
        "UI/ch2_upgrade_gold_rate"
    };

    public static Sprite ForKind(Chapter2RunUpgrades.Kind kind)
    {
        Ensure();
        int i = Mathf.Clamp((int)kind, 0, Chapter2RunUpgrades.KindCount - 1);
        return kinds[i];
    }

    public static Sprite Bang()
    {
        Ensure();
        return bang;
    }

    public static Sprite Disc()
    {
        Ensure();
        return disc;
    }

    static void Ensure()
    {
        if (kinds != null)
            return;
        kinds = new Sprite[Chapter2RunUpgrades.KindCount];
        for (int i = 0; i < ResNames.Length && i < kinds.Length; i++)
            kinds[i] = Resources.Load<Sprite>(ResNames[i]);
        int rate = (int)Chapter2RunUpgrades.Kind.GoldRate;
        if (rate < kinds.Length && kinds[rate] == null)
            kinds[rate] = BakeTimes();
        bang = Resources.Load<Sprite>("UI/ch2_upgrade_bang");
        disc = BakeDisc();
    }

    static Sprite BakeTimes()
    {
        var buf = new float[N * N];
        StrokeSeg(buf, 15f, 15f, 49f, 49f, 6.2f);
        StrokeSeg(buf, 49f, 15f, 15f, 49f, 6.2f);
        var tex = new Texture2D(N, N, TextureFormat.RGBA32, false)
        {
            filterMode = FilterMode.Bilinear,
            wrapMode = TextureWrapMode.Clamp
        };
        var px = new Color32[N * N];
        for (int i = 0; i < buf.Length; i++)
        {
            byte a = (byte)Mathf.Clamp(Mathf.RoundToInt(buf[i] * 255f), 0, 255);
            px[i] = new Color32(255, 255, 255, a);
        }
        tex.SetPixels32(px);
        tex.Apply(false, true);
        var sp = Sprite.Create(tex, new Rect(0f, 0f, N, N), new Vector2(0.5f, 0.5f), 100f);
        sp.name = "Chapter2UpgradeGoldRate";
        return sp;
    }

    static void StrokeSeg(float[] a, float x0, float y0, float x1, float y1, float half)
    {
        float dx = x1 - x0;
        float dy = y1 - y0;
        float len = Mathf.Sqrt(dx * dx + dy * dy);
        if (len < 0.001f)
            return;
        dx /= len;
        dy /= len;
        int minx = Mathf.Clamp(Mathf.FloorToInt(Mathf.Min(x0, x1) - half - 2f), 0, N - 1);
        int maxx = Mathf.Clamp(Mathf.CeilToInt(Mathf.Max(x0, x1) + half + 2f), 0, N - 1);
        int miny = Mathf.Clamp(Mathf.FloorToInt(Mathf.Min(y0, y1) - half - 2f), 0, N - 1);
        int maxy = Mathf.Clamp(Mathf.CeilToInt(Mathf.Max(y0, y1) + half + 2f), 0, N - 1);
        for (int y = miny; y <= maxy; y++)
        {
            for (int x = minx; x <= maxx; x++)
            {
                float px = x + 0.5f;
                float py = N - 1 - y + 0.5f;
                float t = Mathf.Clamp((px - x0) * dx + (py - y0) * dy, 0f, len);
                float qx = x0 + dx * t;
                float qy = y0 + dy * t;
                float d = Mathf.Sqrt((px - qx) * (px - qx) + (py - qy) * (py - qy));
                float cov = Mathf.Clamp01(half + 0.65f - d);
                int i = y * N + x;
                if (cov > a[i])
                    a[i] = cov;
            }
        }
    }

    static Sprite BakeDisc()
    {
        var buf = new float[N * N];
        FillCircle(buf, N, 32f, 32f, 30f);
        var tex = new Texture2D(N, N, TextureFormat.RGBA32, false)
        {
            filterMode = FilterMode.Bilinear,
            wrapMode = TextureWrapMode.Clamp
        };
        var px = new Color32[N * N];
        for (int i = 0; i < buf.Length; i++)
        {
            byte a = (byte)Mathf.Clamp(Mathf.RoundToInt(buf[i] * 255f), 0, 255);
            px[i] = new Color32(255, 255, 255, a);
        }
        tex.SetPixels32(px);
        tex.Apply(false, true);
        var sp = Sprite.Create(tex, new Rect(0f, 0f, N, N), new Vector2(0.5f, 0.5f), 100f);
        sp.name = "Chapter2UpgradeDisc";
        return sp;
    }

    static void FillCircle(float[] a, int n, float cx, float cy, float rad)
    {
        int minx = Mathf.Clamp(Mathf.FloorToInt(cx - rad - 2f), 0, n - 1);
        int maxx = Mathf.Clamp(Mathf.CeilToInt(cx + rad + 2f), 0, n - 1);
        int miny = Mathf.Clamp(Mathf.FloorToInt(cy - rad - 2f), 0, n - 1);
        int maxy = Mathf.Clamp(Mathf.CeilToInt(cy + rad + 2f), 0, n - 1);
        for (int y = miny; y <= maxy; y++)
        {
            for (int x = minx; x <= maxx; x++)
            {
                float px = x + 0.5f;
                float py = n - 1 - y + 0.5f;
                float d = Mathf.Sqrt((px - cx) * (px - cx) + (py - cy) * (py - cy));
                float cov = Mathf.Clamp01(rad + 0.65f - d);
                int i = y * n + x;
                if (cov > a[i]) a[i] = cov;
            }
        }
    }
}
