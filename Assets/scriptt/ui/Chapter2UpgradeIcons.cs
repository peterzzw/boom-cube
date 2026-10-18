// SPDX-License-Identifier: MIT
using UnityEngine;

/// <summary>
/// 第二章升级卡图标：iconfont 白底透明 Sprite，用 Image.color 上色。
/// 载入后统一缩进到同一外框，避免各图留白不同导致看起来大小不一。
/// </summary>
public static class Chapter2UpgradeIcons
{
    const int OutN = 256;
    const float Occupy = 0.74f;
    static Sprite[] kinds;
    static Sprite bang;
    static Sprite disc;
    static Sprite helpMark;

    static readonly string[] ResNames =
    {
        "UI/ch2_upgrade_warehouse",
        "",
        "UI/ch2_upgrade_platform",
        "UI/ch2_upgrade_gold",
        "UI/ch2_upgrade_gold_rate",
        "UI/ch2_upgrade_score_rate"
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

    public static Sprite HelpMark()
    {
        Ensure();
        return helpMark;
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
        {
            if (string.IsNullOrEmpty(ResNames[i]))
                continue;
            kinds[i] = FitGlyph(Resources.Load<Sprite>(ResNames[i]));
        }
        int skillSlots = (int)Chapter2RunUpgrades.Kind.Recycle;
        if (skillSlots < kinds.Length && kinds[skillSlots] == null)
            kinds[skillSlots] = FitCoverage(BakeSkillSlots(), OutN, "Chapter2UpgradeSkillSlots");
        int goldRate = (int)Chapter2RunUpgrades.Kind.GoldRate;
        if (goldRate < kinds.Length && kinds[goldRate] == null)
            kinds[goldRate] = FitCoverage(BakeTimes(), OutN, "Chapter2UpgradeGoldRate");
        int scoreRate = (int)Chapter2RunUpgrades.Kind.ScoreRate;
        if (scoreRate < kinds.Length && kinds[scoreRate] == null)
            kinds[scoreRate] = FitCoverage(BakeScoreBars(), OutN, "Chapter2UpgradeScoreRate");
        bang = BakeBang();
        helpMark = BakeHelpMark();
        disc = BakeDisc();
    }

    static float[] BakeTimes()
    {
        int n = OutN;
        var buf = new float[n * n];
        float m = n * 0.22f;
        float half = n * 0.055f;
        StrokeSeg(buf, n, m, m, n - m, n - m, half);
        StrokeSeg(buf, n, n - m, m, m, n - m, half);
        return buf;
    }

    static float[] BakeSkillSlots()
    {
        int n = OutN;
        var buf = new float[n * n];
        float rad = n * 0.045f;
        float x0 = n * 0.22f;
        float x1 = n * 0.78f;
        float h = n * 0.18f;
        float gap = n * 0.07f;
        float y0 = n * 0.22f;
        for (int i = 0; i < 3; i++)
        {
            float y = y0 + i * (h + gap);
            FillRoundRect(buf, n, x0, y, x1, y + h, rad);
        }
        return buf;
    }

    static float[] BakeScoreBars()
    {
        int n = OutN;
        var buf = new float[n * n];
        float half = n * 0.055f;
        float x0 = n * 0.26f;
        float gap = n * 0.16f;
        float w = n * 0.12f;
        float bot = n * 0.22f;
        float[] hs = { n * 0.32f, n * 0.48f, n * 0.62f };
        for (int i = 0; i < 3; i++)
        {
            float x = x0 + i * gap;
            FillRoundRect(buf, n, x, bot, x + w, bot + hs[i], half * 0.45f);
        }
        return buf;
    }

    static void StrokeSeg(float[] a, int n, float x0, float y0, float x1, float y1, float half)
    {
        float dx = x1 - x0;
        float dy = y1 - y0;
        float len = Mathf.Sqrt(dx * dx + dy * dy);
        if (len < 0.001f)
            return;
        dx /= len;
        dy /= len;
        int minx = Mathf.Clamp(Mathf.FloorToInt(Mathf.Min(x0, x1) - half - 2f), 0, n - 1);
        int maxx = Mathf.Clamp(Mathf.CeilToInt(Mathf.Max(x0, x1) + half + 2f), 0, n - 1);
        int miny = Mathf.Clamp(Mathf.FloorToInt(Mathf.Min(y0, y1) - half - 2f), 0, n - 1);
        int maxy = Mathf.Clamp(Mathf.CeilToInt(Mathf.Max(y0, y1) + half + 2f), 0, n - 1);
        for (int y = miny; y <= maxy; y++)
        {
            for (int x = minx; x <= maxx; x++)
            {
                float px = x + 0.5f;
                float py = y + 0.5f;
                float t = Mathf.Clamp((px - x0) * dx + (py - y0) * dy, 0f, len);
                float qx = x0 + dx * t;
                float qy = y0 + dy * t;
                float d = Mathf.Sqrt((px - qx) * (px - qx) + (py - qy) * (py - qy));
                float cov = Mathf.Clamp01(half + 0.65f - d);
                int i = y * n + x;
                if (cov > a[i])
                    a[i] = cov;
            }
        }
    }

    static void FillRoundRect(float[] a, int n, float x0, float y0, float x1, float y1, float rad)
    {
        int minx = Mathf.Clamp(Mathf.FloorToInt(Mathf.Min(x0, x1) - 2f), 0, n - 1);
        int maxx = Mathf.Clamp(Mathf.CeilToInt(Mathf.Max(x0, x1) + 2f), 0, n - 1);
        int miny = Mathf.Clamp(Mathf.FloorToInt(Mathf.Min(y0, y1) - 2f), 0, n - 1);
        int maxy = Mathf.Clamp(Mathf.CeilToInt(Mathf.Max(y0, y1) + 2f), 0, n - 1);
        float rx0 = Mathf.Min(x0, x1) + rad;
        float rx1 = Mathf.Max(x0, x1) - rad;
        float ry0 = Mathf.Min(y0, y1) + rad;
        float ry1 = Mathf.Max(y0, y1) - rad;
        if (rx1 < rx0) { float m = (rx0 + rx1) * 0.5f; rx0 = rx1 = m; }
        if (ry1 < ry0) { float m = (ry0 + ry1) * 0.5f; ry0 = ry1 = m; }
        for (int y = miny; y <= maxy; y++)
        {
            for (int x = minx; x <= maxx; x++)
            {
                float px = x + 0.5f;
                float py = y + 0.5f;
                float cx = Mathf.Clamp(px, rx0, rx1);
                float cy = Mathf.Clamp(py, ry0, ry1);
                float d = Mathf.Sqrt((px - cx) * (px - cx) + (py - cy) * (py - cy));
                float cov = Mathf.Clamp01(rad + 0.65f - d);
                int i = y * n + x;
                if (cov > a[i])
                    a[i] = cov;
            }
        }
    }

    static Sprite FitGlyph(Sprite src)
    {
        if (src == null || src.texture == null)
            return src;
        Texture2D tex = src.texture;
        if (!tex.isReadable)
            return src;
        Rect r = src.textureRect;
        int x0 = Mathf.Clamp(Mathf.FloorToInt(r.x), 0, tex.width - 1);
        int y0 = Mathf.Clamp(Mathf.FloorToInt(r.y), 0, tex.height - 1);
        int w = Mathf.Clamp(Mathf.RoundToInt(r.width), 1, tex.width - x0);
        int h = Mathf.Clamp(Mathf.RoundToInt(r.height), 1, tex.height - y0);
        Color[] srcPx;
        try
        {
            srcPx = tex.GetPixels(x0, y0, w, h);
        }
        catch
        {
            return src;
        }
        var cov = new float[w * h];
        for (int i = 0; i < srcPx.Length; i++)
            cov[i] = srcPx[i].a;
        return FitCoverage(cov, w, h, src.name);
    }

    static Sprite FitCoverage(float[] cov, int n, string name) =>
        FitCoverage(cov, n, n, name);

    static Sprite FitCoverage(float[] cov, int w, int h, string name)
    {
        int minx = w, miny = h, maxx = -1, maxy = -1;
        for (int y = 0; y < h; y++)
        {
            for (int x = 0; x < w; x++)
            {
                if (cov[y * w + x] < 0.08f)
                    continue;
                if (x < minx) minx = x;
                if (y < miny) miny = y;
                if (x > maxx) maxx = x;
                if (y > maxy) maxy = y;
            }
        }
        if (maxx < minx)
            return CoverageToSprite(cov, w, h, name);
        int bw = maxx - minx + 1;
        int bh = maxy - miny + 1;
        float scale = Occupy * OutN / Mathf.Max(bw, bh);
        float dw = bw * scale;
        float dh = bh * scale;
        float ox = (OutN - dw) * 0.5f;
        float oy = (OutN - dh) * 0.5f;
        var dst = new float[OutN * OutN];
        for (int y = 0; y < OutN; y++)
        {
            for (int x = 0; x < OutN; x++)
            {
                float u = (x + 0.5f - ox) / scale + minx;
                float v = (y + 0.5f - oy) / scale + miny;
                dst[y * OutN + x] = Sample(cov, w, h, u, v);
            }
        }
        return CoverageToSprite(dst, OutN, OutN, name);
    }

    static float Sample(float[] a, int w, int h, float u, float v)
    {
        if (u < -0.5f || v < -0.5f || u > w - 0.5f || v > h - 0.5f)
            return 0f;
        int x0 = Mathf.FloorToInt(u);
        int y0 = Mathf.FloorToInt(v);
        int x1 = x0 + 1;
        int y1 = y0 + 1;
        float tx = u - x0;
        float ty = v - y0;
        return Mathf.Lerp(
            Mathf.Lerp(At(a, w, h, x0, y0), At(a, w, h, x1, y0), tx),
            Mathf.Lerp(At(a, w, h, x0, y1), At(a, w, h, x1, y1), tx),
            ty);
    }

    static float At(float[] a, int w, int h, int x, int y)
    {
        if ((uint)x >= (uint)w || (uint)y >= (uint)h)
            return 0f;
        return a[y * w + x];
    }

    static Sprite CoverageToSprite(float[] cov, int w, int h, string name)
    {
        var tex = new Texture2D(w, h, TextureFormat.RGBA32, true)
        {
            filterMode = FilterMode.Trilinear,
            wrapMode = TextureWrapMode.Clamp
        };
        var px = new Color32[w * h];
        for (int i = 0; i < cov.Length; i++)
        {
            byte a = (byte)Mathf.Clamp(Mathf.RoundToInt(cov[i] * 255f), 0, 255);
            px[i] = new Color32(255, 255, 255, a);
        }
        tex.SetPixels32(px);
        tex.Apply(true, true);
        var sp = Sprite.Create(tex, new Rect(0f, 0f, w, h), new Vector2(0.5f, 0.5f), 100f, 0, SpriteMeshType.FullRect);
        sp.name = string.IsNullOrEmpty(name) ? "Chapter2UpgradeIcon" : name;
        return sp;
    }

    static Sprite BakeBang()
    {
        int n = 512;
        var buf = new float[n * n];
        float cx = n * 0.5f;
        float cy = n * 0.5f;
        StrokeCircle(buf, n, cx, cy, n * 0.41f, n * 0.055f);
        FillRoundRect(buf, n, cx - n * 0.048f, cy + n * 0.02f, cx + n * 0.048f, cy + n * 0.21f, n * 0.048f);
        FillCircle(buf, n, cx, cy - n * 0.155f, n * 0.055f);
        return CoverageToSprite(buf, n, n, "Chapter2UpgradeBang");
    }

    static Sprite BakeHelpMark()
    {
        int n = 512;
        var buf = new float[n * n];
        float cx = n * 0.5f;
        float cy = n * 0.5f;
        StrokeCircle(buf, n, cx, cy, n * 0.40f, n * 0.055f);
        float qx = cx;
        float qy = cy + n * 0.04f;
        StrokeArc(buf, n, qx, qy + n * 0.07f, n * 0.11f, n * 0.042f, -0.55f, 3.05f);
        StrokeSeg(buf, n, qx + n * 0.018f, qy + n * 0.02f, qx, qy - n * 0.05f, n * 0.042f);
        FillCircle(buf, n, qx, qy - n * 0.16f, n * 0.042f);
        return CoverageToSprite(buf, n, n, "Chapter2HelpMark");
    }

    static Sprite BakeDisc()
    {
        int n = 256;
        var buf = new float[n * n];
        FillCircle(buf, n, 128f, 128f, 120f);
        return CoverageToSprite(buf, n, n, "Chapter2UpgradeDisc");
    }

    static void StrokeCircle(float[] a, int n, float cx, float cy, float rad, float half)
    {
        StrokeArc(a, n, cx, cy, rad, half, 0f, Mathf.PI * 2f);
    }

    static void StrokeArc(float[] a, int n, float cx, float cy, float rad, float half, float fromRad, float toRad)
    {
        bool full = toRad - fromRad >= Mathf.PI * 2f - 0.001f;
        float pad = rad + half + 2f;
        int minx = Mathf.Clamp(Mathf.FloorToInt(cx - pad), 0, n - 1);
        int maxx = Mathf.Clamp(Mathf.CeilToInt(cx + pad), 0, n - 1);
        int miny = Mathf.Clamp(Mathf.FloorToInt(cy - pad), 0, n - 1);
        int maxy = Mathf.Clamp(Mathf.CeilToInt(cy + pad), 0, n - 1);
        for (int y = miny; y <= maxy; y++)
        {
            for (int x = minx; x <= maxx; x++)
            {
                float px = x + 0.5f;
                float py = y + 0.5f;
                float dx = px - cx;
                float dy = py - cy;
                if (!full && !AngleIn(Mathf.Atan2(dy, dx), fromRad, toRad))
                    continue;
                float d = Mathf.Sqrt(dx * dx + dy * dy);
                float cov = Mathf.Clamp01(half + 0.65f - Mathf.Abs(d - rad));
                int i = y * n + x;
                if (cov > a[i])
                    a[i] = cov;
            }
        }
    }

    static bool AngleIn(float ang, float from, float to)
    {
        const float Tau = Mathf.PI * 2f;
        float t = to;
        while (t < from)
            t += Tau;
        float a = ang;
        while (a < from)
            a += Tau;
        return a <= t;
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
                float py = y + 0.5f;
                float d = Mathf.Sqrt((px - cx) * (px - cx) + (py - cy) * (py - cy));
                float cov = Mathf.Clamp01(rad + 0.65f - d);
                int i = y * n + x;
                if (cov > a[i]) a[i] = cov;
            }
        }
    }
}
