// SPDX-License-Identifier: MIT
// Copyright (c) 2026 boom-cube contributors
using System;
using DG.Tweening;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

/// <summary>
/// 进关选技能页：只保留标题；右侧已选卡与左侧格子同宽。
/// 不改首页技能列表页。
/// </summary>
public class SkillPickPageUi : MonoBehaviour
{
    public static SkillPickPageUi Instance { get; private set; }

    const int CanvasSort = 5800;
    const int Cols = 5;
    const float CellW = 192f;
    const float CellH = 136f;
    const float TitleH = 56f;
    const float TitleToBoard = 36f;
    const float HeaderH = 40f;
    const float GridTop = -48f;
    const float GridH = 616f;
    const float PreviewH = 44f;
    const float BoardH = HeaderH + GridH + PreviewH + 14f;
    const float LeftW = 1048f;
    const float ColGap = 24f;
    const float RightPad = 16f;
    const float RightW = CellW + RightPad * 2f;
    const float SlotGap = 8f;
    const int SlotVisualRows = SkillLoadout.MaxPicksCap;

    static readonly Color Ink = new Color(0.918f, 0.965f, 1f, 1f);
    static readonly Color Muted = new Color(0.745f, 0.843f, 0.922f, 0.62f);
    static readonly Color Boom = new Color(0f, 0.941f, 1f, 1f);
    static readonly Color Hot = new Color(1f, 0.922f, 0.016f, 1f);
    static readonly Color Locked = new Color(0.290f, 0.333f, 0.392f, 1f);
    static readonly Color OwnedFill = new Color(0f, 0.941f, 1f, 0.07f);
    static readonly Color OwnedLine = new Color(0f, 0.941f, 1f, 0.18f);
    static readonly Color LockedFill = new Color(0.016f, 0.024f, 0.039f, 0.88f);
    static readonly Color LockedLine = new Color(0.314f, 0.353f, 0.412f, 0.45f);
    static readonly Color HoverFill = new Color(1f, 0.922f, 0.016f, 0.10f);
    static readonly Color HoverLine = new Color(1f, 0.922f, 0.016f, 0.75f);
    static readonly Color SlotEmptyFill = new Color(1f, 0.922f, 0.016f, 0.04f);
    static readonly Color SlotEmptyLine = new Color(1f, 0.922f, 0.016f, 0.28f);
    static readonly Color SlotFill = new Color(1f, 0.922f, 0.016f, 0.12f);
    static readonly Color SlotLine = new Color(1f, 0.922f, 0.016f, 0.55f);
    static readonly Color NewFill = new Color(0.08f, 0.72f, 1f, 0.58f);
    static readonly Color NewHoverFill = new Color(0.18f, 0.82f, 1f, 0.70f);
    static readonly Color PanelFill = new Color(0.024f, 0.055f, 0.094f, 0.72f);
    static readonly Color PanelLine = new Color(0f, 0.941f, 1f, 0.22f);
    static readonly Color ConfirmFill = new Color(1f, 0.902f, 0.290f, 1f);
    static readonly Color ConfirmInk = new Color(0.086f, 0.071f, 0f, 1f);
    static readonly Color GhostFill = new Color(0f, 0.941f, 1f, 0.12f);
    static readonly Color GhostLine = new Color(0f, 0.941f, 1f, 0.40f);
    static readonly Color ForbidInk = new Color(0.239f, 0.290f, 0.361f, 1f);

    static Sprite s_shield;
    static Sprite s_forbid;

    Canvas canvas;
    CanvasGroup group;
    Text titleText;
    Text leftLabel;
    Text ownedHint;
    Text previewText;
    Text rightLabel;
    Text countText;
    Text confirmLabel;
    Text backLabel;
    Text toastText;
    CanvasGroup toastGroup;
    GameObject payDlg;
    Text payTitle;
    Text payTotalCaption;
    Text payTotalValue;
    Text payDeductCaption;
    Text payDeductValue;
    Text payEnterLabel;
    Text payCancelLabel;
    GameObject emptyDlg;
    Text emptyTitle;
    Text emptyBody;
    Text emptyContinueLabel;
    Text emptyCancelLabel;
    GameObject buyHintDlg;
    Text buyHintBody;
    Text buyHintContinueLabel;
    Image payTotalIcon;
    Image payDeductIcon;
    readonly CellUi[] leftCells = new CellUi[SkillCatalog.Count];
    readonly SlotUi[] rightSlots = new SlotUi[SkillLoadout.MaxPicksCap];
    Action onConfirm;
    Action onCancel;
    float ignoreInputUntil;
    int hoverIndex;
    Tween toastTween;
    bool supplyMode;

    struct CellUi
    {
        public Image bg;
        public Outline line;
        public Image badge;
        public Text name;
        public Image costIcon;
        public Text costLabel;
        public Button btn;
    }

    struct SlotUi
    {
        public Image bg;
        public Outline line;
        public Text name;
        public Image costIcon;
        public Text costLabel;
        public Button deleteBtn;
        public Text deleteLabel;
    }

    public static bool IsVisible =>
        Instance != null && Instance.canvas != null && Instance.canvas.gameObject.activeInHierarchy;

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
    static void Boot() => Ensure();

    public static SkillPickPageUi Ensure()
    {
        if (Instance != null) return Instance;
        var go = new GameObject(nameof(SkillPickPageUi));
        DontDestroyOnLoad(go);
        Instance = go.AddComponent<SkillPickPageUi>();
        return Instance;
    }

    public static void Show(Action confirm, Action cancel) => Ensure().ShowInternal(confirm, cancel, false);

    public static void ShowSupply(Action confirm, Action cancel) => Ensure().ShowInternal(confirm, cancel, true);

    public static void Hide()
    {
        if (Instance != null) Instance.SetVisible(false);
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
        LocalizationManager.OnLanguageChanged -= RefreshTexts;
    }

    void Update()
    {
        if (!IsVisible) return;
        if (Time.unscaledTime < ignoreInputUntil) return;
        if (Input.GetKeyDown(KeyCode.Escape))
        {
            UiButtonClickSfx.PlayClick();
            if (payDlg != null && payDlg.activeSelf)
            {
                HidePayDlg();
                return;
            }
            if (emptyDlg != null && emptyDlg.activeSelf)
            {
                HideEmptyDlg();
                return;
            }
            if (buyHintDlg != null && buyHintDlg.activeSelf)
            {
                HideBuyHintDlg();
                return;
            }
            Cancel();
        }
        if (buyHintDlg != null && buyHintDlg.activeSelf
            && (Input.GetKeyDown(KeyCode.Return) || Input.GetKeyDown(KeyCode.KeypadEnter)))
        {
            HideBuyHintDlg();
        }
    }

