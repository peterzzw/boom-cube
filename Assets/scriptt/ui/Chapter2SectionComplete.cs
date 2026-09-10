// SPDX-License-Identifier: MIT
using DG.Tweening;
using UnityEngine;
using UnityEngine.UI;

/// <summary>
/// 第二章小节完成：确认音 + 短结算 + 继续同一 Run。不是关卡通关。
/// </summary>
public class Chapter2SectionComplete : MonoBehaviour
{
    public static Chapter2SectionComplete Instance { get; private set; }

    const int CanvasSort = 12000;
    const float CardW = 520f;
    static readonly Color Ink = new Color(0.918f, 0.965f, 1f, 1f);
    static readonly Color Muted = new Color(0.745f, 0.843f, 0.922f, 0.62f);
    static readonly Color Boom = new Color(0f, 0.941f, 1f, 1f);
    static readonly Color Cube = new Color(0f, 0.867f, 0.094f, 1f);
    static readonly Color Hot = new Color(1f, 0.922f, 0.016f, 1f);
    static readonly Color CardFill = new Color(0.055f, 0.094f, 0.149f, 0.96f);
    static readonly Color ConfirmInk = new Color(0.102f, 0.078f, 0f, 1f);
    static readonly Color DockFill = new Color(0.22f, 0.18f, 0.04f, 0.82f);
    static readonly Color DockLine = new Color(1f, 0.922f, 0.016f, 0.38f);

    static Sprite s_round22;
    static Sprite s_round14;
    static Sprite s_round12;
    static Sprite s_accent;

    Canvas canvas;
    CanvasGroup group;
    RectTransform cardRt;
    Text eyebrowText;
    Text titleText;
    Text goldCaption;
    Text goldValue;
    Text balanceCaption;
    Text balanceValue;
    Text continueLabel;
    Button continueBtn;
    Image continueImg;
    AudioSource sfx;
    AudioClip sectionClip;
    bool latch;
    bool open;
    bool goldSettled;
    bool debugPreview;
    float savedTimeScale = 1f;
    int pendingSectionScore;
    int pendingSectionGold;
    int pendingBalance;

    public static bool IsOpen => Instance != null && Instance.open;

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
    static void Boot() => Ensure();

    public static Chapter2SectionComplete Ensure()
    {
        if (Instance != null) return Instance;
        var go = new GameObject(nameof(Chapter2SectionComplete));
        DontDestroyOnLoad(go);
        Instance = go.AddComponent<Chapter2SectionComplete>();
        return Instance;
    }

    public static void ClearLatch()
    {
        if (Instance != null)
            Instance.latch = false;
    }

    /// <summary>达线时由 PowerUI 调用。已处理返回 true（含重复达线）。</summary>
    public static bool TryHandleGoal()
    {
        var fx = Ensure();
        if (fx.latch || fx.open)
            return true;
        if (!RoguelikeMap.ShouldSectionComplete())
            return false;
        fx.Trigger();
        return true;
    }

    /// <summary>调试 K：弹出小节结算。不入账、不进下一节。再按 K 或点继续关闭。</summary>
    public static void DebugPreview()
    {
        if (!ChapterUtil.IsRoguelikeEncounter)
            return;
        var fx = Ensure();
        if (fx.open)
        {
            if (fx.debugPreview)
                fx.CloseDebugPreview();
            return;
        }
        fx.TriggerDebug();
    }

    void Awake()
    {
        if (Instance != null && Instance != this)
        {
            Destroy(gameObject);
            return;
        }
        Instance = this;
        sfx = gameObject.AddComponent<AudioSource>();
        sfx.playOnAwake = false;
        sfx.spatialBlend = 0f;
        sfx.ignoreListenerPause = true;
        sfx.loop = false;
    }

