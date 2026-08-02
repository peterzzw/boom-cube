// SPDX-License-Identifier: MIT
// Copyright (c) 2026 boom-cube contributors
using System;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// 背景片碎成玻璃：石子砸中心 → 裂纹由中心扩散 → 整板向外炸开。
/// </summary>
public class BackgroundQuadShatterFx : MonoBehaviour
{
    const int Cols = 16;
    const int Rows = 11;
    /// <summary>整体碎裂偏快，像玻璃爆开。</summary>
    const float DefaultDuration = 1.35f;
    /// <summary>冲击波从中心传到边缘的时间占比（越小越「整体一下碎」）。</summary>
    const float ShockwaveSpan = 0.22f;

    static BackgroundQuadShatterFx instance;

    public static void Play(Action onComplete, float duration = DefaultDuration, Texture forceTexture = null)
    {
        if (instance == null)
        {
            var go = new GameObject("BackgroundQuadShatterFx");
            DontDestroyOnLoad(go);
            instance = go.AddComponent<BackgroundQuadShatterFx>();
        }
        instance.StartCoroutine(instance.Run(onComplete, Mathf.Max(0.6f, duration), forceTexture));
    }

    IEnumerator Run(Action onComplete, float duration, Texture forceTexture)
    {
        MeshRenderer quad = ResolveQuad();
        if (quad == null)
        {
            Debug.LogError("[BackgroundQuadShatterFx] 找不到相机下背景 Quad");
            onComplete?.Invoke();
            yield break;
        }

        ClearFogScatterVideo.PausePlaybackKeepVisible();

        Texture srcTex = forceTexture;
        if (srcTex == null)
            srcTex = ResolveTexture(quad);
        if (srcTex == null)
        {
            Debug.LogError("[BackgroundQuadShatterFx] Quad 无贴图");
            onComplete?.Invoke();
            yield break;
        }

        Material srcMat = quad.material;
        Material shardMat;
        if (srcMat != null)
        {
            shardMat = new Material(srcMat);
            if (shardMat.HasProperty("_BaseMap")) shardMat.SetTexture("_BaseMap", srcTex);
            if (shardMat.HasProperty("_MainTex")) shardMat.SetTexture("_MainTex", srcTex);
            shardMat.mainTexture = srcTex;
        }
        else
        {
            Shader sh = Shader.Find("Custom/UnlitTextureNoFog");
            if (sh == null) sh = Shader.Find("Universal Render Pipeline/Unlit");
            if (sh == null) sh = Shader.Find("Unlit/Texture");
            shardMat = new Material(sh);
            if (shardMat.HasProperty("_BaseMap")) shardMat.SetTexture("_BaseMap", srcTex);
            if (shardMat.HasProperty("_MainTex")) shardMat.SetTexture("_MainTex", srcTex);
        }
        shardMat.name = "QuadShatter_Runtime";
        if (shardMat.HasProperty("_BaseColor")) shardMat.SetColor("_BaseColor", Color.white);
        if (shardMat.HasProperty("_Color")) shardMat.SetColor("_Color", Color.white);

        Transform qt = quad.transform;
        var root = new GameObject("QuadShatterRoot");
        root.transform.SetParent(qt.parent, false);
        root.transform.SetPositionAndRotation(qt.position, qt.rotation);
        root.transform.localScale = qt.localScale;

        var blackGo = GameObject.CreatePrimitive(PrimitiveType.Quad);
        blackGo.name = "BlackBehind";
        var col = blackGo.GetComponent<Collider>();
        if (col != null) Destroy(col);
        blackGo.transform.SetParent(root.transform, false);
        blackGo.transform.localPosition = new Vector3(0f, 0f, 0.02f);
        blackGo.transform.localRotation = Quaternion.identity;
        blackGo.transform.localScale = Vector3.one * 1.02f;
        var blackMr = blackGo.GetComponent<MeshRenderer>();
        var blackMat = new Material(shardMat);
        if (blackMat.HasProperty("_BaseColor")) blackMat.SetColor("_BaseColor", Color.black);
        if (blackMat.HasProperty("_Color")) blackMat.SetColor("_Color", Color.black);
        if (blackMat.HasProperty("_BaseMap")) blackMat.SetTexture("_BaseMap", Texture2D.blackTexture);
        if (blackMat.HasProperty("_MainTex")) blackMat.SetTexture("_MainTex", Texture2D.blackTexture);
        blackMr.sharedMaterial = blackMat;
        blackMr.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
        blackMr.receiveShadows = false;

        List<Shard> shards = BuildGlassShards();
        var visuals = new List<ShardVisual>(shards.Count);
        var meshes = new List<Mesh>(shards.Count);

        for (int i = 0; i < shards.Count; i++)
        {
            Shard s = shards[i];
            var go = new GameObject("Shard_" + i);
            go.transform.SetParent(root.transform, false);
            go.transform.localPosition = s.center;
            go.transform.localRotation = Quaternion.identity;
            go.transform.localScale = Vector3.one;

            Mesh mesh = BuildTriMesh(
                s.p0 - s.center, s.p1 - s.center, s.p2 - s.center,
                s.uv0, s.uv1, s.uv2);
            meshes.Add(mesh);

            var mf = go.AddComponent<MeshFilter>();
            mf.sharedMesh = mesh;
            var mr = go.AddComponent<MeshRenderer>();
            mr.sharedMaterial = shardMat;
            mr.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            mr.receiveShadows = false;
            mr.lightProbeUsage = UnityEngine.Rendering.LightProbeUsage.Off;
            mr.reflectionProbeUsage = UnityEngine.Rendering.ReflectionProbeUsage.Off;

            visuals.Add(new ShardVisual { data = s, t = go.transform });
        }

        quad.enabled = false;
        yield return null;

        // 极短「砸中」停顿，然后整板炸开
        float impactHold = 0.06f;
        float explodeDur = Mathf.Max(0.4f, duration - impactHold);
        float holdT = 0f;
        while (holdT < impactHold)
        {
            holdT += Time.unscaledDeltaTime;
            float punch = 1f + 0.012f * Mathf.Sin(holdT / impactHold * Mathf.PI);
            root.transform.localScale = qt.localScale * punch;
            yield return null;
        }
        root.transform.localScale = qt.localScale;

        float t = 0f;
        while (t < explodeDur)
        {
            t += Time.unscaledDeltaTime;
            float u = Mathf.Clamp01(t / explodeDur);

            for (int i = 0; i < visuals.Count; i++)
            {
                ShardVisual v = visuals[i];
                Shard s = v.data;
                float local = Mathf.Clamp01((u - s.delay) / s.fallDur);
                // 玻璃：先猛冲再减速
                float e = EaseOutQuart(local);

                Vector3 offset = new Vector3(
                    s.vx * e,
                    s.vy * e + 0.55f * e * e,
                    s.vz * e);
                float rotZ = (s.rot + s.spin * e) * Mathf.Rad2Deg;
                // 玻璃片略张开缝，别整体缩没
                float gap = 1f + 0.04f * e;
                float shrink = Mathf.Lerp(1f, 0.92f, e);

                v.t.localPosition = s.center + offset;
                v.t.localRotation = Quaternion.Euler(
                    s.spinX * e * Mathf.Rad2Deg,
                    rotZ,
                    s.spinZ * e * Mathf.Rad2Deg);
                v.t.localScale = new Vector3(shrink * gap, shrink * gap, 1f);
            }

            yield return null;
        }

        for (int i = 0; i < meshes.Count; i++)
        {
            if (meshes[i] != null) Destroy(meshes[i]);
        }
        Destroy(root);
        Destroy(shardMat);
        Destroy(blackMat);
        if (quad != null)
            quad.enabled = false;

        onComplete?.Invoke();
    }

