// SPDX-License-Identifier: MIT
using System;
using DG.Tweening;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

/// <summary>
/// 第二章升级：小节结束后进地图前六选一；合并面值大于 50 时走局内升级（确定后回游戏，不进关卡页）。
/// 样式跟 Tab 技能弹窗接近。点一块出确认窗。
/// </summary>
public class Chapter2UpgradeUi : MonoBehaviour
{
    public static Chapter2UpgradeUi Instance { get; private set; }

    public static bool IsOpen => Instance != null && Instance.open;

    const int OverlaySort = 12100;
    const float CardW = 148f;
    const float CardH = 168f;
    const float CardGap = 16f;
    const float PanelPadX = 22f;
    const float PanelPadY = 20f;
    const float PanelY = 28f;
    static int KindN => Chapter2RunUpgrades.KindCount;
    static float CardStep => CardW + CardGap;
    static float PanelW => CardW * KindN + CardGap * (KindN - 1) + PanelPadX * 2f;
    static float PanelH => CardH + PanelPadY * 2f + 52f;

    static readonly Color Boom = new Color(0f, 0.941f, 1f, 1f);
    static readonly Color Hot = new Color(1f, 0.922f, 0.016f, 1f);
    static readonly Color Ink = new Color(0.918f, 0.965f, 1f, 1f);
    static readonly Color Muted = new Color(0.745f, 0.843f, 0.922f, 0.62f);
    static readonly Color Fill = new Color(0.024f, 0.055f, 0.094f, 0.92f);
    static readonly Color Dim = new Color(0.008f, 0.016f, 0.031f, 0.72f);
    static readonly Color PanelFill = new Color(0.016f, 0.038f, 0.068f, 0.94f);
    static readonly Color ConfirmFill = new Color(0.028f, 0.055f, 0.09f, 0.98f);
    static readonly Color ConfirmInk = new Color(0.102f, 0.078f, 0f, 1f);
    static readonly Color GhostFill = new Color(0.05f, 0.09f, 0.16f, 0.92f);

    struct CardUi
    {
        public GameObject go;
        public Image bg;
        public Outline line;
        public Text index;
        public Image icon;
        public Text name;
        public Text level;
        public Text value;
        public Image flash;
        public Button infoBtn;
        public Image infoBg;
        public Outline infoLine;
        public Image infoGlyph;
    }

    Canvas overlayCanvas;
    GameObject overlayRoot;
    Image dimImg;
    Outline panelLine;
    RectTransform listPanel;
    RectTransform rowRt;
    Text titleText;
    Text hintText;
    GameObject confirmRoot;
    GameObject confirmDim;
    Text confirmTitle;
    Text confirmArrow;
    Text confirmValue;
    Text confirmHint;
    Text upgradeLabel;
    Text cancelLabel;
    Button upgradeBtn;
    Button cancelBtn;
    Button backBtn;
    Image upgradeImg;
    Text backLabel;
    GameObject backGo;
    readonly CardUi[] cards = new CardUi[Chapter2RunUpgrades.KindCount];
    static Sprite whiteSprite;

    GameObject helpRoot;
    GameObject helpDim;
    RectTransform helpCard;
    Image helpIcon;
    Text helpTitle;
    Text helpBlurb;
    const int HelpRowCap = 5;
    readonly Text[] helpLvTag = new Text[HelpRowCap];
    readonly Text[] helpLvBody = new Text[HelpRowCap];
    readonly Image[] helpLvBg = new Image[HelpRowCap];
    readonly GameObject[] helpLvRow = new GameObject[HelpRowCap];
    Text helpOkLabel;
    Button helpOkBtn;
    bool helpOpen;
    int helpKind = -1;

    bool open;
    bool confirmOpen;
    bool busy;
    int selected;
    int picked = -1;
    int confirmBtnIndex;
    bool savedNavEvents;
    Chapter2RunUpgrades.Kind confirmKind;
    Action onDone;
    Tween backDelay;
    bool inRunBonus;

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
    static void Boot() => Ensure();

    public static Chapter2UpgradeUi Ensure()
    {
        if (Instance != null) return Instance;
        var go = new GameObject(nameof(Chapter2UpgradeUi));
        DontDestroyOnLoad(go);
        Instance = go.AddComponent<Chapter2UpgradeUi>();
        return Instance;
    }

    public static void Show(Action done)
    {
        var ui = Ensure();
        ui.inRunBonus = false;
        ui.onDone = done;
        if (Chapter2RunUpgrades.AllMaxed)
        {
            ui.Finish();
            return;
        }
        ui.Open();
    }

    /// <summary>通关或离开关卡时关掉局内升级，且不回调继续下落。</summary>
    public static void AbortInRun()
    {
        if (Instance == null || !Instance.inRunBonus)
            return;
        Instance.onDone = null;
        if (Instance.open)
            Instance.Finish();
        else
            Instance.inRunBonus = false;
    }

    /// <summary>局内合并大于 50 的升级：确定后直接回游戏，不进小节地图 / 关卡页。</summary>
    public static void ShowInRun(Action done)
    {
        var ui = Ensure();
        ui.inRunBonus = true;
        ui.onDone = done;
        if (Chapter2RunUpgrades.AllMaxed)
        {
            ui.Finish();
            return;
        }
        ui.Open();
    }

    void Awake()
    {
        if (Instance != null && Instance != this)
        {
            Destroy(gameObject);
            return;
        }
        Instance = this;
        Build();
    }

    void Update()
    {
        if (!open)
            return;
        if (helpOpen)
        {
            if (Input.GetKeyDown(KeyCode.Escape)
                || Input.GetKeyDown(KeyCode.Return)
                || Input.GetKeyDown(KeyCode.KeypadEnter))
                CloseHelp();
            return;
        }
        if (confirmOpen)
        {
            HandleConfirmKeys();
            return;
        }
        if (busy)
            return;
        if (picked >= 0)
        {
            if (Input.GetKeyDown(KeyCode.Return) || Input.GetKeyDown(KeyCode.KeypadEnter)
                || Input.GetKeyDown(KeyCode.Escape))
                Finish();
            return;
        }
        if (PressedLeft())
            MoveSelect(-1);
        else if (PressedRight())
            MoveSelect(1);
        else if (Input.GetKeyDown(KeyCode.Return) || Input.GetKeyDown(KeyCode.KeypadEnter))
            OpenConfirm(selected);
    }

