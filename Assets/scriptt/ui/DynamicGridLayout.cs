using UnityEngine;
using UnityEngine.UI;
using System.Collections;
using System.Collections.Generic;
using TMPro;

public class DynamicGridLayout : MonoBehaviour
{
    public GameObject panelPrefab;
    public RectTransform contentParent;
    public TextMeshProUGUI chengType;
    public TextMeshProUGUI jinduText;
    public TextMeshProUGUI finishText;
    public TextMeshProUGUI ltimetextGUI;
    public Image highBar;

    public TextMeshProUGUI minLevel;
    public TextMeshProUGUI maxLevel;

    public GameObject minaLevel;
    public GameObject levels;
    public GameObject levelsItemPrefab;
    public GameObject alls;
    public List<Achievement> totalPanels;
    public GameObject[] stars;
    public GameObject Content;
    public int columns = 5;

    public static DynamicGridLayout Instance { get; private set; }

    void Awake()
    {
        Instance = this;
    }

    void OnEnable()
    {
        
        StartCoroutine(GenerateAndResize());
    }

    void Start()
    {
        
    }

    IEnumerator GenerateAndResize()
    {
        yield return null;
        GeneratePanels();

        // 等一帧让UI布局完成
        
    }

    public void RefreshPanels()
    {
        StartCoroutine(RefreshCoroutine());
    }

    IEnumerator RefreshCoroutine()
    {
        // 清空
        foreach (Transform child in contentParent)
        {
            Destroy(child.gameObject);
        }

        SaveManager.Load();

        // 等一帧再生成
        yield return null;

        GeneratePanels();
    }

    void GeneratePanels()
    {
        foreach (Transform child in contentParent)
        {
            Destroy(child.gameObject);
        }
        totalPanels = AchievementManager.Instance.GetAllAchievements();
        int unlockedLevel = SaveManager.GetMaxUnlockedLevel();

        for (int i = 0; i < totalPanels.Count; i++)
        {
            GameObject panel = Instantiate(panelPrefab, contentParent);
            panel.SetActive(true);
            panel.transform.localScale = Vector3.one;
            Transform disc = System.Array.Find(
                panel.GetComponentsInChildren<Transform>(true),
                t => t.name == "disc"
            );
             if (disc != null)
            {
                TextMeshProUGUI txt = disc.GetComponentInChildren<TextMeshProUGUI>();
                if (txt != null)
                {
                    txt.text = LocalizationManager.GetText(totalPanels[i].name,totalPanels[i].num).ToString();
                    // totalPanels[i].name.ToString();
                }
                if (txt == null)
                {
                    Debug.LogError("❌ Missing TMP in disc: " + disc.name);
                    return;
                }
            }
            Transform icon = panel.transform.Find("Button/icon");
            SetAchievementIcon(icon,totalPanels[i].type);
            Transform btn = panel.transform.Find("Button");
            if (totalPanels[i].current==totalPanels[i].target)
            {
                Image img = btn.GetComponent<Image>();
                img.color = new Color(1f,1f, 1f);
            }
            else if (totalPanels[i].current==0)
            {
                Image img = btn.GetComponent<Image>();
                img.color = new Color(0f,0f, 0f);
            }
            else
            {
                Image img = btn.GetComponent<Image>();
                img.color = new Color(.3f,.3f, .3f);
            }
            AddButtonEvent(panel, i);
        }
        OnLevelButtonClicked(1);
    }

