using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;
using DG.Tweening;
using UnityEngine.UIElements;
public class UIManager : MonoBehaviour
{
    public UnityEngine.UI.Button startButton;
    public UnityEngine.UI.Button goButton;
    public UnityEngine.UI.Button retryButton;
    public UnityEngine.UI.Button mainMenuButton;
    public UnityEngine.UI.Button nextLevelButton;
    public UnityEngine.UI.Button levelIndexButton;
    public UnityEngine.UI.Button quitButton;
    public GameObject lessObj;
    public GameObject settingPanel;
    public FloatingPlusOne plusOneController;
    public GameObject[] stars; // 直接绑定星星 GameObject
    
    public static UIManager Instance { get; private set; }
    public UIDocument uiDoc;

    [System.Serializable]
    public class UIPanelEntry
    {
        public string key;
        public GameObject panel;
    }

    public List<UIPanelEntry> panelList = new List<UIPanelEntry>();

    private Dictionary<string, GameObject> panelDict = new Dictionary<string, GameObject>();
    private bool gameplayUiStripped;

    void Start()
    {
        LocalizationManager.LoadSavedLanguage();
        Debug.Log(LocalizationManager.GetText("ClearBlocks", 5, 60));
        // startButton.onClick.AddListener(OnStartButtonClicked);
        // retryButton.onClick.AddListener(OnRetryButtonClicked);
        // mainMenuButton.onClick.AddListener(OnMainMenuButtonClicked);
        // nextLevelButton.onClick.AddListener(OnNextLevelButtonClicked);
        // goButton.onClick.AddListener(GoButtonClicked);
        // levelIndexButton.onClick.AddListener(LevelIndexButtonClicked);
        // quitButton.onClick.AddListener(OnQuitButtonClicked);
        
    }
    private void Awake()
    {
        Instance = this;
        VictoryPanelStyle.DismissOverlay();

        // 构建 key -> GameObject 映射表
        foreach (var entry in panelList)
        {
            if (!panelDict.ContainsKey(entry.key))
            {
                panelDict.Add(entry.key, entry.panel);
            }
            else
            {
                Debug.LogWarning($"UIManager 已存在 key: {entry.key}");
            }
        }
    }

    public GameObject GetPanel(string key)
    {
        if (string.IsNullOrEmpty(key)) return null;
        return panelDict.TryGetValue(key, out var panel) ? panel : null;
    }

    Transform GetSettingPanelRoot()
    {
        if (settingPanel == null) return null;
        return settingPanel.transform.parent != null
            ? settingPanel.transform.parent
            : settingPanel.transform;
    }

    bool IsUnderSettingPanel(Transform target)
    {
        Transform settingRoot = GetSettingPanelRoot();
        if (settingRoot == null || target == null) return false;
        return target == settingRoot || target.IsChildOf(settingRoot);
    }

    void EnsureSettingPanelVisible()
    {
        if (settingPanel == null) return;
        if (ChapterUtil.HidesSettingKeyPanel)
        {
            HideSettingKeyPanel();
            return;
        }

        Transform settingRoot = GetSettingPanelRoot();
        if (settingRoot != null)
            settingRoot.gameObject.SetActive(true);

        settingPanel.SetActive(true);
        PanelMove pm = GetSettingPanelMove();
        if (pm != null && pm.panel != null)
            pm.panel.gameObject.SetActive(true);
        SettingKeyViewOnly.ApplyFromUiManager();
    }

    /// <summary>第 2 关用自定义键位条，关掉原来的按键说明面板。</summary>
    public void HideSettingKeyPanel()
    {
        PanelMove pm = GetSettingPanelMove();
        if (pm != null)
        {
            pm.CancelDelayedMoveRight();
            if (pm.button1 != null)
                pm.button1.SetActive(false);
            if (pm.button2 != null)
                pm.button2.SetActive(false);
            if (pm.panel != null)
                pm.panel.gameObject.SetActive(false);
        }
        if (settingPanel != null)
            settingPanel.SetActive(false);
    }

    public void ShowSettingKeyPanelForGuide()
    {
        EnsureSettingPanelVisible();
    }

    /// <summary>引导结束 / 开局：右侧「修改按键」先收起。</summary>
    public void CollapseSettingKeyPanel(bool animated = true)
    {
        if (ChapterUtil.HidesSettingKeyPanel)
        {
            HideSettingKeyPanel();
            return;
        }
        EnsureSettingPanelVisible();
        PanelMove pm = GetSettingPanelMove();
        if (pm != null)
            pm.SnapCollapsed();
    }

    /// <summary>游戏开始后 2 秒调用 MoveRight（展开修改按键）。</summary>
    public void ScheduleSettingKeyExpandAfterStart(float delaySec = 2f)
    {
        if (ChapterUtil.HidesSettingKeyPanel)
        {
            HideSettingKeyPanel();
            return;
        }
        if (ChapterUtil.KeepsKeyPanelExpanded)
        {
            EnsureSettingPanelVisible();
            PanelMove keep = GetSettingPanelMove();
            if (keep != null)
                keep.SnapCollapsed();
            return;
        }
        EnsureSettingPanelVisible();
        PanelMove pm = GetSettingPanelMove();
        if (pm != null)
            pm.ScheduleMoveRightAfter(delaySec);
    }

