using System;
using System.Collections.Generic;
using DG.Tweening;
using UnityEngine;
using UnityEngine.UI;

/// <summary>
/// 房子补给。消除房子只排队；等本轮连锁结束、镜头收回常位、下一块已生成尚未下落时再暂停弹出。
/// 弹窗挂在和左上角分数同一块 Canvas 上。
/// </summary>
public class HouseSupplyUi : MonoBehaviour
{
    public static HouseSupplyUi Instance { get; private set; }

    public static bool IsOpen => Instance != null && Instance.sessionOpen;
    /// <summary>已记下房子消除、等连锁结束再弹；或窗口已开。</summary>
    public static bool IsBusy => Instance != null && (Instance.queued || Instance.sessionOpen);
    public static bool IsPending => Instance != null && Instance.queued && !Instance.sessionOpen;

    const float CardW = 520f;
    const float CardH = 372f;
    const float PopGrowDuration = 0.5f;
    const float IconFlyDuration = 0.5f;
    const float IconShakeDuration = 0.2f;
    const float IconRestSize = 96f;
    const float ShopW = 640f;
    const float ShopH = 560f;
    const int OverlaySort = 6000;

    static readonly Color Dim = new Color(0.01f, 0.02f, 0.04f, 0.68f);
    static readonly Color CardFill = new Color(0.055f, 0.094f, 0.149f, 0.96f);
    static readonly Color Ink = new Color(0.94f, 0.97f, 1f, 1f);
    static readonly Color Muted = new Color(0.75f, 0.84f, 0.92f, 0.82f);
    static readonly Color ConfirmFill = new Color(1f, 0.902f, 0.290f, 1f);
    static readonly Color ConfirmInk = new Color(0.086f, 0.071f, 0f, 1f);
    static readonly Color GhostFill = new Color(0.05f, 0.09f, 0.16f, 0.9f);
    static readonly Color GhostLine = new Color(1f, 1f, 1f, 0.22f);
    static readonly Color Accent = new Color(1f, 0.902f, 0.29f, 1f);
    static readonly Color HintFill = new Color(1f, 1f, 1f, 0.045f);
    static readonly Color BadgeFill = new Color(0.03f, 0.06f, 0.12f, 0.95f);
    static readonly Color SuccessFill = new Color(0.08f, 0.48f, 0.26f, 0.94f);
    static readonly Color SuccessInk = new Color(0.55f, 1f, 0.68f, 1f);
    static readonly Color SuccessBorder = new Color(0.78f, 1f, 0.86f, 1f);
    static readonly Color SuccessGlow = new Color(0.42f, 1f, 0.62f, 0.55f);
    static readonly Color DeniedFill = new Color(0.62f, 0.12f, 0.14f, 0.94f);
    static readonly Color DeniedInk = new Color(1f, 0.78f, 0.78f, 1f);
    static readonly Color DeniedBorder = new Color(1f, 0.62f, 0.64f, 1f);
    static readonly Color DeniedGlow = new Color(1f, 0.28f, 0.32f, 0.48f);
    static readonly Color RingGreen = new Color(0.18f, 1f, 0.32f, 1f);

    GameObject root;
    GameObject offerGo;
    Image dimImg;
    GameObject shopGo;
    Transform shopList;
    ScrollRect shopScroll;
    Text offerEyebrow;
    Text offerTitle;
    Text offerBody;
    Text offerYes;
    Text offerNo;
    Button offerYesBtn;
    Button offerNoBtn;
    Button shopCloseBtn;
    Text shopTitle;
    Text shopGold;
    Text shopHint;
    Text toastLabel;
    GameObject toastGo;
    GameObject successGo;
    CanvasGroup successGroup;
    Image successBg;
    Image successFrame;
    Image successHalo;
    Text successLabel;
    Tween successTween;
    Sequence flySeq;
    RectTransform flyIconRt;
    Vector3 pendingFlyWorld;
    Vector2 pendingFlyLocal;
    bool pendingFlyMapped;
    bool queued;
    bool sessionOpen;
    bool overlayAudioHeld;
    const string WaitTweenId = "HouseSupplyWait";
    static Sprite whiteSprite;
    static Sprite round22;
    static Sprite round12;
    static Sprite glowRing;

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
    static void Boot()
    {
        if (Instance != null) return;
        var go = new GameObject(nameof(HouseSupplyUi));
        DontDestroyOnLoad(go);
        go.AddComponent<HouseSupplyUi>();
    }

    void Awake()
    {
        if (Instance != null && Instance != this)
        {
            Destroy(gameObject);
            return;
        }
        Instance = this;
    }

    void OnDestroy()
    {
        if (Instance == this) Instance = null;
    }

    public static void NotifyCleared(IList<GameObject> blocks, int gained = 0)
    {
        try
        {
            HouseSupplyUi ui = Ensure();
            if (ui != null)
                ui.NotifyClearedInternal(blocks, gained);
        }
        catch (Exception e)
        {
            Debug.LogException(e);
        }
    }

    public static void CancelForVictory()
    {
        HouseSupplyUi ui = Instance;
        if (ui == null) return;
        ui.CancelQueuedInternal();
    }

    static HouseSupplyUi Ensure()
    {
        if (Instance != null) return Instance;
        Boot();
        return Instance;
    }

    void NotifyClearedInternal(IList<GameObject> blocks, int gained)
    {
        if (queued || IsOpen) return;
        if (Score2Manager.WouldReachGoal(gained)) return;
        if (blocks == null) return;
        bool hit = false;
        for (int i = 0; i < blocks.Count; i++)
        {
            if (!HouseSupplyPad.IsStamped(blocks[i])) continue;
            pendingFlyWorld = HouseSupplyPad.HudFlyWorld(blocks[i]);
            hit = true;
            break;
        }
        if (!hit) return;
        HouseSupplyPad.ConsumeStamped(blocks);
        queued = true;
        pendingFlyMapped = false;
        CancelHouseWait();
    }

