// SPDX-License-Identifier: MIT
// Copyright (c) 2026 boom-cube contributors
using UnityEngine;
using UnityEngine.UI;
using TMPro;

/// <summary>
/// 第三章专用：矩形倒计时进度条（随 200s 慢慢缩短），中间显示时间。
/// 仅 Chapter3TimedClearMode 激活时显示。
/// </summary>
public class Chapter3TimerBar : MonoBehaviour
{
    public static Chapter3TimerBar Instance { get; private set; }

    const float BarWidth = 420f;
    const float BarHeight = 44f;
    const float TopOffset = 32f;
    const string FontResourcePath = "Fonts/AlibabaPuHuiTi-3-55-Regular SDF";

    static readonly Color TrackColor = new Color(0.06f, 0.07f, 0.11f, 0.92f);
    static readonly Color FillNormal = new Color(0.28f, 0.82f, 0.95f, 1f);
    static readonly Color FillWarn = new Color(1f, 0.55f, 0.25f, 1f);
    static readonly Color FillCritical = new Color(0.95f, 0.22f, 0.28f, 1f);
    static readonly Color BorderColor = new Color(1f, 1f, 1f, 0.28f);

    RectTransform root;
    RectTransform fillRt;
    Image fillImage;
    TextMeshProUGUI timeLabel;
    bool built;
    bool visible;
    float displayedRatio = 1f;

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
        if (!bar.built)
        {
            // Canvas 可能尚未就绪，下帧再试
            bar.StartCoroutine(bar.ShowWhenReady());
            return;
        }
        bar.displayedRatio = 1f;
        bar.SetVisible(true);
        bar.Refresh(force: true);
    }

    public static void Hide()
    {
        if (Instance == null) return;
        Instance.SetVisible(false);
    }

    System.Collections.IEnumerator ShowWhenReady()
    {
        for (int i = 0; i < 30 && !built; i++)
        {
            yield return null;
            BuildIfNeeded();
        }
        if (!built) yield break;
        displayedRatio = 1f;
        SetVisible(true);
        Refresh(force: true);
    }

    void Update()
    {
        if (!visible) return;
        if (!Chapter3TimedClearMode.Active)
        {
            SetVisible(false);
            return;
        }
        if (!built)
        {
            BuildIfNeeded();
            if (!built) return;
        }
        Refresh(force: false);
    }

    void Refresh(bool force)
    {
        var tm = TimerManager.Instance;
        if (tm == null || fillRt == null || timeLabel == null) return;
        if (!tm.levelActive && !force) return;

        float limit = Mathf.Max(0.01f, tm.timeLimit);
        float left = Mathf.Clamp(tm.timeLeft, 0f, limit);
        float targetRatio = Mathf.Clamp01(left / limit);

        // 跟真实剩余时间走；略做平滑，避免跳秒感，但仍在约 200s 内退完
        if (force)
            displayedRatio = targetRatio;
        else
            displayedRatio = Mathf.MoveTowards(displayedRatio, targetRatio, Time.unscaledDeltaTime * 1.25f);

        // 用宽度锚点缩短填充（比 Image.Filled + 1x1 白图更可靠）
        fillRt.anchorMin = new Vector2(0f, 0f);
        fillRt.anchorMax = new Vector2(displayedRatio, 1f);
        fillRt.offsetMin = Vector2.zero;
        fillRt.offsetMax = Vector2.zero;

        if (displayedRatio > 0.25f)
            fillImage.color = FillNormal;
        else if (displayedRatio > 0.1f)
            fillImage.color = FillWarn;
        else
            fillImage.color = FillCritical;

        // 始终 mm:ss，例如 3:20 → 0:00
        int sec = Mathf.Max(0, Mathf.CeilToInt(left));
        string text = FormatTime(sec);
        if (force || timeLabel.text != text)
            timeLabel.text = text;

        timeLabel.color = displayedRatio <= 0.1f
            ? new Color(1f, 0.82f, 0.82f, 1f)
            : Color.white;
    }

    static string FormatTime(int totalSeconds)
    {
        totalSeconds = Mathf.Max(0, totalSeconds);
        int m = totalSeconds / 60;
        int s = totalSeconds % 60;
        return string.Format("{0}:{1:00}", m, s);
    }

    void SetVisible(bool on)
    {
        visible = on;
        if (root != null)
            root.gameObject.SetActive(on);
    }

    void BuildIfNeeded()
    {
        if (built && root != null) return;

        Canvas canvas = FindUiCanvas();
        if (canvas == null)
            return;

        var rootGo = new GameObject("Chapter3TimerBarRoot", typeof(RectTransform));
        rootGo.transform.SetParent(canvas.transform, false);
        root = rootGo.GetComponent<RectTransform>();
        root.anchorMin = new Vector2(0.5f, 1f);
        root.anchorMax = new Vector2(0.5f, 1f);
        root.pivot = new Vector2(0.5f, 1f);
        root.sizeDelta = new Vector2(BarWidth, BarHeight);
        root.anchoredPosition = new Vector2(0f, -TopOffset);

        var border = CreateImage(root, "Border", BorderColor);
        Stretch(border.rectTransform);

        var trackRt = CreateChild(root, "Track");
        Inset(trackRt, 2f);
        var track = trackRt.gameObject.AddComponent<Image>();
        track.color = TrackColor;
        track.raycastTarget = false;
        track.sprite = UiWhiteSprite();
        track.type = Image.Type.Simple;

        fillRt = CreateChild(trackRt, "Fill");
        fillRt.anchorMin = new Vector2(0f, 0f);
        fillRt.anchorMax = new Vector2(1f, 1f);
        fillRt.offsetMin = Vector2.zero;
        fillRt.offsetMax = Vector2.zero;
        fillImage = fillRt.gameObject.AddComponent<Image>();
        fillImage.sprite = UiWhiteSprite();
        fillImage.type = Image.Type.Simple;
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
        rootGo.SetActive(visible);
        root.SetAsLastSibling();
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

    static Canvas FindUiCanvas()
    {
        Canvas best = null;
        int bestSort = int.MinValue;
        var canvases = Object.FindObjectsOfType<Canvas>();
        for (int i = 0; i < canvases.Length; i++)
        {
            var c = canvases[i];
            if (c == null || !c.isActiveAndEnabled) continue;
            if (c.renderMode == RenderMode.WorldSpace) continue;
            if (c.sortingOrder >= bestSort)
            {
                bestSort = c.sortingOrder;
                best = c;
            }
        }
        return best;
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
        // 32x32 白图，Filled/拉伸都正常（别用 1x1 whiteTexture）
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