    void ShowInternal(Action confirm, Action cancel, bool supply)
    {
        onConfirm = confirm;
        onCancel = cancel;
        supplyMode = supply;
        if (supply)
            SkillLoadout.BeginSupplyEdit();
        else
            SkillLoadout.BeginSession();
        hoverIndex = 0;
        ignoreInputUntil = Time.unscaledTime + 0.25f;
        if (canvas != null)
        {
            Destroy(canvas.gameObject);
            canvas = null;
            group = null;
        }
        Build();
        RefreshTexts();
        SetVisible(true);
        if (!supply)
            TryShowLevel4BuyHint();
        LocalizationManager.OnLanguageChanged -= RefreshTexts;
        LocalizationManager.OnLanguageChanged += RefreshTexts;
        if (group != null)
        {
            DOTween.Kill(group);
            group.alpha = 0f;
            group.DOFade(1f, 0.28f).SetUpdate(true);
        }
    }

    void RefreshTexts()
    {
        Font big = LocalizationManager.GetCurrentOsFont(36);
        Font mid = LocalizationManager.GetCurrentOsFont(22);
        if (titleText != null)
        {
            if (big != null) titleText.font = big;
            titleText.text = supplyMode
                ? Loc("HouseSupply_Title", "技能补给")
                : Loc("SkillPick_Title", "选择技能");
        }
        if (leftLabel != null)
        {
            if (mid != null) leftLabel.font = mid;
            leftLabel.text = Loc("SkillPick_Left", "技能图鉴");
        }
        if (rightLabel != null)
        {
            if (mid != null) rightLabel.font = mid;
            rightLabel.text = Loc("SkillPick_Right", "本关技能");
        }
        if (confirmLabel != null)
        {
            if (mid != null) confirmLabel.font = mid;
            confirmLabel.text = supplyMode
                ? Loc("HouseSupply_Confirm", "确认补给")
                : Loc("SkillPick_Confirm", "确定出发");
        }
        if (backLabel != null)
        {
            if (mid != null) backLabel.font = mid;
            backLabel.text = Loc("Button_Back", "返回");
        }
        RefreshPayDlgTexts();
        RefreshEmptyDlgTexts();
        RefreshBuyHintDlgTexts();
        RefreshLeft();
        RefreshRight();
        RefreshPreview();
    }

    void RefreshLeft()
    {
        Font nameFont = LocalizationManager.GetCurrentOsFont(18);
        int ownedCount = 0;
        for (int i = 0; i < SkillCatalog.Count; i++)
        {
            bool owned = SkillCatalog.IsOwned(i);
            if (owned) ownedCount++;
            var c = leftCells[i];
            if (c.bg == null) continue;
            bool hover = i == hoverIndex;
            bool locked = !SkillCatalog.IsCatalogUnlocked(i);
            bool isNew = SkillCatalog.IsNewUnlock(i);
            if (owned && isNew)
            {
                c.bg.color = hover ? NewHoverFill : NewFill;
                if (c.line != null)
                {
                    c.line.effectColor = hover ? HoverLine : OwnedLine;
                    c.line.effectDistance = new Vector2(1.2f, -1.2f);
                }
            }
            else if (owned)
            {
                c.bg.color = hover ? HoverFill : OwnedFill;
                if (c.line != null)
                {
                    c.line.effectColor = hover ? HoverLine : OwnedLine;
                    c.line.effectDistance = new Vector2(1.2f, -1.2f);
                }
            }
            else
            {
                c.bg.color = hover && !locked
                    ? HoverFill
                    : LockedFill;
                if (c.line != null)
                {
                    c.line.effectColor = hover && !locked ? HoverLine : LockedLine;
                    c.line.effectDistance = new Vector2(1.2f, -1.2f);
                }
            }
            if (c.badge != null)
            {
                if (isNew)
                {
                    c.badge.sprite = SkillCatalog.GetNewBadgeSprite();
                    c.badge.color = Color.white;
                    c.badge.rectTransform.sizeDelta = new Vector2(54f, 22f);
                }
                else
                {
                    c.badge.sprite = owned ? GetShieldSprite() : GetForbidSprite();
                    c.badge.color = Color.white;
                    c.badge.rectTransform.sizeDelta = new Vector2(22f, 22f);
                }
                c.badge.gameObject.SetActive(c.badge.sprite != null);
            }
            if (c.name != null)
            {
                if (nameFont != null) c.name.font = nameFont;
                c.name.text = SkillCatalog.GetName(i);
                c.name.color = owned ? Hot : Locked;
            }
            BindCost(c.costIcon, c.costLabel, owned ? SkillCatalog.GetUseCost(i) : 0);
        }
        if (ownedHint != null)
        {
            Font f = LocalizationManager.GetCurrentOsFont(14);
            if (f != null) ownedHint.font = f;
            ownedHint.text = string.Format(Loc("SkillPick_OwnedHint", "已获得 {0} / {1}"), ownedCount, SkillCatalog.Count);
            ownedHint.color = Muted;
        }
    }

    void RefreshRight()
    {
        Font nameFont = LocalizationManager.GetCurrentOsFont(16);
        Font delFont = LocalizationManager.GetCurrentOsFont(14);
        if (countText != null)
        {
            UiNumberFont.Apply(countText);
            countText.text = SkillLoadout.Count + " / " + SkillLoadout.MaxPicks;
            countText.color = Hot;
        }

        for (int i = 0; i < SkillLoadout.MaxPicks; i++)
        {
            var s = rightSlots[i];
            if (s.bg == null) continue;
            bool filled = i < SkillLoadout.Count;
            s.bg.color = filled ? SlotFill : SlotEmptyFill;
            if (s.line != null)
                s.line.effectColor = filled ? SlotLine : SlotEmptyLine;
            if (s.name != null)
            {
                if (nameFont != null) s.name.font = nameFont;
                if (filled)
                {
                    s.name.text = SkillCatalog.GetName(SkillLoadout.Picks[i]);
                    s.name.color = Hot;
                }
                else
                {
                    s.name.text = Loc("SkillPick_Empty", "空槽");
                    s.name.color = Muted;
                }
            }
            BindCost(s.costIcon, s.costLabel, filled ? SkillCatalog.GetUseCost(SkillLoadout.Picks[i]) : 0);
            bool canDelete = filled && !SkillLoadout.IsSupplySlotLocked(i);
            if (s.deleteBtn != null)
                s.deleteBtn.gameObject.SetActive(canDelete);
            if (s.deleteLabel != null)
            {
                if (delFont != null) s.deleteLabel.font = delFont;
                s.deleteLabel.text = Loc("SkillPick_Remove", "删除");
            }
        }
    }

    void RefreshPreview()
    {
        if (previewText == null) return;
        Font f = LocalizationManager.GetCurrentOsFont(16);
        if (f != null) previewText.font = f;
        previewText.supportRichText = true;
        int i = hoverIndex;
        if (i < 0 || i >= SkillCatalog.Count)
        {
            previewText.text = Loc("SkillPick_PreviewIdle", "把鼠标移到技能上查看说明。点已获得的技能加入本关。");
            previewText.color = Muted;
            return;
        }
        bool owned = SkillCatalog.IsOwned(i);
        bool isNew = SkillCatalog.IsNewUnlock(i);
        string hint = !owned
            ? Loc("SkillPick_PreviewLocked", "未获得，无法携带")
            : isNew
                ? Loc("SkillPick_PreviewNew", "本关新解锁，点击加入本关")
                : Loc("SkillPick_PreviewOwned", "点击加入本关");
        previewText.text = "<color=#EAF6FF><b>" + SkillCatalog.GetName(i) + "</b></color>  ·  "
            + SkillCatalog.GetDesc(i) + "　　" + hint;
        previewText.color = Muted;
    }