    void Trigger()
    {
        latch = true;
        pendingSectionScore = Score2Manager.Instance != null ? Score2Manager.Instance.LogicalScore : 0;
        pendingSectionGold = RoguelikeMap.SectionGoldEarned();
        pendingBalance = GoldWallet.Get();
        Score2Manager.Instance?.ClearPendingVictory();

        SlowBorderPowerController.Instance?.ForceEndSlowTime();
        StatusContant.UPDATEFLAG = 2;
        StatusContant.FLAG = 2;
        StatusContant.GAMESTATUS = 2;
        InputStatus.SetAll(false);
        PlayerController.Instance?.StopGameplayForVictory();

        PlaySectionSfx();
        ShowUi();
        Debug.Log($"[Chapter2SectionComplete] 小节完成 score={pendingSectionScore} gold=+{pendingSectionGold}");
    }

    void TriggerDebug()
    {
        debugPreview = true;
        pendingSectionScore = Score2Manager.Instance != null ? Score2Manager.Instance.LogicalScore : 0;
        pendingSectionGold = RoguelikeMap.SectionGoldEarned();
        if (pendingSectionGold <= 0)
            pendingSectionGold = 120;
        pendingBalance = GoldWallet.Get();
        savedTimeScale = Time.timeScale > 0.01f ? Time.timeScale : 1f;
        Time.timeScale = 0f;
        InputStatus.SetAll(false);
        UnityEngine.Cursor.visible = true;
        PlaySectionSfx();
        ShowUi();
        Debug.Log($"[Chapter2SectionComplete] 调试预览 score={pendingSectionScore} gold=+{pendingSectionGold}");
    }

    void CloseDebugPreview()
    {
        debugPreview = false;
        HideUi();
        Time.timeScale = savedTimeScale > 0.01f ? savedTimeScale : 1f;
        InputStatus.SetAll(true);
    }

    void PlaySectionSfx()
    {
        if (sectionClip == null)
            sectionClip = MitBitSfxGen.GenerateClip(MitBitSfxGen.Kind.SectionComplete, "section_complete");
        if (sfx == null || sectionClip == null) return;
        sfx.pitch = 1f;
        sfx.PlayOneShot(sectionClip, 0.88f);
    }

    void ShowUi()
    {
        EnsureCard();
        RefreshTexts();
        goldSettled = false;
        SetContinueReady(false);
        if (goldValue != null)
            goldValue.text = "";
        open = true;
        canvas.gameObject.SetActive(true);
        UnityEngine.Cursor.visible = true;
        if (cardRt != null)
        {
            cardRt.DOKill();
            cardRt.localScale = Vector3.one * 0.86f;
            cardRt.DOScale(1f, 0.34f).SetEase(Ease.OutBack).SetUpdate(true);
        }
        if (group != null)
        {
            DOTween.Kill(group);
            group.alpha = 0f;
            group.DOFade(1f, 0.22f).SetUpdate(true).OnComplete(PlayGoldSettle);
        }
        else
        {
            PlayGoldSettle();
        }
    }

    void EnsureCard()
    {
        Transform card = canvas != null ? canvas.transform.Find("SectionCard") : null;
        if (card != null && card.Find("ScorePane") == null)
            return;
        if (canvas != null)
            Destroy(canvas.gameObject);
        canvas = null;
        cardRt = null;
        Build();
    }

    void RefreshTexts()
    {
        Font titleFont = LocalizationManager.GetCurrentOsFont(40);
        Font bodyFont = LocalizationManager.GetCurrentOsFont(22);
        if (eyebrowText != null)
        {
            UiNumberFont.Apply(eyebrowText);
            eyebrowText.text = Loc("Chapter2_SectionEyebrow", "STAGE");
        }
        if (titleText != null)
        {
            if (titleFont != null) titleText.font = titleFont;
            titleText.text = Loc("Chapter2_SectionTitle", "阶段完成");
        }
        if (goldCaption != null)
        {
            if (bodyFont != null) goldCaption.font = bodyFont;
            goldCaption.text = Loc("Chapter2_SectionGold", "获得金币");
        }
        if (balanceCaption != null)
        {
            if (bodyFont != null) balanceCaption.font = bodyFont;
            balanceCaption.text = Loc("Victory_GoldBalance", "金币余额");
        }
        if (goldValue != null)
        {
            UiNumberFont.Apply(goldValue);
            goldValue.color = Hot;
            goldValue.alignment = TextAnchor.MiddleRight;
            goldValue.text = "";
        }
        if (balanceValue != null)
        {
            UiNumberFont.Apply(balanceValue);
            balanceValue.alignment = TextAnchor.MiddleRight;
            balanceValue.text = pendingBalance.ToString();
        }
        if (continueLabel != null)
        {
            if (bodyFont != null) continueLabel.font = bodyFont;
            continueLabel.text = Loc("Chapter2_SectionContinue", "继续");
        }
    }