    void Open()
    {
        EnsureEventSystem();
        selected = FirstUpgradeable();
        picked = -1;
        busy = false;
        if (backDelay != null && backDelay.IsActive())
            backDelay.Kill();
        if (backGo != null)
            backGo.SetActive(false);
        overlayRoot.SetActive(true);
        if (confirmDim != null)
            confirmDim.SetActive(false);
        confirmRoot.SetActive(false);
        confirmOpen = false;
        CloseHelp();
        open = true;
        if (EventSystem.current != null)
        {
            savedNavEvents = EventSystem.current.sendNavigationEvents;
            EventSystem.current.sendNavigationEvents = false;
        }
        UnityEngine.Cursor.visible = true;
        RefreshTexts();
        RefreshCards();
        try { Chapter2ClearSfx.PlayPopup(); } catch { /* ignore */ }
        PlayAppearAnim();
    }

    void PlayAppearAnim()
    {
        if (dimImg != null)
        {
            dimImg.DOKill();
            Color c = Dim;
            c.a = 0f;
            dimImg.color = c;
            dimImg.DOFade(Dim.a, 0.22f).SetUpdate(true);
        }
        if (listPanel != null)
        {
            listPanel.DOKill();
            listPanel.localScale = Vector3.one * 0.78f;
            listPanel.anchoredPosition = new Vector2(0f, PanelY - 36f);
            listPanel.DOScale(1f, 0.36f).SetEase(Ease.OutBack).SetUpdate(true);
            listPanel.DOAnchorPos(new Vector2(0f, PanelY), 0.36f).SetEase(Ease.OutCubic).SetUpdate(true);
        }
        if (panelLine != null)
        {
            panelLine.DOKill();
            Color from = new Color(Boom.r, Boom.g, Boom.b, 0.12f);
            Color to = new Color(Boom.r, Boom.g, Boom.b, 0.85f);
            panelLine.effectColor = from;
            DOTween.To(() => panelLine.effectColor, x => panelLine.effectColor = x, to, 0.22f)
                .SetUpdate(true)
                .OnComplete(() =>
                {
                    if (panelLine != null)
                        panelLine.effectColor = new Color(Boom.r, Boom.g, Boom.b, 0.42f);
                });
        }
        if (titleText != null)
        {
            var trt = titleText.rectTransform;
            trt.DOKill();
            trt.localScale = Vector3.one * 0.82f;
            trt.DOScale(1f, 0.3f).SetDelay(0.05f).SetEase(Ease.OutBack).SetUpdate(true);
        }
        if (hintText != null)
        {
            hintText.DOKill();
            Color hc = hintText.color;
            hc.a = 0f;
            hintText.color = hc;
            hintText.DOFade(Muted.a, 0.24f).SetDelay(0.18f).SetUpdate(true);
        }
        for (int i = 0; i < cards.Length; i++)
        {
            var card = cards[i];
            if (card.go == null)
                continue;
            var rt = card.go.GetComponent<RectTransform>();
            rt.DOKill();
            float x = i * CardStep;
            rt.anchoredPosition = new Vector2(x, -26f);
            rt.localScale = Vector3.one * 0.68f;
            float d = 0.05f + i * 0.038f;
            rt.DOAnchorPos(new Vector2(x, 0f), 0.28f).SetDelay(d).SetEase(Ease.OutCubic).SetUpdate(true);
            rt.DOScale(1f, 0.3f).SetDelay(d).SetEase(Ease.OutBack).SetUpdate(true);
            if (card.flash != null)
            {
                card.flash.DOKill();
                card.flash.color = new Color(Boom.r, Boom.g, Boom.b, 0.42f);
                card.flash.DOFade(0f, 0.32f).SetDelay(d).SetUpdate(true);
            }
        }
    }

    void Finish()
    {
        open = false;
        confirmOpen = false;
        CloseHelp();
        busy = false;
        picked = -1;
        inRunBonus = false;
        if (backDelay != null && backDelay.IsActive())
            backDelay.Kill();
        ButtonTabNavigator.Clear();
        if (overlayRoot != null && overlayRoot.activeSelf)
            RestoreNavEvents();
        if (overlayRoot != null)
            overlayRoot.SetActive(false);
        Action done = onDone;
        onDone = null;
        done?.Invoke();
    }

    int FirstUpgradeable()
    {
        for (int i = 0; i < Chapter2RunUpgrades.KindCount; i++)
        {
            if (Chapter2RunUpgrades.CanUpgrade((Chapter2RunUpgrades.Kind)i))
                return i;
        }
        return 0;
    }

    void MoveSelect(int delta)
    {
        if (picked >= 0)
            return;
        selected = (selected + delta + Chapter2RunUpgrades.KindCount) % Chapter2RunUpgrades.KindCount;
        RefreshCards();
        PlaySelectSfx();
    }

    void OpenConfirm(int index)
    {
        if (picked >= 0 || busy)
            return;
        confirmKind = (Chapter2RunUpgrades.Kind)Mathf.Clamp(index, 0, Chapter2RunUpgrades.KindCount - 1);
        selected = (int)confirmKind;
        confirmOpen = true;
        RefreshCards();
        int lv = Chapter2RunUpgrades.Get(confirmKind);
        if (confirmDim != null)
            confirmDim.SetActive(true);
        confirmRoot.SetActive(true);
        RefreshConfirm(lv);
        PlaySelectSfx();
        if (confirmRoot != null)
        {
            var rt = confirmRoot.GetComponent<RectTransform>();
            rt.DOKill();
            rt.localScale = Vector3.one * 0.92f;
            rt.DOScale(1f, 0.18f).SetEase(Ease.OutCubic).SetUpdate(true);
        }
        bool can = Chapter2RunUpgrades.CanUpgrade(confirmKind);
        if (upgradeBtn != null)
            upgradeBtn.interactable = can;
        if (upgradeImg != null)
            upgradeImg.color = can ? Hot : new Color(Hot.r, Hot.g, Hot.b, 0.35f);
        if (upgradeLabel != null)
            upgradeLabel.color = can ? ConfirmInk : new Color(ConfirmInk.r, ConfirmInk.g, ConfirmInk.b, 0.4f);
        FocusConfirm(can ? 1 : 0, playSfx: false);
    }

    void RestoreNavEvents()
    {
        if (EventSystem.current != null)
            EventSystem.current.sendNavigationEvents = savedNavEvents;
    }

    void HandleConfirmKeys()
    {
        SyncConfirmFocusFromEvent();
        ApplyConfirmLooks();
        if (Input.GetKeyDown(KeyCode.Escape))
        {
            OnCancel();
            return;
        }
        bool can = Chapter2RunUpgrades.CanUpgrade(confirmKind);
        if (PressedLeft() || Input.GetKeyDown(KeyCode.UpArrow))
        {
            FocusConfirm(0);
            return;
        }
        if (PressedRight() || Input.GetKeyDown(KeyCode.DownArrow))
        {
            FocusConfirm(can ? 1 : 0);
            return;
        }
        if (Input.GetKeyDown(KeyCode.Tab))
        {
            if (can)
                FocusConfirm(confirmBtnIndex == 0 ? 1 : 0);
            return;
        }
        if (Input.GetKeyDown(KeyCode.Return)
            || Input.GetKeyDown(KeyCode.KeypadEnter)
            || Input.GetKeyDown(KeyCode.Space))
            ActivateConfirmFocus();
    }