    void SetHover(int index)
    {
        hoverIndex = index;
        RefreshLeft();
        RefreshPreview();
    }

    void TryAdd(int skillIndex)
    {
        SetHover(skillIndex);
        if (!SkillCatalog.IsOwned(skillIndex))
        {
            Ping(Loc("SkillPick_ToastLocked", "未获得，无法加入"));
            return;
        }
        if (SkillLoadout.IsFull)
        {
            UiButtonClickSfx.SuppressClick();
            if (supplyMode)
            {
                HouseSupplyUi.ShowSlotsFull();
                return;
            }
            Ping(string.Format(Loc("SkillPick_ToastFull", "本关必须选择 {0} 个技能，不能多选"), SkillLoadout.MaxPicks), denied: true);
            return;
        }
        if (!SkillLoadout.TryAdd(skillIndex)) return;
        UiButtonClickSfx.PlayClick();
        RefreshRight();
    }

    void TryRemove(int slot)
    {
        if (SkillLoadout.IsSupplySlotLocked(slot))
        {
            Ping(Loc("HouseSupply_SlotLocked", "已有技能不能删除"));
            return;
        }
        if (!SkillLoadout.RemoveAt(slot)) return;
        UiButtonClickSfx.PlayClick();
        RefreshRight();
    }

    void Ping(string msg, bool denied = false)
    {
        UiButtonClickSfx.SuppressClick();
        if (toastText == null || toastGroup == null) return;
        toastText.text = msg;
        if (toastTween != null) toastTween.Kill();
        toastGroup.gameObject.SetActive(true);
        toastGroup.blocksRaycasts = true;
        toastGroup.alpha = 0f;
        if (denied)
            SkillSupplySfx.PlayDenied();
        else
        {
            try { MainManager.PlayDonotMp3(); } catch { /* donot.mp3 未就绪时仍出弹窗 */ }
        }
        toastTween = DOTween.Sequence().SetUpdate(true)
            .Append(toastGroup.DOFade(1f, 0.08f))
            .AppendInterval(1f)
            .Append(toastGroup.DOFade(0f, 0.1f))
            .OnComplete(() =>
            {
                toastGroup.blocksRaycasts = false;
                toastGroup.gameObject.SetActive(false);
            });
    }

    void Confirm()
    {
        UiButtonClickSfx.PlayClick();
        if (supplyMode)
        {
            if (SkillLoadout.GetSupplyAddedCost() <= 0)
            {
                EnterAfterPay();
                return;
            }
            ShowPayDlg();
            return;
        }
        if (SkillLoadout.MaxPicks > 0 && SkillLoadout.Count == 0)
        {
            ShowEmptyDlg();
            return;
        }
        ShowPayDlg();
    }

    void ShowPayDlg()
    {
        if (payDlg == null) return;
        RefreshPayDlgTexts();
        payDlg.SetActive(true);
    }

    void HidePayDlg()
    {
        if (payDlg != null)
            payDlg.SetActive(false);
    }

    void ShowEmptyDlg()
    {
        if (emptyDlg == null) return;
        RefreshEmptyDlgTexts();
        emptyDlg.SetActive(true);
    }

    void HideEmptyDlg()
    {
        if (emptyDlg != null)
            emptyDlg.SetActive(false);
    }

    void TryShowLevel4BuyHint()
    {
        if (EndlessMode.Active || StatusContant.levelIndex != 4)
            return;
        ShowBuyHintDlg();
    }

    void ShowBuyHintDlg()
    {
        if (buyHintDlg == null) return;
        RefreshBuyHintDlgTexts();
        buyHintDlg.SetActive(true);
    }

    void HideBuyHintDlg()
    {
        if (buyHintDlg != null)
            buyHintDlg.SetActive(false);
    }

    void ContinueWithoutSkills()
    {
        HideEmptyDlg();
        EnterAfterPay();
    }

    void EnterAfterPay()
    {
        int cost = PayCost();
        if (!GoldWallet.TrySpend(cost))
        {
            Ping(Loc("SkillPick_ToastNoGold", "金币不足"));
            return;
        }
        if (supplyMode)
        {
            SkillLoadout.CommitSupplyEdit();
            if (cost > 0)
            {
                UiButtonClickSfx.SuppressClick();
                SkillSupplySfx.PlayUpgrade();
            }
            else
                UiButtonClickSfx.PlayClick();
        }
        else
            UiButtonClickSfx.PlayClick();
        HidePayDlg();
        var cb = onConfirm;
        onConfirm = null;
        onCancel = null;
        bool bought = supplyMode && cost > 0;
        supplyMode = false;
        SetVisible(false);
        cb?.Invoke();
        if (bought)
            HouseSupplyUi.ShowBuySuccess();
    }

    int PayCost()
    {
        return supplyMode ? SkillLoadout.GetSupplyAddedCost() : SkillLoadout.GetSelectedCost();
    }

    void RefreshPayDlgTexts()
    {
        Font titleFont = LocalizationManager.GetCurrentOsFont(28);
        Font bodyFont = LocalizationManager.GetCurrentOsFont(20);
        Font btnFont = LocalizationManager.GetCurrentOsFont(18);
        int total = GoldWallet.Get();
        int cost = PayCost();
        if (payTitle != null)
        {
            if (titleFont != null) payTitle.font = titleFont;
            payTitle.text = supplyMode
                ? Loc("HouseSupply_PayTitle", "确认补给")
                : Loc("SkillPick_PayTitle", "确认出发");
        }
        if (payTotalCaption != null)
        {
            if (bodyFont != null) payTotalCaption.font = bodyFont;
            payTotalCaption.text = Loc("SkillPick_TotalGold", "总金币");
        }
        if (payTotalValue != null)
        {
            UiNumberFont.Apply(payTotalValue);
            payTotalValue.text = total.ToString();
        }
        if (payDeductCaption != null)
        {
            if (bodyFont != null) payDeductCaption.font = bodyFont;
            payDeductCaption.text = Loc("SkillPick_DeductGold", "当前扣除金币");
        }
        if (payDeductValue != null)
        {
            UiNumberFont.Apply(payDeductValue);
            payDeductValue.text = "-" + cost;
            payDeductValue.color = cost > total ? new Color(1f, 0.42f, 0.42f, 1f) : Hot;
        }
        if (payEnterLabel != null)
        {
            if (btnFont != null) payEnterLabel.font = btnFont;
            payEnterLabel.text = supplyMode
                ? Loc("HouseSupply_Confirm", "确认补给")
                : Loc("SkillPick_Enter", "确认进入");
        }
        if (payCancelLabel != null)
        {
            if (btnFont != null) payCancelLabel.font = btnFont;
            payCancelLabel.text = Loc("SkillPick_DlgCancel", "取消");
        }
        Sprite coin = GoldWallet.GetCoinSprite();
        if (payTotalIcon != null)
        {
            payTotalIcon.sprite = coin;
            payTotalIcon.enabled = coin != null;
        }
        if (payDeductIcon != null)
        {
            payDeductIcon.sprite = coin;
            payDeductIcon.enabled = coin != null;
        }
        RebuildPayRow(payTotalCaption);
        RebuildPayRow(payDeductCaption);
    }

