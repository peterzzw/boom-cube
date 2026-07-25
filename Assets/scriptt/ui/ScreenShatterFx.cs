// SPDX-License-Identifier: MIT
// Copyright (c) 2026 boom-cube contributors
using System;
using System.Collections;
using System.Collections.Generic;
using DG.Tweening;
using UnityEngine;
using UnityEngine.UI;

/// <summary>
/// 全屏截帧后碎成方块飞散（引导结束 → 进第 2 关过渡用）。
/// </summary>
public class ScreenShatterFx : MonoBehaviour
{
    const int GridX = 10;
    const int GridY = 7;
    const float ShatterDuration = 1.15f;

    static ScreenShatterFx instance;

    public static void Play(Action onComplete)
    {
        if (instance == null)
        {
            var go = new GameObject("ScreenShatterFx");
            DontDestroyOnLoad(go);
            instance = go.AddComponent<ScreenShatterFx>();
        }
        instance.StartCoroutine(instance.Run(onComplete));
    }

    IEnumerator Run(Action onComplete)
    {
        yield return new WaitForEndOfFrame();

        int w = Screen.width;
        int h = Screen.height;
        if (w < 8 || h < 8)
        {
            onComplete?.Invoke();
            yield break;
        }

        var tex = new Texture2D(w, h, TextureFormat.RGB24, false);
        tex.ReadPixels(new Rect(0, 0, w, h), 0, 0);
        tex.Apply(false);

        var canvasGo = new GameObject("ShatterCanvas", typeof(RectTransform), typeof(Canvas), typeof(CanvasScaler));
        DontDestroyOnLoad(canvasGo);
        var canvas = canvasGo.GetComponent<Canvas>();
        canvas.renderMode = RenderMode.ScreenSpaceOverlay;
        canvas.sortingOrder = 32000;
        var scaler = canvasGo.GetComponent<CanvasScaler>();
        scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
        scaler.referenceResolution = new Vector2(1920, 1080);

        var root = canvasGo.GetComponent<RectTransform>();
        root.anchorMin = Vector2.zero;
        root.anchorMax = Vector2.one;
        root.offsetMin = Vector2.zero;
        root.offsetMax = Vector2.zero;

        // 黑底接住碎片空隙
        var bgGo = new GameObject("Black", typeof(RectTransform), typeof(CanvasRenderer), typeof(Image));
        bgGo.transform.SetParent(root, false);
        var bgRt = bgGo.GetComponent<RectTransform>();
        bgRt.anchorMin = Vector2.zero;
        bgRt.anchorMax = Vector2.one;
        bgRt.offsetMin = Vector2.zero;
        bgRt.offsetMax = Vector2.zero;
        bgGo.GetComponent<Image>().color = Color.black;
        bgGo.GetComponent<Image>().raycastTarget = true;

        float cellW = w / (float)GridX;
        float cellH = h / (float)GridY;
        var pieces = new List<RectTransform>(GridX * GridY);
        int seq = 0;

        for (int y = 0; y < GridY; y++)
        {
            for (int x = 0; x < GridX; x++)
            {
                int px = Mathf.FloorToInt(x * cellW);
                int py = Mathf.FloorToInt(y * cellH);
                int tw = Mathf.Max(1, Mathf.FloorToInt((x + 1) * cellW) - px);
                int th = Mathf.Max(1, Mathf.FloorToInt((y + 1) * cellH) - py);

                var pieceTex = new Texture2D(tw, th, TextureFormat.RGB24, false);
                pieceTex.SetPixels(tex.GetPixels(px, py, tw, th));
                pieceTex.Apply(false);
                pieceTex.filterMode = FilterMode.Bilinear;

                var go = new GameObject($"Piece_{x}_{y}", typeof(RectTransform), typeof(CanvasRenderer), typeof(RawImage));
                go.transform.SetParent(root, false);
                var rt = go.GetComponent<RectTransform>();
                rt.anchorMin = new Vector2(0f, 0f);
                rt.anchorMax = new Vector2(0f, 0f);
                rt.pivot = new Vector2(0.5f, 0.5f);
                // Screen 坐标 → Canvas 本地（以左下为原点）
                float lx = (px + tw * 0.5f) / w * 1920f;
                float ly = (py + th * 0.5f) / h * 1080f;
                rt.anchoredPosition = new Vector2(lx, ly);
                rt.sizeDelta = new Vector2(tw / (float)w * 1920f, th / (float)h * 1080f);

                var raw = go.GetComponent<RawImage>();
                raw.texture = pieceTex;
                raw.raycastTarget = false;

                pieces.Add(rt);

                float delay = seq * 0.008f;
                seq++;
                Vector2 fly = new Vector2(
                    UnityEngine.Random.Range(-900f, 900f),
                    UnityEngine.Random.Range(-700f, 200f));
                float rot = UnityEngine.Random.Range(-420f, 420f);
                float scale = UnityEngine.Random.Range(0.15f, 0.55f);

                var seqTw = DOTween.Sequence().SetUpdate(true);
                seqTw.AppendInterval(delay);
                seqTw.Append(rt.DOAnchorPos(rt.anchoredPosition + fly, ShatterDuration).SetEase(Ease.InQuad));
                seqTw.Join(rt.DOLocalRotate(new Vector3(0f, 0f, rot), ShatterDuration, RotateMode.FastBeyond360));
                seqTw.Join(rt.DOScale(scale, ShatterDuration).SetEase(Ease.InCubic));
                seqTw.Join(raw.DOFade(0f, ShatterDuration * 0.85f).SetDelay(ShatterDuration * 0.2f));
            }
        }

        Destroy(tex);
        yield return new WaitForSecondsRealtime(ShatterDuration + GridX * GridY * 0.008f + 0.15f);

        for (int i = 0; i < pieces.Count; i++)
        {
            if (pieces[i] == null) continue;
            var raw = pieces[i].GetComponent<RawImage>();
            if (raw != null && raw.texture != null)
                Destroy(raw.texture);
        }

        Destroy(canvasGo);
        onComplete?.Invoke();
    }
}