    void SyncConfirmFocusFromEvent()
    {
        if (EventSystem.current == null)
            return;
        GameObject sel = EventSystem.current.currentSelectedGameObject;
        if (upgradeBtn != null && sel == upgradeBtn.gameObject)
            confirmBtnIndex = 1;
        else if (cancelBtn != null && sel == cancelBtn.gameObject)
            confirmBtnIndex = 0;
    }

    void FocusConfirm(int index, bool playSfx = true)
    {
        bool can = Chapter2RunUpgrades.CanUpgrade(confirmKind);
        confirmBtnIndex = can ? Mathf.Clamp(index, 0, 1) : 0;
        Button btn = confirmBtnIndex == 1 ? upgradeBtn : cancelBtn;
        if (btn != null && EventSystem.current != null)
        {
            if (playSfx && EventSystem.current.currentSelectedGameObject != btn.gameObject)
                PlaySelectSfx();
            EventSystem.current.SetSelectedGameObject(null);
            EventSystem.current.SetSelectedGameObject(btn.gameObject);
        }
        ApplyConfirmLooks();
    }

    static readonly Color ConfirmIdleLine = new Color(0.05f, 0.2f, 0.34f, 1f);

    void ApplyConfirmLooks()
    {
        bool can = Chapter2RunUpgrades.CanUpgrade(confirmKind);
        int idx = can ? confirmBtnIndex : 0;
        PaintConfirmBtn(cancelBtn, cancelLabel, idx == 0, primary: false);
        PaintConfirmBtn(upgradeBtn, upgradeLabel, idx == 1 && can, primary: true);
        if (upgradeBtn != null)
            upgradeBtn.interactable = can;
    }

    static void PaintConfirmBtn(Button btn, Text label, bool on, bool primary)
    {
        if (btn == null)
            return;
        var img = btn.GetComponent<Image>();
        var ol = btn.GetComponent<Outline>();
        Transform t = btn.transform;
        t.DOKill();
        if (on)
        {
            if (primary)
            {
                if (img != null) img.color = Hot;
                if (label != null) label.color = ConfirmInk;
                if (ol != null)
                {
                    ol.effectColor = Color.white;
                    ol.effectDistance = new Vector2(2.4f, -2.4f);
                }
            }
            else
            {
                if (img != null) img.color = new Color(0.12f, 0.2f, 0.32f, 0.96f);
                if (label != null) label.color = Color.white;
                if (ol != null)
                {
                    ol.effectColor = Hot;
                    ol.effectDistance = new Vector2(2.2f, -2.2f);
                }
            }
            t.localScale = Vector3.one * 1.05f;
        }
        else
        {
            if (img != null) img.color = GhostFill;
            if (label != null) label.color = Ink;
            if (ol != null)
            {
                ol.effectColor = ConfirmIdleLine;
                ol.effectDistance = new Vector2(1.8f, -1.8f);
            }
            t.localScale = Vector3.one * 0.9f;
        }
    }

    void ActivateConfirmFocus()
    {
        SyncConfirmFocusFromEvent();
        if (confirmBtnIndex == 1 && upgradeBtn != null && upgradeBtn.interactable)
            OnUpgrade();
        else
            OnCancel();
    }

    void RefreshConfirm(int lv)
    {
        Font titleFont = LocalizationManager.GetCurrentOsFont(26);
        Font bodyFont = LocalizationManager.GetCurrentOsFont(22);
        if (confirmTitle != null)
        {
            if (titleFont != null) confirmTitle.font = titleFont;
            confirmTitle.text = Chapter2RunUpgrades.Name(confirmKind);
        }
        if (confirmArrow != null)
        {
            UiNumberFont.Apply(confirmArrow);
            if (lv >= Chapter2RunUpgrades.MaxLevelOf(confirmKind))
                confirmArrow.text = Chapter2RunUpgrades.MaxedText(confirmKind);
            else
                confirmArrow.text = string.Format(Loc("Chapter2_UpgradeTo", "L{0} → L{1}"), lv, lv + 1);
        }
        if (confirmValue != null)
        {
            if (bodyFont != null) confirmValue.font = bodyFont;
            if (lv >= Chapter2RunUpgrades.MaxLevelOf(confirmKind))
                confirmValue.text = Chapter2RunUpgrades.ValueText(confirmKind, lv);
            else
                confirmValue.text = Chapter2RunUpgrades.ValueText(confirmKind, lv)
                    + "  →  "
                    + Chapter2RunUpgrades.ValueText(confirmKind, lv + 1);
        }
        if (confirmHint != null)
        {
            Font small = LocalizationManager.GetCurrentOsFont(14);
            if (small != null) confirmHint.font = small;
            confirmHint.text = Loc("Chapter2_UpgradeOnce", "本阶段只能升级一项");
        }
        if (upgradeLabel != null)
        {
            if (bodyFont != null) upgradeLabel.font = bodyFont;
            upgradeLabel.text = Loc("Chapter2_UpgradeConfirm", "升级");
        }
        if (cancelLabel != null)
        {
            if (bodyFont != null) cancelLabel.font = bodyFont;
            cancelLabel.text = Loc("Chapter2_UpgradeCancel", "取消");
        }
    }

    void CloseConfirm()
    {
        confirmOpen = false;
        ButtonTabNavigator.Clear();
        if (confirmDim != null)
            confirmDim.SetActive(false);
        if (confirmRoot != null)
            confirmRoot.SetActive(false);
        RefreshCards();
    }

    void OnUpgrade()
    {
        if (!confirmOpen || busy) return;
        if (!Chapter2RunUpgrades.CanUpgrade(confirmKind))
            return;
        UiButtonClickSfx.PlayClick();
        PlayConfirmSfx();
        Chapter2RunUpgrades.Upgrade(confirmKind);
        if (inRunBonus && confirmKind == Chapter2RunUpgrades.Kind.Platform)
            Level8PushWall.RefreshPlatformScale();
        picked = (int)confirmKind;
        selected = picked;
        CloseConfirm();
        busy = true;
        if (backGo != null)
            backGo.SetActive(false);
        RefreshTexts();
        RefreshCards();
        PlayBurst(picked);
        if (backDelay != null && backDelay.IsActive())
            backDelay.Kill();
        if (inRunBonus)
            backDelay = DOVirtual.DelayedCall(0.62f, FinishAfterInRunBurst).SetUpdate(true);
        else
            backDelay = DOVirtual.DelayedCall(0.62f, ShowBackAfterAnim).SetUpdate(true);
    }