    void RefreshEmptyDlgTexts()
    {
        Font titleFont = LocalizationManager.GetCurrentOsFont(28);
        Font bodyFont = LocalizationManager.GetCurrentOsFont(20);
        Font btnFont = LocalizationManager.GetCurrentOsFont(18);
        if (emptyTitle != null)
        {
            if (titleFont != null) emptyTitle.font = titleFont;
            emptyTitle.text = Loc("SkillPick_EmptyTitle", "未选择技能");
        }
        if (emptyBody != null)
        {
            if (bodyFont != null) emptyBody.font = bodyFont;
            emptyBody.text = Loc("SkillPick_EmptyConfirm", "未选择任何技能，是否继续？");
        }
        if (emptyContinueLabel != null)
        {
            if (btnFont != null) emptyContinueLabel.font = btnFont;
            emptyContinueLabel.text = Loc("SkillPick_EmptyContinue", "继续");
        }
        if (emptyCancelLabel != null)
        {
            if (btnFont != null) emptyCancelLabel.font = btnFont;
            emptyCancelLabel.text = Loc("SkillPick_DlgCancel", "取消");
        }
    }

    void RefreshBuyHintDlgTexts()
    {
        Font bodyFont = LocalizationManager.GetCurrentOsFont(22);
        Font btnFont = LocalizationManager.GetCurrentOsFont(18);
        if (buyHintBody != null)
        {
            if (bodyFont != null) buyHintBody.font = bodyFont;
            buyHintBody.text = Loc("SkillPick_BuyHint", "每局结算后的金币可用于购买技能");
        }
        if (buyHintContinueLabel != null)
        {
            if (btnFont != null) buyHintContinueLabel.font = btnFont;
            buyHintContinueLabel.text = Loc("Button_Continue", "继续");
        }
    }

    static void RebuildPayRow(Text t)
    {
        if (t == null || t.transform.parent == null) return;
        var row = t.transform.parent as RectTransform;
        if (row != null)
            LayoutRebuilder.ForceRebuildLayoutImmediate(row);
    }

    void Cancel()
    {
        if (supplyMode)
            SkillLoadout.CancelSupplyEdit();
        else
            SkillLoadout.ResetPrompt();
        var cb = onCancel;
        onConfirm = null;
        onCancel = null;
        supplyMode = false;
        SetVisible(false);
        cb?.Invoke();
    }

    void Build()
    {
        var root = new GameObject("SkillPickCanvas", typeof(RectTransform));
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

        Stretch(Img(root.transform, "HtmlSolidBackdrop", Color.black).rectTransform);
        var worldGo = new GameObject("HtmlWorldLayer", typeof(RectTransform), typeof(CanvasRenderer), typeof(RawImage));
        worldGo.transform.SetParent(root.transform, false);
        Stretch(worldGo.GetComponent<RectTransform>());
        var worldRaw = worldGo.GetComponent<RawImage>();
        worldRaw.raycastTarget = false;
        worldRaw.color = new Color(1f, 1f, 1f, 0.55f);
        worldRaw.texture = HtmlStyleHomeMenu.BuildHtmlWorldTexture(640, 360);
        Stretch(Img(root.transform, "Dim", new Color(0.008f, 0.016f, 0.039f, 0.42f)).rectTransform);

        var board = new GameObject("Board", typeof(RectTransform));
        board.transform.SetParent(root.transform, false);
        float boardW = LeftW + ColGap + RightW;
        const float BtnW = 168f;
        const float BtnH = 48f;
        const float BtnGap = 12f;
        const float FootGap = 20f;
        float boardH = BoardH + FootGap + BtnH;
        float boardY = -(TitleH + TitleToBoard) * 0.5f;
        var boardRt = board.GetComponent<RectTransform>();
        boardRt.anchorMin = boardRt.anchorMax = new Vector2(0.5f, 0.5f);
        boardRt.pivot = new Vector2(0.5f, 0.5f);
        boardRt.sizeDelta = new Vector2(boardW, boardH);
        boardRt.anchoredPosition = new Vector2(0f, boardY);

        titleText = UiText(root.transform, "Title", 42, Ink, TextAnchor.MiddleCenter);
        var titleRt = titleText.rectTransform;
        titleRt.anchorMin = new Vector2(0f, 0.5f);
        titleRt.anchorMax = new Vector2(1f, 0.5f);
        titleRt.pivot = new Vector2(0.5f, 0.5f);
        titleRt.sizeDelta = new Vector2(0f, TitleH);
        titleRt.anchoredPosition = new Vector2(0f, boardY + boardH * 0.5f + TitleToBoard + TitleH * 0.5f);

        var left = MakePanel(board.transform, "LeftPanel", 0f, 1f, 0f, 1f, 0f, 0f, LeftW, BoardH);
        leftLabel = UiText(left, "H", 18, Boom, TextAnchor.MiddleLeft);
        Place(leftLabel.rectTransform, 0f, 1f, 0f, 1f, 18f, -12f, 360f, 28f);
        ownedHint = UiText(left, "Owned", 14, Muted, TextAnchor.MiddleRight);
        Place(ownedHint.rectTransform, 1f, 1f, 1f, 1f, -18f, -12f, 280f, 28f);

        var grid = new GameObject("Grid", typeof(RectTransform), typeof(GridLayoutGroup));
        grid.transform.SetParent(left, false);
        Place(grid.GetComponent<RectTransform>(), 0.5f, 1f, 0.5f, 1f, 0f, GridTop, 1012f, GridH);
        var glg = grid.GetComponent<GridLayoutGroup>();
        glg.cellSize = new Vector2(CellW, CellH);
        glg.spacing = new Vector2(10f, 10f);
        glg.constraint = GridLayoutGroup.Constraint.FixedColumnCount;
        glg.constraintCount = Cols;
        glg.childAlignment = TextAnchor.UpperLeft;
        glg.padding = new RectOffset(4, 4, 4, 4);
        for (int i = 0; i < SkillCatalog.Count; i++)
            leftCells[i] = MakeLeftCell(grid.transform, i);

        previewText = UiText(left, "Preview", 16, Muted, TextAnchor.MiddleLeft);
        Place(previewText.rectTransform, 0f, 0f, 0f, 0f, 18f, 14f, 1012f, PreviewH);
        previewText.horizontalOverflow = HorizontalWrapMode.Wrap;
        previewText.supportRichText = true;

        var right = MakePanel(board.transform, "RightPanel", 0f, 1f, 0f, 1f, LeftW + ColGap, 0f, RightW, BoardH);
        rightLabel = UiText(right, "H", 18, Hot, TextAnchor.MiddleLeft);
        Place(rightLabel.rectTransform, 0f, 1f, 0f, 1f, 12f, -12f, 130f, 28f);
        countText = UiText(right, "Count", 14, Hot, TextAnchor.MiddleRight);
        Place(countText.rectTransform, 1f, 1f, 1f, 1f, -12f, -12f, 70f, 28f);
        for (int i = 0; i < SkillLoadout.MaxPicks; i++)
            rightSlots[i] = MakeRightSlot(right, i);

        backLabel = MakeGhost(board.transform, "Back", Boom, 1f, 0f, 1f, 0f, -(BtnW + BtnGap), 0f, BtnW, BtnH, Cancel);
        confirmLabel = MakeHot(board.transform, "Go", 1f, 0f, 1f, 0f, 0f, 0f, BtnW, BtnH, Confirm);

        BuildPayDlg(root.transform);

        var toast = new GameObject("Toast", typeof(RectTransform), typeof(CanvasRenderer), typeof(Image), typeof(CanvasGroup));
        toast.transform.SetParent(root.transform, false);
        Stretch(toast.GetComponent<RectTransform>());
        var toastDim = toast.GetComponent<Image>();
        toastDim.color = new Color(0.008f, 0.016f, 0.039f, 0.72f);
        toastDim.raycastTarget = true;
        toastGroup = toast.GetComponent<CanvasGroup>();
        toastGroup.alpha = 0f;
        toastGroup.blocksRaycasts = false;
        toastGroup.interactable = false;
        toast.SetActive(false);

        var card = new GameObject("Card", typeof(RectTransform), typeof(CanvasRenderer), typeof(Image));
        card.transform.SetParent(toast.transform, false);
        Place(card.GetComponent<RectTransform>(), 0.5f, 0.5f, 0.5f, 0.5f, 0f, 0f, 560f, 120f);
        var cardImg = card.GetComponent<Image>();
        cardImg.color = new Color(0.016f, 0.039f, 0.071f, 0.96f);
        cardImg.raycastTarget = false;
        var cardOl = card.AddComponent<Outline>();
        cardOl.effectColor = new Color(Boom.r, Boom.g, Boom.b, 0.55f);
        cardOl.effectDistance = new Vector2(1.4f, -1.4f);
        toastText = UiText(card.transform, "T", 22, Ink, TextAnchor.MiddleCenter);
        Stretch(toastText.rectTransform);
        toastText.horizontalOverflow = HorizontalWrapMode.Wrap;
    }

