using UnityEngine;
using UnityEngine.UI;
using TMPro;
using DG.Tweening;

/// <summary>
/// 游戏左上角：矩形分数面板，显示 已得分数/关卡目标分。
/// </summary>
public class LevelScorePanel : MonoBehaviour
{
    public static LevelScorePanel Instance { get; private set; }

    const string AlibabaFontResourcePath = "Fonts/AlibabaPuHuiTi-3-55-Regular SDF";
    const float PanelWidth = 168f;
    const float PanelHeight = 64f;
    const float BorderWidth = 3f;

    // 与 demos/ready-challenge-demo.html 的 n×m UI 对齐（可再调）
    const float FormulaScale = 1f;
    const float FormulaBright = 1f;
    const float FormulaFontSize = 28f;
    const float FormulaStartScaleX = 0.35f;
    const float FormulaSettleDuration = 0.28f;
    const float FormulaHoldDuration = 1.55f;
    const float FormulaFadeDuration = 0.3f;

    static readonly Color ShadowColor = new Color(0f, 0f, 0f, 0.55f);
    static readonly Color GlowColor = new Color(0.2f, 0.75f, 1f, 0.35f);
    static readonly Color BorderColor = new Color(0.45f, 0.92f, 1f, 1f);
    static readonly Color FillColor = new Color(0.06f, 0.08f, 0.16f, 0.94f);
    static readonly Color FormulaBgColor = new Color(0f, 0f, 0f, 0.55f);
    static readonly Color FormulaTextColor = Color.white;

    static Sprite cachedSprite;
    static TMP_FontAsset cachedFont;

    TextMeshProUGUI scoreLabel;
    RectTransform formulaRoot;
    CanvasGroup formulaGroup;
    TextMeshProUGUI formulaLabel;
    Sequence formulaSeq;

    static LevelScorePanel()
    {
        cachedSprite = LoadWhiteSprite();
    }

    public static void EnsureVisible()
    {
        if (Level1.IsClearTutorialRunning)
            return;

        if (Instance != null && Instance.scoreLabel != null)
        {
            Instance.gameObject.SetActive(true);
            Instance.Refresh();
            return;
        }

        if (Instance != null)
        {
            Object.Destroy(Instance.gameObject);
            Instance = null;
        }

        Transform parent = ResolveParent();
        if (parent == null) return;

        GameObject root = new GameObject("LevelScorePanel", typeof(RectTransform));
        root.transform.SetParent(parent, false);
        root.transform.SetAsFirstSibling();

        Instance = root.AddComponent<LevelScorePanel>();
        Instance.BuildPanel();
        Instance.Refresh();
    }

    /// <summary>分数面板下方显示 n×m（高亮闪一下，2 秒后隐藏）。</summary>
    public static void ShowClearFormula(int n, int m, int score)
    {
        if (Level1.IsClearTutorialRunning)
            return;

        EnsureVisible();
        if (Instance == null)
            return;

        Instance.PlayFormulaAnim(n, m, score);
    }

    void BuildPanel()
    {
        RectTransform rootRt = transform as RectTransform;
        rootRt.anchorMin = new Vector2(0f, 1f);
        rootRt.anchorMax = new Vector2(0f, 1f);
        rootRt.pivot = new Vector2(0f, 1f);
        rootRt.anchoredPosition = new Vector2(24f, -24f);
        rootRt.sizeDelta = new Vector2(PanelWidth + 12f, PanelHeight + 12f);

        CreateShadowLayer(transform, new Vector2(6f, -6f), new Vector2(PanelWidth + 4f, PanelHeight + 4f), ShadowColor);
        CreateShadowLayer(transform, new Vector2(3f, -2f), new Vector2(PanelWidth + 2f, PanelHeight + 2f), new Color(0f, 0f, 0f, 0.25f));

        GameObject glowGo = CreateImageRect("Glow", transform, Vector2.zero, new Vector2(PanelWidth + 8f, PanelHeight + 8f));
        glowGo.GetComponent<Image>().color = GlowColor;

        GameObject borderGo = CreateImageRect("Border", transform, Vector2.zero, new Vector2(PanelWidth, PanelHeight));
        borderGo.GetComponent<Image>().color = BorderColor;
        Outline borderOutline = borderGo.AddComponent<Outline>();
        borderOutline.effectColor = new Color(0.6f, 0.95f, 1f, 0.85f);
        borderOutline.effectDistance = new Vector2(2f, -2f);

        GameObject fillGo = CreateImageRect("Fill", borderGo.transform, Vector2.zero, new Vector2(PanelWidth, PanelHeight));
        RectTransform fillRt = fillGo.GetComponent<RectTransform>();
        fillRt.anchorMin = Vector2.zero;
        fillRt.anchorMax = Vector2.one;
        fillRt.offsetMin = new Vector2(BorderWidth, BorderWidth);
        fillRt.offsetMax = new Vector2(-BorderWidth, -BorderWidth);
        fillGo.GetComponent<Image>().color = FillColor;

        GameObject textGo = new GameObject("ScoreText", typeof(RectTransform));
        textGo.transform.SetParent(fillGo.transform, false);
        textGo.transform.SetAsLastSibling();

        RectTransform textRt = textGo.GetComponent<RectTransform>();
        textRt.anchorMin = Vector2.zero;
        textRt.anchorMax = Vector2.one;
        textRt.offsetMin = new Vector2(6f, 4f);
        textRt.offsetMax = new Vector2(-6f, -4f);

        scoreLabel = textGo.AddComponent<TextMeshProUGUI>();
        scoreLabel.alignment = TextAlignmentOptions.Center;
        scoreLabel.fontSize = 32f;
        scoreLabel.color = Color.white;
        scoreLabel.raycastTarget = false;
        scoreLabel.enableWordWrapping = false;
        scoreLabel.richText = false;
        scoreLabel.text = "0/0";
        ApplyFont(scoreLabel);

        BuildFormulaLabel();
    }