    void FinishAfterInRunBurst()
    {
        busy = false;
        if (!open)
            return;
        Finish();
    }

    void ShowBackAfterAnim()
    {
        busy = false;
        if (!open || picked < 0)
            return;
        if (backGo != null)
            backGo.SetActive(true);
        if (backBtn != null)
            ButtonTabNavigator.Bind(backBtn);
        RefreshTexts();
    }

    void OnCancel()
    {
        if (!confirmOpen) return;
        UiButtonClickSfx.PlayClick();
        CloseConfirm();
    }

    void OnBack()
    {
        if (!open || picked < 0 || busy) return;
        UiButtonClickSfx.PlayClick();
        Finish();
    }

    void OnCardClicked(int i)
    {
        if (!open || confirmOpen || helpOpen || picked >= 0 || busy)
            return;
        OpenConfirm(i);
    }

    void OnInfoClicked(int i)
    {
        if (!open || busy)
            return;
        OpenHelp(i);
    }

    void PlayBurst(int index)
    {
        if (index < 0 || index >= cards.Length || cards[index].go == null)
            return;
        var card = cards[index];
        var rt = card.go.GetComponent<RectTransform>();
        rt.DOKill();
        rt.localScale = Vector3.one;
        rt.DOPunchScale(new Vector3(0.18f, 0.18f, 0f), 0.55f, 8, 0.5f).SetUpdate(true);
        if (card.bg != null)
        {
            card.bg.DOKill();
            card.bg.color = new Color(Hot.r, Hot.g, Hot.b, 0.5f);
            card.bg.DOColor(new Color(Hot.r, Hot.g, Hot.b, 0.16f), 0.5f).SetUpdate(true);
        }
        if (card.line != null)
            card.line.effectColor = Hot;
        if (card.flash != null)
        {
            card.flash.DOKill();
            card.flash.color = new Color(Hot.r, Hot.g, Hot.b, 0.72f);
            card.flash.DOFade(0f, 0.5f).SetUpdate(true);
        }
        PunchText(card.level);
        PunchText(card.value);
        if (card.icon != null)
        {
            var irt = card.icon.rectTransform;
            irt.DOKill();
            irt.localScale = Vector3.one;
            irt.DOPunchScale(new Vector3(0.38f, 0.38f, 0f), 0.42f, 7, 0.45f).SetUpdate(true);
        }
        SpawnSparks(rt);
    }

    void SpawnSparks(RectTransform parent)
    {
        for (int i = 0; i < 12; i++)
        {
            Image img = MakeImage(parent, "Spark", Hot);
            img.raycastTarget = false;
            var srt = img.rectTransform;
            srt.anchorMin = srt.anchorMax = srt.pivot = new Vector2(0.5f, 0.5f);
            srt.sizeDelta = new Vector2(8f, 8f);
            srt.anchoredPosition = Vector2.zero;
            float ang = (Mathf.PI * 2f * i) / 12f + UnityEngine.Random.Range(-0.2f, 0.2f);
            float dist = 58f + UnityEngine.Random.Range(0f, 28f);
            Vector2 to = new Vector2(Mathf.Cos(ang), Mathf.Sin(ang)) * dist;
            Sequence seq = DOTween.Sequence().SetUpdate(true);
            seq.Join(srt.DOAnchorPos(to, 0.55f).SetEase(Ease.OutCubic));
            seq.Join(img.DOFade(0f, 0.55f));
            seq.OnComplete(() =>
            {
                if (img != null)
                    Destroy(img.gameObject);
            });
        }
    }

    static void PunchText(Text t)
    {
        if (t == null) return;
        var rt = t.rectTransform;
        rt.DOKill();
        rt.localScale = Vector3.one;
        rt.DOPunchScale(new Vector3(0.38f, 0.38f, 0f), 0.42f, 7, 0.45f).SetUpdate(true);
    }

    void RefreshTexts()
    {
        Font titleFont = LocalizationManager.GetCurrentOsFont(28);
        Font hintFont = LocalizationManager.GetCurrentOsFont(18);
        if (titleText != null)
        {
            if (titleFont != null) titleText.font = titleFont;
            titleText.text = Loc("Chapter2_UpgradeTitle", "选择升级");
        }
        if (hintText != null)
        {
            if (hintFont != null) hintText.font = hintFont;
            hintText.text = picked < 0
                ? Loc("Chapter2_UpgradeHint", "本阶段只能升级一项")
                : busy
                    ? Loc("Chapter2_UpgradePlaying", "升级中")
                    : Loc("Chapter2_UpgradeDoneHint", "本阶段已升级 · 点返回继续");
        }
        if (backLabel != null)
        {
            Font bodyFont = LocalizationManager.GetCurrentOsFont(18);
            if (bodyFont != null) backLabel.font = bodyFont;
            backLabel.text = Loc("Chapter2_UpgradeBack", "返回");
        }
    }

    void RefreshCards()
    {
        Font nameFont = LocalizationManager.GetCurrentOsFont(18);
        for (int i = 0; i < cards.Length; i++)
        {
            var kind = (Chapter2RunUpgrades.Kind)i;
            int lv = Chapter2RunUpgrades.Get(kind);
            bool can = Chapter2RunUpgrades.CanUpgrade(kind);
            bool settled = picked >= 0;
            bool sel = settled ? i == picked : (i == selected && !confirmOpen);
            cards[i].bg.color = sel ? new Color(Hot.r, Hot.g, Hot.b, 0.16f) : Fill;
            if (cards[i].line != null)
                cards[i].line.effectColor = sel ? Hot : new Color(Boom.r, Boom.g, Boom.b, settled || !can ? 0.22f : 0.55f);
            UiNumberFont.Apply(cards[i].index);
            cards[i].index.text = (i + 1).ToString("00");
            cards[i].index.color = sel ? Hot : Boom;
            if (cards[i].icon != null)
                cards[i].icon.color = sel ? Hot : (settled || !can ? Muted : Ink);
            if (cards[i].infoLine != null)
                cards[i].infoLine.enabled = false;
            Color infoTint = sel ? Hot : Boom;
            if (cards[i].infoBg != null)
                cards[i].infoBg.color = infoTint;
            if (cards[i].infoGlyph != null)
                cards[i].infoGlyph.color = infoTint;
            if (cards[i].infoBtn != null)
                cards[i].infoBtn.interactable = true;
            if (nameFont != null) cards[i].name.font = nameFont;
            cards[i].name.text = Chapter2RunUpgrades.Name(kind);
            cards[i].name.color = sel ? Hot : (settled || !can ? Muted : Ink);
            UiNumberFont.Apply(cards[i].level);
            cards[i].level.text = can
                ? string.Format(Loc("Chapter2_UpgradeLevel", "L{0}"), lv)
                : Chapter2RunUpgrades.MaxedText(kind);
            cards[i].level.color = sel ? Hot : Boom;
            if (nameFont != null) cards[i].value.font = nameFont;
            cards[i].value.text = Chapter2RunUpgrades.ValueText(kind, lv);
            cards[i].value.color = sel ? Ink : (settled || !can ? Muted : Ink);
            var btn = cards[i].go != null ? cards[i].go.GetComponent<Button>() : null;
            if (btn != null)
                btn.interactable = !settled && !confirmOpen && !helpOpen;
            if (cards[i].infoBtn != null)
                cards[i].infoBtn.interactable = !confirmOpen;
        }
    }