    /// <summary>下一块已生成、尚未下落时调用：暂停并弹出购买。</summary>
    public static bool TryPresentAfterSpawn()
    {
        HouseSupplyUi ui = Instance;
        if (ui == null || !ui.queued || ui.sessionOpen)
            return false;
        if (StatusContant.FLAG == 2 || StatusContant.UPDATEFLAG == 2 || Score2Manager.WouldReachGoal(0))
        {
            ui.CancelQueuedInternal();
            return false;
        }
        ui.PresentAfterSpawn();
        return true;
    }

    void PresentAfterSpawn()
    {
        HoldOverlayAudio();
        GoldCoinBurstFx.ResumeWorld();
        ScoreNumberBurstFx.ResumeWorld();
        GoldRecycleCollectFx.ResumeWorld();
        EnsureUi();
        Canvas.ForceUpdateCanvases();
        pendingFlyMapped = TryWorldToHudLocal(pendingFlyWorld, out pendingFlyLocal);
        CancelHouseWait();
        DOVirtual.DelayedCall(0.06f, WaitFliesThenShow)
            .SetUpdate(true)
            .SetId(WaitTweenId);
    }

    void CancelQueuedInternal()
    {
        queued = false;
        CancelHouseWait();
        KillFlyIcon();
        if (sessionOpen)
            CloseAll();
        else
        {
            ReleaseOverlayAudio();
            HoldZoomCamera.ReleaseFxHold();
        }
    }

    void CancelHouseWait()
    {
        DOTween.Kill(WaitTweenId);
        CancelInvoke(nameof(WaitFliesThenShow));
        CancelInvoke(nameof(ShowOffer));
    }

    void WaitFliesThenShow()
    {
        GoldCoinBurstFx.ResumeWorld();
        ScoreNumberBurstFx.ResumeWorld();
        GoldRecycleCollectFx.ResumeWorld();

        bool camDone = HoldZoomCamera.IsAtHome;
        bool goldDone = !GoldCoinBurstFx.IsBusy;
        bool scoreDone = !ScoreNumberBurstFx.IsBusy;
        void tryShow()
        {
            if (!queued || sessionOpen) return;
            if (!camDone || !goldDone || !scoreDone) return;
            PlayHouseArriveThenOffer();
        }
        if (!camDone)
            HoldZoomCamera.WaitUntilHome(() => { camDone = true; tryShow(); });
        if (!goldDone)
            GoldCoinBurstFx.WaitUntilIdle(() => { goldDone = true; tryShow(); });
        if (!scoreDone)
            ScoreNumberBurstFx.WaitUntilIdle(() => { scoreDone = true; tryShow(); });
        if (camDone && goldDone && scoreDone)
        {
            PlayHouseArriveThenOffer();
            return;
        }
        DOVirtual.DelayedCall(1.2f, () =>
        {
            if (!queued || sessionOpen) return;
            PlayHouseArriveThenOffer();
        }).SetUpdate(true).SetId(WaitTweenId);
    }

    void Update()
    {
        if (!IsOpen) return;
        UnityEngine.Cursor.visible = true;
        UnityEngine.Cursor.lockState = CursorLockMode.None;
        if (flyIconRt != null && flyIconRt.gameObject.activeSelf)
            return;
        bool shopOn = shopGo != null && shopGo.activeSelf;
        if (shopOn)
        {
            if (Input.GetKeyDown(KeyCode.Escape) || Input.GetKeyDown(KeyCode.N))
                CloseAll();
            return;
        }
        if (Input.GetKeyDown(KeyCode.Escape) || Input.GetKeyDown(KeyCode.N))
            OnNo();
    }

    void PlayHouseArriveThenOffer()
    {
        if (sessionOpen)
            return;
        if (Score2Manager.WouldReachGoal(0))
        {
            CancelQueuedInternal();
            return;
        }
        queued = false;
        sessionOpen = true;
        AnalyticsManager.Instance?.NotifySupplyStationOpen(RoguelikeMap.PendingId);
        CancelHouseWait();
        HoldOverlayAudio();
        if (!EnsureUi())
        {
            ShowOffer();
            return;
        }
        if (flyIconRt == null)
        {
            ShowOffer();
            return;
        }

        flyIconRt.DOKill();
        if (flySeq != null && flySeq.IsActive())
            flySeq.Kill();
        flyIconRt.gameObject.SetActive(true);
        flyIconRt.SetAsLastSibling();
        pendingFlyMapped = TryWorldToHudLocal(pendingFlyWorld, out pendingFlyLocal);
        Vector2 from = pendingFlyMapped ? pendingFlyLocal : WorldToHudLocal(pendingFlyWorld);
        flyIconRt.anchoredPosition = from;
        flyIconRt.localRotation = Quaternion.identity;
        flyIconRt.localScale = new Vector3(2f, 2f, 1f);

        Vector2 center = HudCenterLocal();
        HouseSupplySfx.PlayFly();
        flySeq = DOTween.Sequence().SetUpdate(true).SetTarget(flyIconRt);
        Vector2 mid = Vector2.Lerp(from, center, 0.48f);
        Vector2 lift = new Vector2(0f, Mathf.Clamp((center - from).magnitude * 0.18f, 36f, 90f));
        flySeq.Append(flyIconRt.DOAnchorPos(mid + lift, IconFlyDuration * 0.45f).SetEase(Ease.OutCubic));
        flySeq.Join(flyIconRt.DOScale(1.15f, IconFlyDuration * 0.45f).SetEase(Ease.OutQuad));
        flySeq.Append(flyIconRt.DOAnchorPos(center, IconFlyDuration * 0.55f).SetEase(Ease.InCubic));
        flySeq.Join(flyIconRt.DOScale(1f, IconFlyDuration * 0.55f).SetEase(Ease.InQuad));
        flySeq.InsertCallback(IconFlyDuration, () => HouseSupplySfx.PlaySpark());
        flySeq.Append(flyIconRt.DOPunchRotation(new Vector3(0f, 0f, 16f), IconShakeDuration, 10, 0.7f));
        flySeq.Join(flyIconRt.DOPunchScale(Vector3.one * 0.16f, IconShakeDuration, 8, 0.55f));
        flySeq.OnComplete(() =>
        {
            flySeq = null;
            if (flyIconRt != null)
                flyIconRt.gameObject.SetActive(false);
            ShowOffer();
        });
        UnityEngine.Cursor.visible = true;
    }

