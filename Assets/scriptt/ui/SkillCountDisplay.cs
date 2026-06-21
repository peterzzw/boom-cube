using UnityEngine;
using TMPro;

public class SkillCountDisplay : MonoBehaviour
{
    public int skillIndex; // 👈 要显示哪个技能编号
    private TextMeshProUGUI text;

    void Awake()
    {
        text = GetComponent<TextMeshProUGUI>();
    }

    void OnEnable()
    {
        SkillManager.OnSkillCountChanged += OnSkillCountChanged;
        text.text = StatusContant.skillCounts[skillIndex].ToString();
       
    
    }

    void OnDisable()
    {
        SkillManager.OnSkillCountChanged -= OnSkillCountChanged;
    }

    void OnSkillCountChanged(int index, int newCount)
    {
        if (index == skillIndex)
        {
            text.text = newCount.ToString();
        }
    }
}