    void BuildPayDlg(Transform parent)
    {
        payDlg = new GameObject("PayDlg", typeof(RectTransform), typeof(CanvasRenderer), typeof(Image));
        payDlg.transform.SetParent(parent, false);
        Stretch(payDlg.GetComponent<RectTransform>());
        var dim = payDlg.GetComponent<Image>();
        dim.color = new Color(0.008f, 0.016f, 0.039f, 0.78f);
        dim.raycastTarget = true;

        var card = new GameObject("Card", typeof(RectTransform), typeof(CanvasRenderer), typeof(Image));
        card.transform.SetParent(payDlg.transform, false);
        Place(card.GetComponent<RectTransform>(), 0.5f, 0.5f, 0.5f, 0.5f, 0f, 0f, 640f, 320f);
        var cardImg = card.GetComponent<Image>();
        cardImg.color = new Color(0.016f, 0.039f, 0.071f, 0.98f);
        cardImg.raycastTarget = true;
        var cardOl = card.AddComponent<Outline>();
        cardOl.effectColor = new Color(Boom.r, Boom.g, Boom.b, 0.55f);
        cardOl.effectDistance = new Vector2(1.6f, -1.6f);

        payTitle = UiText(card.transform, "Title", 28, Ink, TextAnchor.MiddleCenter);
        payTitle.fontStyle = FontStyle.Bold;
        Place(payTitle.rectTransform, 0.5f, 1f, 0.5f, 1f, 0f, -22f, 560f, 40f);

        MakePayRow(card.transform, -102f, out payTotalIcon, out payTotalCaption, out payTotalValue);
        MakePayRow(card.transform, -148f, out payDeductIcon, out payDeductCaption, out payDeductValue);

        const float BtnW = 188f;
        const float BtnH = 48f;
        payCancelLabel = MakeGhost(card.transform, "Cancel", Boom, 0.5f, 0f, 0.5f, 0f, -(BtnW * 0.5f + 10f), 28f, BtnW, BtnH, HidePayDlg);
        payEnterLabel = MakeHot(card.transform, "Enter", 0.5f, 0f, 0.5f, 0f, BtnW * 0.5f + 10f, 28f, BtnW, BtnH, EnterAfterPay);
        payDlg.SetActive(false);

        BuildEmptyDlg(parent);
    }

    void BuildEmptyDlg(Transform parent)
    {
        emptyDlg = new GameObject("EmptyDlg", typeof(RectTransform), typeof(CanvasRenderer), typeof(Image));
        emptyDlg.transform.SetParent(parent, false);
        Stretch(emptyDlg.GetComponent<RectTransform>());
        var dim = emptyDlg.GetComponent<Image>();
        dim.color = new Color(0.008f, 0.016f, 0.039f, 0.78f);
        dim.raycastTarget = true;

        var card = new GameObject("Card", typeof(RectTransform), typeof(CanvasRenderer), typeof(Image));
        card.transform.SetParent(emptyDlg.transform, false);
        Place(card.GetComponent<RectTransform>(), 0.5f, 0.5f, 0.5f, 0.5f, 0f, 0f, 560f, 260f);
        var cardImg = card.GetComponent<Image>();
        cardImg.color = new Color(0.016f, 0.039f, 0.071f, 0.98f);
        cardImg.raycastTarget = true;
        var cardOl = card.AddComponent<Outline>();
        cardOl.effectColor = new Color(Boom.r, Boom.g, Boom.b, 0.55f);
        cardOl.effectDistance = new Vector2(1.6f, -1.6f);

        emptyTitle = UiText(card.transform, "Title", 26, Ink, TextAnchor.MiddleCenter);
        emptyTitle.fontStyle = FontStyle.Bold;
        Place(emptyTitle.rectTransform, 0.5f, 1f, 0.5f, 1f, 0f, -28f, 500f, 36f);

        emptyBody = UiText(card.transform, "Body", 20, Muted, TextAnchor.MiddleCenter);
        emptyBody.horizontalOverflow = HorizontalWrapMode.Wrap;
        emptyBody.verticalOverflow = VerticalWrapMode.Overflow;
        Place(emptyBody.rectTransform, 0.5f, 0.5f, 0.5f, 0.5f, 0f, 12f, 480f, 72f);

        const float BtnW = 188f;
        const float BtnH = 48f;
        emptyCancelLabel = MakeGhost(card.transform, "Cancel", Boom, 0.5f, 0f, 0.5f, 0f, -(BtnW * 0.5f + 10f), 28f, BtnW, BtnH, HideEmptyDlg);
        emptyContinueLabel = MakeHot(card.transform, "Continue", 0.5f, 0f, 0.5f, 0f, BtnW * 0.5f + 10f, 28f, BtnW, BtnH, ContinueWithoutSkills);
        emptyDlg.SetActive(false);

        BuildBuyHintDlg(parent);
    }