    void PlayGoldSettle()
    {
        if (!open) return;
        if (pendingSectionGold <= 0)
        {
            if (goldValue != null)
                goldValue.text = "+0";
            SetContinueReady(true);
            return;
        }

        RectTransform landOn = goldValue != null ? goldValue.rectTransform : null;
        VictoryScoreFlyFx.PlaySectionThenLand(pendingSectionGold, landOn, OnGoldLanded);
    }

    void OnGoldLanded()
    {
        if (!open) return;

        if (!debugPreview)
            GoldWallet.CommitSection(pendingSectionGold);
        if (goldValue != null)
        {
            goldValue.DOKill();
            goldValue.transform.DOKill();
            goldValue.text = "+" + pendingSectionGold;
            goldValue.color = Hot;
            goldValue.transform.localScale = Vector3.one;
            goldValue.transform.DOPunchScale(Vector3.one * 0.14f, 0.35f, 6, 0.6f).SetUpdate(true);
            Color gray = new Color(0.58f, 0.6f, 0.64f, 1f);
            goldValue.DOColor(gray, 0.28f).SetDelay(0.12f).SetUpdate(true);
        }

        int to = debugPreview
            ? pendingBalance + pendingSectionGold
            : GoldWallet.Get();
        if (!debugPreview)
            LevelScorePanel.Instance?.Refresh();
        if (balanceValue == null)
        {
            SetContinueReady(true);
            return;
        }

        balanceValue.DOKill();
        balanceValue.transform.DOKill();
        float shown = pendingBalance;
        DOTween.To(
                () => shown,
                x =>
                {
                    shown = x;
                    balanceValue.text = Mathf.RoundToInt(x).ToString();
                },
                to,
                0.55f)
            .SetEase(Ease.OutCubic)
            .SetUpdate(true)
            .SetTarget(balanceValue)
            .OnComplete(() =>
            {
                if (balanceValue != null)
                {
                    balanceValue.text = to.ToString();
                    balanceValue.transform.localScale = Vector3.one;
                    balanceValue.transform.DOPunchScale(Vector3.one * 0.12f, 0.32f, 6, 0.6f).SetUpdate(true);
                }
                if (open)
                    SetContinueReady(true);
            });
    }

    void SetContinueReady(bool ready)
    {
        goldSettled = ready;
        if (continueBtn != null)
            continueBtn.interactable = ready;
        if (continueImg != null)
            continueImg.color = ready ? Hot : new Color(Hot.r, Hot.g, Hot.b, 0.38f);
        if (continueLabel != null)
            continueLabel.color = ready
                ? ConfirmInk
                : new Color(ConfirmInk.r, ConfirmInk.g, ConfirmInk.b, 0.45f);
        if (ready)
            ButtonTabNavigator.Bind(continueBtn);
        else
            ButtonTabNavigator.Clear();
    }

    void OnContinue()
    {
        if (!open || !goldSettled) return;
        UiButtonClickSfx.PlayClick();
        if (debugPreview)
        {
            CloseDebugPreview();
            return;
        }
        HideUi();
        RoguelikeMap.AddSectionScoreToRun(pendingSectionScore);

        if (!RoguelikeMap.TryAdvanceToNextEncounter())
        {
            Debug.LogWarning("[Chapter2SectionComplete] 没有下一小节，回退完整通关");
            if (LevelManager.Instance != null)
                LevelManager.Instance.Victory();
            return;
        }

        ContinueSameRun();
    }

