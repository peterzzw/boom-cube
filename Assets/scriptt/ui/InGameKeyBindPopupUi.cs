// SPDX-License-Identifier: MIT
using System.Collections.Generic;
using DG.Tweening;
using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

/// <summary>
/// 局内改键弹窗：蒙在当前画面上，暂停游戏，确定后继续。
/// </summary>
public class InGameKeyBindPopupUi : MonoBehaviour
{
    public static InGameKeyBindPopupUi Instance { get; private set; }
    public static bool IsOpen => Instance != null && Instance.open;

    const int CanvasSort = 30100;
    const string OrbitronResource = "Fonts/Orbitron SDF";
    const float RowH = 38f;
    const float RowGap = 3f;
    const float ListPad = 12f;
    const float BoardW = 640f;

    static readonly Color Ink = new Color(0.910f, 0.969f, 1f, 1f);
    static readonly Color Muted = new Color(0.420f, 0.518f, 0.600f, 1f);
    static readonly Color Cyan = new Color(0f, 0.941f, 1f, 1f);
    static readonly Color Yellow = new Color(1f, 0.922f, 0.016f, 1f);
    static readonly Color Line = new Color(0f, 0.941f, 1f, 0.22f);
    static readonly Color Dim = new Color(0.008f, 0.016f, 0.039f, 0.78f);
    static readonly Color Card = new Color(0.016f, 0.028f, 0.048f, 0.96f);

    static readonly (string action, string locKey, string fallback)[] Actions =
    {
        ("moveforward", "Info_MoveForward", "向前"),
        ("movebackward", "Info_MoveBackward", "向后"),
        ("moveleft", "Info_MoveLeft", "左移动"),
        ("moveright", "Info_MoveRight", "右移动"),
        ("roteleft", "Info_RotateLeft", "左旋转"),
        ("roteright", "Info_RotateRight", "右旋转"),
        ("lookup", "Info_LookUp", "仰视"),
        ("lookdown", "Info_LookDown", "俯视"),
        ("fastdrop", "Info_FastDrop", "极速下落"),
        ("fastdrop_enter", "Info_AccelDrop", "加速下落"),
        ("shapeswitch", "Info_ShapeSwitch", "形状切换"),
        ("shapeswitchback", "Info_ShapeSwitchBack", "逆向切换"),
        ("holdzoom", "Info_HoldZoom", "放大镜头"),
    };

    Canvas canvas;
    CanvasGroup group;
    TextMeshProUGUI titleTmp;
    TextMeshProUGUI hintTmp;
    TextMeshProUGUI resetTmp;
    TextMeshProUGUI okTmp;
    readonly List<BindRow> rows = new List<BindRow>();
    int waitingIndex = -1;
    float listenAfter;
    float blinkT;
    bool open;
    bool frozen;
    int savedUpdateFlag = 1;
    float savedTimeScale = 1f;
    bool savedListenerPause;
    bool savedNavEvents;

    struct BindRow
    {
        public string action;
        public string locKey;
        public string fallback;
        public Image bg;
        public Outline outline;
        public TextMeshProUGUI nameTmp;
        public TextMeshProUGUI keyTmp;
    }

    public static void Show()
    {
        Ensure().ShowInternal();
    }

    public static void Hide()
    {
        if (Instance != null)
            Instance.HideInternal();
    }

    static InGameKeyBindPopupUi Ensure()
    {
        if (Instance != null)
            return Instance;
        var go = new GameObject(nameof(InGameKeyBindPopupUi));
        DontDestroyOnLoad(go);
        Instance = go.AddComponent<InGameKeyBindPopupUi>();
        return Instance;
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
        if (Instance == this)
            Instance = null;
        LocalizationManager.OnLanguageChanged -= RefreshLabels;
        if (open)
            Unfreeze();
    }

    void Update()
    {
        if (!open || canvas == null || !canvas.gameObject.activeInHierarchy)
            return;

        if (waitingIndex >= 0 && waitingIndex < rows.Count)
        {
            blinkT += Time.unscaledDeltaTime;
            var row = rows[waitingIndex];
            if (row.keyTmp != null)
                row.keyTmp.alpha = (Mathf.FloorToInt(blinkT * 2f) % 2 == 0) ? 1f : 0.18f;
        }

        if (Time.unscaledTime < listenAfter)
            return;

        if (Input.GetKeyDown(KeyCode.Escape))
        {
            if (waitingIndex >= 0)
                CancelWait();
            else
                ConfirmAndClose();
            return;
        }

        if (waitingIndex < 0)
            return;
        foreach (KeyCode kcode in System.Enum.GetValues(typeof(KeyCode)))
        {
            if (!Input.GetKeyDown(kcode))
                continue;
            if (kcode == KeyCode.None || kcode == KeyCode.Escape)
                continue;
            string n = kcode.ToString();
            if (n.StartsWith("Mouse") || n.StartsWith("Joystick"))
                continue;
            ApplyBind(waitingIndex, kcode);
            break;
        }
    }