    /// <summary>立刻展开完整按键说明面板（第一关引导挖洞）。</summary>
    public void ExpandSettingKeyPanelImmediate()
    {
        EnsureSettingPanelVisible();
        PanelMove pm = GetSettingPanelMove();
        if (pm != null)
            pm.SnapExpanded();
    }

    public RectTransform GetSettingKeyPanelRect()
    {
        PanelMove pm = GetSettingPanelMove();
        if (pm != null && pm.panel != null)
            return pm.panel;
        return settingPanel != null ? settingPanel.transform as RectTransform : null;
    }

    /// <summary>第 2 / 第 3 关额外弹齿轮提示；面板开合仍走原来的 2 秒展开。</summary>
    public void PrepareSettingPanelForGameplay()
    {
        if (ChapterUtil.HidesSettingKeyPanel)
        {
            HideSettingKeyPanel();
            return;
        }
        ScheduleSettingKeyExpandAfterStart(2f);
        SettingsGearExpandHint.StartIfNeeded(GetSettingPanelMove());
    }

    PanelMove GetSettingPanelMove()
    {
        if (settingPanel == null) return null;
        PanelMove self = settingPanel.GetComponent<PanelMove>();
        if (self != null) return self;
        return settingPanel.GetComponentInChildren<PanelMove>(true);
    }

    /// <summary>第一关引导：收起菜单面板，只保留右侧设置栏供遮罩挖洞高亮。</summary>
    public void PrepareGuideUI()
    {
        ApplyGuideUiMode(GuideUiMode.KeyGuide);
    }

    /// <summary>消除教学：保留 GuideRoot、提示文字与右侧按键面板。</summary>
    public void PrepareClearTutorialUI()
    {
        ApplyGuideUiMode(GuideUiMode.ClearTutorial);
    }

    public enum GuideUiMode
    {
        KeyGuide,
        ClearTutorial
    }

    public void ApplyGuideUiMode(GuideUiMode mode)
    {
        foreach (var panel in panelDict.Values)
        {
            if (panel != null)
                panel.SetActive(false);
        }

        Transform canvasRoot = settingPanel != null ? settingPanel.transform.root : null;
        Transform settingRoot = GetSettingPanelRoot();

        if (canvasRoot != null)
        {
            for (int i = 0; i < canvasRoot.childCount; i++)
            {
                Transform child = canvasRoot.GetChild(i);
                bool keep = child.name == "GuideRoot";

                if (mode == GuideUiMode.KeyGuide || mode == GuideUiMode.ClearTutorial)
                {
                    if (child == settingRoot || IsUnderSettingPanel(child))
                        keep = true;
                }

                child.gameObject.SetActive(keep);
            }
        }

        if (mode == GuideUiMode.KeyGuide || mode == GuideUiMode.ClearTutorial)
            EnsureSettingPanelVisible();
        else if (settingRoot != null)
            settingRoot.gameObject.SetActive(false);

        HideExtraGameplayUi();
    }

    void HideExtraGameplayUi()
    {
        if (LevelScorePanel.Instance != null)
            LevelScorePanel.Instance.gameObject.SetActive(false);

        if (ClearCountUI.Instance != null)
            ClearCountUI.Instance.gameObject.SetActive(false);

        if (PowerUI.Instance != null)
        {
            PowerUI.Instance.ResetBar();
            PowerUI.Instance.gameObject.SetActive(false);
        }

        Transform mainCanvas = settingPanel != null ? settingPanel.transform.root : null;
        Canvas[] canvases = Object.FindObjectsOfType<Canvas>();
        foreach (Canvas canvas in canvases)
        {
            if (canvas == null) continue;
            if (mainCanvas != null && canvas.transform == mainCanvas)
                continue;
            // 调试/调参 Canvas：开局不要关掉
            if (ShouldKeepCanvasAlive(canvas))
                continue;
            canvas.gameObject.SetActive(false);
        }
    }

    static bool ShouldKeepCanvasAlive(Canvas canvas)
    {
        if (canvas == null) return false;
        string n = canvas.gameObject.name;
        if (n.Contains("KeepAlive"))
            return true;
        if (n.Contains("Level5ExpertDemo"))
            return true;
        if (n.Contains("Chapter3TimerBar"))
            return true;
        if (n.Contains("HousePanelPressureCanvas"))
            return true;
        if (n.Contains("EndlessGameOver"))
            return true;
        if (n.Contains("Chapter2Defeat"))
            return true;
        if (n.Contains("ViewPitchDebug"))
            return true;
        if (n.Contains("SoftDropDebug"))
            return true;
        return canvas.GetComponent("KeepAliveDuringGameplay") != null;
    }