    Vector2 WorldToHudLocal(Vector3 world)
    {
        TryWorldToHudLocal(world, out Vector2 local);
        return local;
    }

    bool TryWorldToHudLocal(Vector3 world, out Vector2 local)
    {
        local = Vector2.zero;
        RectTransform parent = FlyHudRect();
        if (parent == null)
            return false;
        Camera worldCam = Camera.main;
        Vector3 screen = worldCam != null
            ? worldCam.WorldToScreenPoint(world)
            : new Vector3(Screen.width * 0.5f, Screen.height * 0.5f, 0.1f);
        if (screen.z < 0f)
            screen.z = 0.1f;
        return RectTransformUtility.ScreenPointToLocalPointInRectangle(
            parent, screen, HudUiCamera(parent), out local);
    }

    Vector2 HudCenterLocal()
    {
        RectTransform parent = FlyHudRect();
        if (parent == null)
            return Vector2.zero;
        Vector2 screen = new Vector2(Screen.width * 0.5f, Screen.height * 0.5f);
        RectTransformUtility.ScreenPointToLocalPointInRectangle(parent, screen, HudUiCamera(parent), out Vector2 local);
        return local;
    }

    RectTransform FlyHudRect()
    {
        if (flyIconRt != null)
        {
            var rt = flyIconRt.parent as RectTransform;
            if (rt != null) return rt;
        }
        Transform root = LevelScorePanel.HudCanvasRoot();
        Canvas canvas = root != null ? root.GetComponentInParent<Canvas>() : null;
        if (canvas != null && canvas.rootCanvas != null)
            canvas = canvas.rootCanvas;
        return canvas != null ? canvas.transform as RectTransform : null;
    }

    static Camera HudUiCamera(RectTransform parent)
    {
        Canvas canvas = parent != null ? parent.GetComponentInParent<Canvas>() : null;
        if (canvas != null && canvas.rootCanvas != null)
            canvas = canvas.rootCanvas;
        if (canvas == null || canvas.renderMode == RenderMode.ScreenSpaceOverlay)
            return null;
        return canvas.worldCamera != null ? canvas.worldCamera : Camera.main;
    }

    void ShowOffer()
    {
        if (Score2Manager.WouldReachGoal(0))
        {
            CancelQueuedInternal();
            return;
        }
        bool firstOpen = !sessionOpen;
        queued = false;
        sessionOpen = true;
        HoldOverlayAudio();
        CancelHouseWait();
        if (!EnsureUi())
        {
            Debug.LogWarning("[HouseSupplyUi] 找不到游戏 Canvas，无法弹出技能补给");
            CancelQueuedInternal();
            return;
        }
        RefreshTexts();
        if (shopGo != null) shopGo.SetActive(false);
        if (offerGo != null) offerGo.SetActive(true);
        root.SetActive(true);
        root.transform.SetAsLastSibling();
        if (flyIconRt != null)
            flyIconRt.SetAsLastSibling();
        PlayOfferPopIn();
        BindOfferNav();
        UnityEngine.Cursor.visible = true;
        if (firstOpen)
            AnalyticsManager.Instance?.NotifySupplyStationOpen(RoguelikeMap.PendingId);
    }

    void PlayOfferPopIn()
    {
        if (offerGo == null) return;
        Transform card = offerGo.transform;
        DOTween.Kill(card);
        card.localScale = new Vector3(0.08f, 0.08f, 1f);
        card.DOScale(1f, PopGrowDuration).SetEase(Ease.OutCubic).SetUpdate(true).SetTarget(card);
        if (dimImg != null)
        {
            DOTween.Kill(dimImg);
            Color c = Dim;
            c.a = 0f;
            dimImg.color = c;
            dimImg.DOFade(Dim.a, PopGrowDuration).SetEase(Ease.OutQuad).SetUpdate(true);
        }
        HouseSupplySfx.PlayPop();
    }

    void BindOfferNav()
    {
        ButtonTabNavigator.Bind(offerYesBtn, offerNoBtn);
    }

    void BindShopNav()
    {
        var list = new List<Button>();
        if (shopList != null)
        {
            for (int i = 0; i < shopList.childCount; i++)
            {
                Button b = shopList.GetChild(i).GetComponent<Button>();
                if (b != null && b.gameObject.activeInHierarchy)
                    list.Add(b);
            }
        }
        if (shopCloseBtn != null)
            list.Add(shopCloseBtn);
        ButtonTabNavigator.Bind(list);
    }

    void ShowShop()
    {
        if (!EnsureUi()) return;
        RebuildShop();
        RefreshTexts();
        if (offerGo != null) offerGo.SetActive(false);
        if (shopGo != null) shopGo.SetActive(true);
        root.SetActive(true);
        BindShopNav();
        AnalyticsManager.Instance?.NotifySupplyStationOpen(RoguelikeMap.PendingId);
    }

    void OnYes()
    {
        if (SkillLoadout.IsRemainingFull)
        {
            ShowSlotsFull();
            return;
        }
        if (root != null)
            root.SetActive(false);
        ButtonTabNavigator.Clear();
        UiButtonClickSfx.PlayClick();
        SkillPickPageUi.ShowSupply(CloseAll, CloseAll);
    }

    void OnNo()
    {
        UiButtonClickSfx.PlayClick();
        CloseAll();
    }

    void TryBuy(int skill)
    {
        if (SkillLoadout.IsRemainingFull)
        {
            ShowSlotsFull();
            return;
        }
        int cost = SkillCatalog.GetUseCost(skill);
        if (!GoldWallet.TrySpend(cost, "skill_buy", AnalyticsManager.SkillId(skill)))
        {
            GoldShortfallUi.Show();
            return;
        }
        if (!SkillLoadout.TryAddRemaining(skill))
        {
            GoldWallet.AddSilent(cost);
            ShowSlotsFull();
            return;
        }
        AnalyticsManager.Instance?.NotifySkillBuy(skill, cost);
        AnalyticsManager.Instance?.NotifySupplyBuy(AnalyticsManager.SkillId(skill), cost);
        SkillSupplySfx.PlayUpgrade();
        ShowBuySuccess();
        CloseAll();
    }

