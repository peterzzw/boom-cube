// SPDX-License-Identifier: MIT
// Copyright (c) 2026 boom-cube contributors
using System;
using System.Collections.Generic;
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

    const int CanvasSort = 6100;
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
    static int SlotVisualRows => SkillLoadout.MaxPicksCap;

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
    static readonly Color TrialHintRed = Color.white;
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
    Text trialHint;
    GameObject trialBar;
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
    GameObject iconHelpDlg;
    Text iconHelpTitle;
    Text iconHelpBody;
    Text iconHelpOkLabel;
    Image payTotalIcon;
    Image payDeductIcon;
    readonly CellUi[] leftCells = new CellUi[SkillCatalog.Count];
    readonly List<SlotUi> rightSlots = new List<SlotUi>();
    readonly List<SkillLoadout.StackedSkill> stackedPicks = new List<SkillLoadout.StackedSkill>();
    RectTransform slotsContent;
    ScrollRect slotsScroll;
    bool slotListDragging;
    Action onConfirm;
    Action onCancel;
    float ignoreInputUntil;
    int hoverIndex;
    int slotIndex;
    int skillHelpIndex = -1;
    int footerIndex = 1;
    NavZone navZone = NavZone.Grid;
    Tween toastTween;
    bool supplyMode;
    RectTransform supplyMark;
    Button confirmBtn;
    Button backBtn;
    Button payEnterBtn;
    Button payCancelBtn;
    Button emptyContinueBtn;
    Button emptyCancelBtn;
    Button buyHintBtn;
    Button iconHelpBtn;
    Button iconHelpOkBtn;
    GameObject skillTip;
    RectTransform skillTipRt;
    Text skillTipTitle;
    Text skillTipBody;
    RectTransform skillTipRule;
    static Sprite skillTipRound;
    static Sprite skillTipWhite;
    static Sprite skillTipBlur;
    RectTransform skillTipAnchor;
    int skillTipSkill = -1;
    bool skillTipPinned;
    bool skillTipFromKey;
    float skillTipHideAt;
    Vector2 skillTipStillPos;
    float skillTipStillSince;
    bool skillTipStillValid;
    PointerEventData skillTipPointer;
    readonly List<RaycastResult> skillTipHits = new List<RaycastResult>();

    enum NavZone { Grid, Slots, Footer }

    struct CellUi
    {
        public Image bg;
        public Outline line;
        public Image badge;
        public Image icon;
        public Image frame;
        public Text name;
        public Image costIcon;
        public Text costLabel;
        public Text lvLabel;
        public Button btn;
    }

    struct SlotUi
    {
        public Image bg;
        public Outline line;
        public Image icon;
        public Image frame;
        public Text name;
        public Image costIcon;
        public Text costLabel;
        public Text lvLabel;
        public Button deleteBtn;
        public Text deleteLabel;
        public Image qtyBg;
        public Text qtyLabel;
    }

    public static bool IsVisible =>
        Instance != null && Instance.canvas != null && Instance.canvas.gameObject.activeInHierarchy;

    public static bool HasDialog => Instance != null && Instance.DialogOpen();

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

    public static void DismissPayDialog()
    {
        if (Instance == null)
            return;
        Instance.HidePayDlg();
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
        StopTrialHintPulse();
        LocalizationManager.OnLanguageChanged -= RefreshTexts;
        ButtonTabNavigator.Clear();
    }

    bool DialogOpen()
    {
        return (payDlg != null && payDlg.activeSelf)
            || (emptyDlg != null && emptyDlg.activeSelf)
            || (buyHintDlg != null && buyHintDlg.activeSelf)
            || (iconHelpDlg != null && iconHelpDlg.activeSelf);
    }

    void Update()
    {
        if (!Input.GetMouseButton(0) && !Input.GetMouseButtonUp(0))
            slotListDragging = false;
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
            if (iconHelpDlg != null && iconHelpDlg.activeSelf)
            {
                HideIconHelpDlg();
                return;
            }
            if (skillTipPinned && skillTip != null && skillTip.activeSelf)
            {
                HideSkillTip();
                return;
            }
            Cancel();
            return;
        }
        if (DialogOpen())
        {
            HideSkillTip();
            return;
        }
        HandlePageKeys();
        FollowSkillTip();
    }

    void HandlePageKeys()
    {
        if (Input.GetKeyDown(KeyCode.Tab))
        {
            bool shift = Input.GetKey(KeyCode.LeftShift) || Input.GetKey(KeyCode.RightShift);
            CycleZone(shift ? -1 : 1);
            return;
        }
        if (Input.GetKeyDown(KeyCode.DownArrow) || Input.GetKeyDown(KeyCode.S))
        {
            MoveFocus(0, 1);
            return;
        }
        if (Input.GetKeyDown(KeyCode.UpArrow) || Input.GetKeyDown(KeyCode.W))
        {
            MoveFocus(0, -1);
            return;
        }
        if (Input.GetKeyDown(KeyCode.RightArrow) || Input.GetKeyDown(KeyCode.D))
        {
            MoveFocus(1, 0);
            return;
        }
        if (Input.GetKeyDown(KeyCode.LeftArrow) || Input.GetKeyDown(KeyCode.A))
        {
            MoveFocus(-1, 0);
            return;
        }
        if (Input.GetKeyDown(KeyCode.Return)
            || Input.GetKeyDown(KeyCode.KeypadEnter)
            || Input.GetKeyDown(KeyCode.Space))
            ActivateFocus();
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
        AnalyticsManager.Instance?.NotifySkillShopOpen(supply ? "in_level" : "level_start");
        hoverIndex = 0;
        slotIndex = 0;
        footerIndex = 1;
        navZone = NavZone.Grid;
        ignoreInputUntil = Time.unscaledTime + 0.25f;
        if (canvas != null)
        {
            Destroy(canvas.gameObject);
            canvas = null;
            group = null;
        }
        Build();
        skillTipStillValid = false;
        RefreshTexts();
        SetVisible(true);
        if (!supply)
            TryShowEnterHint();
        BindDialogNav();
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
            var headerRt = leftLabel.transform.parent as RectTransform;
            if (headerRt != null)
                LayoutRebuilder.ForceRebuildLayoutImmediate(headerRt);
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
        RefreshTrialMaxHint();
        RefreshPayDlgTexts();
        RefreshEmptyDlgTexts();
        RefreshBuyHintDlgTexts();
        RefreshIconHelpDlgTexts();
        RefreshLeft();
        RefreshRight();
        RefreshPreview();
        if (skillTip != null && skillTip.activeSelf && skillTipSkill >= 0)
        {
            FillSkillTip(skillTipSkill);
            PlaceSkillTip();
        }
    }

    void RefreshLeft()
    {
        int ownedCount = 0;
        for (int i = 0; i < SkillCatalog.Count; i++)
        {
            bool owned = SkillCatalog.IsOwned(i);
            if (owned) ownedCount++;
            var c = leftCells[i];
            if (c.bg == null) continue;
            if (SkillCatalog.IsRetired(i))
            {
                c.bg.gameObject.SetActive(false);
                continue;
            }
            c.bg.gameObject.SetActive(true);
            bool hover = navZone == NavZone.Grid && i == hoverIndex;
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
                    c.badge.rectTransform.sizeDelta = new Vector2(27f, 11f);
                    c.badge.gameObject.SetActive(c.badge.sprite != null);
                }
                else
                    c.badge.gameObject.SetActive(false);
            }
            if (c.name != null)
                c.name.gameObject.SetActive(false);
            float markA = locked ? 0.28f : (owned ? 1f : 0.55f);
            SkillMarkArt.Bind(c.icon, c.frame, i, markA);
            BindCost(c.costIcon, c.costLabel, owned ? SkillCatalog.GetUseCost(i) : -1, owned);
            BindLvMark(c.lvLabel, DemoGate.IsDemo);
        }
        if (ownedHint != null)
        {
            Font f = LocalizationManager.GetCurrentOsFont(14);
            if (f != null) ownedHint.font = f;
            ownedHint.text = string.Format(Loc("SkillPick_OwnedHint", "已获得 {0} / {1}"), ownedCount, SkillCatalog.Count - 3);
            ownedHint.color = Muted;
        }
    }

    void RefreshRight()
    {
        Font nameFont = LocalizationManager.GetCurrentOsFont(16);
        Font delFont = LocalizationManager.GetCurrentOsFont(14);
        if (countText != null)
        {
            if (SkillLoadout.UnlimitedSlots)
            {
                Font countFont = LocalizationManager.GetCurrentOsFont(14);
                if (countFont != null) countText.font = countFont;
                countText.text = string.Format(Loc("SkillPick_CountUnlimited", "{0} / 不限"), SkillLoadout.Count);
            }
            else
            {
                UiNumberFont.Apply(countText);
                countText.text = SkillLoadout.Count + " / " + SkillLoadout.MaxPicks;
            }
            countText.color = Hot;
        }

        int n = SkillLoadout.VisibleSlotCount;
        SkillLoadout.FillStacked(SkillLoadout.Picks, SkillLoadout.SupplyLockedCount, stackedPicks);
        EnsureRightSlots(n);
        LayoutRightSlots();
        for (int i = 0; i < n; i++)
        {
            var s = rightSlots[i];
            if (s.bg == null) continue;
            bool filled = i < stackedPicks.Count;
            bool slotSel = navZone == NavZone.Slots && i == slotIndex;
            s.bg.color = slotSel ? HoverFill : filled ? SlotFill : SlotEmptyFill;
            if (s.line != null)
                s.line.effectColor = slotSel ? HoverLine : filled ? SlotLine : SlotEmptyLine;
            int skill = filled ? stackedPicks[i].skill : -1;
            int qty = filled ? stackedPicks[i].count : 0;
            if (s.name != null)
            {
                if (nameFont != null) s.name.font = nameFont;
                if (filled)
                {
                    s.name.text = SkillCatalog.GetName(skill);
                    s.name.color = Hot;
                }
                else
                {
                    s.name.text = Loc("SkillPick_Empty", "空槽");
                    s.name.color = Muted;
                }
            }
            if (filled)
                SkillMarkArt.Bind(s.icon, s.frame, skill, 1f);
            else
                SkillMarkArt.Bind(s.icon, s.frame, -1, 0f);
            BindCost(s.costIcon, s.costLabel, filled ? SkillCatalog.GetUseCost(skill) : -1, filled);
            BindLvMark(s.lvLabel, DemoGate.IsDemo && filled);
            bool canDelete = filled && stackedPicks[i].removable > 0;
            if (s.deleteBtn != null)
                s.deleteBtn.gameObject.SetActive(canDelete);
            if (s.deleteLabel != null)
            {
                if (delFont != null) s.deleteLabel.font = delFont;
                s.deleteLabel.text = Loc("SkillPick_Remove", "删除");
            }
            SkillMarkArt.BindQty(s.qtyBg, s.qtyLabel, qty);
        }
        if (navZone == NavZone.Slots)
            EnsureSlotVisible(slotIndex);
    }

    void RefreshPreview()
    {
        if (previewText == null) return;
        Font f = LocalizationManager.GetCurrentOsFont(16);
        if (f != null) previewText.font = f;
        previewText.supportRichText = true;
        int i = hoverIndex;
        if (navZone == NavZone.Slots && slotIndex >= 0 && slotIndex < stackedPicks.Count)
            i = stackedPicks[slotIndex].skill;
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
        SetHover(index, false);
    }

    void SetHover(int index, bool fromKey)
    {
        if (fromKey && (navZone != NavZone.Grid || hoverIndex != index))
            UiButtonClickSfx.PlayHover();
        hoverIndex = SkillCatalog.SnapListed(index, 1);
        navZone = NavZone.Grid;
        if (EventSystem.current != null)
            EventSystem.current.SetSelectedGameObject(null);
        RefreshLeft();
        RefreshRight();
        RefreshPreview();
    }

    void CycleZone(int dir)
    {
        if (dir > 0)
        {
            if (navZone == NavZone.Grid) FocusSlots(slotIndex, true);
            else if (navZone == NavZone.Slots) FocusFooter(1, true);
            else SetHover(hoverIndex, true);
        }
        else
        {
            if (navZone == NavZone.Grid) FocusFooter(1, true);
            else if (navZone == NavZone.Slots) SetHover(hoverIndex, true);
            else FocusSlots(slotIndex, true);
        }
    }

    void MoveFocus(int dx, int dy)
    {
        if (navZone == NavZone.Footer)
        {
            if (dy < 0)
            {
                SetHover(LastGridIndex(), true);
                return;
            }
            if (dx != 0)
                FocusFooter(1 - footerIndex, true);
            return;
        }
        if (navZone == NavZone.Slots)
        {
            int n = Mathf.Max(1, SkillLoadout.VisibleSlotCount);
            if (dx < 0)
            {
                int row = Mathf.Clamp(slotIndex, 0, Rows - 1);
                SetHover(SkillCatalog.SnapListed(Mathf.Min(SkillCatalog.Count - 1, row * Cols + (Cols - 1)), -1), true);
                return;
            }
            if (dy != 0)
            {
                int next = slotIndex + dy;
                if (next >= n)
                    FocusFooter(1, true);
                else if (next < 0)
                    SetHover(Mathf.Min(SkillCatalog.Count - 1, Cols - 1), true);
                else
                    FocusSlots(next, true);
            }
            return;
        }

        int col = hoverIndex % Cols;
        int rowG = hoverIndex / Cols;
        col += dx;
        rowG += dy;
        if (dx > 0 && col >= Cols)
        {
            FocusSlots(Mathf.Clamp(rowG, 0, Mathf.Max(0, SkillLoadout.VisibleSlotCount - 1)), true);
            return;
        }
        if (dx < 0 && col < 0)
            col = 0;
        if (dy > 0 && rowG >= Rows)
        {
            FocusFooter(1, true);
            return;
        }
        if (dy < 0 && rowG < 0)
            rowG = 0;
        col = Mathf.Clamp(col, 0, Cols - 1);
        int idx = rowG * Cols + col;
        if (idx >= SkillCatalog.Count)
            idx = SkillCatalog.Count - 1;
        if (idx < 0)
            idx = 0;
        int step = dy != 0 ? (dy > 0 ? Cols : -Cols) : (dx >= 0 ? 1 : -1);
        int guard = 0;
        while (SkillCatalog.IsRetired(idx) && guard++ < SkillCatalog.Count)
        {
            idx += step;
            if (idx < 0 || idx >= SkillCatalog.Count)
            {
                idx = Mathf.Clamp(idx, 0, SkillCatalog.Count - 1);
                break;
            }
        }
        if (SkillCatalog.IsRetired(idx))
            return;
        SetHover(idx, true);
    }

    int Rows => (SkillCatalog.Count + Cols - 1) / Cols;

    int LastGridIndex()
    {
        int row = Rows - 1;
        int idx = row * Cols + Mathf.Clamp(hoverIndex % Cols, 0, Cols - 1);
        if (idx >= SkillCatalog.Count)
            idx = SkillCatalog.Count - 1;
        return SkillCatalog.SnapListed(Mathf.Max(0, idx), -1);
    }

    void FocusSlots(int index, bool fromKey)
    {
        int n = Mathf.Max(1, SkillLoadout.VisibleSlotCount);
        slotIndex = Mathf.Clamp(index, 0, n - 1);
        if (fromKey)
            UiButtonClickSfx.PlayHover();
        navZone = NavZone.Slots;
        if (EventSystem.current != null)
            EventSystem.current.SetSelectedGameObject(null);
        RefreshLeft();
        RefreshRight();
        RefreshPreview();
    }

    void FocusFooter(int index, bool fromKey)
    {
        footerIndex = index == 0 ? 0 : 1;
        navZone = NavZone.Footer;
        Button b = footerIndex == 0 ? backBtn : confirmBtn;
        if (fromKey)
            UiButtonClickSfx.PlayHover();
        if (EventSystem.current != null && b != null)
        {
            EventSystem.current.SetSelectedGameObject(null);
            EventSystem.current.SetSelectedGameObject(b.gameObject);
        }
        RefreshLeft();
        RefreshRight();
        if (!skillTipPinned)
            HideSkillTip();
    }

    void ActivateFocus()
    {
        if (navZone == NavZone.Grid)
        {
            TryAdd(hoverIndex);
            return;
        }
        if (navZone == NavZone.Slots)
        {
            TryRemove(slotIndex);
            return;
        }
        Button b = footerIndex == 0 ? backBtn : confirmBtn;
        if (b != null && b.interactable)
            b.onClick.Invoke();
    }

    void BindDialogNav()
    {
        if (!IsVisible)
        {
            ButtonTabNavigator.Clear();
            return;
        }
        if (buyHintDlg != null && buyHintDlg.activeSelf)
        {
            ButtonTabNavigator.Bind(buyHintBtn);
            return;
        }
        if (iconHelpDlg != null && iconHelpDlg.activeSelf)
        {
            ButtonTabNavigator.Bind(iconHelpOkBtn);
            return;
        }
        if (payDlg != null && payDlg.activeSelf)
        {
            ButtonTabNavigator.Bind(payEnterBtn, payCancelBtn);
            return;
        }
        if (emptyDlg != null && emptyDlg.activeSelf)
        {
            ButtonTabNavigator.Bind(emptyContinueBtn, emptyCancelBtn);
            return;
        }
        ButtonTabNavigator.Clear();
    }

    void TryAdd(int skillIndex)
    {
        if (SkillCatalog.IsRetired(skillIndex))
            return;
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
                Ping(Loc("HouseSupply_SlotsFull", "技能槽已满，先将已有技能使用"), denied: true);
                return;
            }
            Ping(string.Format(Loc("SkillPick_ToastCap", "本关最多购买 {0} 个技能"), SkillLoadout.MaxPicks), denied: true);
            return;
        }
        if (!SkillLoadout.TryAdd(skillIndex)) return;
        UiButtonClickSfx.PlayClick();
        RefreshLeft();
        RefreshRight();
    }

    void TryRemove(int slot)
    {
        if (slotListDragging)
            return;
        SkillLoadout.FillStacked(SkillLoadout.Picks, SkillLoadout.SupplyLockedCount, stackedPicks);
        if (slot < 0 || slot >= stackedPicks.Count)
            return;
        if (stackedPicks[slot].removable <= 0)
        {
            Ping(Loc("HouseSupply_SlotLocked", "已有技能不能删除"));
            return;
        }
        if (!SkillLoadout.TryRemoveOneOf(stackedPicks[slot].skill)) return;
        UiButtonClickSfx.PlayClick();
        RefreshLeft();
        RefreshRight();
        RefreshPreview();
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
        if (PayCost() <= 0)
        {
            EnterAfterPay();
            return;
        }
        ShowPayDlg();
    }

    void ShowPayDlg()
    {
        if (payDlg == null) return;
        RefreshPayDlgTexts();
        payDlg.SetActive(true);
        BindDialogNav();
    }

    void HidePayDlg()
    {
        if (payDlg != null)
            payDlg.SetActive(false);
        BindDialogNav();
    }

    void ShowEmptyDlg()
    {
        if (emptyDlg == null) return;
        RefreshEmptyDlgTexts();
        emptyDlg.SetActive(true);
        BindDialogNav();
    }

    void HideEmptyDlg()
    {
        if (emptyDlg != null)
            emptyDlg.SetActive(false);
        BindDialogNav();
    }

    void TryShowEnterHint()
    {
        if (EndlessMode.Active)
            return;
        if (StatusContant.levelIndex == ChapterUtil.TeachFlatLevelId || ChapterUtil.IsChapter1Level8)
            ShowBuyHintDlg();
    }

    static bool IsChapter2TrialHint() =>
        DemoGate.IsDemo && ChapterUtil.IsRoguelikeEncounter;

    void ShowBuyHintDlg()
    {
        if (buyHintDlg == null) return;
        RefreshBuyHintDlgTexts();
        buyHintDlg.SetActive(true);
        BindDialogNav();
    }

    void HideBuyHintDlg()
    {
        if (buyHintDlg != null)
            buyHintDlg.SetActive(false);
        BindDialogNav();
    }

    void ShowSkillHelpDlg(int index)
    {
        if (index < 0 || index >= SkillCatalog.Count || SkillCatalog.IsRetired(index))
            return;
        RectTransform anchor = index < leftCells.Length && leftCells[index].bg != null
            ? leftCells[index].bg.rectTransform
            : null;
        ShowSkillTip(index, anchor, true, false);
    }

    const float SkillTipW = 320f;
    const float SkillTipPad = 16f;
    const float SkillTipStillSec = 0.5f;
    const float SkillTipMovePx = 2f;

    void BuildSkillTip(Transform parent)
    {
        skillTip = new GameObject("SkillTip", typeof(RectTransform));
        skillTip.transform.SetParent(parent, false);
        skillTipRt = skillTip.GetComponent<RectTransform>();
        skillTipRt.anchorMin = skillTipRt.anchorMax = new Vector2(0.5f, 0.5f);
        skillTipRt.pivot = new Vector2(0f, 1f);
        skillTipRt.sizeDelta = new Vector2(SkillTipW, 120f);

        MakeSkillTipBlurShadow(skillTip.transform);

        var stroke = MakeSkillTipPlate(skillTip.transform, "Stroke", new Color(Boom.r, Boom.g, Boom.b, 0.72f), true);
        Stretch(stroke.rectTransform);
        stroke.rectTransform.offsetMin = new Vector2(-1.5f, -1.5f);
        stroke.rectTransform.offsetMax = new Vector2(1.5f, 1.5f);

        var card = MakeSkillTipPlate(skillTip.transform, "Card", new Color(0.02f, 0.045f, 0.082f, 0.98f), true);
        Stretch(card.rectTransform);

        var accent = MakeSkillTipPlate(card.transform, "Accent", Boom, false);
        accent.sprite = SkillTipWhiteSprite();
        accent.type = Image.Type.Simple;
        var accentRt = accent.rectTransform;
        accentRt.anchorMin = new Vector2(0f, 0f);
        accentRt.anchorMax = new Vector2(0f, 1f);
        accentRt.pivot = new Vector2(0f, 0.5f);
        accentRt.sizeDelta = new Vector2(3f, -44f);
        accentRt.anchoredPosition = new Vector2(12f, 0f);
        accent.raycastTarget = false;

        skillTipTitle = UiText(card.transform, "Title", 18, Hot, TextAnchor.UpperLeft);
        skillTipTitle.fontStyle = FontStyle.Bold;
        skillTipTitle.horizontalOverflow = HorizontalWrapMode.Wrap;
        skillTipTitle.verticalOverflow = VerticalWrapMode.Overflow;

        var rule = MakeSkillTipPlate(card.transform, "Rule", new Color(Boom.r, Boom.g, Boom.b, 0.28f), false);
        rule.sprite = SkillTipWhiteSprite();
        rule.type = Image.Type.Simple;
        skillTipRule = rule.rectTransform;

        skillTipBody = UiText(card.transform, "Body", 15, new Color(0.86f, 0.93f, 1f, 0.92f), TextAnchor.UpperLeft);
        skillTipBody.horizontalOverflow = HorizontalWrapMode.Wrap;
        skillTipBody.verticalOverflow = VerticalWrapMode.Overflow;
        skillTipBody.lineSpacing = 1.16f;
        skillTip.SetActive(false);
    }

    const float SkillTipBlur = 36f;

    static void MakeSkillTipBlurShadow(Transform parent)
    {
        var go = new GameObject("Shadow", typeof(RectTransform), typeof(CanvasRenderer), typeof(Image));
        go.transform.SetParent(parent, false);
        var rt = go.GetComponent<RectTransform>();
        rt.anchorMin = Vector2.zero;
        rt.anchorMax = Vector2.one;
        rt.offsetMin = new Vector2(-SkillTipBlur, -SkillTipBlur - 10f);
        rt.offsetMax = new Vector2(SkillTipBlur, SkillTipBlur - 6f);
        var img = go.GetComponent<Image>();
        img.sprite = SkillTipBlurSprite();
        img.type = Image.Type.Sliced;
        img.color = new Color(0f, 0f, 0f, 0.62f);
        img.raycastTarget = false;
    }

    static Image MakeSkillTipPlate(Transform parent, string name, Color color, bool raycast)
    {
        var go = new GameObject(name, typeof(RectTransform), typeof(CanvasRenderer), typeof(Image));
        go.transform.SetParent(parent, false);
        var img = go.GetComponent<Image>();
        img.sprite = SkillTipRoundSprite();
        img.type = Image.Type.Sliced;
        img.color = color;
        img.raycastTarget = raycast;
        return img;
    }

    static Sprite SkillTipRoundSprite()
    {
        if (skillTipRound != null)
            return skillTipRound;
        const int size = 64;
        const int radius = 18;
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
                    a = d <= r - 0.6f ? (byte)255 : d >= r + 0.6f ? (byte)0
                        : (byte)Mathf.Clamp(Mathf.RoundToInt((r + 0.6f - d) / 1.2f * 255f), 0, 255);
                }
                px[y * size + x] = new Color32(255, 255, 255, a);
            }
        }
        tex.SetPixels32(px);
        tex.Apply(false, true);
        skillTipRound = Sprite.Create(
            tex, new Rect(0, 0, size, size), new Vector2(0.5f, 0.5f), 100f, 0,
            SpriteMeshType.FullRect, new Vector4(radius, radius, radius, radius));
        return skillTipRound;
    }

    static Sprite SkillTipBlurSprite()
    {
        if (skillTipBlur != null)
            return skillTipBlur;
        const int size = 128;
        int blur = Mathf.RoundToInt(SkillTipBlur);
        float radius = 18f;
        float cx = (size - 1) * 0.5f;
        float half = size * 0.5f - blur;
        float sigma = blur * 0.36f;
        var tex = new Texture2D(size, size, TextureFormat.RGBA32, false);
        tex.wrapMode = TextureWrapMode.Clamp;
        tex.filterMode = FilterMode.Bilinear;
        var px = new Color32[size * size];
        for (int y = 0; y < size; y++)
        {
            for (int x = 0; x < size; x++)
            {
                float dist = SkillTipRoundDist(x + 0.5f, y + 0.5f, cx, cx, half, half, radius);
                float a = dist <= 0f
                    ? 1f
                    : Mathf.Exp(-(dist * dist) / (2f * sigma * sigma));
                px[y * size + x] = new Color32(0, 0, 0, (byte)Mathf.Clamp(Mathf.RoundToInt(a * 255f), 0, 255));
            }
        }
        tex.SetPixels32(px);
        tex.Apply(false, true);
        skillTipBlur = Sprite.Create(
            tex, new Rect(0, 0, size, size), new Vector2(0.5f, 0.5f), 100f, 0,
            SpriteMeshType.FullRect, new Vector4(blur, blur, blur, blur));
        return skillTipBlur;
    }

    static float SkillTipRoundDist(float px, float py, float cx, float cy, float hw, float hh, float radius)
    {
        float dx = Mathf.Abs(px - cx) - (hw - radius);
        float dy = Mathf.Abs(py - cy) - (hh - radius);
        float ox = Mathf.Max(dx, 0f);
        float oy = Mathf.Max(dy, 0f);
        return Mathf.Sqrt(ox * ox + oy * oy) + Mathf.Min(Mathf.Max(dx, dy), 0f) - radius;
    }

    static Sprite SkillTipWhiteSprite()
    {
        if (skillTipWhite != null)
            return skillTipWhite;
        skillTipWhite = Sprite.Create(
            Texture2D.whiteTexture, new Rect(0f, 0f, 4f, 4f), new Vector2(0.5f, 0.5f), 100f);
        return skillTipWhite;
    }

    void ShowSkillTip(int index, RectTransform anchor, bool pin, bool fromKey)
    {
        if (skillTip == null || anchor == null || index < 0 || index >= SkillCatalog.Count || SkillCatalog.IsRetired(index))
        {
            if (!pin)
                HideSkillTip();
            return;
        }
        skillTipSkill = index;
        skillTipAnchor = anchor;
        skillTipPinned = pin;
        skillTipFromKey = fromKey && !pin;
        skillTipHideAt = 0f;
        skillTipStillPos = Input.mousePosition;
        skillTipStillSince = Time.unscaledTime;
        skillTipStillValid = true;
        FillSkillTip(index);
        skillTip.SetActive(true);
        skillTip.transform.SetAsLastSibling();
        PlaceSkillTip();
    }

    void FillSkillTip(int index)
    {
        Font titleFont = LocalizationManager.GetCurrentOsFont(18);
        Font bodyFont = LocalizationManager.GetCurrentOsFont(16);
        if (skillTipTitle != null)
        {
            if (titleFont != null) skillTipTitle.font = titleFont;
            skillTipTitle.text = SkillCatalog.GetName(index);
            skillTipTitle.color = Hot;
        }
        if (skillTipBody != null)
        {
            if (bodyFont != null) skillTipBody.font = bodyFont;
            string desc = SkillCatalog.GetDesc(index);
            skillTipBody.text = string.IsNullOrEmpty(desc)
                ? Loc("SkillList_LockedOverlay", "未解锁")
                : desc;
            skillTipBody.color = new Color(0.86f, 0.93f, 1f, 0.92f);
        }
    }

    void PlaceSkillTip()
    {
        if (skillTipRt == null || skillTipAnchor == null || canvas == null)
            return;
        const float textLeft = 26f;
        const float textRight = 18f;
        float bodyW = SkillTipW - textLeft - textRight;
        var bodyRt = skillTipBody.rectTransform;
        bodyRt.sizeDelta = new Vector2(bodyW, 40f);
        float bodyH = 40f;
        if (skillTipBody != null)
        {
            bodyH = skillTipBody.preferredHeight;
            if (bodyH < 8f)
            {
                var settings = skillTipBody.GetGenerationSettings(new Vector2(bodyW, 0f));
                bodyH = skillTipBody.cachedTextGeneratorForLayout.GetPreferredHeight(skillTipBody.text, settings)
                    / Mathf.Max(0.01f, skillTipBody.pixelsPerUnit);
            }
        }
        bodyH = Mathf.Clamp(bodyH, 22f, 220f);
        const float titleH = 26f;
        float h = SkillTipPad + titleH + 8f + 1f + 10f + bodyH + SkillTipPad;
        skillTipRt.sizeDelta = new Vector2(SkillTipW, h);
        Place(skillTipTitle.rectTransform, 0f, 1f, 0f, 1f, textLeft, -SkillTipPad, bodyW, titleH);
        if (skillTipRule != null)
            Place(skillTipRule, 0f, 1f, 0f, 1f, textLeft, -(SkillTipPad + titleH + 8f), bodyW, 1f);
        Place(skillTipBody.rectTransform, 0f, 1f, 0f, 1f, textLeft, -(SkillTipPad + titleH + 19f), bodyW, bodyH);

        var canvasRt = canvas.transform as RectTransform;
        if (canvasRt == null)
            return;
        Vector3[] corners = new Vector3[4];
        skillTipAnchor.GetWorldCorners(corners);
        RectTransformUtility.ScreenPointToLocalPointInRectangle(
            canvasRt, RectTransformUtility.WorldToScreenPoint(null, corners[2]), null, out Vector2 rightTop);
        RectTransformUtility.ScreenPointToLocalPointInRectangle(
            canvasRt, RectTransformUtility.WorldToScreenPoint(null, corners[1]), null, out Vector2 leftTop);
        float halfW = canvasRt.rect.width * 0.5f;
        float halfH = canvasRt.rect.height * 0.5f;
        const float gap = 12f;
        float x = rightTop.x + gap;
        float y = rightTop.y;
        if (x + SkillTipW > halfW - 16f)
            x = leftTop.x - gap - SkillTipW;
        x = Mathf.Clamp(x, -halfW + 16f, halfW - SkillTipW - 16f);
        y = Mathf.Clamp(y, -halfH + h + 16f, halfH - 16f);
        skillTipRt.anchorMin = skillTipRt.anchorMax = new Vector2(0.5f, 0.5f);
        skillTipRt.pivot = new Vector2(0f, 1f);
        skillTipRt.anchoredPosition = new Vector2(x, y);
    }

    void FollowSkillTip()
    {
        if (skillTip == null)
            return;
        Vector2 pos = Input.mousePosition;
        if (!skillTipStillValid)
        {
            skillTipStillPos = pos;
            skillTipStillSince = Time.unscaledTime;
            skillTipStillValid = true;
            return;
        }
        if ((pos - skillTipStillPos).sqrMagnitude > SkillTipMovePx * SkillTipMovePx)
        {
            skillTipStillPos = pos;
            skillTipStillSince = Time.unscaledTime;
            HideSkillTip();
            return;
        }
        if (skillTip.activeSelf)
        {
            PlaceSkillTip();
            return;
        }
        if (Time.unscaledTime - skillTipStillSince < SkillTipStillSec)
            return;
        if (TrySkillUnderPointer(out int skill, out RectTransform anchor))
            ShowSkillTip(skill, anchor, false, false);
    }

    bool TrySkillUnderPointer(out int skill, out RectTransform anchor)
    {
        skill = -1;
        anchor = null;
        if (EventSystem.current == null)
            return false;
        if (skillTipPointer == null)
            skillTipPointer = new PointerEventData(EventSystem.current);
        skillTipPointer.position = Input.mousePosition;
        skillTipHits.Clear();
        EventSystem.current.RaycastAll(skillTipPointer, skillTipHits);
        for (int h = 0; h < skillTipHits.Count; h++)
        {
            Transform hit = skillTipHits[h].gameObject.transform;
            for (int i = 0; i < leftCells.Length; i++)
            {
                if (leftCells[i].bg == null || !leftCells[i].bg.gameObject.activeInHierarchy)
                    continue;
                if (SkillCatalog.IsRetired(i))
                    continue;
                Transform cell = leftCells[i].bg.transform;
                if (hit != cell && !hit.IsChildOf(cell))
                    continue;
                skill = i;
                anchor = leftCells[i].bg.rectTransform;
                return true;
            }
            for (int i = 0; i < rightSlots.Count; i++)
            {
                if (rightSlots[i].bg == null || !rightSlots[i].bg.gameObject.activeInHierarchy)
                    continue;
                if (i >= stackedPicks.Count || stackedPicks[i].skill < 0)
                    continue;
                Transform cell = rightSlots[i].bg.transform;
                if (hit != cell && !hit.IsChildOf(cell))
                    continue;
                skill = stackedPicks[i].skill;
                anchor = rightSlots[i].bg.rectTransform;
                return true;
            }
        }
        return false;
    }

    bool PointerOverRect(RectTransform rt)
    {
        if (rt == null || !rt.gameObject.activeInHierarchy || EventSystem.current == null)
            return false;
        if (skillTipPointer == null || skillTipPointer.position != (Vector2)Input.mousePosition)
            skillTipPointer = new PointerEventData(EventSystem.current);
        skillTipPointer.position = Input.mousePosition;
        skillTipHits.Clear();
        EventSystem.current.RaycastAll(skillTipPointer, skillTipHits);
        for (int i = 0; i < skillTipHits.Count; i++)
        {
            Transform t = skillTipHits[i].gameObject.transform;
            if (t == rt.transform || t.IsChildOf(rt))
                return true;
        }
        return false;
    }

    void HideSkillTip()
    {
        skillTipPinned = false;
        skillTipFromKey = false;
        skillTipHideAt = 0f;
        skillTipSkill = -1;
        skillTipAnchor = null;
        if (skillTip != null)
            skillTip.SetActive(false);
    }

    void ShowIconHelpDlg()
    {
        if (iconHelpDlg == null) return;
        RefreshIconHelpDlgTexts();
        iconHelpDlg.SetActive(true);
        BindDialogNav();
    }

    void HideIconHelpDlg()
    {
        skillHelpIndex = -1;
        if (iconHelpDlg != null)
            iconHelpDlg.SetActive(false);
        BindDialogNav();
    }

    void ContinueWithoutSkills()
    {
        HideEmptyDlg();
        EnterAfterPay();
    }

    void EnterAfterPay()
    {
        int cost = PayCost();
        if (!GoldWallet.TrySpend(cost, "skill_buy", null))
        {
            GoldShortfallUi.Show();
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
            payTotalValue.text = GameUtils.FormatHudK(total);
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
            buyHintBody.text = IsChapter2TrialHint()
                ? Loc("SkillPick_Chapter2TrialHint", "体验版技能全解锁并满级")
                : ChapterUtil.IsChapter1Level8
                    ? Loc("SkillPick_Level8TrialHint", "本关是体验关卡。技能免费体验，最多购买 10 个。本关获得的金币不会计入总金币。")
                    : Loc("SkillPick_BuyHint", "每局结算后的金币可用于购买技能");
        }
        if (buyHintContinueLabel != null)
        {
            if (btnFont != null) buyHintContinueLabel.font = btnFont;
            buyHintContinueLabel.text = Loc("Button_Continue", "继续");
        }
    }

    void RefreshIconHelpDlgTexts()
    {
        Font titleFont = LocalizationManager.GetCurrentOsFont(26);
        Font bodyFont = LocalizationManager.GetCurrentOsFont(20);
        Font btnFont = LocalizationManager.GetCurrentOsFont(18);
        if (iconHelpTitle != null)
        {
            if (titleFont != null) iconHelpTitle.font = titleFont;
            iconHelpTitle.text = skillHelpIndex >= 0
                ? SkillCatalog.GetName(skillHelpIndex)
                : Loc("SkillPick_IconHelpTitle", "图标说明");
        }
        if (iconHelpBody != null)
        {
            if (bodyFont != null) iconHelpBody.font = bodyFont;
            if (skillHelpIndex >= 0)
            {
                string desc = SkillCatalog.GetDesc(skillHelpIndex);
                iconHelpBody.text = string.IsNullOrEmpty(desc)
                    ? Loc("SkillList_LockedOverlay", "未解锁")
                    : desc;
            }
            else
            {
                iconHelpBody.text = Loc(
                    "SkillPick_IconHelpBody",
                    "圆圈边框：方块落到地上，技能马上就会放出来。\n\n方块边框：落到地上先当普通方块用。等这些方块被消掉时，技能才会发动。");
            }
        }
        if (iconHelpOkLabel != null)
        {
            if (btnFont != null) iconHelpOkLabel.font = btnFont;
            iconHelpOkLabel.text = Loc("SkillPick_IconHelpOk", "知道了");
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
        const float FootGap = 58f;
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

        supplyMark = HouseSupplyUi.AttachHouseMark(root.transform, "SupplyMark", 56f);
        Place(supplyMark, 0.5f, 0.5f, 0.5f, 0.5f, 0f, titleRt.anchoredPosition.y + 48f, 56f, 56f);
        supplyMark.gameObject.SetActive(supplyMode);

        var left = MakePanel(board.transform, "LeftPanel", 0f, 1f, 0f, 1f, 0f, 0f, LeftW, BoardH);
        var leftHeader = new GameObject("LeftHeader", typeof(RectTransform), typeof(HorizontalLayoutGroup));
        leftHeader.transform.SetParent(left, false);
        Place(leftHeader.GetComponent<RectTransform>(), 0f, 1f, 0f, 1f, 18f, -12f, 520f, 28f);
        var headerLayout = leftHeader.GetComponent<HorizontalLayoutGroup>();
        headerLayout.childAlignment = TextAnchor.MiddleLeft;
        headerLayout.spacing = 8f;
        headerLayout.childForceExpandWidth = false;
        headerLayout.childForceExpandHeight = false;
        headerLayout.childControlWidth = true;
        headerLayout.childControlHeight = true;
        headerLayout.padding = new RectOffset(0, 0, 0, 0);
        leftLabel = UiText(leftHeader.transform, "H", 18, Boom, TextAnchor.MiddleLeft);
        var leftLabelLe = leftLabel.gameObject.AddComponent<LayoutElement>();
        leftLabelLe.flexibleWidth = 0f;
        leftLabelLe.minHeight = 28f;
        leftLabelLe.preferredHeight = 28f;
        MakeIconHelpButton(leftHeader.transform);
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
        Place(countText.rectTransform, 1f, 1f, 1f, 1f, -12f, -12f, 108f, 28f);
        BuildSlotColumn(right);

        var trialGo = new GameObject("TrialBar", typeof(RectTransform), typeof(CanvasRenderer), typeof(Image));
        trialGo.transform.SetParent(board.transform, false);
        Place(trialGo.GetComponent<RectTransform>(), 0.5f, 0f, 0.5f, 0f, 0f, BtnH + 8f, boardW, 42f);
        var trialImg = trialGo.GetComponent<Image>();
        trialImg.color = new Color(Hot.r, Hot.g, Hot.b, 0.18f);
        trialImg.raycastTarget = false;
        var trialOl = trialGo.AddComponent<Outline>();
        trialOl.effectColor = new Color(Hot.r, Hot.g, Hot.b, 0.85f);
        trialOl.effectDistance = new Vector2(1.6f, -1.6f);
        trialBar = trialGo;
        trialHint = UiText(trialGo.transform, "L", 22, ConfirmInk, TextAnchor.MiddleCenter);
        Stretch(trialHint.rectTransform);
        trialHint.fontStyle = FontStyle.Bold;

        backLabel = MakeGhost(board.transform, "Back", Boom, 1f, 0f, 1f, 0f, -(BtnW + BtnGap), 0f, BtnW, BtnH, Cancel, out backBtn);
        confirmLabel = MakeHot(board.transform, "Go", 1f, 0f, 1f, 0f, 0f, 0f, BtnW, BtnH, Confirm, out confirmBtn);
        WatchFooter(backBtn, 0);
        WatchFooter(confirmBtn, 1);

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

        BuildSkillTip(root.transform);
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
        payCancelLabel = MakeGhost(card.transform, "Cancel", Boom, 0.5f, 0f, 0.5f, 0f, -(BtnW * 0.5f + 10f), 28f, BtnW, BtnH, HidePayDlg, out payCancelBtn);
        payEnterLabel = MakeHot(card.transform, "Enter", 0.5f, 0f, 0.5f, 0f, BtnW * 0.5f + 10f, 28f, BtnW, BtnH, EnterAfterPay, out payEnterBtn);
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
        emptyCancelLabel = MakeGhost(card.transform, "Cancel", Boom, 0.5f, 0f, 0.5f, 0f, -(BtnW * 0.5f + 10f), 28f, BtnW, BtnH, HideEmptyDlg, out emptyCancelBtn);
        emptyContinueLabel = MakeHot(card.transform, "Continue", 0.5f, 0f, 0.5f, 0f, BtnW * 0.5f + 10f, 28f, BtnW, BtnH, ContinueWithoutSkills, out emptyContinueBtn);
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
        Place(card.GetComponent<RectTransform>(), 0.5f, 0.5f, 0.5f, 0.5f, 0f, 0f, 640f, 300f);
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
        Place(buyHintBody.rectTransform, 0.5f, 0.5f, 0.5f, 0.5f, 0f, 28f, 560f, 140f);

        buyHintContinueLabel = MakeHot(card.transform, "Continue", 0.5f, 0f, 0.5f, 0f, 0f, 28f, 188f, 48f, HideBuyHintDlg, out buyHintBtn);
        buyHintDlg.SetActive(false);

        BuildIconHelpDlg(parent);
    }

    void BuildIconHelpDlg(Transform parent)
    {
        iconHelpDlg = new GameObject("IconHelpDlg", typeof(RectTransform), typeof(CanvasRenderer), typeof(Image));
        iconHelpDlg.transform.SetParent(parent, false);
        Stretch(iconHelpDlg.GetComponent<RectTransform>());
        var dim = iconHelpDlg.GetComponent<Image>();
        dim.color = new Color(0.008f, 0.016f, 0.039f, 0.78f);
        dim.raycastTarget = true;

        var card = new GameObject("Card", typeof(RectTransform), typeof(CanvasRenderer), typeof(Image));
        card.transform.SetParent(iconHelpDlg.transform, false);
        Place(card.GetComponent<RectTransform>(), 0.5f, 0.5f, 0.5f, 0.5f, 0f, 0f, 640f, 300f);
        var cardImg = card.GetComponent<Image>();
        cardImg.color = new Color(0.016f, 0.039f, 0.071f, 0.98f);
        cardImg.raycastTarget = true;
        var cardOl = card.AddComponent<Outline>();
        cardOl.effectColor = new Color(Boom.r, Boom.g, Boom.b, 0.55f);
        cardOl.effectDistance = new Vector2(1.6f, -1.6f);

        iconHelpTitle = UiText(card.transform, "Title", 26, Ink, TextAnchor.MiddleCenter);
        iconHelpTitle.fontStyle = FontStyle.Bold;
        Place(iconHelpTitle.rectTransform, 0.5f, 1f, 0.5f, 1f, 0f, -24f, 560f, 36f);

        iconHelpBody = UiText(card.transform, "Body", 20, Ink, TextAnchor.UpperLeft);
        iconHelpBody.horizontalOverflow = HorizontalWrapMode.Wrap;
        iconHelpBody.verticalOverflow = VerticalWrapMode.Overflow;
        iconHelpBody.lineSpacing = 1.12f;
        Place(iconHelpBody.rectTransform, 0.5f, 1f, 0.5f, 1f, 0f, -72f, 540f, 140f);

        iconHelpOkLabel = MakeHot(card.transform, "Ok", 0.5f, 0f, 0.5f, 0f, 0f, 28f, 188f, 48f, HideIconHelpDlg, out iconHelpOkBtn);
        iconHelpDlg.SetActive(false);
    }

    void MakeIconHelpButton(Transform parent)
    {
        var go = new GameObject("IconHelp", typeof(RectTransform), typeof(CanvasRenderer), typeof(Image), typeof(Button), typeof(LayoutElement));
        go.transform.SetParent(parent, false);
        var le = go.GetComponent<LayoutElement>();
        le.minWidth = le.preferredWidth = 32f;
        le.minHeight = le.preferredHeight = 32f;
        le.flexibleWidth = 0f;
        le.flexibleHeight = 0f;
        var img = go.GetComponent<Image>();
        img.sprite = Chapter2UpgradeIcons.HelpMark();
        img.color = Boom;
        img.raycastTarget = true;
        img.preserveAspect = true;
        iconHelpBtn = go.GetComponent<Button>();
        iconHelpBtn.targetGraphic = img;
        iconHelpBtn.transition = Selectable.Transition.None;
        iconHelpBtn.onClick.AddListener(() =>
        {
            UiButtonClickSfx.PlayClick();
            skillHelpIndex = -1;
            ShowIconHelpDlg();
        });
    }

    Button MakeSkillInfoBtn(Transform parent, int skillIndex)
    {
        var go = new GameObject("Info", typeof(RectTransform), typeof(CanvasRenderer), typeof(Image), typeof(Button));
        go.transform.SetParent(parent, false);
        Place(go.GetComponent<RectTransform>(), 1f, 1f, 1f, 1f, -6f, -6f, 32f, 32f);
        var img = go.GetComponent<Image>();
        img.sprite = Chapter2UpgradeIcons.Bang();
        img.color = Hot;
        img.preserveAspect = true;
        img.raycastTarget = true;
        var btn = go.GetComponent<Button>();
        btn.targetGraphic = img;
        btn.transition = Selectable.Transition.None;
        btn.navigation = new Navigation { mode = Navigation.Mode.None };
        int captured = skillIndex;
        btn.onClick.AddListener(() =>
        {
            UiButtonClickSfx.PlayClick();
            ShowSkillHelpDlg(captured);
        });
        go.transform.SetAsLastSibling();
        return btn;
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

    void MakeCostBits(Transform parent, float ax, float ay, float px, float py, float x, float y, out Image icon, out Text label)
    {
        const float RowH = 22f;
        var row = new GameObject("CostRow", typeof(RectTransform), typeof(HorizontalLayoutGroup), typeof(ContentSizeFitter));
        row.transform.SetParent(parent, false);
        Place(row.GetComponent<RectTransform>(), ax, ay, px, py, x, y, 0f, RowH);
        var h = row.GetComponent<HorizontalLayoutGroup>();
        h.childAlignment = TextAnchor.MiddleCenter;
        h.spacing = 3f;
        h.padding = new RectOffset(0, 0, 0, 0);
        h.childForceExpandWidth = false;
        h.childForceExpandHeight = false;
        h.childControlWidth = true;
        h.childControlHeight = true;
        var fitter = row.GetComponent<ContentSizeFitter>();
        fitter.horizontalFit = ContentSizeFitter.FitMode.PreferredSize;
        fitter.verticalFit = ContentSizeFitter.FitMode.Unconstrained;

        label = UiText(row.transform, "Cost", 16, Hot, TextAnchor.MiddleCenter);
        label.fontStyle = FontStyle.Bold;
        label.alignment = TextAnchor.MiddleCenter;
        var labLe = label.gameObject.AddComponent<LayoutElement>();
        labLe.flexibleWidth = 0f;
        labLe.flexibleHeight = 0f;
        labLe.minHeight = RowH;
        labLe.preferredHeight = RowH;
        icon = MakeCoinAfterNumber(row.transform, 18f, 0f);
        var holdLe = icon.transform.parent != null ? icon.transform.parent.GetComponent<LayoutElement>() : null;
        if (holdLe != null)
        {
            holdLe.minHeight = holdLe.preferredHeight = RowH;
            holdLe.minWidth = holdLe.preferredWidth = 18f;
        }
    }

    void RefreshTrialMaxHint()
    {
        bool on = DemoGate.IsDemo;
        if (trialBar != null)
            trialBar.SetActive(on);
        if (trialHint == null) return;
        StopTrialHintPulse();
        bool pulse = on && IsChapter2TrialHint();
        Font f = LocalizationManager.GetCurrentOsFont(22);
        if (f != null) trialHint.font = f;
        trialHint.fontSize = 22;
        trialHint.fontStyle = FontStyle.Bold;
        trialHint.rectTransform.localScale = Vector3.one;
        trialHint.text = pulse
            ? Loc("SkillPick_Chapter2TrialHint", "体验版技能全解锁并满级")
            : Loc("SkillPick_TrialMaxHint", "体验版 技能自动为满级体验");
        trialHint.color = pulse ? TrialHintRed : ConfirmInk;
        if (pulse)
            trialHint.rectTransform.DOScale(1.12f, 0.7f)
                .SetLoops(-1, LoopType.Yoyo).SetEase(Ease.InOutSine).SetUpdate(true);
    }

    void StopTrialHintPulse()
    {
        if (trialHint == null) return;
        DOTween.Kill(trialHint.rectTransform);
        trialHint.rectTransform.localScale = Vector3.one;
    }

    Text MakeLvMark(Transform parent, float ax, float ay, float px, float py, float x, float y)
    {
        var go = new GameObject("LvMark", typeof(RectTransform), typeof(CanvasRenderer), typeof(Image));
        go.transform.SetParent(parent, false);
        Place(go.GetComponent<RectTransform>(), ax, ay, px, py, x, y, 40f, 22f);
        var img = go.GetComponent<Image>();
        img.color = ConfirmFill;
        img.raycastTarget = false;
        var t = UiText(go.transform, "L", 14, ConfirmInk, TextAnchor.MiddleCenter);
        Stretch(t.rectTransform);
        CenterChipLabel(t);
        t.fontStyle = FontStyle.Bold;
        t.text = "L3";
        go.SetActive(false);
        return t;
    }

    static void CenterChipLabel(Text label)
    {
        if (label == null) return;
        label.alignment = TextAnchor.MiddleCenter;
        label.alignByGeometry = true;
        label.horizontalOverflow = HorizontalWrapMode.Overflow;
        label.verticalOverflow = VerticalWrapMode.Overflow;
        label.resizeTextForBestFit = false;
        var rt = label.rectTransform;
        rt.offsetMin = new Vector2(0f, -1f);
        rt.offsetMax = new Vector2(0f, -1f);
    }

    static void BindLvMark(Text label, bool on)
    {
        if (label == null) return;
        GameObject go = label.transform.parent != null ? label.transform.parent.gameObject : label.gameObject;
        go.SetActive(on);
        if (!on) return;
        label.font = LocalizationManager.GetCurrentOsFont(14);
        label.fontSize = 14;
        label.fontStyle = FontStyle.Bold;
        label.text = "L3";
        label.color = ConfirmInk;
        CenterChipLabel(label);
    }

    void BindCost(Image icon, Text label, int cost, bool show)
    {
        Transform row = null;
        if (label != null && label.transform.parent != null)
            row = label.transform.parent;
        else if (icon != null && icon.transform.parent != null && icon.transform.parent.parent != null)
            row = icon.transform.parent.parent;
        if (row != null)
            row.gameObject.SetActive(show);
        if (!show) return;
        if (icon != null)
        {
            icon.sprite = GoldWallet.GetCoinSprite();
            icon.enabled = icon.sprite != null;
        }
        if (label != null)
        {
            UiNumberFont.Apply(label);
            label.fontSize = 16;
            label.alignment = TextAnchor.MiddleCenter;
            label.text = Mathf.Max(0, cost).ToString();
            label.color = Hot;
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
        Place(badge.rectTransform, 0f, 1f, 0f, 1f, 8f, -8f, 27f, 11f);
        SkillMarkArt.AttachUi(go.transform, out Image icon, out Image frame, 0.5f, 1f, 0.5f, 1f, 0f, -6f, 78f, 0f);
        var name = UiText(go.transform, "Name", 14, Hot, TextAnchor.MiddleCenter);
        Place(name.rectTransform, 0.5f, 1f, 0.5f, 1f, 0f, -88f, CellW - 16f, 22f);
        name.gameObject.SetActive(false);
        MakeCostBits(go.transform, 0.5f, 1f, 0.5f, 1f, 0f, -90f, out Image costIcon, out Text costLabel);
        Text lvLabel = MakeLvMark(go.transform, 1f, 1f, 1f, 1f, -6f, -52f);
        MakeSkillInfoBtn(go.transform, captured);
        return new CellUi
        {
            bg = bg,
            line = line,
            badge = badge,
            icon = icon,
            frame = frame,
            name = name,
            costIcon = costIcon,
            costLabel = costLabel,
            lvLabel = lvLabel,
            btn = btn
        };
    }

    void BuildSlotColumn(Transform right)
    {
        rightSlots.Clear();
        var scrollGo = new GameObject("SlotsView", typeof(RectTransform), typeof(CanvasRenderer), typeof(Image), typeof(ScrollRect));
        scrollGo.transform.SetParent(right, false);
        Place(scrollGo.GetComponent<RectTransform>(), 0.5f, 1f, 0.5f, 1f, 0f, GridTop, CellW, GridH);
        var scrollImg = scrollGo.GetComponent<Image>();
        scrollImg.color = new Color(0f, 0f, 0f, 0.001f);
        scrollImg.raycastTarget = true;

        var viewGo = new GameObject("Viewport", typeof(RectTransform), typeof(CanvasRenderer), typeof(Image), typeof(RectMask2D));
        viewGo.transform.SetParent(scrollGo.transform, false);
        var viewRt = viewGo.GetComponent<RectTransform>();
        Stretch(viewRt);
        var viewImg = viewGo.GetComponent<Image>();
        viewImg.color = new Color(1f, 1f, 1f, 0.001f);
        viewImg.raycastTarget = true;

        var contentGo = new GameObject("SlotsContent", typeof(RectTransform));
        contentGo.transform.SetParent(viewGo.transform, false);
        slotsContent = contentGo.GetComponent<RectTransform>();
        slotsContent.anchorMin = new Vector2(0.5f, 1f);
        slotsContent.anchorMax = new Vector2(0.5f, 1f);
        slotsContent.pivot = new Vector2(0.5f, 1f);
        slotsContent.anchoredPosition = Vector2.zero;
        slotsContent.sizeDelta = new Vector2(CellW, GridH);

        slotsScroll = scrollGo.GetComponent<ScrollRect>();
        slotsScroll.horizontal = false;
        slotsScroll.vertical = true;
        slotsScroll.movementType = ScrollRect.MovementType.Clamped;
        slotsScroll.scrollSensitivity = 48f;
        slotsScroll.inertia = true;
        slotsScroll.viewport = viewRt;
        slotsScroll.content = slotsContent;

        EnsureRightSlots(SkillLoadout.VisibleSlotCount);
        LayoutRightSlots();
    }

    void EnsureRightSlots(int n)
    {
        if (slotsContent == null) return;
        while (rightSlots.Count < n)
            rightSlots.Add(MakeRightSlot(slotsContent, rightSlots.Count));
        for (int i = 0; i < rightSlots.Count; i++)
        {
            if (rightSlots[i].bg != null)
                rightSlots[i].bg.gameObject.SetActive(i < n);
        }
    }

    void LayoutRightSlots()
    {
        int n = SkillLoadout.VisibleSlotCount;
        float slotH = SlotRowH;
        float contentH = n > SlotVisualRows
            ? n * slotH + Mathf.Max(0, n - 1) * SlotGap
            : GridH;
        if (slotsContent != null)
        {
            slotsContent.sizeDelta = new Vector2(CellW, contentH);
            if (n <= SlotVisualRows)
                slotsContent.anchoredPosition = new Vector2(0f, 0f);
            else
            {
                float maxY = Mathf.Max(0f, contentH - GridH);
                float y = Mathf.Clamp(slotsContent.anchoredPosition.y, 0f, maxY);
                slotsContent.anchoredPosition = new Vector2(0f, y);
            }
        }
        if (slotsScroll != null)
        {
            slotsScroll.horizontal = false;
            slotsScroll.vertical = true;
        }
        for (int i = 0; i < n && i < rightSlots.Count; i++)
        {
            if (rightSlots[i].bg == null) continue;
            Place(rightSlots[i].bg.rectTransform, 0.5f, 1f, 0.5f, 1f, 0f, -i * (slotH + SlotGap), CellW, slotH);
        }
    }

    void EnsureSlotVisible(int index)
    {
        if (slotsContent == null)
            return;
        int n = SkillLoadout.VisibleSlotCount;
        if (n <= SlotVisualRows || index < 0 || index >= n)
            return;
        float slotH = SlotRowH;
        float step = slotH + SlotGap;
        float top = index * step;
        float bot = top + slotH;
        float maxY = Mathf.Max(0f, slotsContent.sizeDelta.y - GridH);
        float y = slotsContent.anchoredPosition.y;
        if (top < y)
            y = top;
        else if (bot > y + GridH)
            y = bot - GridH;
        y = Mathf.Clamp(y, 0f, maxY);
        slotsContent.anchoredPosition = new Vector2(0f, y);
    }

    float SlotRowH => (GridH - SlotGap * (SlotVisualRows - 1)) / SlotVisualRows;

    SlotUi MakeRightSlot(Transform parent, int slot)
    {
        float slotH = SlotRowH;
        var go = new GameObject("Slot" + slot, typeof(RectTransform), typeof(CanvasRenderer), typeof(Image));
        go.transform.SetParent(parent, false);
        Place(go.GetComponent<RectTransform>(), 0.5f, 1f, 0.5f, 1f, 0f, -slot * (slotH + SlotGap), CellW, slotH);
        var bg = go.GetComponent<Image>();
        bg.color = SlotEmptyFill;
        bg.raycastTarget = true;
        var line = go.AddComponent<Outline>();
        line.effectColor = SlotEmptyLine;
        line.effectDistance = new Vector2(1.2f, -1.2f);
        int slotCaptured = slot;
        var pointer = go.AddComponent<SlotListPointer>();
        pointer.page = this;
        pointer.slot = slotCaptured;
        pointer.scroll = slotsScroll;

        SkillMarkArt.AttachUi(go.transform, out Image icon, out Image frame, 0f, 1f, 0f, 1f, 10f, -10f, 56f, 0f);
        SkillMarkArt.AttachQtyBadge(icon.transform, out Image qtyBg, out Text qtyLabel, 22f);
        var name = UiText(go.transform, "Name", 15, Muted, TextAnchor.UpperLeft);
        Place(name.rectTransform, 0f, 1f, 0f, 1f, 74f, -10f, CellW - 84f, slotH - 72f);
        name.fontStyle = FontStyle.Bold;
        name.horizontalOverflow = HorizontalWrapMode.Wrap;
        name.verticalOverflow = VerticalWrapMode.Overflow;
        MakeCostBits(go.transform, 0f, 0f, 0f, 0f, 8f, 34f, out Image costIcon, out Text costLabel);
        Text lvLabel = MakeLvMark(go.transform, 1f, 0f, 1f, 0f, -8f, 34f);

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
            icon = icon,
            frame = frame,
            name = name,
            costIcon = costIcon,
            costLabel = costLabel,
            lvLabel = lvLabel,
            deleteBtn = delBtn,
            deleteLabel = delLabel,
            qtyBg = qtyBg,
            qtyLabel = qtyLabel
        };
    }

    Text MakeGhost(Transform parent, string name, Color labelColor, float ax, float ay, float px, float py, float x, float y, float w, float h, UnityEngine.Events.UnityAction onClick, out Button btn)
    {
        var go = new GameObject(name, typeof(RectTransform), typeof(CanvasRenderer), typeof(Image), typeof(Button));
        go.transform.SetParent(parent, false);
        Place(go.GetComponent<RectTransform>(), ax, ay, px, py, x, y, w, h);
        var img = go.GetComponent<Image>();
        img.color = GhostFill;
        var ol = go.AddComponent<Outline>();
        ol.effectColor = GhostLine;
        ol.effectDistance = new Vector2(1.4f, -1.4f);
        btn = go.GetComponent<Button>();
        btn.targetGraphic = img;
        btn.transition = Selectable.Transition.None;
        btn.onClick.AddListener(() =>
        {
            UiButtonClickSfx.PlayClick();
            onClick?.Invoke();
        });
        var t = UiText(go.transform, "L", 16, labelColor, TextAnchor.MiddleCenter);
        Stretch(t.rectTransform);
        DialogButtonVisual.BindGhost(btn, img, t, GhostFill, labelColor, ol);
        return t;
    }

    Text MakeHot(Transform parent, string name, float ax, float ay, float px, float py, float x, float y, float w, float h, UnityEngine.Events.UnityAction onClick, out Button btn)
    {
        var go = new GameObject(name, typeof(RectTransform), typeof(CanvasRenderer), typeof(Image), typeof(Button));
        go.transform.SetParent(parent, false);
        Place(go.GetComponent<RectTransform>(), ax, ay, px, py, x, y, w, h);
        var img = go.GetComponent<Image>();
        img.color = ConfirmFill;
        var ol = go.AddComponent<Outline>();
        ol.effectColor = new Color(Hot.r, Hot.g, Hot.b, 0.7f);
        ol.effectDistance = new Vector2(1.4f, -1.4f);
        btn = go.GetComponent<Button>();
        btn.targetGraphic = img;
        btn.transition = Selectable.Transition.None;
        btn.onClick.AddListener(() => onClick?.Invoke());
        var t = UiText(go.transform, "L", 16, ConfirmInk, TextAnchor.MiddleCenter);
        t.fontStyle = FontStyle.Bold;
        Stretch(t.rectTransform);
        DialogButtonVisual.BindPrimary(btn, img, t, ConfirmFill, ConfirmInk);
        return t;
    }

    void WatchFooter(Button btn, int index)
    {
        if (btn == null) return;
        var et = btn.gameObject.GetComponent<EventTrigger>();
        if (et == null)
            et = btn.gameObject.AddComponent<EventTrigger>();
        var enter = new EventTrigger.Entry { eventID = EventTriggerType.PointerEnter };
        enter.callback.AddListener(_ =>
        {
            footerIndex = index;
            navZone = NavZone.Footer;
            RefreshLeft();
            RefreshRight();
        });
        et.triggers.Add(enter);
    }

    void SetVisible(bool on)
    {
        if (canvas != null)
            canvas.gameObject.SetActive(on);
        if (!on)
        {
            if (group != null) DOTween.Kill(group);
            StopTrialHintPulse();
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
            HideIconHelpDlg();
            HideSkillTip();
            ButtonTabNavigator.Clear();
        }
    }

    static Sprite GetShieldSprite()
    {
        if (s_shield != null) return s_shield;
        s_shield = MakeIconSprite(256, (px, py, n) =>
        {
            float t = n * (1.15f / 64f);
            var pts = new[]
            {
                new Vector2(0.50f * n, 0.875f * n),
                new Vector2(0.1875f * n, 0.742f * n),
                new Vector2(0.1875f * n, 0.521f * n),
                new Vector2(0.50f * n, 0.108f * n),
                new Vector2(0.8125f * n, 0.521f * n),
                new Vector2(0.8125f * n, 0.742f * n)
            };
            float outline = Ring(PolySd(px, py, pts), t);
            float chk = Mathf.Max(
                Seg(px, py, 0.342f * n, 0.496f * n, 0.442f * n, 0.396f * n, t),
                Seg(px, py, 0.442f * n, 0.396f * n, 0.658f * n, 0.621f * n, t));
            return Mathf.Clamp01(outline + chk);
        }, Boom);
        return s_shield;
    }

    static Sprite GetForbidSprite()
    {
        if (s_forbid != null) return s_forbid;
        s_forbid = MakeIconSprite(256, (px, py, n) =>
        {
            float t = n * (1.1f / 64f);
            var pts = new[]
            {
                new Vector2(0.292f * n, 0.688f * n),
                new Vector2(0.592f * n, 0.688f * n),
                new Vector2(0.708f * n, 0.575f * n),
                new Vector2(0.708f * n, 0.208f * n),
                new Vector2(0.292f * n, 0.208f * n)
            };
            float outline = Ring(PolySd(px, py, pts), t);
            float cx = 0.5f * n, cy = 0.433f * n, r = 0.129f * n;
            float ring = Ring(Mathf.Sqrt((px - cx) * (px - cx) + (py - cy) * (py - cy)) - r, t);
            float slash = Seg(px, py, 0.417f * n, 0.517f * n, 0.583f * n, 0.350f * n, t);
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
        var tex = new Texture2D(size, size, TextureFormat.ARGB32, true);
        tex.wrapMode = TextureWrapMode.Clamp;
        tex.filterMode = FilterMode.Trilinear;
        for (int y = 0; y < size; y++)
            for (int x = 0; x < size; x++)
            {
                float a = aAt(x + 0.5f, y + 0.5f, size);
                tex.SetPixel(x, y, new Color(rgb.r, rgb.g, rgb.b, a));
            }
        tex.Apply(true, true);
        return Sprite.Create(tex, new Rect(0f, 0f, size, size), new Vector2(0.5f, 0.5f), 100f, 0, SpriteMeshType.FullRect);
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

    sealed class SlotListPointer : MonoBehaviour,
        IPointerEnterHandler,
        IInitializePotentialDragHandler,
        IBeginDragHandler,
        IDragHandler,
        IEndDragHandler,
        IScrollHandler
    {
        public SkillPickPageUi page;
        public int slot;
        public ScrollRect scroll;

        public void OnPointerEnter(PointerEventData eventData)
        {
            if (page != null)
                page.FocusSlots(slot, false);
        }

        public void OnInitializePotentialDrag(PointerEventData eventData)
        {
            if (scroll != null)
                scroll.OnInitializePotentialDrag(eventData);
        }

        public void OnBeginDrag(PointerEventData eventData)
        {
            if (page != null)
                page.slotListDragging = true;
            if (scroll != null)
                scroll.OnBeginDrag(eventData);
        }

        public void OnDrag(PointerEventData eventData)
        {
            if (scroll != null)
                scroll.OnDrag(eventData);
        }

        public void OnEndDrag(PointerEventData eventData)
        {
            if (scroll != null)
                scroll.OnEndDrag(eventData);
        }

        public void OnScroll(PointerEventData eventData)
        {
            if (scroll != null)
                scroll.OnScroll(eventData);
        }
    }
}