    /// <summary>游戏进行中：只保留设置面板，移除其余 2D UI。</summary>
    void StripGameplayUiExceptSettings()
    {
        if (gameplayUiStripped) return;
        gameplayUiStripped = true;

        EnsureSettingPanelVisible();

        Transform settingCanvas = settingPanel != null ? settingPanel.transform.root : null;
        if (settingCanvas != null)
        {
            Transform settingRoot = GetSettingPanelRoot();
            HashSet<Transform> panelRoots = new HashSet<Transform>();
            foreach (GameObject panel in panelDict.Values)
            {
                if (panel != null)
                    panelRoots.Add(panel.transform);
            }

            for (int i = settingCanvas.childCount - 1; i >= 0; i--)
            {
                Transform child = settingCanvas.GetChild(i);
                if (IsUnderSettingPanel(child) || child == settingRoot)
                    continue;

                // 第一关引导 UI，等 Level1.gameGo 完成后再清理
                if (child.name == "GuideRoot" || child.name == "LevelScorePanel")
                    continue;

                if (panelRoots.Contains(child))
                {
                    child.gameObject.SetActive(false);
                    continue;
                }

                Destroy(child.gameObject);
            }
        }

        Canvas[] canvases = Object.FindObjectsOfType<Canvas>();
        foreach (Canvas canvas in canvases)
        {
            if (canvas == null) continue;
            if (settingCanvas != null && canvas.transform == settingCanvas)
                continue;
            if (ShouldKeepCanvasAlive(canvas))
                continue;

            canvas.gameObject.SetActive(false);
        }

        LevelScorePanel.EnsureVisible();
    }

    void BindShownPanelKeyboard(string key, Transform panel)
    {
        if (key == "main" || key == "level" || key == "ready")
        {
            ButtonTabNavigator.Clear();
            return;
        }

        if (key == "victory")
        {
            VictoryPanelStyle.BindKeyboardNav(panel);
            return;
        }

        if (key == "defeat")
        {
            BindDefeatKeyboardNav(panel);
            return;
        }

        ButtonTabNavigator.Bind(CollectVisibleButtons(panel));
    }

    void BindDefeatKeyboardNav(Transform panel)
    {
        if (panel == null)
        {
            ButtonTabNavigator.Clear();
            return;
        }

        UnityEngine.UI.Button retry = null;
        UnityEngine.UI.Button home = null;
        UnityEngine.UI.Button next = null;
        UnityEngine.UI.Button steam = null;
        var extras = new List<UnityEngine.UI.Button>();
        UnityEngine.UI.Button[] all = panel.GetComponentsInChildren<UnityEngine.UI.Button>(true);
        for (int i = 0; i < all.Length; i++)
        {
            UnityEngine.UI.Button btn = all[i];
            if (btn == null || !btn.interactable || !btn.gameObject.activeInHierarchy)
                continue;
            if (btn.name == "SteamBtn")
                steam = btn;
            else if (IsDefeatRetryButton(btn))
                retry = btn;
            else if (IsVictoryNextLevelButton(btn))
                next = btn;
            else if (IsDefeatHomeButton(btn))
                home = btn;
            else
                extras.Add(btn);
        }
        if (home == null && extras.Count > 0)
        {
            home = extras[0];
            extras.RemoveAt(0);
        }

        var ordered = new List<UnityEngine.UI.Button>();
        void Add(UnityEngine.UI.Button btn)
        {
            if (btn != null && !ordered.Contains(btn))
                ordered.Add(btn);
        }
        Add(retry);
        Add(steam);
        Add(home);
        Add(next);
        for (int i = 0; i < extras.Count; i++)
            Add(extras[i]);

        bool restyled = panel.Find("VictoryCard") != null;
        if (!restyled)
        {
            for (int i = 0; i < ordered.Count; i++)
                AttachDefeatButtonVisual(ordered[i], ordered[i] == retry);
        }
        ButtonTabNavigator.Bind(ordered);
    }

    static void AttachDefeatButtonVisual(UnityEngine.UI.Button btn, bool primary)
    {
        if (btn == null) return;
        var img = btn.GetComponent<UnityEngine.UI.Image>();
        if (img == null) return;
        var startBu = btn.GetComponent<StartBu>();
        if (startBu != null)
            Object.Destroy(startBu);
        var label = btn.GetComponentInChildren<Text>(true);
        var tmp = btn.GetComponentInChildren<TMPro.TextMeshProUGUI>(true);
        var ol = btn.GetComponent<Outline>();
        if (label != null)
        {
            Color fill = img.color;
            Color ink = label.color;
            if (primary)
                DialogButtonVisual.BindPrimary(btn, img, label, fill, ink);
            else
                DialogButtonVisual.BindGhost(btn, img, label, fill, ink, ol);
            return;
        }
        if (tmp != null)
        {
            Color fill = img.color;
            Color ink = tmp.color;
            if (primary)
                DialogButtonVisual.BindPrimary(btn, img, tmp, fill, ink);
            else
                DialogButtonVisual.BindGhost(btn, img, tmp, fill, ink, ol);
        }
    }

