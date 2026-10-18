// SPDX-License-Identifier: MIT
using DG.Tweening;
using UnityEngine;
using UnityEngine.UI;

/// <summary>
/// 第二章小节完成：分数折金币后弹出小节地图，播节点状态变化；继续则同局进入下一节。
/// </summary>
public class Chapter2SectionComplete : MonoBehaviour
{
    public static Chapter2SectionComplete Instance { get; private set; }

    const int CanvasSort = 12000;
    const int UiVersion = 12;
    const float MapW = 1120f;
    const float MapH = 520f;
    const float HeadH = 110f;
    const float FootH = 132f;
    const float BtnH = 50f;
    static readonly Color Ink = new Color(0.918f, 0.965f, 1f, 1f);
    static readonly Color Muted = new Color(0.745f, 0.843f, 0.922f, 0.62f);
    static readonly Color Boom = new Color(0f, 0.941f, 1f, 1f);
    static readonly Color Cube = new Color(0f, 0.867f, 0.094f, 1f);
    static readonly Color Hot = new Color(1f, 0.86f, 0.28f, 1f);
    static readonly Color CardFill = new Color(0.028f, 0.055f, 0.09f, 0.97f);
    static readonly Color WellFill = new Color(0.016f, 0.038f, 0.062f, 0.98f);
    static readonly Color ConfirmInk = new Color(0.102f, 0.078f, 0f, 1f);
    static readonly Color GhostFill = new Color(0.05f, 0.09f, 0.16f, 0.92f);
    static readonly Color GhostLine = new Color(1f, 1f, 1f, 0.18f);

    static Sprite s_round22;
    static Sprite s_round14;
    static Sprite s_round12;
    static Sprite s_white;

    Canvas canvas;
    CanvasGroup group;
    RectTransform cardRt;
    ChapterLevelChainView chainView;
    Image glowBehind;
    Image beamImg;
    Text eyebrowText;
    Text titleText;
    Text sectionNoText;
    Text hintText;
    Text continueLabel;
    Text backLabel;
    Button continueBtn;
    Button backBtn;
    Image continueImg;
    Image backImg;
    AudioSource sfx;
    AudioClip sectionClip;
    bool latch;
    bool open;
    bool goldSettled;
    bool debugPreview;
    float savedTimeScale = 1f;
    int pendingSectionScore;
    int pendingNodeId;
    int builtVersion;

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
        if (!RoguelikeMap.ShouldSectionComplete())
            return false;
        var fx = Ensure();
        if (fx.latch || fx.open)
            return true;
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
        HighlightRecorder.Finish();
        latch = true;
        pendingSectionScore = Score2Manager.Instance != null ? Score2Manager.Instance.LogicalScore : 0;
        pendingNodeId = RoguelikeMap.PendingId;
        Score2Manager.Instance?.ClearPendingVictory();

        SlowBorderPowerController.Instance?.ForceEndSlowTime();
        StatusContant.UPDATEFLAG = 2;
        StatusContant.FLAG = 2;
        StatusContant.GAMESTATUS = 2;
        InputStatus.SetAll(false);
        PlayerController.Instance?.StopGameplayForVictory();
        MainManager.StopAll();