    static MeshRenderer ResolveQuad()
    {
        MeshRenderer q = ClearFogScatterVideo.TryGetBackdropQuad();
        if (q != null) return q;

        Camera cam = Camera.main;
        if (cam == null)
        {
            var cams = FindObjectsOfType<Camera>();
            for (int i = 0; i < cams.Length; i++)
            {
                if (cams[i] != null && cams[i].CompareTag("MainCamera"))
                {
                    cam = cams[i];
                    break;
                }
            }
        }
        if (cam == null) return null;

        var fit = cam.GetComponentInChildren<FitQuadToCamera>(true);
        if (fit != null)
        {
            var mr = fit.GetComponent<MeshRenderer>();
            if (mr != null) return mr;
        }

        var t = cam.transform.Find("Quad");
        return t != null ? t.GetComponent<MeshRenderer>() : null;
    }

    static Texture ResolveTexture(MeshRenderer quad)
    {
        Texture t = ClearFogScatterVideo.TryGetBackdropTexture();
        if (t != null) return t;
        if (quad == null || quad.sharedMaterial == null) return null;
        Material m = quad.material;
        if (m.HasProperty("_BaseMap")) t = m.GetTexture("_BaseMap");
        if (t == null && m.HasProperty("_MainTex")) t = m.GetTexture("_MainTex");
        if (t == null) t = m.mainTexture;
        return t;
    }

    static Mesh BuildTriMesh(Vector3 a, Vector3 b, Vector3 c, Vector2 uva, Vector2 uvb, Vector2 uvc)
    {
        var mesh = new Mesh { name = "GlassShardTri" };
        mesh.SetVertices(new List<Vector3> { a, b, c });
        mesh.SetTriangles(new[] { 0, 1, 2, 0, 2, 1 }, 0);
        mesh.SetUVs(0, new List<Vector2> { uva, uvb, uvc });
        mesh.RecalculateBounds();
        return mesh;
    }

    static float EaseOutQuart(float x)
    {
        float inv = 1f - x;
        return 1f - inv * inv * inv * inv;
    }