    static bool IsDefeatRetryButton(UnityEngine.UI.Button btn)
    {
        if (btn == null) return false;
        if (Instance != null && Instance.retryButton == btn) return true;
        if (HasLoc(btn, "Button_Retry")) return true;
        string n = btn.gameObject.name.ToLowerInvariant();
        if (n == "try" || n.Contains("retry") || n.Contains("restart") || n.Contains("button (2)"))
            return true;
        return HasClick(btn, "OnRetryButtonClicked", "restartGame", "retryGame");
    }

    static bool IsDefeatHomeButton(UnityEngine.UI.Button btn)
    {
        if (btn == null) return false;
        if (Instance != null && Instance.mainMenuButton == btn) return true;
        if (HasLoc(btn, "Button_Back") || HasLoc(btn, "Button_MainMenu")) return true;
        string n = btn.gameObject.name.ToLowerInvariant();
        if (n == "bmain" || n.Contains("home") || n.Contains("menu") || n.Contains("back"))
            return true;
        return HasClick(btn, "OnMainMenuButtonClicked");
    }

    static bool HasLoc(UnityEngine.UI.Button btn, string key)
    {
        LocalizedButtonText locBtn = btn.GetComponent<LocalizedButtonText>();
        if (locBtn == null)
            locBtn = btn.GetComponentInChildren<LocalizedButtonText>(true);
        if (locBtn != null && locBtn.localizationKey == key)
            return true;
        LocalizedText loc = btn.GetComponent<LocalizedText>();
        if (loc == null)
            loc = btn.GetComponentInChildren<LocalizedText>(true);
        return loc != null && loc.localizationKey == key;
    }

    static bool HasClick(UnityEngine.UI.Button btn, params string[] methods)
    {
        int n = btn.onClick.GetPersistentEventCount();
        for (int i = 0; i < n; i++)
        {
            string method = btn.onClick.GetPersistentMethodName(i);
            for (int m = 0; m < methods.Length; m++)
            {
                if (method == methods[m])
                    return true;
            }
        }
        return false;
    }

    static List<UnityEngine.UI.Button> CollectVisibleButtons(Transform panel)
    {
        var buttons = new List<UnityEngine.UI.Button>();
        if (panel == null) return buttons;
        UnityEngine.UI.Button[] all = panel.GetComponentsInChildren<UnityEngine.UI.Button>(false);
        for (int i = 0; i < all.Length; i++)
        {
            UnityEngine.UI.Button btn = all[i];
            if (btn != null && btn.interactable && btn.gameObject.activeInHierarchy)
                buttons.Add(btn);
        }
        return buttons;
    }

    public static List<UnityEngine.UI.Button> GetAllActiveButtons(Transform panel)
    {
        List<UnityEngine.UI.Button> buttons = new List<UnityEngine.UI.Button>();
        UnityEngine.UI.Button[] allButtons = panel.GetComponentsInChildren<UnityEngine.UI.Button>(true); // 包含隐藏的

        foreach (UnityEngine.UI.Button btn in allButtons)
        {
            // if (btn.gameObject.activeInHierarchy)
            // {
                buttons.Add(btn);
            // }
        }

        return buttons;
    }
    /// <summary>关掉所有注册面板，不切气氛、不 End 无限模式（给 Endless Game Over 用）。</summary>
    public void HideAllRegisteredPanels()
    {
        foreach (var panel in panelDict.Values)
        {
            if (panel != null)
                panel.SetActive(false);
        }
    }

