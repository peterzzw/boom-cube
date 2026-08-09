// SPDX-License-Identifier: MIT
// Copyright (c) 2026 boom-cube contributors
using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// 第三章相机下 Quad3：消除时从边缘画到对侧屏幕边界的随机曲线；
/// 普通消除线留在画面上；仅连消/多消后，已画曲线在链结束时一起收回。
/// CPU 软画到纹理：线段 SDF 抗锯齿；静止不重绘；伸长只补画新增段。
/// 不改场景 YAML，运行时按名字查找 Quad3。
/// </summary>
public class Chapter3CurveBackdrop : MonoBehaviour
{
    const string QuadName = "Quad3";
    const int TexW = 1280;
    const int TexH = 720;
    const int Samples = 72;
    const float DrawSeconds = 0.52f;
    const float RetractSeconds = 0.8f;
    /// <summary>线芯半径（像素）；外沿软边做抗锯齿。</summary>
    const float LineCoreRadius = 1.6f;
    const float LineSoftEdge = 2.4f;

    static Chapter3CurveBackdrop instance;

    MeshRenderer boundQuad;
    Material runtimeMat;
    Texture2D canvas;
    Color32[] pixels;
    Color32[] clearTemplate;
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
        public float drawn; // 已写入纹理的进度，用于增量绘制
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

