using UnityEngine;
using TMPro;
using DG.Tweening;

/// <summary>
/// 连消夸奖动效：停留 2 秒；有新的则立刻顶掉旧的。
/// 文案固定英文（NICE / GOOD 等），不走多语言。
/// 必须用「主字体自身带齐拉丁字母」的 SDF，避免缺字时掉进 TMP 全局 fallback（日语 NotoSansJP 第一位），造成乱码。
/// </summary>
public class ComboPraiseText : MonoBehaviour
{
    const float PopDuration = 0.18f;
    const float HoldDuration = 2f;
    const float FadeDuration = 0.35f;
    const float MoveUpDistance = 48f;
    const string NeededChars = "ABCDEFGHIJKLMNOPQRSTUVWXYZ!";
    static Canvas cachedCanvas;
    static ComboPraiseText current;
    static TMP_FontAsset s_praiseFont;

    TextMeshProUGUI tmp;
    RectTransform rt;
    Sequence playSeq;

    public static int ResolveLevel(int combo, int lineCount)
    {
        return Mathf.Max(Mathf.Max(1, combo), Mathf.Max(1, lineCount));
    }

    public static void ShowForClear(int combo, int lineCount)
    {
        // 连消步数、或单次满行+满列条数，取较高档
        Show(ResolveLevel(combo, lineCount));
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
        rect.sizeDelta = new Vector2(760f, 120f);
        rect.anchoredPosition = new Vector2(0f, -120f);

        TextMeshProUGUI label = go.AddComponent<TextMeshProUGUI>();
        label.alignment = TextAlignmentOptions.Center;
        label.raycastTarget = false;
        label.fontSize = fontSize;
        label.fontStyle = FontStyles.Bold;
        label.color = color;
        label.outlineWidth = 0f;
        label.enableWordWrapping = false;
        label.overflowMode = TextOverflowModes.Overflow;
        label.richText = false;
        label.characterSpacing = 6f;
        ApplyPraiseFont(label);
        label.text = word;

        var popup = go.AddComponent<ComboPraiseText>();
        popup.rt = rect;
        popup.tmp = label;
        current = popup;
        popup.Play(color, level);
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

    static void ApplyPraiseFont(TextMeshProUGUI tmp)
    {
        var font = ResolvePraiseFont();
        if (font == null) return;
        tmp.font = font;
        if (font.material != null)
            tmp.fontSharedMaterial = font.material;
    }

    static TMP_FontAsset ResolvePraiseFont()
    {
        if (s_praiseFont != null) return s_praiseFont;

        // Roboto Condensed：英文展示体，比 CJK 默认字体好看；LiberationSans 图集静态且含 !，作保底。
        // 不要用 Orbitron：图集缺 ! / D / W / Z，缺字会落到 TMP 全局 fallback 的日语字体上。
        TMP_FontAsset[] candidates =
        {
            Resources.Load<TMP_FontAsset>("Fonts/Roboto_Condensed-Medium SDF"),
            Resources.Load<TMP_FontAsset>("Fonts & Materials/LiberationSans SDF"),
        };
        for (int i = 0; i < candidates.Length; i++)
        {
            if (FontHasAllChars(candidates[i], NeededChars))
            {
                s_praiseFont = candidates[i];
                return s_praiseFont;
            }
        }

        s_praiseFont = Resources.Load<TMP_FontAsset>("Fonts & Materials/LiberationSans SDF");
        return s_praiseFont;
    }

    static bool FontHasAllChars(TMP_FontAsset font, string chars)
    {
        if (font == null || string.IsNullOrEmpty(chars)) return false;
        if (font.atlasPopulationMode == AtlasPopulationMode.Dynamic)
            font.TryAddCharacters(chars);

        for (int i = 0; i < chars.Length; i++)
        {
            // searchFallbacks=false：不能把「日语 fallback 里碰巧有这个字」当成主字体可用
            if (!font.HasCharacter(chars[i], false, true))
                return false;
        }
        return true;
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

    void Play(Color color, int level)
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
        // 字放到最大这一拍才打高潮音，避免爆音早于 NICE/GOOD、或拖到连消链结束
        playSeq.AppendCallback(() => MainManager.KillMusicFinale(level));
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