    public void ShowOnly(string key)
    {
        if (key != "no")
            SettingsGearExpandHint.Stop();

        if (key == "victory" || key == "defeat")
        {
            try { ScreenWaterRippleFx.StopAll(); } catch { /* ignore */ }
            try { AtmosphereOverlayFx.StopAll(); } catch { /* ignore */ }
            try { MistyForestAmbientBgm.NotifyGameplayEnded(); } catch { /* ignore */ }
        }

        if (key == "main" || key == "level" || key == "victory" || key == "defeat")
            DismissHintOverlays();

        if (key == "main" || key == "level")
        {
            EndlessMode.End();
            if (key == "level")
                HighlightOfferUi.TryPresent();
        }

        if (key != "victory" && key != "defeat")
        {
            VictoryPanelStyle.DismissOverlay();
        }

        // MusicManager.Instance.ButtonChioseMusic();
        foreach (var panel in panelDict.Values)
        {
            panel.SetActive(false);
        }

        if (key == "no")
        {
            // 进游戏后关掉菜单键盘导航，避免方向键仍播选中音
            if (ButtonTabNavigator.Instance != null)
                ButtonTabNavigator.Instance.OnPanelOpened(new List<UnityEngine.UI.Button>());
            if (EventSystem.current != null)
            {
                EventSystem.current.SetSelectedGameObject(null);
                EventSystem.current.sendNavigationEvents = false;
            }
            StripGameplayUiExceptSettings();
            LevelScorePanel.ShowForGameplay();
            LevelScorePanel.Instance?.RestoreAfterGuide();
            CollapseSettingKeyPanel(animated: false);
            return;
        }

        if (panelDict.ContainsKey(key))
        {
            if (key == "victory")
                RefreshVictoryNextLevelButton(panelDict[key].transform);

            AnimatePanelEntrance(key);
            if (key == "victory")
                RefreshVictoryNextLevelButton(panelDict[key].transform);

            BindShownPanelKeyboard(key, panelDict[key].transform);

            if (key == "main")
                HtmlStyleHomeMenu.Instance?.OnMainPanelShown();
            if (key == "level")
                HtmlStyleLevelSelect.Instance?.OnLevelPanelShown();
        }    
    }
    public void clearCahce(){
        PlayerPrefs.DeleteAll();  
        settingPanel.SetActive(false);
        settingPanel.SetActive(true);
        // UIManager.Instance.ShowOnly("no");
        // UIManager.Instance.ShowOnly("changeLanguage");
    }
    // 显示指定面板，不隐藏其他
    public void ShowAdditive(string key)
    {
        if (panelDict.ContainsKey(key))
            panelDict[key].SetActive(true);
        if (key == "main")
            HtmlStyleHomeMenu.Instance?.OnMainPanelShown();
    }
    public void AddScore(){
        clearCahce();
        // Score2Manager.Instance.AddScore(76);
        // // Score2Manager.Instance.AddScore(ScoreManager.Instance.score);
        // ScoreManager.Instance.ResetScore();
        // StatusContant.startNum+=3;
        // PlayerPrefs.SetInt("StartNum", StatusContant.startNum);
        // plusOneController.PlayPlusOne(3);
    }    
    public void Hide(string key)
    {
        if (panelDict.ContainsKey(key))
            panelDict[key].SetActive(false);
        else
            Debug.LogWarning($"Hide: 未找到 key = {key}");
    }
    public void HideAlpha(string key){
        
        
        if (!panelDict.ContainsKey(key)) return;

        GameObject panel = panelDict[key];
        
        if (key == "ready") // 失败面板：从上方掉落
        {
            CanvasGroup canvasGroup = panel.GetComponent<CanvasGroup>();

            if (canvasGroup == null)
            {
                canvasGroup = panel.AddComponent<CanvasGroup>();
            }

            canvasGroup.alpha = 1f;

            // 渐变显示
            canvasGroup.DOFade(0f, .5f).OnComplete(()=>{
                UIManager.Instance.ShowOnly("no");
                canvasGroup.alpha = 1f;
            });  // 1.5秒淡入
        }
        if (key == "init") // 失败面板：从上方掉落
        {
            CanvasGroup canvasGroup = panel.GetComponent<CanvasGroup>();

            if (canvasGroup == null)
            {
                canvasGroup = panel.AddComponent<CanvasGroup>();
            }

            canvasGroup.alpha = 1f;
            canvasGroup.blocksRaycasts = false;

            // 渐变显示
            canvasGroup.DOFade(0f, 1f).OnComplete(()=>{
                UIManager.Instance.Hide("init");
                canvasGroup.alpha = 1f;
                canvasGroup.blocksRaycasts = true;
            });  // 1.5秒淡入
        }
    }
    public void OnStartButtonClicked()
    {
        // 主菜单「开始游戏」→ 无限 / 关卡 选择
        HtmlStyleHomeMenu.Instance?.ShowPlayModeSelect();
    }

    /// <summary>主页内嵌无限模式大厅（背景不变，只换按钮）。</summary>
    public void OpenEndlessLobby()
    {
        if (!DemoGate.IsEndlessUnlocked())
            return;
        var main = GetPanel("main");
        if (main == null || !main.activeInHierarchy)
            ShowOnly("main");
        HtmlStyleHomeMenu.Instance?.ShowEndlessLobby();
    }

    public void OpenLeaderboard()
    {
        var main = GetPanel("main");
        if (main == null || !main.activeInHierarchy)
            ShowOnly("main");
        HtmlStyleHomeMenu.Instance?.ShowRankSelect();
    }

    /// <summary>进入无限模式：第三章整体气氛（无限不限时）+ 第 21 关玩法。</summary>
    public void StartEndlessMode()
    {
        if (!DemoGate.IsEndlessUnlocked() && !EndlessMode.Active)
            return;
        HtmlStyleHomeMenu.Instance?.ShowMainMenuButtons();
        EndlessMode.Begin();
        StatusContant.levelIndex = EndlessMode.ProxyLevelId;
        UIManager.Instance.ShowOnly("ready");

        var node = Object.FindObjectOfType<NodeController>(true);
        if (node != null)
            node.loadingGame();
        else
        {
            AchievementManager.Instance?.ResetPerGameAchievements();
            StatusContant.isToFuck = 1;
            LevelConfig config = LevelConfigLoader.Instance != null
                ? LevelConfigLoader.Instance.GetLevel(StatusContant.levelIndex)
                : null;
            StatusContant.levelConfig = config;
            if (config != null)
                StatusContant.colorTypes = GameUtils.ConvertTypes(config.difficultyObject.paramsData.colorTypes);
            Score2Manager.Instance?.resetScore();
            FakeLoadingBarManager.Instance?.StartLoading();
        }
        Debug.Log("[UIManager] Endless Mode (chapter3 look, no timer)");
    }
    