    void HoldOverlayAudio()
    {
        if (overlayAudioHeld) return;
        overlayAudioHeld = true;
        HintOverlayAudio.Pause();
        SuppressPlayerDrop();
    }

    void ReleaseOverlayAudio()
    {
        if (!overlayAudioHeld) return;
        overlayAudioHeld = false;
        HintOverlayAudio.Resume();
    }

    static void SuppressPlayerDrop()
    {
        if (PlayerController.Instance != null)
            PlayerController.Instance.SuppressDropUntilKeyRelease();
    }

    void CloseAll()
    {
        queued = false;
        sessionOpen = false;
        ReleaseOverlayAudio();
        SuppressPlayerDrop();
        CancelHouseWait();
        KillFlyIcon();
        ButtonTabNavigator.Clear();
        if (root != null)
            root.SetActive(false);
        if (shopGo != null)
            shopGo.SetActive(false);
        if (offerGo != null)
        {
            DOTween.Kill(offerGo.transform);
            offerGo.transform.localScale = Vector3.one;
            offerGo.SetActive(false);
        }
        if (dimImg != null)
            DOTween.Kill(dimImg);
        SkillPickPageUi.Hide();
        if (SkillLoadout.IsSupplyEdit)
            SkillLoadout.CancelSupplyEdit();
        HoldZoomCamera.ReleaseFxHold();
        ResumeFallingAfterSupply();
    }

    static void ResumeFallingAfterSupply()
    {
        if (StatusContant.FLAG == 2 || StatusContant.UPDATEFLAG == 2)
            return;
        StatusContant.GAMESTATUS = 1;
        if (PlayerController.Instance != null)
            PlayerController.Instance.SuppressDropUntilKeyRelease();
    }

    void Ping(string msg, bool denied = false)
    {
        if (denied)
            SkillSupplySfx.PlayDenied();
        UiButtonClickSfx.SuppressClick();
        if (toastLabel == null || toastGo == null) return;
        toastLabel.text = msg;
        toastGo.SetActive(true);
        CancelInvoke(nameof(HideToast));
        Invoke(nameof(HideToast), 1.4f);
    }

    void HideToast()
    {
        if (toastGo != null)
            toastGo.SetActive(false);
    }

    bool EnsureUi()
    {
        Transform parent = LevelScorePanel.HudCanvasRoot();
        if (parent == null && LevelScorePanel.Instance != null)
            parent = LevelScorePanel.Instance.transform.parent;
        if (parent == null) return false;

        if (root != null)
        {
            if (root.transform.parent != parent)
                root.transform.SetParent(parent, false);
            if (successGo == null)
                BuildSuccessToast(parent);
            else if (successGo.transform.parent != parent)
                successGo.transform.SetParent(parent, false);
            if (flyIconRt != null && flyIconRt.Find("Mark") == null)
            {
                Destroy(flyIconRt.gameObject);
                flyIconRt = null;
            }
            if (flyIconRt == null)
                BuildFlyIcon(parent);
            else if (flyIconRt.parent != parent)
                flyIconRt.SetParent(parent, false);
            if (offerGo != null)
            {
                Transform badge = offerGo.transform.Find("Badge");
                if (badge != null && badge.Find("Halo") == null)
                {
                    Destroy(badge.gameObject);
                    badge = null;
                }
                if (badge == null)
                {
                    var mark = AttachHouseMark(offerGo.transform, "Badge", 72f);
                    Place(mark, 0.5f, 1f, 0.5f, 1f, 0f, -20f, 72f, 72f);
                }
            }
            ApplyOverlaySort(root, OverlaySort);
            return true;
        }

        root = new GameObject("HouseSupplyOverlay", typeof(RectTransform), typeof(Canvas), typeof(GraphicRaycaster));
        root.transform.SetParent(parent, false);
        Stretch(root.GetComponent<RectTransform>());
        ApplyOverlaySort(root, OverlaySort);
        root.transform.SetAsLastSibling();

        dimImg = Img(root.transform, "Dim", Dim, true);
        Stretch(dimImg.rectTransform);

        BuildOfferCard(root.transform);

        shopGo = Card(root.transform, "Shop", ShopW, ShopH);
        shopTitle = Label(shopGo.transform, "Title", 26, Ink, FontStyle.Bold, TextAnchor.MiddleCenter);
        Place(shopTitle.rectTransform, 0.5f, 1f, 0.5f, 1f, 0f, -22f, 560f, 36f);
        shopGold = Label(shopGo.transform, "Gold", 20, ConfirmFill, FontStyle.Bold, TextAnchor.MiddleRight);
        Place(shopGold.rectTransform, 1f, 1f, 1f, 1f, -24f, -22f, 180f, 32f);
        shopHint = Label(shopGo.transform, "Hint", 16, Muted, FontStyle.Normal, TextAnchor.MiddleCenter);
        Place(shopHint.rectTransform, 0.5f, 1f, 0.5f, 1f, 0f, -58f, 580f, 28f);
        var viewGo = new GameObject("ListView", typeof(RectTransform), typeof(CanvasRenderer), typeof(Image), typeof(RectMask2D), typeof(ScrollRect));
        viewGo.transform.SetParent(shopGo.transform, false);
        Place(viewGo.GetComponent<RectTransform>(), 0.5f, 1f, 0.5f, 1f, 0f, -92f, 580f, 290f);
        var viewImg = viewGo.GetComponent<Image>();
        viewImg.color = new Color(0f, 0f, 0f, 0f);
        viewImg.raycastTarget = true;
        shopScroll = viewGo.GetComponent<ScrollRect>();
        shopScroll.horizontal = false;
        shopScroll.vertical = true;
        shopScroll.movementType = ScrollRect.MovementType.Clamped;
        shopScroll.scrollSensitivity = 24f;
        shopScroll.inertia = true;
        var listGo = new GameObject("List", typeof(RectTransform));
        listGo.transform.SetParent(viewGo.transform, false);
        shopList = listGo.transform;
        var listRt = listGo.GetComponent<RectTransform>();
        listRt.anchorMin = new Vector2(0.5f, 1f);
        listRt.anchorMax = new Vector2(0.5f, 1f);
        listRt.pivot = new Vector2(0.5f, 1f);
        listRt.anchoredPosition = Vector2.zero;
        listRt.sizeDelta = new Vector2(580f, 290f);
        shopScroll.content = listRt;
        shopScroll.viewport = viewGo.GetComponent<RectTransform>();
        shopCloseBtn = Btn(shopGo.transform, "Close", GhostFill, Ink, 0f, () =>
        {
            UiButtonClickSfx.PlayClick();
            CloseAll();
        });
        shopGo.SetActive(false);

        toastGo = new GameObject("Toast", typeof(RectTransform));
        toastGo.transform.SetParent(root.transform, false);
        Place(toastGo.GetComponent<RectTransform>(), 0.5f, 0.5f, 0.5f, 0.5f, 0f, 200f, 640f, 48f);
        toastLabel = Label(toastGo.transform, "T", 22, ConfirmFill, FontStyle.Bold, TextAnchor.MiddleCenter);
        Stretch(toastLabel.rectTransform);
        toastGo.SetActive(false);

        BuildSuccessToast(parent);
        BuildFlyIcon(parent);

        root.SetActive(false);
        return true;
    }

