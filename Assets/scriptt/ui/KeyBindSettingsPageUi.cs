// SPDX-License-Identifier: MIT
using System.Collections.Generic;
using DG.Tweening;
using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

/// <summary>
/// 主菜单按键设置：点击一行后按新键改绑，无预览。
/// </summary>
public class KeyBindSettingsPageUi : MonoBehaviour
{
    public static KeyBindSettingsPageUi Instance { get; private set; }

    const int CanvasSort = 5710;
    const string OrbitronResource = "Fonts/Orbitron SDF";
    const float RowH = 44f;
    const float RowGap = 4f;
    const float ListPad = 16f;

    static readonly Color Ink = new Color(0.910f, 0.969f, 1f, 1f);
    static readonly Color Muted = new Color(0.420f, 0.518f, 0.600f, 1f);
    static readonly Color Cyan = new Color(0f, 0.941f, 1f, 1f);
    static readonly Color Yellow = new Color(1f, 0.922f, 0.016f, 1f);
    static readonly Color Line = new Color(0f, 0.941f, 1f, 0.22f);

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
    TextMeshProUGUI subTmp;
    TextMeshProUGUI hintTmp;
    TextMeshProUGUI backLabelTmp;
    readonly List<BindRow> rows = new List<BindRow>();
    int waitingIndex = -1;
    float listenAfter;
    float blinkT;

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

    public static KeyBindSettingsPageUi Ensure()
    {
        if (Instance != null) return Instance;
        var go = new GameObject(nameof(KeyBindSettingsPageUi));
        DontDestroyOnLoad(go);
        Instance = go.AddComponent<KeyBindSettingsPageUi>();
        return Instance;
    }

    public static void Show() => Ensure().ShowInternal();
    public static void Hide() { if (Instance != null) Instance.SetVisible(false); }

    void Awake()
    {
        if (Instance != null && Instance != this) { Destroy(gameObject); return; }
        Instance = this;
    }

    void OnDestroy()
    {
        if (Instance == this) Instance = null;
        LocalizationManager.OnLanguageChanged -= OnLangChanged;
    }

    void ShowInternal()
    {
        waitingIndex = -1;
        if (canvas != null)
        {
            Destroy(canvas.gameObject);
            canvas = null;
            rows.Clear();
            subTmp = null;
            hintTmp = null;
            backLabelTmp = null;
            group = null;
        }

        Build();
        RefreshLabels();
        SetVisible(true);

        LocalizationManager.OnLanguageChanged -= OnLangChanged;
        LocalizationManager.OnLanguageChanged += OnLangChanged;

        if (group != null)
        {
            DOTween.Kill(group);
            group.alpha = 0f;
            group.DOFade(1f, 0.28f).SetUpdate(true);
        }
    }

    void OnLangChanged()
    {
        if (canvas == null || !canvas.gameObject.activeInHierarchy) return;
        RefreshLabels();
    }

