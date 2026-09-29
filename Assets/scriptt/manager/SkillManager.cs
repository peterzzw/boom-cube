using UnityEngine;
using System.Collections.Generic; // 
using UnityEngine.UI;
using TMPro;
public class SkillManager: MonoBehaviour
{
    public Transform[] itemGroups; // 手动拖 Item1、Item2、Item3 进来
    public int currentIndex = 0;
    public static event System.Action<int, int> OnSkillCountChanged;
    public GameObject skillPanel;
    public GameObject playerController;
    private Dictionary<int, int> skillCounts;
    int[] downType = new int[] {3, 4};//主线程里下落得方块类型，用于落下后得逻辑处理
    void Start()
    {
        skillCounts = StatusContant.skillCounts;
        skillCounts[0] = 2;
        skillCounts[1] = 4;
        OnSkillCountChanged?.Invoke(0, skillCounts[0]);
        OnSkillCountChanged?.Invoke(1, skillCounts[1]);
        UpdateSkillTexts();
        defutSelect();
        
        // 每次激活时，自动选中第一个技能数 > 0 的按钮
        
    }
    public void defutSelect(){
        
        for (int i = 0; i < itemGroups.Length; i++)
        {
            if (skillCounts.ContainsKey(i) && skillCounts[i] > 0)
            {
                SetSelected(i);
                break; // 找到就退出循环
            }
        }
    }
    void Awake(){
        
    }
    public void updateSkillCount(int index){
        Dictionary<int, int> skillCounts = StatusContant.skillCounts;
        skillCounts[index]++;
        // UpdateSkillTexts();
        OnSkillCountChanged?.Invoke(index, skillCounts[index]);
    }
    void UpdateSkillTexts()
    {
        Dictionary<int, int> skillCounts = StatusContant.skillCounts;
        for (int i = 0; i < itemGroups.Length; i++)
        {
            int count = skillCounts.ContainsKey(i) ? skillCounts[i] : 0;
            string countText = count.ToString();

            // --- Button_Normal 部分 ---
            Transform btnNormal = itemGroups[i].Find("Button_Normal");
            if (btnNormal != null)
            {
                Transform textTrans = btnNormal.Find("Text");
                if (textTrans != null)
                {
                    TextMeshProUGUI textNormal = textTrans.GetComponent<TextMeshProUGUI>();
                    if (textNormal != null)
                    {
                        textNormal.text = countText;
                    }
                }

                Button buttonNormal = btnNormal.GetComponent<Button>();
                if (buttonNormal != null)
                {
                    buttonNormal.interactable = count > 0;
                }
            }

            // --- Button_Selected 部分 ---
            Transform btnSelected = itemGroups[i].Find("Button_Selected");
            if (btnSelected != null)
            {
                Transform textTransSel = btnSelected.Find("Text");
                if (textTransSel != null)
                {
                    TextMeshProUGUI textNormal = textTransSel.GetComponent<TextMeshProUGUI>();
                    if (textNormal != null)
                    {
                        textNormal.text = countText;
                    }
                }

                Button buttonSelected = btnSelected.GetComponent<Button>();
                if (buttonSelected != null)
                {
                    buttonSelected.interactable = count > 0;
                }
            }
        }
    }
    public void SetSelected(int index)
    {
        Dictionary<int, int> skillCounts = StatusContant.skillCounts;
        if (skillCounts.ContainsKey(index) && skillCounts[index] > 0)
            {
            currentIndex = index;

            for (int i = 0; i < itemGroups.Length; i++)
            {
                Transform group = itemGroups[i];
                Transform btnNormal = group.Find("Button_Normal");
                Transform btnSelected = group.Find("Button_Selected");

                if (btnNormal != null && btnSelected != null)
                {
                    bool isSelected = (i == index);
                    btnNormal.gameObject.SetActive(!isSelected);
                    btnSelected.gameObject.SetActive(isSelected);
                }
            }
        }
    }
    public void useSkill(){
        Dictionary<int, int> skillCounts = StatusContant.skillCounts;
        skillCounts[currentIndex]--;
        // UpdateSkillTexts();
        OnSkillCountChanged?.Invoke(currentIndex, skillCounts[currentIndex]);
        skillPanel.SetActive(false);
        PlayerController p = playerController.GetComponent<PlayerController>();
        p.changeDoingCubeType(downType[currentIndex]);
        AudioListener.pause = false; // 恢复音频
        StatusContant.UPDATEFLAG=1;
    }
    void OnEnable()
    {
        Dictionary<int, int> skillCounts = StatusContant.skillCounts;
        // 每次激活时，自动选中第一个技能数 > 0 的按钮
        for (int i = 0; i < itemGroups.Length; i++)
        {
            if (skillCounts.ContainsKey(i) && skillCounts[i] > 0)
            {
                SetSelected(i);
                break; // 找到就退出循环
            }
        }
    }
    void Update()
    {
        if (skillPanel == null || !skillPanel.activeInHierarchy)
            return;
        if (SkillUseOverlayUi.IsOpen)
            return;
        if (InGameKeyBindPopupUi.IsOpen)
            return;
        if (HouseSupplyUi.IsOpen)
            return;
        if (itemGroups == null || itemGroups.Length == 0)
            return;
        Dictionary<int, int> skillCounts = StatusContant.skillCounts;
        if (skillCounts == null) return;
        // 监听 Tab 键
        if (Input.GetKeyDown(KeyCode.Tab))
        {
                // 查找下一个有技能数量的按钮
            int originalIndex = currentIndex;
            int nextIndex = currentIndex;

            do
            {
                nextIndex = (nextIndex + 1) % itemGroups.Length;
            }
            while ((skillCounts.ContainsKey(nextIndex) && skillCounts[nextIndex] <= 0) && nextIndex != originalIndex);

            // 如果找到了可用的技能，就切换
            if (skillCounts.ContainsKey(nextIndex) && skillCounts[nextIndex] > 0)
            {
                SetSelected(nextIndex);
            }
        }
        if (Input.GetKeyDown(KeyCode.Return))
        {
            useSkill();
            Debug.Log(currentIndex);
        }
    }
}
