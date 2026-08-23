using UnityEngine;
using UnityEngine.UI;
using System.Collections.Generic;
using TMPro;
public class NodeController : MonoBehaviour
{
    [Header("要复制的原始节点")]
    public GameObject templateNode;
    public PanelMove panelMove;
    public Material panelMaterial;
    public TextMeshProUGUI TotalText;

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

        // 更新显示状态
        UpdateNodes();
    }
    void OnButtonClicked(int index)
    {
        EndlessMode.End();
        Debug.Log("点击了按钮 index = " + index);
        // int unlockedLevel = SaveManager.GetMaxUnlockedLevel();
        // if(unlockedLevel<index){
        //     return;
        // }
        int nums = (chapterIndex-1)*10+index;
        StatusContant.levelIndex = nums + 1;
        UIManager.Instance.ShowOnly("ready");
        loadingGame();
        // 你可以在这里调用别的系统
        // 比如：SetIndex(index);
    }
    public void startGame()
    {
        // 关卡选择页已指定关卡时，禁止主菜单覆盖
        if (HtmlStyleLevelSelect.TryConsumeLevelLock())
        {
            EndlessMode.End();
            Debug.Log($"[NodeController] startGame ignored overwrite → keep level {StatusContant.levelIndex}");
            UIManager.Instance.ShowOnly("ready");
            loadingGame();
            return;
        }

        // 主菜单「开始游戏」→ 无限 / 关卡 选择（场景按钮仍可能指到这里）
        HtmlStyleHomeMenu.Instance?.ShowPlayModeSelect();
    }
    public void nextGame()
    {
        int nextId = StatusContant.levelIndex + 1;
        if (!DemoGate.CanEnterLevel(nextId))
            return;

        EndlessMode.End();
        StatusContant.levelIndex = nextId;
        UIManager.Instance.ShowOnly("ready");
        loadingGame();
    }
    public void restartGame()
    {
        MusicManager.Instance.musicMain.stopAllAudio();
        UIManager.Instance.ShowOnly("ready");
        loadingGame();
    }
     public void loadingGame()
    {
        // 关卡页若已指定关卡，优先保留，防止被 startGame 覆盖后再加载错关
        HtmlStyleLevelSelect.TryConsumeLevelLock();

        AchievementManager.Instance.ResetPerGameAchievements();
        if (panelMove != null)
            panelMove.SnapCollapsed();
        StatusContant.isToFuck = 1;
        LevelConfig config = LevelConfigLoader.Instance != null
            ? LevelConfigLoader.Instance.GetLevel(StatusContant.levelIndex)
            : null;
        if (config == null)
        {
            Debug.LogError($"[NodeController] 找不到关卡配置 levelId={StatusContant.levelIndex}");
            return;
        }
        StatusContant.levelConfig = config;
        if (config.difficultyObject?.paramsData?.colorTypes != null)
            StatusContant.colorTypes = GameUtils.ConvertTypes(config.difficultyObject.paramsData.colorTypes);

        // 只记关卡配置；GenerateLevel / 刷色 / 气氛全部交给加载协程，避免点「进入」当帧卡死
        Debug.Log($"[NodeController] loadingGame level={StatusContant.levelIndex}");
        Score2Manager.Instance?.resetScore();
        FakeLoadingBarManager.Instance.StartLoading();
        if (TotalText != null)
            TotalText.text = "" + StatusContant.score;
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
            tmp1.text = chapterIndex+"-"+(1 + i);
            TMP_Text tmp2 = yes.GetComponentInChildren<TMP_Text>();
            tmp2.text =  chapterIndex+"-"+(1 + i);
            TMP_Text tmp3 = yes2.GetComponentInChildren<TMP_Text>();
            tmp3.text =  chapterIndex+"-"+(1 + i);
           
           int nums = (chapterIndex-1)*10+i;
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
            else // i > index + 1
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
        index = unlockedLevel;
        UpdateNodes();
    }
}