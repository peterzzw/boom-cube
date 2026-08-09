// SPDX-License-Identifier: MIT
// Copyright (c) 2026 boom-cube contributors
using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// 第三章相机下 Quad3：消除时从边缘画到对侧屏幕边界的随机曲线；
/// 普通消除线留在画面上；仅连消/多消后，已画曲线在链结束时一起收回。
/// 不改场景 YAML，运行时按名字查找 Quad3。
/// </summary>
public class Chapter3CurveBackdrop : MonoBehaviour
{
    const string QuadName = "Quad3";
    const int TexW = 1280;
    const int TexH = 720;
    const int Samples = 96;
    const float DrawSeconds = 0.52f;
    const float RetractSeconds = 0.8f;
    /// <summary>线芯半径（像素）；外沿再软边抗锯齿。</summary>
    const float LineCoreRadius = 2.2f;
    const float LineSoftEdge = 1.6f;

    static Chapter3CurveBackdrop instance;

    MeshRenderer boundQuad;
    Material runtimeMat;
    Texture2D canvas;
    Color32[] pixels;
    Color32 clearColor;
    bool active;
    bool retracting;
    /// <summary>本落地链出现过连消/多消 → 链结束时收回已画线。</summary>
    bool retractArmed;
    float retractT;
    float retractFrom;

    struct Stroke
    {
        public Vector2[] pts; // UV 0~1, y 向上
        public Color32 color;
        public float progress; // 0~1 从起点画到对侧边界
        public float birth;
    }

    readonly List<Stroke> strokes = new List<Stroke>(32);

    static readonly Color32[] Palette =
    {
        new Color32(42, 111, 214, 255),
        new Color32(42, 154, 122, 255),
        new Color32(196, 92, 38, 255),
        new Color32(123, 92, 255, 255),
        new Color32(212, 77, 138, 255),
        new Color32(58, 160, 184, 255),
        new Color32(212, 160, 23, 255),
        new Color32(76, 175, 112, 255),
        new Color32(224, 96, 64, 255),
    };

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
    static void Bootstrap()
    {
        EnsureInstance();
    }

    static Chapter3CurveBackdrop EnsureInstance()
    {
        if (instance != null) return instance;
        var go = new GameObject("Chapter3CurveBackdrop");
        DontDestroyOnLoad(go);
        instance = go.AddComponent<Chapter3CurveBackdrop>();
        return instance;
    }

    public static void Apply()
    {
        var fx = EnsureInstance();
        fx.Activate();
    }

    public static void Clear()
    {
        if (instance == null) return;
        instance.Deactivate();
    }

    /// <summary>一次消除：追加一条随机曲线（普通消除不收回）。</summary>
    public static void OnClear(int lineCount, int comboStep)
    {
        if (!ChapterUtil.IsChapter3) return;
        var fx = EnsureInstance();
        if (!fx.active) fx.Activate();
        // 新落地链的第一次消除：清掉上一链残留的收回标记，避免单消误缩
        if (comboStep <= 1)
            fx.retractArmed = false;
        fx.SpawnStroke();
    }

    /// <summary>连消（同链第 2 次起）或一次消多行：标记链结束时收回已画曲线。</summary>
    public static void NotifySpecialClear()
    {
        if (!ChapterUtil.IsChapter3) return;
        var fx = EnsureInstance();
        if (!fx.active) fx.Activate();
        fx.retractArmed = true;
    }

    /// <summary>落地消除链结束：仅连消/多消后把已画曲线一起收回。</summary>
    public static void OnClearChainEnd(int totalCombo)
    {
        if (!ChapterUtil.IsChapter3) return;
        if (instance == null || !instance.active) return;
        if (!instance.retractArmed) return;
        instance.retractArmed = false;
        instance.BeginRetract();
    }

    void Activate()
    {
        if (!EnsureQuadAndCanvas()) return;
        active = true;
        retracting = false;
        retractArmed = false;
        strokes.Clear();
        ClearPixels();
        Upload();
        // 藏第一章视频板 / 静图板，只留 Quad3
        SetNamedQuadVisible("Quad", false);
        SetNamedQuadVisible("Quad2", false);
        SetQuadVisible(true);
        enabled = true;
    }