    static void ApplyOverlaySort(GameObject go, int order)
    {
        if (go == null) return;
        Canvas overlay = go.GetComponent<Canvas>();
        if (overlay == null)
            overlay = go.AddComponent<Canvas>();
        overlay.overrideSorting = true;
        overlay.sortingOrder = order;
        if (go.GetComponent<GraphicRaycaster>() == null)
            go.AddComponent<GraphicRaycaster>();
    }

    void BuildFlyIcon(Transform parent)
    {
        if (flyIconRt != null) return;
        var go = new GameObject("HouseSupplyFlyIcon", typeof(RectTransform), typeof(Canvas));
        go.transform.SetParent(parent, false);
        flyIconRt = go.GetComponent<RectTransform>();
        Place(flyIconRt, 0.5f, 0.5f, 0.5f, 0.5f, 0f, 0f, IconRestSize, IconRestSize);
        var overlay = go.GetComponent<Canvas>();
        overlay.overrideSorting = true;
        overlay.sortingOrder = OverlaySort + 20;
        AttachHouseMark(go.transform, "Mark", IconRestSize);
        go.SetActive(false);
    }

    void KillFlyIcon()
    {
        if (flySeq != null && flySeq.IsActive())
        {
            flySeq.Kill();
            flySeq = null;
        }
        if (flyIconRt != null)
        {
            flyIconRt.DOKill();
            flyIconRt.gameObject.SetActive(false);
        }
    }

    void BuildSuccessToast(Transform parent)
    {
        if (successGo != null && successFrame == null)
        {
            Destroy(successGo);
            successGo = null;
            successGroup = null;
            successBg = null;
            successLabel = null;
            successHalo = null;
        }
        if (successGo != null) return;
        successGo = new GameObject("HouseSupplySuccess", typeof(RectTransform), typeof(CanvasGroup), typeof(Canvas));
        successGo.transform.SetParent(parent, false);
        Place(successGo.GetComponent<RectTransform>(), 0.5f, 0.5f, 0.5f, 0.5f, 0f, 0f, 528f, 72f);
        successGroup = successGo.GetComponent<CanvasGroup>();
        successGroup.blocksRaycasts = false;
        successGroup.interactable = false;
        var overlay = successGo.GetComponent<Canvas>();
        overlay.overrideSorting = true;
        overlay.sortingOrder = OverlaySort + 10;

        successHalo = Img(successGo.transform, "Halo", SuccessGlow, false);
        PaintSliced(successHalo, Round12(), SuccessGlow);
        StretchOut(successHalo.rectTransform, 6f);

        successFrame = Img(successGo.transform, "Frame", SuccessBorder, false);
        PaintSliced(successFrame, Round12(), SuccessBorder);
        Stretch(successFrame.rectTransform);

        successBg = Img(successGo.transform, "Bg", SuccessFill, false);
        PaintSliced(successBg, Round12(), SuccessFill);
        StretchPad(successBg.rectTransform, 3f);

        successLabel = Label(successGo.transform, "T", 24, SuccessInk, FontStyle.Bold, TextAnchor.MiddleCenter);
        StretchPad(successLabel.rectTransform, 6f);
        successGo.SetActive(false);
    }

    public static void ShowBuySuccess()
    {
        HouseSupplyUi ui = Ensure();
        if (ui != null)
            ui.ShowHudToast(Loc("HouseSupply_BuyOk", "购买成功"), SuccessInk, denied: false);
    }

    public static void ShowSlotsFull()
    {
        HouseSupplyUi ui = Ensure();
        if (ui != null)
            ui.ShowHudToast(
                Loc("HouseSupply_SlotsFull", "技能槽已满，先将已有技能使用"),
                DeniedInk, denied: true);
    }

    void ShowHudToast(string msg, Color ink, bool denied)
    {
        if (!EnsureUi() || successGo == null || successGroup == null) return;
        UiButtonClickSfx.SuppressClick();
        if (denied)
            SkillSupplySfx.PlayDenied();
        PaintToastChrome(denied);
        if (successLabel != null)
        {
            successLabel.color = ink;
            successLabel.text = msg;
        }
        successGo.SetActive(true);
        successGo.transform.SetAsLastSibling();
        if (successTween != null && successTween.IsActive())
            successTween.Kill();
        successGo.transform.DOKill();
        successGo.transform.localScale = new Vector3(0.92f, 0.92f, 1f);
        successGo.transform.DOScale(1f, 0.16f).SetEase(Ease.OutBack).SetUpdate(true);
        successGroup.alpha = 1f;
        successTween = DOTween.Sequence().SetUpdate(true)
            .AppendInterval(1f)
            .Append(successGroup.DOFade(0f, 0.5f).SetEase(Ease.OutQuad))
            .OnComplete(() =>
            {
                if (successGo != null)
                    successGo.SetActive(false);
                if (successGroup != null)
                    successGroup.alpha = 1f;
                if (successGo != null)
                    successGo.transform.localScale = Vector3.one;
            });
    }

