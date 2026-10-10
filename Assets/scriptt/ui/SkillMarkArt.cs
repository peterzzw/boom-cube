using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

/// <summary>
/// 技能徽章：主动圆形、被动圆角矩形。被动落地辉光与房子补给同款，只是矩形边框。
/// </summary>
public static class SkillMarkArt
{
    public const string FrameRootName = "SkillKindFrame";
    public const string GlowRootName = "SkillKindGlow";

    static readonly Color RingCyan = new Color(0f, 0.941f, 1f, 1f);
    static readonly Color FillDark = new Color(0.03f, 0.10f, 0.14f, 1f);
    static readonly Color GlyphInk = new Color(0.93f, 0.98f, 1f, 1f);

    const int BadgePx = 160;
    const int GlowPx = 256;
    public const float CubeIconSize = 0.50f;
    public const float CubeGlowSize = 0.86f;

    static readonly Dictionary<int, Sprite> s_badges = new Dictionary<int, Sprite>();
    static Texture2D s_rectGlowTex;

    public static bool IsSkillIconRoot(string rootName)
    {
        return rootName == DoubleDropFace.RootName
            || rootName == RangeBlastFace.RootName
            || rootName == BlockMergeFace.RootName
            || rootName == RangeMergeFace.RootName
            || rootName == OmniClearFace.RootName
            || rootName == GlobalCollapseFace.RootName
            || rootName == ChainClearFace.RootName
            || rootName == PassiveRangeBlastFace.RootName
            || rootName == PassiveOmniClearFace.RootName;
    }

    public static bool IsPassiveSkillRoot(string rootName)
    {
        return rootName == PassiveRangeBlastFace.RootName
            || rootName == PassiveOmniClearFace.RootName;
    }

    public static void AttachUi(Transform parent, out Image icon, out Image frame,
        float ax, float ay, float px, float py, float x, float y, float frameSize, float inset = 0f)
    {
        frame = MakeImage(parent, "SkillFrame");
        frame.gameObject.SetActive(false);
        Place(frame.rectTransform, ax, ay, px, py, x, y, frameSize, frameSize);
        icon = MakeImage(parent, "SkillIcon");
        float iconSize = Mathf.Max(8f, frameSize - inset);
        Place(icon.rectTransform, ax, ay, px, py, x, y, iconSize, iconSize);
    }

    public static void Bind(Image icon, Image frame, int skillIndex, float alpha = 1f)
    {
        if (frame != null)
        {
            frame.enabled = false;
            frame.gameObject.SetActive(false);
        }
        if (icon == null) return;
        Sprite sp = GetBadgeSprite(skillIndex);
        bool on = sp != null && alpha > 0.01f;
        icon.enabled = on;
        icon.gameObject.SetActive(on);
        if (!on) return;
        icon.sprite = sp;
        icon.preserveAspect = true;
        Color c = Color.white;
        c.a = alpha;
        icon.color = c;
    }

    public static readonly Color QtyBadgeBlue = new Color(0.16f, 0.52f, 1f, 1f);
    static Sprite s_qtyCircle;

    public static Sprite QtyCircleSprite()
    {
        if (s_qtyCircle != null)
            return s_qtyCircle;
        const int n = 64;
        var tex = new Texture2D(n, n, TextureFormat.RGBA32, false)
        {
            filterMode = FilterMode.Bilinear,
            wrapMode = TextureWrapMode.Clamp
        };
        var px = new Color32[n * n];
        float cx = (n - 1) * 0.5f;
        float r = n * 0.5f - 1.2f;
        for (int y = 0; y < n; y++)
        {
            for (int x = 0; x < n; x++)
            {
                float d = Mathf.Sqrt((x - cx) * (x - cx) + (y - cx) * (y - cx));
                float a = Mathf.Clamp01(r - d + 0.65f);
                byte b = (byte)Mathf.RoundToInt(a * 255f);
                px[y * n + x] = new Color32(255, 255, 255, b);
            }
        }
        tex.SetPixels32(px);
        tex.Apply(false, true);
        s_qtyCircle = Sprite.Create(tex, new Rect(0f, 0f, n, n), new Vector2(0.5f, 0.5f), 100f);
        s_qtyCircle.name = "SkillQtyCircle";
        return s_qtyCircle;
    }