    void Deactivate()
    {
        active = false;
        retracting = false;
        retractArmed = false;
        strokes.Clear();
        if (canvas != null)
        {
            ClearPixels();
            Upload();
        }
        SetQuadVisible(false);
        // 离开第三章：把默认视频板还回去（具体黑底/雾林由气氛闸再刷）
        SetNamedQuadVisible("Quad", true);
    }

    void SpawnStroke()
    {
        if (!active && !EnsureQuadAndCanvas()) return;
        active = true;
        retracting = false;

        Vector2 start = RandomEdgeUv(out int startSide);
        Vector2 end = RandomOppositeEdgeUv(startSide);
        Vector2 c1 = RandomControl(start, end);
        Vector2 mid = Vector2.Lerp(start, end, 0.5f);
        Vector2 c2 = RandomControl(mid, end);

        var pts = new Vector2[Samples + 1];
        for (int i = 0; i <= Samples; i++)
            pts[i] = Cubic(start, c1, c2, end, i / (float)Samples);

        strokes.Add(new Stroke
        {
            pts = pts,
            color = Palette[Random.Range(0, Palette.Length)],
            progress = 0f,
            birth = Time.unscaledTime,
        });
    }

    void BeginRetract()
    {
        if (strokes.Count == 0) return;
        retracting = true;
        retractT = 0f;
        // 以当前最低进度为起点一起往回缩（通常都已画满）
        float minP = 1f;
        for (int i = 0; i < strokes.Count; i++)
            minP = Mathf.Min(minP, strokes[i].progress);
        retractFrom = Mathf.Clamp01(minP);
    }

    void Update()
    {
        if (!active || canvas == null) return;
        if (boundQuad == null || !boundQuad)
        {
            if (!EnsureQuadAndCanvas()) return;
        }

        float dt = Time.unscaledDeltaTime;
        bool dirty = false;

        if (retracting)
        {
            retractT += dt / RetractSeconds;
            float k = 1f - EaseInOutCubic(Mathf.Clamp01(retractT));
            float p = retractFrom * k;
            for (int i = 0; i < strokes.Count; i++)
            {
                var s = strokes[i];
                s.progress = p;
                strokes[i] = s;
            }
            dirty = true;
            if (retractT >= 1f)
            {
                strokes.Clear();
                retracting = false;
                ClearPixels();
                Upload();
                return;
            }
        }
        else
        {
            for (int i = 0; i < strokes.Count; i++)
            {
                var s = strokes[i];
                if (s.progress >= 1f) continue;
                float age = Time.unscaledTime - s.birth;
                s.progress = Mathf.Clamp01(EaseOutCubic(age / DrawSeconds));
                strokes[i] = s;
                dirty = true;
            }
        }

        if (!dirty && strokes.Count == 0) return;

        ClearPixels();
        for (int i = 0; i < strokes.Count; i++)
        {
            var s = strokes[i];
            if (s.progress <= 0.001f) continue;
            DrawStroke(s);
        }
        Upload();
    }

    void DrawStroke(Stroke s)
    {
        float endT = Mathf.Clamp01(s.progress);
        if (endT <= 0.001f) return;

        // 按弧长近似多采样，减少折线棱角
        int steps = Mathf.Max(8, Mathf.CeilToInt(endT * Samples * 2.5f));
        Vector2 prev = Sample(s.pts, 0f);
        for (int i = 1; i <= steps; i++)
        {
            float t = endT * (i / (float)steps);
            Vector2 cur = Sample(s.pts, t);
            DrawSoftSegment(prev, cur, s.color);
            prev = cur;
        }
    }

    Vector2 Sample(Vector2[] pts, float t)
    {
        float f = t * Samples;
        int i = Mathf.FloorToInt(f);
        int j = Mathf.Min(Samples, i + 1);
        float a = f - i;
        return Vector2.Lerp(pts[i], pts[j], a);
    }

    void DrawSoftSegment(Vector2 uvA, Vector2 uvB, Color32 col)
    {
        float x0 = uvA.x * (TexW - 1);
        float y0 = uvA.y * (TexH - 1);
        float x1 = uvB.x * (TexW - 1);
        float y1 = uvB.y * (TexH - 1);

        float dx = x1 - x0;
        float dy = y1 - y0;
        float len = Mathf.Sqrt(dx * dx + dy * dy);
        int steps = Mathf.Max(1, Mathf.CeilToInt(len));
        float inv = 1f / steps;
        float stampR = LineCoreRadius + LineSoftEdge;

        for (int i = 0; i <= steps; i++)
        {
            float t = i * inv;
            float px = x0 + dx * t;
            float py = y0 + dy * t;
            StampSoft(px, py, stampR, col);
        }
    }

