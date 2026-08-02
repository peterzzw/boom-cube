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
        Debug.Log("点击了按钮 index = " + index);
        int nums = (chapterIndex - 1) * ChapterUtil.LevelsPerChapter + index;
        // 未解锁关不可进
        if (nums > this.index)
            return;

        StatusContant.levelIndex = nums + 1;
        UIManager.Instance.ShowOnly("ready");
        loadingGame();
    }
    public void startGame()
    {
        StatusContant.levelIndex = SaveManager.GetMaxUnlockedLevel()+1;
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
        if (panelMaterial != null)
            panelMaterial.color = new Color(1f, 1f, 1f, .2f);
        AchievementManager.Instance.ResetPerGameAchievements();
        // 进关先收起；真正开始后由 GoButtonClicked 延迟 2 秒 MoveRight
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
        GenerateLevel(StatusContant.levelIndex);
        if (StatusContant.levelIndex == 1)
            StatusContant.cubeColor = GameUtils.Chapter1Level1BlockColor;
        else
            StatusContant.cubeColor = GameUtils.GetRandomBrightColor();
        Score2Manager.Instance?.resetScore();
        FakeLoadingBarManager.Instance.StartLoading();
        ChapterSceneRouter.SwitchForCurrentLevel(StatusContant.levelConfig.scene);
        LevelAtmosphereGate.ApplyForCurrentLevel();
        GameUtils.ApplyLevelDownSpeed(0f, LevelManager.Instance != null ? LevelManager.Instance.playerController : null);
        PowerUI.Instance?.setDownSpeed();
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
           
           int nums = (chapterIndex - 1) * ChapterUtil.LevelsPerChapter + i;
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
        // 第 2 / 3 章至少开放第 1 关（进度比较值 = (chapter-1)*10）
        if (chapterIndex >= 2)
        {
            int chapterFirstProgress = (chapterIndex - 1) * ChapterUtil.LevelsPerChapter;
            if (unlockedLevel < chapterFirstProgress)
                unlockedLevel = chapterFirstProgress;
        }
        // 第二章额外开放第 2 关（levelId=12 → progress index 11）
        if (chapterIndex == 2)
        {
            int chapterSecondProgress = (chapterIndex - 1) * ChapterUtil.LevelsPerChapter + 1;
            if (unlockedLevel < chapterSecondProgress)
                unlockedLevel = chapterSecondProgress;
        }
        index = unlockedLevel;
        UpdateNodes();
    }
}