    public static void AttachQtyBadge(Transform icon, out Image bg, out Text label, float size = 22f)
    {
        bg = null;
        label = null;
        if (icon == null) return;
        var go = new GameObject("Qty", typeof(RectTransform), typeof(CanvasRenderer), typeof(Image));
        go.transform.SetParent(icon, false);
        var rt = go.GetComponent<RectTransform>();
        rt.anchorMin = rt.anchorMax = rt.pivot = new Vector2(1f, 1f);
        rt.sizeDelta = new Vector2(size, size);
        rt.anchoredPosition = new Vector2(size * 0.18f, size * 0.18f);
        bg = go.GetComponent<Image>();
        bg.sprite = QtyCircleSprite();
        bg.color = QtyBadgeBlue;
        bg.raycastTarget = false;
        bg.preserveAspect = true;

        var textGo = new GameObject("N", typeof(RectTransform), typeof(CanvasRenderer), typeof(Text));
        textGo.transform.SetParent(go.transform, false);
        var tr = textGo.GetComponent<RectTransform>();
        tr.anchorMin = Vector2.zero;
        tr.anchorMax = Vector2.one;
        tr.offsetMin = Vector2.zero;
        tr.offsetMax = Vector2.zero;
        label = textGo.GetComponent<Text>();
        label.alignment = TextAnchor.MiddleCenter;
        label.color = Color.white;
        label.fontStyle = FontStyle.Bold;
        label.fontSize = Mathf.Max(11, Mathf.RoundToInt(size * 0.58f));
        label.raycastTarget = false;
        label.horizontalOverflow = HorizontalWrapMode.Overflow;
        label.verticalOverflow = VerticalWrapMode.Overflow;
        Font os = LocalizationManager.GetCurrentOsFont(label.fontSize);
        if (os != null)
            label.font = os;
        go.SetActive(false);
    }

    public static void BindQty(Image bg, Text label, int qty)
    {
        bool show = qty > 1;
        if (bg != null)
            bg.gameObject.SetActive(show);
        if (!show || label == null)
            return;
        UiNumberFont.Apply(label);
        label.text = qty.ToString();
        label.color = Color.white;
        label.fontStyle = FontStyle.Bold;
    }

    public static void ApplyCubeKindFrame(Transform blockRoot, bool passive)
    {
        if (blockRoot == null) return;
        ClearKindVisual(blockRoot);
        if (!passive) return;
        Texture2D ring = GetRectGlowTex();
        if (ring == null) return;
        GameUtils.ApplyBlockFaceDecals(blockRoot, GlowRootName, ring, CubeGlowSize, 0.032f);
        ForceDecalScale(blockRoot, GlowRootName, CubeGlowSize);
        Transform glow = GameUtils.FindDirectChild(blockRoot, GlowRootName);
        if (glow == null) return;
        glow.gameObject.SetActive(true);
        HouseSupplyFacePulse pulse = glow.GetComponent<HouseSupplyFacePulse>();
        if (pulse == null) pulse = glow.gameObject.AddComponent<HouseSupplyFacePulse>();
        pulse.enabled = true;
        pulse.Bind(glow, ring, new Color(0.42f, 0.04f, 0.68f, 1f), false);
    }

    public static void EnsurePassiveGlow(IList<GameObject> blocks)
    {
        if (blocks == null) return;
        for (int i = 0; i < blocks.Count; i++)
        {
            GameObject b = blocks[i];
            if (b == null) continue;
            Cube cube = b.GetComponent<Cube>();
            if (cube == null || !cube.HasPassiveSkillStamp) continue;
            ApplyCubeKindFrame(b.transform, true);
        }
    }

    static void ForceDecalScale(Transform block, string rootName, float size)
    {
        Transform t = GameUtils.FindDirectChild(block, rootName);
        if (t == null) return;
        for (int i = 0; i < t.childCount; i++)
        {
            Transform face = t.GetChild(i);
            if (face == null) continue;
            face.localScale = new Vector3(size, size, size);
        }
    }

    public static void ClearFromBlock(GameObject block)
    {
        if (block == null) return;
        ClearKindVisual(block.transform);
    }

    static void ClearKindVisual(Transform root)
    {
        Transform glow = GameUtils.FindDirectChild(root, GlowRootName);
        if (glow != null)
        {
            HouseSupplyFacePulse pulse = glow.GetComponent<HouseSupplyFacePulse>();
            if (pulse != null) Object.Destroy(pulse);
        }
        DestroyNamedChild(root, FrameRootName);
        DestroyNamedChild(root, GlowRootName);
    }

