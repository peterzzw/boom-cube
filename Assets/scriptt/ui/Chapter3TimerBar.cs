// SPDX-License-Identifier: MIT
// Copyright (c) 2026 boom-cube contributors
using UnityEngine;
using UnityEngine.UI;
using TMPro;
using DG.Tweening;

/// <summary>
/// 第三章专用：矩形倒计时进度条（进关开打后随 200s 慢慢缩短），中间显示时间。
/// 最后 20 秒：每秒倒计时音效 + 时间数字一大一小。
/// 自带 Overlay Canvas，避免被 UIManager.ShowOnly 关掉。
/// </summary>
public class Chapter3TimerBar : MonoBehaviour
{
    public static Chapter3TimerBar Instance { get; private set; }

    const float BarWidth = 420f;
    const float BarHeight = 44f;
    const float TopOffset = 32f;
    const int UrgentSeconds = 20;
    const string PulseTweenId = "Chapter3TimerPulse";
    const string FontResourcePath = "Fonts/AlibabaPuHuiTi-3-55-Regular SDF";

    static readonly Color TrackColor = new Color(0.06f, 0.07f, 0.11f, 0.92f);
    static readonly Color FillNormal = new Color(0.28f, 0.82f, 0.95f, 1f);
    static readonly Color FillWarn = new Color(1f, 0.55f, 0.25f, 1f);
    static readonly Color FillCritical = new Color(0.95f, 0.22f, 0.28f, 1f);
    static readonly Color BorderColor = new Color(1f, 1f, 1f, 0.28f);

    Canvas ownCanvas;
    RectTransform root;
    RectTransform fillRt;
    Image fillImage;
    TextMeshProUGUI timeLabel;
    bool built;
    bool visible;
    float displayedRatio = 1f;
    int lastPulseSec = -1;
    Transform savedGuideParent;
    int savedGuideSibling;

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
    static void Bootstrap()
    {
        Ensure();
    }

    public static Chapter3TimerBar Ensure()
    {
        if (Instance != null) return Instance;
        var go = new GameObject("Chapter3TimerBar");
        Object.DontDestroyOnLoad(go);
        Instance = go.AddComponent<Chapter3TimerBar>();
        return Instance;
    }

    public static void Show()
    {
        var bar = Ensure();
        bar.BuildIfNeeded();
        bar.displayedRatio = 1f;
        bar.lastPulseSec = -1;
        bar.ResetPulseVisual();
        bar.SetVisible(true);
        bar.Refresh(force: true);
    }

    public static RectTransform GetHighlightRect()
    {
        var bar = Ensure();
        bar.BuildIfNeeded();
        bar.SetVisible(true);
        return bar.root;
    }

    /// <summary>引导挖洞期间把进度条放到蒙层同 Canvas，避免独立 Overlay 盖住遮罩。</summary>
    public static void BringToGuideFront(Transform guideRoot)
    {
        var bar = Ensure();
        bar.BuildIfNeeded();
        if (bar.root == null || guideRoot == null || guideRoot.parent == null)
            return;

        if (bar.savedGuideParent == null)
        {
            bar.savedGuideParent = bar.root.parent;
            bar.savedGuideSibling = bar.root.GetSiblingIndex();
        }

        bar.root.SetParent(guideRoot.parent, false);
        ApplyTopBarLayout(bar.root);
        int idx = guideRoot.GetSiblingIndex();
        bar.root.SetSiblingIndex(idx);
    }

    public static void RestoreAfterGuide()
    {
        if (Instance == null || Instance.root == null)
            return;

        Transform parent = Instance.savedGuideParent != null
            ? Instance.savedGuideParent
            : (Instance.ownCanvas != null ? Instance.ownCanvas.transform : null);
        if (parent == null)
            return;

        Instance.root.SetParent(parent, false);
        Instance.root.SetSiblingIndex(Instance.savedGuideSibling);
        ApplyTopBarLayout(Instance.root);
        Instance.savedGuideParent = null;
    }

    static void ApplyTopBarLayout(RectTransform rt)
    {
        if (rt == null) return;
        rt.anchorMin = new Vector2(0.5f, 1f);
        rt.anchorMax = new Vector2(0.5f, 1f);
        rt.pivot = new Vector2(0.5f, 1f);
        rt.sizeDelta = new Vector2(BarWidth, BarHeight);
        rt.anchoredPosition = new Vector2(0f, -TopOffset);
        rt.localScale = Vector3.one;
        rt.localRotation = Quaternion.identity;
    }