    void ShowInternal()
    {
        if (open)
            return;
        waitingIndex = -1;
        if (canvas == null)
            Build();
        RefreshLabels();
        canvas.gameObject.SetActive(true);
        open = true;
        Freeze();
        InputStatus.SetAll(false);
        Cursor.visible = true;
        LocalizationManager.OnLanguageChanged -= RefreshLabels;
        LocalizationManager.OnLanguageChanged += RefreshLabels;
        if (group != null)
        {
            DOTween.Kill(group);
            group.alpha = 0f;
            group.DOFade(1f, 0.22f).SetUpdate(true);
        }
    }

    void HideInternal()
    {
        if (!open)
            return;
        open = false;
        CancelWait();
        LocalizationManager.OnLanguageChanged -= RefreshLabels;
        if (group != null)
            DOTween.Kill(group);
        if (canvas != null)
            canvas.gameObject.SetActive(false);
        Unfreeze();
        InputStatus.SetAll(true);
        Level2KeysIntroUi.RefreshKeyLabels();
    }

    void ConfirmAndClose()
    {
        UiButtonClickSfx.PlayClick();
        HideInternal();
    }

    void ResetBinds()
    {
        UiButtonClickSfx.PlayClick();
        CancelWait();
        for (int i = 0; i < Actions.Length; i++)
        {
            KeyCode def = GameUtils.GetDefaultKeyForAction(Actions[i].action);
            PlayerPrefs.SetString("KeyBind_" + Actions[i].action, KeyBindButton.ToSymbol(def));
        }
        PlayerPrefs.Save();
        RefreshLabels();
        Level2KeysIntroUi.RefreshKeyLabels();
    }

    void Freeze()
    {
        if (frozen)
            return;
        frozen = true;
        savedUpdateFlag = StatusContant.UPDATEFLAG;
        savedTimeScale = Time.timeScale;
        savedListenerPause = AudioListener.pause;
        savedNavEvents = EventSystem.current != null && EventSystem.current.sendNavigationEvents;
        StatusContant.UPDATEFLAG = 2;
        Time.timeScale = 0f;
        AudioListener.pause = true;
        if (EventSystem.current != null)
            EventSystem.current.sendNavigationEvents = true;
        try
        {
            if (MusicManager.Instance != null && MusicManager.Instance.musicMain != null)
                MusicManager.Instance.musicMain.PauseGame();
        }
        catch { /* ignore */ }
        FakeLoadingBarManager.SetMenuPaused(true);
        LevelStartCountdown.SetMenuPaused(true);
    }

    void Unfreeze()
    {
        if (!frozen)
            return;
        frozen = false;
        StatusContant.UPDATEFLAG = savedUpdateFlag == 2 ? 1 : savedUpdateFlag;
        Time.timeScale = savedTimeScale > 0.0001f ? savedTimeScale : 1f;
        AudioListener.pause = savedListenerPause;
        if (EventSystem.current != null)
            EventSystem.current.sendNavigationEvents = savedNavEvents;
        try
        {
            if (MusicManager.Instance != null && MusicManager.Instance.musicMain != null)
                MusicManager.Instance.musicMain.ResumeGame();
        }
        catch { /* ignore */ }
        AudioListener.pause = false;
        FakeLoadingBarManager.SetMenuPaused(false);
        LevelStartCountdown.SetMenuPaused(false);
    }

