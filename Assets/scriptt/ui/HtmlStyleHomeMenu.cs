using System.Collections;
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
    TextMeshProUGUI subMeRankTmp;
    TextMeshProUGUI subMeScoreTmp;
    readonly List<Button> subButtons = new List<Button>();
    bool leaderboardButtonEnsured;
    bool playModeSelectOpen;
    bool achRankSelectOpen;
    bool rankSelectOpen;
    bool settingsSelectOpen;
    RectTransform goldHeader;
    TextMeshProUGUI goldTmp;
    Image goldIcon;
    static Sprite s_coinSprite;
    const float GoldIconSlot = 30f;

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

    void OnEnable()
    {
        GoldWallet.OnChanged += RefreshGoldHeader;
    }

    void OnDisable()
    {
        GoldWallet.OnChanged -= RefreshGoldHeader;
    }

    void Start()
    {
        ApplyInitStyle();
        ApplyMainStyle();
        var main = UIManager.Instance != null ? UIManager.Instance.GetPanel("main") : null;
        if (main != null && main.activeInHierarchy)
            OnMainPanelShown();
    }

    /// <summary>启动白屏下把首页画布、背景贴图、线框方块先建好并画几帧。</summary>
    public IEnumerator CoPrewarmHome()
    {
        for (int i = 0; i < 60; i++)
        {
            if (UIManager.Instance != null && UIManager.Instance.GetPanel("main") != null)
                break;
            yield return null;
        }

        ApplyInitStyle();
        ApplyMainStyle();
        var main = UIManager.Instance != null ? UIManager.Instance.GetPanel("main") : null;
        if (main != null)
        {
            var mainRt = main.transform as RectTransform;
            EnsureSolidBackdrop(mainRt);
            EnsureWorldBackdrop(mainRt);
            EnsureUiCubes(mainRt);
            EnsureExtraMenuButtons();
        }
        Canvas.ForceUpdateCanvases();
        if (HomeMenuCubeField.Instance != null)
            HomeMenuCubeField.Instance.WarmRender();
        yield return null;
        if (HomeMenuCubeField.Instance != null)
            HomeMenuCubeField.Instance.WarmRender();
        yield return null;
    }

    public void OnMainPanelShown()
    {
        ApplyMainStyle();
        if (EventSystem.current != null)
            EventSystem.current.sendNavigationEvents = false;
        ShowMainMenuButtons();
        GoldSync.PullOnHome(this);
    }

    public void ShowMainMenuButtons()
    {
        HideSettingsPages();
        EndlessLeaderboardPageUi.Hide();
        ScoreRulesPageUi.Hide();
        AchievementRankPageUi.Hide();
        SkillListPageUi.Hide();
        playModeSelectOpen = false;
        achRankSelectOpen = false;
        rankSelectOpen = false;
        settingsSelectOpen = false;
        RestoreEndlessSceneButtons();
        SetSceneMenuButtonsVisible(true);
        SetLogoVisible(true);
        if (subpageRoot != null)
            subpageRoot.gameObject.SetActive(false);
        var main = UIManager.Instance != null ? UIManager.Instance.GetPanel("main") : null;
        if (main != null)
        {
            var mainRt = main.transform as RectTransform;
            EnsureSolidBackdrop(mainRt);
            EnsureWorldBackdrop(mainRt);
            EnsureUiCubes(mainRt);
        }
        EnsureExtraMenuButtons();
        LayoutMainMenuColumn();
        if (layoutRoutine != null)
            StopCoroutine(layoutRoutine);
        layoutRoutine = StartCoroutine(LayoutMainMenuNextFrame());
        SetMainMenuButtonsInteractableSafe(true);
        RegisterKeyboardNav();
        var mainRaise = UIManager.Instance != null ? UIManager.Instance.GetPanel("main") : null;
        if (mainRaise != null)
            RaiseMenuUiAboveDim(mainRaise.transform as RectTransform);
    }

    Coroutine layoutRoutine;

    IEnumerator LayoutMainMenuNextFrame()
    {
        yield return null;
        LayoutMainMenuColumn();
        RefreshEndlessModeLock();
        if (playModeSelectOpen)
            RegisterKeyboardNav();
        layoutRoutine = null;
    }

    /// <summary>开始游戏后：无限模式 / 关卡模式 / 返回。</summary>
    public void ShowPlayModeSelect()
    {
        HideSettingsPages();
        EndlessLeaderboardPageUi.Hide();
        ScoreRulesPageUi.Hide();
        AchievementRankPageUi.Hide();
        SkillListPageUi.Hide();
        RestoreEndlessSceneButtons();
        playModeSelectOpen = true;
        achRankSelectOpen = false;
        rankSelectOpen = false;
        settingsSelectOpen = false;
        SetLogoVisible(true);
        SetCubeAtmosphereVisible(true);
        if (subpageRoot != null)
            subpageRoot.gameObject.SetActive(false);
        var main = UIManager.Instance != null ? UIManager.Instance.GetPanel("main") : null;
        if (main != null)
        {
            var mainRt = main.transform as RectTransform;
            EnsureSolidBackdrop(mainRt);
            EnsureWorldBackdrop(mainRt);
            EnsureUiCubes(mainRt);
        }
        EnsureExtraMenuButtons();
        LayoutMainMenuColumn();
        if (layoutRoutine != null)
            StopCoroutine(layoutRoutine);
        layoutRoutine = StartCoroutine(LayoutMainMenuNextFrame());
        SetMainMenuButtonsInteractableSafe(true);
        RegisterKeyboardNav();
        if (main != null)
            RaiseMenuUiAboveDim(main.transform as RectTransform);
    }

    public void ShowScoreRules()
    {
        SetSceneMenuButtonsVisible(false);
        SetLogoVisible(false);
        SetMainMenuButtonsInteractableSafe(false);
        SetCubeAtmosphereVisible(false);
        HideSettingsPages();
        EndlessLeaderboardPageUi.Hide();
        AchievementRankPageUi.Hide();
        SkillListPageUi.Hide();
        ScoreRulesPageUi.Show();
    }

    public void ShowAchievementRank() => ShowAchRankSelect();

    /// <summary>个人中心：成就、技能列表、得分说明、返回。</summary>
    public void ShowAchRankSelect()
    {
        HideSettingsPages();
        EndlessLeaderboardPageUi.Hide();
        ScoreRulesPageUi.Hide();
        AchievementRankPageUi.Hide();
        SkillListPageUi.Hide();
        RestoreEndlessSceneButtons();
        playModeSelectOpen = false;
        achRankSelectOpen = true;
        rankSelectOpen = false;
        settingsSelectOpen = false;
        SetLogoVisible(true);
        SetCubeAtmosphereVisible(true);
        if (subpageRoot != null)
            subpageRoot.gameObject.SetActive(false);
        var main = UIManager.Instance != null ? UIManager.Instance.GetPanel("main") : null;
        if (main != null)
        {
            var mainRt = main.transform as RectTransform;
            EnsureSolidBackdrop(mainRt);
            EnsureWorldBackdrop(mainRt);
            EnsureUiCubes(mainRt);
        }
        EnsureExtraMenuButtons();
        LayoutMainMenuColumn();
        GoldSync.PullOnHome(this);
        if (layoutRoutine != null)
            StopCoroutine(layoutRoutine);
        layoutRoutine = StartCoroutine(LayoutMainMenuNextFrame());
        SetMainMenuButtonsInteractableSafe(true);
        RegisterKeyboardNav();
        if (main != null)
            RaiseMenuUiAboveDim(main.transform as RectTransform);
    }

    public void ShowAchievements()
    {
        SetSceneMenuButtonsVisible(false);
        SetLogoVisible(false);
        SetMainMenuButtonsInteractableSafe(false);
        SetCubeAtmosphereVisible(false);
        HideSettingsPages();
        EndlessLeaderboardPageUi.Hide();
        ScoreRulesPageUi.Hide();
        SkillListPageUi.Hide();
        AchievementRankPageUi.Show();
    }

    public void ShowSkillList()
    {
        SetSceneMenuButtonsVisible(false);
        SetLogoVisible(false);
        SetMainMenuButtonsInteractableSafe(false);
        SetCubeAtmosphereVisible(false);
        HideSettingsPages();
        EndlessLeaderboardPageUi.Hide();
        ScoreRulesPageUi.Hide();
        AchievementRankPageUi.Hide();
        SkillListPageUi.Show();
    }

    public void ShowEndlessLobby()
    {
        if (!DemoGate.IsEndlessUnlocked())
        {
            ShowPlayModeSelect();
            return;
        }
        var main = UIManager.Instance != null ? UIManager.Instance.GetPanel("main") : null;
        if (main == null) return;
        playModeSelectOpen = false;
        achRankSelectOpen = false;
        rankSelectOpen = false;
        settingsSelectOpen = false;
        ApplyMainStyle();
        if (subpageRoot != null)
            subpageRoot.gameObject.SetActive(false);
        // 无限大厅保留方块氛围 + 蒙层
        SetCubeAtmosphereVisible(true);
        EnterEndlessLobbyOnSceneButtons(main.transform);
    }

    /// <summary>排行：总得分排行、无限模式排行、返回。</summary>
    public void ShowRankSelect()
    {
        HideSettingsPages();
        EndlessLeaderboardPageUi.Hide();
        ScoreRulesPageUi.Hide();
        AchievementRankPageUi.Hide();
        SkillListPageUi.Hide();
        RestoreEndlessSceneButtons();
        playModeSelectOpen = false;
        achRankSelectOpen = false;
        rankSelectOpen = true;
        settingsSelectOpen = false;
        SetLogoVisible(true);
        SetCubeAtmosphereVisible(true);
        if (subpageRoot != null)
            subpageRoot.gameObject.SetActive(false);
        var main = UIManager.Instance != null ? UIManager.Instance.GetPanel("main") : null;
        if (main != null)
        {
            var mainRt = main.transform as RectTransform;
            EnsureSolidBackdrop(mainRt);
            EnsureWorldBackdrop(mainRt);
            EnsureUiCubes(mainRt);
        }
        EnsureExtraMenuButtons();
        LayoutMainMenuColumn();
        if (layoutRoutine != null)
            StopCoroutine(layoutRoutine);
        layoutRoutine = StartCoroutine(LayoutMainMenuNextFrame());
        SetMainMenuButtonsInteractableSafe(true);
        RegisterKeyboardNav();
        if (main != null)
            RaiseMenuUiAboveDim(main.transform as RectTransform);
    }

    public void ShowLeaderboard()
    {
        SetSceneMenuButtonsVisible(false);
        SetLogoVisible(false);
        SetMainMenuButtonsInteractableSafe(false);
        SetCubeAtmosphereVisible(false);
        HideSettingsPages();
        ScoreRulesPageUi.Hide();
        AchievementRankPageUi.Hide();
        SkillListPageUi.Hide();
        EndlessLeaderboardPageUi.ShowEndless();
    }

    public void ShowTotalScoreRank()
    {
        SetSceneMenuButtonsVisible(false);
        SetLogoVisible(false);
        SetMainMenuButtonsInteractableSafe(false);
        SetCubeAtmosphereVisible(false);
        HideSettingsPages();
        ScoreRulesPageUi.Hide();
        AchievementRankPageUi.Hide();
        SkillListPageUi.Hide();
        EndlessLeaderboardPageUi.ShowTotalScore();
    }

    static void HideSettingsPages()
    {
        LanguageSettingsPageUi.Hide();
        SettingsHubPageUi.Hide();
        KeyBindSettingsPageUi.Hide();
    }

    public void ShowLanguageSettings()
    {
        HideSettingsPages();
        EndlessLeaderboardPageUi.Hide();
        ScoreRulesPageUi.Hide();
        AchievementRankPageUi.Hide();
        SkillListPageUi.Hide();
        RestoreEndlessSceneButtons();
        playModeSelectOpen = false;
        achRankSelectOpen = false;
        rankSelectOpen = false;
        settingsSelectOpen = true;
        SetLogoVisible(true);
        SetCubeAtmosphereVisible(true);
        if (subpageRoot != null)
            subpageRoot.gameObject.SetActive(false);
        var main = UIManager.Instance != null ? UIManager.Instance.GetPanel("main") : null;
        if (main != null)
        {
            var mainRt = main.transform as RectTransform;
            EnsureSolidBackdrop(mainRt);
            EnsureWorldBackdrop(mainRt);
            EnsureUiCubes(mainRt);
        }
        EnsureExtraMenuButtons();
        LayoutMainMenuColumn();
        if (layoutRoutine != null)
            StopCoroutine(layoutRoutine);
        layoutRoutine = StartCoroutine(LayoutMainMenuNextFrame());
        SetMainMenuButtonsInteractableSafe(true);
        RegisterKeyboardNav();
        if (main != null)
            RaiseMenuUiAboveDim(main.transform as RectTransform);
    }

    public void OpenLanguageSettingsPage()
    {
        SetSceneMenuButtonsVisible(false);
        SetLogoVisible(false);
        SetMainMenuButtonsInteractableSafe(false);
        SetCubeAtmosphereVisible(false);
        EndlessLeaderboardPageUi.Hide();
        ScoreRulesPageUi.Hide();
        AchievementRankPageUi.Hide();
        SkillListPageUi.Hide();
        SettingsHubPageUi.Hide();
        KeyBindSettingsPageUi.Hide();
        LanguageSettingsPageUi.Show();
    }

    public void OpenKeyBindSettingsPage()
    {
        SetSceneMenuButtonsVisible(false);
        SetLogoVisible(false);
        SetMainMenuButtonsInteractableSafe(false);
        SetCubeAtmosphereVisible(false);
        EndlessLeaderboardPageUi.Hide();
        ScoreRulesPageUi.Hide();
        AchievementRankPageUi.Hide();
        SkillListPageUi.Hide();
        SettingsHubPageUi.Hide();
        LanguageSettingsPageUi.Hide();
        KeyBindSettingsPageUi.Show();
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
        if (on && Instance != null)
            Instance.RefreshEndlessModeLock();
    }

    void RegisterKeyboardNav()
    {
        var main = UIManager.Instance != null ? UIManager.Instance.GetPanel("main") : null;
        if (main == null) return;
        var buttons = CollectMainMenuButtons(main.transform);
        RefreshEndlessModeLock();
        buttons.RemoveAll(b => b == null || !b.gameObject.activeInHierarchy || !b.interactable);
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
        "Button_EndlessMode",
        "Button_LevelSelect",
        "Button_Achievements",
        "Button_SkillList",
        "Button_ScoreRules",
        "Button_TotalScoreRank",
        "Button_EndlessRank",
        "Button_Leaderboard",
        "Button_LanguageSettings",
        "Button_KeySettings",
        "Button_Back",
        "Button_Tutorial",
        "Button_PersonalCenter",
        "Button_Settings",
        "Button_PracticeMode",
        "Button_GuidedMode",
        "Button_ExitGame",
    };

    static bool IsPlayModeSelectKey(string key)
    {
        return key == "Button_EndlessMode"
            || key == "Button_LevelSelect"
            || key == "Button_Back";
    }

    static bool IsAchRankSelectKey(string key)
    {
        return key == "Button_Achievements"
            || key == "Button_SkillList"
            || key == "Button_ScoreRules"
            || key == "Button_Back";
    }

    static bool IsRankSelectKey(string key)
    {
        return key == "Button_TotalScoreRank"
            || key == "Button_EndlessRank"
            || key == "Button_Leaderboard"
            || key == "Button_Back";
    }

    static bool IsSettingsSelectKey(string key)
    {
        return key == "Button_LanguageSettings"
            || key == "Button_KeySettings"
            || key == "Button_Back";
    }

    static bool ShouldShowOnCurrentMenu(string key, bool playModeSelect, bool achRankSelect, bool rankSelect, bool settingsSelect)
    {
        if (string.IsNullOrEmpty(key)) return false;
        if (playModeSelect) return IsPlayModeSelectKey(key);
        if (achRankSelect) return IsAchRankSelectKey(key);
        if (rankSelect) return IsRankSelectKey(key);
        if (settingsSelect) return IsSettingsSelectKey(key);
        if (key == "Button_Leaderboard" || key == "Button_EndlessRank" || key == "Button_TotalScoreRank"
            || key == "Button_Achievements" || key == "Button_SkillList" || key == "Button_ScoreRules"
            || key == "Button_LanguageSettings" || key == "Button_KeySettings")
            return false;
        return !IsPlayModeSelectKey(key);
    }

    static string MenuKeyOf(Button btn)
    {
        var loc = btn != null ? btn.GetComponentInChildren<LocalizedButtonText>(true) : null;
        return loc != null ? loc.localizationKey : "";
    }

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
            // 只收主菜单白名单，排除设置页等其它 Button_*
            if (MenuKeyRank(btn) >= 1000) continue;
            if (!btn.interactable
                && !(MenuKeyOf(btn) == "Button_EndlessMode" && !DemoGate.IsEndlessUnlocked()))
                btn.interactable = true;
            list.Add(btn);
        }
        list.Sort((a, b) =>
        {
            int ia = MenuKeyRank(a);
            int ib = MenuKeyRank(b);
            if (ia != ib) return ia.CompareTo(ib);
            return b.transform.GetSiblingIndex().CompareTo(a.transform.GetSiblingIndex());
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
        // 清掉之前实验留下的运行时菜单柱（保留 HtmlMainMenuBoard）
        DestroyIfExists(main.transform, "HtmlHomeColumn");
        DestroyIfExists(main.transform, "HtmlEndlessLobby");
        DestroyIfExists(main.transform, "HtmlLeaderboard");
        DestroyIfExists(main.transform, "HtmlBtn_Leaderboard");
        DestroyIfExists(main.transform, "HtmlMainMenuGrid");
        // LeaderboardButton / ScoreRulesButton / HtmlMainMenuBoard 由布局管理，这里不删
        DestroyIfExists(main.transform, "HtmlHomeSubpage");
        DestroyIfExists(main.transform, "HtmlEndlessBest");
        subpageRoot = null;
        endlessBestOverlay = null;
        styledMain = true;
    }

    void SetLogoVisible(bool on)
    {
        var main = UIManager.Instance != null ? UIManager.Instance.GetPanel("main") : null;
        if (main == null) return;
        foreach (Transform child in main.transform)
        {
            if (child != null && child.name == "Image")
                child.gameObject.SetActive(on);
        }
    }

    static void DestroyIfExists(Transform parent, string name)
    {
        var t = parent.Find(name);
        if (t != null) Object.Destroy(t.gameObject);
    }

    static Transform FindDeepChild(Transform root, string name)
    {
        if (root == null || string.IsNullOrEmpty(name)) return null;
        if (root.name == name) return root;
        for (int i = 0; i < root.childCount; i++)
        {
            var found = FindDeepChild(root.GetChild(i), name);
            if (found != null) return found;
        }
        return null;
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

    public static Texture2D BuildHtmlWorldTexture(int w, int h)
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
        int cellI = Mathf.Max(1, Mathf.RoundToInt(cell));
        var px = new Color[w * h];
        for (int y = 0; y < h; y++)
        {
            float v = y / (float)(h - 1);
            for (int x = 0; x < w; x++)
            {
                float u = x / (float)(w - 1);
                float dx = (u - 0.5f) / 0.35f;
                float dy = (v - 0.60f) / 0.25f;
                float radial = 1f - Mathf.Clamp01(Mathf.Sqrt(dx * dx + dy * dy));
                radial *= radial;
                Color c = Color.Lerp(Color.black, center, radial * 0.85f);
                float mask = Mathf.Clamp01(1f - Mathf.Sqrt(dx * dx + dy * dy) * 0.55f);
                mask = Mathf.Pow(mask, 1.4f) * 0.7f;
                bool onH = (y % cellI) == 0;
                bool onV = (x % cellI) == 0;
                if (onH)
                    c = Color.Lerp(c, new Color(cyanLine.r, cyanLine.g, cyanLine.b, 1f), cyanLine.a * mask * 8f);
                if (onV)
                    c = Color.Lerp(c, new Color(greenLine.r, greenLine.g, greenLine.b, 1f), greenLine.a * mask * 8f);
                px[y * w + x] = c;
            }
        }
        tex.SetPixels(px);
        tex.Apply(false, true);
        return tex;
    }

    void EnsureUiCubes(RectTransform mainRt)
    {
        if (mainRt == null) return;
        var old = mainRt.Find("HtmlUiCubes");
        if (old != null) Destroy(old.gameObject);
        HomeMenuCubeField.Ensure(mainRt);
        if (HomeMenuCubeField.Instance != null)
            HomeMenuCubeField.Instance.SetActive(true);
        EnsureCubeDim(mainRt, true);
    }

    /// <summary>方块层与菜单 UI 之间的暗蒙层，压低线框亮度。</summary>
    void EnsureCubeDim(RectTransform mainRt, bool visible)
    {
        if (mainRt == null) return;
        const string dimName = "HtmlCubeDim";
        Transform dim = mainRt.Find(dimName);
        if (dim == null)
        {
            var go = new GameObject(dimName, typeof(RectTransform), typeof(CanvasRenderer), typeof(Image));
            go.transform.SetParent(mainRt, false);
            dim = go.transform;
            var rt = go.GetComponent<RectTransform>();
            rt.anchorMin = Vector2.zero;
            rt.anchorMax = Vector2.one;
            rt.offsetMin = rt.offsetMax = Vector2.zero;
        }

        var img = dim.GetComponent<Image>();
        if (img == null) img = dim.gameObject.AddComponent<Image>();
        img.color = new Color(0f, 0f, 0f, 0.48f);
        img.raycastTarget = false;

        var cube = mainRt.Find("HtmlCubeLayer");
        if (cube != null)
            dim.SetSiblingIndex(cube.GetSiblingIndex() + 1);

        dim.gameObject.SetActive(visible);
        if (visible)
            RaiseMenuUiAboveDim(mainRt);
    }

    /// <summary>Logo / 菜单板放在蒙层之上，避免标题也被压暗。</summary>
    static void RaiseMenuUiAboveDim(RectTransform mainRt)
    {
        if (mainRt == null) return;
        var dim = mainRt.Find("HtmlCubeDim");
        if (dim == null) return;

        var toRaise = new List<Transform>();
        for (int i = 0; i < mainRt.childCount; i++)
        {
            var child = mainRt.GetChild(i);
            if (child == null || child == dim) continue;
            string n = child.name;
            if (n == "HtmlSolidBackdrop" || n == "HtmlWorldLayer"
                || n == "HtmlCubeLayer" || n == "HtmlCubeDim")
                continue;
            toRaise.Add(child);
        }
        for (int i = 0; i < toRaise.Count; i++)
            toRaise[i].SetAsLastSibling();
    }

    void SetCubeAtmosphereVisible(bool on)
    {
        if (HomeMenuCubeField.Instance != null)
            HomeMenuCubeField.Instance.SetActive(on);
        var main = UIManager.Instance != null ? UIManager.Instance.GetPanel("main") : null;
        if (main != null)
            EnsureCubeDim(main.transform as RectTransform, on);
    }

    void StyleMenuButton(Button btn)
    {
        if (btn == null) return;

        var img = btn.GetComponent<Image>();
        if (img == null) img = btn.gameObject.AddComponent<Image>();
        // 深色不透明底，挡住后方飘动的线框方块
        img.color = new Color(0.02f, 0.03f, 0.05f, 0.94f);
        img.raycastTarget = true;
        btn.targetGraphic = img;

        // 去掉旧 Outline，改用锐利 1px 描边框
        var oldOl = btn.GetComponent<Outline>();
        if (oldOl != null) Object.Destroy(oldOl);
        EnsureCyberFrame(btn.transform);

        var nav = btn.navigation;
        nav.mode = Navigation.Mode.None;
        btn.navigation = nav;
        btn.transition = Selectable.Transition.None;

        var tmp = FindMenuButtonLabel(btn.transform);
        if (tmp == null) return;
        // 场景里开了 Auto Size（min18/max72），会把字号改回去；必须关掉
        tmp.enableAutoSizing = false;
        tmp.fontStyle = FontStyles.Bold;
        // 关掉 Auto Size 后固定字号（原先场景 min=18 会把字撑到 40+，所以看起来「没改」）
        float size = LocalizationManager.IsChineseLanguage() ? 22f : 20f;
        tmp.fontSize = size;
        tmp.characterSpacing = LocalizationManager.IsChineseLanguage() ? 2f : 6f;
        tmp.alignment = TextAlignmentOptions.Center;
        tmp.verticalAlignment = VerticalAlignmentOptions.Middle;
        tmp.color = BoomCyan;
        tmp.ForceMeshUpdate(true);

        var startBu = btn.GetComponent<StartBu>();
        if (startBu != null)
        {
            startBu.selectedColor = SelectedYellow;
            startBu.normalColor = BoomCyan;
            if (startBu.textElement == null) startBu.textElement = tmp;
        }

        var vis = btn.GetComponent<HtmlMenuButtonVisual>();
        if (vis == null)
            vis = btn.gameObject.AddComponent<HtmlMenuButtonVisual>();
        vis.Bind(tmp, img, null, SelectedYellow, BoomCyan, BoomCyan);
    }

    /// <summary>直角青绿描边框（对齐 FRIENDS / LOCAL 那种细线框）。</summary>
    static void EnsureCyberFrame(Transform btn)
    {
        if (btn == null) return;
        Transform frame = btn.Find("CyberFrame");
        if (frame == null)
        {
            var go = new GameObject("CyberFrame", typeof(RectTransform));
            go.transform.SetParent(btn, false);
            go.transform.SetAsFirstSibling();
            frame = go.transform;
            var frt = go.GetComponent<RectTransform>();
            frt.anchorMin = Vector2.zero;
            frt.anchorMax = Vector2.one;
            frt.offsetMin = frt.offsetMax = Vector2.zero;

            AddFrameEdge(frame, "T", true, true);
            AddFrameEdge(frame, "B", true, false);
            AddFrameEdge(frame, "L", false, true);
            AddFrameEdge(frame, "R", false, false);
        }
        frame.gameObject.SetActive(true);
        SetCyberFrameColor(frame, BoomCyan, 0.95f);
    }

    static void AddFrameEdge(Transform parent, string name, bool horizontal, bool start)
    {
        var go = new GameObject(name, typeof(RectTransform), typeof(CanvasRenderer), typeof(Image));
        go.transform.SetParent(parent, false);
        var rt = go.GetComponent<RectTransform>();
        const float thick = 2f;
        if (horizontal)
        {
            rt.anchorMin = start ? new Vector2(0f, 1f) : new Vector2(0f, 0f);
            rt.anchorMax = start ? new Vector2(1f, 1f) : new Vector2(1f, 0f);
            rt.pivot = start ? new Vector2(0.5f, 1f) : new Vector2(0.5f, 0f);
            rt.sizeDelta = new Vector2(0f, thick);
        }
        else
        {
            rt.anchorMin = start ? new Vector2(0f, 0f) : new Vector2(1f, 0f);
            rt.anchorMax = start ? new Vector2(0f, 1f) : new Vector2(1f, 1f);
            rt.pivot = start ? new Vector2(0f, 0.5f) : new Vector2(1f, 0.5f);
            rt.sizeDelta = new Vector2(thick, 0f);
        }
        rt.anchoredPosition = Vector2.zero;
        var img = go.GetComponent<Image>();
        img.raycastTarget = false;
        img.color = BoomCyan;
    }

    static void SetCyberFrameColor(Transform frame, Color c, float a)
    {
        if (frame == null) return;
        var col = new Color(c.r, c.g, c.b, a);
        for (int i = 0; i < frame.childCount; i++)
        {
            var img = frame.GetChild(i).GetComponent<Image>();
            if (img != null) img.color = col;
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
        var board = main.transform.Find(MenuBoardName);
        if (board != null)
            board.gameObject.SetActive(on);
    }

    /// <summary>确保排行榜 / 得分说明按钮存在（位置由两列布局统一安排）。</summary>
    void EnsureExtraMenuButtons()
    {
        if (endlessLobbyUsingSceneButtons) return;
        var main = UIManager.Instance != null ? UIManager.Instance.GetPanel("main") : null;
        if (main == null) return;

        EnsureClonedMenuButton(
            main.transform,
            "SkillListButton",
            "Button_SkillList",
            Loc("Button_SkillList", "技能列表"),
            ShowSkillList);

        EnsureClonedMenuButton(
            main.transform,
            "PersonalCenterButton",
            "Button_PersonalCenter",
            Loc("Button_PersonalCenter", "个人中心"),
            ShowAchRankSelect);

        EnsureClonedMenuButton(
            main.transform,
            "ScoreRulesButton",
            "Button_ScoreRules",
            Loc("Button_ScoreRules", "得分说明"),
            ShowScoreRules);

        if (FindMenuButtonByKey(main.transform, "Button_ExitGame") == null)
        {
            EnsureClonedMenuButton(
                main.transform,
                "ExitGameButton",
                "Button_ExitGame",
                Loc("Button_ExitGame", "退出游戏"),
                () => UIManager.Instance?.OnQuitButtonClicked());
        }

        EnsureClonedMenuButton(
            main.transform,
            "EndlessModeButton",
            "Button_EndlessMode",
            Loc("Button_EndlessMode", "无限模式"),
            () => UIManager.Instance?.OpenEndlessLobby());

        EnsureClonedMenuButton(
            main.transform,
            "PlayModeBackButton",
            "Button_Back",
            Loc("Button_Back", "返回"),
            ShowMainMenuButtons);

        EnsureClonedMenuButton(
            main.transform,
            "LanguageSettingsButton",
            "Button_LanguageSettings",
            Loc("Button_LanguageSettings", "语言设置"),
            OpenLanguageSettingsPage);

        EnsureClonedMenuButton(
            main.transform,
            "KeySettingsButton",
            "Button_KeySettings",
            Loc("Button_KeySettings", "按键说明"),
            OpenKeyBindSettingsPage);

        BindHomeStartButton(main.transform);
        if (FindMenuButtonByKey(main.transform, "Button_Tutorial") == null)
        {
            EnsureClonedMenuButton(
                main.transform,
                "AchievementRankButton",
                "Button_Tutorial",
                Loc("Button_Tutorial", "排行"),
                ShowRankSelect);
        }
        BindRankButton(main.transform);

        EnsureClonedMenuButton(
            main.transform,
            "AchievementsButton",
            "Button_Achievements",
            Loc("Button_Achievements", "成就"),
            ShowAchievements);

        EnsureClonedMenuButton(
            main.transform,
            "TotalScoreRankButton",
            "Button_TotalScoreRank",
            Loc("Button_TotalScoreRank", "总得分排行"),
            ShowTotalScoreRank);

        EnsureClonedMenuButton(
            main.transform,
            "LeaderboardButton",
            "Button_EndlessRank",
            Loc("Button_EndlessRank", "无限模式排行"),
            ShowLeaderboard);
    }

    void BindRankButton(Transform main)
    {
        var btn = FindMenuButtonByKey(main, "Button_Tutorial");
        if (btn == null) return;
        btn.onClick = new Button.ButtonClickedEvent();
        btn.onClick.AddListener(UiButtonClickSfx.PlayClick);
        btn.onClick.AddListener(ShowRankSelect);
        var tmp = btn.GetComponentInChildren<TextMeshProUGUI>(true);
        if (tmp != null)
            tmp.text = Loc("Button_Tutorial", "排行");
    }

    void BindHomeStartButton(Transform main)
    {
        var start = FindMenuButtonByKey(main, "Button_StartGame");
        if (start == null) return;
        start.onClick = new Button.ButtonClickedEvent();
        start.onClick.AddListener(UiButtonClickSfx.PlayClick);
        start.onClick.AddListener(() => UIManager.Instance?.OnStartButtonClicked());
    }

    void EnsureClonedMenuButton(
        Transform main,
        string objectName,
        string locKey,
        string label,
        UnityEngine.Events.UnityAction onClick)
    {
        Button template = FindMenuButtonByKey(main, "Button_Settings");
        if (template == null)
            template = FindMenuButtonByKey(main, "Button_StartGame");
        if (template == null) return;
        var templateRt = template.transform as RectTransform;
        if (templateRt == null) return;

        Transform existing = FindDeepChild(main, objectName);
        if (existing == null && templateRt.parent != null)
            existing = FindDeepChild(templateRt.parent, objectName);

        GameObject go;
        if (existing != null)
        {
            go = existing.gameObject;
            go.SetActive(true);
        }
        else
        {
            Transform parent = templateRt.parent != null ? templateRt.parent : main;
            go = Object.Instantiate(template.gameObject, parent);
            go.name = objectName;
            go.SetActive(true);
            var cloneRt = go.transform as RectTransform;
            if (cloneRt != null)
            {
                cloneRt.anchorMin = templateRt.anchorMin;
                cloneRt.anchorMax = templateRt.anchorMax;
                cloneRt.pivot = templateRt.pivot;
                cloneRt.sizeDelta = templateRt.sizeDelta;
                cloneRt.localScale = templateRt.localScale;
                cloneRt.SetSiblingIndex(templateRt.GetSiblingIndex() + 1);
            }
            foreach (var c in go.GetComponents<StartBu>())
                Object.Destroy(c);
            Debug.Log("[HtmlStyleHomeMenu] 已创建菜单按钮 " + objectName + " → " + locKey);
        }

        var loc = go.GetComponentInChildren<LocalizedButtonText>(true);
        if (loc != null)
            loc.localizationKey = locKey;

        var tmp = go.GetComponentInChildren<TextMeshProUGUI>(true);
        if (tmp != null)
        {
            // 直接复用模板按钮字体（场景里已证明能显示汉字）
            var templateTmp = template.GetComponentInChildren<TextMeshProUGUI>(true);
            if (templateTmp != null && templateTmp.font != null)
            {
                tmp.font = templateTmp.font;
                if (templateTmp.fontSharedMaterial != null)
                    tmp.fontSharedMaterial = templateTmp.fontSharedMaterial;
            }
            tmp.enableAutoSizing = false;
            tmp.text = label;
            try { tmp.ForceMeshUpdate(true); } catch { /* ignore */ }
        }

        var btn = go.GetComponent<Button>();
        if (btn != null)
        {
            btn.onClick = new Button.ButtonClickedEvent();
            btn.onClick.AddListener(() =>
            {
                UiButtonClickSfx.PlayClick();
                onClick?.Invoke();
            });
            var vis = btn.GetComponent<HtmlMenuButtonVisual>();
            if (vis != null) Object.Destroy(vis);
            StyleMenuButton(btn);
        }

        // Style 之后再盖一次字+字体，防止 LocalizedButtonText / Style 把汉字字体弄丢
        tmp = go.GetComponentInChildren<TextMeshProUGUI>(true);
        if (tmp != null)
        {
            var templateTmp = template.GetComponentInChildren<TextMeshProUGUI>(true);
            if (templateTmp != null && templateTmp.font != null)
            {
                tmp.font = templateTmp.font;
                if (templateTmp.fontSharedMaterial != null)
                    tmp.fontSharedMaterial = templateTmp.fontSharedMaterial;
            }
            tmp.enableAutoSizing = false;
            tmp.text = label;
            tmp.color = BoomCyan;
            try { tmp.ForceMeshUpdate(true); } catch { /* ignore */ }
        }

        if (objectName == "LeaderboardButton")
            leaderboardButtonEnsured = true;
    }

    const string MenuBoardName = "HtmlMainMenuBoard";

    void EnsureGoldHeader(RectTransform listRt)
    {
        if (goldHeader != null)
        {
            if (goldHeader.parent != listRt)
                goldHeader.SetParent(listRt, false);
            return;
        }

        var go = new GameObject("GoldHeader", typeof(RectTransform), typeof(LayoutElement));
        go.transform.SetParent(listRt, false);
        goldHeader = go.GetComponent<RectTransform>();
        var le = go.GetComponent<LayoutElement>();
        le.minHeight = 48f;
        le.preferredHeight = 48f;
        le.flexibleWidth = 1f;
        le.flexibleHeight = 0f;

        var tmpGo = new GameObject("GoldLine", typeof(RectTransform), typeof(CanvasRenderer), typeof(TextMeshProUGUI));
        tmpGo.transform.SetParent(go.transform, false);
        StretchFull(tmpGo.GetComponent<RectTransform>());
        goldTmp = tmpGo.GetComponent<TextMeshProUGUI>();
        goldTmp.raycastTarget = false;
        goldTmp.richText = true;
        goldTmp.extraPadding = true;
        goldTmp.enableWordWrapping = false;
        goldTmp.overflowMode = TextOverflowModes.Overflow;
        goldTmp.enableAutoSizing = false;
        goldTmp.fontSize = 22f;
        goldTmp.alignment = TextAlignmentOptions.Center;
        goldTmp.verticalAlignment = VerticalAlignmentOptions.Middle;

        goldIcon = new GameObject("GoldIcon", typeof(RectTransform), typeof(CanvasRenderer), typeof(Image)).GetComponent<Image>();
        goldIcon.transform.SetParent(goldTmp.transform, false);
        goldIcon.raycastTarget = false;
        goldIcon.preserveAspect = true;
        goldIcon.color = Color.white;
    }

    void RefreshGoldHeader()
    {
        if (goldTmp == null)
            return;
        goldTmp.fontSize = 22f;
        goldTmp.color = Color.white;
        string label = Loc("Profile_Gold", "金币");
        string hex = ColorUtility.ToHtmlStringRGB(SelectedYellow);
        LocalizationManager.SafeSetText(
            goldTmp,
            "<space=" + GoldIconSlot.ToString("0.##") + ">"
                + label + "：<color=#" + hex + ">" + GameUtils.FormatHudK(GoldWallet.Get()) + "</color>",
            LocalizationManager.GetCurrentFont());
        goldTmp.richText = true;
        if (goldIcon != null)
        {
            goldIcon.sprite = GetCoinSprite();
            goldIcon.color = Color.white;
            goldIcon.preserveAspect = true;
        }
        if (goldHeader != null && goldHeader.gameObject.activeInHierarchy)
            LayoutGoldIcon();
    }

    void LayoutGoldIcon()
    {
        if (goldTmp == null || goldIcon == null)
            return;
        goldTmp.ForceMeshUpdate();
        TMP_TextInfo ti = goldTmp.textInfo;
        if (ti == null || ti.characterCount <= 0)
            return;

        TMP_CharacterInfo glyph = default;
        bool found = false;
        for (int i = 0; i < ti.characterCount; i++)
        {
            TMP_CharacterInfo c = ti.characterInfo[i];
            if (!c.isVisible)
                continue;
            glyph = c;
            found = true;
            break;
        }
        if (!found)
        {
            goldIcon.enabled = false;
            return;
        }

        goldIcon.enabled = true;
        float h = Mathf.Clamp(glyph.topRight.y - glyph.bottomLeft.y, 18f, 28f);
        float y = (glyph.topRight.y + glyph.bottomLeft.y) * 0.5f;
        float x = glyph.bottomLeft.x - GoldIconSlot * 0.5f;
        var rt = goldIcon.rectTransform;
        rt.anchorMin = rt.anchorMax = new Vector2(0.5f, 0.5f);
        rt.pivot = new Vector2(0.5f, 0.5f);
        rt.sizeDelta = new Vector2(h, h);
        rt.localRotation = Quaternion.identity;
        rt.localScale = Vector3.one;
        rt.localPosition = new Vector3(x, y, 0f);
    }

    static Sprite GetCoinSprite()
    {
        if (s_coinSprite != null)
            return s_coinSprite;
        var src = Resources.Load<Texture2D>("UI/skill_coin");
        if (src == null)
            return null;
        var tex = new Texture2D(src.width, src.height, TextureFormat.RGBA32, false);
        tex.filterMode = FilterMode.Bilinear;
        tex.wrapMode = TextureWrapMode.Clamp;
        Color[] px = src.GetPixels();
        for (int i = 0; i < px.Length; i++)
        {
            if (px[i].r < 0.08f && px[i].g < 0.08f && px[i].b < 0.08f)
                px[i] = Color.clear;
        }
        tex.SetPixels(px);
        tex.Apply(false, false);
        s_coinSprite = Sprite.Create(tex, new Rect(0f, 0f, tex.width, tex.height), new Vector2(0.5f, 0.5f), 100f);
        s_coinSprite.name = "skill_coin";
        return s_coinSprite;
    }

    /// <summary>主菜单：单列 + 描边面板。</summary>
    void LayoutMainMenuColumn()
    {
        if (endlessLobbyUsingSceneButtons) return;
        var main = UIManager.Instance != null ? UIManager.Instance.GetPanel("main") : null;
        if (main == null) return;

        var buttons = CollectMainMenuButtons(main.transform);
        var active = new List<Button>();
        for (int i = 0; i < buttons.Count; i++)
        {
            var btn = buttons[i];
            if (btn == null) continue;
            bool show = ShouldShowOnCurrentMenu(MenuKeyOf(btn), playModeSelectOpen, achRankSelectOpen, rankSelectOpen, settingsSelectOpen);
            btn.gameObject.SetActive(show);
            if (show) active.Add(btn);
        }
        if (active.Count == 0)
        {
            Debug.LogWarning("[HtmlStyleHomeMenu] 单列布局：未找到主菜单按钮");
            return;
        }

        var boardRt = EnsureMenuBoard(main.transform as RectTransform);
        var listRt = boardRt.Find("List") as RectTransform;
        if (listRt == null) listRt = boardRt;

        var vlg = listRt.GetComponent<VerticalLayoutGroup>();
        if (vlg == null) vlg = listRt.gameObject.AddComponent<VerticalLayoutGroup>();
        vlg.enabled = true;
        vlg.spacing = 14f;
        vlg.padding = new RectOffset(8, 8, 8, 8);
        vlg.childAlignment = TextAnchor.UpperCenter;
        vlg.childControlWidth = true;
        vlg.childControlHeight = true;
        vlg.childForceExpandWidth = true;
        vlg.childForceExpandHeight = false;

        const float btnH = 58f;
        for (int i = 0; i < active.Count; i++)
        {
            var btn = active[i];
            var rt = btn.transform as RectTransform;
            if (rt == null) continue;
            rt.SetParent(listRt, false);
            rt.localScale = Vector3.one;
            rt.localRotation = Quaternion.identity;
            rt.anchorMin = new Vector2(0f, 1f);
            rt.anchorMax = new Vector2(1f, 1f);
            rt.pivot = new Vector2(0.5f, 1f);
            rt.sizeDelta = new Vector2(0f, btnH);
            rt.SetSiblingIndex(i);

            var le = btn.GetComponent<LayoutElement>();
            if (le == null) le = btn.gameObject.AddComponent<LayoutElement>();
            le.ignoreLayout = false;
            le.minHeight = btnH;
            le.preferredHeight = btnH;
            le.flexibleWidth = 1f;
            StyleMenuButton(btn);
        }

        const float goldH = 48f;
        bool showGold = achRankSelectOpen;
        if (showGold)
        {
            EnsureGoldHeader(listRt);
            goldHeader.gameObject.SetActive(true);
            goldHeader.SetSiblingIndex(0);
            RefreshGoldHeader();
        }
        else if (goldHeader != null)
        {
            goldHeader.gameObject.SetActive(false);
        }

        float goldBlock = showGold ? goldH + vlg.spacing : 0f;
        float boardH = vlg.padding.top + vlg.padding.bottom
            + goldBlock
            + active.Count * btnH
            + Mathf.Max(0, active.Count - 1) * vlg.spacing
            + 8f;
        boardRt.sizeDelta = new Vector2(400f, Mathf.Clamp(boardH, 180f, 720f));
        boardRt.anchoredPosition = new Vector2(0f, -86f); // 相对原先再下移 50

        Canvas.ForceUpdateCanvases();
        LayoutRebuilder.ForceRebuildLayoutImmediate(boardRt);
        if (showGold)
            LayoutGoldIcon();
        RefreshEndlessModeLock();
    }

    const string EndlessLockMaskName = "EndlessLockMask";

    /// <summary>无限模式按钮仍显示「无限模式」，蒙层只提示通关第 7 关后可玩。</summary>
    void RefreshEndlessModeLock()
    {
        var main = UIManager.Instance != null ? UIManager.Instance.GetPanel("main") : null;
        if (main == null) return;
        var btn = FindMenuButtonByKey(main.transform, "Button_EndlessMode");
        if (btn == null) return;

        bool unlocked = DemoGate.IsEndlessUnlocked();
        var mask = EnsureEndlessLockMask(btn.transform);
        if (mask != null)
            mask.gameObject.SetActive(!unlocked);
        if (!unlocked)
            btn.interactable = false;
        ApplyEndlessLabelLayout(btn.transform, unlocked);
    }

    static TextMeshProUGUI FindMenuButtonLabel(Transform btn)
    {
        if (btn == null) return null;
        var tmps = btn.GetComponentsInChildren<TextMeshProUGUI>(true);
        for (int i = 0; i < tmps.Length; i++)
        {
            var tmp = tmps[i];
            if (tmp == null) continue;
            if (tmp.transform.parent != null && tmp.transform.parent.name == EndlessLockMaskName)
                continue;
            if (tmp.gameObject.name == "Hint") continue;
            return tmp;
        }
        return null;
    }

    static void ApplyEndlessLabelLayout(Transform btn, bool unlocked)
    {
        var label = FindMenuButtonLabel(btn);
        if (label == null) return;
        var rt = label.rectTransform;
        if (unlocked)
        {
            StretchFull(rt);
            label.verticalAlignment = VerticalAlignmentOptions.Middle;
            label.color = BoomCyan;
            return;
        }

        rt.anchorMin = new Vector2(0f, 0.42f);
        rt.anchorMax = Vector2.one;
        rt.offsetMin = new Vector2(8f, 0f);
        rt.offsetMax = new Vector2(-8f, -2f);
        label.verticalAlignment = VerticalAlignmentOptions.Bottom;
        label.color = new Color(BoomCyan.r, BoomCyan.g, BoomCyan.b, 0.92f);
    }

    RectTransform EnsureEndlessLockMask(Transform btn)
    {
        if (btn == null) return null;
        var existing = btn.Find(EndlessLockMaskName) as RectTransform;
        if (existing == null)
        {
            var go = new GameObject(EndlessLockMaskName, typeof(RectTransform), typeof(CanvasRenderer), typeof(Image));
            go.transform.SetParent(btn, false);
            existing = go.GetComponent<RectTransform>();

            var sink = go.AddComponent<Button>();
            sink.transition = Selectable.Transition.None;
            var nav = sink.navigation;
            nav.mode = Navigation.Mode.None;
            sink.navigation = nav;

            var tmpGo = new GameObject("Hint", typeof(RectTransform), typeof(CanvasRenderer), typeof(TextMeshProUGUI));
            tmpGo.transform.SetParent(go.transform, false);
        }

        existing.anchorMin = Vector2.zero;
        existing.anchorMax = Vector2.one;
        existing.offsetMin = existing.offsetMax = Vector2.zero;
        existing.SetAsLastSibling();

        var img = existing.GetComponent<Image>();
        if (img != null)
        {
            img.color = new Color(0.01f, 0.02f, 0.04f, 0.46f);
            img.raycastTarget = true;
        }

        var hintRt = existing.Find("Hint") as RectTransform;
        if (hintRt != null)
        {
            hintRt.anchorMin = new Vector2(0f, 0f);
            hintRt.anchorMax = new Vector2(1f, 0.46f);
            hintRt.offsetMin = new Vector2(8f, 4f);
            hintRt.offsetMax = new Vector2(-8f, 0f);
        }

        var hint = hintRt != null ? hintRt.GetComponent<TextMeshProUGUI>() : null;
        if (hint != null)
        {
            hint.raycastTarget = false;
            hint.enableWordWrapping = true;
            hint.overflowMode = TextOverflowModes.Ellipsis;
            hint.enableAutoSizing = true;
            hint.fontSizeMin = 11f;
            hint.fontSizeMax = 15f;
            hint.fontStyle = FontStyles.Bold;
            hint.alignment = TextAlignmentOptions.Center;
            hint.verticalAlignment = VerticalAlignmentOptions.Top;
            hint.color = SelectedYellow;
            hint.characterSpacing = 1f;
            var font = LocalizationManager.GetCurrentFont();
            LocalizationManager.SafeSetText(hint, Loc("Endless_UnlockHint", "通关第七关解锁"), font);
        }
        return existing;
    }

    RectTransform EnsureMenuBoard(RectTransform mainRt)
    {
        DestroyIfExists(mainRt, "HtmlMainMenuGrid");

        Transform existing = mainRt.Find(MenuBoardName);
        if (existing != null)
        {
            // 去掉旧版外层大边框装饰
            StripOuterBoardChrome(existing);
            existing.gameObject.SetActive(true);
            var existingRt = existing as RectTransform;
            if (existingRt != null)
                existingRt.anchoredPosition = new Vector2(0f, -86f);
            return existingRt;
        }

        var board = new GameObject(MenuBoardName, typeof(RectTransform));
        board.transform.SetParent(mainRt, false);
        var boardRt = board.GetComponent<RectTransform>();
        boardRt.anchorMin = boardRt.anchorMax = new Vector2(0.5f, 0.5f);
        boardRt.pivot = new Vector2(0.5f, 0.5f);
        boardRt.anchoredPosition = new Vector2(0f, -86f);
        boardRt.sizeDelta = new Vector2(400f, 420f);

        var list = new GameObject("List", typeof(RectTransform), typeof(VerticalLayoutGroup));
        list.transform.SetParent(board.transform, false);
        var listRt = list.GetComponent<RectTransform>();
        StretchFull(listRt);

        return boardRt;
    }

    static void StripOuterBoardChrome(Transform board)
    {
        if (board == null) return;
        string[] chrome = { "BoardBg", "EdgeTop", "EdgeBot", "RailL", "RailR", "Accent" };
        for (int i = 0; i < chrome.Length; i++)
        {
            var t = board.Find(chrome[i]);
            if (t != null) Object.Destroy(t.gameObject);
        }
        // 若没有 List，把板子本身当列表容器
        if (board.Find("List") == null)
        {
            var list = new GameObject("List", typeof(RectTransform), typeof(VerticalLayoutGroup));
            list.transform.SetParent(board, false);
            StretchFull(list.GetComponent<RectTransform>());
        }
    }

    static void StretchFull(RectTransform rt)
    {
        rt.anchorMin = Vector2.zero;
        rt.anchorMax = Vector2.one;
        rt.offsetMin = rt.offsetMax = Vector2.zero;
    }

    void DisableMenuGridLayout()
    {
        var main = UIManager.Instance != null ? UIManager.Instance.GetPanel("main") : null;
        if (main == null) return;
        var board = main.transform.Find(MenuBoardName);
        if (board == null)
        {
            var old = main.transform.Find("HtmlMainMenuGrid");
            if (old != null)
            {
                var oldLg = old.GetComponent<LayoutGroup>();
                if (oldLg != null) oldLg.enabled = false;
            }
            return;
        }
        var list = board.Find("List");
        if (list != null)
        {
            var vlg = list.GetComponent<VerticalLayoutGroup>();
            if (vlg != null) vlg.enabled = false;
        }
    }

    /// <summary>兼容旧调用。</summary>
    void EnsureLeaderboardBelowSettings()
    {
        EnsureExtraMenuButtons();
        LayoutMainMenuColumn();
    }

    /// <summary>统计与设置按钮同父节点的菜单按钮纵向间距（中位数）。</summary>
    static float MeasureSiblingMenuSpacing(RectTransform settingsRt)
    {
        if (settingsRt == null || settingsRt.parent == null) return 0f;
        var ys = new List<float>();
        for (int i = 0; i < settingsRt.parent.childCount; i++)
        {
            var child = settingsRt.parent.GetChild(i);
            if (child == null || child.name == "LeaderboardButton" || child.name == "ScoreRulesButton") continue;
            var btn = child.GetComponent<Button>();
            if (btn == null) continue;
            var loc = btn.GetComponentInChildren<LocalizedButtonText>(true);
            if (loc == null || string.IsNullOrEmpty(loc.localizationKey)) continue;
            if (!loc.localizationKey.StartsWith("Button_")) continue;
            var rt = child as RectTransform;
            if (rt != null) ys.Add(rt.anchoredPosition.y);
        }
        if (ys.Count < 2) return 0f;
        ys.Sort((a, b) => b.CompareTo(a));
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
    /// 无限模式页：居中竖排「最好成绩 / 开始 / 返回」。
    /// </summary>
    void EnterEndlessLobbyOnSceneButtons(Transform main)
    {
        RestoreEndlessSceneButtons();
        DisableMenuGridLayout();
        var board = main.Find(MenuBoardName);
        if (board != null)
            board.gameObject.SetActive(false);

        var all = CollectMainMenuButtons(main);
        if (all.Count == 0) return;

        for (int i = 0; i < all.Count; i++)
        {
            if (all[i] == null) continue;
            all[i].transform.SetParent(main, false);
        }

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

        for (int i = 0; i < all.Count; i++)
            all[i].gameObject.SetActive(i <= 1);

        // 强制水平居中竖排（不要沿用主菜单板子里的旧坐标）
        const float centerX = 0f;
        const float startY = -20f;
        const float rowGap = 88f;
        const float btnW = 380f;
        const float btnH = 58f;

        PlaceLobbyButton(startSlot, centerX, startY, btnW, btnH);
        if (backSlot != startSlot)
            PlaceLobbyButton(backSlot, centerX, startY - rowGap, btnW, btnH);

        ApplySlot(startSlot, "Endless_Lobby_Start", Loc("Endless_Lobby_Start", "开始游戏"),
            () => UIManager.Instance?.StartEndlessMode());
        ApplySlot(backSlot, "Button_Back", Loc("Button_Back", "返回"), ShowPlayModeSelect);

        if (endlessBestOverlay != null)
            Destroy(endlessBestOverlay.gameObject);
        var bestGo = new GameObject("HtmlEndlessBest", typeof(RectTransform), typeof(TextMeshProUGUI));
        bestGo.transform.SetParent(main, false);
        endlessBestOverlay = bestGo.GetComponent<TextMeshProUGUI>();
        var bestRt = endlessBestOverlay.rectTransform;
        bestRt.anchorMin = bestRt.anchorMax = new Vector2(0.5f, 0.5f);
        bestRt.pivot = new Vector2(0.5f, 0.5f);
        bestRt.anchoredPosition = new Vector2(centerX, startY + rowGap);
        bestRt.sizeDelta = new Vector2(420f, 44f);
        bestRt.localScale = Vector3.one;
        endlessBestOverlay.fontSize = 28f;
        endlessBestOverlay.fontStyle = FontStyles.Bold;
        endlessBestOverlay.color = SelectedYellow;
        endlessBestOverlay.alignment = TextAlignmentOptions.Center;
        endlessBestOverlay.verticalAlignment = VerticalAlignmentOptions.Middle;
        endlessBestOverlay.raycastTarget = false;
        // 复用开始按钮字体，保证中文能显示
        var startTmp = startSlot.GetComponentInChildren<TextMeshProUGUI>(true);
        if (startTmp != null && startTmp.font != null)
        {
            endlessBestOverlay.font = startTmp.font;
            if (startTmp.fontSharedMaterial != null)
                endlessBestOverlay.fontSharedMaterial = startTmp.fontSharedMaterial;
        }
        RefreshEndlessBest();

        endlessLobbyUsingSceneButtons = true;
        subButtons.Clear();
        subButtons.Add(startSlot);
        if (backSlot != startSlot) subButtons.Add(backSlot);
        RegisterSubNav();
    }

    static void PlaceLobbyButton(Button btn, float x, float y, float w, float h)
    {
        if (btn == null) return;
        var rt = btn.transform as RectTransform;
        if (rt == null) return;
        rt.anchorMin = rt.anchorMax = new Vector2(0.5f, 0.5f);
        rt.pivot = new Vector2(0.5f, 0.5f);
        rt.localScale = Vector3.one;
        rt.localRotation = Quaternion.identity;
        rt.sizeDelta = new Vector2(w, h);
        rt.anchoredPosition = new Vector2(x, y);
        var le = btn.GetComponent<LayoutElement>();
        if (le != null) le.ignoreLayout = true;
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
        btn.onClick.AddListener(UiButtonClickSfx.PlayClick);
        btn.onClick.AddListener(() =>
        {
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
        subMeRankTmp = null;
        subMeScoreTmp = null;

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
            subpageRoot.anchoredPosition = new Vector2(cluster.anchoredPosition.x, topY + 20f);
            subpageRoot.sizeDelta = new Vector2(Mathf.Max(420f, cluster.sizeDelta.x + 40f), 8f);
        }
        else
        {
            subpageRoot.anchorMin = subpageRoot.anchorMax = new Vector2(0.5f, 0.58f);
            subpageRoot.pivot = new Vector2(0.5f, 1f);
            subpageRoot.anchoredPosition = Vector2.zero;
            subpageRoot.sizeDelta = new Vector2(440f, 8f);
        }

        var layout = go.GetComponent<VerticalLayoutGroup>();
        layout.spacing = 10f;
        layout.childAlignment = TextAnchor.UpperCenter;
        layout.childControlWidth = true;
        layout.childControlHeight = true;
        layout.childForceExpandWidth = true;
        layout.childForceExpandHeight = false;
        var fitter = go.GetComponent<ContentSizeFitter>();
        fitter.horizontalFit = ContentSizeFitter.FitMode.Unconstrained;
        fitter.verticalFit = ContentSizeFitter.FitMode.PreferredSize;

        // 对齐 HTML：标题青绿、榜单白字、前三变色、底部分隔后「我的排名/分数」
        var title = AddLabel(subpageRoot, Loc("Leaderboard_GlobalTitle", "全球排行榜"), 34f, BoomCyan, 40f);
        title.fontStyle = FontStyles.Bold;

        subBodyTmp = AddLabel(subpageRoot, "", 22f, Color.white, 340f);
        subBodyTmp.enableWordWrapping = true;
        subBodyTmp.richText = true;
        subBodyTmp.lineSpacing = -8f;
        subBodyTmp.alignment = TextAlignmentOptions.Center;
        subBodyTmp.verticalAlignment = VerticalAlignmentOptions.Top;

        AddLabel(subpageRoot, "————", 18f, new Color(BoomCyan.r, BoomCyan.g, BoomCyan.b, 0.45f), 22f);

        subMeRankTmp = AddLabel(subpageRoot, "", 26f, Color.white, 32f);
        subMeRankTmp.richText = true;
        subMeScoreTmp = AddLabel(subpageRoot, "", 26f, Color.white, 32f);
        subMeScoreTmp.richText = true;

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
        btn.onClick.AddListener(UiButtonClickSfx.PlayClick);
        btn.onClick.AddListener(() =>
        {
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

        ApplyLeaderboardEntries(EndlessLeaderboardService.GetEntries());
        ApplyMyStandingLocal();

        if (!SteamEndlessLeaderboard.Available) return;

        LocalizationManager.SafeSetText(subBodyTmp,
            Loc("Leaderboard_LoadingSteam", "正在从 Steam 拉取…"),
            LocalizationManager.GetCurrentFont());
        subBodyTmp.color = Color.white;

        var steam = SteamEndlessLeaderboard.Ensure();
        steam.DownloadTop(SteamAppConfig.TopCount, (ok, steamList) =>
        {
            if (subBodyTmp == null || subpageRoot == null || !subpageRoot.gameObject.activeInHierarchy)
                return;
            if (ok && steamList != null && steamList.Count > 0)
                ApplyLeaderboardEntries(steamList);
            else
                ApplyLeaderboardEntries(EndlessLeaderboardService.GetEntries());
        });

        steam.DownloadSelfStanding((ok, rank, score) =>
        {
            if (subMeRankTmp == null || subpageRoot == null || !subpageRoot.gameObject.activeInHierarchy)
                return;
            if (ok && (rank > 0 || score > 0))
                ApplyMyStanding(rank, score);
            else
                ApplyMyStandingLocal();
        });
    }

    void ApplyLeaderboardEntries(IReadOnlyList<EndlessScoreEntry> list)
    {
        if (subBodyTmp == null) return;
        var font = LocalizationManager.GetCurrentFont();
        if (list == null || list.Count == 0)
        {
            LocalizationManager.SafeSetText(subBodyTmp, Loc("Leaderboard_Empty", "暂无记录"), font);
            subBodyTmp.color = Color.white;
            return;
        }

        var sb = new System.Text.StringBuilder();
        int n = Mathf.Min(SteamAppConfig.TopCount, list.Count);
        for (int i = 0; i < n; i++)
        {
            var e = list[i];
            if (e == null) continue;
            if (sb.Length > 0) sb.Append('\n');
            string name = string.IsNullOrEmpty(e.playerName)
                ? Loc("Leaderboard_DefaultName", "玩家")
                : e.playerName;
            int rank = i + 1;
            string rankColor = rank == 1 ? "FFEB04" : rank == 2 ? "00F0FF" : rank == 3 ? "FF3D7F" : "A8B8C8";
            string scoreColor = rank == 1 ? "FFEB04" : "00F0FF";
            string timeStr = e.playSeconds > 0 ? EndlessLeaderboardService.FormatPlayTime(e.playSeconds) : "—";
            // #1  AAA  01:23  9999
            sb.AppendFormat("<color=#{0}>#{1}</color>  {2}  <color=#6B8499>{3}</color>  <color=#{4}>{5}</color>",
                rankColor, rank, EscapeTmp(name), timeStr, scoreColor, e.score);
        }

        LocalizationManager.SafeSetText(subBodyTmp, sb.ToString(), font);
        subBodyTmp.color = Color.white;
        subBodyTmp.alignment = TextAlignmentOptions.Center;
        subBodyTmp.richText = true;
    }

    void ApplyMyStandingLocal()
    {
        int best = SaveManager.GetEndlessBestScore();
        int rank = 0;
        if (best > 0)
        {
            var list = EndlessLeaderboardService.GetEntries();
            for (int i = 0; i < list.Count; i++)
            {
                if (list[i] != null && list[i].score == best)
                {
                    rank = i + 1;
                    break;
                }
            }
            if (rank <= 0)
            {
                rank = 1;
                for (int i = 0; i < list.Count; i++)
                {
                    if (list[i] != null && list[i].score > best)
                        rank++;
                }
            }
        }
        ApplyMyStanding(rank, best);
    }

    void ApplyMyStanding(int rank, int score)
    {
        string rankLabel = Loc("Leaderboard_MyRank", "我的排名：");
        string scoreLabel = Loc("Leaderboard_MyScore", "我的分数：");
        string rankVal = rank > 0 ? "#" + rank : "—";
        string scoreVal = score > 0 ? score.ToString() : "—";

        if (subMeRankTmp != null)
        {
            LocalizationManager.SafeSetText(subMeRankTmp,
                rankLabel + "<color=#FFEB04>" + rankVal + "</color>",
                LocalizationManager.GetCurrentFont());
            subMeRankTmp.richText = true;
            subMeRankTmp.color = Color.white;
        }
        if (subMeScoreTmp != null)
        {
            LocalizationManager.SafeSetText(subMeScoreTmp,
                scoreLabel + "<color=#00F0FF>" + scoreVal + "</color>",
                LocalizationManager.GetCurrentFont());
            subMeScoreTmp.richText = true;
            subMeScoreTmp.color = Color.white;
        }
    }

    static string EscapeTmp(string s)
    {
        if (string.IsNullOrEmpty(s)) return "";
        return s.Replace("<", "").Replace(">", "");
    }

    static string Loc(string key, string fallback)
    {
        string t = LocalizationManager.GetText(key);
        return string.IsNullOrEmpty(t) || t == key ? fallback : t;
    }
}

/// <summary>菜单按钮：青绿细线框 + 同色字（对齐 demo FRIENDS/LOCAL 样式）。</summary>
public class HtmlMenuButtonVisual : MonoBehaviour,
    ISelectHandler, IDeselectHandler, IPointerEnterHandler, IPointerExitHandler, IPointerClickHandler
{
    TextMeshProUGUI label;
    Image bg;
    Outline outline;
    Color selected;
    Color normal;
    Color borderNormal;
    Vector3 baseScale = Vector3.one;
    bool hovering;

    public void Bind(TextMeshProUGUI tmp, Color selectedColor, Color normalColor)
    {
        Bind(tmp, null, null, selectedColor, normalColor, new Color(0f, 0.94f, 1f, 1f));
    }

    public void Bind(
        TextMeshProUGUI tmp,
        Image background,
        Outline border,
        Color selectedColor,
        Color normalColor,
        Color cyan)
    {
        label = tmp;
        bg = background;
        outline = border;
        selected = selectedColor;
        normal = normalColor;
        borderNormal = cyan;
        baseScale = transform.localScale;
        if (baseScale.sqrMagnitude < 0.01f)
            baseScale = Vector3.one;
        Apply(false);
    }

    public void OnSelect(BaseEventData eventData) => Apply(true);
    public void OnDeselect(BaseEventData eventData) => Apply(hovering);
    public void OnPointerEnter(PointerEventData eventData)
    {
        if (!hovering)
            UiButtonClickSfx.PlayHover();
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
        if (bg != null)
        {
            bg.color = on
                ? new Color(0.04f, 0.1f, 0.12f, 0.96f)
                : new Color(0.02f, 0.03f, 0.05f, 0.94f);
        }
        var frame = transform.Find("CyberFrame");
        if (frame != null)
        {
            Color c = on ? selected : borderNormal;
            float a = on ? 1f : 0.95f;
            for (int i = 0; i < frame.childCount; i++)
            {
                var edge = frame.GetChild(i).GetComponent<Image>();
                if (edge != null)
                    edge.color = new Color(c.r, c.g, c.b, a);
            }
        }
        if (outline != null)
        {
            outline.effectColor = on
                ? new Color(selected.r, selected.g, selected.b, 0.95f)
                : new Color(borderNormal.r, borderNormal.g, borderNormal.b, 0.9f);
            outline.effectDistance = new Vector2(1.5f, -1.5f);
        }
        transform.DOKill();
        transform.DOScale(on ? baseScale * 1.02f : baseScale, 0.1f).SetEase(Ease.OutQuad);
    }
}