    public static void Hide()
    {
        if (Instance == null) return;
        RestoreAfterGuide();
        Instance.StopPulse();
        Instance.lastPulseSec = -1;
        Instance.SetVisible(false);
    }

    void Update()
    {
        if (!visible || !built) return;
        if (!Chapter3TimedClearMode.Active)
        {
            StopPulse();
            lastPulseSec = -1;
            SetVisible(false);
            return;
        }
        Refresh(force: false);
    }

    void Refresh(bool force)
    {
        if (fillRt == null || timeLabel == null) return;

        // 直接读第三章自己的时钟，不依赖 TimerManager
        float limit = Mathf.Max(0.01f, Chapter3TimedClearMode.TimeLimit);
        float left = Mathf.Clamp(Chapter3TimedClearMode.TimeLeft, 0f, limit);
        if (!Chapter3TimedClearMode.Active && force)
            left = limit;

        float targetRatio = Mathf.Clamp01(left / limit);
        displayedRatio = targetRatio;

        fillRt.anchorMin = Vector2.zero;
        fillRt.anchorMax = new Vector2(displayedRatio, 1f);
        fillRt.offsetMin = Vector2.zero;
        fillRt.offsetMax = Vector2.zero;

        if (displayedRatio > 0.25f)
            fillImage.color = FillNormal;
        else if (displayedRatio > 0.1f)
            fillImage.color = FillWarn;
        else
            fillImage.color = FillCritical;

        int sec = Mathf.Max(0, Mathf.CeilToInt(left));
        string text = FormatTime(sec);
        if (force || timeLabel.text != text)
            timeLabel.text = text;

        bool urgent = Chapter3TimedClearMode.Active && sec > 0 && sec <= UrgentSeconds;
        if (urgent)
        {
            timeLabel.color = new Color(1f, 0.82f, 0.82f, 1f);
            if (sec != lastPulseSec)
            {
                lastPulseSec = sec;
                PulseUrgentSecond(sec);
            }
        }
        else
        {
            timeLabel.color = Color.white;
            if (lastPulseSec != -1)
            {
                lastPulseSec = -1;
                StopPulse();
            }
        }
    }

    static string FormatTime(int totalSeconds)
    {
        totalSeconds = Mathf.Max(0, totalSeconds);
        int m = totalSeconds / 60;
        int s = totalSeconds % 60;
        return string.Format("{0}:{1:00}", m, s);
    }

    void PulseUrgentSecond(int secondsLeft)
    {
        if (timeLabel == null) return;

        PlayUrgentTickSfx(secondsLeft);

        RectTransform rt = timeLabel.rectTransform;
        DOTween.Kill(PulseTweenId);
        rt.DOKill();
        rt.localScale = Vector3.one * 1.48f;
        rt.DOScale(1f, 0.34f)
            .SetEase(Ease.OutBack)
            .SetId(PulseTweenId)
            .SetUpdate(true);
    }

    static void PlayUrgentTickSfx(int secondsLeft)
    {
        float pitch = 0.92f + 0.018f * Mathf.Clamp(UrgentSeconds - secondsLeft, 0, UrgentSeconds);
        try
        {
            if (MusicManager.Instance != null)
                MusicManager.Instance.CountdownTickMusic(pitch);
            else
                MainManager.CountdownMusic();
        }
        catch { /* ignore */ }
    }

    void StopPulse()
    {
        DOTween.Kill(PulseTweenId);
        ResetPulseVisual();
    }

    void ResetPulseVisual()
    {
        if (timeLabel == null) return;
        timeLabel.rectTransform.DOKill();
        timeLabel.rectTransform.localScale = Vector3.one;
    }

    void SetVisible(bool on)
    {
        visible = on;
        if (ownCanvas != null)
            ownCanvas.gameObject.SetActive(on);
        else if (root != null)
            root.gameObject.SetActive(on);
    }

