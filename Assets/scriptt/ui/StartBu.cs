using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;
using TMPro;
using UnityEngine.EventSystems;

public class StartBu : MonoBehaviour
{
    public TextMeshProUGUI textElement;
    public Color selectedColor = Color.yellow;
    public Color normalColor = Color.white;
    public GameObject overlayPanel;
    public GameObject goNextPanel;
    // Start is called before the first frame update
    void Start()
    {
        
    }
     public void OnButtonClick()
    {   
        
        // MainManager.startGame();
        UIManager.Instance.ShowOnly("ready");
        Debug.Log("按钮被点击了！");
        // 在这里执行你想要的逻辑
    }
    // Update is called once per frame
    void Update()
    {
        
    }
    public void ShowOverlay()
    {
        overlayPanel.SetActive(true);
    }

    public void HideOverlay()
    {
        overlayPanel.SetActive(false);
    }
    // public void OnSelect(BaseEventData eventData)
    // {
    //     textElement.color = selectedColor;
    // }

    // public void OnDeselect(BaseEventData eventData)
    // {
    //     textElement.color = normalColor;
    // }
}
