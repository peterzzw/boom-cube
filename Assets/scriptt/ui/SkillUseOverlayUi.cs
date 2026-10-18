// SPDX-License-Identifier: MIT
// Copyright (c) 2026 boom-cube contributors
using System.Collections;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;
using UnityEngine.InputSystem;
using System.Collections.Generic;

/// <summary>
/// 游戏中 Tab 或点左下技能数量：暂停（含音乐音效），半透明蒙层，半屏宽技能列表。
/// 左右先在可见卡之间高亮；选到视口外才整排挪一格，把藏着的卡滑出来。
/// 无剩余技能时不蒙层，只在屏幕中间偏上弹出「无技能可用」并在 1 秒内渐隐。
/// 左右选择、Enter 或点击卡片用掉一个；蒙层打开后再按 Tab / 点空白关闭且不消耗。
/// 下落件已经带着技能时再按 Tab：该技能回到选择栏并默认选中，可改选别的，再按 Tab 则不用任何技能。
/// </summary>
public class SkillUseOverlayUi : MonoBehaviour
{
    public static SkillUseOverlayUi Instance { get; private set; }

    public static bool IsOpen => Instance != null && Instance.open;

    const int OverlaySort = 5900;
    const int HudSort = 520;
    const float CardW = 200f;
    const float CardH = 140f;
    const float CardGap = 24f;
    const float PanelPadX = 22f;
    const float PanelPadY = 20f;
    const float PanelY = 40f;
    const float SlideSec = 0.2f;
    static float CardStep => CardW + CardGap;
    static float PanelH => CardH + PanelPadY * 2f;

    static readonly Color Boom = new Color(0f, 0.941f, 1f, 1f);
    static readonly Color Hot = new Color(1f, 0.922f, 0.016f, 1f);
    static readonly Color Ink = new Color(0.918f, 0.965f, 1f, 1f);
    static readonly Color Muted = new Color(0.745f, 0.843f, 0.922f, 0.62f);
    static readonly Color Fill = new Color(0.024f, 0.055f, 0.094f, 0.92f);
    static readonly Color Dim = new Color(0.008f, 0.016f, 0.031f, 0.72f);
    static readonly Color PanelFill = new Color(0.016f, 0.038f, 0.068f, 0.94f);

    Canvas overlayCanvas;
    Canvas hudCanvas;
    RectTransform listPanel;
    RectTransform rowRt;
    RectTransform cardViewport;
    Coroutine slideCo;
    Text hintSwitch;
    Text hintConfirm;
    Text hintCancel;
    GameObject overlayRoot;
    GameObject hudRoot;
    Image hudIcon;
    Text hudCount;
    CanvasGroup emptyToastGroup;
    Text emptyToastText;
    Coroutine emptyToastCo;
    static Sprite whiteSprite;
    readonly List<CardUi> cards = new List<CardUi>();
    readonly List<SkillLoadout.StackedSkill> stackedRemaining = new List<SkillLoadout.StackedSkill>();

    bool open;
    int selected;
    int windowStart;
    int savedUpdateFlag = 1;
    float savedTimeScale = 1f;
    bool savedListenerPause;

    struct CardUi
    {
        public GameObject go;
        public Image bg;
        public Outline line;
        public Image icon;
        public Image frame;
        public Text index;
        public Text name;
        public Image qtyBg;
        public Text qtyLabel;
    }

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
    static void Boot()
    {
        if (Instance != null) return;
        var go = new GameObject(nameof(SkillUseOverlayUi));
        DontDestroyOnLoad(go);
        go.AddComponent<SkillUseOverlayUi>();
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
        SkillLoadout.OnRemainingChanged += RefreshHud;
    }

    void OnDestroy()
    {
        SkillLoadout.OnRemainingChanged -= RefreshHud;
        if (emptyToastCo != null)
            StopCoroutine(emptyToastCo);
        if (Instance == this) Instance = null;
        if (open)
            ApplyResume();
    }

    void Update()
    {
        if (hudRoot != null && hudRoot.activeSelf)
            hudRoot.SetActive(false);

        if (open)
        {
            if (PressedTab())
                Close();
            else if (PressedLeft())
                MoveSelect(-1);
            else if (PressedRight())
                MoveSelect(1);
            else if (Input.GetKeyDown(KeyCode.Return) || Input.GetKeyDown(KeyCode.KeypadEnter))
                ConfirmUse();
            return;
        }

        if (!PressedTab())
            return;
        TryOpen();
    }

