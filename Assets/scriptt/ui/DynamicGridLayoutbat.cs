using UnityEngine;
using UnityEngine.UI;
using TMPro;
public class DynamicGridLayoutbat : MonoBehaviour
{
    public GameObject panelPrefab;   // 预设 Panel
    public RectTransform contentParent;  // Content 节点
    public TextMeshProUGUI letextGUI; 
    public TextMeshProUGUI btimetextGUI; 
    public TextMeshProUGUI ltimetextGUI; 
    public int totalPanels = 4;
    public GameObject[] stars;
    public GameObject Content;
    public int columns = 5;
    public static DynamicGridLayoutbat Instance { get; private set; }
    void Awake()
    {
        Instance = this;
    }
    void OnEnable(){
        this.RefreshPanels();
    }
    void Start()
    {
        
        // int levelIndex, float completionTime, int stars
        SaveManager.Load();
        GeneratePanels();
        AdjustCellSize();
    }
    public void RefreshPanels()
    {
        // 先清空
        foreach (Transform child in contentParent)
        {
            Destroy(child.gameObject);
        }
        SaveManager.Load();
        // 重新生成
        GeneratePanels();
        AdjustCellSize();
    }
    void GeneratePanels()
    {
        int unlockedLevel = SaveManager.GetMaxUnlockedLevel();
        for (int i = 0; i < totalPanels; i++)
        {
            GameObject panel = Instantiate(panelPrefab, contentParent);
            panel.SetActive(true);
            panel.transform.localScale = Vector3.one; // 确保缩放正常
            Transform firstChild = panel.transform.GetChild(0);
            Transform secondChild = panel.transform.GetChild(1);
            Transform threeChild = panel.transform.GetChild(2);
            AddButtonEvent(firstChild.gameObject, i);
            AddButtonEvent(threeChild.gameObject, i);
            AddButtonEvent(secondChild.gameObject, i);
            if (i>unlockedLevel){
                firstChild.gameObject.SetActive(false);
                threeChild.gameObject.SetActive(false);
                secondChild.gameObject.SetActive(true);
                
                secondChild.transform.GetChild(0).GetComponent<TextMeshProUGUI>().text = (i+1).ToString();
            }else if(i==unlockedLevel){
                firstChild.gameObject.SetActive(false);
                threeChild.gameObject.SetActive(true);
                secondChild.gameObject.SetActive(false);
                threeChild.transform.GetChild(0).GetComponent<TextMeshProUGUI>().text = (i+1).ToString();
            }else{
                threeChild.gameObject.SetActive(false);
                firstChild.gameObject.SetActive(true);
                secondChild.gameObject.SetActive(false);
                firstChild.transform.GetChild(0).GetComponent<TextMeshProUGUI>().text = (i+1).ToString();
            }

        }
    }
    void AddButtonEvent(GameObject targetObj, int levelIndex)
    {
        LevelButtonEvent evt = targetObj.AddComponent<LevelButtonEvent>();
        evt.levelIndex = levelIndex;
    }
    public void OnLevelButtonClicked(int levelIndex){
        int unlockedLevel = SaveManager.GetMaxUnlockedLevel();
        LevelData data = SaveManager.GetLevelData(levelIndex);
        Transform firstChild = Content.transform.GetChild(0);
        Transform secondChild = Content.transform.GetChild(1);
        Transform threeChild = Content.transform.GetChild(2);
        threeChild.gameObject.SetActive(false);
        if (data!=null){
            LevelConfig config = LevelConfigLoader.Instance.GetLevel(levelIndex);
            firstChild.gameObject.SetActive(true);
            secondChild.gameObject.SetActive(false);
            letextGUI.text = LocalizationManager.GetText("Info_LevelNo", ChapterUtil.DisplayNumberForLevel(data.levelIndex).ToString());
            btimetextGUI.text = LocalizationManager.GetText(config.name,data.levelIndex.ToString())+"--"+LocalizationManager.GetText(config.num,data.levelIndex.ToString());
            // for (int i = 0; i < 3; i++)
            // {
            //     Transform firstChild1 = stars[i].transform.GetChild(0);
            //     Transform secondChild1 = stars[i].transform.GetChild(1);
            //     if(data.stars>i){
            //         firstChild1.gameObject.SetActive(true);
            //         secondChild1.gameObject.SetActive(false);
            //         threeChild.gameObject.SetActive(false);
            //     }
            //     else{
            //         firstChild1.gameObject.SetActive(false);
            //         secondChild1.gameObject.SetActive(true);
            //         threeChild.gameObject.SetActive(false);
            //     }
            // }
        }else{
            if(unlockedLevel+1==levelIndex){
                secondChild.gameObject.SetActive(true);
            }else{
                threeChild.gameObject.SetActive(true);
                secondChild.gameObject.SetActive(false);
            }
            
            firstChild.gameObject.SetActive(false);
            
        }
    }
    void AdjustCellSize()
    {
        GridLayoutGroup grid = contentParent.GetComponent<GridLayoutGroup>();
        if (grid == null)
        {
            Debug.LogError("Content 必须挂 GridLayoutGroup！");
            return;
        }

        float parentWidth = contentParent.rect.width;
        float parentHeight = contentParent.rect.height;

        int rows = Mathf.CeilToInt((float)totalPanels / columns);

        float spacingX = grid.spacing.x * (columns - 1);
        float spacingY = grid.spacing.y * (rows - 1);

        float cellWidth = (parentWidth - grid.padding.left - grid.padding.right - spacingX) / columns;
        float cellHeight = (parentHeight - grid.padding.top - grid.padding.bottom - spacingY) / rows;

        grid.cellSize = new Vector2(cellWidth, cellHeight);
    }
}
