using UnityEngine;
using UnityEngine.UI;
using System.Collections.Generic;
using TMPro;
public class NodeController2 : MonoBehaviour
{
    [Header("要复制的原始节点")]
    public GameObject templateNode;
    public PanelMove panelMove;
    public Material panelMaterial;

    [Header("循环次数")]
    public int nodeCount = 10;

    [Header("当前 index")]
    public int index =4;
    public int chapterIndex =1;

    private List<GameObject> nodes = new List<GameObject>();

    void Start()
    {
        // 清空已有节点
        nodes.Clear();

        for (int i = 0; i < nodeCount; i++)
        {
            int index = i; // ⭐ 关键！缓存一份
            // 复制节点
            GameObject newNode = Instantiate(templateNode, templateNode.transform.parent);
            newNode.name = "Node_" + i;

            nodes.Add(newNode);
            Button btn = newNode.GetComponent<Button>();
            btn.onClick.AddListener(() => OnButtonClicked(index));
        }

        // 隐藏模板节点
        templateNode.SetActive(false);

        // 创建完节点后再按解锁状态刷新（第 2 章第 1 关开放）
        SetIndex();
    }
    void OnButtonClicked(int index)
    {
        EndlessMode.End();
        Debug.Log("点击了按钮 index = " + index);
        int nums = ChapterUtil.LevelIdOf(chapterIndex - 1, index) - 1;
        // 未解锁关不可进
        if (nums > this.index)
            return;

        StatusContant.levelIndex = nums + 1;
        UIManager.Instance.ShowOnly("ready");
        loadingGame();
    }
    public void startGame()
    {
        if (HtmlStyleLevelSelect.TryConsumeLevelLock())
        {
            EndlessMode.End();
            Debug.Log($"[NodeController2] startGame ignored overwrite → keep level {StatusContant.levelIndex}");
            UIManager.Instance.ShowOnly("ready");
            loadingGame();
            return;
        }

        if (UIManager.Instance != null)
            UIManager.Instance.StartEndlessMode();
    }
    public void restartGame()
    {
        MusicManager.Instance.musicMain.stopAllAudio();
        UIManager.Instance.ShowOnly("ready");
        loadingGame();
    }
     public void loadingGame()
    {
        HtmlStyleLevelSelect.TryConsumeLevelLock();

        if (panelMaterial != null)
            panelMaterial.color = new Color(1f, 1f, 1f, .2f);
        AchievementManager.Instance.ResetPerGameAchievements();
        if (panelMove != null)
            panelMove.SnapCollapsed();
        StatusContant.isToFuck = 1;
        LevelConfig config = LevelConfigLoader.Instance != null
            ? LevelConfigLoader.Instance.GetLevel(StatusContant.levelIndex)
            : null;
        if (config == null)
        {
            Debug.LogError($"[NodeController2] 找不到关卡配置 levelId={StatusContant.levelIndex}");
            return;
        }
        StatusContant.levelConfig = config;
        if (config.difficultyObject?.paramsData?.colorTypes != null)
            StatusContant.colorTypes = GameUtils.ConvertTypes(config.difficultyObject.paramsData.colorTypes);

        // 只记关卡配置；重活交给加载协程，避免点击当帧卡死
        Debug.Log($"[NodeController2] loadingGame level={StatusContant.levelIndex}");
        Score2Manager.Instance?.resetScore();
        FakeLoadingBarManager.Instance.StartLoading();
    }
    public void GenerateLevel(int levelIndex)
    {   
        if(levelIndex>50){
           
        }else{
            
            int index = GameConfig.GetLevelScriptSlot(StatusContant.levelIndex);
            if (index >= 0 && index < LevelDataGenerator.LevelGenerators.Length)
            {
                LevelDataGenerator.LevelGenerators[index]();  // 动态调用
            }
            else
            {
                Debug.LogError("关卡索引超出范围！");
            }
        }
        
    }
    public void UpdateNodes()
    {
        for (int i = 0; i < nodes.Count; i++)
        {
            Transform node = nodes[i].transform.Find("Image");
            Transform yes = node.transform.Find("yes");
            Transform yes2 = node.transform.Find("yes2");
            Transform no = node.transform.Find("no");
            TMP_Text tmp1 = yes.GetComponentInChildren<TMP_Text>();
            string shown = ChapterUtil.DisplayNumberOf(chapterIndex - 1, i).ToString();
            tmp1.text = shown;
            TMP_Text tmp2 = yes.GetComponentInChildren<TMP_Text>();
            tmp2.text = shown;
            TMP_Text tmp3 = yes2.GetComponentInChildren<TMP_Text>();
            tmp3.text = shown;
           
           int nums = ChapterUtil.LevelIdOf(chapterIndex - 1, i) - 1;
            if (nums < index)
            {
                yes.gameObject.SetActive(true);
                yes2.gameObject.SetActive(false);
                no.gameObject.SetActive(false);
            }
            else if (nums == index)
            {
                yes.gameObject.SetActive(false);
                yes2.gameObject.SetActive(true);
                no.gameObject.SetActive(false);
            }
            else
            {
                yes.gameObject.SetActive(false);
                yes2.gameObject.SetActive(false);
                no.gameObject.SetActive(true);
            }
        }
    }
    void OnEnable(){
        this.SetIndex();
    }
    // 可外部调用，改变 index 并刷新显示
    public void SetIndex()
    {
        int unlockedLevel = SaveManager.GetMaxUnlockedLevel();
        int uiChapter0 = chapterIndex - 1;
        // 第 3 / 4 章至少开放第 1 关
        if (chapterIndex >= 3)
        {
            int chapterFirstProgress = ChapterUtil.LevelIdOf(uiChapter0, 0) - 1;
            if (unlockedLevel < chapterFirstProgress)
                unlockedLevel = chapterFirstProgress;
        }
        // 选关第三章（显示 41–60，玩法仍是 21–40）额外开放第 2 关
        if (uiChapter0 == ChapterUtil.UiChapter3Index)
        {
            int chapterSecondProgress = ChapterUtil.LevelIdOf(uiChapter0, 1) - 1;
            if (unlockedLevel < chapterSecondProgress)
                unlockedLevel = chapterSecondProgress;
        }
        index = unlockedLevel;
        UpdateNodes();
    }
}