    public static void ForceClose()
    {
        if (Instance != null && Instance.open)
            Instance.Close();
    }

    /// <summary>左下技能数量点击：与 Tab 同一套打开逻辑。</summary>
    public static void TryOpenFromHud()
    {
        if (Instance == null)
            return;
        Instance.TryOpen();
    }

    void TryOpen()
    {
        if (open)
            return;
        if (SkillLoadout.MaxPicks <= 0)
            return;
        if (!CanInteract())
            return;
        int prefer = -1;
        if (PlayerController.Instance != null
            && PlayerController.Instance.TryReleaseArmedSkill(out int armed))
        {
            SkillLoadout.ReturnConsumed(armed);
            prefer = armed;
        }
        if (SkillLoadout.RemainingCount <= 0)
        {
            if (LevelScorePanel.Instance != null && LevelScorePanel.Instance.gameObject.activeInHierarchy)
                LevelScorePanel.PingNoSkill();
            else if (IsGameplayContext())
                ShowToast("SkillUse_NoneLeft", "无技能可用");
            return;
        }
        Open(prefer);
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

    bool CanInteract()
    {
        if (Level2ClearHintUi.IsVisible)
            return false;
        if (Level2KeysIntroUi.IsBlocking)
            return false;
        if (Level2StageReveal.IsBlocking)
            return false;
        if (Level3RotateUnlock.IsBlocking)
            return false;
        if (InGameKeyBindPopupUi.IsOpen)
            return false;
        if (Level5ExpertDemoUi.IsOpen)
            return false;
        if (Chapter2GoldRecycleIntroUi.IsVisible)
            return false;
        if (Chapter3IntroUi.IsVisible)
            return false;
        if (DemoExperienceEndUi.IsVisible)
            return false;
        if (HouseSupplyUi.IsOpen)
            return false;
        if (PauseMenuUi.IsOpen)
            return false;
        if (Chapter2UpgradeUi.IsOpen)
            return false;
        if (Chapter2SectionComplete.IsOpen)
            return false;
        if (SkillPickPageUi.IsVisible)
            return false;
        if (HtmlStyleLevelSelect.Instance != null && HtmlStyleLevelSelect.Instance.IsOpen)
            return false;
        if (StatusContant.FLAG == 2 || StatusContant.GAMESTATUS != 1)
            return false;
        if (StatusContant.UPDATEFLAG == 2)
            return false;
        if (FakeLoadingBarManager.IsBlockingGameplay)
            return false;
        if (Level1.IsTutorialFlowActive || Level1.IsClearTutorialRunning)
            return false;
        if (!IsGameplayContext())
            return false;
        return true;
    }

    static void EnsureEventSystem()
    {
        if (EventSystem.current != null)
            return;
        var es = new GameObject("EventSystem", typeof(EventSystem), typeof(StandaloneInputModule));
        Object.DontDestroyOnLoad(es);
    }

    static bool IsGameplayContext()
    {
        if (UIManager.Instance == null)
            return StatusContant.UPDATEFLAG == 1;
        if (PanelOn("main") || PanelOn("level") || PanelOn("ready") || PanelOn("pause"))
            return false;
        return true;
    }

    static bool PanelOn(string key)
    {
        var p = UIManager.Instance.GetPanel(key);
        return p != null && p.activeInHierarchy;
    }

    void Open(int preferSkill = -1)
    {
        int n = SkillLoadout.RemainingCount;
        if (n <= 0) return;

        EnsureEventSystem();
        savedUpdateFlag = StatusContant.UPDATEFLAG;
        savedTimeScale = Time.timeScale;
        savedListenerPause = AudioListener.pause;

        StatusContant.UPDATEFLAG = 2;
        Time.timeScale = 0f;
        AudioListener.pause = true;
        try
        {
            if (MusicManager.Instance != null && MusicManager.Instance.musicMain != null)
                MusicManager.Instance.musicMain.PauseGame();
        }
        catch { /* ignore */ }
        try { AtmosphereProxy.PauseAllStems(); } catch { /* ignore */ }

        selected = 0;
        windowStart = 0;
        if (preferSkill >= 0)
        {
            SkillLoadout.FillStacked(SkillLoadout.Remaining, 0, stackedRemaining);
            for (int i = 0; i < stackedRemaining.Count; i++)
            {
                if (stackedRemaining[i].skill != preferSkill)
                    continue;
                selected = i;
                break;
            }
        }
        overlayRoot.SetActive(true);
        Canvas.ForceUpdateCanvases();
        RebuildCards();
        RefreshHints();
        open = true;
    }

    void ConfirmUse()
    {
        if (!open) return;
        int n = SkillLoadout.RemainingCount;
        if (n <= 0)
        {
            Close();
            return;
        }
        SkillLoadout.FillStacked(SkillLoadout.Remaining, 0, stackedRemaining);
        if (stackedRemaining.Count == 0)
        {
            Close();
            return;
        }
        selected = Mathf.Clamp(selected, 0, stackedRemaining.Count - 1);
        int skill = stackedRemaining[selected].skill;
        PlayConfirmSfx();
        SkillLoadout.TryConsumeOneRemaining(skill);
        Close(keepSmartFillPreview: skill == SmartFillFace.SkillIndex);
        if (PlayerController.Instance != null)
            PlayerController.Instance.ApplySkillFromLoadout(skill);
        AnalyticsManager.Instance?.NotifySkillUse(skill, selected + 1);
    }

    void Close(bool keepSmartFillPreview = false)
    {
        if (!open) return;
        open = false;
        if (slideCo != null)
        {
            StopCoroutine(slideCo);
            slideCo = null;
        }
        if (overlayRoot != null)
            overlayRoot.SetActive(false);
        if (!keepSmartFillPreview)
            SmartFillFace.SetSelectPreview(false, null);
        ApplyResume();
        RefreshHud();
        if (PlayerController.Instance != null)
            PlayerController.Instance.SuppressDropUntilKeyRelease();
    }

    void ApplyResume()
    {
        StatusContant.UPDATEFLAG = savedUpdateFlag == 2 ? 1 : savedUpdateFlag;
        Time.timeScale = savedTimeScale <= 0.001f ? 1f : savedTimeScale;
        AudioListener.pause = savedListenerPause;
        try
        {
            if (MusicManager.Instance != null && MusicManager.Instance.musicMain != null)
                MusicManager.Instance.musicMain.ResumeGame();
        }
        catch { /* ignore */ }
        try { AtmosphereProxy.UnpauseAllStems(); } catch { /* ignore */ }
        AudioListener.pause = false;
    }

    void MoveSelect(int delta)
    {
        SkillLoadout.FillStacked(SkillLoadout.Remaining, 0, stackedRemaining);
        int n = stackedRemaining.Count;
        if (n <= 0) return;
        int old = selected;
        selected = (selected + delta + n) % n;
        RefreshCardVisuals();
        PlaySelectSfx();
        bool wrap = n > 1 && Mathf.Abs(selected - old) > 1;
        RevealSelected(!wrap);
    }

    void RebuildCards()
    {
        SkillLoadout.FillStacked(SkillLoadout.Remaining, 0, stackedRemaining);
        int n = stackedRemaining.Count;
        EnsureCards(n);
        float total = n <= 0 ? CardW : n * CardW + Mathf.Max(0, n - 1) * CardGap;
        if (rowRt != null)
        {
            rowRt.localScale = Vector3.one;
            rowRt.sizeDelta = new Vector2(Mathf.Max(CardW, total), CardH);
        }
        for (int i = 0; i < cards.Count; i++)
        {
            bool on = i < n;
            cards[i].go.SetActive(on);
            if (!on) continue;
            var rt = cards[i].go.GetComponent<RectTransform>();
            rt.anchorMin = rt.anchorMax = rt.pivot = new Vector2(0f, 0.5f);
            rt.anchoredPosition = new Vector2(i * CardStep, 0f);
            rt.sizeDelta = new Vector2(CardW, CardH);
            int skill = stackedRemaining[i].skill;
            int qty = stackedRemaining[i].count;
            cards[i].index.text = (i + 1).ToString("00");
            cards[i].name.text = SkillCatalog.GetName(skill);
            SkillMarkArt.Bind(cards[i].icon, cards[i].frame, skill, 1f);
            SkillMarkArt.BindQty(cards[i].qtyBg, cards[i].qtyLabel, qty);
        }
        RefreshCardVisuals();
        RevealSelected(false);
    }

    float ViewportW()
    {
        if (cardViewport != null && cardViewport.rect.width > 1f)
            return cardViewport.rect.width;
        if (listPanel != null && listPanel.rect.width > 1f)
            return Mathf.Max(CardW, listPanel.rect.width - PanelPadX * 2f);
        return 1920f * 0.5f - PanelPadX * 2f;
    }

    int FullVisibleCount()
    {
        float w = ViewportW();
        int k = Mathf.FloorToInt((w - CardW) / CardStep) + 1;
        return Mathf.Max(1, k);
    }

    void RevealSelected(bool animate)
    {
        int n = stackedRemaining.Count;
        int vis = Mathf.Min(FullVisibleCount(), Mathf.Max(1, n));
        int oldStart = windowStart;
        if (n <= vis)
            windowStart = 0;
        else
        {
            if (selected < windowStart)
                windowStart = selected;
            else if (selected > windowStart + vis - 1)
                windowStart = selected - vis + 1;
            windowStart = Mathf.Clamp(windowStart, 0, n - vis);
        }
        ApplyWindow(animate && windowStart != oldStart);
    }

    void ApplyWindow(bool animate)
    {
        if (rowRt == null)
            return;
        float x = -windowStart * CardStep;
        if (slideCo != null)
        {
            StopCoroutine(slideCo);
            slideCo = null;
        }
        if (!animate || overlayRoot == null || !overlayRoot.activeInHierarchy)
        {
            rowRt.anchoredPosition = new Vector2(x, 0f);
            return;
        }
        slideCo = StartCoroutine(SlideRow(x));
    }

    IEnumerator SlideRow(float x)
    {
        Vector2 from = rowRt.anchoredPosition;
        Vector2 to = new Vector2(x, 0f);
        float dist = Mathf.Abs(to.x - from.x);
        float dur = dist < 1f ? 0f : SlideSec;
        float t = 0f;
        while (t < dur && rowRt != null)
        {
            t += Time.unscaledDeltaTime;
            float k = Mathf.SmoothStep(0f, 1f, Mathf.Clamp01(t / dur));
            rowRt.anchoredPosition = Vector2.LerpUnclamped(from, to, k);
            yield return null;
        }
        if (rowRt != null)
            rowRt.anchoredPosition = to;
        slideCo = null;
    }

    void EnsureCards(int n)
    {
        if (rowRt == null) return;
        while (cards.Count < n)
            cards.Add(MakeCard(rowRt, cards.Count));
    }

    void RefreshCardVisuals()
    {
        Font nameFont = LocalizationManager.GetCurrentOsFont(18);
        int n = Mathf.Min(stackedRemaining.Count, cards.Count);
        for (int i = 0; i < n; i++)
        {
            bool sel = i == selected;
            cards[i].bg.color = sel ? new Color(Hot.r, Hot.g, Hot.b, 0.16f) : Fill;
            if (cards[i].line != null)
                cards[i].line.effectColor = sel ? Hot : new Color(Boom.r, Boom.g, Boom.b, 0.55f);
            UiNumberFont.Apply(cards[i].index);
            if (nameFont != null) cards[i].name.font = nameFont;
            cards[i].index.color = sel ? Hot : Boom;
            cards[i].name.color = sel ? Hot : Ink;
        }
        RefreshSmartFillPreview();
    }

    void RefreshSmartFillPreview()
    {
        bool pulse = false;
        if (open && stackedRemaining.Count > 0)
        {
            int i = Mathf.Clamp(selected, 0, stackedRemaining.Count - 1);
            pulse = stackedRemaining[i].skill == SmartFillFace.SkillIndex;
        }
        IList<GameObject> cubes = PlayerController.Instance != null ? PlayerController.Instance.clones : null;
        SmartFillFace.SetSelectPreview(pulse, cubes);
    }

    void RefreshHints()
    {
        Font f = LocalizationManager.GetCurrentOsFont(22);
        string left = KeyGlyph("roteleft");
        string right = KeyGlyph("roteright");
        string switchTpl = LocalizationManager.GetText("SkillUse_HintSwitch");
        if (string.IsNullOrEmpty(switchTpl) || switchTpl == "SkillUse_HintSwitch")
            switchTpl = "按 {0}  {1}  键切换";
        string confirmTpl = LocalizationManager.GetText("SkillUse_HintConfirm");
        if (string.IsNullOrEmpty(confirmTpl) || confirmTpl == "SkillUse_HintConfirm")
            confirmTpl = "选择好之后按 {0} 确认使用";
        string cancelTpl = LocalizationManager.GetText("SkillUse_HintCancel");
        if (string.IsNullOrEmpty(cancelTpl) || cancelTpl == "SkillUse_HintCancel")
            cancelTpl = "再按 {0} 关闭，不使用技能";

        if (hintSwitch != null)
        {
            if (f != null) hintSwitch.font = f;
            hintSwitch.text = string.Format(switchTpl, MarkKey(left), MarkKey(right));
        }
        if (hintConfirm != null)
        {
            if (f != null) hintConfirm.font = f;
            hintConfirm.text = string.Format(confirmTpl, MarkKey("Enter"));
        }
        if (hintCancel != null)
        {
            if (f != null) hintCancel.font = f;
            hintCancel.text = string.Format(cancelTpl, MarkKey("Tab"));
        }
    }

    static string KeyGlyph(string action)
    {
        string saved = PlayerPrefs.GetString("KeyBind_" + action, "");
        if (!string.IsNullOrEmpty(saved))
            return saved;
        KeyCode key = GameUtils.GetDefaultKeyForAction(action);
        if (key == KeyCode.None)
            key = action == "roteleft" ? KeyCode.LeftArrow : KeyCode.RightArrow;
        return TextBlinkTMP.ToSymbol(key);
    }

    static string MarkKey(string glyph)
    {
        return "<color=#FFEB04><b><size=26>" + glyph + "</size></b></color>";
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
        try
        {
            if (MusicManager.Instance != null && MusicManager.Instance.musicMain != null)
                MusicManager.Instance.musicMain.PlayKill3Mp3();
        }
        catch { /* ignore */ }
    }

    void RefreshHudVisible()
    {
        if (hudRoot == null) return;
        bool show = IsGameplayContext()
            && StatusContant.FLAG == 1
            && !EndlessMode.Active
            && SkillLoadout.MaxPicks > 0
            && !SkillPickPageUi.IsVisible
            && !FakeLoadingBarManager.IsBlockingGameplay;
        if (hudRoot.activeSelf != show)
            hudRoot.SetActive(show);
        if (show)
            RefreshHud();
    }

    void RefreshHud()
    {
        if (hudCount == null) return;
        Font f = LocalizationManager.GetCurrentOsFont(28);
        if (f != null) hudCount.font = f;
        hudCount.text = SkillLoadout.RemainingCount.ToString();
        hudCount.color = Hot;
    }

    void ShowEmptyToast()
    {
        ShowToast("SkillUse_NoneLeft", "无技能可用");
    }

    void ShowToast(string locKey, string fallback)
    {
        EnsureEmptyToast();
        if (emptyToastGroup == null || emptyToastText == null)
            return;

        string msg = LocalizationManager.GetText(locKey);
        if (string.IsNullOrEmpty(msg) || msg == locKey)
            msg = fallback;
        emptyToastText.text = msg;
        Font f = LocalizationManager.GetCurrentOsFont(28);
        if (f == null)
            f = Resources.GetBuiltinResource<Font>("Arial.ttf");
        if (f != null)
            emptyToastText.font = f;

        if (emptyToastCo != null)
            StopCoroutine(emptyToastCo);
        emptyToastGroup.gameObject.SetActive(true);
        emptyToastGroup.alpha = 1f;
        try { MainManager.PlayDonotMp3(); } catch { /* donot.mp3 未就绪时仍出提示 */ }
        emptyToastCo = StartCoroutine(FadeEmptyToast());
    }

    IEnumerator FadeEmptyToast()
    {
        float t = 0f;
        while (t < 1f && emptyToastGroup != null)
        {
            t += Time.unscaledDeltaTime;
            emptyToastGroup.alpha = Mathf.Clamp01(1f - t);
            yield return null;
        }
        if (emptyToastGroup != null)
        {
            emptyToastGroup.alpha = 0f;
            emptyToastGroup.gameObject.SetActive(false);
        }
        emptyToastCo = null;
    }

    void Build()
    {
        BuildHud();
        BuildOverlay();
        BuildEmptyToast();
        hudRoot.SetActive(false);
        overlayRoot.SetActive(false);
    }

    void EnsureEmptyToast()
    {
        if (emptyToastGroup != null && emptyToastText != null)
            return;
        BuildEmptyToast();
    }

    void BuildEmptyToast()
    {
        if (emptyToastGroup != null)
        {
            Transform canvasTf = emptyToastGroup.transform.parent;
            if (canvasTf != null)
                Destroy(canvasTf.gameObject);
            emptyToastGroup = null;
            emptyToastText = null;
        }

        var go = new GameObject("SkillEmptyToast", typeof(RectTransform), typeof(Canvas), typeof(CanvasScaler));
        go.transform.SetParent(transform, false);
        var canvas = go.GetComponent<Canvas>();
        canvas.renderMode = RenderMode.ScreenSpaceOverlay;
        canvas.overrideSorting = true;
        canvas.sortingOrder = OverlaySort + 20;
        var scaler = go.GetComponent<CanvasScaler>();
        scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
        scaler.referenceResolution = new Vector2(1920, 1080);
        scaler.matchWidthOrHeight = 0.5f;

        var card = new GameObject("Card", typeof(RectTransform), typeof(CanvasRenderer), typeof(Image), typeof(CanvasGroup));
        card.transform.SetParent(go.transform, false);
        Place(card.GetComponent<RectTransform>(), 0.5f, 0.5f, 0.5f, 0.5f, 0f, 180f, 460f, 96f);
        var img = card.GetComponent<Image>();
        img.sprite = GetWhiteSprite();
        img.type = Image.Type.Simple;
        img.color = new Color(0.06f, 0.08f, 0.16f, 0.94f);
        img.raycastTarget = false;
        var line = card.AddComponent<Outline>();
        line.effectColor = new Color(0.45f, 0.92f, 1f, 1f);
        line.effectDistance = new Vector2(2f, -2f);

        emptyToastGroup = card.GetComponent<CanvasGroup>();
        emptyToastGroup.alpha = 0f;
        emptyToastGroup.blocksRaycasts = false;
        emptyToastGroup.interactable = false;

        emptyToastText = MakeText(card.transform, "T", 28, Color.white, TextAnchor.MiddleCenter);
        Stretch(emptyToastText.rectTransform);
        emptyToastText.fontStyle = FontStyle.Bold;
        emptyToastText.text = "无技能可用";
        var textOl = emptyToastText.gameObject.AddComponent<Outline>();
        textOl.effectColor = new Color(0f, 0f, 0f, 0.7f);
        textOl.effectDistance = new Vector2(1.4f, -1.4f);
        card.SetActive(false);
    }

    static Sprite GetWhiteSprite()
    {
        if (whiteSprite != null)
            return whiteSprite;
        var tex = new Texture2D(1, 1, TextureFormat.RGBA32, false);
        tex.SetPixel(0, 0, Color.white);
        tex.Apply(false, true);
        whiteSprite = Sprite.Create(tex, new Rect(0f, 0f, 1f, 1f), new Vector2(0.5f, 0.5f), 100f);
        return whiteSprite;
    }

    void BuildHud()
    {
        var go = new GameObject("SkillRemainHud", typeof(RectTransform), typeof(Canvas), typeof(CanvasScaler), typeof(GraphicRaycaster));
        go.transform.SetParent(transform, false);
        hudCanvas = go.GetComponent<Canvas>();
        hudCanvas.renderMode = RenderMode.ScreenSpaceOverlay;
        hudCanvas.sortingOrder = HudSort;
        var scaler = go.GetComponent<CanvasScaler>();
        scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
        scaler.referenceResolution = new Vector2(1920, 1080);
        scaler.matchWidthOrHeight = 0.5f;

        hudRoot = new GameObject("Hud", typeof(RectTransform));
        hudRoot.transform.SetParent(go.transform, false);
        var rt = hudRoot.GetComponent<RectTransform>();
        rt.anchorMin = rt.anchorMax = rt.pivot = new Vector2(0f, 0f);
        rt.anchoredPosition = new Vector2(28f, 28f);
        rt.sizeDelta = new Vector2(160f, 56f);

        hudIcon = MakeImage(hudRoot.transform, "Icon", Boom);
        var ir = hudIcon.rectTransform;
        ir.anchorMin = ir.anchorMax = ir.pivot = new Vector2(0f, 0.5f);
        ir.anchoredPosition = new Vector2(0f, 0f);
        ir.sizeDelta = new Vector2(48f, 48f);
        var iol = hudIcon.gameObject.AddComponent<Outline>();
        iol.effectColor = Hot;
        iol.effectDistance = new Vector2(1.4f, -1.4f);

        var glyph = MakeText(hudIcon.transform, "G", 22, Hot, TextAnchor.MiddleCenter);
        Stretch(glyph.rectTransform);
        glyph.text = "S";
        glyph.fontStyle = FontStyle.Bold;

        hudCount = MakeText(hudRoot.transform, "N", 32, Hot, TextAnchor.MiddleLeft);
        var nr = hudCount.rectTransform;
        nr.anchorMin = new Vector2(0f, 0f);
        nr.anchorMax = new Vector2(1f, 1f);
        nr.offsetMin = new Vector2(58f, 0f);
        nr.offsetMax = Vector2.zero;
        hudCount.fontStyle = FontStyle.Bold;
        hudCount.text = "0";
    }

    void BuildOverlay()
    {
        var go = new GameObject("SkillUseOverlay", typeof(RectTransform), typeof(Canvas), typeof(CanvasScaler), typeof(GraphicRaycaster));
        go.transform.SetParent(transform, false);
        overlayCanvas = go.GetComponent<Canvas>();
        overlayCanvas.renderMode = RenderMode.ScreenSpaceOverlay;
        overlayCanvas.sortingOrder = OverlaySort;
        var scaler = go.GetComponent<CanvasScaler>();
        scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
        scaler.referenceResolution = new Vector2(1920, 1080);
        scaler.matchWidthOrHeight = 0.5f;
        overlayRoot = go;

        var dimGo = new GameObject("Dim", typeof(RectTransform), typeof(CanvasRenderer), typeof(Image), typeof(Button));
        dimGo.transform.SetParent(go.transform, false);
        Stretch(dimGo.GetComponent<RectTransform>());
        var dim = dimGo.GetComponent<Image>();
        dim.color = Dim;
        dim.raycastTarget = true;
        var dimBtn = dimGo.GetComponent<Button>();
        dimBtn.transition = Selectable.Transition.None;
        dimBtn.navigation = new Navigation { mode = Navigation.Mode.None };
        dimBtn.onClick.AddListener(() => Close());

        var panelGo = new GameObject("ListPanel", typeof(RectTransform), typeof(CanvasRenderer), typeof(Image), typeof(Outline));
        panelGo.transform.SetParent(go.transform, false);
        listPanel = panelGo.GetComponent<RectTransform>();
        listPanel.anchorMin = new Vector2(0.25f, 0.5f);
        listPanel.anchorMax = new Vector2(0.75f, 0.5f);
        listPanel.pivot = new Vector2(0.5f, 0.5f);
        listPanel.anchoredPosition = new Vector2(0f, PanelY);
        listPanel.sizeDelta = new Vector2(0f, PanelH);
        var panelImg = panelGo.GetComponent<Image>();
        panelImg.color = PanelFill;
        panelImg.raycastTarget = true;
        var panelLine = panelGo.GetComponent<Outline>();
        panelLine.effectColor = new Color(Boom.r, Boom.g, Boom.b, 0.42f);
        panelLine.effectDistance = new Vector2(1.4f, -1.4f);

        var viewGo = new GameObject("CardView", typeof(RectTransform), typeof(CanvasRenderer), typeof(Image), typeof(RectMask2D));
        viewGo.transform.SetParent(panelGo.transform, false);
        cardViewport = viewGo.GetComponent<RectTransform>();
        cardViewport.anchorMin = Vector2.zero;
        cardViewport.anchorMax = Vector2.one;
        cardViewport.pivot = new Vector2(0.5f, 0.5f);
        cardViewport.offsetMin = new Vector2(PanelPadX, PanelPadY);
        cardViewport.offsetMax = new Vector2(-PanelPadX, -PanelPadY);
        var viewImg = viewGo.GetComponent<Image>();
        viewImg.color = new Color(0f, 0f, 0f, 0.001f);
        viewImg.raycastTarget = true;

        rowRt = new GameObject("Row", typeof(RectTransform)).GetComponent<RectTransform>();
        rowRt.SetParent(viewGo.transform, false);
        rowRt.anchorMin = new Vector2(0f, 0.5f);
        rowRt.anchorMax = new Vector2(0f, 0.5f);
        rowRt.pivot = new Vector2(0f, 0.5f);
        rowRt.anchoredPosition = Vector2.zero;
        rowRt.sizeDelta = new Vector2(CardW, CardH);

        float hintTop = PanelY - PanelH * 0.5f - 28f;
        hintSwitch = MakeText(go.transform, "HintSwitch", 22, Muted, TextAnchor.MiddleCenter);
        Place(hintSwitch.rectTransform, 0.5f, 0.5f, 0.5f, 0.5f, 0f, hintTop, 900f, 32f);
        hintSwitch.supportRichText = true;
        hintSwitch.horizontalOverflow = HorizontalWrapMode.Overflow;

        hintConfirm = MakeText(go.transform, "HintConfirm", 22, Muted, TextAnchor.MiddleCenter);
        Place(hintConfirm.rectTransform, 0.5f, 0.5f, 0.5f, 0.5f, 0f, hintTop - 32f, 900f, 32f);
        hintConfirm.supportRichText = true;
        hintConfirm.horizontalOverflow = HorizontalWrapMode.Overflow;

        hintCancel = MakeText(go.transform, "HintCancel", 22, Muted, TextAnchor.MiddleCenter);
        Place(hintCancel.rectTransform, 0.5f, 0.5f, 0.5f, 0.5f, 0f, hintTop - 64f, 900f, 32f);
        hintCancel.supportRichText = true;
        hintCancel.horizontalOverflow = HorizontalWrapMode.Overflow;
    }

    CardUi MakeCard(Transform parent, int i)
    {
        var go = new GameObject("Card" + i, typeof(RectTransform), typeof(CanvasRenderer), typeof(Image), typeof(Button));
        go.transform.SetParent(parent, false);
        var rt = go.GetComponent<RectTransform>();
        rt.anchorMin = rt.anchorMax = rt.pivot = new Vector2(0f, 0.5f);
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

        var idx = MakeText(go.transform, "No", 16, Boom, TextAnchor.UpperLeft);
        Place(idx.rectTransform, 0f, 1f, 0f, 1f, 12f, -10f, 80f, 24f);
        SkillMarkArt.AttachUi(go.transform, out Image icon, out Image frame, 0.5f, 1f, 0.5f, 1f, 0f, -12f, 72f, 0f);
        SkillMarkArt.AttachQtyBadge(icon.transform, out Image qtyBg, out Text qtyLabel, 24f);
        var name = MakeText(go.transform, "Name", 18, Ink, TextAnchor.MiddleCenter);
        Place(name.rectTransform, 0.5f, 0f, 0.5f, 0f, 0f, 10f, CardW - 16f, 36f);
        name.fontStyle = FontStyle.Bold;
        name.horizontalOverflow = HorizontalWrapMode.Wrap;
        name.verticalOverflow = VerticalWrapMode.Overflow;

        return new CardUi { go = go, bg = bg, line = line, icon = icon, frame = frame, index = idx, name = name, qtyBg = qtyBg, qtyLabel = qtyLabel };
    }

    void OnCardClicked(int i)
    {
        if (!open)
            return;
        int n = stackedRemaining.Count;
        if (n <= 0)
            return;
        selected = Mathf.Clamp(i, 0, n - 1);
        RefreshCardVisuals();
        ConfirmUse();
    }

    static Image MakeImage(Transform parent, string name, Color color)
    {
        var go = new GameObject(name, typeof(RectTransform), typeof(CanvasRenderer), typeof(Image));
        go.transform.SetParent(parent, false);
        var img = go.GetComponent<Image>();
        img.color = color;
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