    void StampSoft(float cx, float cy, float radius, Color32 col)
    {
        int minX = Mathf.Max(0, Mathf.FloorToInt(cx - radius - 1f));
        int maxX = Mathf.Min(TexW - 1, Mathf.CeilToInt(cx + radius + 1f));
        int minY = Mathf.Max(0, Mathf.FloorToInt(cy - radius - 1f));
        int maxY = Mathf.Min(TexH - 1, Mathf.CeilToInt(cy + radius + 1f));
        float softStart = LineCoreRadius;
        float softEnd = LineCoreRadius + LineSoftEdge;
        float softSpan = Mathf.Max(0.001f, softEnd - softStart);

        for (int y = minY; y <= maxY; y++)
        {
            float dy = y + 0.5f - cy;
            for (int x = minX; x <= maxX; x++)
            {
                float dx = x + 0.5f - cx;
                float dist = Mathf.Sqrt(dx * dx + dy * dy);
                if (dist >= softEnd) continue;

                float cover = dist <= softStart
                    ? 1f
                    : 1f - Mathf.Clamp01((dist - softStart) / softSpan);
                // smoothstep
                cover = cover * cover * (3f - 2f * cover);
                if (cover <= 0.004f) continue;
                BlendPixel(x, y, col, cover);
            }
        }
    }

    void BlendPixel(int x, int y, Color32 src, float alpha)
    {
        int i = y * TexW + x;
        Color32 dst = pixels[i];
        float a = Mathf.Clamp01(alpha);
        float inv = 1f - a;
        pixels[i] = new Color32(
            (byte)(src.r * a + dst.r * inv),
            (byte)(src.g * a + dst.g * inv),
            (byte)(src.b * a + dst.b * inv),
            255);
    }

    void ClearPixels()
    {
        for (int i = 0; i < pixels.Length; i++)
            pixels[i] = clearColor;
    }

    void Upload()
    {
        canvas.SetPixels32(pixels);
        canvas.Apply(false);
    }

    bool EnsureQuadAndCanvas()
    {
        if (boundQuad == null || !boundQuad)
            boundQuad = ResolveQuad3();
        if (boundQuad == null) return false;

        if (canvas == null)
        {
            canvas = new Texture2D(TexW, TexH, TextureFormat.RGBA32, false);
            canvas.name = "Chapter3CurveCanvas";
            canvas.wrapMode = TextureWrapMode.Clamp;
            canvas.filterMode = FilterMode.Bilinear;
            pixels = new Color32[TexW * TexH];
            // 深色底，不抢方块视觉
            clearColor = new Color32(22, 24, 32, 255);
            ClearPixels();
            Upload();
        }

        if (runtimeMat == null)
        {
            Shader sh = Shader.Find("Universal Render Pipeline/Unlit");
            if (sh == null) sh = Shader.Find("Unlit/Texture");
            if (sh == null) sh = Shader.Find("Sprites/Default");
            runtimeMat = new Material(sh);
            runtimeMat.name = "Chapter3CurveMat";
            if (runtimeMat.HasProperty("_BaseMap"))
                runtimeMat.SetTexture("_BaseMap", canvas);
            if (runtimeMat.HasProperty("_MainTex"))
                runtimeMat.SetTexture("_MainTex", canvas);
            if (runtimeMat.HasProperty("_BaseColor"))
                runtimeMat.SetColor("_BaseColor", Color.white);
            if (runtimeMat.HasProperty("_Color"))
                runtimeMat.SetColor("_Color", Color.white);
        }
        else
        {
            if (runtimeMat.HasProperty("_BaseMap"))
                runtimeMat.SetTexture("_BaseMap", canvas);
            if (runtimeMat.HasProperty("_MainTex"))
                runtimeMat.SetTexture("_MainTex", canvas);
        }

        boundQuad.sharedMaterial = runtimeMat;
        return true;
    }