    void BuildFormulaLabel()
    {
        Transform existing = transform.Find("ClearFormula");
        if (existing != null)
            Destroy(existing.gameObject);

        GameObject rootGo = new GameObject("ClearFormula", typeof(RectTransform), typeof(CanvasGroup));
        rootGo.transform.SetParent(transform, false);

        formulaRoot = rootGo.GetComponent<RectTransform>();
        formulaRoot.anchorMin = new Vector2(0.5f, 0f);
        formulaRoot.anchorMax = new Vector2(0.5f, 0f);
        formulaRoot.pivot = new Vector2(0.5f, 1f);
        // 与总分面板同宽同高，紧贴下方
        formulaRoot.anchoredPosition = new Vector2(0f, -8f);
        formulaRoot.sizeDelta = new Vector2(PanelWidth, PanelHeight);

        formulaGroup = rootGo.GetComponent<CanvasGroup>();
        formulaGroup.alpha = 0f;
        formulaGroup.blocksRaycasts = false;
        formulaGroup.interactable = false;

        GameObject bgGo = CreateImageRect("Bg", formulaRoot, Vector2.zero, new Vector2(PanelWidth, PanelHeight));
        RectTransform bgRt = bgGo.GetComponent<RectTransform>();
        bgRt.anchorMin = Vector2.zero;
        bgRt.anchorMax = Vector2.one;
        bgRt.offsetMin = Vector2.zero;
        bgRt.offsetMax = Vector2.zero;
        bgGo.GetComponent<Image>().color = FormulaBgColor;

        // 裁剪，保证左右放大不超出背景区域
        formulaRoot.gameObject.AddComponent<RectMask2D>();

        GameObject textGo = new GameObject("Text", typeof(RectTransform));
        textGo.transform.SetParent(formulaRoot, false);
        RectTransform textRt = textGo.GetComponent<RectTransform>();
        textRt.anchorMin = Vector2.zero;
        textRt.anchorMax = Vector2.one;
        textRt.offsetMin = new Vector2(6f, 4f);
        textRt.offsetMax = new Vector2(-6f, -4f);

        formulaLabel = textGo.AddComponent<TextMeshProUGUI>();
        formulaLabel.alignment = TextAlignmentOptions.Center;
        formulaLabel.fontSize = FormulaFontSize;
        formulaLabel.fontStyle = FontStyles.Bold;
        formulaLabel.characterSpacing = 4f;
        formulaLabel.color = FormulaTextColor;
        formulaLabel.raycastTarget = false;
        formulaLabel.enableWordWrapping = false;
        formulaLabel.richText = false;
        formulaLabel.overflowMode = TextOverflowModes.Ellipsis;
        formulaLabel.text = "";
        formulaLabel.outlineWidth = 0f;
        ApplyFont(formulaLabel);

        formulaRoot.gameObject.SetActive(false);
    }

    void PlayFormulaAnim(int n, int m, int score)
    {
        if (formulaRoot == null || formulaLabel == null || formulaGroup == null)
            BuildFormulaLabel();
        if (formulaRoot == null || formulaLabel == null || formulaGroup == null)
            return;

        if (formulaSeq != null && formulaSeq.IsActive())
            formulaSeq.Kill();

        float endScaleX = Mathf.Clamp(FormulaScale, 0.2f, 1f);
        float startScaleX = Mathf.Min(FormulaStartScaleX, endScaleX);

        formulaRoot.gameObject.SetActive(true);
        formulaGroup.alpha = 1f;
        formulaLabel.text = n + "×" + m;
        formulaLabel.fontSize = FormulaFontSize * FormulaBright;
        formulaLabel.color = FormulaTextColor;
        formulaLabel.alpha = 1f;
        // 仅左右放大，Y 不变；最大不超过背景（endScaleX≤1 + RectMask2D）
        formulaLabel.transform.localScale = new Vector3(startScaleX, 1f, 1f);

        formulaSeq = DOTween.Sequence();
        formulaSeq.Append(
            formulaLabel.transform
                .DOScaleX(endScaleX, FormulaSettleDuration)
                .SetEase(Ease.OutCubic));
        formulaSeq.AppendInterval(FormulaHoldDuration);
        formulaSeq.Append(formulaGroup.DOFade(0f, FormulaFadeDuration).SetEase(Ease.InQuad));
        formulaSeq.OnComplete(() =>
        {
            if (formulaLabel != null)
            {
                formulaLabel.text = "";
                formulaLabel.transform.localScale = new Vector3(endScaleX, 1f, 1f);
            }
            if (formulaRoot != null)
                formulaRoot.gameObject.SetActive(false);
        });
    }