    void Build()
    {
        var go = new GameObject("Chapter2UpgradeCanvas", typeof(RectTransform), typeof(Canvas), typeof(CanvasScaler), typeof(GraphicRaycaster));
        go.transform.SetParent(transform, false);
        overlayCanvas = go.GetComponent<Canvas>();
        overlayCanvas.renderMode = RenderMode.ScreenSpaceOverlay;
        overlayCanvas.sortingOrder = OverlaySort;
        var scaler = go.GetComponent<CanvasScaler>();
        scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
        scaler.referenceResolution = new Vector2(1920, 1080);
        scaler.matchWidthOrHeight = 0.5f;
        overlayRoot = go;
        Stretch(go.GetComponent<RectTransform>());

        dimImg = MakeImage(go.transform, "Dim", Dim);
        Stretch(dimImg.rectTransform);
        dimImg.raycastTarget = true;

        var panelGo = new GameObject("Panel", typeof(RectTransform), typeof(CanvasRenderer), typeof(Image), typeof(Outline));
        panelGo.transform.SetParent(go.transform, false);
        listPanel = panelGo.GetComponent<RectTransform>();
        listPanel.anchorMin = listPanel.anchorMax = listPanel.pivot = new Vector2(0.5f, 0.5f);
        listPanel.anchoredPosition = new Vector2(0f, PanelY);
        listPanel.sizeDelta = new Vector2(PanelW, PanelH);
        var panelImg = panelGo.GetComponent<Image>();
        panelImg.color = PanelFill;
        panelImg.raycastTarget = true;
        panelLine = panelGo.GetComponent<Outline>();
        panelLine.effectColor = new Color(Boom.r, Boom.g, Boom.b, 0.42f);
        panelLine.effectDistance = new Vector2(1.4f, -1.4f);

        titleText = MakeText(panelGo.transform, "Title", 26, Ink, TextAnchor.MiddleCenter);
        Place(titleText.rectTransform, 0.5f, 1f, 0.5f, 1f, 0f, -10f, PanelW - 40f, 36f);
        titleText.fontStyle = FontStyle.Bold;

        rowRt = new GameObject("Row", typeof(RectTransform)).GetComponent<RectTransform>();
        rowRt.SetParent(panelGo.transform, false);
        rowRt.anchorMin = new Vector2(0.5f, 0.5f);
        rowRt.anchorMax = new Vector2(0.5f, 0.5f);
        rowRt.pivot = new Vector2(0.5f, 0.5f);
        rowRt.anchoredPosition = new Vector2(0f, -8f);
        float total = CardW * KindN + CardGap * (KindN - 1);
        rowRt.sizeDelta = new Vector2(total, CardH);

        for (int i = 0; i < Chapter2RunUpgrades.KindCount; i++)
            cards[i] = MakeCard(rowRt, i);

        hintText = MakeText(go.transform, "Hint", 18, Muted, TextAnchor.MiddleCenter);
        Place(hintText.rectTransform, 0.5f, 0.5f, 0.5f, 0.5f, 0f, PanelY - PanelH * 0.5f - 36f, 900f, 28f);

        var backHost = new GameObject("BackHost", typeof(RectTransform)).GetComponent<RectTransform>();
        backHost.SetParent(go.transform, false);
        Place(backHost, 0.5f, 0.5f, 0.5f, 0.5f, 0f, PanelY - PanelH * 0.5f - 92f, 220f, 50f);
        backBtn = MakeButton(backHost, "Back", Hot, ConfirmInk, 220f, true, out backLabel);
        backBtn.onClick.AddListener(OnBack);
        var backLe = backBtn.GetComponent<LayoutElement>();
        if (backLe != null)
            backLe.flexibleWidth = 1f;
        var backRt = backBtn.GetComponent<RectTransform>();
        Stretch(backRt);
        backGo = backHost.gameObject;
        backGo.SetActive(false);

        confirmDim = MakeImage(go.transform, "ConfirmDim", new Color(0.008f, 0.016f, 0.031f, 0.55f)).gameObject;
        Stretch(confirmDim.GetComponent<RectTransform>());
        confirmDim.GetComponent<Image>().raycastTarget = true;
        confirmDim.SetActive(false);
        BuildConfirm(go.transform);
        BuildHelp(go.transform);
        overlayRoot.SetActive(false);
    }