    void BuildIfNeeded()
    {
        if (built && ownCanvas != null && root != null) return;

        // 独立 Canvas：不被 ShowOnly("no") 关掉
        var canvasGo = new GameObject("Chapter3TimerBarCanvas", typeof(RectTransform));
        canvasGo.transform.SetParent(transform, false);
        ownCanvas = canvasGo.AddComponent<Canvas>();
        ownCanvas.renderMode = RenderMode.ScreenSpaceOverlay;
        ownCanvas.sortingOrder = 32000;
        var scaler = canvasGo.AddComponent<CanvasScaler>();
        scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
        scaler.referenceResolution = new Vector2(1920f, 1080f);
        scaler.matchWidthOrHeight = 0.5f;
        canvasGo.AddComponent<GraphicRaycaster>().enabled = false;

        root = new GameObject("Bar", typeof(RectTransform)).GetComponent<RectTransform>();
        root.SetParent(canvasGo.transform, false);
        ApplyTopBarLayout(root);

        var border = CreateImage(root, "Border", BorderColor);
        Stretch(border.rectTransform);

        var trackRt = CreateChild(root, "Track");
        Inset(trackRt, 2f);
        var track = trackRt.gameObject.AddComponent<Image>();
        track.color = TrackColor;
        track.raycastTarget = false;
        track.sprite = UiWhiteSprite();

        fillRt = CreateChild(trackRt, "Fill");
        fillRt.anchorMin = Vector2.zero;
        fillRt.anchorMax = Vector2.one;
        fillRt.offsetMin = Vector2.zero;
        fillRt.offsetMax = Vector2.zero;
        fillImage = fillRt.gameObject.AddComponent<Image>();
        fillImage.sprite = UiWhiteSprite();
        fillImage.color = FillNormal;
        fillImage.raycastTarget = false;

        var textGo = new GameObject("TimeLabel", typeof(RectTransform));
        textGo.transform.SetParent(root, false);
        Stretch(textGo.GetComponent<RectTransform>());
        timeLabel = textGo.AddComponent<TextMeshProUGUI>();
        timeLabel.alignment = TextAlignmentOptions.Center;
        timeLabel.fontSize = 26f;
        timeLabel.fontStyle = FontStyles.Bold;
        timeLabel.color = Color.white;
        timeLabel.raycastTarget = false;
        timeLabel.enableWordWrapping = false;
        timeLabel.overflowMode = TextOverflowModes.Overflow;
        timeLabel.text = "3:20";
        ApplyNiceFont(timeLabel);
        timeLabel.outlineWidth = 0.22f;
        timeLabel.outlineColor = new Color32(0, 0, 0, 180);

        built = true;
        canvasGo.SetActive(visible);
    }

    static void ApplyNiceFont(TextMeshProUGUI tmp)
    {
        var font = Resources.Load<TMP_FontAsset>(FontResourcePath);
        if (font == null)
            font = Resources.Load<TMP_FontAsset>("Fonts/NotoSansSC-Medium SDF");
        if (font == null)
            font = TMP_Settings.defaultFontAsset;
        if (font == null) return;
        tmp.font = font;
        if (font.material != null)
            tmp.fontSharedMaterial = font.material;
    }

    static Image CreateImage(Transform parent, string name, Color color)
    {
        var rt = CreateChild(parent, name);
        var img = rt.gameObject.AddComponent<Image>();
        img.sprite = UiWhiteSprite();
        img.color = color;
        img.raycastTarget = false;
        return img;
    }

    static RectTransform CreateChild(Transform parent, string name)
    {
        var go = new GameObject(name, typeof(RectTransform));
        go.transform.SetParent(parent, false);
        return go.GetComponent<RectTransform>();
    }

    static void Stretch(RectTransform rt)
    {
        rt.anchorMin = Vector2.zero;
        rt.anchorMax = Vector2.one;
        rt.offsetMin = Vector2.zero;
        rt.offsetMax = Vector2.zero;
    }

    static void Inset(RectTransform rt, float pad)
    {
        rt.anchorMin = Vector2.zero;
        rt.anchorMax = Vector2.one;
        rt.offsetMin = new Vector2(pad, pad);
        rt.offsetMax = new Vector2(-pad, -pad);
    }

    static Sprite uiWhiteSprite;
    static Sprite UiWhiteSprite()
    {
        if (uiWhiteSprite != null) return uiWhiteSprite;
        var tex = new Texture2D(32, 32, TextureFormat.RGBA32, false);
        var px = new Color32[32 * 32];
        for (int i = 0; i < px.Length; i++)
            px[i] = new Color32(255, 255, 255, 255);
        tex.SetPixels32(px);
        tex.Apply(false, true);
        uiWhiteSprite = Sprite.Create(tex, new Rect(0, 0, 32, 32), new Vector2(0.5f, 0.5f), 100f);
        return uiWhiteSprite;
    }
}
