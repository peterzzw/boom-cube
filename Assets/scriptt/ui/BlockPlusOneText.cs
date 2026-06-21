using UnityEngine;
using TMPro;
using DG.Tweening;

/// <summary>
/// 方块消除时在屏幕中央显示「数量×单分」，向上飘动并缩小消失。
/// </summary>
public class BlockPlusOneText : MonoBehaviour
{
    const float PopDuration = 0.15f;
    const float MoveUpDistance = 110f;
    const float MoveDuration = 0.45f;
    const float ShrinkDuration = 0.4f;
    const string AlibabaFontResourcePath = "Fonts/AlibabaPuHuiTi-3-55-Regular SDF";
    static readonly Color TextColor = new Color(1f, 0.18f, 0.18f, 1f);

    static Canvas cachedCanvas;
    static TMP_FontAsset cachedFont;

    TextMeshProUGUI tmp;
    RectTransform rt;

    public static void ShowCenter(int blockCount, int scorePerBlock = 1)
    {
        if (blockCount <= 0) return;

        RectTransform canvasRect = ResolveCanvasRect();
        if (canvasRect == null) return;

        GameObject go = new GameObject("BlockClearScore", typeof(RectTransform));
        go.transform.SetParent(canvasRect, false);
        go.transform.SetAsLastSibling();

        RectTransform rect = go.GetComponent<RectTransform>();
        rect.anchorMin = new Vector2(0.5f, 0.5f);
        rect.anchorMax = new Vector2(0.5f, 0.5f);
        rect.pivot = new Vector2(0.5f, 0.5f);
        rect.anchoredPosition = new Vector2(
            Random.Range(-18f, 18f),
            Random.Range(-12f, 12f));
        rect.sizeDelta = new Vector2(320f, 96f);

        TextMeshProUGUI label = go.AddComponent<TextMeshProUGUI>();
        label.text = blockCount + "×" + scorePerBlock;
        label.alignment = TextAlignmentOptions.Center;
        label.raycastTarget = false;
        label.fontSize = 56f;
        label.color = TextColor;
        ApplyFont(label, ResolveFont());

        var popup = go.AddComponent<BlockPlusOneText>();
        popup.rt = rect;
        popup.tmp = label;
        popup.PlayMoveUpAndShrink();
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

        TMP_FontAsset[] fonts = Resources.FindObjectsOfTypeAll<TMP_FontAsset>();
        foreach (TMP_FontAsset font in fonts)
        {
            if (font != null && font.name.Contains("AlibabaPuHuiTi"))
            {
                cachedFont = font;
                return cachedFont;
            }
        }

        return TMP_Settings.defaultFontAsset;
    }

    static void ApplyFont(TextMeshProUGUI label, TMP_FontAsset font)
    {
        if (font == null || label == null)
            return;

        label.font = font;
        label.fontSharedMaterial = font.material;
    }

    void PlayMoveUpAndShrink()
    {
        Vector2 startPos = rt.anchoredPosition;
        tmp.color = TextColor;
        rt.localScale = Vector3.one * 0.85f;

        rt.DOKill();
        tmp.DOKill();

        Sequence seq = DOTween.Sequence();
        seq.Append(rt.DOScale(1.1f, PopDuration).SetEase(Ease.OutBack));
        seq.Append(rt.DOAnchorPos(startPos + Vector2.up * MoveUpDistance, MoveDuration).SetEase(Ease.OutQuad));
        seq.Append(
            DOTween.Sequence()
                .Join(rt.DOScale(0.25f, ShrinkDuration).SetEase(Ease.InBack))
                .Join(tmp.DOFade(0f, ShrinkDuration).SetEase(Ease.InQuad))
        );
        seq.OnComplete(() => Destroy(gameObject));
    }
}
