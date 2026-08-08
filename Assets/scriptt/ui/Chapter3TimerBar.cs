// SPDX-License-Identifier: MIT
// Copyright (c) 2026 boom-cube contributors
using UnityEngine;
using UnityEngine.UI;
using TMPro;

/// <summary>
/// 第三章专用：矩形倒计时进度条，中间显示剩余秒数。
/// 运行时创建，仅 Chapter3TimedClearMode 激活时显示，不影响其它章节 TimerManager 文本。
/// </summary>
public class Chapter3TimerBar : MonoBehaviour
{
    public static Chapter3TimerBar Instance { get; private set; }

    const float BarWidth = 320f;
    const float BarHeight = 36f;
    const float TopOffset = 28f;

    static readonly Color TrackColor = new Color(0.08f, 0.09f, 0.14f, 0.88f);
    static readonly Color FillNormal = new Color(0.35f, 0.78f, 0.95f, 0.95f);
    static readonly Color FillWarn = new Color(0.95f, 0.45f, 0.28f, 0.98f);
    static readonly Color FillCritical = new Color(0.92f, 0.2f, 0.22f, 1f);
    static readonly Color BorderColor = new Color(1f, 1f, 1f, 0.22f);

    RectTransform root;
    Image fillImage;
    TextMeshProUGUI timeLabel;
    bool built;
    bool visible;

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
        bar.SetVisible(true);
        bar.Refresh(force: true);
    }

    public static void Hide()
    {
        if (Instance == null) return;
        Instance.SetVisible(false);
    }

    void Update()
    {
        if (!visible || !built) return;
        if (!Chapter3TimedClearMode.Active)
        {
            SetVisible(false);
            return;
        }
        Refresh(force: false);
    }

    void Refresh(bool force)
    {
        var tm = TimerManager.Instance;
        if (tm == null || fillImage == null || timeLabel == null) return;

        float limit = Mathf.Max(0.01f, tm.timeLimit);
        float left = Mathf.Max(0f, tm.timeLeft);
        float ratio = Mathf.Clamp01(left / limit);

        fillImage.fillAmount = ratio;
        if (ratio > 0.25f)
            fillImage.color = FillNormal;
        else if (ratio > 0.1f)
            fillImage.color = FillWarn;
        else
            fillImage.color = FillCritical;

        int sec = Mathf.CeilToInt(left);
        string text = FormatTime(sec);
        if (force || timeLabel.text != text)
            timeLabel.text = text;

        timeLabel.color = ratio <= 0.1f
            ? new Color(1f, 0.85f, 0.85f, 1f)
            : Color.white;
    }

    static string FormatTime(int totalSeconds)
    {
        totalSeconds = Mathf.Max(0, totalSeconds);
        int m = totalSeconds / 60;
        int s = totalSeconds % 60;
        return m > 0 ? $"{m}:{s:00}" : s.ToString();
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
        {
            Debug.LogWarning("[Chapter3TimerBar] 找不到 Canvas，延后创建");
            return;
        }

        var rootGo = new GameObject("Chapter3TimerBarRoot", typeof(RectTransform));
        rootGo.transform.SetParent(canvas.transform, false);
        root = rootGo.GetComponent<RectTransform>();
        root.anchorMin = new Vector2(0.5f, 1f);
        root.anchorMax = new Vector2(0.5f, 1f);
        root.pivot = new Vector2(0.5f, 1f);
        root.sizeDelta = new Vector2(BarWidth, BarHeight);
        root.anchoredPosition = new Vector2(0f, -TopOffset);

        // 描边底
        var border = CreateImage(root, "Border", BorderColor);
        Stretch(border.rectTransform);
        border.raycastTarget = false;

        // 内槽
        var trackRt = CreateChild(root, "Track");
        Inset(trackRt, 2f);
        var track = trackRt.gameObject.AddComponent<Image>();
        track.color = TrackColor;
        track.raycastTarget = false;
        track.sprite = WhiteSprite();
        track.type = Image.Type.Simple;

        // 进度填充（从左到右变短 = 时间减少）
        var fillRt = CreateChild(trackRt, "Fill");
        Stretch(fillRt);
        fillImage = fillRt.gameObject.AddComponent<Image>();
        fillImage.sprite = WhiteSprite();
        fillImage.type = Image.Type.Filled;
        fillImage.fillMethod = Image.FillMethod.Horizontal;
        fillImage.fillOrigin = (int)Image.OriginHorizontal.Left;
        fillImage.fillAmount = 1f;
        fillImage.color = FillNormal;
        fillImage.raycastTarget = false;

        // 中间时间文字
        var textGo = new GameObject("TimeLabel", typeof(RectTransform));
        textGo.transform.SetParent(root, false);
        var textRt = textGo.GetComponent<RectTransform>();
        Stretch(textRt);
        timeLabel = textGo.AddComponent<TextMeshProUGUI>();
        timeLabel.alignment = TextAlignmentOptions.Center;
        timeLabel.fontSize = 22f;
        timeLabel.fontStyle = FontStyles.Bold;
        timeLabel.color = Color.white;
        timeLabel.raycastTarget = false;
        timeLabel.text = "0";
        if (TMP_Settings.defaultFontAsset != null)
            timeLabel.font = TMP_Settings.defaultFontAsset;

        built = true;
        rootGo.SetActive(visible);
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
        img.sprite = WhiteSprite();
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

    static Sprite whiteSprite;
    static Sprite WhiteSprite()
    {
        if (whiteSprite != null) return whiteSprite;
        var tex = Texture2D.whiteTexture;
        whiteSprite = Sprite.Create(tex, new Rect(0, 0, tex.width, tex.height), new Vector2(0.5f, 0.5f), 100f);
        return whiteSprite;
    }
}