    void HideUi()
    {
        open = false;
        goldSettled = false;
        ButtonTabNavigator.Clear();
        if (cardRt != null)
            cardRt.DOKill();
        if (goldValue != null)
        {
            goldValue.DOKill();
            goldValue.transform.DOKill();
        }
        if (balanceValue != null)
        {
            balanceValue.DOKill();
            balanceValue.transform.DOKill();
        }
        if (group != null)
        {
            DOTween.Kill(group);
            group.alpha = 0f;
        }
        if (canvas != null)
            canvas.gameObject.SetActive(false);
    }

    void ContinueSameRun()
    {
        PlayerController pc = PlayerController.Instance;
        pc?.reset();

        Score2Manager.Instance?.BeginNextSection();
        PowerUI.Instance?.PrepareForNextSection();

        StatusContant.UPDATEFLAG = 1;
        StatusContant.FLAG = 1;
        StatusContant.GAMESTATUS = 1;
        StatusContant.isAutogenerate = 0;
        Time.timeScale = 1f;
        Time.fixedDeltaTime = 0.02f;
        InputStatus.SetAll(true);

        LevelScorePanel.ReleaseVictoryHide();
        LevelScorePanel.EnsureVisible();
        LevelScorePanel.Instance?.Refresh();
        RoguelikeMap.MarkSectionStart();

        if (pc != null)
            pc.go();
    }