    void RefreshLabels()
    {
        var font = LocalizationManager.GetCurrentFont();
        if (titleTmp != null)
        {
            LocalizationManager.ApplyFont(titleTmp, font);
            titleTmp.text = Loc("Button_KeySettings", "按键设置");
        }
        if (hintTmp != null)
        {
            LocalizationManager.ApplyFont(hintTmp, font);
            hintTmp.text = Loc("Info_KeyBinding", "点击按键可修改设置");
        }
        if (resetTmp != null)
        {
            LocalizationManager.ApplyFont(resetTmp, font);
            resetTmp.text = Loc("Button_Reset", "重置");
        }
        if (okTmp != null)
        {
            LocalizationManager.ApplyFont(okTmp, font);
            okTmp.text = Loc("Button_Ok", "确定");
        }
        for (int i = 0; i < rows.Count; i++)
        {
            var r = rows[i];
            if (r.nameTmp != null)
            {
                LocalizationManager.ApplyFont(r.nameTmp, font);
                r.nameTmp.text = Loc(r.locKey, r.fallback);
            }
            if (r.keyTmp != null && i != waitingIndex)
            {
                LocalizationManager.ApplyFont(r.keyTmp, font);
                r.keyTmp.text = KeyBindButton.ToSymbol(GameUtils.GetKeyForAction(r.action));
                r.keyTmp.alpha = 1f;
            }
        }
        RefreshWaitingVisual();
    }

    void BeginWait(int index)
    {
        if (waitingIndex == index)
        {
            CancelWait();
            return;
        }
        CancelWait();
        waitingIndex = index;
        listenAfter = Time.unscaledTime + 0.12f;
        blinkT = 0f;
        RefreshWaitingVisual();
        if (rows[index].keyTmp != null)
            rows[index].keyTmp.text = "...";
    }

    void CancelWait()
    {
        int prev = waitingIndex;
        waitingIndex = -1;
        if (prev >= 0 && prev < rows.Count && rows[prev].keyTmp != null)
        {
            rows[prev].keyTmp.text = KeyBindButton.ToSymbol(GameUtils.GetKeyForAction(rows[prev].action));
            rows[prev].keyTmp.alpha = 1f;
        }
        RefreshWaitingVisual();
    }

    void ApplyBind(int index, KeyCode key)
    {
        var r = rows[index];
        string symbol = KeyBindButton.ToSymbol(key);
        PlayerPrefs.SetString("KeyBind_" + r.action, symbol);
        PlayerPrefs.Save();
        waitingIndex = -1;
        if (r.keyTmp != null)
        {
            r.keyTmp.text = symbol;
            r.keyTmp.alpha = 1f;
        }
        RefreshWaitingVisual();
        Level2KeysIntroUi.RefreshKeyLabels();
    }

    void RefreshWaitingVisual()
    {
        for (int i = 0; i < rows.Count; i++)
        {
            bool on = i == waitingIndex;
            var r = rows[i];
            if (r.bg != null)
                r.bg.color = on ? new Color(1f, 0.922f, 0.016f, 0.14f) : new Color(1f, 1f, 1f, 0.035f);
            if (r.outline != null)
                r.outline.effectColor = on ? Yellow : Cyan;
            if (r.keyTmp != null)
                r.keyTmp.color = on ? Yellow : Cyan;
        }
    }