    void BuildConfirm(Transform parent)
    {
        confirmRoot = new GameObject("Confirm", typeof(RectTransform), typeof(CanvasRenderer), typeof(Image), typeof(Outline));
        confirmRoot.transform.SetParent(parent, false);
        var rt = confirmRoot.GetComponent<RectTransform>();
        rt.anchorMin = rt.anchorMax = rt.pivot = new Vector2(0.5f, 0.5f);
        rt.sizeDelta = new Vector2(460f, 300f);
        rt.anchoredPosition = Vector2.zero;
        var img = confirmRoot.GetComponent<Image>();
        img.color = ConfirmFill;
        img.raycastTarget = true;
        var ol = confirmRoot.GetComponent<Outline>();
        ol.effectColor = Hot;
        ol.effectDistance = new Vector2(1.8f, -1.8f);

        confirmTitle = MakeText(confirmRoot.transform, "Title", 26, Ink, TextAnchor.MiddleCenter);
        Place(confirmTitle.rectTransform, 0.5f, 1f, 0.5f, 1f, 0f, -18f, 400f, 36f);
        confirmTitle.fontStyle = FontStyle.Bold;

        confirmArrow = MakeText(confirmRoot.transform, "Arrow", 32, Hot, TextAnchor.MiddleCenter);
        Place(confirmArrow.rectTransform, 0.5f, 1f, 0.5f, 1f, 0f, -58f, 400f, 40f);
        confirmArrow.fontStyle = FontStyle.Bold;

        confirmValue = MakeText(confirmRoot.transform, "Value", 22, Ink, TextAnchor.MiddleCenter);
        Place(confirmValue.rectTransform, 0.5f, 1f, 0.5f, 1f, 0f, -108f, 420f, 40f);

        confirmHint = MakeText(confirmRoot.transform, "Once", 14, Muted, TextAnchor.MiddleCenter);
        Place(confirmHint.rectTransform, 0.5f, 1f, 0.5f, 1f, 0f, -148f, 400f, 24f);

        var btns = new GameObject("Btns", typeof(RectTransform), typeof(HorizontalLayoutGroup)).GetComponent<RectTransform>();
        btns.SetParent(confirmRoot.transform, false);
        btns.anchorMin = new Vector2(0.5f, 0f);
        btns.anchorMax = new Vector2(0.5f, 0f);
        btns.pivot = new Vector2(0.5f, 0f);
        btns.anchoredPosition = new Vector2(0f, 22f);
        btns.sizeDelta = new Vector2(360f, 48f);
        var hlg = btns.GetComponent<HorizontalLayoutGroup>();
        hlg.spacing = 16f;
        hlg.childAlignment = TextAnchor.MiddleCenter;
        hlg.childControlWidth = true;
        hlg.childControlHeight = true;
        hlg.childForceExpandWidth = false;
        hlg.childForceExpandHeight = true;

        cancelBtn = MakeButton(btns, "Cancel", GhostFill, Ink, 150f, false, out cancelLabel);
        cancelBtn.onClick.AddListener(OnCancel);
        upgradeBtn = MakeButton(btns, "Upgrade", Hot, ConfirmInk, 180f, true, out upgradeLabel, out upgradeImg);
        upgradeBtn.onClick.AddListener(OnUpgrade);
        confirmRoot.SetActive(false);
    }

    CardUi MakeCard(Transform parent, int i)
    {
        var go = new GameObject("Card" + i, typeof(RectTransform), typeof(CanvasRenderer), typeof(Image), typeof(Button));
        go.transform.SetParent(parent, false);
        var rt = go.GetComponent<RectTransform>();
        rt.anchorMin = rt.anchorMax = rt.pivot = new Vector2(0f, 0.5f);
        rt.anchoredPosition = new Vector2(i * CardStep, 0f);
        rt.sizeDelta = new Vector2(CardW, CardH);
        var bg = go.GetComponent<Image>();
        bg.color = Fill;
        bg.raycastTarget = true;
        var btn = go.GetComponent<Button>();
        btn.transition = Selectable.Transition.None;
        btn.navigation = new Navigation { mode = Navigation.Mode.None };
        int captured = i;
        btn.onClick.AddListener(() => OnCardClicked(captured));
        var line = go.AddComponent<Outline>();
        line.effectColor = Boom;
        line.effectDistance = new Vector2(1.6f, -1.6f);
        var flash = MakeImage(go.transform, "Flash", new Color(Hot.r, Hot.g, Hot.b, 0f));
        Stretch(flash.rectTransform);
        flash.raycastTarget = false;

        var idx = MakeText(go.transform, "No", 16, Boom, TextAnchor.UpperLeft);
        Place(idx.rectTransform, 0f, 1f, 0f, 1f, 12f, -10f, 80f, 24f);
        var icon = MakeImage(go.transform, "Icon", Ink);
        Place(icon.rectTransform, 0.5f, 1f, 0.5f, 1f, 0f, -22f, 44f, 44f);
        icon.sprite = Chapter2UpgradeIcons.ForKind((Chapter2RunUpgrades.Kind)i);
        icon.preserveAspect = true;
        icon.raycastTarget = false;
        var infoGo = new GameObject("Info", typeof(RectTransform), typeof(CanvasRenderer), typeof(Image), typeof(Button), typeof(Outline));
        infoGo.transform.SetParent(go.transform, false);
        Place(infoGo.GetComponent<RectTransform>(), 1f, 1f, 1f, 1f, -8f, -8f, 26f, 26f);
        var infoBg = infoGo.GetComponent<Image>();
        infoBg.sprite = Chapter2UpgradeIcons.Bang();
        infoBg.color = Boom;
        infoBg.preserveAspect = true;
        infoBg.raycastTarget = true;
        var infoBtn = infoGo.GetComponent<Button>();
        infoBtn.targetGraphic = infoBg;
        infoBtn.transition = Selectable.Transition.None;
        infoBtn.navigation = new Navigation { mode = Navigation.Mode.None };
        infoBtn.onClick.AddListener(() => OnInfoClicked(captured));
        var infoLine = infoGo.GetComponent<Outline>();
        infoLine.enabled = false;
        var infoGlyph = MakeImage(infoGo.transform, "Bang", Boom);
        infoGlyph.enabled = false;
        infoGlyph.raycastTarget = false;
        var name = MakeText(go.transform, "Name", 18, Ink, TextAnchor.MiddleCenter);
        Place(name.rectTransform, 0.5f, 0.5f, 0.5f, 0.5f, 0f, 4f, CardW - 16f, 28f);
        name.fontStyle = FontStyle.Bold;
        var level = MakeText(go.transform, "Lv", 20, Boom, TextAnchor.MiddleCenter);
        Place(level.rectTransform, 0.5f, 0f, 0.5f, 0f, 0f, 38f, CardW - 16f, 26f);
        level.fontStyle = FontStyle.Bold;
        var value = MakeText(go.transform, "Val", 16, Ink, TextAnchor.MiddleCenter);
        Place(value.rectTransform, 0.5f, 0f, 0.5f, 0f, 0f, 12f, CardW - 12f, 24f);
        infoGo.transform.SetAsLastSibling();
        return new CardUi
        {
            go = go, bg = bg, line = line, flash = flash, index = idx,
            icon = icon, name = name, level = level, value = value,
            infoBtn = infoBtn, infoBg = infoBg, infoLine = infoLine, infoGlyph = infoGlyph
        };
    }