    public static Sprite GetBadgeSprite(int index)
    {
        if (index < 0 || index >= SkillCatalog.UnlockedCount) return null;
        if (s_badges.TryGetValue(index, out Sprite cached) && cached != null)
            return cached;
        bool passive = SkillCatalog.IsPassive(index);
        Color32[] glyph = LoadGlyph(index, out int gw, out int gh);
        Sprite sp = BakeBadge(index, glyph, gw, gh, passive);
        s_badges[index] = sp;
        return sp;
    }

    static Color32[] LoadGlyph(int index, out int w, out int h)
    {
        w = 0;
        h = 0;
        string path = SkillCatalog.GetIconResource(index);
        Texture src = null;
        if (!string.IsNullOrEmpty(path))
            src = Resources.Load<Texture2D>(path);
        if (src == null)
        {
            if (index == 12)
                return BuildChainGlyph(out w, out h);
            return BuildFallbackGlyph(out w, out h);
        }
        w = 96;
        h = 96;
        return BlitPixels(src, w, h);
    }

    static Color32[] BlitPixels(Texture src, int w, int h)
    {
        RenderTexture tmp = RenderTexture.GetTemporary(w, h, 0, RenderTextureFormat.ARGB32);
        Graphics.Blit(src, tmp);
        RenderTexture prev = RenderTexture.active;
        RenderTexture.active = tmp;
        var read = new Texture2D(w, h, TextureFormat.RGBA32, false)
        {
            filterMode = FilterMode.Bilinear,
            wrapMode = TextureWrapMode.Clamp
        };
        read.ReadPixels(new Rect(0f, 0f, w, h), 0, 0);
        read.Apply(false, false);
        RenderTexture.active = prev;
        RenderTexture.ReleaseTemporary(tmp);
        Color32[] px = read.GetPixels32();
        Object.Destroy(read);
        return px;
    }

    static Color32[] BuildFallbackGlyph(out int w, out int h)
    {
        w = 64;
        h = 64;
        var px = new Color32[w * h];
        for (int y = 0; y < h; y++)
        {
            float v = (y + 0.5f) / h;
            for (int x = 0; x < w; x++)
            {
                float u = (x + 0.5f) / w;
                float a = FillCell(u, v, 0.16f, 0.16f, 0.30f, 0.30f, 1f);
                a = Mathf.Max(a, FillCell(u, v, 0.54f, 0.16f, 0.30f, 0.30f, 0.35f));
                a = Mathf.Max(a, FillCell(u, v, 0.16f, 0.54f, 0.30f, 0.30f, 0.35f));
                a = Mathf.Max(a, FillCell(u, v, 0.54f, 0.54f, 0.30f, 0.30f, 0.22f));
                byte b = (byte)(Mathf.Clamp01(a) * 255f);
                px[y * w + x] = new Color32(b, b, b, b);
            }
        }
        return px;
    }

    static float FillCell(float u, float v, float x, float y, float cw, float ch, float fill)
    {
        float pad = 0.035f;
        if (u < x || v < y || u > x + cw || v > y + ch) return 0f;
        bool inner = u > x + pad && v > y + pad && u < x + cw - pad && v < y + ch - pad;
        return inner ? fill : 0.9f;
    }

    static Color32[] BuildChainGlyph(out int w, out int h)
    {
        w = 64;
        h = 64;
        int size = 64;
        var px = new Color32[size * size];
        for (int i = 0; i < px.Length; i++)
            px[i] = new Color32(0, 0, 0, 0);
        StampChainCell(px, size, 0.12f, 0.58f, 1f);
        StampChainCell(px, size, 0.39f, 0.58f, 0.85f);
        StampChainCell(px, size, 0.39f, 0.31f, 0.7f);
        StampChainCell(px, size, 0.66f, 0.31f, 0.55f);
        return px;
    }

    static void StampChainCell(Color32[] px, int size, float x, float y, float fill)
    {
        for (int yy = 0; yy < size; yy++)
        {
            float v = (yy + 0.5f) / size;
            for (int xx = 0; xx < size; xx++)
            {
                float u = (xx + 0.5f) / size;
                float a = FillCell(u, v, x, y, 0.22f, 0.22f, fill);
                if (a <= 0f) continue;
                byte b = (byte)(Mathf.Clamp01(a) * 255f);
                int i = yy * size + xx;
                if (px[i].a < b)
                    px[i] = new Color32(b, b, b, b);
            }
        }
    }