    /// <summary>中心撞击点 + 放射状不规则三角，延迟按离中心距离（冲击波）。</summary>
    static List<Shard> BuildGlassShards()
    {
        int cols = Cols;
        int rows = Rows;
        // 石子砸在正中（略抖一点更自然）
        Vector2 impact = new Vector2(
            0.5f + (UnityEngine.Random.value - 0.5f) * 0.06f,
            0.5f + (UnityEngine.Random.value - 0.5f) * 0.06f);

        var pts = new Vector2[(rows + 1) * (cols + 1)];
        for (int j = 0; j <= rows; j++)
        {
            for (int i = 0; i <= cols; i++)
            {
                bool edgeX = i == 0 || i == cols;
                bool edgeY = j == 0 || j == rows;
                float u = i / (float)cols;
                float v = j / (float)rows;

                // 靠中心抖动更大，裂纹从撞击点撕开；边缘锁死
                if (!edgeX || !edgeY)
                {
                    Vector2 p = new Vector2(u, v);
                    float toHit = Vector2.Distance(p, impact);
                    float jitter = Mathf.Lerp(0.55f, 0.12f, Mathf.Clamp01(toHit * 1.6f));
                    if (!edgeX)
                        u += (UnityEngine.Random.value - 0.5f) * (1f / cols) * (0.85f + jitter);
                    if (!edgeY)
                        v += (UnityEngine.Random.value - 0.5f) * (1f / rows) * (0.85f + jitter);
                }

                pts[j * (cols + 1) + i] = new Vector2(Mathf.Clamp01(u), Mathf.Clamp01(v));
            }
        }

        var shards = new List<Shard>(cols * rows * 2);
        float maxDist = 0.01f;

        void Push(Vector2 ua, Vector2 ub, Vector2 uc)
        {
            Vector3 a = UvToLocal(ua);
            Vector3 b = UvToLocal(ub);
            Vector3 c = UvToLocal(uc);
            Vector3 center = (a + b + c) / 3f;
            Vector2 cuv = (ua + ub + uc) / 3f;

            Vector2 fromHit = cuv - impact;
            float dist = fromHit.magnitude;
            if (dist > maxDist) maxDist = dist;

            Vector2 n = dist > 1e-4f ? fromHit / dist : new Vector2(
                UnityEngine.Random.value - 0.5f, UnityEngine.Random.value - 0.5f).normalized;

            // 径向爆开：越靠外飞得越远；中心也有一股冲量
            float radial = 1.15f + dist * 2.4f + UnityEngine.Random.value * 0.55f;
            float tangential = (UnityEngine.Random.value - 0.5f) * 0.45f;
            Vector2 perp = new Vector2(-n.y, n.x);

            shards.Add(new Shard
            {
                p0 = a,
                p1 = b,
                p2 = c,
                uv0 = ua,
                uv1 = ub,
                uv2 = uc,
                center = center,
                vx = n.x * radial + perp.x * tangential,
                vy = n.y * radial + perp.y * tangential - 0.05f,
                // 朝相机飞出，像玻璃片弹向观众
                vz = -(0.55f + UnityEngine.Random.value * 1.1f + (1f - dist) * 0.35f),
                rot = (UnityEngine.Random.value - 0.5f) * 1.2f,
                spin = (UnityEngine.Random.value - 0.5f) * 5.5f,
                spinX = (UnityEngine.Random.value - 0.5f) * 4.5f,
                spinZ = (UnityEngine.Random.value - 0.5f) * 4.5f,
                orderDist = dist,
                delay = 0f,
                fallDur = 0.32f + UnityEngine.Random.value * 0.22f
            });
        }

        for (int j = 0; j < rows; j++)
        {
            for (int i = 0; i < cols; i++)
            {
                int i0 = j * (cols + 1) + i;
                Vector2 a = pts[i0];
                Vector2 b = pts[i0 + 1];
                Vector2 c = pts[i0 + cols + 2];
                Vector2 d = pts[i0 + cols + 1];
                // 随机对角线，碎成尖锐三角玻璃片
                if (UnityEngine.Random.value < 0.5f)
                {
                    Push(a, b, c);
                    Push(a, c, d);
                }
                else
                {
                    Push(a, b, d);
                    Push(b, c, d);
                }
            }
        }

        // 冲击波：中心先动，很快传到边缘 → 读起来像整体一下碎
        for (int i = 0; i < shards.Count; i++)
        {
            Shard s = shards[i];
            float norm = Mathf.Clamp01(s.orderDist / Mathf.Max(0.01f, maxDist));
            s.delay = norm * ShockwaveSpan + UnityEngine.Random.value * 0.03f;
            shards[i] = s;
        }

        return shards;
    }

    static Vector3 UvToLocal(Vector2 uv) => new Vector3(uv.x - 0.5f, uv.y - 0.5f, 0f);

    struct Shard
    {
        public Vector3 p0, p1, p2;
        public Vector2 uv0, uv1, uv2;
        public Vector3 center;
        public float vx, vy, vz;
        public float rot, spin, spinX, spinZ;
        public float orderDist;
        public float delay;
        public float fallDur;
    }

    struct ShardVisual
    {
        public Shard data;
        public Transform t;
    }
}