    void BuildHelp(Transform parent)
    {
        helpRoot = new GameObject("HelpRoot", typeof(RectTransform), typeof(Canvas), typeof(GraphicRaycaster));
        helpRoot.transform.SetParent(parent, false);
        Stretch(helpRoot.GetComponent<RectTransform>());
        var canvas = helpRoot.GetComponent<Canvas>();
        canvas.overrideSorting = true;
        canvas.sortingOrder = OverlaySort + 40;
        helpRoot.SetActive(false);

        helpDim = MakeImage(helpRoot.transform, "HelpDim", new Color(0.008f, 0.016f, 0.031f, 0.78f)).gameObject;
        Stretch(helpDim.GetComponent<RectTransform>());
        var dimImg = helpDim.GetComponent<Image>();
        dimImg.raycastTarget = true;
        var dimBtn = helpDim.AddComponent<Button>();
        dimBtn.transition = Selectable.Transition.None;
        dimBtn.onClick.AddListener(CloseHelp);

        helpCard = new GameObject("HelpCard", typeof(RectTransform), typeof(CanvasRenderer), typeof(Image), typeof(Outline)).GetComponent<RectTransform>();
        helpCard.SetParent(helpRoot.transform, false);
        helpCard.anchorMin = helpCard.anchorMax = helpCard.pivot = new Vector2(0.5f, 0.5f);
        helpCard.sizeDelta = new Vector2(460f, 440f);
        var cardImg = helpCard.GetComponent<Image>();
        cardImg.color = new Color(0.027f, 0.067f, 0.11f, 1f);
        cardImg.raycastTarget = true;
        var cardOl = helpCard.GetComponent<Outline>();
        cardOl.effectColor = new Color(Boom.r, Boom.g, Boom.b, 0.45f);
        cardOl.effectDistance = new Vector2(1.6f, -1.6f);

        helpIcon = MakeImage(helpCard, "Hico", Hot);
        Place(helpIcon.rectTransform, 0f, 1f, 0f, 1f, 22f, -18f, 40f, 40f);
        helpIcon.preserveAspect = true;
        helpIcon.raycastTarget = false;

        helpTitle = MakeText(helpCard, "Htitle", 22, Ink, TextAnchor.MiddleLeft);
        Place(helpTitle.rectTransform, 0f, 1f, 0f, 1f, 72f, -18f, 360f, 40f);
        helpTitle.fontStyle = FontStyle.Bold;

        helpBlurb = MakeText(helpCard, "Hblurb", 14, Muted, TextAnchor.UpperLeft);
        Place(helpBlurb.rectTransform, 0.5f, 1f, 0.5f, 1f, 0f, -64f, 416f, 56f);
        helpBlurb.horizontalOverflow = HorizontalWrapMode.Wrap;
        helpBlurb.verticalOverflow = VerticalWrapMode.Overflow;

        for (int i = 0; i < HelpRowCap; i++)
        {
            var row = new GameObject("Lv" + i, typeof(RectTransform), typeof(CanvasRenderer), typeof(Image));
            row.transform.SetParent(helpCard, false);
            Place(row.GetComponent<RectTransform>(), 0.5f, 1f, 0.5f, 1f, 0f, -126f - i * 52f, 416f, 48f);
            helpLvRow[i] = row;
            var bg = row.GetComponent<Image>();
            bg.color = new Color(1f, 1f, 1f, 0.06f);
            bg.raycastTarget = false;
            helpLvBg[i] = bg;
            var tag = MakeText(row.transform, "Tag", 13, Boom, TextAnchor.MiddleLeft);
            Place(tag.rectTransform, 0f, 0.5f, 0f, 0.5f, 12f, 0f, 48f, 40f);
            tag.fontStyle = FontStyle.Bold;
            helpLvTag[i] = tag;
            var body = MakeText(row.transform, "Body", 14, Ink, TextAnchor.MiddleLeft);
            Place(body.rectTransform, 0f, 0.5f, 0f, 0.5f, 64f, 0f, 340f, 46f);
            body.horizontalOverflow = HorizontalWrapMode.Wrap;
            body.verticalOverflow = VerticalWrapMode.Overflow;
            helpLvBody[i] = body;
        }

        helpOkBtn = MakeButton(helpCard, "Ok", Hot, ConfirmInk, 160f, true, out helpOkLabel);
        var okRt = helpOkBtn.GetComponent<RectTransform>();
        okRt.anchorMin = okRt.anchorMax = okRt.pivot = new Vector2(0.5f, 0f);
        okRt.anchoredPosition = new Vector2(0f, 18f);
        okRt.sizeDelta = new Vector2(160f, 44f);
        helpOkBtn.onClick.AddListener(CloseHelp);
    }

    void OpenHelp(int index)
    {
        helpKind = Mathf.Clamp(index, 0, Chapter2RunUpgrades.KindCount - 1);
        var kind = (Chapter2RunUpgrades.Kind)helpKind;
        int now = Chapter2RunUpgrades.Get(kind);
        Font titleFont = LocalizationManager.GetCurrentOsFont(22);
        Font bodyFont = LocalizationManager.GetCurrentOsFont(14);
        Font tagFont = LocalizationManager.GetCurrentOsFont(13);
        if (helpIcon != null)
            helpIcon.sprite = Chapter2UpgradeIcons.ForKind(kind);
        if (helpTitle != null)
        {
            if (titleFont != null) helpTitle.font = titleFont;
            helpTitle.text = Chapter2RunUpgrades.Name(kind);
        }
        if (helpBlurb != null)
        {
            if (bodyFont != null) helpBlurb.font = bodyFont;
            helpBlurb.text = Chapter2RunUpgrades.HelpBlurb(kind);
        }
        int rows = Chapter2RunUpgrades.MaxLevelOf(kind) + 1;
        if (helpCard != null)
            helpCard.sizeDelta = new Vector2(460f, rows >= 5 ? 530f : 480f);
        for (int i = 0; i < HelpRowCap; i++)
        {
            bool show = i < rows;
            if (helpLvRow[i] != null)
                helpLvRow[i].SetActive(show);
            if (!show)
                continue;
            bool nowRow = i == now;
            if (helpLvBg[i] != null)
                helpLvBg[i].color = nowRow
                    ? new Color(Hot.r, Hot.g, Hot.b, 0.16f)
                    : new Color(1f, 1f, 1f, 0.06f);
            if (helpLvTag[i] != null)
            {
                UiNumberFont.Apply(helpLvTag[i]);
                if (tagFont != null) helpLvTag[i].font = tagFont;
                helpLvTag[i].text = "L" + i;
                helpLvTag[i].color = nowRow ? Hot : Boom;
            }
            if (helpLvBody[i] != null)
            {
                if (bodyFont != null) helpLvBody[i].font = bodyFont;
                helpLvBody[i].text = Chapter2RunUpgrades.HelpLevel(kind, i);
                helpLvBody[i].color = Ink;
            }
        }
        if (helpOkLabel != null)
        {
            Font okFont = LocalizationManager.GetCurrentOsFont(18);
            if (okFont != null) helpOkLabel.font = okFont;
            helpOkLabel.text = Loc("Chapter2_UpgradeHelpOk", "知道了");
        }
        helpOpen = true;
        if (helpRoot != null)
        {
            helpRoot.SetActive(true);
            helpRoot.transform.SetAsLastSibling();
            if (helpCard != null)
            {
                helpCard.DOKill();
                helpCard.localScale = Vector3.one * 0.94f;
                helpCard.DOScale(1f, 0.2f).SetEase(Ease.OutCubic).SetUpdate(true);
            }
        }
        if (helpOkBtn != null)
            ButtonTabNavigator.Bind(helpOkBtn);
        PlaySelectSfx();
    }