    void PaintToastChrome(bool denied)
    {
        Color fill = denied ? DeniedFill : SuccessFill;
        Color frame = denied ? DeniedBorder : SuccessBorder;
        Color halo = denied ? DeniedGlow : SuccessGlow;
        if (successHalo != null)
            PaintSliced(successHalo, Round12(), halo);
        if (successFrame != null)
            PaintSliced(successFrame, Round12(), frame);
        if (successBg != null)
            PaintSliced(successBg, Round12(), fill);
    }

    void RebuildShop()
    {
        if (shopList == null) return;
        for (int i = shopList.childCount - 1; i >= 0; i--)
            Destroy(shopList.GetChild(i).gameObject);
        int row = 0;
        for (int i = 0; i < SkillCatalog.UnlockedCount; i++)
        {
            if (!SkillCatalog.IsOwned(i)) continue;
            int skill = i;
            var go = new GameObject("S" + i, typeof(RectTransform), typeof(Image), typeof(Button));
            go.transform.SetParent(shopList, false);
            Place(go.GetComponent<RectTransform>(), 0.5f, 1f, 0.5f, 1f, 0f, -8f - row * 58f, 560f, 52f);
            var img = go.GetComponent<Image>();
            img.sprite = White();
            img.color = GhostFill;
            img.raycastTarget = true;
            var btn = go.GetComponent<Button>();
            btn.targetGraphic = img;
            btn.transition = Selectable.Transition.None;
            btn.onClick.AddListener(() => TryBuy(skill));
            SkillMarkArt.AttachUi(go.transform, out Image icon, out Image frame, 0f, 0.5f, 0f, 0.5f, 10f, 0f, 40f, 0f);
            SkillMarkArt.Bind(icon, frame, skill, 1f);
            SkillMarkArt.AttachQtyBadge(icon.transform, out Image qtyBg, out Text qtyLabel, 18f);
            SkillMarkArt.BindQty(qtyBg, qtyLabel, SkillLoadout.CountOf(SkillLoadout.Remaining, skill));
            var name = Label(go.transform, "N", 20, Ink, FontStyle.Bold, TextAnchor.MiddleLeft);
            Place(name.rectTransform, 0f, 0.5f, 0f, 0.5f, 58f, 0f, 280f, 40f);
            name.text = SkillCatalog.GetName(skill);
            var cost = Label(go.transform, "C", 20, ConfirmFill, FontStyle.Bold, TextAnchor.MiddleRight);
            Place(cost.rectTransform, 1f, 0.5f, 1f, 0.5f, -16f, 0f, 140f, 40f);
            cost.text = "-" + SkillCatalog.GetUseCost(skill);
            DialogButtonVisual.BindGhost(btn, img, name, GhostFill, Ink, null);
            row++;
        }
        float contentH = Mathf.Max(290f, 8f + row * 58f);
        var contentRt = shopList as RectTransform;
        if (contentRt != null)
            contentRt.sizeDelta = new Vector2(580f, contentH);
        if (shopScroll != null)
        {
            shopScroll.vertical = row > 5;
            shopScroll.normalizedPosition = new Vector2(0f, 1f);
        }
    }

    void RefreshTexts()
    {
        if (offerEyebrow != null)
        {
            UiNumberFont.Apply(offerEyebrow);
            offerEyebrow.text = Loc("HouseSupply_Eyebrow", "SUPPLY");
        }
        if (offerTitle != null) offerTitle.text = Loc("HouseSupply_Title", "技能补给");
        if (offerBody != null) offerBody.text = Loc("HouseSupply_Body", "消除了房子方块，可以打开技能补给购买技能。");
        if (offerYes != null) offerYes.text = Loc("HouseSupply_Yes", "打开");
        if (offerNo != null) offerNo.text = Loc("HouseSupply_No", "放弃购买");
        if (shopTitle != null) shopTitle.text = Loc("HouseSupply_ShopTitle", "技能补给");
        if (shopHint != null) shopHint.text = Loc("HouseSupply_ShopHint", "点一项技能，花费金币加入本关技能槽");
        if (shopGold != null)
        {
            try { shopGold.text = GameUtils.FormatHudK(GoldWallet.Get()); }
            catch { shopGold.text = ""; }
        }
        if (shopGo != null)
        {
            Transform close = shopGo.transform.Find("Close/L");
            if (close != null)
            {
                Text t = close.GetComponent<Text>();
                if (t != null) t.text = Loc("HouseSupply_Close", "关闭");
            }
        }
    }

    void BuildOfferCard(Transform parent)
    {
        var go = new GameObject("Offer", typeof(RectTransform), typeof(Image), typeof(Shadow));
        go.transform.SetParent(parent, false);
        offerGo = go;
        var rt = go.GetComponent<RectTransform>();
        Place(rt, 0.5f, 0.5f, 0.5f, 0.5f, 0f, 0f, CardW, CardH);
        PaintSliced(go.GetComponent<Image>(), Round22(), CardFill);
        var shadow = go.GetComponent<Shadow>();
        shadow.effectColor = new Color(0f, 0f, 0f, 0.52f);
        shadow.effectDistance = new Vector2(0f, -12f);

        var accent = Img(go.transform, "Accent", Accent, false);
        Place(accent.rectTransform, 0.5f, 1f, 0.5f, 1f, 0f, -10f, 168f, 3f);
        PaintSliced(accent, Round12(), Accent);

        var badge = AttachHouseMark(go.transform, "Badge", 72f);
        Place(badge, 0.5f, 1f, 0.5f, 1f, 0f, -20f, 72f, 72f);

        offerEyebrow = Label(go.transform, "Eyebrow", 13, Accent, FontStyle.Bold, TextAnchor.MiddleCenter);
        Place(offerEyebrow.rectTransform, 0.5f, 1f, 0.5f, 1f, 0f, -108f, 440f, 22f);
        offerEyebrow.horizontalOverflow = HorizontalWrapMode.Overflow;

        offerTitle = Label(go.transform, "Title", 32, Ink, FontStyle.Bold, TextAnchor.MiddleCenter);
        Place(offerTitle.rectTransform, 0.5f, 1f, 0.5f, 1f, 0f, -132f, 460f, 42f);

        var hint = Img(go.transform, "Hint", HintFill, false);
        Place(hint.rectTransform, 0.5f, 1f, 0.5f, 1f, 0f, -184f, 456f, 72f);
        PaintSliced(hint, Round12(), HintFill);
        offerBody = Label(hint.transform, "Body", 18, Muted, FontStyle.Normal, TextAnchor.MiddleCenter);
        Place(offerBody.rectTransform, 0.5f, 0.5f, 0.5f, 0.5f, 0f, 0f, 420f, 56f);

        offerNo = OfferBtn(go.transform, "No", GhostFill, Ink, -118f, false, OnNo, out offerNoBtn);
        offerYes = OfferBtn(go.transform, "Yes", ConfirmFill, ConfirmInk, 118f, true, OnYes, out offerYesBtn);
    }

