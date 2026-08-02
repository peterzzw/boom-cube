// SPDX-License-Identifier: MIT
// Copyright (c) 2026 boom-cube contributors
using System;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

/// <summary>
/// 全屏截帧后按不规则三角碎片飞散（雾散射 demo 同款）。
/// </summary>
public class ScreenShatterFx : MonoBehaviour
{
    const int Cols = 14;
    const int Rows = 10;
    const float RefW = 1920f;
    const float RefH = 1080f;
    const float DefaultDuration = 1.85f;

    static ScreenShatterFx instance;

    public static void Play(Action onComplete, float duration = DefaultDuration)
    {
        if (instance == null)
        {
            var go = new GameObject("ScreenShatterFx");
            DontDestroyOnLoad(go);
            instance = go.AddComponent<ScreenShatterFx>();
        }
        instance.StartCoroutine(instance.Run(onComplete, Mathf.Max(0.5f, duration)));
    }

    IEnumerator Run(Action onComplete, float duration)
    {
        yield return new WaitForEndOfFrame();

        int sw = Screen.width;
        int sh = Screen.height;
        if (sw < 8 || sh < 8)
        {
            onComplete?.Invoke();
            yield break;
        }

        Texture2D snap;
        try
        {
            snap = ScreenCapture.CaptureScreenshotAsTexture();
        }
        catch (Exception e)
        {
            Debug.LogWarning("[ScreenShatterFx] 截屏失败: " + e.Message);
            onComplete?.Invoke();
            yield break;
        }

        if (snap == null || snap.width < 8)
        {
            onComplete?.Invoke();
            yield break;
        }

        var canvasGo = new GameObject("ShatterCanvas", typeof(RectTransform), typeof(Canvas), typeof(CanvasScaler));
        DontDestroyOnLoad(canvasGo);
        var canvas = canvasGo.GetComponent<Canvas>();
        canvas.renderMode = RenderMode.ScreenSpaceOverlay;
        canvas.sortingOrder = 32000;
        var scaler = canvasGo.GetComponent<CanvasScaler>();
        scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
        scaler.referenceResolution = new Vector2(RefW, RefH);
        scaler.matchWidthOrHeight = 0.5f;

        var root = canvasGo.GetComponent<RectTransform>();
        root.anchorMin = Vector2.zero;
        root.anchorMax = Vector2.one;
        root.offsetMin = Vector2.zero;
        root.offsetMax = Vector2.zero;

        // 黑底
        var bgGo = new GameObject("Black", typeof(RectTransform), typeof(CanvasRenderer), typeof(Image));
        bgGo.transform.SetParent(root, false);
        var bgRt = bgGo.GetComponent<RectTransform>();
        bgRt.anchorMin = Vector2.zero;
        bgRt.anchorMax = Vector2.one;
        bgRt.offsetMin = Vector2.zero;
        bgRt.offsetMax = Vector2.zero;
        bgGo.GetComponent<Image>().color = Color.black;
        bgGo.GetComponent<Image>().raycastTarget = true;

        // 未脱落区域：整屏底图
        var baseGo = new GameObject("BaseSnap", typeof(RectTransform), typeof(CanvasRenderer), typeof(RawImage));
        baseGo.transform.SetParent(root, false);
        var baseRt = baseGo.GetComponent<RectTransform>();
        baseRt.anchorMin = Vector2.zero;
        baseRt.anchorMax = Vector2.one;
        baseRt.offsetMin = Vector2.zero;
        baseRt.offsetMax = Vector2.zero;
        var baseRaw = baseGo.GetComponent<RawImage>();
        baseRaw.texture = snap;
        baseRaw.raycastTarget = false;
        baseRaw.color = Color.white;

        List<Shard> shards = BuildShards(RefW, RefH);
        var visuals = new List<ShardVisual>(shards.Count);
        var cutTris = new List<GameObject>(shards.Count);

        var cutRootGo = new GameObject("Cuts", typeof(RectTransform));
        cutRootGo.transform.SetParent(baseGo.transform, false);
        var cutRoot = cutRootGo.GetComponent<RectTransform>();
        cutRoot.anchorMin = Vector2.zero;
        cutRoot.anchorMax = Vector2.one;
        cutRoot.offsetMin = Vector2.zero;
        cutRoot.offsetMax = Vector2.zero;

        for (int i = 0; i < shards.Count; i++)
        {
            Shard s = shards[i];
            float rad = Mathf.Max(
                Vector2.Distance(s.p0, s.center),
                Vector2.Distance(s.p1, s.center),
                Vector2.Distance(s.p2, s.center)) + 8f;

            // 飞散碎片
            var go = new GameObject("Shard_" + i, typeof(RectTransform), typeof(CanvasRenderer), typeof(ShatterTriGraphic));
            go.transform.SetParent(root, false);
            var rt = go.GetComponent<RectTransform>();
            rt.anchorMin = new Vector2(0f, 0f);
            rt.anchorMax = new Vector2(0f, 0f);
            rt.pivot = new Vector2(0.5f, 0.5f);
            rt.sizeDelta = new Vector2(rad * 2f, rad * 2f);
            rt.anchoredPosition = s.center;
            rt.localEulerAngles = Vector3.zero;
            rt.localScale = Vector3.one;

            var tri = go.GetComponent<ShatterTriGraphic>();
            tri.raycastTarget = false;
            tri.color = Color.white;
            tri.Setup(snap,
                s.p0 - s.center, s.p1 - s.center, s.p2 - s.center,
                new Vector2(s.p0.x / RefW, s.p0.y / RefH),
                new Vector2(s.p1.x / RefW, s.p1.y / RefH),
                new Vector2(s.p2.x / RefW, s.p2.y / RefH));
            go.SetActive(false);

            visuals.Add(new ShardVisual { data = s, rt = rt, graphic = tri, go = go });

            // 底图挖洞
            var cutGo = new GameObject("Cut_" + i, typeof(RectTransform), typeof(CanvasRenderer), typeof(ShatterTriGraphic));
            cutGo.transform.SetParent(cutRoot, false);
            var crt = cutGo.GetComponent<RectTransform>();
            crt.anchorMin = new Vector2(0f, 0f);
            crt.anchorMax = new Vector2(0f, 0f);
            crt.pivot = new Vector2(0.5f, 0.5f);
            crt.sizeDelta = new Vector2(rad * 2f, rad * 2f);
            crt.anchoredPosition = s.center;
            var ctri = cutGo.GetComponent<ShatterTriGraphic>();
            ctri.raycastTarget = false;
            ctri.color = Color.black;
            ctri.SetupSolid(s.p0 - s.center, s.p1 - s.center, s.p2 - s.center);
            cutGo.SetActive(false);
            cutTris.Add(cutGo);
        }

        float t = 0f;
        while (t < duration)
        {
            t += Time.unscaledDeltaTime;
            float u = Mathf.Clamp01(t / duration);
            float fadeOutStart = 0.88f;
            float fade = u < fadeOutStart ? 1f : 1f - (u - fadeOutStart) / (1f - fadeOutStart);

            for (int i = 0; i < visuals.Count; i++)
            {
                ShardVisual v = visuals[i];
                Shard s = v.data;
                float local = Mathf.Clamp01((u - s.delay) / s.fallDur);
                if (local <= 0f)
                    continue;

                if (!v.go.activeSelf)
                {
                    v.go.SetActive(true);
                    cutTris[i].SetActive(true);
                }

                float e = EaseOutCubic(local);
                float ox = s.vx * e;
                float oy = s.vy * e + 160f * e * e;
                float rot = (s.rot + s.spin * e) * Mathf.Rad2Deg;
                float shrink = 1f - 0.04f * e;

                v.rt.anchoredPosition = s.center + new Vector2(ox, oy);
                v.rt.localEulerAngles = new Vector3(0f, 0f, rot);
                v.rt.localScale = new Vector3(shrink, shrink, 1f);
                var c = v.graphic.color;
                c.a = fade;
                v.graphic.color = c;
            }

            yield return null;
        }

        Destroy(snap);
        Destroy(canvasGo);
        onComplete?.Invoke();
    }