    void CloseHelp()
    {
        if (!helpOpen && (helpRoot == null || !helpRoot.activeSelf))
            return;
        helpOpen = false;
        helpKind = -1;
        if (helpRoot != null)
            helpRoot.SetActive(false);
        if (confirmOpen)
        {
            bool can = Chapter2RunUpgrades.CanUpgrade(confirmKind);
            if (can)
                ButtonTabNavigator.Bind(upgradeBtn, cancelBtn);
            else
                ButtonTabNavigator.Bind(cancelBtn);
            FocusConfirm(can ? confirmBtnIndex : 0, playSfx: false);
        }
        else if (picked >= 0 && !busy && backBtn != null)
            ButtonTabNavigator.Bind(backBtn);
        else
            ButtonTabNavigator.Clear();
    }

    static Button MakeButton(Transform parent, string name, Color fill, Color ink, float width, bool primary, out Text label)
    {
        return MakeButton(parent, name, fill, ink, width, primary, out label, out _);
    }

    static Button MakeButton(Transform parent, string name, Color fill, Color ink, float width, bool primary, out Text label, out Image img)
    {
        var go = new GameObject(name, typeof(RectTransform), typeof(CanvasRenderer), typeof(Image), typeof(Button), typeof(LayoutElement));
        go.transform.SetParent(parent, false);
        var le = go.GetComponent<LayoutElement>();
        le.minHeight = 48f;
        le.preferredHeight = 48f;
        le.minWidth = width;
        le.preferredWidth = width;
        img = go.GetComponent<Image>();
        img.color = fill;
        var btn = go.GetComponent<Button>();
        btn.targetGraphic = img;
        btn.transition = Selectable.Transition.None;
        btn.navigation = new Navigation { mode = Navigation.Mode.None };
        label = MakeText(go.transform, "L", 18, ink, TextAnchor.MiddleCenter);
        Stretch(label.rectTransform);
        label.fontStyle = FontStyle.Bold;
        if (primary)
            DialogButtonVisual.BindPrimary(btn, img, label, fill, ink)?.WithStrongFocus();
        else
        {
            Outline ol = go.AddComponent<Outline>();
            ol.effectColor = new Color(1f, 1f, 1f, 0.18f);
            ol.effectDistance = new Vector2(1.2f, -1.2f);
            DialogButtonVisual.Bind(btn, img, label, fill,
                new Color(0.12f, 0.2f, 0.32f, 0.96f), ink, Color.white,
                ol, new Color(1f, 1f, 1f, 0.18f), Hot)?.WithStrongFocus();
        }
        return btn;
    }

    static bool PressedLeft()
    {
        return Input.GetKeyDown(KeyCode.LeftArrow)
            || Input.GetKeyDown(GameUtils.GetKeyForAction("roteleft"))
            || Input.GetKeyDown(GameUtils.GetKeyForAction("moveleft"));
    }

    static bool PressedRight()
    {
        return Input.GetKeyDown(KeyCode.RightArrow)
            || Input.GetKeyDown(GameUtils.GetKeyForAction("roteright"))
            || Input.GetKeyDown(GameUtils.GetKeyForAction("moveright"));
    }

    static void PlaySelectSfx()
    {
        try
        {
            if (MusicManager.Instance != null && MusicManager.Instance.musicMain != null)
                MusicManager.Instance.musicMain.ButtonHoverMusicPaused();
        }
        catch { /* ignore */ }
    }

    static void PlayConfirmSfx()
    {
        try { Chapter2UpgradeSfx.Play(); }
        catch { /* ignore */ }
    }

    static void EnsureEventSystem()
    {
        if (EventSystem.current != null)
            return;
        var es = new GameObject("EventSystem", typeof(EventSystem), typeof(StandaloneInputModule));
        DontDestroyOnLoad(es);
    }

    static string Loc(string key, string fallback)
    {
        string t = LocalizationManager.GetText(key);
        if (string.IsNullOrEmpty(t) || t == key) return fallback;
        return t;
    }

    static Image MakeImage(Transform parent, string name, Color color)
    {
        var go = new GameObject(name, typeof(RectTransform), typeof(CanvasRenderer), typeof(Image));
        go.transform.SetParent(parent, false);
        var img = go.GetComponent<Image>();
        img.color = color;
        img.sprite = WhitePx();
        img.raycastTarget = false;
        return img;
    }

    static Text MakeText(Transform parent, string name, int size, Color color, TextAnchor align)
    {
        var go = new GameObject(name, typeof(RectTransform), typeof(CanvasRenderer), typeof(Text));
        go.transform.SetParent(parent, false);
        var t = go.GetComponent<Text>();
        t.font = LocalizationManager.GetCurrentOsFont(size);
        t.fontSize = size;
        t.color = color;
        t.alignment = align;
        t.raycastTarget = false;
        t.horizontalOverflow = HorizontalWrapMode.Overflow;
        t.verticalOverflow = VerticalWrapMode.Overflow;
        return t;
    }

    static Sprite WhitePx()
    {
        if (whiteSprite != null) return whiteSprite;
        var tex = new Texture2D(1, 1, TextureFormat.RGBA32, false);
        tex.SetPixel(0, 0, Color.white);
        tex.Apply(false, true);
        whiteSprite = Sprite.Create(tex, new Rect(0f, 0f, 1f, 1f), new Vector2(0.5f, 0.5f), 100f);
        return whiteSprite;
    }

    static void Stretch(RectTransform rt)
    {
        rt.anchorMin = Vector2.zero;
        rt.anchorMax = Vector2.one;
        rt.offsetMin = Vector2.zero;
        rt.offsetMax = Vector2.zero;
    }

    static void Place(RectTransform rt, float ax, float ay, float px, float py, float x, float y, float w, float h)
    {
        rt.anchorMin = new Vector2(ax, ay);
        rt.anchorMax = new Vector2(ax, ay);
        rt.pivot = new Vector2(px, py);
        rt.anchoredPosition = new Vector2(x, y);
        rt.sizeDelta = new Vector2(w, h);
    }
}