    public void OnChangeLanguageClicked()
    {
        EndlessMode.End();
        // 与排行榜同款全页；保持 main 作底层，不切到旧场景面板
        if (GetPanel("main") != null && !GetPanel("main").activeSelf)
            ShowOnly("main");
        HtmlStyleHomeMenu.Instance?.ShowLanguageSettings();
    }
    public void OnachievementClicked()
    {
        EndlessMode.End();
        if (GetPanel("main") != null && !GetPanel("main").activeSelf)
            ShowOnly("main");
        HtmlStyleHomeMenu.Instance?.ShowAchievementRank();
    }
    public void OnGuidedModeClicked()
    {
        EndlessMode.End();
        StatusContant.levelIndex=100;
        UIManager.Instance.ShowOnly("ready");
        // 开始游戏逻辑
    }
    public void OnQuitButtonClicked()
    {
        Application.Quit();
    }
    public void OnTutorialButtonClicked()
    {
        if (GetPanel("main") != null && !GetPanel("main").activeSelf)
            ShowOnly("main");
        HtmlStyleHomeMenu.Instance?.ShowRankSelect();
    }
    public void OnResumeGameClicked()
    {
        if (PauseMenuUi.IsOpen)
            PauseMenuUi.Resume();
        else
            MainManager.ResumeGame();
    }
    
    public void LevelIndexButtonClicked()
    {
        EndlessMode.End();
        // 进入关卡选择页（不是开局）
        Debug.Log("[UIManager] LevelIndexButtonClicked → ShowOnly(level)");
        UIManager.Instance.ShowOnly("level");
        UnityEngine.Cursor.visible = true;
    }
    
    public void GoButtonClicked(){
        // 无限模式：不要 3-2-1 UI，但仍要切气氛
        if (EndlessMode.Active)
        {
            WarmAtmosphereWithoutCountdownUi();
            BeginGameplayAfterCountdown();
            return;
        }
        if (Level5ExpertDemoUi.TryBeginForCurrentLevel())
            return;
        // 其它关：loading 完后 3 → 2 → 1，再进关
        LevelStartCountdown.PlayThen(BeginGameplayAfterCountdown);
    }

    /// <summary>无倒计时 UI 时同步做场景切换 + 气氛 + 音轨（原 3-2-1 预热内容）。</summary>
    static void WarmAtmosphereWithoutCountdownUi()
    {
        if (EndlessMode.Active)
        {
            LevelAtmosphereGate.ApplyForCurrentLevel();
            try { AtmosphereProxy.HardSilence(); } catch { /* ignore */ }
            return;
        }

        if (StatusContant.levelConfig != null)
            ChapterSceneRouter.SwitchForCurrentLevel(StatusContant.levelConfig.scene);

        LevelAtmosphereGate.ApplyForCurrentLevel();

        if (StatusContant.levelConfig != null
            && !LevelAtmosphereGate.UsesLevel5PhotoAtmosphere
            && !ChapterUtil.UsesBlackVoidBackdrop
            && !ChapterUtil.SilencesAtmosphereBgm)
            AtmosphereProxy.LoadLevelTracks(StatusContant.levelConfig.music);

        if (ChapterUtil.UsesBlackVoidBackdrop || ChapterUtil.SilencesAtmosphereBgm)
        {
            AtmosphereProxy.HardSilence();
            MistyForestAmbientBgm.NotifyGameplayEnded();
        }
        else if (LevelAtmosphereGate.UsesDawnFogAtmosphere)
            MistyForestAmbientBgm.NotifyGameplayStarted();
    }

