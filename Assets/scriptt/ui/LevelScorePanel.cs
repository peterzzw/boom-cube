using UnityEngine;
using UnityEngine.UI;
using UnityEngine.InputSystem;
using DG.Tweening;
using System.Collections;
using System.Collections.Generic;

/// <summary>
/// 游戏左上角：过关分数进度条。左下技能与金币收成同一组资源条。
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
    static readonly Color DeductTextColor = new Color(1f, 0.32f, 0.28f, 1f);

    const string SkillRemainHudName = "SkillRemainHud";
    const string GoldHudName = "GoldCountHud";
    const string GoldBalanceHudName = "GoldBalanceHud";
    const string LevelIndexHudName = "LevelIndexHud";
    const string ResourceDockName = "ResourceDock";
    const float DockLeft = 18f;
    const float DockBottom = 24f;
    const float DockRight = 18f;
    const float DockTop = 24f;
    const float ChipW = 128f;
    const float ChipH = 40f;
    const float ChipGap = 6f;
    const float ChipIcon = 28f;
    const float ChipIconWell = 32f;
    const float BalanceChipW = 148f;
    const float BalanceAvatar = 32f;
    const float BalanceCoin = 20f;
    const float LevelChipMinW = 92f;
    const float LevelChipMaxW = 168f;
    const float LevelChipGap = 8f;
    const int ChipFont = 24;
    const int ChipFontMin = 11;
    const int LevelChipFont = 16;
    static readonly Color ChipFill = new Color(0.055f, 0.075f, 0.145f, 0.92f);
    static readonly Color GoldInk = new Color(1f, 0.86f, 0.34f, 1f);
    static readonly Color SkillInk = new Color(0.55f, 0.95f, 1f, 1f);
    static readonly Color GoldEdge = new Color(1f, 0.84f, 0.18f, 0.38f);
    static readonly Color SkillEdge = new Color(0.25f, 0.92f, 1f, 0.38f);

    static Sprite cachedSprite;
    static Sprite cachedSkillRemainSprite;
    static Sprite cachedProfileSprite;
    static Sprite cachedChipSprite;
    static Sprite cachedCircleSprite;
    // OS font via LocalizationManager.GetCurrentOsFont


    Text scoreLabel;
    Image scoreCoin;
    Text blockGoalLabel;
    Text blockGoalTargetLabel;
    Image clearProgressFill;
    GameObject resourceDock;
    GameObject skillRemainRoot;
    Text skillRemainLabel;
    GameObject goldHudRoot;
    Image goldHudIcon;
    Text goldHudLabel;
    GameObject goldBalanceRoot;
    Image goldBalanceIcon;
    Image goldBalanceCoin;
    Text goldBalanceLabel;
    Text goldBalancePlus;
    GameObject goldSyncBubble;
    CanvasGroup goldSyncBubbleGroup;
    Text goldSyncBubbleLabel;
    static Sprite goldSyncTailSprite;
    GameObject levelIndexRoot;
    Text levelIndexLabel;
    GameObject noSkillToastRoot;
    CanvasGroup noSkillToastGroup;
    Text noSkillToastLabel;
    Coroutine noSkillToastCo;
    float lastNoSkillSfxTime = -999f;
    RectTransform formulaRoot;
    CanvasGroup formulaGroup;
    Text formulaLabel;
    Sequence formulaSeq;
    Tween balanceCountTween;
    bool goldSyncBubbleCoRunning;
    Tween runGoldCountTween;
    Tween goalOverflowPulse;
    bool countingBalance;
    bool countingRunGold;
    bool goalOverflowPulseOn;
    bool goalSplitLayoutOn;

    static LevelScorePanel()
    {
        cachedSprite = LoadWhiteSprite();
    }

    static bool hiddenForVictory;

    public static void PauseWorldFx()
    {
        if (Instance == null)
            return;
        if (Instance.formulaSeq != null && Instance.formulaSeq.IsActive())
            Instance.formulaSeq.Pause();
        if (Instance.goalOverflowPulse != null && Instance.goalOverflowPulse.IsActive())
            Instance.goalOverflowPulse.Pause();
    }

    public static void ResumeWorldFx()
    {
        if (Instance == null)
            return;
        if (Instance.formulaSeq != null && Instance.formulaSeq.IsActive())
            Instance.formulaSeq.Play();
        if (Instance.goalOverflowPulse != null && Instance.goalOverflowPulse.IsActive())
            Instance.goalOverflowPulse.Play();
    }

    public static void EnsureVisible()
    {
        if (hiddenForVictory)
            return;
        if (Level1.IsClearTutorialRunning)
            return;

        if (Instance != null && Instance.blockGoalLabel != null)
        {
            RestoreHudVisuals();
            Instance.StripLegacyScoreBox();
            Instance.EnsureSkillRemainBox();
            Instance.EnsureGoldHud();
            Instance.EnsureGoldBalanceHud();
            Instance.EnsureLevelIndexHud();
            Instance.HideFormulaCoinLeftover();
            if (Instance.formulaRoot != null)
                Instance.formulaRoot.gameObject.SetActive(false);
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

    /// <summary>扣分：分数条下方弹出红色 -N，与加分公式同一套展开动画。</summary>
    public static void ShowScoreDeduct(int lost)
    {
        if (lost <= 0)
            return;
        EnsureVisible();
        if (Instance == null)
            return;
        Instance.PlayDeductAnim(lost);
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
        rootRt.sizeDelta = new Vector2(boxOuterW, boxOuterH);

        blockGoalLabel = CreateFramedBox(
            "BlockGoalBox", transform, Vector2.zero, boxOuterW, boxOuterH, "0/0");
        StripLegacyScoreBox();
        EnsureSkillRemainBox();
        EnsureGoldHud();
        EnsureGoldBalanceHud();
        EnsureLevelIndexHud();
        BuildFormulaLabel();
    }

    void StripLegacyScoreBox()
    {
        Transform leftover = transform.Find("ScoreBox");
        if (leftover != null)
            Destroy(leftover.gameObject);
        scoreLabel = null;
        scoreCoin = null;

        RectTransform rootRt = transform as RectTransform;
        if (rootRt != null)
        {
            float boxOuterW = PanelWidth + 12f;
            float boxOuterH = PanelHeight + 12f;
            rootRt.sizeDelta = new Vector2(boxOuterW, boxOuterH);
        }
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

        if (name == "BlockGoalBox")
        {
            GameObject barGo = CreateImageRect("ProgressFill", fillGo.transform, Vector2.zero, Vector2.zero);
            RectTransform barRt = barGo.GetComponent<RectTransform>();
            barRt.anchorMin = Vector2.zero;
            barRt.anchorMax = Vector2.one;
            barRt.offsetMin = Vector2.zero;
            barRt.offsetMax = Vector2.zero;
            clearProgressFill = barGo.GetComponent<Image>();
            clearProgressFill.color = new Color(0.12f, 0.78f, 0.92f, 0.88f);
            clearProgressFill.type = Image.Type.Filled;
            clearProgressFill.fillMethod = Image.FillMethod.Horizontal;
            clearProgressFill.fillOrigin = (int)Image.OriginHorizontal.Left;
            clearProgressFill.fillAmount = 0f;
            if (fillGo.GetComponent<RectMask2D>() == null)
                fillGo.AddComponent<RectMask2D>();
        }

        GameObject textGo = new GameObject("ValueText", typeof(RectTransform));
        textGo.transform.SetParent(fillGo.transform, false);
        textGo.transform.SetAsLastSibling();

        RectTransform textRt = textGo.GetComponent<RectTransform>();
        textRt.anchorMin = Vector2.zero;
        textRt.anchorMax = Vector2.one;
        textRt.offsetMin = new Vector2(14f, 10f);
        textRt.offsetMax = new Vector2(-14f, -10f);

        Text label = textGo.AddComponent<Text>();
        label.alignment = TextAnchor.MiddleCenter;
        label.fontSize = 26;
        label.resizeTextForBestFit = true;
        label.resizeTextMinSize = 10;
        label.resizeTextMaxSize = 26;
        label.color = Color.white;
        label.raycastTarget = false;
        label.horizontalOverflow = HorizontalWrapMode.Overflow;
        label.verticalOverflow = VerticalWrapMode.Overflow;
        label.supportRichText = false;
        label.text = initialText;
        ApplyOsFont(label);
        Outline textOutline = textGo.AddComponent<Outline>();
        textOutline.effectColor = new Color(0f, 0f, 0f, 0.78f);
        textOutline.effectDistance = new Vector2(1.2f, -1.2f);

        if (name == "BlockGoalBox")
            CreateGoalTargetLabel(fillGo.transform, label);

        return label;
    }

    void CreateGoalTargetLabel(Transform fill, Text currentLabel)
    {
        if (blockGoalTargetLabel != null)
            return;

        GameObject goalGo = new GameObject("GoalText", typeof(RectTransform));
        goalGo.transform.SetParent(fill, false);
        goalGo.transform.SetAsLastSibling();

        Text goal = goalGo.AddComponent<Text>();
        goal.alignment = TextAnchor.MiddleLeft;
        goal.fontSize = currentLabel.fontSize;
        goal.resizeTextForBestFit = false;
        goal.color = Color.white;
        goal.raycastTarget = false;
        goal.horizontalOverflow = HorizontalWrapMode.Overflow;
        goal.verticalOverflow = VerticalWrapMode.Overflow;
        goal.supportRichText = false;
        goal.text = "";
        ApplyOsFont(goal);
        Outline outline = goalGo.AddComponent<Outline>();
        outline.effectColor = new Color(0f, 0f, 0f, 0.78f);
        outline.effectDistance = new Vector2(1.2f, -1.2f);
        blockGoalTargetLabel = goal;
        goalGo.SetActive(false);
    }

    void EnsureGoalFillMask()
    {
        if (blockGoalLabel == null)
            return;
        Transform fill = blockGoalLabel.transform.parent;
        if (fill == null)
            return;
        if (fill.GetComponent<RectMask2D>() == null)
            fill.gameObject.AddComponent<RectMask2D>();
    }

    void EnsureGoalSplitLabels()
    {
        if (blockGoalLabel == null)
            return;
        if (blockGoalTargetLabel == null)
            CreateGoalTargetLabel(blockGoalLabel.transform.parent, blockGoalLabel);
    }

    void ApplyGoalSplitLayout()
    {
        if (blockGoalLabel == null || blockGoalTargetLabel == null)
            return;
        if (goalSplitLayoutOn)
            return;

        RectTransform curRt = blockGoalLabel.rectTransform;
        curRt.anchorMin = new Vector2(0.5f, 0f);
        curRt.anchorMax = new Vector2(0.5f, 1f);
        curRt.pivot = new Vector2(1f, 0.5f);
        curRt.sizeDelta = new Vector2(92f, -20f);
        curRt.anchoredPosition = Vector2.zero;
        blockGoalLabel.alignment = TextAnchor.MiddleRight;
        blockGoalLabel.resizeTextForBestFit = false;

        RectTransform goalRt = blockGoalTargetLabel.rectTransform;
        goalRt.anchorMin = new Vector2(0.5f, 0f);
        goalRt.anchorMax = new Vector2(0.5f, 1f);
        goalRt.pivot = new Vector2(0f, 0.5f);
        goalRt.sizeDelta = new Vector2(92f, -20f);
        goalRt.anchoredPosition = Vector2.zero;
        blockGoalTargetLabel.alignment = TextAnchor.MiddleLeft;
        blockGoalTargetLabel.resizeTextForBestFit = false;
        blockGoalTargetLabel.gameObject.SetActive(true);
        goalSplitLayoutOn = true;
    }

    void ApplyGoalSingleLayout()
    {
        if (blockGoalLabel == null)
            return;
        if (!goalSplitLayoutOn && blockGoalTargetLabel != null && !blockGoalTargetLabel.gameObject.activeSelf)
            return;
        RectTransform curRt = blockGoalLabel.rectTransform;
        curRt.anchorMin = Vector2.zero;
        curRt.anchorMax = Vector2.one;
        curRt.pivot = new Vector2(0.5f, 0.5f);
        curRt.offsetMin = new Vector2(14f, 10f);
        curRt.offsetMax = new Vector2(-14f, -10f);
        curRt.anchoredPosition = Vector2.zero;
        blockGoalLabel.alignment = TextAnchor.MiddleCenter;
        if (blockGoalTargetLabel != null)
            blockGoalTargetLabel.gameObject.SetActive(false);
        goalSplitLayoutOn = false;
    }

    void EnsureScoreCoin()
    {
        if (scoreLabel == null)
            return;

        Transform fill = scoreLabel.transform.parent;
        if (fill != null && fill.name == "ScoreRow")
            fill = fill.parent;
        if (fill == null)
            return;

        Transform rowT = fill.Find("ScoreRow");
        if (rowT == null && scoreLabel.transform.parent != null && scoreLabel.transform.parent.name == "ScoreRow")
            rowT = scoreLabel.transform.parent;

        if (rowT == null)
        {
            var rowGo = new GameObject("ScoreRow", typeof(RectTransform), typeof(HorizontalLayoutGroup));
            rowGo.transform.SetParent(fill, false);
            rowGo.transform.SetAsLastSibling();
            var rowRt = rowGo.GetComponent<RectTransform>();
            rowRt.anchorMin = Vector2.zero;
            rowRt.anchorMax = Vector2.one;
            rowRt.offsetMin = new Vector2(8f, 2f);
            rowRt.offsetMax = new Vector2(-8f, -2f);
            var hlg = rowGo.GetComponent<HorizontalLayoutGroup>();
            hlg.spacing = 4f;
            hlg.childAlignment = TextAnchor.MiddleCenter;
            hlg.childControlWidth = true;
            hlg.childControlHeight = true;
            hlg.childForceExpandWidth = false;
            hlg.childForceExpandHeight = false;
            rowT = rowGo.transform;

            scoreLabel.transform.SetParent(rowT, false);
            RectTransform textRt = scoreLabel.rectTransform;
            textRt.anchorMin = new Vector2(0.5f, 0.5f);
            textRt.anchorMax = new Vector2(0.5f, 0.5f);
            textRt.pivot = new Vector2(1f, 0.5f);
            textRt.anchoredPosition = Vector2.zero;
            scoreLabel.alignment = TextAnchor.MiddleRight;
            if (scoreLabel.GetComponent<ContentSizeFitter>() == null)
            {
                var fit = scoreLabel.gameObject.AddComponent<ContentSizeFitter>();
                fit.horizontalFit = ContentSizeFitter.FitMode.PreferredSize;
                fit.verticalFit = ContentSizeFitter.FitMode.PreferredSize;
            }
        }

        scoreCoin = rowT.Find("Coin") != null ? rowT.Find("Coin").GetComponent<Image>() : scoreCoin;
        if (scoreCoin == null)
        {
            var coinGo = new GameObject("Coin", typeof(RectTransform), typeof(CanvasRenderer), typeof(Image), typeof(LayoutElement));
            coinGo.transform.SetParent(rowT, false);
            coinGo.transform.SetAsLastSibling();
            scoreCoin = coinGo.GetComponent<Image>();
            var coinLe = coinGo.GetComponent<LayoutElement>();
            coinLe.preferredWidth = 26f;
            coinLe.preferredHeight = 26f;
            coinLe.minWidth = 22f;
            coinLe.minHeight = 22f;
        }

        scoreCoin.sprite = GoldWallet.GetCoinSprite();
        scoreCoin.preserveAspect = true;
        scoreCoin.raycastTarget = false;
        scoreCoin.color = Color.white;
        scoreCoin.gameObject.SetActive(false);
    }

    void EnsureResourceDock()
    {
        Transform parent = ResolveParent();
        if (parent == null)
            return;
        if (resourceDock == null || resourceDock.transform.parent != parent)
        {
            Transform leftover = parent.Find(ResourceDockName);
            if (leftover != null)
                Destroy(leftover.gameObject);

            resourceDock = new GameObject(ResourceDockName, typeof(RectTransform), typeof(VerticalLayoutGroup), typeof(ContentSizeFitter));
            resourceDock.transform.SetParent(parent, false);
        }

        RectTransform rt = resourceDock.GetComponent<RectTransform>();
        rt.anchorMin = rt.anchorMax = rt.pivot = new Vector2(0f, 0f);
        rt.anchoredPosition = new Vector2(DockLeft, DockBottom);
        rt.sizeDelta = new Vector2(ChipW, ChipH * 2f + ChipGap);
        rt.localScale = Vector3.one;
        rt.localRotation = Quaternion.identity;

        var vlg = resourceDock.GetComponent<VerticalLayoutGroup>();
        vlg.padding = new RectOffset(0, 0, 0, 0);
        vlg.spacing = ChipGap;
        vlg.childAlignment = TextAnchor.LowerLeft;
        vlg.childControlWidth = true;
        vlg.childControlHeight = true;
        vlg.childForceExpandWidth = true;
        vlg.childForceExpandHeight = false;

        var fitter = resourceDock.GetComponent<ContentSizeFitter>();
        fitter.horizontalFit = ContentSizeFitter.FitMode.Unconstrained;
        fitter.verticalFit = ContentSizeFitter.FitMode.PreferredSize;
    }

    bool IsStyledChip(GameObject root)
    {
        return root != null
            && root.transform.Find("ChipBg") != null
            && root.transform.Find("IconWell") != null;
    }

    void EnsureSkillRemainBox()
    {
        EnsureResourceDock();
        if (IsStyledChip(skillRemainRoot) && resourceDock != null
            && skillRemainRoot.transform.parent == resourceDock.transform)
        {
            FitResourceChipLabel(skillRemainLabel);
            WireSkillRemainClick();
            return;
        }

        Transform oldChild = transform.Find("SkillRemainBox");
        if (oldChild != null)
            Destroy(oldChild.gameObject);

        if (skillRemainRoot != null)
            Destroy(skillRemainRoot);
        skillRemainRoot = null;
        skillRemainLabel = null;

        Transform parent = resourceDock != null ? resourceDock.transform : ResolveParent();
        if (parent == null)
            return;

        Transform leftover = parent.Find(SkillRemainHudName);
        if (leftover != null)
            Destroy(leftover.gameObject);
        Transform canvasLeftover = ResolveParent() != null ? ResolveParent().Find(SkillRemainHudName) : null;
        if (canvasLeftover != null && canvasLeftover != leftover)
            Destroy(canvasLeftover.gameObject);

        skillRemainRoot = BuildResourceChip(
            SkillRemainHudName,
            parent,
            GetSkillRemainSprite(),
            SkillInk,
            SkillEdge,
            out _,
            out skillRemainLabel);
        skillRemainRoot.transform.SetAsLastSibling();
        if (skillRemainLabel != null)
            SetChipText(skillRemainLabel, "0");
        WireSkillRemainClick();
    }

    void WireSkillRemainClick()
    {
        if (skillRemainRoot == null)
            return;

        Transform hitT = skillRemainRoot.transform.Find("Hit");
        GameObject hitGo;
        if (hitT == null)
        {
            hitGo = new GameObject("Hit", typeof(RectTransform), typeof(CanvasRenderer), typeof(Image), typeof(Button));
            hitGo.transform.SetParent(skillRemainRoot.transform, false);
            RectTransform rt = hitGo.GetComponent<RectTransform>();
            rt.anchorMin = Vector2.zero;
            rt.anchorMax = Vector2.one;
            rt.offsetMin = Vector2.zero;
            rt.offsetMax = Vector2.zero;
            Image img = hitGo.GetComponent<Image>();
            img.color = new Color(1f, 1f, 1f, 0f);
            img.raycastTarget = true;
        }
        else
        {
            hitGo = hitT.gameObject;
        }

        Button btn = hitGo.GetComponent<Button>();
        if (btn == null)
            btn = hitGo.AddComponent<Button>();
        btn.transition = Selectable.Transition.None;
        btn.navigation = new Navigation { mode = Navigation.Mode.None };
        btn.onClick.RemoveAllListeners();
        btn.onClick.AddListener(OnSkillRemainClicked);
    }

    void OnSkillRemainClicked()
    {
        SkillUseOverlayUi.TryOpenFromHud();
    }

    void EnsureGoldHud()
    {
        EnsureResourceDock();
        if (IsStyledChip(goldHudRoot) && resourceDock != null
            && goldHudRoot.transform.parent == resourceDock.transform)
        {
            FitResourceChipLabel(goldHudLabel);
            return;
        }

        if (goldHudRoot != null)
            Destroy(goldHudRoot);
        goldHudRoot = null;
        goldHudIcon = null;
        goldHudLabel = null;

        Transform parent = resourceDock != null ? resourceDock.transform : ResolveParent();
        if (parent == null)
            return;

        Transform leftover = parent.Find(GoldHudName);
        if (leftover != null)
            Destroy(leftover.gameObject);
        Transform canvasParent = ResolveParent();
        Transform canvasLeftover = canvasParent != null ? canvasParent.Find(GoldHudName) : null;
        if (canvasLeftover != null && canvasLeftover != leftover)
            Destroy(canvasLeftover.gameObject);

        goldHudRoot = BuildResourceChip(
            GoldHudName,
            parent,
            GoldWallet.GetCoinSprite(),
            GoldInk,
            GoldEdge,
            out goldHudIcon,
            out goldHudLabel);
        goldHudRoot.transform.SetAsFirstSibling();
        RefreshGoldHud();
    }

    void EnsureGoldBalanceHud()
    {
        if (IsGoldBalanceChip(goldBalanceRoot))
        {
            RefreshGoldBalanceHud();
            return;
        }

        if (goldSyncBubbleCoRunning)
            DOTween.Kill("GoldSyncBubble");
        if (goldBalanceRoot != null)
            Destroy(goldBalanceRoot);
        goldBalanceRoot = null;
        goldBalanceIcon = null;
        goldBalanceCoin = null;
        goldBalanceLabel = null;
        goldBalancePlus = null;
        goldSyncBubble = null;
        goldSyncBubbleGroup = null;
        goldSyncBubbleLabel = null;

        Transform parent = ResolveParent();
        if (parent == null)
            return;

        Transform leftover = parent.Find(GoldBalanceHudName);
        if (leftover != null)
            Destroy(leftover.gameObject);

        goldBalanceRoot = BuildGoldBalanceChip(parent);
        RefreshGoldBalanceHud();
    }

    bool IsGoldBalanceChip(GameObject root)
    {
        if (root == null)
            return false;
        Transform text = root.transform.Find("ValueRow/ValueText");
        if (text == null || text.GetComponent<ContentSizeFitter>() != null)
            return false;
        return root.transform.Find("ChipBg") != null
            && root.transform.Find("Icon") != null
            && root.transform.Find("ValueRow/SuffixCoin") != null
            && root.transform.Find("PlusText") != null;
    }

    GameObject BuildGoldBalanceChip(Transform parent)
    {
        var go = new GameObject(GoldBalanceHudName, typeof(RectTransform));
        go.transform.SetParent(parent, false);

        RectTransform boxRt = go.GetComponent<RectTransform>();
        boxRt.anchorMin = boxRt.anchorMax = boxRt.pivot = new Vector2(1f, 1f);
        boxRt.anchoredPosition = new Vector2(-DockRight, -DockTop);
        boxRt.sizeDelta = new Vector2(BalanceChipW, ChipH);

        var bgGo = new GameObject("ChipBg", typeof(RectTransform), typeof(CanvasRenderer), typeof(Image), typeof(Shadow), typeof(Outline));
        bgGo.transform.SetParent(go.transform, false);
        RectTransform bgRt = bgGo.GetComponent<RectTransform>();
        bgRt.anchorMin = Vector2.zero;
        bgRt.anchorMax = Vector2.one;
        bgRt.offsetMin = Vector2.zero;
        bgRt.offsetMax = Vector2.zero;
        Image bg = bgGo.GetComponent<Image>();
        bg.sprite = GetChipSprite();
        bg.type = Image.Type.Sliced;
        bg.color = ChipFill;
        bg.raycastTarget = false;
        var shadow = bgGo.GetComponent<Shadow>();
        shadow.effectColor = new Color(0f, 0f, 0f, 0.4f);
        shadow.effectDistance = new Vector2(0f, -2f);
        var ol = bgGo.GetComponent<Outline>();
        ol.effectColor = GoldEdge;
        ol.effectDistance = new Vector2(1f, -1f);

        GameObject accentGo = CreateImageRect("Accent", go.transform, Vector2.zero, new Vector2(3f, ChipH - 14f));
        RectTransform accentRt = accentGo.GetComponent<RectTransform>();
        accentRt.anchorMin = accentRt.anchorMax = accentRt.pivot = new Vector2(0f, 0.5f);
        accentRt.anchoredPosition = new Vector2(5f, 0f);
        accentRt.sizeDelta = new Vector2(3f, ChipH - 14f);
        Image accent = accentGo.GetComponent<Image>();
        accent.color = new Color(GoldInk.r, GoldInk.g, GoldInk.b, 0.9f);

        GameObject iconGo = CreateImageRect("Icon", go.transform, Vector2.zero, new Vector2(BalanceAvatar, BalanceAvatar));
        RectTransform iconRt = iconGo.GetComponent<RectTransform>();
        iconRt.anchorMin = iconRt.anchorMax = iconRt.pivot = new Vector2(0f, 0.5f);
        iconRt.anchoredPosition = new Vector2(14f, 0f);
        iconRt.sizeDelta = new Vector2(BalanceAvatar, BalanceAvatar);
        goldBalanceIcon = iconGo.GetComponent<Image>();
        goldBalanceIcon.preserveAspect = true;
        goldBalanceIcon.raycastTarget = false;
        goldBalanceIcon.color = Color.white;
        goldBalanceIcon.sprite = GetProfileUserSprite();

        GameObject rowGo = new GameObject("ValueRow", typeof(RectTransform));
        rowGo.transform.SetParent(go.transform, false);
        RectTransform rowRt = rowGo.GetComponent<RectTransform>();
        rowRt.anchorMin = Vector2.zero;
        rowRt.anchorMax = Vector2.one;
        rowRt.offsetMin = new Vector2(50f, 0f);
        rowRt.offsetMax = new Vector2(-8f, -2f);

        GameObject coinGo = CreateImageRect("SuffixCoin", rowGo.transform, Vector2.zero, new Vector2(BalanceCoin, BalanceCoin));
        RectTransform coinRt = coinGo.GetComponent<RectTransform>();
        coinRt.anchorMin = coinRt.anchorMax = coinRt.pivot = new Vector2(1f, 0.5f);
        coinRt.anchoredPosition = Vector2.zero;
        coinRt.sizeDelta = new Vector2(BalanceCoin, BalanceCoin);
        goldBalanceCoin = coinGo.GetComponent<Image>();
        goldBalanceCoin.preserveAspect = true;
        goldBalanceCoin.raycastTarget = false;
        goldBalanceCoin.color = Color.white;
        goldBalanceCoin.sprite = GoldWallet.GetCoinSprite();

        GameObject textGo = new GameObject("ValueText", typeof(RectTransform));
        textGo.transform.SetParent(rowGo.transform, false);
        RectTransform textRt = textGo.GetComponent<RectTransform>();
        textRt.anchorMin = Vector2.zero;
        textRt.anchorMax = Vector2.one;
        textRt.offsetMin = Vector2.zero;
        textRt.offsetMax = new Vector2(-(BalanceCoin + 4f), 0f);
        goldBalanceLabel = textGo.AddComponent<Text>();
        goldBalanceLabel.alignment = TextAnchor.MiddleRight;
        goldBalanceLabel.fontSize = ChipFont;
        goldBalanceLabel.resizeTextForBestFit = false;
        goldBalanceLabel.fontStyle = FontStyle.Bold;
        goldBalanceLabel.color = GoldInk;
        goldBalanceLabel.raycastTarget = false;
        goldBalanceLabel.horizontalOverflow = HorizontalWrapMode.Overflow;
        goldBalanceLabel.verticalOverflow = VerticalWrapMode.Overflow;
        goldBalanceLabel.supportRichText = false;
        goldBalanceLabel.text = "0";
        ApplyOsFont(goldBalanceLabel);
        Outline countOutline = textGo.AddComponent<Outline>();
        countOutline.effectColor = new Color(0f, 0f, 0f, 0.7f);
        countOutline.effectDistance = new Vector2(1f, -1f);
        Shadow countShadow = textGo.AddComponent<Shadow>();
        countShadow.effectColor = new Color(GoldInk.r, GoldInk.g, GoldInk.b, 0.18f);
        countShadow.effectDistance = new Vector2(0f, -1.4f);

        EnsureGoldBalancePlus(go.transform);
        return go;
    }

    void EnsureGoldBalancePlus(Transform chip)
    {
        if (chip == null)
            return;
        Transform existing = chip.Find("PlusText");
        GameObject plusGo = existing != null ? existing.gameObject : new GameObject("PlusText", typeof(RectTransform));
        if (existing == null)
            plusGo.transform.SetParent(chip, false);
        RectTransform plusRt = plusGo.GetComponent<RectTransform>();
        plusRt.anchorMin = plusRt.anchorMax = plusRt.pivot = new Vector2(0.5f, 1f);
        plusRt.anchoredPosition = new Vector2(0f, 8f);
        plusRt.sizeDelta = new Vector2(180f, 36f);
        plusRt.localScale = Vector3.one;
        goldBalancePlus = plusGo.GetComponent<Text>();
        if (goldBalancePlus == null)
            goldBalancePlus = plusGo.AddComponent<Text>();
        goldBalancePlus.alignment = TextAnchor.LowerCenter;
        goldBalancePlus.fontSize = 22;
        goldBalancePlus.fontStyle = FontStyle.Bold;
        goldBalancePlus.color = GoldInk;
        goldBalancePlus.raycastTarget = false;
        goldBalancePlus.horizontalOverflow = HorizontalWrapMode.Overflow;
        goldBalancePlus.verticalOverflow = VerticalWrapMode.Overflow;
        goldBalancePlus.supportRichText = false;
        goldBalancePlus.text = "";
        ApplyOsFont(goldBalancePlus);
        if (plusGo.GetComponent<Outline>() == null)
        {
            Outline plusOl = plusGo.AddComponent<Outline>();
            plusOl.effectColor = new Color(0f, 0f, 0f, 0.75f);
            plusOl.effectDistance = new Vector2(1.2f, -1.2f);
        }
        plusGo.SetActive(false);
    }

    /// <summary>回收入账后，在总金币按钮下方提示资产会进正式版。</summary>
    public static void ShowGoldSyncBubble()
    {
        if (Instance == null)
            return;
        Instance.PresentGoldSyncBubble();
    }

    void PresentGoldSyncBubble()
    {
        EnsureGoldBalanceHud();
        if (goldBalanceRoot == null)
            return;
        EnsureGoldSyncBubble();
        if (goldSyncBubble == null || goldSyncBubbleGroup == null || goldSyncBubbleLabel == null)
            return;

        string msg = LocalizationManager.GetText("Gold_SyncsToRelease");
        if (string.IsNullOrEmpty(msg) || msg == "Gold_SyncsToRelease")
            msg = "金币资产会同步到正式版本";
        goldSyncBubbleLabel.text = msg;
        Font font = LocalizationManager.GetCurrentOsFont(15);
        if (font != null)
            goldSyncBubbleLabel.font = font;
        if (goldSyncBubbleLabel.font == null)
            goldSyncBubbleLabel.font = Resources.GetBuiltinResource<Font>("Arial.ttf");
        FitGoldSyncBubble();

        goldSyncBubble.transform.SetAsLastSibling();
        goldSyncBubble.SetActive(true);
        RectTransform rt = goldSyncBubble.GetComponent<RectTransform>();
        rt.localScale = new Vector3(0.86f, 0.86f, 1f);
        goldSyncBubbleGroup.alpha = 0f;
        DOTween.Kill("GoldSyncBubble");
        goldSyncBubbleCoRunning = true;
        Sequence seq = DOTween.Sequence().SetUpdate(true).SetId("GoldSyncBubble");
        seq.Append(goldSyncBubbleGroup.DOFade(1f, 0.16f));
        seq.Join(rt.DOScale(1f, 0.22f).SetEase(Ease.OutBack));
        seq.AppendInterval(2.3f);
        seq.Append(goldSyncBubbleGroup.DOFade(0f, 0.28f));
        seq.OnComplete(() =>
        {
            goldSyncBubbleCoRunning = false;
            if (goldSyncBubble != null)
                goldSyncBubble.SetActive(false);
        });
        seq.OnKill(() => goldSyncBubbleCoRunning = false);
    }

    void EnsureGoldSyncBubble()
    {
        if (goldBalanceRoot == null)
            return;
        if (goldSyncBubble != null && goldSyncBubbleGroup != null && goldSyncBubbleLabel != null
            && goldSyncBubble.transform.parent == goldBalanceRoot.transform)
            return;

        if (goldSyncBubble != null)
            Destroy(goldSyncBubble);

        goldSyncBubble = new GameObject("GoldSyncBubble", typeof(RectTransform), typeof(CanvasGroup));
        goldSyncBubble.transform.SetParent(goldBalanceRoot.transform, false);
        goldSyncBubbleGroup = goldSyncBubble.GetComponent<CanvasGroup>();
        goldSyncBubbleGroup.blocksRaycasts = false;
        goldSyncBubbleGroup.interactable = false;

        RectTransform rt = goldSyncBubble.GetComponent<RectTransform>();
        rt.anchorMin = rt.anchorMax = rt.pivot = new Vector2(1f, 0f);
        rt.pivot = new Vector2(1f, 1f);
        rt.anchoredPosition = new Vector2(0f, -8f);
        rt.sizeDelta = new Vector2(228f, 34f);

        GameObject body = CreateImageRect("Body", goldSyncBubble.transform, Vector2.zero, rt.sizeDelta);
        RectTransform bodyRt = body.GetComponent<RectTransform>();
        bodyRt.anchorMin = Vector2.zero;
        bodyRt.anchorMax = Vector2.one;
        bodyRt.offsetMin = Vector2.zero;
        bodyRt.offsetMax = Vector2.zero;
        Image bodyImg = body.GetComponent<Image>();
        bodyImg.sprite = GetChipSprite();
        bodyImg.type = Image.Type.Sliced;
        bodyImg.color = ChipFill;
        Outline bodyOl = body.AddComponent<Outline>();
        bodyOl.effectColor = GoldEdge;
        bodyOl.effectDistance = new Vector2(1f, -1f);

        GameObject tail = CreateImageRect("Tail", goldSyncBubble.transform, Vector2.zero, new Vector2(14f, 10f));
        RectTransform tailRt = tail.GetComponent<RectTransform>();
        tailRt.anchorMin = tailRt.anchorMax = new Vector2(1f, 1f);
        tailRt.pivot = new Vector2(0.5f, 0f);
        tailRt.anchoredPosition = new Vector2(-46f, -2f);
        tailRt.sizeDelta = new Vector2(14f, 10f);
        Image tailImg = tail.GetComponent<Image>();
        tailImg.sprite = GetGoldSyncTailSprite();
        tailImg.color = ChipFill;

        GameObject textGo = new GameObject("Text", typeof(RectTransform));
        textGo.transform.SetParent(goldSyncBubble.transform, false);
        RectTransform textRt = textGo.GetComponent<RectTransform>();
        textRt.anchorMin = Vector2.zero;
        textRt.anchorMax = Vector2.one;
        textRt.offsetMin = new Vector2(10f, 4f);
        textRt.offsetMax = new Vector2(-10f, -4f);
        goldSyncBubbleLabel = textGo.AddComponent<Text>();
        goldSyncBubbleLabel.alignment = TextAnchor.MiddleCenter;
        goldSyncBubbleLabel.fontSize = 15;
        goldSyncBubbleLabel.fontStyle = FontStyle.Normal;
        goldSyncBubbleLabel.color = new Color(1f, 0.96f, 0.86f, 1f);
        goldSyncBubbleLabel.raycastTarget = false;
        goldSyncBubbleLabel.horizontalOverflow = HorizontalWrapMode.Wrap;
        goldSyncBubbleLabel.verticalOverflow = VerticalWrapMode.Overflow;
        goldSyncBubbleLabel.supportRichText = false;
        Outline textOl = textGo.AddComponent<Outline>();
        textOl.effectColor = new Color(0f, 0f, 0f, 0.65f);
        textOl.effectDistance = new Vector2(1f, -1f);
        goldSyncBubble.SetActive(false);
    }

    void FitGoldSyncBubble()
    {
        if (goldSyncBubble == null || goldSyncBubbleLabel == null)
            return;
        const float padX = 12f;
        const float padY = 8f;
        const float maxW = 300f;
        goldSyncBubbleLabel.horizontalOverflow = HorizontalWrapMode.Overflow;
        float textW = Mathf.Min(goldSyncBubbleLabel.preferredWidth, maxW - padX * 2f);
        float boxW = Mathf.Max(120f, textW + padX * 2f);
        RectTransform rt = goldSyncBubble.GetComponent<RectTransform>();
        rt.sizeDelta = new Vector2(boxW, 34f);
        if (goldSyncBubbleLabel.preferredWidth > maxW - padX * 2f)
        {
            goldSyncBubbleLabel.horizontalOverflow = HorizontalWrapMode.Wrap;
            float textH = Mathf.Max(18f, goldSyncBubbleLabel.preferredHeight);
            rt.sizeDelta = new Vector2(maxW, textH + padY * 2f);
        }
    }

    static Sprite GetGoldSyncTailSprite()
    {
        if (goldSyncTailSprite != null)
            return goldSyncTailSprite;
        const int w = 16;
        const int h = 12;
        var tex = new Texture2D(w, h, TextureFormat.RGBA32, false)
        {
            wrapMode = TextureWrapMode.Clamp,
            filterMode = FilterMode.Bilinear
        };
        var px = new Color32[w * h];
        for (int y = 0; y < h; y++)
        {
            float v = (y + 0.5f) / h;
            float half = (1f - v) * 0.5f;
            for (int x = 0; x < w; x++)
            {
                float u = (x + 0.5f) / w;
                byte a = Mathf.Abs(u - 0.5f) <= half ? (byte)255 : (byte)0;
                px[y * w + x] = new Color32(255, 255, 255, a);
            }
        }
        tex.SetPixels32(px);
        tex.Apply(false, true);
        goldSyncTailSprite = Sprite.Create(tex, new Rect(0, 0, w, h), new Vector2(0.5f, 0f), 100f);
        goldSyncTailSprite.name = "GoldSyncBubbleTail";
        return goldSyncTailSprite;
    }

    void EnsureLevelIndexHud()
    {
        if (levelIndexRoot != null && levelIndexLabel != null)
        {
            RefreshLevelIndexHud();
            return;
        }

        if (levelIndexRoot != null)
            Destroy(levelIndexRoot);
        levelIndexRoot = null;
        levelIndexLabel = null;

        Transform parent = ResolveParent();
        if (parent == null)
            return;

        Transform leftover = parent.Find(LevelIndexHudName);
        if (leftover != null)
            Destroy(leftover.gameObject);

        levelIndexRoot = BuildLevelIndexChip(parent);
        RefreshLevelIndexHud();
    }

    GameObject BuildLevelIndexChip(Transform parent)
    {
        var go = new GameObject(LevelIndexHudName, typeof(RectTransform));
        go.transform.SetParent(parent, false);

        RectTransform boxRt = go.GetComponent<RectTransform>();
        boxRt.anchorMin = boxRt.anchorMax = boxRt.pivot = new Vector2(1f, 1f);
        boxRt.anchoredPosition = new Vector2(-DockRight - BalanceChipW - LevelChipGap, -DockTop);
        boxRt.sizeDelta = new Vector2(LevelChipMinW, ChipH);

        var bgGo = new GameObject("ChipBg", typeof(RectTransform), typeof(CanvasRenderer), typeof(Image), typeof(Shadow), typeof(Outline));
        bgGo.transform.SetParent(go.transform, false);
        RectTransform bgRt = bgGo.GetComponent<RectTransform>();
        bgRt.anchorMin = Vector2.zero;
        bgRt.anchorMax = Vector2.one;
        bgRt.offsetMin = Vector2.zero;
        bgRt.offsetMax = Vector2.zero;
        Image bg = bgGo.GetComponent<Image>();
        bg.sprite = GetChipSprite();
        bg.type = Image.Type.Sliced;
        bg.color = ChipFill;
        bg.raycastTarget = false;
        var shadow = bgGo.GetComponent<Shadow>();
        shadow.effectColor = new Color(0f, 0f, 0f, 0.4f);
        shadow.effectDistance = new Vector2(0f, -2f);
        var ol = bgGo.GetComponent<Outline>();
        ol.effectColor = SkillEdge;
        ol.effectDistance = new Vector2(1f, -1f);

        GameObject accentGo = CreateImageRect("Accent", go.transform, Vector2.zero, new Vector2(3f, ChipH - 14f));
        RectTransform accentRt = accentGo.GetComponent<RectTransform>();
        accentRt.anchorMin = accentRt.anchorMax = accentRt.pivot = new Vector2(0f, 0.5f);
        accentRt.anchoredPosition = new Vector2(5f, 0f);
        accentRt.sizeDelta = new Vector2(3f, ChipH - 14f);
        Image accent = accentGo.GetComponent<Image>();
        accent.color = new Color(SkillInk.r, SkillInk.g, SkillInk.b, 0.95f);

        GameObject textGo = new GameObject("ValueText", typeof(RectTransform));
        textGo.transform.SetParent(go.transform, false);
        RectTransform textRt = textGo.GetComponent<RectTransform>();
        textRt.anchorMin = Vector2.zero;
        textRt.anchorMax = Vector2.one;
        textRt.offsetMin = new Vector2(12f, 0f);
        textRt.offsetMax = new Vector2(-10f, 0f);
        levelIndexLabel = textGo.AddComponent<Text>();
        levelIndexLabel.alignment = TextAnchor.MiddleCenter;
        levelIndexLabel.fontSize = LevelChipFont;
        levelIndexLabel.fontStyle = FontStyle.Bold;
        levelIndexLabel.color = SkillInk;
        levelIndexLabel.raycastTarget = false;
        levelIndexLabel.horizontalOverflow = HorizontalWrapMode.Overflow;
        levelIndexLabel.verticalOverflow = VerticalWrapMode.Overflow;
        levelIndexLabel.supportRichText = false;
        levelIndexLabel.text = "";
        Font locFont = LocalizationManager.GetCurrentOsFont(LevelChipFont);
        if (locFont != null)
            levelIndexLabel.font = locFont;
        Outline textOl = textGo.AddComponent<Outline>();
        textOl.effectColor = new Color(0f, 0f, 0f, 0.65f);
        textOl.effectDistance = new Vector2(1f, -1f);
        return go;
    }

    void RefreshLevelIndexHud()
    {
        if (levelIndexRoot == null || levelIndexLabel == null)
            return;

        bool show = ShouldShowLevelIndexHud();
        levelIndexRoot.SetActive(show);
        if (!show)
            return;

        int level = ChapterUtil.DisplayNumberForLevel(Mathf.Max(1, StatusContant.levelIndex));
        string text = LocalizationManager.GetText("Info_LevelNo", level.ToString());
        if (string.IsNullOrEmpty(text) || text == "Info_LevelNo")
            text = "第" + level + "关";
        levelIndexLabel.text = text;
        Font locFont = LocalizationManager.GetCurrentOsFont(LevelChipFont);
        if (locFont != null)
            levelIndexLabel.font = locFont;
        levelIndexLabel.fontSize = LevelChipFont;

        Canvas.ForceUpdateCanvases();
        float needed = levelIndexLabel.preferredWidth + 28f;
        float w = Mathf.Clamp(needed, LevelChipMinW, LevelChipMaxW);
        RectTransform boxRt = levelIndexRoot.transform as RectTransform;
        boxRt.sizeDelta = new Vector2(w, ChipH);
        boxRt.anchorMin = boxRt.anchorMax = boxRt.pivot = new Vector2(1f, 1f);
        boxRt.anchoredPosition = new Vector2(-DockRight - BalanceChipW - LevelChipGap, -DockTop);
        boxRt.localScale = Vector3.one;
        boxRt.localRotation = Quaternion.identity;
    }

    static bool ShouldShowLevelIndexHud()
    {
        if (hiddenForVictory)
            return false;
        if (EndlessMode.Active)
            return false;
        return StatusContant.levelIndex > 1;
    }

    GameObject BuildResourceChip(
        string name,
        Transform parent,
        Sprite icon,
        Color numberColor,
        Color edgeColor,
        out Image iconImg,
        out Text label)
    {
        var go = new GameObject(name, typeof(RectTransform), typeof(LayoutElement));
        go.transform.SetParent(parent, false);
        var le = go.GetComponent<LayoutElement>();
        le.minWidth = ChipW;
        le.preferredWidth = ChipW;
        le.minHeight = ChipH;
        le.preferredHeight = ChipH;
        le.flexibleWidth = 1f;

        RectTransform boxRt = go.GetComponent<RectTransform>();
        boxRt.anchorMin = new Vector2(0f, 0f);
        boxRt.anchorMax = new Vector2(1f, 0f);
        boxRt.pivot = new Vector2(0f, 0.5f);
        boxRt.sizeDelta = new Vector2(ChipW, ChipH);

        var bgGo = new GameObject("ChipBg", typeof(RectTransform), typeof(CanvasRenderer), typeof(Image), typeof(Shadow), typeof(Outline));
        bgGo.transform.SetParent(go.transform, false);
        RectTransform bgRt = bgGo.GetComponent<RectTransform>();
        bgRt.anchorMin = Vector2.zero;
        bgRt.anchorMax = Vector2.one;
        bgRt.offsetMin = Vector2.zero;
        bgRt.offsetMax = Vector2.zero;
        Image bg = bgGo.GetComponent<Image>();
        bg.sprite = GetChipSprite();
        bg.type = Image.Type.Sliced;
        bg.color = ChipFill;
        bg.raycastTarget = false;
        var shadow = bgGo.GetComponent<Shadow>();
        shadow.effectColor = new Color(0f, 0f, 0f, 0.4f);
        shadow.effectDistance = new Vector2(0f, -2f);
        var ol = bgGo.GetComponent<Outline>();
        ol.effectColor = edgeColor;
        ol.effectDistance = new Vector2(1f, -1f);

        GameObject accentGo = CreateImageRect("Accent", go.transform, Vector2.zero, new Vector2(3f, ChipH - 14f));
        RectTransform accentRt = accentGo.GetComponent<RectTransform>();
        accentRt.anchorMin = accentRt.anchorMax = accentRt.pivot = new Vector2(0f, 0.5f);
        accentRt.anchoredPosition = new Vector2(5f, 0f);
        accentRt.sizeDelta = new Vector2(3f, ChipH - 14f);
        Image accent = accentGo.GetComponent<Image>();
        accent.color = new Color(numberColor.r, numberColor.g, numberColor.b, 0.9f);

        GameObject wellGo = CreateImageRect("IconWell", go.transform, Vector2.zero, new Vector2(ChipIconWell, ChipIconWell));
        RectTransform wellRt = wellGo.GetComponent<RectTransform>();
        wellRt.anchorMin = wellRt.anchorMax = wellRt.pivot = new Vector2(0f, 0.5f);
        wellRt.anchoredPosition = new Vector2(14f, 0f);
        wellRt.sizeDelta = new Vector2(ChipIconWell, ChipIconWell);
        Image well = wellGo.GetComponent<Image>();
        well.sprite = GetCircleSprite();
        well.type = Image.Type.Simple;
        well.color = new Color(edgeColor.r, edgeColor.g, edgeColor.b, 0.28f);

        GameObject iconGo = CreateImageRect("Icon", go.transform, Vector2.zero, new Vector2(ChipIcon, ChipIcon));
        RectTransform iconRt = iconGo.GetComponent<RectTransform>();
        iconRt.anchorMin = iconRt.anchorMax = iconRt.pivot = new Vector2(0f, 0.5f);
        iconRt.anchoredPosition = new Vector2(16f, 0f);
        iconRt.sizeDelta = new Vector2(ChipIcon, ChipIcon);
        iconImg = iconGo.GetComponent<Image>();
        iconImg.preserveAspect = true;
        iconImg.raycastTarget = false;
        iconImg.color = Color.white;
        iconImg.sprite = icon;

        GameObject textGo = new GameObject("ValueText", typeof(RectTransform));
        textGo.transform.SetParent(go.transform, false);
        RectTransform textRt = textGo.GetComponent<RectTransform>();
        textRt.anchorMin = new Vector2(0f, 0f);
        textRt.anchorMax = new Vector2(1f, 1f);
        textRt.offsetMin = new Vector2(48f, 0f);
        textRt.offsetMax = new Vector2(-10f, -2f);
        label = textGo.AddComponent<Text>();
        label.alignment = TextAnchor.MiddleRight;
        label.fontSize = ChipFont;
        label.resizeTextForBestFit = false;
        label.fontStyle = FontStyle.Bold;
        label.color = numberColor;
        label.raycastTarget = false;
        label.horizontalOverflow = HorizontalWrapMode.Overflow;
        label.verticalOverflow = VerticalWrapMode.Overflow;
        label.supportRichText = false;
        label.text = "0";
        ApplyOsFont(label);
        Outline countOutline = textGo.AddComponent<Outline>();
        countOutline.effectColor = new Color(0f, 0f, 0f, 0.7f);
        countOutline.effectDistance = new Vector2(1f, -1f);
        Shadow countShadow = textGo.AddComponent<Shadow>();
        countShadow.effectColor = new Color(numberColor.r, numberColor.g, numberColor.b, 0.18f);
        countShadow.effectDistance = new Vector2(0f, -1.4f);
        return go;
    }

    static Sprite GetChipSprite()
    {
        if (cachedChipSprite != null)
            return cachedChipSprite;
        const int size = 64;
        const int radius = 12;
        var tex = new Texture2D(size, size, TextureFormat.RGBA32, false)
        {
            wrapMode = TextureWrapMode.Clamp,
            filterMode = FilterMode.Bilinear
        };
        var px = new Color32[size * size];
        float r = radius;
        float max = size - 1f;
        for (int y = 0; y < size; y++)
        {
            for (int x = 0; x < size; x++)
            {
                float dx = 0f;
                float dy = 0f;
                if (x < r && y < r) { dx = r - x; dy = r - y; }
                else if (x > max - r && y < r) { dx = x - (max - r); dy = r - y; }
                else if (x < r && y > max - r) { dx = r - x; dy = y - (max - r); }
                else if (x > max - r && y > max - r) { dx = x - (max - r); dy = y - (max - r); }
                byte a = 255;
                if (dx != 0f || dy != 0f)
                {
                    float d = Mathf.Sqrt(dx * dx + dy * dy);
                    a = d <= r - 0.6f ? (byte)255 : d >= r + 0.6f ? (byte)0 : (byte)Mathf.Clamp(Mathf.RoundToInt((r + 0.6f - d) / 1.2f * 255f), 0, 255);
                }
                px[y * size + x] = new Color32(255, 255, 255, a);
            }
        }
        tex.SetPixels32(px);
        tex.Apply(false, true);
        cachedChipSprite = Sprite.Create(
            tex,
            new Rect(0, 0, size, size),
            new Vector2(0.5f, 0.5f),
            100f,
            0,
            SpriteMeshType.FullRect,
            new Vector4(radius, radius, radius, radius));
        cachedChipSprite.name = "ResourceChipRound12";
        return cachedChipSprite;
    }

    static Sprite GetCircleSprite()
    {
        if (cachedCircleSprite != null)
            return cachedCircleSprite;
        const int size = 64;
        var tex = new Texture2D(size, size, TextureFormat.RGBA32, false)
        {
            wrapMode = TextureWrapMode.Clamp,
            filterMode = FilterMode.Bilinear
        };
        var px = new Color32[size * size];
        float c = (size - 1) * 0.5f;
        float r = c - 0.4f;
        for (int y = 0; y < size; y++)
        {
            for (int x = 0; x < size; x++)
            {
                float d = Mathf.Sqrt((x - c) * (x - c) + (y - c) * (y - c));
                byte a = d <= r - 0.6f
                    ? (byte)255
                    : d >= r + 0.6f
                        ? (byte)0
                        : (byte)Mathf.Clamp(Mathf.RoundToInt((r + 0.6f - d) / 1.2f * 255f), 0, 255);
                px[y * size + x] = new Color32(255, 255, 255, a);
            }
        }
        tex.SetPixels32(px);
        tex.Apply(false, true);
        cachedCircleSprite = Sprite.Create(
            tex,
            new Rect(0, 0, size, size),
            new Vector2(0.5f, 0.5f),
            100f);
        cachedCircleSprite.name = "ResourceIconWell";
        return cachedCircleSprite;
    }

    void RefreshGoldHud()
    {
        if (goldHudRoot != null)
            goldHudRoot.SetActive(ShouldShowGoldHud());
        if (countingRunGold)
        {
            RefreshResourceDockVisibility();
            return;
        }
        if (goldHudRoot != null && goldHudRoot.activeSelf && goldHudLabel != null)
        {
            if (goldHudLabel.font == null)
                ApplyOsFont(goldHudLabel);
            SetChipText(goldHudLabel, GameUtils.FormatHudK(GoldWallet.GetRun()));
            if (goldHudIcon != null && goldHudIcon.sprite == null)
                goldHudIcon.sprite = GoldWallet.GetCoinSprite();
        }
        RefreshResourceDockVisibility();
    }

    void RefreshGoldBalanceHud()
    {
        if (countingBalance)
            return;
        if (goldBalanceRoot != null)
            goldBalanceRoot.SetActive(!hiddenForVictory);
        if (goldBalanceRoot == null || !goldBalanceRoot.activeSelf || goldBalanceLabel == null)
            return;
        if (goldBalanceLabel.font == null)
            ApplyOsFont(goldBalanceLabel);
        goldBalanceLabel.text = GameUtils.FormatHudK(GoldWallet.Get());
        if (goldBalanceIcon != null && goldBalanceIcon.sprite == null)
            goldBalanceIcon.sprite = GetProfileUserSprite();
        if (goldBalanceCoin != null && goldBalanceCoin.sprite == null)
            goldBalanceCoin.sprite = GoldWallet.GetCoinSprite();
        FitGoldBalanceFont();
    }

    public static void PlayBalanceCountUp(int from, int to, float duration = 0.9f)
    {
        EnsureVisible();
        if (Instance == null)
            return;
        Instance.countingBalance = true;
        Instance.EnsureGoldBalanceHud();
        Instance.PlayBalanceCountUpInternal(from, to, duration);
    }

    /// <summary>左下本局金币从 from 滚到 to。</summary>
    public static void PlayRunGoldCountUp(int from, int to, float duration = 0.85f)
    {
        EnsureVisible();
        if (Instance == null)
            return;
        Instance.EnsureGoldHud();
        Instance.PlayRunGoldCountUpInternal(from, to, duration);
    }

    void PlayBalanceCountUpInternal(int from, int to, float duration)
    {
        if (goldBalanceRoot != null && goldBalancePlus == null)
            EnsureGoldBalancePlus(goldBalanceRoot.transform);
        if (goldBalanceLabel == null)
        {
            countingBalance = false;
            return;
        }
        if (balanceCountTween != null && balanceCountTween.IsActive())
            balanceCountTween.Kill(false);
        countingBalance = true;
        from = Mathf.Max(0, from);
        to = Mathf.Max(from, to);
        int delta = to - from;
        if (goldBalanceRoot != null)
            goldBalanceRoot.SetActive(!hiddenForVictory);
        goldBalanceLabel.DOKill(false);
        goldBalanceLabel.text = GameUtils.FormatHudK(from);
        goldBalanceLabel.color = Color.white;
        if (goldBalanceLabel.font == null)
            ApplyOsFont(goldBalanceLabel);
        FitGoldBalanceFont();

        ShowBalancePlus(delta);

        if (goldBalanceRoot != null)
        {
            RectTransform boxRt = goldBalanceRoot.transform as RectTransform;
            boxRt.DOKill(false);
            boxRt.localScale = Vector3.one;
            boxRt.DOPunchScale(new Vector3(0.08f, 0.12f, 0f), 0.32f, 8, 0.55f).SetUpdate(true);
        }

        float v = from;
        float dur = Mathf.Max(0.45f, duration);
        balanceCountTween = DOTween.To(() => v, x =>
        {
            v = x;
            if (goldBalanceLabel == null)
                return;
            goldBalanceLabel.text = GameUtils.FormatHudK(Mathf.RoundToInt(v));
            FitGoldBalanceFont();
        }, to, dur)
            .SetEase(Ease.OutCubic)
            .SetUpdate(true)
            .OnComplete(() =>
            {
                if (goldBalanceLabel != null)
                {
                    goldBalanceLabel.text = GameUtils.FormatHudK(to);
                    goldBalanceLabel.DOKill(false);
                    goldBalanceLabel.color = GoldInk;
                    goldBalanceLabel.DOColor(Color.white, 0.12f).SetLoops(2, LoopType.Yoyo).SetUpdate(true);
                }
                countingBalance = false;
                balanceCountTween = null;
                FitGoldBalanceFont();
            });
    }

    void PlayRunGoldCountUpInternal(int from, int to, float duration)
    {
        if (goldHudLabel == null)
        {
            countingRunGold = false;
            return;
        }
        if (runGoldCountTween != null && runGoldCountTween.IsActive())
            runGoldCountTween.Kill(false);
        countingRunGold = true;
        from = Mathf.Max(0, from);
        to = Mathf.Max(from, to);
        if (goldHudRoot != null)
            goldHudRoot.SetActive(ShouldShowGoldHud());
        goldHudLabel.DOKill(false);
        SetChipText(goldHudLabel, GameUtils.FormatHudK(from));
        goldHudLabel.color = Color.white;
        if (goldHudLabel.font == null)
            ApplyOsFont(goldHudLabel);

        if (goldHudRoot != null)
        {
            RectTransform boxRt = goldHudRoot.transform as RectTransform;
            boxRt.DOKill(false);
            boxRt.localScale = Vector3.one;
            boxRt.DOPunchScale(new Vector3(0.12f, 0.16f, 0f), 0.36f, 8, 0.55f).SetUpdate(true);
        }

        float v = from;
        float dur = Mathf.Max(0.4f, duration);
        runGoldCountTween = DOTween.To(() => v, x =>
            {
                v = x;
                if (goldHudLabel == null)
                    return;
                SetChipText(goldHudLabel, GameUtils.FormatHudK(Mathf.RoundToInt(v)));
            }, to, dur)
            .SetEase(Ease.OutCubic)
            .SetUpdate(true)
            .OnComplete(() =>
            {
                if (goldHudLabel != null)
                {
                    SetChipText(goldHudLabel, GameUtils.FormatHudK(to));
                    goldHudLabel.DOKill(false);
                    goldHudLabel.color = GoldInk;
                    goldHudLabel.DOColor(Color.white, 0.1f).SetLoops(2, LoopType.Yoyo).SetUpdate(true);
                }
                countingRunGold = false;
                runGoldCountTween = null;
                RefreshGoldHud();
            });
    }

    void ShowBalancePlus(int delta)
    {
        if (goldBalanceRoot != null && goldBalancePlus == null)
            EnsureGoldBalancePlus(goldBalanceRoot.transform);
        if (goldBalancePlus == null || delta <= 0)
            return;
        goldBalancePlus.DOKill(true);
        goldBalancePlus.gameObject.SetActive(true);
        goldBalancePlus.text = "+" + delta;
        goldBalancePlus.color = GoldInk;
        if (goldBalancePlus.font == null)
            ApplyOsFont(goldBalancePlus);
        RectTransform rt = goldBalancePlus.rectTransform;
        rt.DOKill(true);
        rt.anchoredPosition = new Vector2(0f, 8f);
        rt.localScale = Vector3.one * 0.4f;
        Sequence plusSeq = DOTween.Sequence().SetUpdate(true).SetTarget(goldBalancePlus);
        plusSeq.Append(rt.DOScale(1.25f, 0.2f).SetEase(Ease.OutBack));
        plusSeq.Join(rt.DOAnchorPos(new Vector2(0f, 36f), 0.85f).SetEase(Ease.OutCubic));
        plusSeq.Insert(0.55f, goldBalancePlus.DOFade(0f, 0.35f));
        plusSeq.OnComplete(() =>
        {
            if (goldBalancePlus == null) return;
            goldBalancePlus.gameObject.SetActive(false);
            goldBalancePlus.color = GoldInk;
            goldBalancePlus.rectTransform.anchoredPosition = new Vector2(0f, 8f);
            goldBalancePlus.rectTransform.localScale = Vector3.one;
        });
    }

    void FitGoldBalanceFont()
    {
        if (goldBalanceRoot == null || goldBalanceLabel == null)
            return;

        RectTransform boxRt = goldBalanceRoot.transform as RectTransform;
        if (boxRt != null)
            boxRt.sizeDelta = new Vector2(BalanceChipW, ChipH);

        FitResourceChipLabel(goldBalanceLabel);
    }

    void SetChipText(Text label, string value)
    {
        if (label == null)
            return;
        if (label.font == null)
            ApplyOsFont(label);
        label.text = value ?? "";
        FitResourceChipLabel(label);
    }

    void FitResourceChipLabel(Text label)
    {
        if (label == null)
            return;
        label.resizeTextForBestFit = false;
        label.horizontalOverflow = HorizontalWrapMode.Overflow;
        label.verticalOverflow = VerticalWrapMode.Overflow;
        float avail = label.rectTransform.rect.width;
        if (avail <= 1f)
        {
            Canvas.ForceUpdateCanvases();
            avail = label.rectTransform.rect.width;
        }
        avail = Mathf.Max(8f, avail - 4f);
        FitLegacyTextWidth(label, avail, ChipFont, ChipFontMin);
    }

    void RefreshResourceDockVisibility()
    {
        if (resourceDock == null)
            return;
        bool gold = goldHudRoot != null && goldHudRoot.activeSelf;
        bool skill = skillRemainRoot != null && skillRemainRoot.activeSelf;
        resourceDock.SetActive(gold || skill);
    }

    static bool ShouldShowGoldHud()
    {
        return !ChapterUtil.IsChapter1Level2Only;
    }

    public static void NotifyGoldCoinArrived()
    {
        NotifyGoldAdded(1);
    }

    public static void NotifyGoldAdded(int count)
    {
        if (count <= 0) return;
        int before = GoldWallet.GetRun();
        GoldWallet.AddRun(count, "block_clear");
        int added = GoldWallet.GetRun() - before;
        if (Instance == null)
            return;
        Instance.EnsureGoldHud();
        Instance.RefreshGoldHud();
        if (added > 0)
            GoldCoinBurstFx.PopHudPlus(added);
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

    static Sprite GetProfileUserSprite()
    {
        if (cachedProfileSprite != null)
            return cachedProfileSprite;

        cachedProfileSprite = Resources.Load<Sprite>("UI/profile_user");
        if (cachedProfileSprite != null)
            return cachedProfileSprite;

        Texture2D tex = Resources.Load<Texture2D>("UI/profile_user");
        if (tex == null)
            return null;

        cachedProfileSprite = Sprite.Create(
            tex,
            new Rect(0f, 0f, tex.width, tex.height),
            new Vector2(0.5f, 0.5f),
            100f);
        return cachedProfileSprite;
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

        var rowGo = new GameObject("Row", typeof(RectTransform), typeof(HorizontalLayoutGroup));
        rowGo.transform.SetParent(formulaRoot, false);
        RectTransform rowRt = rowGo.GetComponent<RectTransform>();
        rowRt.anchorMin = Vector2.zero;
        rowRt.anchorMax = Vector2.one;
        rowRt.offsetMin = new Vector2(8f, 4f);
        rowRt.offsetMax = new Vector2(-8f, -4f);
        var hlg = rowGo.GetComponent<HorizontalLayoutGroup>();
        hlg.spacing = 0f;
        hlg.childAlignment = TextAnchor.MiddleCenter;
        hlg.childControlWidth = true;
        hlg.childControlHeight = true;
        hlg.childForceExpandWidth = false;
        hlg.childForceExpandHeight = false;

        GameObject textGo = new GameObject("Text", typeof(RectTransform), typeof(ContentSizeFitter));
        textGo.transform.SetParent(rowGo.transform, false);
        var textFit = textGo.GetComponent<ContentSizeFitter>();
        textFit.horizontalFit = ContentSizeFitter.FitMode.PreferredSize;
        textFit.verticalFit = ContentSizeFitter.FitMode.PreferredSize;

        formulaLabel = textGo.AddComponent<Text>();
        formulaLabel.alignment = TextAnchor.MiddleCenter;
        formulaLabel.fontSize = Mathf.RoundToInt(FormulaFontSize);
        formulaLabel.fontStyle = FontStyle.Bold;
        formulaLabel.color = FormulaTextColor;
        formulaLabel.raycastTarget = false;
        formulaLabel.horizontalOverflow = HorizontalWrapMode.Overflow;
        formulaLabel.verticalOverflow = VerticalWrapMode.Overflow;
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
        Instance.StopGoalOverflowPulse();
        Instance.gameObject.SetActive(false);
        if (Instance.resourceDock != null)
            Instance.resourceDock.SetActive(false);
        if (Instance.skillRemainRoot != null)
            Instance.skillRemainRoot.SetActive(false);
        if (Instance.goldHudRoot != null)
            Instance.goldHudRoot.SetActive(false);
        if (Instance.goldBalanceRoot != null)
            Instance.goldBalanceRoot.SetActive(false);
        if (Instance.levelIndexRoot != null)
            Instance.levelIndexRoot.SetActive(false);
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
        Instance.RefreshSkillRemain();
        Instance.RefreshGoldHud();
        Instance.EnsureGoldBalanceHud();
        Instance.EnsureLevelIndexHud();
        Instance.RefreshGoldBalanceHud();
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
        formulaRoot.anchoredPosition = new Vector2(0f, -8f);
        formulaRoot.localScale = Vector3.one;
        formulaRoot.gameObject.SetActive(true);
        formulaGroup.alpha = 1f;
        formulaLabel.text = "+" + add;
        formulaLabel.color = new Color(1f, 0.922f, 0.016f, 1f);
        formulaLabel.transform.localScale = Vector3.one;
        HideFormulaCoinLeftover();
        FitFormulaFont(Mathf.RoundToInt(FormulaFontSize * 1.35f * FormulaBright));

        Transform row = formulaLabel.transform.parent;
        if (row == null)
            row = formulaLabel.transform;
        row.localScale = new Vector3(0.35f, 1f, 1f);

        formulaSeq = DOTween.Sequence().SetUpdate(true);
        formulaSeq.Append(row.DOScaleX(endScaleX, 0.22f).SetEase(Ease.OutCubic));
        formulaSeq.Join(formulaRoot.DOPunchScale(new Vector3(0.12f, 0.18f, 0f), 0.35f, 6, 0.6f));
        formulaSeq.AppendInterval(0.7f);
        formulaSeq.Append(formulaGroup.DOFade(0f, FormulaFadeDuration).SetEase(Ease.InQuad));
        formulaSeq.OnComplete(() =>
        {
            if (row != null)
                row.localScale = Vector3.one;
            if (formulaRoot != null)
            {
                formulaRoot.localScale = Vector3.one;
                formulaRoot.gameObject.SetActive(false);
            }
        });
        if (HintOverlayAudio.IsHolding)
            formulaSeq.Pause();
    }

    void PlayDeductAnim(int lost)
    {
        if (formulaRoot == null || formulaLabel == null || formulaGroup == null)
            BuildFormulaLabel();
        if (formulaRoot == null || formulaLabel == null || formulaGroup == null)
            return;

        if (formulaSeq != null && formulaSeq.IsActive())
            formulaSeq.Kill();

        float endScaleX = Mathf.Clamp(FormulaScale, 0.2f, 1f);
        float startScaleX = Mathf.Min(FormulaStartScaleX, endScaleX);
        Vector2 restPos = new Vector2(0f, -8f);

        formulaRoot.anchoredPosition = restPos;
        formulaRoot.localScale = Vector3.one;
        formulaRoot.gameObject.SetActive(true);
        formulaGroup.alpha = 1f;
        formulaLabel.text = "-" + lost;
        formulaLabel.color = DeductTextColor;
        formulaLabel.transform.localScale = Vector3.one;
        HideFormulaCoinLeftover();
        FitFormulaFont(Mathf.RoundToInt(FormulaFontSize * 1.2f * FormulaBright));

        Transform row = formulaLabel.transform.parent;
        if (row == null)
            row = formulaLabel.transform;
        row.localScale = new Vector3(startScaleX, 1f, 1f);

        formulaSeq = DOTween.Sequence().SetUpdate(true);
        formulaSeq.Append(
            row.DOScaleX(endScaleX, FormulaSettleDuration)
                .SetEase(Ease.OutCubic));
        formulaSeq.Join(formulaRoot.DOPunchScale(new Vector3(0.1f, 0.16f, 0f), 0.32f, 5, 0.55f));
        formulaSeq.Join(formulaRoot.DOAnchorPosY(restPos.y - 12f, 0.28f).SetEase(Ease.OutCubic));
        formulaSeq.AppendInterval(FormulaHoldDuration);
        formulaSeq.Append(formulaGroup.DOFade(0f, FormulaFadeDuration).SetEase(Ease.InQuad));
        formulaSeq.OnComplete(() =>
        {
            if (formulaLabel != null)
            {
                formulaLabel.text = "";
                formulaLabel.transform.localScale = Vector3.one;
            }
            if (row != null)
                row.localScale = Vector3.one;
            if (formulaRoot != null)
            {
                formulaRoot.anchoredPosition = restPos;
                formulaRoot.localScale = Vector3.one;
                formulaRoot.gameObject.SetActive(false);
            }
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

        formulaRoot.anchoredPosition = new Vector2(0f, -8f);
        formulaRoot.localScale = Vector3.one;
        formulaRoot.gameObject.SetActive(true);
        formulaGroup.alpha = 1f;
        formulaLabel.text = "+" + Mathf.Max(0, score);
        formulaLabel.color = FormulaTextColor;
        formulaLabel.transform.localScale = Vector3.one;
        HideFormulaCoinLeftover();
        FitFormulaFont(Mathf.RoundToInt(FormulaFontSize * FormulaBright));

        Transform row = formulaLabel.transform.parent;
        if (row == null)
            row = formulaLabel.transform;
        row.localScale = new Vector3(startScaleX, 1f, 1f);

        formulaSeq = DOTween.Sequence();
        formulaSeq.Append(
            row.DOScaleX(endScaleX, FormulaSettleDuration)
                .SetEase(Ease.OutCubic));
        formulaSeq.AppendInterval(FormulaHoldDuration);
        formulaSeq.Append(formulaGroup.DOFade(0f, FormulaFadeDuration).SetEase(Ease.InQuad));
        formulaSeq.OnComplete(() =>
        {
            if (formulaLabel != null)
            {
                formulaLabel.text = "";
                formulaLabel.transform.localScale = Vector3.one;
            }
            if (row != null)
                row.localScale = Vector3.one;
            if (formulaRoot != null)
                formulaRoot.gameObject.SetActive(false);
        });
    }

    void FitFormulaFont(int maxFont)
    {
        if (formulaLabel == null || formulaRoot == null)
            return;
        float maxW = Mathf.Max(32f, formulaRoot.sizeDelta.x - 16f);
        FitLegacyTextWidth(formulaLabel, maxW, maxFont, 12);
    }

    void HideFormulaCoinLeftover()
    {
        if (formulaRoot == null)
            return;
        Transform coin = formulaRoot.Find("Row/Coin");
        if (coin != null)
            coin.gameObject.SetActive(false);
    }

    static void FitLegacyTextWidth(Text label, float maxWidth, int maxFont, int minFont)
    {
        FitLegacyTextInRect(label, maxWidth, 999f, maxFont, minFont);
    }

    static void FitLegacyTextInRect(Text label, float maxWidth, float maxHeight, int maxFont, int minFont)
    {
        if (label == null)
            return;
        int size = Mathf.Max(minFont, maxFont);
        label.fontSize = size;
        if (maxWidth <= 1f && maxHeight <= 1f)
            return;
        while (size > minFont
            && ((maxWidth > 1f && label.preferredWidth > maxWidth)
                || (maxHeight > 1f && label.preferredHeight > maxHeight)))
        {
            size--;
            label.fontSize = size;
        }
        label.resizeTextMaxSize = size;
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

        Transform goalBox = Instance.transform.Find("BlockGoalBox");
        Transform searchRoot = goalBox != null ? goalBox : Instance.transform;
        Transform border = searchRoot.Find("Border");
        Transform fill = border != null ? border.Find("Fill") : searchRoot.Find("Fill");
        return fill as RectTransform;
    }

    public static RectTransform GetBlockGoalBoxRect()
    {
        EnsureVisible();
        if (Instance == null)
            return null;

        RectTransform box = Instance.transform.Find("BlockGoalBox") as RectTransform;
        return box != null ? box : Instance.transform as RectTransform;
    }

    public static RectTransform GetScoreBoxRect()
    {
        return GetBlockGoalBoxRect();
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
        RectTransform box = Instance.transform.Find("BlockGoalBox") as RectTransform;
        return box != null ? box : Instance.transform as RectTransform;
    }

    /// <summary>左上过关分数数字；不创建 HUD。</summary>
    public static Text TryGetScoreLabel()
    {
        return Instance != null ? Instance.blockGoalLabel : null;
    }

    /// <summary>得分框旁的金币图标，金币飞入的终点。</summary>
    public static RectTransform TryGetScoreCoinRect()
    {
        if (Instance == null)
            return null;
        Instance.EnsureScoreCoin();
        if (Instance.scoreCoin != null)
            return Instance.scoreCoin.rectTransform;
        return TryGetScoreBoxRect();
    }

    /// <summary>左下金币图标+数量，金币飞入终点。</summary>
    public static RectTransform TryGetGoldHudRect()
    {
        if (Instance == null) return null;
        if (Instance.goldHudRoot != null)
            return Instance.goldHudRoot.transform as RectTransform;
        Instance.EnsureGoldHud();
        return Instance.goldHudRoot != null ? Instance.goldHudRoot.transform as RectTransform : null;
    }

    public static RectTransform TryGetGoldHudIconRect()
    {
        if (Instance == null) return null;
        if (Instance.goldHudIcon != null)
            return Instance.goldHudIcon.rectTransform;
        Instance.EnsureGoldHud();
        if (Instance.goldHudIcon != null)
            return Instance.goldHudIcon.rectTransform;
        return TryGetGoldHudRect();
    }

    /// <summary>左下金币数字；不创建 HUD。</summary>
    public static Text TryGetGoldHudLabel()
    {
        return Instance != null ? Instance.goldHudLabel : null;
    }

    /// <summary>右上角总余额条。</summary>
    public static RectTransform TryGetGoldBalanceRect()
    {
        if (Instance == null) return null;
        Instance.EnsureGoldBalanceHud();
        return Instance.goldBalanceRoot != null ? Instance.goldBalanceRoot.transform as RectTransform : null;
    }

    public static RectTransform TryGetGoldBalanceLabelRect()
    {
        if (Instance == null) return null;
        Instance.EnsureGoldBalanceHud();
        return Instance.goldBalanceLabel != null ? Instance.goldBalanceLabel.rectTransform : null;
    }

    public static void RefreshRunGoldHud()
    {
        if (Instance != null)
            Instance.RefreshGoldHud();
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

    /// <summary>叠在引导蒙层之上，避免开局分数框被遮罩盖住。</summary>
    public void BringAboveGuide(Transform guideRoot)
    {
        if (guideRoot == null || guideRoot.parent == null)
            return;

        Transform canvas = guideRoot.parent;
        transform.SetParent(canvas, true);
        transform.SetSiblingIndex(guideRoot.GetSiblingIndex() + 1);
        gameObject.SetActive(true);
    }

    public void BringGoldHudToGuideFront(Transform guideRoot)
    {
        EnsureGoldHud();
        if (goldHudRoot == null || guideRoot == null || guideRoot.parent == null)
            return;

        goldHudRoot.SetActive(true);
        goldHudRoot.transform.SetParent(guideRoot.parent, true);
        goldHudRoot.transform.SetSiblingIndex(guideRoot.GetSiblingIndex());
    }

    public void BringGoldBalanceToGuideFront(Transform guideRoot)
    {
        EnsureGoldBalanceHud();
        if (goldBalanceRoot == null || guideRoot == null || guideRoot.parent == null)
            return;

        goldBalanceRoot.SetActive(true);
        goldBalanceRoot.transform.SetParent(guideRoot.parent, true);
        goldBalanceRoot.transform.SetSiblingIndex(guideRoot.GetSiblingIndex());
    }

    public void RestoreGoldBalanceAfterGuide()
    {
        EnsureGoldBalanceHud();
        if (goldBalanceRoot == null)
            return;

        Transform parent = ResolveParent();
        if (parent == null)
            return;

        goldBalanceRoot.transform.SetParent(parent, false);
        RectTransform boxRt = goldBalanceRoot.GetComponent<RectTransform>();
        boxRt.anchorMin = boxRt.anchorMax = boxRt.pivot = new Vector2(1f, 1f);
        boxRt.anchoredPosition = new Vector2(-DockRight, -DockTop);
        boxRt.sizeDelta = new Vector2(BalanceChipW, ChipH);
        boxRt.localScale = Vector3.one;
        boxRt.localRotation = Quaternion.identity;
        RefreshGoldBalanceHud();
        EnsureLevelIndexHud();
    }

    public void RestoreGoldHudAfterGuide()
    {
        EnsureResourceDock();
        if (goldHudRoot == null)
            return;

        Transform parent = resourceDock != null ? resourceDock.transform : ResolveParent();
        if (parent == null)
            return;

        goldHudRoot.transform.SetParent(parent, false);
        if (resourceDock != null)
            goldHudRoot.transform.SetAsFirstSibling();
        RectTransform boxRt = goldHudRoot.GetComponent<RectTransform>();
        boxRt.anchorMin = new Vector2(0f, 0f);
        boxRt.anchorMax = new Vector2(1f, 0f);
        boxRt.pivot = new Vector2(0f, 0.5f);
        boxRt.anchoredPosition = Vector2.zero;
        boxRt.sizeDelta = new Vector2(ChipW, ChipH);
        boxRt.localScale = Vector3.one;
        boxRt.localRotation = Quaternion.identity;
        RefreshGoldHud();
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

    public static Transform HudCanvasRoot()
    {
        return ResolveParent();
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
        RefreshBlockGoal();
        RefreshSkillRemain();
        EnsureGoldHud();
        RefreshGoldHud();
        EnsureGoldBalanceHud();
        RefreshGoldBalanceHud();
        EnsureLevelIndexHud();
    }

    void RefreshSkillRemain()
    {
        EnsureSkillRemainBox();
        if (skillRemainRoot == null || skillRemainLabel == null)
        {
            RefreshResourceDockVisibility();
            return;
        }

        bool show = !EndlessMode.Active && SkillLoadout.MaxPicks > 0;
        skillRemainRoot.SetActive(show);
        if (show)
        {
            if (skillRemainLabel.font == null)
                ApplyOsFont(skillRemainLabel);
            SetChipText(skillRemainLabel, SkillLoadout.RemainingCount.ToString());
        }
        RefreshResourceDockVisibility();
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
        FitHudScoreFont();
    }

    void FitHudScoreFont()
    {
        if (scoreLabel == null)
            return;
        float maxW = 110f;
        var row = scoreLabel.transform.parent as RectTransform;
        if (row != null && row.rect.width > 8f)
        {
            float coinW = scoreCoin != null && scoreCoin.gameObject.activeSelf ? 30f : 0f;
            maxW = Mathf.Max(36f, row.rect.width - coinW);
        }
        FitLegacyTextWidth(scoreLabel, maxW, 32, 16);
    }

    void RefreshBlockGoal()
    {
        if (blockGoalLabel == null) return;

        if (blockGoalLabel.font == null)
            ApplyOsFont(blockGoalLabel);
        EnsureGoalFillMask();
        EnsureGoalSplitLabels();
        if (blockGoalTargetLabel != null && blockGoalTargetLabel.font == null)
            ApplyOsFont(blockGoalTargetLabel);

        if (EndlessMode.Active)
        {
            StopGoalOverflowPulse();
            ApplyGoalSingleLayout();
            blockGoalLabel.supportRichText = false;
            blockGoalLabel.color = Color.white;
            blockGoalLabel.text = GameUtils.FormatHudK(GetEarnedScore());
            SetClearProgress(0f);
            FitBlockGoalFont();
            return;
        }

        int current;
        int goal;
        GetPassProgress(out current, out goal);

        bool overGoal = goal > 0
            && current >= goal
            && !Chapter3TimedClearMode.UsesClearCountVictory;
        int cap = goal > 0 ? goal + LevelGoalUtil.OverflowBonus : 0;
        bool atCap = overGoal && cap > 0 && current >= cap;

        blockGoalLabel.supportRichText = false;
        if (atCap)
        {
            ApplyGoalSplitLayout();
            blockGoalLabel.text = GameUtils.FormatHudK(cap);
            blockGoalTargetLabel.text = "/" + GameUtils.FormatHudK(goal);
            blockGoalLabel.color = new Color(1f, 0.18f, 0.18f, 1f);
            blockGoalTargetLabel.color = new Color(0.18f, 0.91f, 0.35f, 1f);
        }
        else if (overGoal)
        {
            ApplyGoalSplitLayout();
            blockGoalLabel.text = GameUtils.FormatHudK(current);
            blockGoalTargetLabel.text = "/" + GameUtils.FormatHudK(goal);
            blockGoalLabel.color = Color.white;
            blockGoalTargetLabel.color = new Color(0.18f, 0.91f, 0.35f, 1f);
        }
        else if (goal > 0)
        {
            ApplyGoalSingleLayout();
            blockGoalLabel.color = Color.white;
            blockGoalLabel.text = GameUtils.FormatHudK(current) + "/" + GameUtils.FormatHudK(goal);
        }
        else
        {
            ApplyGoalSingleLayout();
            blockGoalLabel.color = Color.white;
            blockGoalLabel.text = GameUtils.FormatHudK(current);
        }

        FitBlockGoalFont();
        SetClearProgress(goal > 0 ? (float)current / goal : 0f);
        SyncGoalOverflowPulse(atCap);
    }

    void SyncGoalOverflowPulse(bool on)
    {
        if (!on)
        {
            StopGoalOverflowPulse();
            return;
        }
        if (goalOverflowPulseOn || blockGoalLabel == null)
            return;

        goalOverflowPulseOn = true;
        Transform t = blockGoalLabel.transform;
        t.localScale = Vector3.one;
        goalOverflowPulse = t.DOScale(1.22f, 0.09f)
            .SetEase(Ease.InOutSine)
            .SetLoops(-1, LoopType.Yoyo)
            .SetUpdate(true);
        if (HintOverlayAudio.IsHolding)
            goalOverflowPulse.Pause();
    }

    void StopGoalOverflowPulse()
    {
        goalOverflowPulseOn = false;
        if (goalOverflowPulse != null && goalOverflowPulse.IsActive())
            goalOverflowPulse.Kill();
        goalOverflowPulse = null;
        if (blockGoalLabel != null)
            blockGoalLabel.transform.localScale = Vector3.one;
    }

    void FitBlockGoalFont()
    {
        if (blockGoalLabel == null)
            return;

        bool split = blockGoalTargetLabel != null && blockGoalTargetLabel.gameObject.activeSelf;
        if (!split)
        {
            blockGoalLabel.resizeTextForBestFit = true;
            blockGoalLabel.resizeTextMinSize = 10;
            blockGoalLabel.resizeTextMaxSize = 26;
            Canvas.ForceUpdateCanvases();
            Rect r = blockGoalLabel.rectTransform.rect;
            float maxW = Mathf.Max(8f, r.width);
            float maxH = Mathf.Max(8f, r.height);
            FitLegacyTextInRect(blockGoalLabel, maxW, maxH, 26, 10);
            return;
        }

        Transform fill = blockGoalLabel.transform.parent;
        float fillW = fill is RectTransform fillRt ? fillRt.rect.width : PanelWidth;
        float maxPairW = Mathf.Max(24f, fillW - 28f);
        int size = 26;
        blockGoalLabel.resizeTextForBestFit = false;
        blockGoalTargetLabel.resizeTextForBestFit = false;
        blockGoalLabel.fontSize = size;
        blockGoalTargetLabel.fontSize = size;
        while (size > 10
            && blockGoalLabel.preferredWidth + blockGoalTargetLabel.preferredWidth > maxPairW)
        {
            size--;
            blockGoalLabel.fontSize = size;
            blockGoalTargetLabel.fontSize = size;
        }
        blockGoalLabel.resizeTextMaxSize = size;
        blockGoalTargetLabel.resizeTextMaxSize = size;
    }

    void SetClearProgress(float ratio)
    {
        if (clearProgressFill == null) return;
        clearProgressFill.fillAmount = Mathf.Clamp01(ratio);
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
            current = GetEarnedScore();
            goal = LevelGoalUtil.GetTargetScore();
            return;
        }

        current = GetEarnedScore();
        goal = LevelGoalUtil.GetTargetScore();
    }

    public static void PingNoSkill()
    {
        PingGameplayToast("SkillUse_NoneLeft", "无技能可用");
    }

    public static void PingSkillBusy()
    {
        PingGameplayToast("SkillUse_AlreadyOnPiece", "当前方块正在使用技能");
    }

    static void PingGameplayToast(string locKey, string fallback)
    {
        if (SkillUseOverlayUi.IsOpen)
            return;
        if (InGameKeyBindPopupUi.IsOpen)
            return;
        if (HouseSupplyUi.IsOpen)
            return;
        if (Instance == null || !Instance.gameObject.activeInHierarchy)
            return;
        Instance.ShowGameplayToast(locKey, fallback);
    }

    void Update()
    {
        if (!PressedTab())
            return;
        if (SkillUseOverlayUi.IsOpen)
            return;
        if (InGameKeyBindPopupUi.IsOpen)
            return;
        if (HouseSupplyUi.IsOpen)
            return;
        if (SkillLoadout.MaxPicks <= 0)
            return;
        if (PlayerController.Instance != null && PlayerController.Instance.CurrentFallingHasSkill())
            return;
        if (SkillLoadout.RemainingCount > 0)
            return;
        ShowGameplayToast("SkillUse_NoneLeft", "无技能可用");
    }

    static bool PressedTab()
    {
        if (Input.GetKeyDown(KeyCode.Tab))
            return true;
        if (PadInput.SkillPressed)
            return true;
        Keyboard kb = Keyboard.current;
        return kb != null && kb.tabKey.wasPressedThisFrame;
    }

    void ShowGameplayToast(string locKey, string fallback)
    {
        EnsureNoSkillToast();
        if (noSkillToastGroup == null || noSkillToastLabel == null)
            return;

        string msg = LocalizationManager.GetText(locKey);
        if (string.IsNullOrEmpty(msg) || msg == locKey)
            msg = fallback;
        noSkillToastLabel.text = msg;
        noSkillToastLabel.horizontalOverflow = HorizontalWrapMode.Wrap;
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
        GoldWallet.OnChanged += RefreshGoldBalanceHud;
        LocalizationManager.OnLanguageChanged += RefreshLevelIndexHud;
        RefreshSkillRemain();
        RefreshGoldBalanceHud();
        EnsureLevelIndexHud();
    }

    void OnDisable()
    {
        SkillLoadout.OnRemainingChanged -= RefreshSkillRemain;
        GoldWallet.OnChanged -= RefreshGoldBalanceHud;
        LocalizationManager.OnLanguageChanged -= RefreshLevelIndexHud;
        if (resourceDock != null)
            resourceDock.SetActive(false);
        else if (skillRemainRoot != null)
            skillRemainRoot.SetActive(false);
        if (goldBalanceRoot != null)
            goldBalanceRoot.SetActive(false);
        if (levelIndexRoot != null)
            levelIndexRoot.SetActive(false);
    }

    void OnDestroy()
    {
        SkillLoadout.OnRemainingChanged -= RefreshSkillRemain;
        GoldWallet.OnChanged -= RefreshGoldBalanceHud;
        LocalizationManager.OnLanguageChanged -= RefreshLevelIndexHud;
        StopGoalOverflowPulse();
        if (formulaSeq != null && formulaSeq.IsActive())
            formulaSeq.Kill();
        if (balanceCountTween != null && balanceCountTween.IsActive())
            balanceCountTween.Kill();
        DOTween.Kill("GoldSyncBubble");
        countingBalance = false;
        if (skillRemainRoot != null)
            Destroy(skillRemainRoot);
        if (goldHudRoot != null)
            Destroy(goldHudRoot);
        if (goldBalanceRoot != null)
            Destroy(goldBalanceRoot);
        if (levelIndexRoot != null)
            Destroy(levelIndexRoot);
        if (resourceDock != null)
            Destroy(resourceDock);
        if (noSkillToastRoot != null)
            Destroy(noSkillToastRoot);
        if (Instance == this)
            Instance = null;
    }
}