    void Update()
    {
        if (canvas == null || !canvas.gameObject.activeInHierarchy)
            return;
        if (waitingIndex < 0 || waitingIndex >= rows.Count)
            return;

        blinkT += Time.unscaledDeltaTime;
        var row = rows[waitingIndex];
        if (row.keyTmp != null)
            row.keyTmp.alpha = (Mathf.FloorToInt(blinkT * 2f) % 2 == 0) ? 1f : 0.15f;

        if (Time.unscaledTime < listenAfter)
            return;

        if (Input.GetKeyDown(KeyCode.Escape))
        {
            CancelWait();
            return;
        }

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

    void RefreshLabels()
    {
        var font = LocalizationManager.GetCurrentFont();
        if (subTmp != null)
        {
            LocalizationManager.ApplyFont(subTmp, font);
            subTmp.text = Loc("Button_KeySettings", "按键设置");
        }
        if (hintTmp != null)
        {
            LocalizationManager.ApplyFont(hintTmp, font);
            hintTmp.text = Loc("Info_KeyBinding", "点击按键可修改设置");
        }
        if (backLabelTmp != null)
        {
            LocalizationManager.ApplyFont(backLabelTmp, font);
            backLabelTmp.text = Loc("Button_Back", "返回");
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
    }

    void RefreshWaitingVisual()
    {
        for (int i = 0; i < rows.Count; i++)
        {
            bool on = i == waitingIndex;
            var r = rows[i];
            if (r.bg != null)
                r.bg.color = on ? new Color(1f, 0.922f, 0.016f, 0.12f) : new Color(1f, 1f, 1f, 0.03f);
            if (r.outline != null)
            {
                r.outline.enabled = true;
                r.outline.effectColor = on ? Yellow : Cyan;
            }
            if (r.keyTmp != null && !on)
                r.keyTmp.color = Cyan;
            else if (r.keyTmp != null)
                r.keyTmp.color = Yellow;
        }
    }

    void Build()
    {
        var root = new GameObject("KeyBindSettingsCanvas", typeof(RectTransform));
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
        worldRaw.color = Color.white;
        worldRaw.texture = HtmlStyleHomeMenu.BuildHtmlWorldTexture(640, 360);

        float listH = Actions.Length * RowH + Mathf.Max(0, Actions.Length - 1) * RowGap;
        float boardH = ListPad * 2f + listH;
        float boardTop = -128f;
        float hintY = boardTop - boardH - 10f;
        float backY = hintY - 40f;

        var page = new GameObject("Page", typeof(RectTransform));
        page.transform.SetParent(root.transform, false);
        var pageRt = page.GetComponent<RectTransform>();
        pageRt.anchorMin = pageRt.anchorMax = new Vector2(0.5f, 1f);
        pageRt.pivot = new Vector2(0.5f, 1f);
        pageRt.sizeDelta = new Vector2(720f, -backY + 70f);
        pageRt.anchoredPosition = new Vector2(0f, -24f);

        var boomCyan = Tmp(page.transform, "BoomCyan", 64f, Cyan, true);
        boomCyan.text = "BOOM";
        boomCyan.alignment = TextAlignmentOptions.Center;
        boomCyan.characterSpacing = 8f;
        Place(boomCyan.rectTransform, 0.5f, 1f, 0.5f, 1f, -130f, -8f, 280f, 70f);

        var boomYellow = Tmp(page.transform, "BoomYellow", 64f, Yellow, true);
        boomYellow.text = "CUBE";
        boomYellow.alignment = TextAlignmentOptions.Center;
        boomYellow.characterSpacing = 8f;
        Place(boomYellow.rectTransform, 0.5f, 1f, 0.5f, 1f, 130f, -8f, 280f, 70f);

        subTmp = Tmp(page.transform, "Sub", 18f, Muted, false);
        subTmp.alignment = TextAlignmentOptions.Center;
        Place(subTmp.rectTransform, 0.5f, 1f, 0.5f, 1f, 0f, -88f, 700f, 24f);

        var board = new GameObject("Board", typeof(RectTransform));
        board.transform.SetParent(page.transform, false);
        Place(board.GetComponent<RectTransform>(), 0.5f, 1f, 0.5f, 1f, 0f, boardTop, 720f, boardH);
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

        hintTmp = Tmp(page.transform, "Hint", 18f, Muted, false);
        hintTmp.alignment = TextAlignmentOptions.Center;
        Place(hintTmp.rectTransform, 0.5f, 1f, 0.5f, 1f, 0f, hintY, 700f, 28f);

        var back = new GameObject("Back", typeof(RectTransform), typeof(CanvasRenderer), typeof(Image), typeof(Button));
        back.transform.SetParent(page.transform, false);
        Place(back.GetComponent<RectTransform>(), 0.5f, 1f, 0.5f, 1f, 0f, backY, 200f, 46f);
        var bImg = back.GetComponent<Image>();
        bImg.color = new Color(0f, 0.941f, 1f, 0.08f);
        var ol = back.AddComponent<Outline>();
        ol.effectColor = Cyan;
        ol.effectDistance = new Vector2(1.5f, -1.5f);
        var btn = back.GetComponent<Button>();
        btn.targetGraphic = bImg;
        btn.transition = Selectable.Transition.None;
        btn.onClick.AddListener(() =>
        {
            UiButtonClickSfx.PlayClick();
            CancelWait();
            SetVisible(false);
            HtmlStyleHomeMenu.Instance?.ShowLanguageSettings();
        });
        backLabelTmp = Tmp(back.transform, "L", 22f, Cyan, false);
        Stretch(backLabelTmp.rectTransform);
        backLabelTmp.fontStyle = FontStyles.Bold;
        backLabelTmp.alignment = TextAlignmentOptions.Center;
        backLabelTmp.raycastTarget = false;
    }

    BindRow CreateRow(Transform board, string action, string locKey, string fallback, float yFromTop, int index)
    {
        var go = new GameObject("Bind_" + action, typeof(RectTransform), typeof(CanvasRenderer), typeof(Image), typeof(Button), typeof(Outline));
        go.transform.SetParent(board, false);
        Place(go.GetComponent<RectTransform>(), 0.5f, 1f, 0.5f, 1f, 0f, yFromTop, 640f, RowH);

        var bg = go.GetComponent<Image>();
        bg.color = new Color(1f, 1f, 1f, 0.03f);
        bg.raycastTarget = true;

        var outline = go.GetComponent<Outline>();
        outline.effectColor = Cyan;
        outline.effectDistance = new Vector2(1.2f, -1.2f);

        var nameT = Tmp(go.transform, "Name", 24f, Ink, false);
        nameT.alignment = TextAlignmentOptions.Left;
        Place(nameT.rectTransform, 0f, 0.5f, 0f, 0.5f, 24f, 0f, 360f, 44f);

        var keyT = Tmp(go.transform, "Key", 24f, Cyan, true);
        keyT.alignment = TextAlignmentOptions.Right;
        Place(keyT.rectTransform, 1f, 0.5f, 1f, 0.5f, -24f, 0f, 220f, 44f);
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

    void SetVisible(bool on)
    {
        if (!on)
            CancelWait();
        if (canvas != null) canvas.gameObject.SetActive(on);
        if (on && EventSystem.current != null)
            EventSystem.current.SetSelectedGameObject(null);
        if (!on)
            LocalizationManager.OnLanguageChanged -= OnLangChanged;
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
        var e = Img(parent, left ? "RailL" : "RailR", new Color(0f, 0.941f, 1f, 0.3f));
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
        if (font == null) font = ResolveBody();
        if (font == null) font = TMP_Settings.defaultFontAsset;
        if (font != null) tmp.font = font;
        return tmp;
    }

    static TMP_FontAsset s_orbitron;

    static TMP_FontAsset ResolveOrbitron()
    {
        if (s_orbitron != null) return s_orbitron;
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
                { s_orbitron = a; break; }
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
