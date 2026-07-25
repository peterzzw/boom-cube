using UnityEngine;
using TMPro;
using DG.Tweening;

/// <summary>
/// 连消夸奖动效：停留 2 秒；有新的则立刻顶掉旧的。
/// </summary>
public class ComboPraiseText : MonoBehaviour
{
    const float PopDuration = 0.18f;
    const float HoldDuration = 2f;
    const float FadeDuration = 0.35f;
    const float MoveUpDistance = 48f;
    const string AlibabaFontResourcePath = "Fonts/AlibabaPuHuiTi-3-55-Regular SDF";

    static Canvas cachedCanvas;
    static TMP_FontAsset cachedFont;
    static ComboPraiseText current;

    TextMeshProUGUI tmp;
    RectTransform rt;
    Sequence playSeq;

    public static void ShowForClear(int combo, int lineCount)
    {
        // 连消步数、或单次满行+满列条数，取较高档
        int level = Mathf.Max(Mathf.Max(1, combo), Mathf.Max(1, lineCount));
        Show(level);
    }

    public static void Show(int level)
    {
        if (level < 2) return;

        RectTransform canvasRect = ResolveCanvasRect();
        if (canvasRect == null) return;

        if (current != null)
            current.KillImmediate();

        string word = ResolveWord(level);
        Color color = ResolveColor(level);
        float fontSize = ResolveFontSize(level);

        GameObject go = new GameObject("ComboPraise_" + word, typeof(RectTransform));
        go.transform.SetParent(canvasRect, false);
        go.transform.SetAsLastSibling();

        RectTransform rect = go.GetComponent<RectTransform>();
        rect.anchorMin = new Vector2(0.5f, 1f);
        rect.anchorMax = new Vector2(0.5f, 1f);
        rect.pivot = new Vector2(0.5f, 0.5f);
        rect.sizeDelta = new Vector2(520f, 120f);
        rect.anchoredPosition = new Vector2(0f, -120f);

        TextMeshProUGUI label = go.AddComponent<TextMeshProUGUI>();
        label.text = word;
        label.alignment = TextAlignmentOptions.Center;
        label.raycastTarget = false;
        label.fontSize = fontSize;
        label.fontStyle = FontStyles.Bold;
        label.color = color;
        label.outlineWidth = 0.28f;
        label.outlineColor = new Color(0.04f, 0.06f, 0.12f, 0.9f);
        ApplyFont(label, ResolveFont());

        var popup = go.AddComponent<ComboPraiseText>();
        popup.rt = rect;
        popup.tmp = label;
        current = popup;
        popup.Play(color);
    }

    void KillImmediate()
    {
        if (playSeq != null && playSeq.IsActive())
            playSeq.Kill();
        if (rt != null) rt.DOKill();
        if (tmp != null) tmp.DOKill();
        if (current == this)
            current = null;
        Destroy(gameObject);
    }

    static string ResolveWord(int combo)
    {
        if (combo >= 8) return "UNREAL!";
        if (combo >= 7) return "PERFECT!";
        if (combo >= 6) return "AMAZING!";
        if (combo >= 5) return "AWESOME!";
        if (combo >= 4) return "GREAT!";
        if (combo >= 3) return "GOOD!";
        return "NICE!";
    }

    static Color ResolveColor(int combo)
    {
        if (combo >= 8) return new Color(1f, 0.35f, 0.55f, 1f);
        if (combo >= 7) return new Color(1f, 0.92f, 0.35f, 1f);
        if (combo >= 5) return new Color(1f, 0.55f, 0.2f, 1f);
        if (combo >= 4) return new Color(0.35f, 0.95f, 1f, 1f);
        if (combo >= 3) return new Color(0.45f, 1f, 0.55f, 1f);
        return new Color(0.85f, 1f, 0.45f, 1f);
    }

    static float ResolveFontSize(int combo)
    {
        if (combo >= 7) return 78f;
        if (combo >= 5) return 70f;
        if (combo >= 3) return 64f;
        return 58f;
    }

    static RectTransform ResolveCanvasRect()
    {
        Canvas canvas = ResolveCanvas();
        return canvas != null ? canvas.transform as RectTransform : null;
    }

    static Canvas ResolveCanvas()
    {
        if (cachedCanvas != null && cachedCanvas.isActiveAndEnabled && cachedCanvas.gameObject.activeInHierarchy)
            return cachedCanvas;

        UIFlyToTarget fly = Object.FindObjectOfType<UIFlyToTarget>();
        if (fly != null && fly.canvas != null && fly.canvas.isActiveAndEnabled)
        {
            cachedCanvas = fly.canvas;
            return cachedCanvas;
        }

        Canvas[] canvases = Object.FindObjectsOfType<Canvas>();
        foreach (Canvas c in canvases)
        {
            if (!c.isActiveAndEnabled || !c.gameObject.activeInHierarchy)
                continue;
            if (c.renderMode == RenderMode.ScreenSpaceOverlay)
            {
                cachedCanvas = c;
                return cachedCanvas;
            }
        }

        foreach (Canvas c in canvases)
        {
            if (c.isActiveAndEnabled && c.gameObject.activeInHierarchy)
            {
                cachedCanvas = c;
                return cachedCanvas;
            }
        }

        return null;
    }

    static TMP_FontAsset ResolveFont()
    {
        if (cachedFont != null)
            return cachedFont;

        cachedFont = Resources.Load<TMP_FontAsset>(AlibabaFontResourcePath);
        if (cachedFont != null)
            return cachedFont;

        return TMP_Settings.defaultFontAsset;
    }

    static void ApplyFont(TextMeshProUGUI label, TMP_FontAsset font)
    {
        if (font == null || label == null)
            return;
        label.font = font;
        label.fontSharedMaterial = font.material;
    }

    void Play(Color color)
    {
        tmp.color = color;
        rt.localScale = Vector3.one * 0.35f;
        rt.localEulerAngles = new Vector3(0f, 0f, Random.Range(-8f, 8f));

        rt.DOKill();
        tmp.DOKill();

        float endY = rt.anchoredPosition.y + MoveUpDistance;
        playSeq = DOTween.Sequence();
        playSeq.Append(rt.DOScale(1.22f, PopDuration).SetEase(Ease.OutBack));
        playSeq.Join(rt.DOLocalRotate(Vector3.zero, PopDuration).SetEase(Ease.OutQuad));
        playSeq.Append(rt.DOScale(1f, 0.1f).SetEase(Ease.OutQuad));
        playSeq.AppendInterval(HoldDuration);
        playSeq.Append(
            DOTween.Sequence()
                .Join(rt.DOAnchorPosY(endY, FadeDuration).SetEase(Ease.OutQuad))
                .Join(rt.DOScale(1.08f, FadeDuration).SetEase(Ease.OutQuad))
                .Join(tmp.DOFade(0f, FadeDuration).SetEase(Ease.InQuad))
        );
        playSeq.OnComplete(() =>
        {
            if (current == this)
                current = null;
            Destroy(gameObject);
        });
    }

    void OnDestroy()
    {
        if (playSeq != null && playSeq.IsActive())
            playSeq.Kill();
        if (current == this)
            current = null;
    }
}