    void BeginGameplayAfterCountdown()
    {
        if (Level5ExpertDemoUi.TryBeginForCurrentLevel())
            return;
        // 先收起；非第 1 关：开始后第 2 秒 MoveRight。第 1 关等引导结束再调度。
        CollapseSettingKeyPanel(animated: false);
        // 气氛 / 音轨已在 3-2-1 期间预热；这里只开玩法，避免 GO 后再卡一顿
        GameUtils.ResetPlayColorsForNewGame(
            LevelManager.Instance != null ? LevelManager.Instance.playerController : PlayerController.Instance);
        LevelManager.Instance.LoadLevel(StatusContant.levelIndex);
        LevelScorePanel.ShowForGameplay();
        // 开局即启动气氛圆进度（消除后会重置回 30 秒）
        HousePanelClearPressure.NotifyGameplayStarted();
        PhotoCycleHouseSync.NotifyGameplayStarted();
        UIManager.Instance.ShowOnly("no");
        PrepareSettingPanelForGameplay();
            // return;
        // }        
        // int unlockedLevel = SaveManager.GetMaxUnlockedLevel();
        // if(StatusContant.levelIndex>StatusContant.payLevel){
        //     if(unlockedLevel+1==StatusContant.levelIndex){
        //         if(StatusContant.startNum<=0){
        //             lessObj.SetActive(false);
        //             MusicManager.Instance.NoWayMusic();
        //             // string info =  LocalizationManager.GetText("Info_LevelGetStart");
        //             NoStartAnimator.Instance.PlayRedFade();
        //             // string stext = string.Format(info, "⭐");
        //             // GameMessageManager.Instance.ShowMessage(stext);
        //         }else{
                  
                    
        //             HideAlpha("ready");
        //             LevelManager.Instance.LoadLevel(StatusContant.levelIndex);
        //         }
        //     }else{
        //         HideAlpha("ready");
        //         // Score2Manager.Instance.lessStartData();
        //         LevelManager.Instance.LoadLevel(StatusContant.levelIndex);
        //     }
            
        // }else{
        //     HideAlpha("ready");
        //     // Score2Manager.Instance.lessStartData();
        //     LevelManager.Instance.LoadLevel(StatusContant.levelIndex);
        // }
    }
    public void OnRetryButtonClicked()
    {
        HighlightRecorder.Abort();
        // 无限模式重试：分数归零再开一局
        if (EndlessMode.Active)
        {
            Score2Manager.Instance?.resetScore();
            StartEndlessMode();
            return;
        }

        UIManager.Instance.ShowOnly("ready");
        MusicManager.Instance.musicMain.stopAllAudio();
        MusicManager.Instance.musicMain.PlayAllAudio();
        Debug.Log("Retry Level");
        // 重玩本关逻辑
    }
    public void OnToTiktokButtonClicked()
    {
        string info =  LocalizationManager.GetText("Info_MessageRrro");
        // NoStartAnimator.Instance.PlayRedFade();
        GameMessageManager.Instance.ShowMessage(info);
        // 重玩本关逻辑
    }
    public void OnMainMenuButtonClicked()
    {
        if (PauseMenuUi.ShouldConfirmQuit())
        {
            PauseMenuUi.ShowQuitConfirm();
            return;
        }
        LeaveToMainMenu("button");
    }

    public void LeaveToMainMenu()
    {
        LeaveToMainMenu("button");
    }

    /// <summary>回首页 / 选关 / 结算：关掉引导与提示弹窗，避免 Esc 离开后还挡在菜单上。</summary>
    public static void DismissHintOverlays()
    {
        try { Level1.AbortGuidesForLeave(); } catch { /* ignore */ }
        try { Level2ClearHintUi.Hide(); } catch { /* ignore */ }
        try { Level2KeysIntroUi.Hide(); } catch { /* ignore */ }
        try { Level1ChallengeOffer.Hide(); } catch { /* ignore */ }
        try { Chapter2GoldRecycleIntroUi.Hide(); } catch { /* ignore */ }
        try { Chapter3IntroUi.Hide(); } catch { /* ignore */ }
        try { InGameKeyBindPopupUi.Hide(); } catch { /* ignore */ }
        try { SkillPickPageUi.Hide(); } catch { /* ignore */ }
        try { SkillUseOverlayUi.ForceClose(); } catch { /* ignore */ }
        try { HouseSupplyUi.CancelForVictory(); } catch { /* ignore */ }
        try { MergeOver10Focus.Abort(); } catch { /* ignore */ }
        try { Chapter2UpgradeUi.AbortInRun(); } catch { /* ignore */ }
        try { SettingsGearExpandHint.HideIfShowing(); } catch { /* ignore */ }
        try { Chapter2WarehouseLowSfx.Stop(); } catch { /* ignore */ }
    }

    public void LeaveToMainMenu(string source)
    {
        HighlightRecorder.Abort();
        AnalyticsManager.Instance?.NotifyReturnHome(source);
        DismissHintOverlays();
        HintOverlayAudio.ClearSilent();
        MainManager.StopAll();
        AudioListener.pause = false;
        AnalyticsManager.Instance?.NotifyQuitIfPlaying();
        EndlessMode.End();
        if (RoguelikeMap.ActiveEncounter)
        {
            GoldWallet.BeginRun();
            RoguelikeMap.ResetRun();
            Chapter2SectionComplete.ClearLatch();
        }
        UIManager.Instance.ShowOnly("main");
        MainManager.StopAll();
        MainManager.OverGame();
        Debug.Log("Back to Main Menu");
        // 返回主菜单逻辑
    }

    public void OnNextLevelButtonClicked()
    {
        if (!DemoGate.ShouldShowVictoryNextButton(StatusContant.levelIndex))
            return;

        int nextId = StatusContant.levelIndex + 1;

        ++StatusContant.levelIndex;
        UIManager.Instance.ShowOnly("ready");
        Debug.Log("Next Level");
    }