        try { Chapter2ClearSfx.PlayGoal(); } catch { /* ignore */ }
        PlayConvertThenShow();
        AnalyticsManager.Instance?.NotifyLevelComplete();
        AnalyticsManager.Instance?.NotifyRoguelikeNodeComplete(pendingNodeId);
        Debug.Log($"[Chapter2SectionComplete] 小节完成 score={pendingSectionScore} node={pendingNodeId}");
    }

    void TriggerDebug()
    {
        debugPreview = true;
        pendingSectionScore = Score2Manager.Instance != null ? Score2Manager.Instance.LogicalScore : 0;
        pendingNodeId = RoguelikeMap.PendingId;
        savedTimeScale = Time.timeScale > 0.01f ? Time.timeScale : 1f;
        Time.timeScale = 0f;
        InputStatus.SetAll(false);
        UnityEngine.Cursor.visible = true;
        MainManager.StopAll();
        try { Chapter2ClearSfx.PlayGoal(); } catch { /* ignore */ }
        PlayConvertThenShow();
        Debug.Log($"[Chapter2SectionComplete] 调试预览 score={pendingSectionScore} node={pendingNodeId}");
    }

    void PlayConvertThenShow()
    {
        int scoreGold = Mathf.Max(0, pendingSectionScore);
        GoldCoinBurstFx.WaitUntilIdle(() =>
            GoldRecycleCollectFx.WaitUntilIdle(() =>
                Chapter2ScoreGoldFx.Play(scoreGold, commit: !debugPreview, OnConvertDone)));
    }

    /// <summary>金币折完后弹出小节地图并播节点状态动画。</summary>
    public static void PlayClearSfx()
    {
        Ensure().PlaySectionSfx();
    }

    void OnConvertDone()
    {
        Chapter2UpgradeUi.Show(ShowUi);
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
        open = true;
        canvas.gameObject.SetActive(true);
        UnityEngine.Cursor.visible = true;
        if (cardRt != null)
        {
            cardRt.DOKill();
            cardRt.localScale = Vector3.one * 0.94f;
            cardRt.DOScale(1f, 0.32f).SetEase(Ease.OutCubic).SetUpdate(true);
        }
        if (group != null)
        {
            DOTween.Kill(group);
            group.alpha = 0f;
            group.DOFade(1f, 0.2f).SetUpdate(true).OnComplete(PlayMapStatusAnim);
        }
        else
        {
            PlayMapStatusAnim();
        }
    }

    void PlayMapStatusAnim()
    {
        if (!open) return;
        Canvas.ForceUpdateCanvases();
        DOVirtual.DelayedCall(0.03f, () =>
        {
            if (!open)
                return;
            if (chainView == null)
            {
                FinishSettle();
                return;
            }
            RoguelikeMap.Ensure();
            int from = Mathf.Clamp(pendingNodeId, 0, RoguelikeMap.NodeCount - 1);
            int next = NextNodeId(from);
            chainView.SetVisible(true);
            chainView.SetPlayButtonVisible(false);
            chainView.Bind(BuildChainInfos(from), from, animate: false);
            FillChainCard(from);
            Chapter2SectionComplete.PlayClearSfx();
            chainView.PlayAdvance(from, next, () =>
            {
                if (!open) return;
                FillChainCard(next >= 0 ? next : from);
                FinishSettle();
            });
        }).SetUpdate(true);
    }

    static int NextNodeId(int from)
    {
        RoguelikeNode n = RoguelikeMap.Get(from);
        if (n != null && n.next != null && n.next.Count > 0)
        {
            int next = n.next[0];
            if (DemoGate.IsRoguelikeNodeInDemo(next))
                return next;
        }
        return -1;
    }

    ChapterLevelChainView.NodeInfo[] BuildChainInfos(int current)
    {
        int count = RoguelikeMap.NodeCount;
        var infos = new ChapterLevelChainView.NodeInfo[count];
        for (int i = 0; i < count; i++)
        {
            string st = i < current ? "done" : i == current ? "open" : "locked";
            infos[i] = new ChapterLevelChainView.NodeInfo
            {
                caption = "LEVEL",
                number = ChapterUtil.DisplayNumberOf(ChapterUtil.UiChapter2Index, i).ToString(),
                status = st,
                isCurrent = i == current,
                interactable = false,
            };
        }
        return infos;
    }

    void FillChainCard(int nodeId)
    {
        if (chainView == null) return;
        nodeId = Mathf.Clamp(nodeId, 0, RoguelikeMap.NodeCount - 1);
        var n = RoguelikeMap.Get(nodeId);
        int num = ChapterUtil.DisplayNumberOf(ChapterUtil.UiChapter2Index, nodeId);
        string raw = Loc("Info_LevelNo", "第{0}关");
        string title = raw.Contains("{0}") ? string.Format(raw, num) : ("第" + num + "关");
        string rewardKey = Loc("Select_ChainReward", "奖励");
        string targetKey = Loc("Select_ChainTarget", "过关分");
        string reward = n != null ? RoguelikeMap.KindName(n.kind) : "";
        int goal = LevelGoalUtil.GetTargetScoreForLevel(RoguelikeMap.LevelIdForNode(nodeId));
        chainView.SetCard(title, rewardKey, reward, targetKey, goal > 0 ? goal.ToString() : "—",
            Loc("Chapter2_SectionContinue", "继续"), false);
    }

    void EnsureCard()
    {
        Transform card = canvas != null ? canvas.transform.Find("SectionMap") : null;
        if (card != null && card.Find("MapWell") != null && builtVersion == UiVersion)
            return;
        if (canvas != null)
            Destroy(canvas.gameObject);
        canvas = null;
        cardRt = null;
        chainView = null;
        Build();
    }

    void RefreshTexts()
    {
        Font titleFont = LocalizationManager.GetCurrentOsFont(32);
        Font bodyFont = LocalizationManager.GetCurrentOsFont(22);
        Font smallFont = LocalizationManager.GetCurrentOsFont(14);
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
        if (sectionNoText != null)
        {
            UiNumberFont.Apply(sectionNoText);
            int nextId = pendingNodeId;
            RoguelikeNode n = RoguelikeMap.Get(pendingNodeId);
            if (n != null && n.next != null && n.next.Count > 0)
                nextId = n.next[0];
            sectionNoText.text = RoguelikeMap.LevelIdForNode(Mathf.Max(0, nextId)).ToString();
        }
        if (continueLabel != null)
        {
            if (bodyFont != null) continueLabel.font = bodyFont;
            continueLabel.text = Loc("Chapter2_SectionContinue", "继续");
        }
        if (backLabel != null)
        {
            if (bodyFont != null) backLabel.font = bodyFont;
            backLabel.text = Loc("Chapter2_SectionBack", "返回");
        }
        if (hintText != null)
        {
            if (smallFont != null) hintText.font = smallFont;
            hintText.text = Loc("Button_ContinueEnterHint", "（按Enter键）");
        }
    }

    void FinishSettle()
    {
        if (!open) return;
        if (!debugPreview)
        {
            LevelScorePanel.Instance?.Refresh();
            HighlightOfferUi.TryPresent();
        }
        SetContinueReady(true);
    }

    void SetContinueReady(bool ready)
    {
        goldSettled = ready;
        if (continueBtn != null)
            continueBtn.interactable = ready;
        if (backBtn != null)
            backBtn.interactable = ready;
        if (!ready)
        {
            if (continueImg != null)
                continueImg.color = new Color(Hot.r, Hot.g, Hot.b, 0.38f);
            if (continueLabel != null)
                continueLabel.color = new Color(ConfirmInk.r, ConfirmInk.g, ConfirmInk.b, 0.45f);
            if (backImg != null)
                backImg.color = new Color(GhostFill.r, GhostFill.g, GhostFill.b, 0.45f);
            if (backLabel != null)
                backLabel.color = new Color(Ink.r, Ink.g, Ink.b, 0.4f);
            ButtonTabNavigator.Clear();
            return;
        }

        continueBtn?.GetComponent<DialogButtonVisual>()?.Refresh();
        backBtn?.GetComponent<DialogButtonVisual>()?.Refresh();
        ButtonTabNavigator.Bind(backBtn, continueBtn);
    }

    void OnContinue()
    {
        if (!open || !goldSettled) return;
        if (HighlightOfferUi.BlocksProgress) return;
        UiButtonClickSfx.PlayClick();
        if (debugPreview)
        {
            CloseDebugPreview();
            return;
        }
        HideUi();
        RoguelikeMap.AddSectionScoreToRun(pendingSectionScore);

        if (DemoGate.IsChapter2DemoLastSection(pendingNodeId))
        {
            RoguelikeMap.CompletePendingIfAny();
            HtmlStyleLevelSelect.ShowChapter2Map();
            DemoExperienceEndUi.Show();
            return;
        }

        if (!RoguelikeMap.TryAdvanceToNextEncounter())
        {
            Debug.LogWarning("[Chapter2SectionComplete] 没有下一小节，回退完整通关");
            if (LevelManager.Instance != null)
                LevelManager.Instance.Victory();
            return;
        }

        ContinueSameRun();
    }

    void OnBack()
    {
        if (!open || !goldSettled) return;
        if (HighlightOfferUi.BlocksProgress) return;
        UiButtonClickSfx.PlayClick();
        if (debugPreview)
        {
            CloseDebugPreview();
            return;
        }
        HideUi();
        RoguelikeMap.AddSectionScoreToRun(pendingSectionScore);
        RoguelikeMap.CompletePendingIfAny();
        HtmlStyleLevelSelect.ShowChapter2Map();
    }

    void HideUi()
    {
        open = false;
        goldSettled = false;
        ButtonTabNavigator.Clear();
        chainView?.KillAdvanceAnim();
        if (cardRt != null)
            cardRt.DOKill();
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

        if (MainManager.ile is Level1 board)
            board.RebuildBoardForNextSection();
        else if (pc != null)
            pc.go();

        HousePanelClearPressure.NotifyGameplayStarted();
        RestartSectionAudio();
    }

    static void RestartSectionAudio()
    {
        if (ChapterUtil.SilencesAtmosphereBgm)
        {
            AtmosphereProxy.HardSilence();
            return;
        }
        if (LevelAtmosphereGate.UsesLevel5PhotoAtmosphere)
        {
            PhotoCycleHouseSync.LoadTracksIfReady();
            PhotoCycleHouseSync.NotifyGameplayStarted();
            return;
        }
        if (StatusContant.levelConfig != null)
            AtmosphereProxy.LoadLevelTracks(StatusContant.levelConfig.music);
        AtmosphereProxy.RestoreMasterVolume(0.2f);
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

        var dim = Img(root.transform, "Dim", new Color(0.01f, 0.03f, 0.06f, 0.78f));
        Stretch(dim.rectTransform);
        dim.raycastTarget = true;

        glowBehind = Img(root.transform, "CardGlow", new Color(Boom.r, Boom.g, Boom.b, 0.16f));
        var glowRt = glowBehind.rectTransform;
        glowRt.anchorMin = glowRt.anchorMax = glowRt.pivot = new Vector2(0.5f, 0.5f);
        glowRt.sizeDelta = new Vector2(MapW + 70f, MapH + HeadH + FootH + 70f);
        glowBehind.sprite = Round22();
        glowBehind.type = Image.Type.Sliced;
        glowBehind.raycastTarget = false;
        glowBehind.DOFade(0.08f, 1.4f).SetLoops(-1, LoopType.Yoyo).SetEase(Ease.InOutSine).SetUpdate(true);

        var cardGo = new GameObject("SectionMap", typeof(RectTransform), typeof(CanvasRenderer), typeof(Image), typeof(Outline), typeof(Shadow));
        cardGo.transform.SetParent(root.transform, false);
        cardRt = cardGo.GetComponent<RectTransform>();
        cardRt.anchorMin = cardRt.anchorMax = cardRt.pivot = new Vector2(0.5f, 0.5f);
        cardRt.sizeDelta = new Vector2(MapW, MapH + HeadH + FootH);
        cardRt.anchoredPosition = Vector2.zero;
        PaintSliced(cardGo.GetComponent<Image>(), Round22(), CardFill);
        var outline = cardGo.GetComponent<Outline>();
        outline.effectColor = new Color(Boom.r, Boom.g, Boom.b, 0.55f);
        outline.effectDistance = new Vector2(1.6f, -1.6f);
        var shadow = cardGo.GetComponent<Shadow>();
        shadow.effectColor = new Color(0f, 0f, 0f, 0.55f);
        shadow.effectDistance = new Vector2(0f, -14f);

        beamImg = Img(cardRt, "Beam", Color.white);
        beamImg.sprite = WhitePx();
        beamImg.color = new Color(Boom.r, Boom.g, Boom.b, 0.85f);
        beamImg.raycastTarget = false;
        var beamRt = beamImg.rectTransform;
        beamRt.anchorMin = new Vector2(0.08f, 1f);
        beamRt.anchorMax = new Vector2(0.92f, 1f);
        beamRt.pivot = new Vector2(0.5f, 1f);
        beamRt.sizeDelta = new Vector2(0f, 3f);
        beamRt.anchoredPosition = Vector2.zero;
        beamImg.DOFade(0.42f, 1.5f).SetLoops(-1, LoopType.Yoyo).SetEase(Ease.InOutSine).SetUpdate(true);

        eyebrowText = UiText(cardRt, "Eyebrow", 13, Boom, TextAnchor.MiddleLeft);
        var ebRt = eyebrowText.rectTransform;
        ebRt.anchorMin = new Vector2(0f, 1f);
        ebRt.anchorMax = new Vector2(0.6f, 1f);
        ebRt.pivot = new Vector2(0f, 1f);
        ebRt.anchoredPosition = new Vector2(28f, -12f);
        ebRt.sizeDelta = new Vector2(0f, 20f);
        eyebrowText.fontStyle = FontStyle.Bold;

        titleText = UiText(cardRt, "Title", 30, Color.white, TextAnchor.MiddleLeft);
        titleText.fontStyle = FontStyle.Bold;
        var ttRt = titleText.rectTransform;
        ttRt.anchorMin = new Vector2(0f, 1f);
        ttRt.anchorMax = new Vector2(0.62f, 1f);
        ttRt.pivot = new Vector2(0f, 1f);
        ttRt.anchoredPosition = new Vector2(28f, -32f);
        ttRt.sizeDelta = new Vector2(0f, 36f);

        sectionNoText = UiText(cardRt, "SectionNo", 42, Hot, TextAnchor.MiddleRight);
        sectionNoText.fontStyle = FontStyle.Bold;
        var noRt = sectionNoText.rectTransform;
        noRt.anchorMin = new Vector2(1f, 1f);
        noRt.anchorMax = new Vector2(1f, 1f);
        noRt.pivot = new Vector2(1f, 1f);
        noRt.anchoredPosition = new Vector2(-28f, -14f);
        noRt.sizeDelta = new Vector2(160f, 48f);

        var wellGo = new GameObject("MapWell", typeof(RectTransform), typeof(CanvasRenderer), typeof(Image), typeof(Outline));
        wellGo.transform.SetParent(cardRt, false);
        var wellRt = wellGo.GetComponent<RectTransform>();
        wellRt.anchorMin = new Vector2(0f, 0f);
        wellRt.anchorMax = new Vector2(1f, 1f);
        wellRt.offsetMin = new Vector2(18f, FootH);
        wellRt.offsetMax = new Vector2(-18f, -HeadH);
        var wellImg = wellGo.GetComponent<Image>();
        PaintSliced(wellImg, Round14(), WellFill);
        wellImg.raycastTarget = false;
        var wellOl = wellGo.GetComponent<Outline>();
        wellOl.effectColor = new Color(Boom.r, Boom.g, Boom.b, 0.28f);
        wellOl.effectDistance = new Vector2(1.1f, -1.1f);

        var mapHost = new GameObject("MapHost", typeof(RectTransform)).GetComponent<RectTransform>();
        mapHost.SetParent(wellRt, false);
        Stretch(mapHost);
        mapHost.offsetMin = new Vector2(6f, 6f);
        mapHost.offsetMax = new Vector2(-6f, -6f);

        chainView = ChapterLevelChainView.Ensure(mapHost, WhitePx());
        chainView.OnNodeChosen = null;
        chainView.OnPlayClicked = null;
        chainView.SetPlayButtonVisible(false);
        chainView.SetVisible(true);

        var btns = new GameObject("Btns", typeof(RectTransform), typeof(HorizontalLayoutGroup)).GetComponent<RectTransform>();
        btns.SetParent(cardRt, false);
        btns.anchorMin = new Vector2(0.5f, 0f);
        btns.anchorMax = new Vector2(0.5f, 0f);
        btns.pivot = new Vector2(0.5f, 0f);
        btns.anchoredPosition = new Vector2(0f, 36f);
        btns.sizeDelta = new Vector2(520f, BtnH);
        var hlg = btns.GetComponent<HorizontalLayoutGroup>();
        hlg.spacing = 18f;
        hlg.childAlignment = TextAnchor.MiddleCenter;
        hlg.childControlWidth = true;
        hlg.childControlHeight = true;
        hlg.childForceExpandWidth = false;
        hlg.childForceExpandHeight = true;

        backBtn = MakeButton(btns, "Back", GhostFill, Ink, 200f, false, out backLabel, out backImg);
        backBtn.onClick.AddListener(OnBack);
        continueBtn = MakeButton(btns, "Continue", Hot, ConfirmInk, 260f, true, out continueLabel, out continueImg);
        continueBtn.onClick.AddListener(OnContinue);

        hintText = UiText(cardRt, "EnterHint", 14, new Color(Hot.r, Hot.g, Hot.b, 0.7f), TextAnchor.MiddleCenter);
        var hintRt = hintText.rectTransform;
        hintRt.anchorMin = new Vector2(0f, 0f);
        hintRt.anchorMax = new Vector2(1f, 0f);
        hintRt.pivot = new Vector2(0.5f, 0f);
        hintRt.anchoredPosition = new Vector2(0f, 12f);
        hintRt.sizeDelta = new Vector2(0f, 20f);

        canvas.gameObject.SetActive(false);
        builtVersion = UiVersion;
    }

    static Button MakeButton(Transform parent, string name, Color fill, Color ink, float width, bool primary, out Text label, out Image img)
    {
        var go = new GameObject(name, typeof(RectTransform), typeof(CanvasRenderer), typeof(Image), typeof(Button), typeof(LayoutElement));
        go.transform.SetParent(parent, false);
        var le = go.GetComponent<LayoutElement>();
        le.minHeight = BtnH;
        le.preferredHeight = BtnH;
        le.minWidth = width;
        le.preferredWidth = width;
        le.flexibleWidth = 0f;
        img = go.GetComponent<Image>();
        PaintSliced(img, Round12(), fill);
        var btn = go.GetComponent<Button>();
        btn.targetGraphic = img;
        btn.transition = Selectable.Transition.None;
        label = UiText(go.transform, "L", 18, ink, TextAnchor.MiddleCenter);
        Stretch(label.rectTransform);
        label.fontStyle = FontStyle.Bold;
        label.raycastTarget = false;
        if (primary)
        {
            DialogButtonVisual.BindPrimary(btn, img, label, fill, ink)?.WithStrongFocus();
        }
        else
        {
            Outline ol = go.AddComponent<Outline>();
            ol.effectColor = GhostLine;
            ol.effectDistance = new Vector2(1.2f, -1.2f);
            DialogButtonVisual.Bind(btn, img, label, fill,
                new Color(0.12f, 0.2f, 0.32f, 0.96f), ink, Color.white,
                ol, GhostLine, Hot)?.WithStrongFocus();
        }
        return btn;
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

    static Sprite WhitePx()
    {
        if (s_white != null) return s_white;
        var tex = Texture2D.whiteTexture;
        s_white = Sprite.Create(tex, new Rect(0, 0, tex.width, tex.height), new Vector2(0.5f, 0.5f), 100f);
        s_white.name = "SectionWhite";
        return s_white;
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