    void AddButtonEvent(GameObject targetObj, int levelIndex)
    {
        LevelButtonEvent evt = targetObj.AddComponent<LevelButtonEvent>();
        evt.levelIndex = levelIndex;
    }
    void SetAchievementIcon(Transform iconRoot, AchievementType type)
    {
        // 先全部隐藏
        for (int i = 0; i < iconRoot.childCount; i++)
        {
            iconRoot.GetChild(i).gameObject.SetActive(false);
        }

        // 根据类型显示对应节点
        string iconName = "";

        switch (type)
        {
            case AchievementType.ClearCount:
                iconName = "1";
                break;
            case AchievementType.ComboCount:
                iconName = "2";
                break;
            case AchievementType.FastDropCount:
                iconName = "3";
                break;
            case AchievementType.PlayGameCount:
                iconName = "4";
                break;
            case AchievementType.PassLevel:
                iconName = "5";
                break;
        }

        Transform icon = iconRoot.Find(iconName);
        if (icon != null)
            icon.gameObject.SetActive(true);
    }
    public void OnLevelButtonClicked(int levelIndex)
    {
        Achievement achievement=totalPanels[levelIndex];
        highBar.fillAmount = (float)achievement.current/achievement.target;
        TextMeshProUGUI txt = chengType.GetComponentInChildren<TextMeshProUGUI>();
        if (txt != null)
        {
            txt.text =LocalizationManager.GetText("Info_"+ achievement.type.ToString(),0).ToString();
        }
        TextMeshProUGUI txt2 = jinduText.GetComponentInChildren<TextMeshProUGUI>();
        if (txt2 != null)
        {
            if (achievement.current==achievement.target)
            {
                finishText.gameObject.SetActive(true);
                txt2.gameObject.SetActive(false);
            }
            else
            {
                txt2.text =achievement.current.ToString()+"/"+ achievement.target.ToString();
                finishText.gameObject.SetActive(false);
                txt2.gameObject.SetActive(true);
            }
            
        }
        minaLevel.gameObject.SetActive(false);
        levels.gameObject.SetActive(false);
        alls.gameObject.SetActive(false);
        if (achievement.allowedLevels!=null)
        {
            foreach (Transform child in levels.transform)
            {
                Destroy(child.gameObject);
            }
            for (int i = 0; i < achievement.allowedLevels.Count; i++)
            {
                levels.gameObject.SetActive(true);
                GameObject imageObj = Instantiate(levelsItemPrefab, levels.transform);
                imageObj.SetActive(true);
                TextMeshProUGUI txt6 = imageObj.GetComponentInChildren<TextMeshProUGUI>();
                if (txt6 != null)
                {
                    txt6.text = achievement.allowedLevels[i].ToString();
                }
            }    
            
            
        }else if (achievement.maxLevel==0)
        {
            alls.gameObject.SetActive(true);
        }
        else
        {
            minaLevel.gameObject.SetActive(true);
            TextMeshProUGUI txt3 = minLevel.GetComponentInChildren<TextMeshProUGUI>();
            if (txt3 != null)
            {
                txt3.text =achievement.minLevel.ToString();
            }
            TextMeshProUGUI txt4 = maxLevel.GetComponentInChildren<TextMeshProUGUI>();
            if (txt4 != null)
            {
                txt4.text =achievement.maxLevel.ToString();
            }
        }


        // if (achievement.allowedLevels==null)
        // {
            
        // }
        // else if(achievement.maxLevel==0)
        // {
        //     levels.gameObject.SetActive(true);
        // }
        // else
        // {
        //     alls.gameObject.SetActive(true);
        // }
        
    }

    void AdjustCellSize()
    {
        return;
        GridLayoutGroup grid = contentParent.GetComponent<GridLayoutGroup>();
        if (grid == null)
        {
            Debug.LogError("Content 必须挂 GridLayoutGroup！");
            return;
        }

        // 强制刷新布局
        LayoutRebuilder.ForceRebuildLayoutImmediate(contentParent);

        float parentWidth = contentParent.rect.width;
        float parentHeight = contentParent.rect.height;

        int rows = Mathf.CeilToInt((float)totalPanels.Count / columns);

        float spacingX = grid.spacing.x * (columns - 1);
        float spacingY = grid.spacing.y * (rows - 1);

        float cellWidth = (parentWidth - grid.padding.left - grid.padding.right - spacingX) / columns;
        float cellHeight = (parentHeight - grid.padding.top - grid.padding.bottom - spacingY) / rows;

        grid.cellSize = new Vector2(cellWidth, cellHeight);
    }
}