    void RefreshVictoryNextLevelButton(Transform victoryRoot)
    {
        bool show = DemoGate.ShouldShowVictoryNextButton(StatusContant.levelIndex);
        var seen = new HashSet<GameObject>();

        void Apply(GameObject go)
        {
            if (go == null || !seen.Add(go)) return;
            go.SetActive(show);
        }

        if (nextLevelButton != null)
            Apply(nextLevelButton.gameObject);

        Transform path = victoryRoot != null ? victoryRoot.Find("start/bu/Button (1)") : null;
        if (path == null && victoryRoot != null)
            path = victoryRoot.Find("start/VictoryCard/bu/Button (1)");
        if (path != null)
            Apply(path.gameObject);

        Transform searchRoot = victoryRoot;
        if (searchRoot == null && settingPanel != null)
            searchRoot = settingPanel.transform.root;

        if (searchRoot != null)
        {
            UnityEngine.UI.Button[] buttons = searchRoot.GetComponentsInChildren<UnityEngine.UI.Button>(true);
            for (int i = 0; i < buttons.Length; i++)
            {
                if (IsVictoryNextLevelButton(buttons[i]))
                    Apply(buttons[i].gameObject);
            }
        }
    }

    static bool IsVictoryNextLevelButton(UnityEngine.UI.Button btn)
    {
        if (btn == null) return false;

        LocalizedButtonText locBtn = btn.GetComponent<LocalizedButtonText>();
        if (locBtn == null)
            locBtn = btn.GetComponentInChildren<LocalizedButtonText>(true);
        if (locBtn != null && locBtn.localizationKey == "Button_NextLevel")
            return true;

        LocalizedText loc = btn.GetComponent<LocalizedText>();
        if (loc == null)
            loc = btn.GetComponentInChildren<LocalizedText>(true);
        if (loc != null && loc.localizationKey == "Button_NextLevel")
            return true;

        int n = btn.onClick.GetPersistentEventCount();
        for (int i = 0; i < n; i++)
        {
            string method = btn.onClick.GetPersistentMethodName(i);
            if (method == "nextGame" || method == "OnNextLevelButtonClicked")
                return true;
        }

        return false;
    }
    public void AnimatePanelEntrance(string key)
    {
        if (!panelDict.ContainsKey(key)) return;

        GameObject panel = panelDict[key];

        // 确保面板显示出来
        panel.SetActive(true);
        if (key == "victory")
        {
            VictoryPanelStyle.Apply(panel.transform);
            VictoryPanelStyle.PresentOverlay(panel.transform);
        }
        else if (key == "defeat")
        {
            VictoryPanelStyle.ApplyDefeat(panel.transform);
            VictoryPanelStyle.PresentOverlay(panel.transform);
        }

        RectTransform rectTransform = panel.GetComponent<RectTransform>();
        rectTransform.localScale = Vector3.one;
        rectTransform.anchoredPosition = Vector2.zero;

        if (key == "defeat")
        {
            Transform card = panel.transform.Find("VictoryCard");
            if (card != null)
            {
                DOTween.Kill(card);
                card.localScale = Vector3.one * 0.86f;
                card.DOScale(1f, 0.34f).SetEase(Ease.OutBack).SetUpdate(true);
            }
        }
        else if (key == "victory") // 胜利面板：从下方弹到屏幕正中
        {
            DOTween.Kill(rectTransform);
            rectTransform.localScale = Vector3.one;

            Vector2 endPos = Vector2.zero;
            float screenH = Mathf.Max(Screen.height, 720f);
            float belowY = -(screenH + 220f);

            const float riseDur = 0.52f;
            const float settleDur = 0.22f;

            rectTransform.anchoredPosition = new Vector2(endPos.x, belowY);
            rectTransform.localScale = Vector3.one * 0.92f;

            AudioListener.pause = false;
            Sequence dropSeq = DOTween.Sequence().SetUpdate(true);

            dropSeq.AppendCallback(() =>
            {
                if (MusicManager.Instance != null && MusicManager.Instance.musicMain != null)
                    MusicManager.Instance.musicMain.VictoryUiJoyTheme();
            });
            dropSeq.AppendCallback(() =>
            {
                if (MusicManager.Instance != null && MusicManager.Instance.musicMain != null)
                    MusicManager.Instance.musicMain.VictoryUiFall();
            });
            dropSeq.Append(
                rectTransform
                    .DOAnchorPos(new Vector2(endPos.x, 18f), riseDur)
                    .SetEase(Ease.OutCubic));
            dropSeq.Join(
                rectTransform
                    .DOScale(1.03f, riseDur)
                    .SetEase(Ease.OutCubic));
            dropSeq.AppendCallback(() =>
            {
                if (MusicManager.Instance != null && MusicManager.Instance.musicMain != null)
                    MusicManager.Instance.musicMain.VictoryUiLand();
            });
            dropSeq.Append(
                rectTransform
                    .DOAnchorPos(endPos, settleDur)
                    .SetEase(Ease.OutQuad));
            dropSeq.Join(
                rectTransform
                    .DOScale(1f, settleDur)
                    .SetEase(Ease.OutQuad));
            dropSeq.OnComplete(() =>
            {
                VictoryPanelStyle.PlayAchievementStamps(panel.transform);
                VictoryScoreFlyFx.DropIntoScoreSlot();
            });
        }
        else
        {
            // 其他面板默认无动画
        }
    }
}
