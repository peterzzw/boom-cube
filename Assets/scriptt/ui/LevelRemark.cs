using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

public class LevelRemark : MonoBehaviour
{
    [Header("所有图片的父节点 Image")]
    public List<Image> parentImages;
    public List<GameObject> zjImages;

    [Header("对应每个父节点下的 Button")]
    public List<Button> buttons;

    public Color selectedColor = Color.blue;
    public Color normalColor = Color.gray;
    public GameObject levelList;
    public GameObject levelListNo;

    public GameObject panel1;
    public GameObject panel2;
    public List<GameObject> levelLists;

    void Start()
    {
        foreach (var img in parentImages)
        {
            if (img != null)
                img.color = normalColor;
        }
        if (parentImages != null && parentImages.Count > 0 && parentImages[0] != null)
            parentImages[0].color = selectedColor;

        for (int i = 0; i < buttons.Count; i++)
        {
            int index = i;
            if (buttons[i] != null)
                buttons[i].onClick.AddListener(() => OnButtonClicked(index));
        }
    }

    public void SelectLevel(int level)
    {
        foreach (var img in zjImages)
        {
            if (img != null)
                img.SetActive(false);
        }
        if (level >= 0 && level < zjImages.Count && zjImages[level] != null)
            zjImages[level].SetActive(true);
    }

    void OnButtonClicked(int clickedIndex)
    {
        if (panel1 != null)
            panel1.SetActive(false);
        if (panel2 != null)
            panel2.SetActive(false);

        // 第 1 章：保留原装饰 panel1
        // 第 2 / 3 章：只显示关卡列表，不打开半透明遮罩 panel2
        // 第 4 章及以后：仍用 panel2 蒙层
        if (clickedIndex == 0)
        {
            if (panel1 != null)
                panel1.SetActive(true);
        }
        else if (clickedIndex >= 3)
        {
            if (panel2 != null)
                panel2.SetActive(true);
        }

        foreach (var list in levelLists)
        {
            if (list != null)
                list.SetActive(false);
        }
        if (clickedIndex >= 0 && clickedIndex < levelLists.Count && levelLists[clickedIndex] != null)
            levelLists[clickedIndex].SetActive(true);

        for (int i = 0; i < parentImages.Count; i++)
        {
            if (parentImages[i] == null)
                continue;
            parentImages[i].color = (i == clickedIndex) ? selectedColor : normalColor;
        }

        // HTML 关卡选择皮肤：只换章刷新，不重建页面
        HtmlStyleLevelSelect.Instance?.SelectChapter(clickedIndex);
    }
}