    static Sprite BakeBadge(int index, Color32[] glyph, int gw, int gh, bool passive)
    {
        int n = BadgePx;
        var tex = new Texture2D(n, n, TextureFormat.RGBA32, false)
        {
            name = "SkillBadge_" + index,
            wrapMode = TextureWrapMode.Clamp,
            filterMode = FilterMode.Bilinear
        };
        var px = new Color32[n * n];
        bool lightOnDark = DetectLightOnDark(glyph, gw, gh);
        for (int y = 0; y < n; y++)
        {
            float v = (y + 0.5f) / n;
            for (int x = 0; x < n; x++)
            {
                float u = (x + 0.5f) / n;
                float shape = passive ? RoundBoxCoverage(u, v) : CircleCoverage(u, v);
                float ring = passive ? RoundBoxRing(u, v) : CircleRing(u, v);
                float g = SampleGlyph(glyph, gw, gh, u, v, lightOnDark);
                float fillA = shape * 0.92f;
                float glyphA = shape * g;
                Color c = FillDark;
                c.a = fillA;
                c = Blend(c, GlyphInk, glyphA);
                c = Blend(c, RingCyan, ring);
                px[y * n + x] = To32(c);
            }
        }
        tex.SetPixels32(px);
        tex.Apply(false, false);
        var sp = Sprite.Create(tex, new Rect(0f, 0f, n, n), new Vector2(0.5f, 0.5f), 100f);
        sp.name = tex.name;
        return sp;
    }

    static bool DetectLightOnDark(Color32[] glyph, int w, int h)
    {
        if (glyph == null || w < 4 || h < 4) return true;
        float corner = 0f;
        int[] xs = { 1, w - 2 };
        int[] ys = { 1, h - 2 };
        int n = 0;
        for (int i = 0; i < 2; i++)
        {
            for (int j = 0; j < 2; j++)
            {
                Color32 p = glyph[ys[j] * w + xs[i]];
                corner += (p.r + p.g + p.b) / (3f * 255f);
                n++;
            }
        }
        return (corner / n) < 0.42f;
    }

    static float SampleGlyph(Color32[] glyph, int gw, int gh, float u, float v, bool lightOnDark)
    {
        if (glyph == null || gw <= 0 || gh <= 0) return 0f;
        const float pad = 0.18f;
        float gu = (u - pad) / (1f - pad * 2f);
        float gv = (v - pad) / (1f - pad * 2f);
        if (gu < 0f || gv < 0f || gu > 1f || gv > 1f) return 0f;
        float fx = gu * (gw - 1);
        float fy = gv * (gh - 1);
        int x0 = Mathf.Clamp((int)fx, 0, gw - 1);
        int y0 = Mathf.Clamp((int)fy, 0, gh - 1);
        int x1 = Mathf.Min(x0 + 1, gw - 1);
        int y1 = Mathf.Min(y0 + 1, gh - 1);
        float tx = fx - x0;
        float ty = fy - y0;
        float a00 = GlyphWeight(glyph[y0 * gw + x0], lightOnDark);
        float a10 = GlyphWeight(glyph[y0 * gw + x1], lightOnDark);
        float a01 = GlyphWeight(glyph[y1 * gw + x0], lightOnDark);
        float a11 = GlyphWeight(glyph[y1 * gw + x1], lightOnDark);
        float a0 = Mathf.Lerp(a00, a10, tx);
        float a1 = Mathf.Lerp(a01, a11, tx);
        return Mathf.Clamp01(Mathf.Lerp(a0, a1, ty));
    }

    static float GlyphWeight(Color32 p, bool lightOnDark)
    {
        float lum = (0.2126f * p.r + 0.7152f * p.g + 0.0722f * p.b) / 255f;
        float a = p.a / 255f;
        float g = lightOnDark ? lum : 1f - lum;
        g = Smooth01((g - 0.18f) / 0.42f);
        return a * g;
    }

    static float CircleCoverage(float u, float v)
    {
        float d = Mathf.Sqrt((u - 0.5f) * (u - 0.5f) + (v - 0.5f) * (v - 0.5f));
        return 1f - Smooth01((d - 0.42f) / 0.018f);
    }

    static float CircleRing(float u, float v)
    {
        float d = Mathf.Sqrt((u - 0.5f) * (u - 0.5f) + (v - 0.5f) * (v - 0.5f));
        float dist = Mathf.Abs(d - 0.435f);
        if (d > 0.495f || d < 0.36f) return 0f;
        float stroke = 1f - Smooth01(dist / 0.022f);
        float halo = 1f - Smooth01(dist / 0.055f);
        return Mathf.Max(stroke, halo * 0.28f);
    }

    static float RoundBoxCoverage(float u, float v)
    {
        float sd = SdRoundBox(u - 0.5f, v - 0.5f, 0.42f, 0.42f, 0.10f);
        return 1f - Smooth01(sd / 0.018f);
    }