    static MeshRenderer ResolveQuad3()
    {
        Camera cam = Camera.main;
        if (cam == null)
        {
            foreach (var c in Object.FindObjectsOfType<Camera>(true))
            {
                if (c != null && c.CompareTag("MainCamera"))
                {
                    cam = c;
                    break;
                }
            }
        }
        if (cam == null) return null;

        Transform t = FindChildNamed(cam.transform, QuadName);
        if (t == null)
        {
            Debug.LogWarning("[Chapter3CurveBackdrop] 主相机下找不到 Quad3");
            return null;
        }
        return t.GetComponent<MeshRenderer>();
    }

    static Transform FindChildNamed(Transform root, string name)
    {
        if (root == null) return null;
        Transform direct = root.Find(name);
        if (direct != null) return direct;
        for (int i = 0; i < root.childCount; i++)
        {
            Transform c = root.GetChild(i);
            if (c.name == name) return c;
            Transform nested = FindChildNamed(c, name);
            if (nested != null) return nested;
        }
        return null;
    }

    void SetQuadVisible(bool on)
    {
        if (boundQuad == null) boundQuad = ResolveQuad3();
        if (boundQuad == null) return;
        if (boundQuad.gameObject.activeSelf != on)
            boundQuad.gameObject.SetActive(on);
        boundQuad.enabled = on;
    }

    static void SetNamedQuadVisible(string name, bool on)
    {
        Camera cam = Camera.main;
        if (cam == null)
        {
            foreach (var c in Object.FindObjectsOfType<Camera>(true))
            {
                if (c != null && c.CompareTag("MainCamera"))
                {
                    cam = c;
                    break;
                }
            }
        }
        if (cam == null) return;

        Transform t = FindChildNamed(cam.transform, name);
        if (t == null) return;
        // 只动精确名为 Quad / Quad2 的节点，避免误伤 Quad3
        if (t.name != name) return;
        if (t.gameObject.activeSelf != on)
            t.gameObject.SetActive(on);
        var mr = t.GetComponent<MeshRenderer>();
        if (mr != null)
            mr.enabled = on;
    }

    /// <summary>0 上 / 1 右 / 2 下 / 3 左。</summary>
    static Vector2 RandomEdgeUv(out int side)
    {
        side = Random.Range(0, 4);
        return PointOnEdge(side);
    }

    /// <summary>对侧边界上的随机点（上↔下，左↔右）。</summary>
    static Vector2 RandomOppositeEdgeUv(int startSide)
    {
        int opposite = (startSide + 2) % 4;
        return PointOnEdge(opposite);
    }

    static Vector2 PointOnEdge(int side)
    {
        float m = 0.02f;
        if (side == 0) return new Vector2(Random.Range(m, 1f - m), 1f - m);
        if (side == 1) return new Vector2(1f - m, Random.Range(m, 1f - m));
        if (side == 2) return new Vector2(Random.Range(m, 1f - m), m);
        return new Vector2(m, Random.Range(m, 1f - m));
    }

    static Vector2 RandomControl(Vector2 start, Vector2 end)
    {
        Vector2 mid = (start + end) * 0.5f;
        Vector2 d = end - start;
        float len = d.magnitude;
        if (len < 0.001f) len = 0.001f;
        Vector2 n = new Vector2(-d.y, d.x) / len;
        float side = (Random.value < 0.5f ? -1f : 1f) * Random.Range(0.18f, 0.55f) * len;
        float along = Random.Range(-0.15f, 0.35f) * len;
        Vector2 p = mid + n * side + d.normalized * along;
        p.x = Mathf.Clamp(p.x, 0.02f, 0.98f);
        p.y = Mathf.Clamp(p.y, 0.02f, 0.98f);
        return p;
    }

    static Vector2 Cubic(Vector2 p0, Vector2 p1, Vector2 p2, Vector2 p3, float t)
    {
        float u = 1f - t;
        return u * u * u * p0
            + 3f * u * u * t * p1
            + 3f * u * t * t * p2
            + t * t * t * p3;
    }

    static float EaseOutCubic(float t)
    {
        float u = 1f - t;
        return 1f - u * u * u;
    }

    static float EaseInOutCubic(float t)
    {
        return t < 0.5f
            ? 4f * t * t * t
            : 1f - Mathf.Pow(-2f * t + 2f, 3f) / 2f;
    }

    void OnDestroy()
    {
        if (instance == this) instance = null;
        if (canvas != null) Destroy(canvas);
        if (runtimeMat != null) Destroy(runtimeMat);
    }
}