    static Text OfferBtn(Transform parent, string name, Color fill, Color ink, float x, bool primary, UnityEngine.Events.UnityAction click, out Button btn)
    {
        var go = new GameObject(name, typeof(RectTransform), typeof(Image), typeof(Button));
        go.transform.SetParent(parent, false);
        Place(go.GetComponent<RectTransform>(), 0.5f, 0f, 0.5f, 0f, x, 24f, primary ? 208f : 188f, 48f);
        var img = go.GetComponent<Image>();
        PaintSliced(img, Round12(), fill);
        btn = go.GetComponent<Button>();
        btn.targetGraphic = img;
        btn.transition = Selectable.Transition.None;
        btn.onClick.AddListener(click);
        Outline ol = null;
        if (!primary)
        {
            ol = go.AddComponent<Outline>();
            ol.effectColor = GhostLine;
            ol.effectDistance = new Vector2(1.1f, -1.1f);
        }
        var t = Label(go.transform, "L", 20, ink, FontStyle.Bold, TextAnchor.MiddleCenter);
        Stretch(t.rectTransform);
        if (primary)
            DialogButtonVisual.BindPrimary(btn, img, t, fill, ink);
        else
            DialogButtonVisual.BindGhost(btn, img, t, fill, ink, ol);
        return t;
    }

    static Image Img(Transform parent, string name, Color c, bool raycast)
    {
        var go = new GameObject(name, typeof(RectTransform), typeof(Image));
        go.transform.SetParent(parent, false);
        var img = go.GetComponent<Image>();
        img.sprite = White();
        img.color = c;
        img.raycastTarget = raycast;
        return img;
    }

    static GameObject Card(Transform parent, string name, float w, float h)
    {
        var go = new GameObject(name, typeof(RectTransform), typeof(Image));
        go.transform.SetParent(parent, false);
        Place(go.GetComponent<RectTransform>(), 0.5f, 0.5f, 0.5f, 0.5f, 0f, 0f, w, h);
        PaintSliced(go.GetComponent<Image>(), Round22(), CardFill);
        return go;
    }

    static Button Btn(Transform parent, string name, Color fill, Color ink, float x, UnityEngine.Events.UnityAction click)
    {
        var go = new GameObject(name, typeof(RectTransform), typeof(Image), typeof(Button));
        go.transform.SetParent(parent, false);
        Place(go.GetComponent<RectTransform>(), 0.5f, 0f, 0.5f, 0f, x, 28f, 188f, 48f);
        var img = go.GetComponent<Image>();
        PaintSliced(img, Round12(), fill);
        img.raycastTarget = true;
        var btn = go.GetComponent<Button>();
        btn.targetGraphic = img;
        btn.transition = Selectable.Transition.None;
        btn.onClick.AddListener(click);
        var t = Label(go.transform, "L", 22, ink, FontStyle.Bold, TextAnchor.MiddleCenter);
        Stretch(t.rectTransform);
        var ol = go.AddComponent<Outline>();
        ol.effectColor = GhostLine;
        ol.effectDistance = new Vector2(1.1f, -1.1f);
        DialogButtonVisual.BindGhost(btn, img, t, fill, ink, ol);
        return btn;
    }

    static Text Label(Transform parent, string name, int size, Color c, FontStyle style, TextAnchor anchor)
    {
        var go = new GameObject(name, typeof(RectTransform), typeof(Text));
        go.transform.SetParent(parent, false);
        var t = go.GetComponent<Text>();
        t.font = LocalizationManager.GetCurrentOsFont(size);
        if (t.font == null)
            t.font = Resources.GetBuiltinResource<Font>("Arial.ttf");
        t.fontSize = size;
        t.fontStyle = style;
        t.color = c;
        t.alignment = anchor;
        t.horizontalOverflow = HorizontalWrapMode.Wrap;
        t.verticalOverflow = VerticalWrapMode.Overflow;
        t.raycastTarget = false;
        t.supportRichText = false;
        return t;
    }

    static Sprite White()
    {
        if (whiteSprite != null) return whiteSprite;
        var tex = new Texture2D(1, 1, TextureFormat.RGBA32, false);
        tex.SetPixel(0, 0, Color.white);
        tex.Apply(false, true);
        whiteSprite = Sprite.Create(tex, new Rect(0f, 0f, 1f, 1f), new Vector2(0.5f, 0.5f), 100f);
        return whiteSprite;
    }

    static void PaintSliced(Image img, Sprite sprite, Color color)
    {
        img.sprite = sprite;
        img.type = Image.Type.Sliced;
        img.color = color;
        img.pixelsPerUnitMultiplier = 1f;
    }

    static Sprite Round22()
    {
        if (round22 == null) round22 = MakeRound(64, 18);
        return round22;
    }

    static Sprite Round12()
    {
        if (round12 == null) round12 = MakeRound(64, 12);
        return round12;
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
        var sp = Sprite.Create(tex, new Rect(0, 0, size, size), new Vector2(0.5f, 0.5f), 100f, 0, SpriteMeshType.FullRect, new Vector4(radius, radius, radius, radius));
        sp.name = "HouseSupplyRound" + radius;
        return sp;
    }

    static void Place(RectTransform rt, float ax, float ay, float px, float py, float x, float y, float w, float h)
    {
        rt.anchorMin = rt.anchorMax = new Vector2(ax, ay);
        rt.pivot = new Vector2(px, py);
        rt.anchoredPosition = new Vector2(x, y);
        rt.sizeDelta = new Vector2(w, h);
    }