    static float EaseOutCubic(float x)
    {
        float inv = 1f - x;
        return 1f - inv * inv * inv;
    }

    static List<Shard> BuildShards(float w, float h)
    {
        int cols = Cols;
        int rows = Rows;
        var pts = new Vector2[(rows + 1) * (cols + 1)];
        for (int j = 0; j <= rows; j++)
        {
            for (int i = 0; i <= cols; i++)
            {
                bool edgeX = i == 0 || i == cols;
                bool edgeY = j == 0 || j == rows;
                float x = (i / (float)cols) * w + (edgeX ? 0f : (UnityEngine.Random.value - 0.5f) * (w / cols) * 0.95f);
                float y = (j / (float)rows) * h + (edgeY ? 0f : (UnityEngine.Random.value - 0.5f) * (h / rows) * 0.95f);
                pts[j * (cols + 1) + i] = new Vector2(x, y);
            }
        }

        float cx = w * 0.5f;
        float cy = h * 0.5f;
        float originX = w * (0.3f + UnityEngine.Random.value * 0.4f);
        float originY = h * (0.3f + UnityEngine.Random.value * 0.4f);
        var shards = new List<Shard>(cols * rows * 2);

        void Push(Vector2 a, Vector2 b, Vector2 c)
        {
            Vector2 center = (a + b + c) / 3f;
            Vector2 d = center - new Vector2(cx, cy);
            float dist = d.magnitude + 1f;
            Vector2 n = d / dist;
            float burst = 0.65f + UnityEngine.Random.value * 1.05f;
            float orderDist = Vector2.Distance(center, new Vector2(originX, originY))
                              + UnityEngine.Random.value * Mathf.Min(w, h) * 0.04f;
            shards.Add(new Shard
            {
                p0 = a,
                p1 = b,
                p2 = c,
                center = center,
                vx = n.x * burst * (110f + UnityEngine.Random.value * 260f),
                vy = n.y * burst * (110f + UnityEngine.Random.value * 260f) + (60f + UnityEngine.Random.value * 140f),
                rot = (UnityEngine.Random.value - 0.5f) * 0.9f,
                spin = (UnityEngine.Random.value - 0.5f) * 3.6f,
                orderDist = orderDist,
                delay = 0f,
                fallDur = 0.18f + UnityEngine.Random.value * 0.1f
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
                if (UnityEngine.Random.value < 0.55f)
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

        shards.Sort((x, y) => x.orderDist.CompareTo(y.orderDist));
        int n = Mathf.Max(1, shards.Count - 1);
        const float staggerEnd = 0.78f;
        for (int i = 0; i < shards.Count; i++)
        {
            Shard s = shards[i];
            s.delay = (i / (float)n) * staggerEnd;
            shards[i] = s;
        }

        return shards;
    }

    struct Shard
    {
        public Vector2 p0, p1, p2;
        public Vector2 center;
        public float vx, vy;
        public float rot, spin;
        public float orderDist;
        public float delay;
        public float fallDur;
    }

    struct ShardVisual
    {
        public Shard data;
        public RectTransform rt;
        public ShatterTriGraphic graphic;
        public GameObject go;
    }
}