    void Build()
    {
        var root = new GameObject("Chapter2SectionCanvas", typeof(RectTransform));
        root.transform.SetParent(transform, false);
        canvas = root.AddComponent<Canvas>();
        canvas.renderMode = RenderMode.ScreenSpaceOverlay;
        canvas.sortingOrder = CanvasSort;
        var scaler = root.AddComponent<CanvasScaler>();
        scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
        scaler.referenceResolution = new Vector2(1920, 1080);
        scaler.matchWidthOrHeight = 0.5f;
        root.AddComponent<GraphicRaycaster>();
        group = root.AddComponent<CanvasGroup>();
        Stretch(root.GetComponent<RectTransform>());

        var dim = Img(root.transform, "Dim", new Color(0.008f, 0.024f, 0.055f, 0.52f));
        Stretch(dim.rectTransform);
        dim.raycastTarget = true;

        var cardGo = new GameObject("SectionCard", typeof(RectTransform), typeof(CanvasRenderer), typeof(Image), typeof(VerticalLayoutGroup), typeof(ContentSizeFitter), typeof(Shadow));
        cardGo.transform.SetParent(root.transform, false);
        cardRt = cardGo.GetComponent<RectTransform>();
        cardRt.anchorMin = cardRt.anchorMax = cardRt.pivot = new Vector2(0.5f, 0.5f);
        cardRt.sizeDelta = new Vector2(CardW, 420f);
        cardRt.anchoredPosition = Vector2.zero;
        PaintSliced(cardGo.GetComponent<Image>(), Round22(), CardFill);
        var shadow = cardGo.GetComponent<Shadow>();
        shadow.effectColor = new Color(0f, 0f, 0f, 0.5f);
        shadow.effectDistance = new Vector2(0f, -10f);

        var vlg = cardGo.GetComponent<VerticalLayoutGroup>();
        vlg.padding = new RectOffset(22, 22, 24, 18);
        vlg.spacing = 12f;
        vlg.childAlignment = TextAnchor.UpperCenter;
        vlg.childControlWidth = true;
        vlg.childControlHeight = true;
        vlg.childForceExpandWidth = true;
        vlg.childForceExpandHeight = false;

        var fitter = cardGo.GetComponent<ContentSizeFitter>();
        fitter.horizontalFit = ContentSizeFitter.FitMode.Unconstrained;
        fitter.verticalFit = ContentSizeFitter.FitMode.PreferredSize;

        var accent = Img(cardRt, "Accent", Color.white);
        accent.sprite = AccentBar();
        accent.type = Image.Type.Simple;
        accent.raycastTarget = false;
        var accLe = accent.gameObject.AddComponent<LayoutElement>();
        accLe.ignoreLayout = true;
        var accRt = accent.rectTransform;
        accRt.anchorMin = new Vector2(0.18f, 1f);
        accRt.anchorMax = new Vector2(0.82f, 1f);
        accRt.pivot = new Vector2(0.5f, 1f);
        accRt.sizeDelta = new Vector2(0f, 3f);
        accRt.anchoredPosition = Vector2.zero;

        var head = Pane(cardRt, "Head", null, 72f);
        var headV = head.gameObject.AddComponent<VerticalLayoutGroup>();
        headV.spacing = 2f;
        headV.childAlignment = TextAnchor.MiddleCenter;
        headV.childControlWidth = true;
        headV.childControlHeight = true;
        headV.childForceExpandWidth = true;
        headV.childForceExpandHeight = false;
        eyebrowText = UiText(head, "Eyebrow", 13, Boom, TextAnchor.MiddleCenter);
        LayoutH(eyebrowText.gameObject, 18f);
        titleText = UiText(head, "Title", 34, Color.white, TextAnchor.MiddleCenter);
        titleText.fontStyle = FontStyle.Bold;
        LayoutH(titleText.gameObject, 46f);

        var dock = Pane(cardRt, "GoldDock", DockFill, 118f);
        PaintSliced(dock.GetComponent<Image>(), Round14(), DockFill);
        var dockOl = dock.gameObject.AddComponent<Outline>();
        dockOl.effectColor = DockLine;
        dockOl.effectDistance = new Vector2(1.2f, -1.2f);
        var dockV = dock.gameObject.AddComponent<VerticalLayoutGroup>();
        dockV.padding = new RectOffset(4, 4, 4, 4);
        dockV.spacing = 0f;
        dockV.childAlignment = TextAnchor.UpperCenter;
        dockV.childControlWidth = true;
        dockV.childControlHeight = true;
        dockV.childForceExpandWidth = true;
        dockV.childForceExpandHeight = false;

        goldCaption = null;
        goldValue = null;
        MakeStatRow(dock, "GoldRow", 32, Hot, out goldCaption, out goldValue);
        var line = Img(dock, "Line", new Color(1f, 1f, 1f, 0.08f));
        line.raycastTarget = false;
        var lineLe = line.gameObject.AddComponent<LayoutElement>();
        lineLe.minHeight = 1f;
        lineLe.preferredHeight = 1f;
        lineLe.flexibleWidth = 1f;
        balanceCaption = null;
        balanceValue = null;
        MakeStatRow(dock, "BalRow", 26, Ink, out balanceCaption, out balanceValue);

        var btn = new GameObject("Continue", typeof(RectTransform), typeof(CanvasRenderer), typeof(Image), typeof(Button), typeof(LayoutElement));
        btn.transform.SetParent(cardRt, false);
        var btnLe = btn.GetComponent<LayoutElement>();
        btnLe.minHeight = 46f;
        btnLe.preferredHeight = 46f;
        btnLe.flexibleWidth = 1f;
        continueImg = btn.GetComponent<Image>();
        PaintSliced(continueImg, Round12(), Hot);
        continueBtn = btn.GetComponent<Button>();
        continueBtn.targetGraphic = continueImg;
        continueBtn.transition = Selectable.Transition.None;
        continueBtn.onClick.AddListener(OnContinue);
        continueLabel = UiText(btn.transform, "L", 18, ConfirmInk, TextAnchor.MiddleCenter);
        Stretch(continueLabel.rectTransform);
        continueLabel.fontStyle = FontStyle.Bold;
        continueLabel.raycastTarget = false;
        DialogButtonVisual.BindPrimary(continueBtn, continueImg, continueLabel, Hot, ConfirmInk);

        canvas.gameObject.SetActive(false);
    }