    void Build()
    {
        float listH = Actions.Length * RowH + Mathf.Max(0, Actions.Length - 1) * RowGap;
        float boardH = ListPad * 2f + listH;
        float boardTop = -96f;
        float hintY = boardTop - boardH - 8f;
        float btnY = hintY - 52f;
        float cardH = -btnY + 70f;

        var root = new GameObject("InGameKeyBindCanvas", typeof(RectTransform));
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

        var dim = Img(root.transform, "Dim", Dim);
        dim.raycastTarget = true;
        Stretch(dim.rectTransform);

        var cardGo = new GameObject("Card", typeof(RectTransform));
        cardGo.transform.SetParent(root.transform, false);
        var cardRt = cardGo.GetComponent<RectTransform>();
        cardRt.anchorMin = cardRt.anchorMax = new Vector2(0.5f, 0.5f);
        cardRt.pivot = new Vector2(0.5f, 0.5f);
        cardRt.sizeDelta = new Vector2(700f, cardH);
        var cardBg = cardGo.AddComponent<Image>();
        cardBg.color = Card;
        cardBg.raycastTarget = true;
        var cardOl = cardGo.AddComponent<Outline>();
        cardOl.effectColor = Cyan;
        cardOl.effectDistance = new Vector2(1.6f, -1.6f);
        Edge(cardGo.transform, true);
        Edge(cardGo.transform, false);
        Rail(cardGo.transform, true);
        Rail(cardGo.transform, false);

        var boomCyan = Tmp(cardGo.transform, "BoomCyan", 36f, Cyan, true);
        boomCyan.text = "BOOM";
        boomCyan.alignment = TextAlignmentOptions.Center;
        boomCyan.characterSpacing = 6f;
        Place(boomCyan.rectTransform, 0.5f, 1f, 0.5f, 1f, -92f, -10f, 180f, 40f);

        var boomYellow = Tmp(cardGo.transform, "BoomYellow", 36f, Yellow, true);
        boomYellow.text = "CUBE";
        boomYellow.alignment = TextAlignmentOptions.Center;
        boomYellow.characterSpacing = 6f;
        Place(boomYellow.rectTransform, 0.5f, 1f, 0.5f, 1f, 92f, -10f, 180f, 40f);

        titleTmp = Tmp(cardGo.transform, "Title", 18f, Muted, false);
        titleTmp.alignment = TextAlignmentOptions.Center;
        Place(titleTmp.rectTransform, 0.5f, 1f, 0.5f, 1f, 0f, -52f, 620f, 24f);

        var board = new GameObject("Board", typeof(RectTransform));
        board.transform.SetParent(cardGo.transform, false);
        Place(board.GetComponent<RectTransform>(), 0.5f, 1f, 0.5f, 1f, 0f, boardTop, BoardW, boardH);
        Stretch(Img(board.transform, "BoardBg", new Color(0.02f, 0.03f, 0.05f, 0.82f)).rectTransform);
        Edge(board.transform, true);
        Edge(board.transform, false);
        Rail(board.transform, true);
        Rail(board.transform, false);

        float y = -ListPad;
        for (int i = 0; i < Actions.Length; i++)
        {
            var a = Actions[i];
            rows.Add(CreateRow(board.transform, a.action, a.locKey, a.fallback, y, i));
            y -= RowH + RowGap;
        }

        hintTmp = Tmp(cardGo.transform, "Hint", 16f, Muted, false);
        hintTmp.alignment = TextAlignmentOptions.Center;
        Place(hintTmp.rectTransform, 0.5f, 1f, 0.5f, 1f, 0f, hintY, 620f, 22f);

        resetTmp = MakeBtn(cardGo.transform, "Reset", -118f, btnY, Cyan, new Color(0f, 0.941f, 1f, 0.10f), ResetBinds);
        okTmp = MakeBtn(cardGo.transform, "Ok", 118f, btnY, Yellow, new Color(1f, 0.922f, 0.016f, 0.16f), ConfirmAndClose);
    }

    BindRow CreateRow(Transform parent, string action, string locKey, string fallback, float yFromTop, int index)
    {
        var go = new GameObject("Bind_" + action, typeof(RectTransform), typeof(CanvasRenderer), typeof(Image), typeof(Button), typeof(Outline));
        go.transform.SetParent(parent, false);
        Place(go.GetComponent<RectTransform>(), 0.5f, 1f, 0.5f, 1f, 0f, yFromTop, BoardW - 24f, RowH);
        var bg = go.GetComponent<Image>();
        bg.color = new Color(1f, 1f, 1f, 0.035f);
        bg.raycastTarget = true;
        var outline = go.GetComponent<Outline>();
        outline.effectColor = Cyan;
        outline.effectDistance = new Vector2(1.1f, -1.1f);

        var nameT = Tmp(go.transform, "Name", 20f, Ink, false);
        nameT.alignment = TextAlignmentOptions.Left;
        Place(nameT.rectTransform, 0f, 0.5f, 0f, 0.5f, 18f, 0f, 340f, 36f);

        var keyT = Tmp(go.transform, "Key", 20f, Cyan, true);
        keyT.alignment = TextAlignmentOptions.Right;
        Place(keyT.rectTransform, 1f, 0.5f, 1f, 0.5f, -18f, 0f, 220f, 36f);
        keyT.text = KeyBindButton.ToSymbol(GameUtils.GetKeyForAction(action));

        int captured = index;
        var btn = go.GetComponent<Button>();
        btn.targetGraphic = bg;
        btn.transition = Selectable.Transition.None;
        btn.onClick.AddListener(() =>
        {
            UiButtonClickSfx.PlayClick();
            BeginWait(captured);
        });

        return new BindRow
        {
            action = action,
            locKey = locKey,
            fallback = fallback,
            bg = bg,
            outline = outline,
            nameTmp = nameT,
            keyTmp = keyT
        };
    }