    static void Stretch(RectTransform rt)
    {
        rt.anchorMin = Vector2.zero;
        rt.anchorMax = Vector2.one;
        rt.offsetMin = rt.offsetMax = Vector2.zero;
    }

    static void StretchPad(RectTransform rt, float pad)
    {
        rt.anchorMin = Vector2.zero;
        rt.anchorMax = Vector2.one;
        rt.offsetMin = new Vector2(pad, pad);
        rt.offsetMax = new Vector2(-pad, -pad);
    }

    static void StretchOut(RectTransform rt, float extra)
    {
        rt.anchorMin = Vector2.zero;
        rt.anchorMax = Vector2.one;
        rt.offsetMin = new Vector2(-extra, -extra);
        rt.offsetMax = new Vector2(extra, extra);
    }

    /// <summary>房子图标缩小一半，外圈绿色辉光呼吸。用于补给弹窗 / 飞入 / 购买页。</summary>
    public static RectTransform AttachHouseMark(Transform parent, string name, float ringSize)
    {
        var go = new GameObject(name, typeof(RectTransform));
        go.transform.SetParent(parent, false);
        var rt = go.GetComponent<RectTransform>();
        rt.anchorMin = rt.anchorMax = rt.pivot = new Vector2(0.5f, 0.5f);
        rt.sizeDelta = new Vector2(ringSize, ringSize);

        float houseSize = ringSize * 0.5f;
        Image halo = Img(go.transform, "Halo", new Color(RingGreen.r, RingGreen.g, RingGreen.b, 0.32f), false);
        halo.sprite = GlowRing();
        halo.type = Image.Type.Simple;
        halo.preserveAspect = true;
        Place(halo.rectTransform, 0.5f, 0.5f, 0.5f, 0.5f, 0f, 0f, ringSize * 1.22f, ringSize * 1.22f);

        Image ring = Img(go.transform, "Ring", RingGreen, false);
        ring.sprite = GlowRing();
        ring.type = Image.Type.Simple;
        ring.preserveAspect = true;
        Place(ring.rectTransform, 0.5f, 0.5f, 0.5f, 0.5f, 0f, 0f, ringSize, ringSize);

        Image icon = Img(go.transform, "House", Color.white, false);
        Place(icon.rectTransform, 0.5f, 0.5f, 0.5f, 0.5f, 0f, 0f, houseSize, houseSize);
        Sprite house = HouseSupplyPad.GetHouseSprite();
        if (house != null)
        {
            icon.sprite = house;
            icon.type = Image.Type.Simple;
            icon.preserveAspect = true;
            icon.color = Color.white;
        }

        HouseSupplyIconPulse pulse = go.GetComponent<HouseSupplyIconPulse>();
        if (pulse == null) pulse = go.AddComponent<HouseSupplyIconPulse>();
        pulse.Bind(halo, ring);
        return rt;
    }

    static Sprite GlowRing()
    {
        if (glowRing != null) return glowRing;
        const int n = 128;
        var tex = new Texture2D(n, n, TextureFormat.RGBA32, false)
        {
            wrapMode = TextureWrapMode.Clamp,
            filterMode = FilterMode.Bilinear
        };
        var px = new Color32[n * n];
        for (int y = 0; y < n; y++)
        {
            float v = (y + 0.5f) / n;
            for (int x = 0; x < n; x++)
            {
                float u = (x + 0.5f) / n;
                float dx = u - 0.5f;
                float dy = v - 0.5f;
                float r = Mathf.Sqrt(dx * dx + dy * dy);
                const float mid = 0.40f;
                float dist = Mathf.Abs(r - mid);
                if (r > 0.50f || r < 0.22f)
                {
                    px[y * n + x] = new Color32(0, 0, 0, 0);
                    continue;
                }
                float t = Mathf.Clamp01(dist / 0.030f);
                t = t * t * (3f - 2f * t);
                float stroke = 1f - t;
                float ht = Mathf.Clamp01(dist / 0.11f);
                ht = ht * ht * (3f - 2f * ht);
                float halo = 1f - ht;
                float a = Mathf.Max(stroke, halo * 0.52f);
                byte b = (byte)Mathf.Clamp(Mathf.RoundToInt(a * 255f), 0, 255);
                px[y * n + x] = a < 0.02f ? new Color32(0, 0, 0, 0) : new Color32(255, 255, 255, b);
            }
        }
        tex.SetPixels32(px);
        tex.Apply(false, false);
        glowRing = Sprite.Create(tex, new Rect(0f, 0f, n, n), new Vector2(0.5f, 0.5f), 100f);
        glowRing.name = "HouseSupplyGlowRing";
        return glowRing;
    }

    static string Loc(string key, string fallback)
    {
        try
        {
            string t = LocalizationManager.GetText(key);
            if (string.IsNullOrEmpty(t) || t == key) return fallback;
            return t;
        }
        catch
        {
            return fallback;
        }
    }
}

public sealed class HouseSupplyIconPulse : MonoBehaviour
{
    static readonly Color Green = new Color(0.18f, 1f, 0.32f, 1f);
    Image halo;
    Image ring;
    Vector3 haloBase = Vector3.one;
    Vector3 ringBase = Vector3.one;

    public void Bind(Image haloImg, Image ringImg)
    {
        halo = haloImg;
        ring = ringImg;
        haloBase = halo != null ? halo.rectTransform.localScale : Vector3.one;
        ringBase = ring != null ? ring.rectTransform.localScale : Vector3.one;
    }

    void LateUpdate()
    {
        if (ring == null) return;
        float breath = 0.5f + 0.5f * Mathf.Sin(Time.unscaledTime * 2.4f);
        float flash = breath * breath;
        Color c = Green;
        float lum = Mathf.Lerp(0.55f, 1f, flash);
        c.r *= lum;
        c.g *= lum;
        c.b *= lum;
        c.a = 1f;
        ring.color = c;
        ring.rectTransform.localScale = ringBase * (0.96f + 0.08f * breath);
        if (halo == null) return;
        Color h = Green;
        h.a = Mathf.Lerp(0.18f, 0.55f, flash);
        halo.color = h;
        halo.rectTransform.localScale = haloBase * (0.96f + 0.10f * breath);
    }
}