    static void MakeStatRow(Transform parent, string name, int valueSize, Color valueColor, out Text caption, out Text value)
    {
        var go = new GameObject(name, typeof(RectTransform), typeof(HorizontalLayoutGroup), typeof(LayoutElement));
        go.transform.SetParent(parent, false);
        var le = go.GetComponent<LayoutElement>();
        le.minHeight = 52f;
        le.preferredHeight = 52f;
        le.flexibleWidth = 1f;
        var hlg = go.GetComponent<HorizontalLayoutGroup>();
        hlg.padding = new RectOffset(16, 14, 8, 8);
        hlg.spacing = 8f;
        hlg.childAlignment = TextAnchor.MiddleCenter;
        hlg.childControlWidth = true;
        hlg.childControlHeight = true;
        hlg.childForceExpandWidth = false;
        hlg.childForceExpandHeight = true;

        caption = UiText(go.transform, "Cap", 15, Muted, TextAnchor.MiddleLeft);
        var capLe = caption.gameObject.AddComponent<LayoutElement>();
        capLe.flexibleWidth = 1f;
        capLe.preferredHeight = 36f;
        capLe.minWidth = 80f;

        value = UiText(go.transform, "Val", valueSize, valueColor, TextAnchor.MiddleRight);
        value.fontStyle = FontStyle.Bold;
        value.horizontalOverflow = HorizontalWrapMode.Overflow;
        var valLe = value.gameObject.AddComponent<LayoutElement>();
        valLe.preferredWidth = 168f;
        valLe.minWidth = 88f;
        valLe.preferredHeight = 36f;
        valLe.flexibleWidth = 0f;

        var coinHold = new GameObject("Coin", typeof(RectTransform), typeof(CanvasRenderer), typeof(Image), typeof(LayoutElement));
        coinHold.transform.SetParent(go.transform, false);
        var coinLe = coinHold.GetComponent<LayoutElement>();
        coinLe.preferredWidth = 24f;
        coinLe.preferredHeight = 24f;
        coinLe.minWidth = 24f;
        coinLe.minHeight = 24f;
        coinLe.flexibleWidth = 0f;
        var coinImg = coinHold.GetComponent<Image>();
        coinImg.sprite = GoldWallet.GetCoinSprite();
        coinImg.preserveAspect = true;
        coinImg.raycastTarget = false;
        coinImg.color = Color.white;
    }

    static RectTransform Pane(Transform parent, string name, Color? fill, float height)
    {
        var go = new GameObject(name, typeof(RectTransform), typeof(CanvasRenderer), typeof(Image), typeof(LayoutElement));
        go.transform.SetParent(parent, false);
        var le = go.GetComponent<LayoutElement>();
        le.minHeight = height;
        le.preferredHeight = height;
        le.flexibleWidth = 1f;
        var img = go.GetComponent<Image>();
        img.color = fill ?? Color.clear;
        img.raycastTarget = false;
        return go.GetComponent<RectTransform>();
    }

    static void LayoutH(GameObject go, float h)
    {
        var le = go.GetComponent<LayoutElement>();
        if (le == null) le = go.AddComponent<LayoutElement>();
        le.minHeight = h;
        le.preferredHeight = h;
        le.flexibleWidth = 1f;
    }

    static string Loc(string key, string fallback)
    {
        string t = LocalizationManager.GetText(key);
        if (string.IsNullOrEmpty(t) || t == key) return fallback;
        return t;
    }

    static Image Img(Transform parent, string name, Color c)
    {
        var go = new GameObject(name, typeof(RectTransform), typeof(CanvasRenderer), typeof(Image));
        go.transform.SetParent(parent, false);
        var img = go.GetComponent<Image>();
        img.color = c;
        img.raycastTarget = true;
        return img;
    }