    TextMeshProUGUI MakeBtn(Transform parent, string name, float x, float yFromTop, Color ink, Color fill, UnityEngine.Events.UnityAction onClick)
    {
        var go = new GameObject(name, typeof(RectTransform), typeof(CanvasRenderer), typeof(Image), typeof(Button), typeof(Outline));
        go.transform.SetParent(parent, false);
        Place(go.GetComponent<RectTransform>(), 0.5f, 1f, 0.5f, 1f, x, yFromTop, 200f, 44f);
        var img = go.GetComponent<Image>();
        img.color = fill;
        img.raycastTarget = true;
        var ol = go.GetComponent<Outline>();
        ol.effectColor = ink;
        ol.effectDistance = new Vector2(1.4f, -1.4f);
        var btn = go.GetComponent<Button>();
        btn.targetGraphic = img;
        btn.transition = Selectable.Transition.None;
        btn.onClick.AddListener(onClick);
        var tmp = Tmp(go.transform, "L", 22f, ink, false);
        Stretch(tmp.rectTransform);
        tmp.alignment = TextAlignmentOptions.Center;
        tmp.raycastTarget = false;
        return tmp;
    }

    static void Edge(Transform parent, bool top)
    {
        var e = Img(parent, top ? "TopEdge" : "BotEdge", Line);
        var rt = e.rectTransform;
        rt.anchorMin = top ? new Vector2(0f, 1f) : new Vector2(0f, 0f);
        rt.anchorMax = top ? new Vector2(1f, 1f) : new Vector2(1f, 0f);
        rt.pivot = top ? new Vector2(0.5f, 1f) : new Vector2(0.5f, 0f);
        rt.sizeDelta = new Vector2(0f, 1f);
        rt.anchoredPosition = Vector2.zero;
    }

    static void Rail(Transform parent, bool left)
    {
        var e = Img(parent, left ? "RailL" : "RailR", new Color(0f, 0.941f, 1f, 0.32f));
        var rt = e.rectTransform;
        rt.anchorMin = left ? new Vector2(0f, 0f) : new Vector2(1f, 0f);
        rt.anchorMax = left ? new Vector2(0f, 1f) : new Vector2(1f, 1f);
        rt.pivot = left ? new Vector2(0f, 0.5f) : new Vector2(1f, 0.5f);
        rt.sizeDelta = new Vector2(1f, 0f);
        rt.anchoredPosition = Vector2.zero;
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

    static Image Img(Transform parent, string name, Color c)
    {
        var go = new GameObject(name, typeof(RectTransform), typeof(CanvasRenderer), typeof(Image));
        go.transform.SetParent(parent, false);
        var img = go.GetComponent<Image>();
        img.color = c;
        img.raycastTarget = false;
        return img;
    }

    static TextMeshProUGUI Tmp(Transform parent, string name, float size, Color c, bool orbitron)
    {
        var go = new GameObject(name, typeof(RectTransform), typeof(CanvasRenderer), typeof(TextMeshProUGUI));
        go.transform.SetParent(parent, false);
        var tmp = go.GetComponent<TextMeshProUGUI>();
        tmp.fontSize = size;
        tmp.color = c;
        tmp.fontStyle = FontStyles.Bold;
        tmp.raycastTarget = false;
        tmp.enableWordWrapping = false;
        tmp.overflowMode = TextOverflowModes.Overflow;
        tmp.richText = false;
        var font = orbitron ? ResolveOrbitron() : ResolveBody();
        if (font == null)
            font = ResolveBody();
        if (font == null)
            font = TMP_Settings.defaultFontAsset;
        if (font != null)
            tmp.font = font;
        return tmp;
    }

    static TMP_FontAsset s_orbitron;

    static TMP_FontAsset ResolveOrbitron()
    {
        if (s_orbitron != null)
            return s_orbitron;
        s_orbitron = Resources.Load<TMP_FontAsset>(OrbitronResource);
#if UNITY_EDITOR
        if (s_orbitron == null)
            s_orbitron = UnityEditor.AssetDatabase.LoadAssetAtPath<TMP_FontAsset>(
                "Assets/Fonts/N/Orbitron-VariableFont_wght SDF.asset");
#endif
        if (s_orbitron == null)
        {
            foreach (var a in Resources.FindObjectsOfTypeAll<TMP_FontAsset>())
            {
                if (a != null && a.name.IndexOf("Orbitron", System.StringComparison.OrdinalIgnoreCase) >= 0)
                {
                    s_orbitron = a;
                    break;
                }
            }
        }
        return s_orbitron;
    }

    static TMP_FontAsset ResolveBody()
    {
        return LocalizationManager.GetCurrentFont()
            ?? LocalizationManager.GetChineseUiFont()
            ?? TMP_Settings.defaultFontAsset;
    }

    static string Loc(string key, string fallback)
    {
        string t = LocalizationManager.GetText(key);
        return string.IsNullOrEmpty(t) || t == key ? fallback : t;
    }
}
