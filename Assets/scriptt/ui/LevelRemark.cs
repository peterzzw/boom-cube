using System.Collections;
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
        // 初始化所有父节点图片颜色
        
        foreach (var img in parentImages)
        {
            img.color = normalColor;
        }
        parentImages[0].color = selectedColor;
        // 给每个按钮添加点击事件
        for (int i = 0; i < buttons.Count; i++)
        {
            int index = i; // 避免闭包问题
            buttons[i].onClick.AddListener(() => OnButtonClicked(index));
        }
    }
    public void SelectLevel(int level)
    {
        foreach (var img in zjImages)
        {
            img.SetActive(false);
        }
        zjImages[level].SetActive(true);
    }
    void OnButtonClicked(int clickedIndex)
    {
        panel1.SetActive(false);
        panel2.SetActive(false);
        if (clickedIndex==0)
        {
            panel1.SetActive(true);
        }
        else
        {
            panel2.SetActive(true);
        }
        foreach (var levelList in levelLists)
        {
            levelList.SetActive(false);
        }
        if (levelLists[clickedIndex])
        {
            levelLists[clickedIndex].SetActive(true);
        }
        
        // if (clickedIndex==0)
        // {
        //     levelList.SetActive(true);
        //     levelListNo.SetActive(false);
        // }
        // else
        // {
        //     levelList.SetActive(false);
        //     levelListNo.SetActive(true);
        // }
        for (int i = 0; i < parentImages.Count; i++)
        {
            // 点击的父节点图片变蓝，其余变灰
            parentImages[i].color = (i == clickedIndex) ? selectedColor : normalColor;
        }
    }
}