    static Text UiText(Transform parent, string name, int size, Color c, TextAnchor anchor)
    {
        var go = new GameObject(name, typeof(RectTransform));
        go.transform.SetParent(parent, false);
        var t = go.AddComponent<Text>();
        t.fontSize = size;
        t.color = c;
        t.alignment = anchor;
        t.horizontalOverflow = HorizontalWrapMode.Overflow;
        t.verticalOverflow = VerticalWrapMode.Overflow;
        t.raycastTarget = false;
        Font font = LocalizationManager.GetCurrentOsFont(size);
        if (font != null) t.font = font;
        return t;
    }

    static void Stretch(RectTransform rt)
    {
        rt.anchorMin = Vector2.zero;
        rt.anchorMax = Vector2.one;
        rt.offsetMin = rt.offsetMax = Vector2.zero;
    }

    static void PaintSliced(Image img, Sprite sprite, Color color)
    {
        img.sprite = sprite;
        img.type = Image.Type.Sliced;
        img.color = color;
        img.pixelsPerUnitMultiplier = 1f;
        img.raycastTarget = img.raycastTarget;
    }

    static Sprite Round22()
    {
        if (s_round22 == null) s_round22 = MakeRound(64, 18);
        return s_round22;
    }

    static Sprite Round14()
    {
        if (s_round14 == null) s_round14 = MakeRound(64, 14);
        return s_round14;
    }

    static Sprite Round12()
    {
        if (s_round12 == null) s_round12 = MakeRound(64, 12);
        return s_round12;
    }

    static Sprite AccentBar()
    {
        if (s_accent != null) return s_accent;
        var tex = new Texture2D(64, 4, TextureFormat.RGBA32, false);
        tex.wrapMode = TextureWrapMode.Clamp;
        tex.filterMode = FilterMode.Bilinear;
        for (int x = 0; x < 64; x++)
        {
            float t = x / 63f;
            Color c;
            if (t < 0.2f)
                c = Color.Lerp(new Color(Hot.r, Hot.g, Hot.b, 0f), Hot, t / 0.2f);
            else if (t < 0.5f)
                c = Color.Lerp(Hot, Boom, (t - 0.2f) / 0.3f);
            else if (t < 0.8f)
                c = Color.Lerp(Boom, Cube, (t - 0.5f) / 0.3f);
            else
                c = Color.Lerp(Cube, new Color(Cube.r, Cube.g, Cube.b, 0f), (t - 0.8f) / 0.2f);
            for (int y = 0; y < 4; y++)
                tex.SetPixel(x, y, c);
        }
        tex.Apply(false, true);
        s_accent = Sprite.Create(tex, new Rect(0, 0, 64, 4), new Vector2(0.5f, 0.5f), 100f);
        return s_accent;
    }

    static Sprite MakeRound(int size, int radius)
    {
        var tex = new Texture2D(size, size, TextureFormat.RGBA32, false);
        tex.wrapMode = TextureWrapMode.Clamp;
        tex.filterMode = FilterMode.Bilinear;
        var px = new Color32[size * size];
        float r = radius;
        float max = size - 1f;
        for (int y = 0; y < size; y++)
        {
            for (int x = 0; x < size; x++)
            {
                float dx = 0f;
                float dy = 0f;
                if (x < r && y < r)
                {
                    dx = r - x;
                    dy = r - y;
                }
                else if (x > max - r && y < r)
                {
                    dx = x - (max - r);
                    dy = r - y;
                }
                else if (x < r && y > max - r)
                {
                    dx = r - x;
                    dy = y - (max - r);
                }
                else if (x > max - r && y > max - r)
                {
                    dx = x - (max - r);
                    dy = y - (max - r);
                }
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
        var sp = Sprite.Create(tex, new Rect(0, 0, size, size), new Vector2(0.5f, 0.5f), 100f, 0, SpriteMeshType.FullRect, new Vector4(radius, radius, radius, radius));
        sp.name = "SectionRound" + radius;
        return sp;
    }
}
