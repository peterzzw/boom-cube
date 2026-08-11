// SPDX-License-Identifier: MIT
// Copyright (c) 2026 boom-cube contributors
using DG.Tweening;
using UnityEngine;
using UnityEngine.UI;

/// <summary>
/// 第三章全局崩塌：屏幕色带从上往下铺满随机色，到底时轻微回弹，再淡出。
/// 其它章节不触发。运行时 Overlay，不改场景。
/// </summary>
public class CollapseColorWashFx : MonoBehaviour
{
    const string TweenId = "CollapseColorWash";
    const string RootName = "CollapseColorWash_KeepAlive";
    const float DropSeconds = 0.58f;
    const float FadeSeconds = 0.42f;
    const float PeakAlpha = 0.52f;
    const float SoftBand = 0.22f;

    static CollapseColorWashFx instance;

    Canvas canvas;
    CanvasGroup group;
    RectTransform washRt;
    Image washImage;
    Sequence playing;

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
    static void Bootstrap()
    {
        Ensure();
    }

    static CollapseColorWashFx Ensure()
    {
        if (instance != null) return instance;
        var go = new GameObject("CollapseColorWashFx");
        DontDestroyOnLoad(go);
        instance = go.AddComponent<CollapseColorWashFx>();
        return instance;
    }

    /// <summary>崩塌下落开始时调用（仅第三章）。</summary>
    public static void Play()
    {
        if (!ChapterUtil.IsChapter3)
            return;
        Ensure().PlayInternal();
    }

    void PlayInternal()
    {
        EnsureUi();
        DOTween.Kill(TweenId);
        if (playing != null && playing.IsActive())
            playing.Kill();

        Color tint = PickColor();
        tint.a = 1f;
        washImage.color = tint;
        group.alpha = PeakAlpha;
        group.blocksRaycasts = false;
        canvas.enabled = true;
        gameObject.SetActive(true);

        float screenH = ResolveScreenHeight();
        washRt.SetSizeWithCurrentAnchors(RectTransform.Axis.Vertical, 0f);

        // 落下：OutBounce 到底后微微回弹再贴住
        playing = DOTween.Sequence().SetId(TweenId).SetUpdate(true);
        playing.Append(
            DOTween.To(
                    () => washRt.rect.height,
                    h => washRt.SetSizeWithCurrentAnchors(RectTransform.Axis.Vertical, h),
                    screenH,
                    DropSeconds)
                .SetEase(Ease.OutBounce));
        playing.AppendInterval(0.06f);
        playing.Append(group.DOFade(0f, FadeSeconds).SetEase(Ease.InQuad));
        playing.OnComplete(() =>
        {
            washRt.SetSizeWithCurrentAnchors(RectTransform.Axis.Vertical, 0f);
            canvas.enabled = false;
        });
    }

    void EnsureUi()
    {
        if (canvas != null) return;

        var root = new GameObject(RootName);
        root.transform.SetParent(transform, false);
        canvas = root.AddComponent<Canvas>();
        canvas.renderMode = RenderMode.ScreenSpaceOverlay;
        canvas.sortingOrder = 920;
        root.AddComponent<CanvasScaler>().uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
        root.AddComponent<GraphicRaycaster>();
        group = root.AddComponent<CanvasGroup>();
        group.blocksRaycasts = false;
        group.interactable = false;

        var washGo = new GameObject("Wash");
        washGo.transform.SetParent(root.transform, false);
        washRt = washGo.AddComponent<RectTransform>();
        washRt.anchorMin = new Vector2(0f, 1f);
        washRt.anchorMax = new Vector2(1f, 1f);
        washRt.pivot = new Vector2(0.5f, 1f);
        washRt.anchoredPosition = Vector2.zero;
        washRt.sizeDelta = Vector2.zero;
        washImage = washGo.AddComponent<Image>();
        washImage.raycastTarget = false;
        washImage.sprite = BuildSoftLeadingSprite();
        washImage.type = Image.Type.Simple;
        washImage.preserveAspect = false;

        canvas.enabled = false;
    }

    /// <summary>竖条贴图：上方实心，下沿柔边，下落时前沿是渐变而非硬切。</summary>
    static Sprite BuildSoftLeadingSprite()
    {
        const int w = 8;
        const int h = 128;
        var tex = new Texture2D(w, h, TextureFormat.RGBA32, false);
        tex.name = "CollapseWashSoft";
        tex.wrapMode = TextureWrapMode.Clamp;
        tex.filterMode = FilterMode.Bilinear;
        var pixels = new Color32[w * h];
        int softPx = Mathf.Max(2, Mathf.RoundToInt(h * SoftBand));
        for (int y = 0; y < h; y++)
        {
            // y=0 贴图底 = 扫过前沿；y=h-1 贴图顶 = 靠屏幕上方
            float a = 1f;
            if (y < softPx)
            {
                float t = y / (float)softPx;
                a = t * t * (3f - 2f * t);
            }
            byte ab = (byte)Mathf.Clamp(Mathf.RoundToInt(a * 255f), 0, 255);
            var c = new Color32(255, 255, 255, ab);
            for (int x = 0; x < w; x++)
                pixels[y * w + x] = c;
        }
        tex.SetPixels32(pixels);
        tex.Apply(false, true);
        return Sprite.Create(tex, new Rect(0, 0, w, h), new Vector2(0.5f, 1f), 100f);
    }

    static Color PickColor()
    {
        var palette = GameUtils.MultiClearThemePalette;
        if (palette != null && palette.Length > 0)
        {
            Color raw = palette[Random.Range(0, palette.Length)];
            return GameUtils.ProcessMultiClearThemeColor(raw);
        }
        return new Color(
            Random.Range(0.2f, 1f),
            Random.Range(0.2f, 1f),
            Random.Range(0.2f, 1f),
            1f);
    }

    static float ResolveScreenHeight()
    {
        var canvasRt = instance != null && instance.canvas != null
            ? instance.canvas.GetComponent<RectTransform>()
            : null;
        if (canvasRt != null && canvasRt.rect.height > 1f)
            return canvasRt.rect.height;
        return Screen.height > 0 ? Screen.height : 1080f;
    }

    void OnDestroy()
    {
        DOTween.Kill(TweenId);
        if (instance == this) instance = null;
    }
}