    static void ApplyFont(TextMeshProUGUI label)
    {
        if (label == null) return;

        TMP_FontAsset font = ResolveFont();
        if (font == null) return;

        label.font = font;
        if (font.material != null)
            label.fontSharedMaterial = font.material;
    }

    static TMP_FontAsset ResolveFont()
    {
        if (cachedFont != null)
            return cachedFont;

        if (Score2Manager.Instance != null && Score2Manager.Instance.scoreText != null)
        {
            cachedFont = Score2Manager.Instance.scoreText.font;
            if (cachedFont != null)
                return cachedFont;
        }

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

        cachedFont = TMP_Settings.defaultFontAsset;
        return cachedFont;
    }

    public static RectTransform GetFillRect()
    {
        EnsureVisible();
        if (Instance == null)
            return null;

        Transform border = Instance.transform.Find("Border");
        Transform fill = border != null ? border.Find("Fill") : Instance.transform.Find("Fill");
        return fill as RectTransform;
    }

    public static RectTransform GetPanelHighlightRect()
    {
        EnsureVisible();
        return Instance != null ? Instance.transform as RectTransform : null;
    }

    public void BringToGuideFront(Transform guideRoot)
    {
        if (guideRoot == null || guideRoot.parent == null)
            return;

        Transform canvas = guideRoot.parent;
        transform.SetParent(canvas, true);
        transform.SetSiblingIndex(guideRoot.GetSiblingIndex());
    }

    public void RestoreAfterGuide()
    {
        Transform parent = ResolveParent();
        if (parent == null)
            return;

        transform.SetParent(parent, false);
        transform.SetAsFirstSibling();
        gameObject.SetActive(true);
        Refresh();
    }

    static GameObject CreateImageRect(string name, Transform parent, Vector2 anchoredPos, Vector2 size)
    {
        GameObject go = new GameObject(name, typeof(RectTransform), typeof(Image));
        go.transform.SetParent(parent, false);

        RectTransform rt = go.GetComponent<RectTransform>();
        rt.anchorMin = new Vector2(0.5f, 0.5f);
        rt.anchorMax = new Vector2(0.5f, 0.5f);
        rt.pivot = new Vector2(0.5f, 0.5f);
        rt.anchoredPosition = anchoredPos;
        rt.sizeDelta = size;

        Image image = go.GetComponent<Image>();
        image.sprite = GetWhiteSprite();
        image.type = Image.Type.Simple;
        image.raycastTarget = false;
        return go;
    }

    static void CreateShadowLayer(Transform parent, Vector2 offset, Vector2 size, Color color)
    {
        GameObject shadowGo = CreateImageRect("Shadow", parent, offset, size);
        shadowGo.transform.SetAsFirstSibling();
        shadowGo.GetComponent<Image>().color = color;
    }

    static Transform ResolveParent()
    {
        if (UIManager.Instance != null && UIManager.Instance.settingPanel != null)
        {
            Transform settingPanel = UIManager.Instance.settingPanel.transform;
            if (settingPanel.parent != null)
                return settingPanel.parent;
            return settingPanel;
        }

        Canvas canvas = Object.FindObjectOfType<Canvas>();
        return canvas != null ? canvas.transform : null;
    }

    static Sprite GetWhiteSprite()
    {
        if (cachedSprite == null)
            cachedSprite = LoadWhiteSprite();
        return cachedSprite;
    }

    static Sprite LoadWhiteSprite()
    {
        Texture2D runtimeTex = new Texture2D(1, 1, TextureFormat.RGBA32, false);
        runtimeTex.SetPixel(0, 0, Color.white);
        runtimeTex.Apply(false, true);
        return Sprite.Create(runtimeTex, new Rect(0f, 0f, 1f, 1f), new Vector2(0.5f, 0.5f), 100f);
    }

    public void Refresh()
    {
        if (scoreLabel == null) return;

        if (scoreLabel.font == null)
            ApplyFont(scoreLabel);

        int earnedScore = 0;
        int goalScore = LevelGoalUtil.GetTargetScore();

        if (Score2Manager.Instance != null)
            earnedScore = Score2Manager.Instance.getScore();
        else if (PowerUI.Instance != null)
            earnedScore = PowerUI.Instance.GetEliminatedBlockScore();

        if (goalScore > 0 && earnedScore > goalScore)
            earnedScore = goalScore;

        scoreLabel.text = earnedScore + "/" + goalScore;
    }

    void OnDestroy()
    {
        if (formulaSeq != null && formulaSeq.IsActive())
            formulaSeq.Kill();
        if (Instance == this)
            Instance = null;
    }
}
