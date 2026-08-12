using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;
using DG.Tweening;

/// <summary>
/// 开场 / 主菜单视觉：黑底、青绿标题、黄字选中、两侧 3D 方块。
/// 运行时改样式；子页只切换按钮区，不改场景按钮坐标。
/// </summary>
public class HtmlStyleHomeMenu : MonoBehaviour
{
    public static HtmlStyleHomeMenu Instance { get; private set; }

    static readonly Color BoomCyan = new Color(0f, 0.94f, 1f, 1f);
    static readonly Color SelectedYellow = new Color(1f, 0.922f, 0.016f, 1f);

    bool styledInit;
    bool styledMain;

    RectTransform subpageRoot;
    TextMeshProUGUI subBestTmp;
    TextMeshProUGUI subBodyTmp;
    readonly List<Button> subButtons = new List<Button>();
    bool leaderboardButtonEnsured;

    // 无限模式子页：复用场景按钮槽位，返回时还原
    struct MenuButtonSnapshot
    {
        public Button button;
        public string locKey;
        public string text;
        public Button.ButtonClickedEvent onClick;
        public bool wasActive;
        public Vector2 anchoredPos;
    }
    readonly List<MenuButtonSnapshot> endlessSnapshots = new List<MenuButtonSnapshot>();
    TextMeshProUGUI endlessBestOverlay;
    bool endlessLobbyUsingSceneButtons;

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
    static void Bootstrap()
    {
        if (Instance != null) return;
        var go = new GameObject("HtmlStyleHomeMenu");
        DontDestroyOnLoad(go);
        go.AddComponent<HtmlStyleHomeMenu>();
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

    void Start()
    {
        ApplyInitStyle();
        ApplyMainStyle();
        var main = UIManager.Instance != null ? UIManager.Instance.GetPanel("main") : null;
        if (main != null && main.activeInHierarchy)
            OnMainPanelShown();
    }

    public void OnMainPanelShown()
    {
        ApplyMainStyle();
        if (EventSystem.current != null)
            EventSystem.current.sendNavigationEvents = false;
        ShowMainMenuButtons();
    }

    public void ShowMainMenuButtons()
    {
        RestoreEndlessSceneButtons();
        SetSceneMenuButtonsVisible(true);
        if (subpageRoot != null)
            subpageRoot.gameObject.SetActive(false);
        EnsureLeaderboardBelowSettings();
        SetMainMenuButtonsInteractableSafe(true);
        RegisterKeyboardNav();
    }

    public void ShowEndlessLobby()
    {
        var main = UIManager.Instance != null ? UIManager.Instance.GetPanel("main") : null;
        if (main == null) return;
        ApplyMainStyle();
        if (subpageRoot != null)
            subpageRoot.gameObject.SetActive(false);
        EnterEndlessLobbyOnSceneButtons(main.transform);
    }

    public void ShowLeaderboard()
    {
        var main = UIManager.Instance != null ? UIManager.Instance.GetPanel("main") : null;
        if (main == null) return;
        ApplyMainStyle();
        RestoreEndlessSceneButtons();
        BuildSubpage(main.transform as RectTransform, SubpageKind.Leaderboard);
        SetSceneMenuButtonsVisible(false);
        if (subpageRoot != null)
        {
            subpageRoot.gameObject.SetActive(true);
            RefreshLeaderboard();
            RegisterSubNav();
        }
    }

    enum SubpageKind { Endless, Leaderboard }

    static void SetMainMenuButtonsInteractableSafe(bool on)
    {
        var main = UIManager.Instance != null ? UIManager.Instance.GetPanel("main") : null;
        if (main == null) return;
        foreach (var btn in main.GetComponentsInChildren<Button>(true))
        {
            if (btn != null) btn.interactable = on;
        }
    }

    void RegisterKeyboardNav()
    {
        var main = UIManager.Instance != null ? UIManager.Instance.GetPanel("main") : null;
        if (main == null) return;
        var buttons = CollectMainMenuButtons(main.transform);
        var nav = ButtonTabNavigator.EnsureExists();
        if (nav != null)
            nav.OnPanelOpened(buttons);
    }

    void RegisterSubNav()
    {
        var nav = ButtonTabNavigator.EnsureExists();
        if (nav != null)
            nav.OnPanelOpened(subButtons);
    }

    static readonly string[] MainMenuKeyOrder =
    {
        "Button_StartGame",
        "Button_LevelSelect",
        "Button_Tutorial",
        "Button_Settings",
        "Button_Leaderboard",
        "Button_PracticeMode",
        "Button_GuidedMode",
        "Button_ExitGame",
    };

    static List<Button> CollectMainMenuButtons(Transform main)
    {
        var list = new List<Button>();
        if (main == null) return list;
        foreach (var btn in main.GetComponentsInChildren<Button>(true))
        {
            if (btn == null) continue;
            string n = btn.gameObject.name;
            if (n.StartsWith("Html") || n.Contains("HtmlSolid") || n.Contains("HtmlWorld") || n.Contains("HtmlCube"))
                continue;
            var loc = btn.GetComponentInChildren<LocalizedButtonText>(true);
            if (loc == null || string.IsNullOrEmpty(loc.localizationKey)) continue;
            if (!loc.localizationKey.StartsWith("Button_")) continue;
            if (!btn.interactable) btn.interactable = true;
            list.Add(btn);
        }
        list.Sort((a, b) =>
        {
            int ia = MenuKeyRank(a);
            int ib = MenuKeyRank(b);
            if (ia != ib) return ia.CompareTo(ib);
            return b.transform.position.y.CompareTo(a.transform.position.y);
        });
        return list;
    }

    static int MenuKeyRank(Button btn)
    {
        var loc = btn.GetComponentInChildren<LocalizedButtonText>(true);
        string key = loc != null ? loc.localizationKey : "";
        for (int i = 0; i < MainMenuKeyOrder.Length; i++)
        {
            if (MainMenuKeyOrder[i] == key) return i;
        }
        return 1000;
    }

    public void OnInitStarted() => ApplyInitStyle();

    void ApplyInitStyle()
    {
        if (styledInit) return;
        var init = UIManager.Instance != null ? UIManager.Instance.GetPanel("init") : null;
        if (init == null) return;
        var img = init.GetComponent<Image>();
        if (img != null) img.color = Color.black;
        EnsureSolidBackdrop(init.transform as RectTransform);
        foreach (var tmp in init.GetComponentsInChildren<TextMeshProUGUI>(true))
        {
            string t = (tmp.text ?? "").Trim();
            if (t.StartsWith("BOOM") || t.StartsWith("CUBE"))
                tmp.gameObject.SetActive(false);
        }
        styledInit = true;
    }

    void ApplyMainStyle()
    {
        var main = UIManager.Instance != null ? UIManager.Instance.GetPanel("main") : null;
        if (main == null) return;
        var bg = main.GetComponent<Image>();
        if (bg != null)
        {
            bg.color = Color.black;
            bg.raycastTarget = true;
        }
        EnsureSolidBackdrop(main.transform as RectTransform);
        EnsureWorldBackdrop(main.transform as RectTransform);
        foreach (Transform child in main.transform)
        {
            if (child.name == "Image")
            {
                var logo = child.GetComponent<Image>();
                if (logo != null) logo.color = Color.white;
            }
        }
        foreach (var btn in main.GetComponentsInChildren<Button>(true))
            StyleMenuButton(btn);
        RemoveHint(main.transform as RectTransform);
        EnsureUiCubes(main.transform as RectTransform);
        // 清掉之前实验留下的运行时菜单柱
        DestroyIfExists(main.transform, "HtmlHomeColumn");
        DestroyIfExists(main.transform, "HtmlEndlessLobby");
        DestroyIfExists(main.transform, "HtmlLeaderboard");
        DestroyIfExists(main.transform, "HtmlBtn_Leaderboard");
        // LeaderboardButton 由 EnsureLeaderboardBelowSettings 管理，这里不删
        DestroyIfExists(main.transform, "HtmlHomeSubpage");
        DestroyIfExists(main.transform, "HtmlEndlessBest");
        subpageRoot = null;
        endlessBestOverlay = null;
        styledMain = true;
    }

    static void DestroyIfExists(Transform parent, string name)
    {
        var t = parent.Find(name);
        if (t != null) Object.Destroy(t.gameObject);
    }

    void EnsureSolidBackdrop(RectTransform mainRt)
    {
        if (mainRt == null) return;
        var existing = mainRt.Find("HtmlSolidBackdrop");
        if (existing != null)
        {
            var img = existing.GetComponent<Image>();
            if (img != null) img.color = Color.black;
            existing.SetAsFirstSibling();
            return;
        }
        var go = new GameObject("HtmlSolidBackdrop", typeof(RectTransform), typeof(CanvasRenderer), typeof(Image));
        go.transform.SetParent(mainRt, false);
        go.transform.SetAsFirstSibling();
        var rt = go.GetComponent<RectTransform>();
        rt.anchorMin = Vector2.zero;
        rt.anchorMax = Vector2.one;
        rt.offsetMin = rt.offsetMax = Vector2.zero;
        rt.localScale = Vector3.one;
        var image = go.GetComponent<Image>();
        image.color = Color.black;
        image.raycastTarget = true;
    }

    void EnsureWorldBackdrop(RectTransform mainRt)
    {
        if (mainRt == null) return;
        Transform layer = mainRt.Find("HtmlWorldLayer");
        RawImage raw;
        if (layer == null)
        {
            var go = new GameObject("HtmlWorldLayer", typeof(RectTransform), typeof(CanvasRenderer), typeof(RawImage));
            go.transform.SetParent(mainRt, false);
            raw = go.GetComponent<RawImage>();
            raw.raycastTarget = false;
            raw.color = Color.white;
            var rt = go.GetComponent<RectTransform>();
            rt.anchorMin = Vector2.zero;
            rt.anchorMax = Vector2.one;
            rt.offsetMin = rt.offsetMax = Vector2.zero;
        }
        else
        {
            raw = layer.GetComponent<RawImage>();
            if (raw == null) raw = layer.gameObject.AddComponent<RawImage>();
        }
        int backdropIndex = 0;
        var backdrop = mainRt.Find("HtmlSolidBackdrop");
        if (backdrop != null) backdropIndex = backdrop.GetSiblingIndex();
        raw.transform.SetSiblingIndex(backdropIndex + 1);
        if (raw.texture == null)
            raw.texture = BuildHtmlWorldTexture(640, 360);
    }

    static Texture2D BuildHtmlWorldTexture(int w, int h)
    {
        var tex = new Texture2D(w, h, TextureFormat.RGBA32, false)
        {
            name = "HtmlWorldTex",
            wrapMode = TextureWrapMode.Clamp,
            filterMode = FilterMode.Bilinear
        };
        Color center = new Color(0.078f, 0.094f, 0.125f, 1f);
        Color cyanLine = new Color(0f, 0.94f, 1f, 0.04f);
        Color greenLine = new Color(0f, 0.87f, 0.09f, 0.03f);
        float cell = 40f * (w / 1920f);
        if (cell < 18f) cell = 18f;
        for (int y = 0; y < h; y++)
        {
            for (int x = 0; x < w; x++)
            {
                float u = x / (float)(w - 1);
                float v = y / (float)(h - 1);
                float dx = (u - 0.5f) / 0.35f;
                float dy = (v - 0.60f) / 0.25f;
                float radial = 1f - Mathf.Clamp01(Mathf.Sqrt(dx * dx + dy * dy));
                radial *= radial;
                Color c = Color.Lerp(Color.black, center, radial * 0.85f);
                float mask = Mathf.Clamp01(1f - Mathf.Sqrt(dx * dx + dy * dy) * 0.55f);
                mask = Mathf.Pow(mask, 1.4f) * 0.7f;
                bool onH = (y % Mathf.RoundToInt(cell)) == 0;
                bool onV = (x % Mathf.RoundToInt(cell)) == 0;
                if (onH)
                    c = Color.Lerp(c, new Color(cyanLine.r, cyanLine.g, cyanLine.b, 1f), cyanLine.a * mask * 8f);
                if (onV)
                    c = Color.Lerp(c, new Color(greenLine.r, greenLine.g, greenLine.b, 1f), greenLine.a * mask * 8f);
                tex.SetPixel(x, y, c);
            }
        }
        tex.Apply(false, true);
        return tex;
    }

    void EnsureUiCubes(RectTransform mainRt)
    {
        if (mainRt == null) return;
        var old = mainRt.Find("HtmlUiCubes");
        if (old != null) Destroy(old.gameObject);
        HomeMenuCubeField.Ensure(mainRt);
    }

    void StyleMenuButton(Button btn)
    {
        if (btn == null) return;
        var img = btn.GetComponent<Image>();
        if (img != null)
        {
            var c = img.color;
            c.a = 0f;
            img.color = c;
        }
        var nav = btn.navigation;
        nav.mode = Navigation.Mode.None;
        btn.navigation = nav;
        var colors = btn.colors;
        colors.normalColor = Color.white;
        colors.highlightedColor = SelectedYellow;
        colors.selectedColor = SelectedYellow;
        colors.pressedColor = new Color(0.9f, 0.82f, 0.1f, 1f);
        colors.fadeDuration = 0.08f;
        btn.colors = colors;
        var tmp = btn.GetComponentInChildren<TextMeshProUGUI>(true);
        if (tmp == null) return;
        tmp.fontStyle = LocalizationManager.IsChineseLanguage() ? FontStyles.Normal : FontStyles.Bold;
        tmp.fontSize = Mathf.Max(tmp.fontSize, 42f);
        tmp.characterSpacing = LocalizationManager.IsChineseLanguage() ? 4f : 12f;
        tmp.alignment = TextAlignmentOptions.Center;
        if (tmp.color.a < 0.5f || tmp.color == Color.black)
            tmp.color = Color.white;
        var startBu = btn.GetComponent<StartBu>();
        if (startBu != null)
        {
            startBu.selectedColor = SelectedYellow;
            startBu.normalColor = Color.white;
            if (startBu.textElement == null) startBu.textElement = tmp;
        }
        if (btn.GetComponent<HtmlMenuButtonVisual>() == null)
        {
            var vis = btn.gameObject.AddComponent<HtmlMenuButtonVisual>();
            vis.Bind(tmp, SelectedYellow, Color.white);
        }
    }

    void RemoveHint(RectTransform mainRt)
    {
        if (mainRt == null) return;
        var hint = mainRt.Find("HtmlHint");
        if (hint != null) Destroy(hint.gameObject);
    }

    // —— 子页：对齐场景菜单按钮区域，紧凑竖排 ——

    void SetSceneMenuButtonsVisible(bool on)
    {
        var main = UIManager.Instance != null ? UIManager.Instance.GetPanel("main") : null;
        if (main == null) return;
        foreach (var btn in CollectMainMenuButtons(main.transform))
        {
            if (btn != null) btn.gameObject.SetActive(on);
        }
    }

    /// <summary>在「语言设置」正下方插入排行榜，间距与主菜单其它按钮一致。</summary>
    void EnsureLeaderboardBelowSettings()
    {
        if (endlessLobbyUsingSceneButtons) return;
        var main = UIManager.Instance != null ? UIManager.Instance.GetPanel("main") : null;
        if (main == null) return;

        var existing = main.transform.Find("LeaderboardButton");
        Button settings = FindMenuButtonByKey(main.transform, "Button_Settings");
        if (settings == null) return;
        var settingsRt = settings.transform as RectTransform;
        if (settingsRt == null) return;

        float spacing = MeasureSiblingMenuSpacing(settingsRt);
        if (spacing < 20f)
            spacing = 88f;

        if (existing != null)
        {
            var existingRt = existing as RectTransform;
            if (existingRt != null)
            {
                existingRt.anchoredPosition = new Vector2(
                    settingsRt.anchoredPosition.x,
                    settingsRt.anchoredPosition.y - spacing);
            }
            existing.gameObject.SetActive(true);
            var existingBtn = existing.GetComponent<Button>();
            if (existingBtn != null) StyleMenuButton(existingBtn);
            return;
        }

        var clone = Object.Instantiate(settings.gameObject, settingsRt.parent);
        clone.name = "LeaderboardButton";
        clone.SetActive(true);
        var cloneRt = clone.transform as RectTransform;
        if (cloneRt != null)
        {
            cloneRt.anchorMin = settingsRt.anchorMin;
            cloneRt.anchorMax = settingsRt.anchorMax;
            cloneRt.pivot = settingsRt.pivot;
            cloneRt.sizeDelta = settingsRt.sizeDelta;
            cloneRt.localScale = settingsRt.localScale;
            cloneRt.anchoredPosition = new Vector2(settingsRt.anchoredPosition.x, settingsRt.anchoredPosition.y - spacing);
            cloneRt.SetSiblingIndex(settingsRt.GetSiblingIndex() + 1);
        }

        foreach (var c in clone.GetComponents<StartBu>())
            Object.Destroy(c);

        var loc = clone.GetComponentInChildren<LocalizedButtonText>(true);
        if (loc != null)
            loc.localizationKey = "Button_Leaderboard";

        var tmp = clone.GetComponentInChildren<TextMeshProUGUI>(true);
        if (tmp != null)
            LocalizationManager.SafeSetText(tmp, Loc("Button_Leaderboard", "排行榜"), LocalizationManager.GetCurrentFont());

        var btnNew = clone.GetComponent<Button>();
        if (btnNew != null)
        {
            btnNew.onClick = new Button.ButtonClickedEvent();
            btnNew.onClick.AddListener(() =>
            {
                if (MusicManager.Instance != null)
                    MusicManager.Instance.ButtonChioseMusic();
                UIManager.Instance?.OpenLeaderboard();
            });
            var vis = btnNew.GetComponent<HtmlMenuButtonVisual>();
            if (vis != null) Object.Destroy(vis);
            StyleMenuButton(btnNew);
        }

        leaderboardButtonEnsured = true;
    }

    /// <summary>统计与设置按钮同父节点的菜单按钮纵向间距（中位数）。</summary>
    static float MeasureSiblingMenuSpacing(RectTransform settingsRt)
    {
        if (settingsRt == null || settingsRt.parent == null) return 0f;
        var ys = new List<float>();
        for (int i = 0; i < settingsRt.parent.childCount; i++)
        {
            var child = settingsRt.parent.GetChild(i);
            if (child == null || child.name == "LeaderboardButton") continue;
            var btn = child.GetComponent<Button>();
            if (btn == null) continue;
            var loc = btn.GetComponentInChildren<LocalizedButtonText>(true);
            if (loc == null || string.IsNullOrEmpty(loc.localizationKey)) continue;
            if (!loc.localizationKey.StartsWith("Button_")) continue;
            var rt = child as RectTransform;
            if (rt != null) ys.Add(rt.anchoredPosition.y);
        }
        if (ys.Count < 2) return 0f;
        ys.Sort((a, b) => b.CompareTo(a)); // 从上到下
        var gaps = new List<float>();
        for (int i = 0; i < ys.Count - 1; i++)
        {
            float g = ys[i] - ys[i + 1];
            if (g > 20f) gaps.Add(g);
        }
        if (gaps.Count == 0) return 0f;
        gaps.Sort();
        return gaps[gaps.Count / 2];
    }

    static Button FindMenuButtonByKey(Transform main, string key)
    {
        if (main == null || string.IsNullOrEmpty(key)) return null;
        foreach (var btn in main.GetComponentsInChildren<Button>(true))
        {
            if (btn == null) continue;
            string n = btn.gameObject.name;
            if (n.Contains("HtmlSolid") || n.Contains("HtmlWorld") || n.Contains("HtmlCube"))
                continue;
            var loc = btn.GetComponentInChildren<LocalizedButtonText>(true);
            if (loc != null && loc.localizationKey == key)
                return btn;
        }
        return null;
    }

    /// <summary>
    /// 无限模式页：直接占用主菜单前两格按钮位置（开始 / 返回），
    /// 最好成绩叠在第一格上方，间距与主菜单完全一致。
    /// </summary>
    void EnterEndlessLobbyOnSceneButtons(Transform main)
    {
        RestoreEndlessSceneButtons();

        var all = CollectMainMenuButtons(main);
        if (all.Count == 0) return;

        // 按主菜单顺序取槽：0=开始游戏，1=返回；其余隐藏
        endlessSnapshots.Clear();
        for (int i = 0; i < all.Count; i++)
        {
            var btn = all[i];
            var loc = btn.GetComponentInChildren<LocalizedButtonText>(true);
            var tmp = btn.GetComponentInChildren<TextMeshProUGUI>(true);
            var rt = btn.transform as RectTransform;
            endlessSnapshots.Add(new MenuButtonSnapshot
            {
                button = btn,
                locKey = loc != null ? loc.localizationKey : "",
                text = tmp != null ? tmp.text : "",
                onClick = btn.onClick,
                wasActive = btn.gameObject.activeSelf,
                anchoredPos = rt != null ? rt.anchoredPosition : Vector2.zero
            });
        }

        Button startSlot = all[0];
        Button backSlot = all.Count > 1 ? all[1] : all[0];
        var startRt = startSlot.transform as RectTransform;
        Vector2 startOrigPos = startRt != null ? startRt.anchoredPosition : Vector2.zero;

        for (int i = 0; i < all.Count; i++)
            all[i].gameObject.SetActive(i <= 1);

        // 两个操作按钮下移；最好成绩仍按原「无限模式」槽位上方摆，拉开间距
        const float buttonsDown = 70f;
        ShiftButton(startSlot, 0f, -buttonsDown);
        if (backSlot != startSlot)
            ShiftButton(backSlot, 0f, -buttonsDown);

        ApplySlot(startSlot, "Endless_Lobby_Start", Loc("Endless_Lobby_Start", "开始游戏"),
            () => UIManager.Instance?.StartEndlessMode());
        ApplySlot(backSlot, "Button_Back", Loc("Button_Back", "返回"), ShowMainMenuButtons);

        if (endlessBestOverlay != null)
            Destroy(endlessBestOverlay.gameObject);
        var bestGo = new GameObject("HtmlEndlessBest", typeof(RectTransform), typeof(TextMeshProUGUI));
        bestGo.transform.SetParent(main, false);
        endlessBestOverlay = bestGo.GetComponent<TextMeshProUGUI>();
        var bestRt = endlessBestOverlay.rectTransform;
        bestRt.anchorMin = startRt.anchorMin;
        bestRt.anchorMax = startRt.anchorMax;
        bestRt.pivot = startRt.pivot;
        float gap = Mathf.Max(40f, startRt.rect.height * 0.9f);
        bestRt.anchoredPosition = startOrigPos + new Vector2(0f, gap);
        bestRt.sizeDelta = new Vector2(Mathf.Max(320f, startRt.sizeDelta.x), 44f);
        endlessBestOverlay.fontSize = 30f;
        endlessBestOverlay.color = SelectedYellow;
        endlessBestOverlay.alignment = TextAlignmentOptions.Center;
        endlessBestOverlay.verticalAlignment = VerticalAlignmentOptions.Middle;
        endlessBestOverlay.raycastTarget = false;
        RefreshEndlessBest();

        endlessLobbyUsingSceneButtons = true;
        subButtons.Clear();
        subButtons.Add(startSlot);
        if (backSlot != startSlot) subButtons.Add(backSlot);
        RegisterSubNav();
    }

    static void ShiftButton(Button btn, float dx, float dy)
    {
        if (btn == null) return;
        var rt = btn.transform as RectTransform;
        if (rt == null) return;
        rt.anchoredPosition += new Vector2(dx, dy);
    }

    void ApplySlot(Button btn, string locKey, string text, UnityEngine.Events.UnityAction action)
    {
        if (btn == null) return;
        var loc = btn.GetComponentInChildren<LocalizedButtonText>(true);
        if (loc != null) loc.localizationKey = locKey;
        var tmp = btn.GetComponentInChildren<TextMeshProUGUI>(true);
        if (tmp != null)
            LocalizationManager.SafeSetText(tmp, text, LocalizationManager.GetCurrentFont());
        btn.onClick = new Button.ButtonClickedEvent();
        btn.onClick.AddListener(() =>
        {
            if (MusicManager.Instance != null) MusicManager.Instance.ButtonChioseMusic();
            action?.Invoke();
        });
        StyleMenuButton(btn);
    }

    void RestoreEndlessSceneButtons()
    {
        if (endlessBestOverlay != null)
        {
            Destroy(endlessBestOverlay.gameObject);
            endlessBestOverlay = null;
        }
        subBestTmp = null;

        if (!endlessLobbyUsingSceneButtons && endlessSnapshots.Count == 0)
            return;

        for (int i = 0; i < endlessSnapshots.Count; i++)
        {
            var snap = endlessSnapshots[i];
            if (snap.button == null) continue;
            snap.button.gameObject.SetActive(snap.wasActive);
            var loc = snap.button.GetComponentInChildren<LocalizedButtonText>(true);
            if (loc != null && !string.IsNullOrEmpty(snap.locKey))
                loc.localizationKey = snap.locKey;
            var tmp = snap.button.GetComponentInChildren<TextMeshProUGUI>(true);
            if (tmp != null && !string.IsNullOrEmpty(snap.text))
                LocalizationManager.SafeSetText(tmp, snap.text, LocalizationManager.GetCurrentFont());
            if (snap.onClick != null)
                snap.button.onClick = snap.onClick;
            var rt = snap.button.transform as RectTransform;
            if (rt != null)
                rt.anchoredPosition = snap.anchoredPos;
            StyleMenuButton(snap.button);
        }
        endlessSnapshots.Clear();
        endlessLobbyUsingSceneButtons = false;
    }

    void BuildSubpage(RectTransform mainRt, SubpageKind kind)
    {
        if (mainRt == null) return;
        if (kind != SubpageKind.Leaderboard) return;

        if (subpageRoot != null)
        {
            Destroy(subpageRoot.gameObject);
            subpageRoot = null;
        }
        subButtons.Clear();
        subBodyTmp = null;

        RectTransform cluster = EstimateMenuCluster(mainRt);
        var go = new GameObject("HtmlHomeSubpage", typeof(RectTransform), typeof(VerticalLayoutGroup), typeof(ContentSizeFitter));
        go.transform.SetParent(mainRt, false);
        subpageRoot = go.GetComponent<RectTransform>();
        if (cluster != null)
        {
            subpageRoot.anchorMin = cluster.anchorMin;
            subpageRoot.anchorMax = cluster.anchorMax;
            subpageRoot.pivot = new Vector2(0.5f, 1f);
            float topY = cluster.anchoredPosition.y + cluster.rect.height * (1f - cluster.pivot.y);
            subpageRoot.anchoredPosition = new Vector2(cluster.anchoredPosition.x, topY);
            subpageRoot.sizeDelta = new Vector2(Mathf.Max(380f, cluster.sizeDelta.x), 8f);
        }
        else
        {
            subpageRoot.anchorMin = subpageRoot.anchorMax = new Vector2(0.5f, 0.55f);
            subpageRoot.pivot = new Vector2(0.5f, 1f);
            subpageRoot.anchoredPosition = Vector2.zero;
            subpageRoot.sizeDelta = new Vector2(400f, 8f);
        }

        var layout = go.GetComponent<VerticalLayoutGroup>();
        layout.spacing = 12f;
        layout.childAlignment = TextAnchor.MiddleCenter;
        layout.childControlWidth = true;
        layout.childControlHeight = true;
        layout.childForceExpandWidth = true;
        layout.childForceExpandHeight = false;
        var fitter = go.GetComponent<ContentSizeFitter>();
        fitter.horizontalFit = ContentSizeFitter.FitMode.Unconstrained;
        fitter.verticalFit = ContentSizeFitter.FitMode.PreferredSize;

        AddLabel(subpageRoot, Loc("Button_Leaderboard", "排行榜"), 42f, BoomCyan, 48f);
        subBodyTmp = AddLabel(subpageRoot, "", 26f, Color.white, 220f);
        subBodyTmp.enableWordWrapping = true;
        subButtons.Add(AddButton(subpageRoot, Loc("Button_Back", "返回"), ShowMainMenuButtons));
    }

    RectTransform EstimateMenuCluster(RectTransform mainRt)
    {
        var buttons = CollectMainMenuButtons(mainRt);
        // 采集时可能已被隐藏，用 includeInactive 再找一次
        if (buttons.Count == 0)
        {
            foreach (var btn in mainRt.GetComponentsInChildren<Button>(true))
            {
                var loc = btn.GetComponentInChildren<LocalizedButtonText>(true);
                if (loc != null && loc.localizationKey == "Button_StartGame")
                    return btn.transform as RectTransform;
            }
            return null;
        }
        // 用「无限模式」按钮当锚点：子页叠在同一位置
        foreach (var btn in buttons)
        {
            var loc = btn.GetComponentInChildren<LocalizedButtonText>(true);
            if (loc != null && loc.localizationKey == "Button_StartGame")
                return btn.transform as RectTransform;
        }
        return buttons[0].transform as RectTransform;
    }

    TextMeshProUGUI AddLabel(Transform parent, string text, float size, Color color, float height)
    {
        var go = new GameObject("Label", typeof(RectTransform), typeof(TextMeshProUGUI), typeof(LayoutElement));
        go.transform.SetParent(parent, false);
        var le = go.GetComponent<LayoutElement>();
        le.preferredHeight = height;
        le.minHeight = height;
        var tmp = go.GetComponent<TextMeshProUGUI>();
        tmp.fontSize = size;
        tmp.color = color;
        tmp.alignment = TextAlignmentOptions.Center;
        tmp.verticalAlignment = VerticalAlignmentOptions.Middle;
        tmp.raycastTarget = false;
        LocalizationManager.SafeSetText(tmp, text, LocalizationManager.GetCurrentFont());
        return tmp;
    }

    Button AddButton(Transform parent, string text, UnityEngine.Events.UnityAction onClick)
    {
        var go = new GameObject("Btn", typeof(RectTransform), typeof(CanvasRenderer), typeof(Image), typeof(Button), typeof(LayoutElement));
        go.transform.SetParent(parent, false);
        var le = go.GetComponent<LayoutElement>();
        le.preferredHeight = 48f;
        le.minHeight = 48f;
        var img = go.GetComponent<Image>();
        img.color = new Color(1f, 1f, 1f, 0f);
        var btn = go.GetComponent<Button>();
        var nav = btn.navigation;
        nav.mode = Navigation.Mode.None;
        btn.navigation = nav;
        btn.targetGraphic = img;
        btn.onClick.AddListener(() =>
        {
            if (MusicManager.Instance != null) MusicManager.Instance.ButtonChioseMusic();
            onClick?.Invoke();
        });
        var labelGo = new GameObject("Label", typeof(RectTransform), typeof(TextMeshProUGUI));
        labelGo.transform.SetParent(go.transform, false);
        var tmp = labelGo.GetComponent<TextMeshProUGUI>();
        var rt = tmp.rectTransform;
        rt.anchorMin = Vector2.zero;
        rt.anchorMax = Vector2.one;
        rt.offsetMin = rt.offsetMax = Vector2.zero;
        tmp.alignment = TextAlignmentOptions.Center;
        tmp.verticalAlignment = VerticalAlignmentOptions.Middle;
        tmp.fontSize = 36f;
        tmp.color = Color.white;
        tmp.raycastTarget = false;
        LocalizationManager.SafeSetText(tmp, text, LocalizationManager.GetCurrentFont());
        var vis = go.AddComponent<HtmlMenuButtonVisual>();
        vis.Bind(tmp, SelectedYellow, Color.white);
        StyleMenuButton(btn);
        return btn;
    }

    void RefreshEndlessBest()
    {
        var tmp = endlessBestOverlay != null ? endlessBestOverlay : subBestTmp;
        if (tmp == null) return;
        string fmt = Loc("Endless_Lobby_Best", "最好成绩：{0}");
        LocalizationManager.SafeSetText(tmp, string.Format(fmt, SaveManager.GetEndlessBestScore()),
            LocalizationManager.GetCurrentFont());
        tmp.color = SelectedYellow;
        tmp.fontSize = 30f;
    }

    void RefreshLeaderboard()
    {
        if (subBodyTmp == null) return;
        var list = EndlessLeaderboardService.GetEntries();
        if (list == null || list.Count == 0)
        {
            LocalizationManager.SafeSetText(subBodyTmp, Loc("Leaderboard_Empty", "暂无记录"), LocalizationManager.GetCurrentFont());
        }
        else
        {
            var sb = new System.Text.StringBuilder();
            string row = Loc("Leaderboard_Row", "#{0}  {1}  {2}");
            int n = Mathf.Min(8, list.Count);
            for (int i = 0; i < n; i++)
            {
                var e = list[i];
                if (e == null) continue;
                if (sb.Length > 0) sb.Append('\n');
                string name = string.IsNullOrEmpty(e.playerName) ? Loc("Leaderboard_DefaultName", "玩家") : e.playerName;
                sb.AppendFormat(row, i + 1, name, e.score);
            }
            LocalizationManager.SafeSetText(subBodyTmp, sb.ToString(), LocalizationManager.GetCurrentFont());
        }
        subBodyTmp.color = Color.white;
        subBodyTmp.alignment = TextAlignmentOptions.Center;
    }

    static string Loc(string key, string fallback)
    {
        string t = LocalizationManager.GetText(key);
        return string.IsNullOrEmpty(t) || t == key ? fallback : t;
    }
}

/// <summary>菜单按钮选中/悬停：文字变黄并轻微放大。</summary>
public class HtmlMenuButtonVisual : MonoBehaviour,
    ISelectHandler, IDeselectHandler, IPointerEnterHandler, IPointerExitHandler, IPointerClickHandler
{
    TextMeshProUGUI label;
    Color selected;
    Color normal;
    Vector3 baseScale = Vector3.one;
    bool hovering;

    public void Bind(TextMeshProUGUI tmp, Color selectedColor, Color normalColor)
    {
        label = tmp;
        selected = selectedColor;
        normal = normalColor;
        baseScale = transform.localScale;
        Apply(false);
    }

    public void OnSelect(BaseEventData eventData) => Apply(true);
    public void OnDeselect(BaseEventData eventData) => Apply(hovering);
    public void OnPointerEnter(PointerEventData eventData)
    {
        if (!hovering && MusicManager.Instance != null)
            MusicManager.Instance.ButtonChioseMusic();
        hovering = true;
        Apply(true);
    }
    public void OnPointerExit(PointerEventData eventData)
    {
        hovering = false;
        Apply(false);
    }
    public void OnPointerClick(PointerEventData eventData)
    {
        if (HomeMenuCubeField.Instance != null)
            HomeMenuCubeField.Instance.BoomBurstScreen(eventData.position, 22);
    }

    void Apply(bool on)
    {
        if (label != null)
        {
            label.color = on ? selected : normal;
            label.fontStyle = FontStyles.Bold;
        }
        transform.DOKill();
        transform.DOScale(on ? baseScale * 1.04f : baseScale, 0.12f).SetEase(Ease.OutQuad);
    }
}