    void BuildBuyHintDlg(Transform parent)
    {
        buyHintDlg = new GameObject("BuyHintDlg", typeof(RectTransform), typeof(CanvasRenderer), typeof(Image));
        buyHintDlg.transform.SetParent(parent, false);
        Stretch(buyHintDlg.GetComponent<RectTransform>());
        var dim = buyHintDlg.GetComponent<Image>();
        dim.color = new Color(0.008f, 0.016f, 0.039f, 0.78f);
        dim.raycastTarget = true;

        var card = new GameObject("Card", typeof(RectTransform), typeof(CanvasRenderer), typeof(Image));
        card.transform.SetParent(buyHintDlg.transform, false);
        Place(card.GetComponent<RectTransform>(), 0.5f, 0.5f, 0.5f, 0.5f, 0f, 0f, 640f, 240f);
        var cardImg = card.GetComponent<Image>();
        cardImg.color = new Color(0.016f, 0.039f, 0.071f, 0.98f);
        cardImg.raycastTarget = true;
        var cardOl = card.AddComponent<Outline>();
        cardOl.effectColor = new Color(Boom.r, Boom.g, Boom.b, 0.55f);
        cardOl.effectDistance = new Vector2(1.6f, -1.6f);

        buyHintBody = UiText(card.transform, "Body", 22, Ink, TextAnchor.MiddleCenter);
        buyHintBody.fontStyle = FontStyle.Bold;
        buyHintBody.horizontalOverflow = HorizontalWrapMode.Wrap;
        buyHintBody.verticalOverflow = VerticalWrapMode.Overflow;
        Place(buyHintBody.rectTransform, 0.5f, 0.5f, 0.5f, 0.5f, 0f, 22f, 560f, 80f);

        buyHintContinueLabel = MakeHot(card.transform, "Continue", 0.5f, 0f, 0.5f, 0f, 0f, 28f, 188f, 48f, HideBuyHintDlg);
        buyHintDlg.SetActive(false);
    }

    void MakePayRow(Transform parent, float y, out Image icon, out Text caption, out Text value)
    {
        var row = new GameObject("PayRow", typeof(RectTransform), typeof(HorizontalLayoutGroup), typeof(ContentSizeFitter));
        row.transform.SetParent(parent, false);
        var rt = row.GetComponent<RectTransform>();
        rt.anchorMin = rt.anchorMax = new Vector2(0.5f, 1f);
        rt.pivot = new Vector2(0.5f, 0.5f);
        rt.anchoredPosition = new Vector2(0f, y);
        rt.sizeDelta = new Vector2(0f, 36f);

        var h = row.GetComponent<HorizontalLayoutGroup>();
        h.childAlignment = TextAnchor.MiddleCenter;
        h.spacing = 10f;
        h.childForceExpandWidth = false;
        h.childForceExpandHeight = false;
        h.childControlWidth = true;
        h.childControlHeight = true;
        h.padding = new RectOffset(0, 0, 0, 0);

        var fitter = row.GetComponent<ContentSizeFitter>();
        fitter.horizontalFit = ContentSizeFitter.FitMode.PreferredSize;
        fitter.verticalFit = ContentSizeFitter.FitMode.Unconstrained;

        caption = UiText(row.transform, "Cap", 20, Muted, TextAnchor.MiddleLeft);
        caption.horizontalOverflow = HorizontalWrapMode.Overflow;
        var capLe = caption.gameObject.AddComponent<LayoutElement>();
        capLe.flexibleWidth = 0f;
        capLe.minHeight = 26f;
        capLe.preferredHeight = 26f;

        value = UiText(row.transform, "Val", 22, Hot, TextAnchor.MiddleLeft);
        value.fontStyle = FontStyle.Bold;
        value.horizontalOverflow = HorizontalWrapMode.Overflow;
        var valLe = value.gameObject.AddComponent<LayoutElement>();
        valLe.flexibleWidth = 0f;
        valLe.minHeight = 26f;
        valLe.preferredHeight = 26f;

        icon = MakeCoinAfterNumber(row.transform, 26f, 2f);
    }

    static Image MakeCoinAfterNumber(Transform parent, float size, float yOffset)
    {
        var hold = new GameObject("IconHold", typeof(RectTransform), typeof(LayoutElement));
        hold.transform.SetParent(parent, false);
        var le = hold.GetComponent<LayoutElement>();
        le.minWidth = le.preferredWidth = size;
        le.minHeight = le.preferredHeight = size;
        le.flexibleWidth = 0f;
        le.flexibleHeight = 0f;
        var icon = Img(hold.transform, "Icon", Color.white);
        icon.preserveAspect = true;
        icon.sprite = GoldWallet.GetCoinSprite();
        var irt = icon.rectTransform;
        irt.anchorMin = irt.anchorMax = irt.pivot = new Vector2(0.5f, 0.5f);
        irt.sizeDelta = new Vector2(size, size);
        irt.anchoredPosition = new Vector2(0f, yOffset);
        return icon;
    }

    void MakeCostBits(Transform parent, float ax, float ay, float x, float y, out Image icon, out Text label)
    {
        var row = new GameObject("CostRow", typeof(RectTransform), typeof(HorizontalLayoutGroup), typeof(ContentSizeFitter));
        row.transform.SetParent(parent, false);
        Place(row.GetComponent<RectTransform>(), ax, ay, 0f, 0f, x, y, 0f, 20f);
        var h = row.GetComponent<HorizontalLayoutGroup>();
        h.childAlignment = TextAnchor.MiddleCenter;
        h.spacing = 4f;
        h.childForceExpandWidth = false;
        h.childForceExpandHeight = false;
        h.childControlWidth = true;
        h.childControlHeight = true;
        var fitter = row.GetComponent<ContentSizeFitter>();
        fitter.horizontalFit = ContentSizeFitter.FitMode.PreferredSize;
        fitter.verticalFit = ContentSizeFitter.FitMode.Unconstrained;

        label = UiText(row.transform, "Cost", 16, Hot, TextAnchor.MiddleLeft);
        label.fontStyle = FontStyle.Bold;
        var labLe = label.gameObject.AddComponent<LayoutElement>();
        labLe.flexibleWidth = 0f;
        labLe.minHeight = 18f;
        labLe.preferredHeight = 18f;
        icon = MakeCoinAfterNumber(row.transform, 18f, 2f);
    }

    void BindCost(Image icon, Text label, int cost)
    {
        bool show = cost > 0;
        if (icon != null)
        {
            GameObject hold = icon.transform.parent != null ? icon.transform.parent.gameObject : icon.gameObject;
            hold.SetActive(show);
            if (show)
            {
                icon.sprite = GoldWallet.GetCoinSprite();
                icon.enabled = icon.sprite != null;
            }
        }
        if (label != null)
        {
            label.gameObject.SetActive(show);
            if (show)
            {
                UiNumberFont.Apply(label);
                label.text = "-" + cost;
                label.color = Hot;
            }
        }
    }

