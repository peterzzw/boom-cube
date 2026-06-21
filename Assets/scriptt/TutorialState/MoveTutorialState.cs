using UnityEngine;
using UnityEngine.UI;
using TMPro;
using System.Collections.Generic;
public class MoveTutorialState : ITutorialState
{
    private List<string> moveList = new List<string>
    {
        "moveleft",
        "moveright",
        "moveforward",
        "movebackward"
    };  
    private List<string> roteList = new List<string>
    {
        "roteleft",
        "roteright",
        "lookdown",
        "lookup"
    };
    private List<string> fixList = new List<string>
    {
        
        "shapeswitch",
    };
    private List<string> downList = new List<string>
    {
        "fastdrop",
    };
    private List<string> anctionList;
    private TextMeshProUGUI text;
    private GameObject textPanel;  // 父节点
    private string activeChildName; // 要显示的子节点名称，比如 "T1"
    private List<TextBlinkTMP> allBlinkers;
    private int fineshLength =0;
    private int fineshCount = 0; 
    private int panelIndex;
    private string description;
    private Button nextButton2;
    HashSet<string> collectedItems = new HashSet<string>();
    public MoveTutorialState(GameObject panel, string childName,TextMeshProUGUI textComponent, string desc,Button nextButton,List<TextBlinkTMP> allBlis,int index)
    {
        collectedItems.Clear();
        textPanel = panel;
        activeChildName = childName;
        allBlinkers = allBlis;
        nextButton2 = nextButton;
        panelIndex = index;
        description = desc;
        text = textComponent;
    }
    public void Enter()
    {   
        if(panelIndex==1){
            fineshCount=4;
            foreach (string action in moveList)
            {
                InputStatus.SetKey(action,true);
            }
            anctionList = moveList;
        }
        if(panelIndex==2){
            fineshCount=4;
            foreach (string action in roteList)
            {
                InputStatus.SetKey(action,true);
            }
            anctionList = roteList;
        }
        if (panelIndex == 3)
        {
            fineshCount = 1;
            foreach (string action in fixList)
            {
                InputStatus.SetKey(action, true);
            }
            anctionList = fixList;
        }
        if (panelIndex == 4)
        {
            fineshCount = 1;
            foreach (string action in downList)
            {
                InputStatus.SetKey(action, true);
            }
            anctionList = downList;
        }
        if (text != null)
            text.text = description;
        if (textPanel == null) return;

        // 1️⃣ 隐藏所有子节点
        foreach (Transform child in textPanel.transform)
        {
            child.gameObject.SetActive(false);
        }

        // 2️⃣ 显示指定子节点
        Transform target = textPanel.transform.Find(activeChildName);
        if (target != null)
        {
            target.gameObject.SetActive(true);
        }
        else
        {
            Debug.LogWarning($"找不到子节点: {activeChildName}");
        }

        finished = false;
    }
    public void StartSpecificBlink(string buttonName)
    {
        foreach (var blinker in allBlinkers)
        {
            if (blinker.actionName == buttonName)
            {
                blinker.SetKeyBind();
                if(collectedItems.Count==fineshCount){
                    nextButton2.gameObject.SetActive(true);
                }   
            }
        }
    }
    public void Update()
    {
        
        foreach(var text  in anctionList){
            if (Input.GetKeyDown(GameUtils.GetKeyForAction(text)))
            {
                if(!InputStatus.GetKey(text)){
                    return;
                }else{
                    collectedItems.Add(text);
                    if (panelIndex!=4)
                    {
                        StartSpecificBlink(text);
                    }
                    
                }
            } 
        }    
    }

    public void Exit()
    {
        // text.text = "";
    }

    private bool finished = false;
    public bool IsFinished() => finished;
    public void FinishManually()
    {
        finished = true;
    }
}
