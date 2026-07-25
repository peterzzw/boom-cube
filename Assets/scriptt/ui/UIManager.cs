using System.Collections;
using System.Collections.Generic;
using UnityEngine;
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
        LocalizationManager.LoadLanguage(Language.English);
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

        Transform settingRoot = GetSettingPanelRoot();
        if (settingRoot != null)
            settingRoot.gameObject.SetActive(true);

        settingPanel.SetActive(true);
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
            canvas.gameObject.SetActive(false);
        }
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
                if (child.name == "GuideRoot" || child.name == "LevelScorePanel" || child.name == "FogVideoDebug")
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

            canvas.gameObject.SetActive(false);
        }

        LevelScorePanel.EnsureVisible();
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
    public void ShowOnly(string key)
    {
        // MusicManager.Instance.ButtonChioseMusic();
        foreach (var panel in panelDict.Values)
        {
            panel.SetActive(false);
        }

        if (key == "no")
        {
            StripGameplayUiExceptSettings();
            LevelScorePanel.EnsureVisible();
            LevelScorePanel.Instance?.RestoreAfterGuide();
            return;
        }

        if (panelDict.ContainsKey(key))
        {
            List<UnityEngine.UI.Button> buttonsInPanel = GetAllActiveButtons(panelDict[key].transform);

            // 主菜单仅鼠标操作，不注册键盘 Tab 导航
            if (key == "main")
            {
                if (ButtonTabNavigator.Instance != null)
                    ButtonTabNavigator.Instance.OnPanelOpened(new List<UnityEngine.UI.Button>());
            }
            else if (ButtonTabNavigator.Instance != null)
            {
                ButtonTabNavigator.Instance.OnPanelOpened(buttonsInPanel);
            }
            AnimatePanelEntrance(key); // 改为执行动画
            if (key == "main")
                HtmlStyleHomeMenu.Instance?.OnMainPanelShown();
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
        // ++StatusContant.levelIndex;
        StatusContant.levelIndex = SaveManager.GetMaxUnlockedLevel();
        UIManager.Instance.ShowOnly("ready");
        Debug.Log("Start Game");
        // 开始游戏逻辑
    }
    
    public void OnChangeLanguageClicked()
    {
        // ++StatusContant.levelIndex;
        UIManager.Instance.ShowOnly("changeLanguage");
        // 开始游戏逻辑
    }
    public void OnachievementClicked()
    {
        // ++StatusContant.levelIndex;
        UIManager.Instance.ShowOnly("achievement");
        // 开始游戏逻辑
    }
    public void OnGuidedModeClicked()
    {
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
        UIManager.Instance.ShowOnly("tutoria");
    }
    public void OnResumeGameClicked()
    {
        MainManager.ResumeGame();
    }
    
    public void LevelIndexButtonClicked()
    {
        // ++StatusContant.levelIndex;
        UIManager.Instance.ShowOnly("level");
        UnityEngine.Cursor.visible = true;
        Debug.Log("Start Game");
        // 开始游戏逻辑
    }
    
    public void GoButtonClicked(){
        // 
        // HideAlpha("ready");
        // LevelManager.Instance.LoadLevel(StatusContant.levelIndex);
        // Score2Manager.Instance.lessStartData();
        // if(StatusContant.levelIndex>50){
            LevelManager.Instance.LoadLevel(StatusContant.levelIndex);
            LevelAtmosphereGate.ApplyForCurrentLevel();
            if (LevelAtmosphereGate.UsesDawnFogAtmosphere)
                MistyForestAmbientBgm.NotifyGameplayStarted();
            // 第一关需先完成 GuideRoot 引导，再剥离 UI
            if (StatusContant.levelIndex != 1)
                UIManager.Instance.ShowOnly("no");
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
        UIManager.Instance.ShowOnly("main");
        MusicManager.Instance.musicMain.stopAllAudio();
        MainManager.OverGame();
        Debug.Log("Back to Main Menu");
        // 返回主菜单逻辑
    }

    public void OnNextLevelButtonClicked()
    {
        ++StatusContant.levelIndex;
        UIManager.Instance.ShowOnly("ready");
        Debug.Log("Next Level");
        // 进入下一关逻辑
    }
    public void AnimatePanelEntrance(string key)
    {
        if (!panelDict.ContainsKey(key)) return;

        GameObject panel = panelDict[key];

        // 确保面板显示出来
        panel.SetActive(true);

        RectTransform rectTransform = panel.GetComponent<RectTransform>();
        rectTransform.localScale = Vector3.one;
        rectTransform.anchoredPosition = Vector2.zero;

        if (key == "defeat") // 失败面板：从上方掉落
        {
            Transform firstChild = panel.transform.GetChild(0);
            UnityEngine.UI.Image img = firstChild.GetComponent<UnityEngine.UI.Image>();

            if (img != null)
            {
                // 先设置成透明
                Color startColor = img.color;
                startColor.a = 0f;
                img.color = startColor;

                // 渐变到全黑 (黑色 + alpha=1)
                img.DOColor(new Color(0f, 0f, 0f, 1f), 10f);
            }
            // CanvasGroup canvasGroup = panel.GetComponent<CanvasGroup>();

            // if (canvasGroup == null)
            // {
            //     canvasGroup = panel.AddComponent<CanvasGroup>();
            // }

            // firstChild.alpha = 0f;

            // 渐变显示
            // firstChild.DOFade(1f, 8f);  // 1.5秒淡入
        }
        else if (key == "victory") // 胜利面板：从中间放大
        {
            LevelData data = SaveManager.GetLevelData(StatusContant.levelIndex);
            
            rectTransform.localScale = Vector3.zero; // 初始缩小到0
            rectTransform.DOScale(Vector3.one, 0.2f).SetEase(Ease.OutBack).OnComplete(() =>
            {
                Transform victoryIcon = rectTransform.Find("start/VictoryIcon");

                // Icon 心跳震动
                Sequence iconSeq = DOTween.Sequence();
                int vibrateCount = 3;
                float scaleFactor = 1.2f;
                float duration = 0.3f;

                for (int i = 0; i < vibrateCount; i++)
                {
                    iconSeq.Append(victoryIcon.DOScale(scaleFactor, duration).SetEase(Ease.OutQuad));
                    iconSeq.Append(victoryIcon.DOScale(1f, duration).SetEase(Ease.InQuad));
                }

                // 震动结束后播放星星评分
                iconSeq.OnComplete(() =>
                {
                    // 播放星星盖章动画 (假设你有一个 StarStampAnimator 脚本)
                    // int starCount = data.stars;  // 你根据得分计算获得几颗星
                    // // MainManager.GetScoreMusic();
                    // FindObjectOfType<StarStampAnimator>().PlayStampEffect(starCount);
                });
            });
        }
        else
        {
            // 其他面板默认无动画
        }
    }
}