    Transform MakePanel(Transform parent, string name, float ax, float ay, float px, float py, float x, float y, float w, float h)
    {
        var go = new GameObject(name, typeof(RectTransform), typeof(CanvasRenderer), typeof(Image));
        go.transform.SetParent(parent, false);
        Place(go.GetComponent<RectTransform>(), ax, ay, px, py, x, y, w, h);
        var img = go.GetComponent<Image>();
        img.color = PanelFill;
        img.raycastTarget = false;
        var ol = go.AddComponent<Outline>();
        ol.effectColor = PanelLine;
        ol.effectDistance = new Vector2(1.4f, -1.4f);
        return go.transform;
    }

    CellUi MakeLeftCell(Transform parent, int index)
    {
        var go = new GameObject("Skill" + index, typeof(RectTransform), typeof(CanvasRenderer), typeof(Image), typeof(Button));
        go.transform.SetParent(parent, false);
        var bg = go.GetComponent<Image>();
        bg.color = OwnedFill;
        var line = go.AddComponent<Outline>();
        line.effectColor = OwnedLine;
        line.effectDistance = new Vector2(1.2f, -1.2f);
        var btn = go.GetComponent<Button>();
        btn.targetGraphic = bg;
        btn.transition = Selectable.Transition.None;
        int captured = index;
        btn.onClick.AddListener(() => TryAdd(captured));
        var et = go.AddComponent<EventTrigger>();
        var enter = new EventTrigger.Entry { eventID = EventTriggerType.PointerEnter };
        enter.callback.AddListener(_ => SetHover(captured));
        et.triggers.Add(enter);

        var badge = Img(go.transform, "Badge", Color.white);
        badge.preserveAspect = true;
        Place(badge.rectTransform, 1f, 1f, 1f, 1f, -8f, -8f, 22f, 22f);
        var name = UiText(go.transform, "Name", 16, Hot, TextAnchor.UpperLeft);
        Place(name.rectTransform, 0f, 1f, 0f, 1f, 10f, -10f, 150f, 80f);
        name.horizontalOverflow = HorizontalWrapMode.Wrap;
        name.verticalOverflow = VerticalWrapMode.Overflow;
        name.fontStyle = FontStyle.Bold;
        MakeCostBits(go.transform, 0f, 0f, 10f, 10f, out Image costIcon, out Text costLabel);
        return new CellUi
        {
            bg = bg,
            line = line,
            badge = badge,
            name = name,
            costIcon = costIcon,
            costLabel = costLabel,
            btn = btn
        };
    }

    SlotUi MakeRightSlot(Transform parent, int slot)
    {
        float slotH = (GridH - SlotGap * (SlotVisualRows - 1)) / SlotVisualRows;
        var go = new GameObject("Slot" + slot, typeof(RectTransform), typeof(CanvasRenderer), typeof(Image));
        go.transform.SetParent(parent, false);
        Place(go.GetComponent<RectTransform>(), 0.5f, 1f, 0.5f, 1f, 0f, GridTop - slot * (slotH + SlotGap), CellW, slotH);
        var bg = go.GetComponent<Image>();
        bg.color = SlotEmptyFill;
        bg.raycastTarget = false;
        var line = go.AddComponent<Outline>();
        line.effectColor = SlotEmptyLine;
        line.effectDistance = new Vector2(1.2f, -1.2f);

        var name = UiText(go.transform, "Name", 15, Muted, TextAnchor.UpperLeft);
        Place(name.rectTransform, 0f, 1f, 0f, 1f, 8f, -10f, CellW - 16f, slotH - 72f);
        name.fontStyle = FontStyle.Bold;
        name.horizontalOverflow = HorizontalWrapMode.Wrap;
        name.verticalOverflow = VerticalWrapMode.Overflow;
        MakeCostBits(go.transform, 0f, 0f, 8f, 34f, out Image costIcon, out Text costLabel);

        var delGo = new GameObject("Delete", typeof(RectTransform), typeof(CanvasRenderer), typeof(Image), typeof(Button));
        delGo.transform.SetParent(go.transform, false);
        Place(delGo.GetComponent<RectTransform>(), 0.5f, 0f, 0.5f, 0f, 0f, 8f, CellW - 24f, 22f);
        var delImg = delGo.GetComponent<Image>();
        delImg.color = new Color(Hot.r, Hot.g, Hot.b, 0.16f);
        var delOl = delGo.AddComponent<Outline>();
        delOl.effectColor = new Color(Hot.r, Hot.g, Hot.b, 0.7f);
        delOl.effectDistance = new Vector2(1.2f, -1.2f);
        var delBtn = delGo.GetComponent<Button>();
        delBtn.targetGraphic = delImg;
        delBtn.transition = Selectable.Transition.None;
        int captured = slot;
        delBtn.onClick.AddListener(() => TryRemove(captured));
        var delLabel = UiText(delGo.transform, "L", 14, Hot, TextAnchor.MiddleCenter);
        Stretch(delLabel.rectTransform);
        return new SlotUi
        {
            bg = bg,
            line = line,
            name = name,
            costIcon = costIcon,
            costLabel = costLabel,
            deleteBtn = delBtn,
            deleteLabel = delLabel
        };
    }

    Text MakeGhost(Transform parent, string name, Color labelColor, float ax, float ay, float px, float py, float x, float y, float w, float h, UnityEngine.Events.UnityAction onClick)
    {
        var go = new GameObject(name, typeof(RectTransform), typeof(CanvasRenderer), typeof(Image), typeof(Button));
        go.transform.SetParent(parent, false);
        Place(go.GetComponent<RectTransform>(), ax, ay, px, py, x, y, w, h);
        var img = go.GetComponent<Image>();
        img.color = GhostFill;
        var ol = go.AddComponent<Outline>();
        ol.effectColor = GhostLine;
        ol.effectDistance = new Vector2(1.4f, -1.4f);
        var btn = go.GetComponent<Button>();
        btn.targetGraphic = img;
        btn.transition = Selectable.Transition.None;
        btn.onClick.AddListener(() =>
        {
            UiButtonClickSfx.PlayClick();
            onClick?.Invoke();
        });
        var t = UiText(go.transform, "L", 16, labelColor, TextAnchor.MiddleCenter);
        Stretch(t.rectTransform);
        var et = go.AddComponent<EventTrigger>();
        var enter = new EventTrigger.Entry { eventID = EventTriggerType.PointerEnter };
        enter.callback.AddListener(_ =>
        {
            img.color = HoverFill;
            ol.effectColor = HoverLine;
            t.color = Hot;
        });
        var exit = new EventTrigger.Entry { eventID = EventTriggerType.PointerExit };
        exit.callback.AddListener(_ =>
        {
            img.color = GhostFill;
            ol.effectColor = GhostLine;
            t.color = labelColor;
        });
        et.triggers.Add(enter);
        et.triggers.Add(exit);
        return t;
    }