    static float RoundBoxRing(float u, float v)
    {
        float sd = SdRoundBox(u - 0.5f, v - 0.5f, 0.42f, 0.42f, 0.10f);
        float dist = Mathf.Abs(sd);
        if (sd > 0.08f || sd < -0.08f) return 0f;
        float stroke = 1f - Smooth01(dist / 0.022f);
        float halo = 1f - Smooth01(dist / 0.055f);
        return Mathf.Max(stroke, halo * 0.28f);
    }

    static Texture2D GetRectGlowTex()
    {
        if (s_rectGlowTex != null) return s_rectGlowTex;
        int px = GlowPx;
        s_rectGlowTex = new Texture2D(px, px, TextureFormat.RGBA32, false)
        {
            name = "SkillRectGlow_v3",
            wrapMode = TextureWrapMode.Clamp,
            filterMode = FilterMode.Bilinear
        };
        var cols = new Color32[px * px];
        for (int y = 0; y < px; y++)
        {
            float v = (y + 0.5f) / px;
            for (int x = 0; x < px; x++)
            {
                float u = (x + 0.5f) / px;
                float sd = SdRoundBox(u - 0.5f, v - 0.5f, 0.36f, 0.36f, 0.06f);
                float dist = Mathf.Abs(sd);
                if (sd > 0.10f || sd < -0.12f)
                {
                    cols[y * px + x] = new Color32(0, 0, 0, 0);
                    continue;
                }
                float stroke = 1f - Smooth01(dist / 0.012f);
                float halo = 1f - Smooth01(dist / 0.048f);
                float a = Mathf.Max(stroke, halo * 0.32f);
                if (a < 0.02f)
                    cols[y * px + x] = new Color32(0, 0, 0, 0);
                else
                {
                    byte b = (byte)Mathf.Clamp(Mathf.RoundToInt(a * 255f), 0, 255);
                    cols[y * px + x] = new Color32(b, b, b, b);
                }
            }
        }
        s_rectGlowTex.SetPixels32(cols);
        s_rectGlowTex.Apply(false, false);
        return s_rectGlowTex;
    }

    static float SdRoundBox(float x, float y, float hx, float hy, float r)
    {
        float qx = Mathf.Abs(x) - hx + r;
        float qy = Mathf.Abs(y) - hy + r;
        float ox = Mathf.Max(qx, 0f);
        float oy = Mathf.Max(qy, 0f);
        return Mathf.Sqrt(ox * ox + oy * oy) + Mathf.Min(Mathf.Max(qx, qy), 0f) - r;
    }

    static float Smooth01(float t)
    {
        t = Mathf.Clamp01(t);
        return t * t * (3f - 2f * t);
    }

    static Color Blend(Color under, Color over, float a)
    {
        a = Mathf.Clamp01(a) * over.a;
        under.r = under.r * (1f - a) + over.r * a;
        under.g = under.g * (1f - a) + over.g * a;
        under.b = under.b * (1f - a) + over.b * a;
        under.a = Mathf.Clamp01(under.a + a * (1f - under.a));
        return under;
    }

    static Color32 To32(Color c)
    {
        return new Color32(
            (byte)Mathf.Clamp(Mathf.RoundToInt(c.r * 255f), 0, 255),
            (byte)Mathf.Clamp(Mathf.RoundToInt(c.g * 255f), 0, 255),
            (byte)Mathf.Clamp(Mathf.RoundToInt(c.b * 255f), 0, 255),
            (byte)Mathf.Clamp(Mathf.RoundToInt(c.a * 255f), 0, 255));
    }

    static void DestroyNamedChild(Transform parent, string name)
    {
        Transform t = GameUtils.FindDirectChild(parent, name);
        if (t == null) return;
        t.name = name + "_old";
        Object.Destroy(t.gameObject);
    }

    static Image MakeImage(Transform parent, string name)
    {
        var go = new GameObject(name, typeof(RectTransform), typeof(CanvasRenderer), typeof(Image));
        go.transform.SetParent(parent, false);
        var img = go.GetComponent<Image>();
        img.raycastTarget = false;
        img.preserveAspect = true;
        img.color = Color.white;
        return img;
    }

    static void Place(RectTransform rt, float ax, float ay, float px, float py, float x, float y, float w, float h)
    {
        rt.anchorMin = rt.anchorMax = new Vector2(ax, ay);
        rt.pivot = new Vector2(px, py);
        rt.anchoredPosition = new Vector2(x, y);
        rt.sizeDelta = new Vector2(w, h);
    }
}
