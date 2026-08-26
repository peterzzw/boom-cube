using UnityEngine;
using UnityEngine.UI;
using UnityEngine.InputSystem;
using DG.Tweening;
using System.Collections;
using System.Collections.Generic;

/// <summary>
/// 游戏左上角：上框为过关进度（消除次数，默认 0/20），下框为本局从 0 累加的消除得分。
/// 使用 UI.Text + 系统字体，避免 TMP Fallback 材质 NRE。
/// </summary>
public class LevelScorePanel : MonoBehaviour
{
    public static LevelScorePanel Instance { get; private set; }

    const float PanelWidth = 168f;
    const float PanelHeight = 64f;
    const float BorderWidth = 3f;
    const float BoxGap = 10f;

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

    const string SkillRemainHudName = "SkillRemainHud";
    const float SkillRemainLeft = 24f;
    const float SkillRemainBottom = 24f;

    static Sprite cachedSprite;
    static Sprite cachedSkillRemainSprite;
    // OS font via LocalizationManager.GetCurrentOsFont


    Text scoreLabel;
    Text blockGoalLabel;
    GameObject skillRemainRoot;
    Text skillRemainLabel;
    GameObject noSkillToastRoot;
    CanvasGroup noSkillToastGroup;
    Text noSkillToastLabel;
    Coroutine noSkillToastCo;
    float lastNoSkillSfxTime = -999f;
    RectTransform formulaRoot;
    CanvasGroup formulaGroup;
    Text formulaLabel;
    Sequence formulaSeq;

    static LevelScorePanel()
    {
        cachedSprite = LoadWhiteSprite();
    }

    static bool hiddenForVictory;