    Text MakeHot(Transform parent, string name, float ax, float ay, float px, float py, float x, float y, float w, float h, UnityEngine.Events.UnityAction onClick)
    {
        var go = new GameObject(name, typeof(RectTransform), typeof(CanvasRenderer), typeof(Image), typeof(Button));
        go.transform.SetParent(parent, false);
        Place(go.GetComponent<RectTransform>(), ax, ay, px, py, x, y, w, h);
        var img = go.GetComponent<Image>();
        img.color = ConfirmFill;
        var ol = go.AddComponent<Outline>();
        ol.effectColor = new Color(Hot.r, Hot.g, Hot.b, 0.7f);
        ol.effectDistance = new Vector2(1.4f, -1.4f);
        var btn = go.GetComponent<Button>();
        btn.targetGraphic = img;
        btn.transition = Selectable.Transition.None;
        btn.onClick.AddListener(() => onClick?.Invoke());
        var t = UiText(go.transform, "L", 16, ConfirmInk, TextAnchor.MiddleCenter);
        t.fontStyle = FontStyle.Bold;
        Stretch(t.rectTransform);
        return t;
    }

    void SetVisible(bool on)
    {
        if (canvas != null)
            canvas.gameObject.SetActive(on);
        if (!on)
        {
            if (group != null) DOTween.Kill(group);
            if (toastTween != null)
            {
                toastTween.Kill();
                toastTween = null;
            }
            if (toastGroup != null)
            {
                toastGroup.alpha = 0f;
                toastGroup.blocksRaycasts = false;
                toastGroup.gameObject.SetActive(false);
            }
            HidePayDlg();
            HideEmptyDlg();
            HideBuyHintDlg();
        }
    }

    static Sprite GetShieldSprite()
    {
        if (s_shield != null) return s_shield;
        s_shield = MakeIconSprite(64, (px, py, n) =>
        {
            var pts = new[]
            {
                new Vector2(0.50f * n, 0.875f * n),
                new Vector2(0.1875f * n, 0.742f * n),
                new Vector2(0.1875f * n, 0.521f * n),
                new Vector2(0.50f * n, 0.108f * n),
                new Vector2(0.8125f * n, 0.521f * n),
                new Vector2(0.8125f * n, 0.742f * n)
            };
            float outline = Ring(PolySd(px, py, pts), 1.15f);
            float chk = Mathf.Max(
                Seg(px, py, 0.342f * n, 0.496f * n, 0.442f * n, 0.396f * n, 1.15f),
                Seg(px, py, 0.442f * n, 0.396f * n, 0.658f * n, 0.621f * n, 1.15f));
            return Mathf.Clamp01(outline + chk);
        }, Boom);
        return s_shield;
    }

    static Sprite GetForbidSprite()
    {
        if (s_forbid != null) return s_forbid;
        s_forbid = MakeIconSprite(64, (px, py, n) =>
        {
            var pts = new[]
            {
                new Vector2(0.292f * n, 0.688f * n),
                new Vector2(0.592f * n, 0.688f * n),
                new Vector2(0.708f * n, 0.575f * n),
                new Vector2(0.708f * n, 0.208f * n),
                new Vector2(0.292f * n, 0.208f * n)
            };
            float outline = Ring(PolySd(px, py, pts), 1.1f);
            float cx = 0.5f * n, cy = 0.433f * n, r = 0.129f * n;
            float ring = Ring(Mathf.Sqrt((px - cx) * (px - cx) + (py - cy) * (py - cy)) - r, 1.1f);
            float slash = Seg(px, py, 0.417f * n, 0.517f * n, 0.583f * n, 0.350f * n, 1.1f);
            return Mathf.Clamp01(outline + ring + slash);
        }, ForbidInk);
        return s_forbid;
    }

    static float PolySd(float px, float py, Vector2[] p)
    {
        float d = float.MaxValue;
        bool inside = false;
        for (int i = 0, j = p.Length - 1; i < p.Length; j = i++)
        {
            Vector2 a = p[i], b = p[j];
            d = Mathf.Min(d, SegDist(px, py, a.x, a.y, b.x, b.y));
            bool hit = ((a.y > py) != (b.y > py)) &&
                       (px < (b.x - a.x) * (py - a.y) / ((b.y - a.y) + 0.00001f) + a.x);
            if (hit) inside = !inside;
        }
        return inside ? -d : d;
    }

    static float SegDist(float px, float py, float ax, float ay, float bx, float by)
    {
        float abx = bx - ax, aby = by - ay;
        float t = Mathf.Clamp01(((px - ax) * abx + (py - ay) * aby) / (abx * abx + aby * aby + 0.00001f));
        float dx = px - (ax + abx * t), dy = py - (ay + aby * t);
        return Mathf.Sqrt(dx * dx + dy * dy);
    }

    static float Seg(float px, float py, float ax, float ay, float bx, float by, float r)
    {
        return Cover(SegDist(px, py, ax, ay, bx, by) - r);
    }

    static float Ring(float sd, float half)
    {
        return Cover(Mathf.Abs(sd) - half);
    }

    static float Cover(float sd)
    {
        return Mathf.Clamp01(0.65f - sd);
    }

    static Sprite MakeIconSprite(int size, Func<float, float, float, float> aAt, Color rgb)
    {
        var tex = new Texture2D(size, size, TextureFormat.ARGB32, false);
        tex.wrapMode = TextureWrapMode.Clamp;
        tex.filterMode = FilterMode.Bilinear;
        for (int y = 0; y < size; y++)
            for (int x = 0; x < size; x++)
            {
                float a = aAt(x + 0.5f, y + 0.5f, size);
                tex.SetPixel(x, y, new Color(rgb.r, rgb.g, rgb.b, a));
            }
        tex.Apply(false, false);
        return Sprite.Create(tex, new Rect(0f, 0f, size, size), new Vector2(0.5f, 0.5f), 100f);
    }

    static Image Img(Transform parent, string name, Color c)
    {
        var go = new GameObject(name, typeof(RectTransform), typeof(CanvasRenderer), typeof(Image));
        go.transform.SetParent(parent, false);
        var img = go.GetComponent<Image>();
        img.color = c;
        img.raycastTarget = false;
        return img;
    }

    static Text UiText(Transform parent, string name, int size, Color c, TextAnchor anchor)
    {
        var go = new GameObject(name, typeof(RectTransform), typeof(CanvasRenderer), typeof(Text));
        go.transform.SetParent(parent, false);
        var t = go.GetComponent<Text>();
        t.font = LocalizationManager.GetCurrentOsFont(size);
        t.fontSize = size;
        t.color = c;
        t.alignment = anchor;
        t.horizontalOverflow = HorizontalWrapMode.Overflow;
        t.verticalOverflow = VerticalWrapMode.Overflow;
        t.raycastTarget = false;
        t.supportRichText = false;
        return t;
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

    static string Loc(string key, string fallback)
    {
        string t = LocalizationManager.GetText(key);
        if (string.IsNullOrEmpty(t) || t == key) return fallback;
        return t;
    }
}