        // 打断收回时纹理已是半截状态，需整幅重画
        bool needFullRebuild = retracting;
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
            drawn = 0f,
            birth = Time.unscaledTime,
        });

        if (needFullRebuild)
            RebuildAllStrokesToProgress();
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

        if (retracting)
        {
            retractT += dt / RetractSeconds;
            float k = 1f - EaseInOutCubic(Mathf.Clamp01(retractT));
            float p = retractFrom * k;
            for (int i = 0; i < strokes.Count; i++)
            {
                var s = strokes[i];
                s.progress = p;
                s.drawn = p;
                strokes[i] = s;
            }

            if (retractT >= 1f)
            {
                strokes.Clear();
                retracting = false;
                ClearPixels();
                Upload();
                return;
            }

            // 收回必须整幅重画（进度变短，无法增量擦除）
            RebuildAllStrokesToProgress();
            return;
        }

        bool grew = false;
        for (int i = 0; i < strokes.Count; i++)
        {
            var s = strokes[i];
            if (s.progress >= 1f)
            {
                if (s.drawn < s.progress)
                {
                    DrawStrokeRange(s, s.drawn, 1f);
                    s.drawn = 1f;
                    strokes[i] = s;
                    grew = true;
                }
                continue;
            }

            float age = Time.unscaledTime - s.birth;
            float next = Mathf.Clamp01(EaseOutCubic(age / DrawSeconds));
            if (next <= s.drawn + 0.0005f)
            {
                s.progress = next;
                strokes[i] = s;
                continue;
            }

            DrawStrokeRange(s, s.drawn, next);
            s.progress = next;
            s.drawn = next;
            strokes[i] = s;
            grew = true;
        }

        // 关键修复：线画满后不再每帧清屏重绘 + 上传（此前消两次就持续卡死）
        if (grew)
            Upload();
    }

    void RebuildAllStrokesToProgress()
    {
        ClearPixels();
        for (int i = 0; i < strokes.Count; i++)
        {
            var s = strokes[i];
            if (s.progress <= 0.001f)
            {
                s.drawn = 0f;
                strokes[i] = s;
                continue;
            }
            DrawStrokeRange(s, 0f, s.progress);
            s.drawn = s.progress;
            strokes[i] = s;
        }
        Upload();
    }

    void DrawStrokeRange(Stroke s, float fromT, float toT)
    {
        fromT = Mathf.Clamp01(fromT);
        toT = Mathf.Clamp01(toT);
        if (toT <= fromT + 0.0005f) return;

        float span = toT - fromT;
        int steps = Mathf.Max(2, Mathf.CeilToInt(span * Samples * 2.2f));
        Vector2 prev = Sample(s.pts, fromT);
        for (int i = 1; i <= steps; i++)
        {
            float t = fromT + span * (i / (float)steps);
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

    /// <summary>按线段距离场铺软边，避免圆章叠加产生的锯齿/断点。</summary>
    void DrawSoftSegment(Vector2 uvA, Vector2 uvB, Color32 col)
    {
        float x0 = uvA.x * (TexW - 1);
        float y0 = uvA.y * (TexH - 1);
        float x1 = uvB.x * (TexW - 1);
        float y1 = uvB.y * (TexH - 1);

        float dx = x1 - x0;
        float dy = y1 - y0;
        float lenSq = dx * dx + dy * dy;
        float pad = LineCoreRadius + LineSoftEdge + 1.25f;

        int minX = Mathf.Max(0, Mathf.FloorToInt(Mathf.Min(x0, x1) - pad));
        int maxX = Mathf.Min(TexW - 1, Mathf.CeilToInt(Mathf.Max(x0, x1) + pad));
        int minY = Mathf.Max(0, Mathf.FloorToInt(Mathf.Min(y0, y1) - pad));
        int maxY = Mathf.Min(TexH - 1, Mathf.CeilToInt(Mathf.Max(y0, y1) + pad));

        float softStart = LineCoreRadius;
        float softEnd = LineCoreRadius + LineSoftEdge;
        float softEndSq = softEnd * softEnd;
        float softStartSq = softStart * softStart;
        float softSpan = Mathf.Max(0.001f, softEnd - softStart);

        for (int y = minY; y <= maxY; y++)
        {
            float py = y + 0.5f - y0;
            for (int x = minX; x <= maxX; x++)
            {
                float px = x + 0.5f - x0;
                float t = 0f;
                if (lenSq > 1e-6f)
                    t = Mathf.Clamp01((px * dx + py * dy) / lenSq);

                float qx = px - dx * t;
                float qy = py - dy * t;
                float distSq = qx * qx + qy * qy;
                if (distSq >= softEndSq) continue;

                float cover;
                if (distSq <= softStartSq)
                {
                    cover = 1f;
                }
                else
                {
                    float dist = Mathf.Sqrt(distSq);
                    cover = 1f - Mathf.Clamp01((dist - softStart) / softSpan);
                    cover = cover * cover * (3f - 2f * cover);
                }
                if (cover <= 0.004f) continue;
                BlendPixelMax(x, y, col, cover);
            }
        }
    }

    /// <summary>同色叠画取更大覆盖，避免软边被反复混合变脏/变硬。</summary>
    void BlendPixelMax(int x, int y, Color32 src, float cover)
    {
        int i = y * TexW + x;
        Color32 dst = pixels[i];

        // 已是清空色：直接按 cover 写
        if (dst.r == clearColor.r && dst.g == clearColor.g && dst.b == clearColor.b)
        {
            int alpha = Mathf.Clamp(Mathf.RoundToInt(cover * 255f), 0, 255);
            if (alpha <= 0) return;
            int inv = 255 - alpha;
            pixels[i] = new Color32(
                (byte)((src.r * alpha + clearColor.r * inv) / 255),
                (byte)((src.g * alpha + clearColor.g * inv) / 255),
                (byte)((src.b * alpha + clearColor.b * inv) / 255),
                255);
            return;
        }

        // 估现有覆盖（相对清空色），取 max 后再合成
        float existing = ApproxCover(dst, src);
        float merged = Mathf.Max(existing, cover);
        if (merged <= 0.004f) return;
        int ia = Mathf.Clamp(Mathf.RoundToInt(merged * 255f), 0, 255);
        int invA = 255 - ia;
        pixels[i] = new Color32(
            (byte)((src.r * ia + clearColor.r * invA) / 255),
            (byte)((src.g * ia + clearColor.g * invA) / 255),
            (byte)((src.b * ia + clearColor.b * invA) / 255),
            255);
    }

    float ApproxCover(Color32 dst, Color32 src)
    {
        // 用与线色通道差最大的一维估覆盖，避免软边被 over 混合啃掉
        int best = 0;
        int span = Mathf.Max(1, Mathf.Abs(src.r - clearColor.r));
        best = Mathf.Max(best, Mathf.Abs(dst.r - clearColor.r) * 255 / span);
        span = Mathf.Max(1, Mathf.Abs(src.g - clearColor.g));
        best = Mathf.Max(best, Mathf.Abs(dst.g - clearColor.g) * 255 / span);
        span = Mathf.Max(1, Mathf.Abs(src.b - clearColor.b));
        best = Mathf.Max(best, Mathf.Abs(dst.b - clearColor.b) * 255 / span);
        return Mathf.Clamp01(best / 255f);
    }

    void ClearPixels()
    {
        if (clearTemplate != null && clearTemplate.Length == pixels.Length)
            System.Array.Copy(clearTemplate, pixels, pixels.Length);
        else
        {
            for (int i = 0; i < pixels.Length; i++)
                pixels[i] = clearColor;
        }
    }

    void Upload()
    {
        canvas.SetPixels32(pixels);
        canvas.Apply(false, false);
    }

    bool EnsureQuadAndCanvas()
    {
        if (boundQuad == null || !boundQuad)
            boundQuad = ResolveQuad3();
        if (boundQuad == null) return false;

        if (canvas != null && (canvas.width != TexW || canvas.height != TexH))
        {
            Destroy(canvas);
            canvas = null;
            pixels = null;
            clearTemplate = null;
        }

        if (canvas == null)
        {
            canvas = new Texture2D(TexW, TexH, TextureFormat.RGBA32, false);
            canvas.name = "Chapter3CurveCanvas";
            canvas.wrapMode = TextureWrapMode.Clamp;
            canvas.filterMode = FilterMode.Bilinear;
            pixels = new Color32[TexW * TexH];
            // 深色底，不抢方块视觉
            clearColor = new Color32(22, 24, 32, 255);
            clearTemplate = new Color32[TexW * TexH];
            for (int i = 0; i < clearTemplate.Length; i++)
                clearTemplate[i] = clearColor;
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