    public static void EnsureVisible()
    {
        if (hiddenForVictory)
            return;
        if (Level1.IsClearTutorialRunning)
            return;

        if (Instance != null && Instance.scoreLabel != null && Instance.blockGoalLabel != null)
        {
            RestoreHudVisuals();
            Instance.EnsureSkillRemainBox();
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

    /// <summary>分数面板下方显示「每排基数×单位」之和（高亮闪一下后隐藏）。</summary>
    public static void ShowClearFormula(List<int> lineBases, int unit, int mult, int score)
    {
        if (Level1.IsClearTutorialRunning)
            return;

        EnsureVisible();
        if (Instance == null)
            return;

        Instance.PlayFormulaAnim(lineBases, unit, mult, score);
    }

    /// <summary>兼容旧调用。</summary>
    public static void ShowClearFormula(int baseSum, int unit, int mult, int score)
    {
        ShowClearFormula(new List<int> { baseSum }, unit, mult, score);
    }

    void BuildPanel()
    {
        RectTransform rootRt = transform as RectTransform;
        rootRt.anchorMin = new Vector2(0f, 1f);
        rootRt.anchorMax = new Vector2(0f, 1f);
        rootRt.pivot = new Vector2(0f, 1f);
        rootRt.anchoredPosition = new Vector2(24f, -24f);

        float boxOuterW = PanelWidth + 12f;
        float boxOuterH = PanelHeight + 12f;
        rootRt.sizeDelta = new Vector2(boxOuterW, boxOuterH * 2f + BoxGap);

        blockGoalLabel = CreateFramedBox(
            "BlockGoalBox", transform, Vector2.zero, boxOuterW, boxOuterH, "0/0");
        scoreLabel = CreateFramedBox(
            "ScoreBox",
            transform,
            new Vector2(0f, -(boxOuterH + BoxGap)),
            boxOuterW,
            boxOuterH,
            "0");

        EnsureSkillRemainBox();
        BuildFormulaLabel();
    }

    Text CreateFramedBox(
        string name,
        Transform parent,
        Vector2 anchoredPos,
        float outerW,
        float outerH,
        string initialText)
    {
        GameObject box = new GameObject(name, typeof(RectTransform));
        box.transform.SetParent(parent, false);

        RectTransform boxRt = box.GetComponent<RectTransform>();
        boxRt.anchorMin = new Vector2(0f, 1f);
        boxRt.anchorMax = new Vector2(0f, 1f);
        boxRt.pivot = new Vector2(0f, 1f);
        boxRt.anchoredPosition = anchoredPos;
        boxRt.sizeDelta = new Vector2(outerW, outerH);

        CreateShadowLayer(box.transform, new Vector2(6f, -6f), new Vector2(PanelWidth + 4f, PanelHeight + 4f), ShadowColor);
        CreateShadowLayer(box.transform, new Vector2(3f, -2f), new Vector2(PanelWidth + 2f, PanelHeight + 2f), new Color(0f, 0f, 0f, 0.25f));

        GameObject glowGo = CreateImageRect("Glow", box.transform, Vector2.zero, new Vector2(PanelWidth + 8f, PanelHeight + 8f));
        glowGo.GetComponent<Image>().color = GlowColor;

        GameObject borderGo = CreateImageRect("Border", box.transform, Vector2.zero, new Vector2(PanelWidth, PanelHeight));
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

        GameObject textGo = new GameObject("ValueText", typeof(RectTransform));
        textGo.transform.SetParent(fillGo.transform, false);
        textGo.transform.SetAsLastSibling();

        RectTransform textRt = textGo.GetComponent<RectTransform>();
        textRt.anchorMin = Vector2.zero;
        textRt.anchorMax = Vector2.one;
        textRt.offsetMin = new Vector2(6f, 4f);
        textRt.offsetMax = new Vector2(-6f, -4f);

        Text label = textGo.AddComponent<Text>();
        label.alignment = TextAnchor.MiddleCenter;
        label.fontSize = 32;
        label.color = Color.white;
        label.raycastTarget = false;
        label.horizontalOverflow = HorizontalWrapMode.Overflow;
        label.verticalOverflow = VerticalWrapMode.Overflow;
        label.supportRichText = false;
        label.text = initialText;
        ApplyOsFont(label);
        return label;
    }

    void EnsureSkillRemainBox()
    {
        if (skillRemainLabel != null
            && skillRemainRoot != null
            && skillRemainRoot.name == SkillRemainHudName
            && skillRemainRoot.transform.parent != transform)
            return;

        Transform oldChild = transform.Find("SkillRemainBox");
        if (oldChild != null)
            Destroy(oldChild.gameObject);

        if (skillRemainRoot != null)
            Destroy(skillRemainRoot);
        skillRemainRoot = null;
        skillRemainLabel = null;

        Transform parent = ResolveParent();
        if (parent == null)
            return;

        Transform leftover = parent.Find(SkillRemainHudName);
        if (leftover != null)
            Destroy(leftover.gameObject);

        skillRemainRoot = new GameObject(SkillRemainHudName, typeof(RectTransform));
        skillRemainRoot.transform.SetParent(parent, false);

        RectTransform boxRt = skillRemainRoot.GetComponent<RectTransform>();
        boxRt.anchorMin = new Vector2(0f, 0f);
        boxRt.anchorMax = new Vector2(0f, 0f);
        boxRt.pivot = new Vector2(0f, 0f);
        boxRt.anchoredPosition = new Vector2(SkillRemainLeft, SkillRemainBottom);
        boxRt.sizeDelta = new Vector2(140f, 56f);

        GameObject iconGo = CreateImageRect("Icon", skillRemainRoot.transform, Vector2.zero, new Vector2(48f, 48f));
        RectTransform iconRt = iconGo.GetComponent<RectTransform>();
        iconRt.anchorMin = iconRt.anchorMax = iconRt.pivot = new Vector2(0f, 0.5f);
        iconRt.anchoredPosition = Vector2.zero;
        iconRt.sizeDelta = new Vector2(48f, 48f);
        Image iconImg = iconGo.GetComponent<Image>();
        iconImg.preserveAspect = true;
        iconImg.color = Color.white;
        Sprite iconSprite = GetSkillRemainSprite();
        if (iconSprite != null)
            iconImg.sprite = iconSprite;

        GameObject textGo = new GameObject("ValueText", typeof(RectTransform));
        textGo.transform.SetParent(skillRemainRoot.transform, false);
        RectTransform textRt = textGo.GetComponent<RectTransform>();
        textRt.anchorMin = new Vector2(0f, 0f);
        textRt.anchorMax = new Vector2(1f, 1f);
        textRt.offsetMin = new Vector2(54f, 0f);
        textRt.offsetMax = Vector2.zero;
        skillRemainLabel = textGo.AddComponent<Text>();
        skillRemainLabel.alignment = TextAnchor.MiddleLeft;
        skillRemainLabel.fontSize = 32;
        skillRemainLabel.fontStyle = FontStyle.Bold;
        skillRemainLabel.color = Color.white;
        skillRemainLabel.raycastTarget = false;
        skillRemainLabel.horizontalOverflow = HorizontalWrapMode.Overflow;
        skillRemainLabel.verticalOverflow = VerticalWrapMode.Overflow;
        skillRemainLabel.text = "0";
        ApplyOsFont(skillRemainLabel);
        Outline countOutline = textGo.AddComponent<Outline>();
        countOutline.effectColor = new Color(0f, 0f, 0f, 0.75f);
        countOutline.effectDistance = new Vector2(1.5f, -1.5f);
    }

    static Sprite GetSkillRemainSprite()
    {
        if (cachedSkillRemainSprite != null)
            return cachedSkillRemainSprite;

        cachedSkillRemainSprite = Resources.Load<Sprite>("UI/skill_remain");
        if (cachedSkillRemainSprite != null)
            return cachedSkillRemainSprite;

        Texture2D tex = Resources.Load<Texture2D>("UI/skill_remain");
        if (tex == null)
            return null;

        cachedSkillRemainSprite = Sprite.Create(
            tex,
            new Rect(0f, 0f, tex.width, tex.height),
            new Vector2(0.5f, 0.5f),
            100f);
        return cachedSkillRemainSprite;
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

        formulaLabel = textGo.AddComponent<Text>();
        formulaLabel.alignment = TextAnchor.MiddleCenter;
        formulaLabel.fontSize = Mathf.RoundToInt(FormulaFontSize);
        formulaLabel.fontStyle = FontStyle.Bold;
        formulaLabel.color = FormulaTextColor;
        formulaLabel.raycastTarget = false;
        formulaLabel.horizontalOverflow = HorizontalWrapMode.Overflow;
        formulaLabel.verticalOverflow = VerticalWrapMode.Truncate;
        formulaLabel.supportRichText = false;
        formulaLabel.text = "";
        ApplyOsFont(formulaLabel);

        formulaRoot.gameObject.SetActive(false);
    }

    public static void BringHudToFront()
    {
        EnsureVisible();
        if (Instance == null) return;
        Canvas c = Instance.GetComponent<Canvas>();
        if (c == null)
            c = Instance.gameObject.AddComponent<Canvas>();
        c.enabled = true;
        c.overrideSorting = true;
        c.sortingOrder = 520;
        if (Instance.GetComponent<UnityEngine.UI.GraphicRaycaster>() == null)
            Instance.gameObject.AddComponent<UnityEngine.UI.GraphicRaycaster>();
    }

    /// <summary>过关遮罩出现后：取消独立排序，让分数/消除次数回到蒙层下面。</summary>
    public static void SendBehindOverlay()
    {
        HideForVictoryOverlay();
    }

    /// <summary>过关页：藏起左上分数/消除次数，避免盖在蒙层上面。</summary>
    public static void HideForVictoryOverlay()
    {
        hiddenForVictory = true;
        if (Instance == null) return;
        Instance.gameObject.SetActive(false);
        if (Instance.skillRemainRoot != null)
            Instance.skillRemainRoot.SetActive(false);
    }

    public static void ReleaseVictoryHide()
    {
        hiddenForVictory = false;
    }

    /// <summary>进游戏时把过关藏起的分数/消除次数重新打开。</summary>
    public static void ShowForGameplay()
    {
        hiddenForVictory = false;
        EnsureVisible();
    }

    static void RestoreHudVisuals()
    {
        if (Instance == null) return;
        Instance.gameObject.SetActive(true);
        Canvas c = Instance.GetComponent<Canvas>();
        if (c != null)
        {
            c.enabled = true;
            c.overrideSorting = false;
        }
        if (Instance.skillRemainRoot != null)
            Instance.skillRemainRoot.SetActive(true);
    }

    public static void ShowVictoryBonus(int add)
    {
        if (add <= 0) return;
        EnsureVisible();
        if (Instance == null) return;
        Instance.PlayBonusAnim(add);
    }

    void PlayBonusAnim(int add)
    {
        if (formulaRoot == null || formulaLabel == null || formulaGroup == null)
            BuildFormulaLabel();
        if (formulaRoot == null || formulaLabel == null || formulaGroup == null)
            return;

        if (formulaSeq != null && formulaSeq.IsActive())
            formulaSeq.Kill();

        float endScaleX = Mathf.Clamp(FormulaScale, 0.2f, 1f);
        formulaRoot.gameObject.SetActive(true);
        formulaGroup.alpha = 1f;
        formulaLabel.text = "+" + add;
        formulaLabel.fontSize = Mathf.RoundToInt(FormulaFontSize * 1.35f * FormulaBright);
        formulaLabel.color = new Color(1f, 0.922f, 0.016f, 1f);
        formulaLabel.transform.localScale = new Vector3(0.35f, 1f, 1f);

        formulaSeq = DOTween.Sequence().SetUpdate(true);
        formulaSeq.Append(formulaLabel.transform.DOScaleX(endScaleX, 0.22f).SetEase(Ease.OutCubic));
        formulaSeq.Join(formulaRoot.DOPunchScale(new Vector3(0.12f, 0.18f, 0f), 0.35f, 6, 0.6f));
        formulaSeq.AppendInterval(0.7f);
        formulaSeq.Append(formulaGroup.DOFade(0f, FormulaFadeDuration).SetEase(Ease.InQuad));
        formulaSeq.OnComplete(() =>
        {
            if (formulaRoot != null)
                formulaRoot.gameObject.SetActive(false);
        });
    }

    void PlayFormulaAnim(List<int> lineBases, int unit, int mult, int score)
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
        // 多排：3×20+5×20；单排：4×10；连消再 ×倍数
        var sb = new System.Text.StringBuilder();
        if (lineBases != null && lineBases.Count > 0)
        {
            for (int i = 0; i < lineBases.Count; i++)
            {
                if (i > 0) sb.Append('+');
                sb.Append(lineBases[i]).Append('x').Append(unit);
            }
        }
        else
        {
            sb.Append('0');
        }
        if (mult > 1)
            sb.Append('x').Append(mult);
        formulaLabel.text = sb.ToString();
        formulaLabel.fontSize = Mathf.RoundToInt(FormulaFontSize * FormulaBright);
        formulaLabel.color = FormulaTextColor;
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

    static void ApplyOsFont(Text label)
    {
        if (label == null) return;
        label.font = UiNumberFont.GetLegacy();
    }

    static Font ResolveOsFont()
    {
        return UiNumberFont.GetLegacy();
    }

    public static RectTransform GetFillRect()
    {
        EnsureVisible();
        if (Instance == null)
            return null;

        Transform scoreBox = Instance.transform.Find("ScoreBox");
        Transform searchRoot = scoreBox != null ? scoreBox : Instance.transform;
        Transform border = searchRoot.Find("Border");
        Transform fill = border != null ? border.Find("Fill") : searchRoot.Find("Fill");
        return fill as RectTransform;
    }

    public static RectTransform GetScoreBoxRect()
    {
        EnsureVisible();
        if (Instance == null)
            return null;

        RectTransform scoreBox = Instance.transform.Find("ScoreBox") as RectTransform;
        return scoreBox != null ? scoreBox : Instance.transform as RectTransform;
    }

    /// <summary>已结算累计分（含通关爆炸剩余块）；飞分用这个，不读还在滚动的显示分。</summary>
    public static int PeekEarnedScore()
    {
        if (Score2Manager.Instance != null)
            return Score2Manager.Instance.LogicalScore;
        return GetEarnedScore();
    }

    /// <summary>已存在的分数框；不创建 HUD（预览动画用）。</summary>
    public static RectTransform TryGetScoreBoxRect()
    {
        if (Instance == null)
            return null;
        RectTransform scoreBox = Instance.transform.Find("ScoreBox") as RectTransform;
        return scoreBox != null ? scoreBox : Instance.transform as RectTransform;
    }

    /// <summary>左上累计分数字；不创建 HUD。</summary>
    public static Text TryGetScoreLabel()
    {
        return Instance != null ? Instance.scoreLabel : null;
    }

    /// <summary>左下剩余技能数量；不创建 HUD。</summary>
    public static Text TryGetSkillRemainLabel()
    {
        return Instance != null ? Instance.skillRemainLabel : null;
    }

    /// <summary>左下技能图标；不创建 HUD。</summary>
    public static RectTransform TryGetSkillRemainIconRect()
    {
        if (Instance == null || Instance.skillRemainRoot == null || !Instance.skillRemainRoot.activeInHierarchy)
            return null;
        Transform icon = Instance.skillRemainRoot.transform.Find("Icon");
        return icon as RectTransform;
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
        RefreshScore();
        RefreshBlockGoal();
        RefreshSkillRemain();
    }

    void RefreshSkillRemain()
    {
        EnsureSkillRemainBox();
        if (skillRemainRoot == null || skillRemainLabel == null)
            return;

        bool show = !EndlessMode.Active && SkillLoadout.MaxPicks > 0;
        if (skillRemainRoot.activeSelf != show)
            skillRemainRoot.SetActive(show);
        if (!show)
            return;

        if (skillRemainLabel.font == null)
            ApplyOsFont(skillRemainLabel);
        skillRemainLabel.text = SkillLoadout.RemainingCount.ToString();
    }

    static int GetEarnedScore()
    {
        if (Score2Manager.Instance != null)
            return Score2Manager.Instance.getScore();
        if (PowerUI.Instance != null)
            return PowerUI.Instance.GetEliminatedBlockScore();
        return 0;
    }

    void RefreshScore()
    {
        if (scoreLabel == null) return;

        if (scoreLabel.font == null)
            ApplyOsFont(scoreLabel);

        scoreLabel.text = GetEarnedScore().ToString();
    }

    void RefreshBlockGoal()
    {
        if (blockGoalLabel == null) return;

        if (blockGoalLabel.font == null)
            ApplyOsFont(blockGoalLabel);

        if (EndlessMode.Active)
        {
            blockGoalLabel.text = GetEarnedScore().ToString();
            return;
        }

        int current;
        int goal;
        GetPassProgress(out current, out goal);

        if (goal > 0 && current > goal)
            current = goal;

        if (goal > 0)
            blockGoalLabel.text = current + "/" + goal;
        else
            blockGoalLabel.text = current.ToString();
    }

    static void GetPassProgress(out int current, out int goal)
    {
        current = 0;
        goal = 0;

        if (Chapter3TimedClearMode.UsesClearCountVictory)
        {
            current = Chapter3TimedClearMode.ClearCount;
            goal = Chapter3TimedClearMode.ClearTarget;
            return;
        }

        if (LevelClearPass.UsesClearPassVictory)
        {
            current = LevelClearPass.Count;
            goal = LevelClearPass.GetTarget();
            return;
        }

        current = GetEarnedScore();
        goal = LevelGoalUtil.GetTargetScore();
    }

    public static void PingNoSkill()
    {
        if (SkillUseOverlayUi.IsOpen)
            return;
        if (Instance == null || !Instance.gameObject.activeInHierarchy)
            return;
        Instance.ShowNoSkillToast();
    }

    void Update()
    {
        if (!PressedTab())
            return;
        if (SkillUseOverlayUi.IsOpen)
            return;
        if (SkillLoadout.RemainingCount > 0)
            return;
        ShowNoSkillToast();
    }

    static bool PressedTab()
    {
        if (Input.GetKeyDown(KeyCode.Tab))
            return true;
        Keyboard kb = Keyboard.current;
        return kb != null && kb.tabKey.wasPressedThisFrame;
    }

    void ShowNoSkillToast()
    {
        EnsureNoSkillToast();
        if (noSkillToastGroup == null || noSkillToastLabel == null)
            return;

        string msg = LocalizationManager.GetText("SkillUse_NoneLeft");
        if (string.IsNullOrEmpty(msg) || msg == "SkillUse_NoneLeft")
            msg = "无技能可用";
        noSkillToastLabel.text = msg;
        Font toastFont = LocalizationManager.GetCurrentOsFont(28);
        if (toastFont != null)
            noSkillToastLabel.font = toastFont;
        if (noSkillToastLabel.font == null)
            noSkillToastLabel.font = Resources.GetBuiltinResource<Font>("Arial.ttf");

        if (noSkillToastCo != null)
            StopCoroutine(noSkillToastCo);
        noSkillToastRoot.SetActive(true);
        noSkillToastGroup.alpha = 1f;
        if (Time.unscaledTime - lastNoSkillSfxTime > 0.05f)
        {
            lastNoSkillSfxTime = Time.unscaledTime;
            try { MainManager.PlayDonotMp3(); } catch { /* donot.mp3 未就绪时仍出提示 */ }
        }
        noSkillToastCo = StartCoroutine(FadeNoSkillToast());
    }

    IEnumerator FadeNoSkillToast()
    {
        float t = 0f;
        while (t < 1f && noSkillToastGroup != null)
        {
            t += Time.unscaledDeltaTime;
            noSkillToastGroup.alpha = Mathf.Clamp01(1f - t);
            yield return null;
        }
        if (noSkillToastRoot != null)
            noSkillToastRoot.SetActive(false);
        noSkillToastCo = null;
    }

    void EnsureNoSkillToast()
    {
        if (noSkillToastRoot != null && noSkillToastGroup != null && noSkillToastLabel != null)
            return;

        Transform parent = ResolveParent();
        if (parent == null)
            parent = transform;

        if (noSkillToastRoot != null)
            Destroy(noSkillToastRoot);

        noSkillToastRoot = new GameObject("NoSkillToast", typeof(RectTransform), typeof(CanvasGroup));
        noSkillToastRoot.transform.SetParent(parent, false);
        noSkillToastGroup = noSkillToastRoot.GetComponent<CanvasGroup>();
        noSkillToastGroup.blocksRaycasts = false;
        noSkillToastGroup.interactable = false;

        RectTransform rt = noSkillToastRoot.GetComponent<RectTransform>();
        rt.anchorMin = new Vector2(0.5f, 0.5f);
        rt.anchorMax = new Vector2(0.5f, 0.5f);
        rt.pivot = new Vector2(0.5f, 0.5f);
        rt.anchoredPosition = new Vector2(0f, 180f);
        rt.sizeDelta = new Vector2(460f, 96f);

        GameObject fillGo = CreateImageRect("Fill", noSkillToastRoot.transform, Vector2.zero, new Vector2(460f, 96f));
        fillGo.GetComponent<Image>().color = FillColor;
        Outline line = fillGo.AddComponent<Outline>();
        line.effectColor = BorderColor;
        line.effectDistance = new Vector2(2f, -2f);

        GameObject textGo = new GameObject("Text", typeof(RectTransform));
        textGo.transform.SetParent(noSkillToastRoot.transform, false);
        RectTransform textRt = textGo.GetComponent<RectTransform>();
        textRt.anchorMin = Vector2.zero;
        textRt.anchorMax = Vector2.one;
        textRt.offsetMin = Vector2.zero;
        textRt.offsetMax = Vector2.zero;
        noSkillToastLabel = textGo.AddComponent<Text>();
        noSkillToastLabel.alignment = TextAnchor.MiddleCenter;
        noSkillToastLabel.fontSize = 28;
        noSkillToastLabel.fontStyle = FontStyle.Bold;
        noSkillToastLabel.color = Color.white;
        noSkillToastLabel.raycastTarget = false;
        noSkillToastLabel.horizontalOverflow = HorizontalWrapMode.Overflow;
        noSkillToastLabel.verticalOverflow = VerticalWrapMode.Overflow;
        noSkillToastLabel.text = "无技能可用";
        Font toastFont = LocalizationManager.GetCurrentOsFont(28);
        if (toastFont != null)
            noSkillToastLabel.font = toastFont;
        noSkillToastRoot.SetActive(false);
    }

    void OnEnable()
    {
        SkillLoadout.OnRemainingChanged += RefreshSkillRemain;
        RefreshSkillRemain();
    }

    void OnDisable()
    {
        SkillLoadout.OnRemainingChanged -= RefreshSkillRemain;
        if (skillRemainRoot != null)
            skillRemainRoot.SetActive(false);
    }

    void OnDestroy()
    {
        SkillLoadout.OnRemainingChanged -= RefreshSkillRemain;
        if (formulaSeq != null && formulaSeq.IsActive())
            formulaSeq.Kill();
        if (skillRemainRoot != null)
            Destroy(skillRemainRoot);
        if (noSkillToastRoot != null)
            Destroy(noSkillToastRoot);
        if (Instance == this)
            Instance = null;
    }
}
