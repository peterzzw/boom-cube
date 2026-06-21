// using System.Collections.Generic;
// using UnityEngine;
// using UnityEngine.Video;
// using TMPro;
// using UnityEngine.UI;

// public class TutorialManager : MonoBehaviour
// {
//     private ITutorialState currentState;
//     private Queue<ITutorialState> states = new Queue<ITutorialState>();

//     public GameObject textPanel;  // 父节点
//     public TextMeshProUGUI text;
//     public VideoPlayer videoPlayer;
//     public List<TextBlinkTMP> allBlinkers;
//     public Button nextButton;
//     public Button nextButton2;
//     public VideoClip moveClip;
//     public VideoClip jumpClip;
//     // public Button targetButton; // 玩家需要点击的按钮

//     void Start()
//     {
//         // 自动播放步骤
        
//         states.Enqueue(new VideoTutorialState(textPanel,"vedioManager",videoPlayer, text, "方块有3个类型，分别垂直于x轴，y轴，z轴", moveClip));
//         states.Enqueue(new MoveTutorialState(textPanel,"move",text, "请根据屏幕上闪烁的提示，按下对应的方向键完成移动操作。",nextButton2,allBlinkers,1));
//         states.Enqueue(new MoveTutorialState(textPanel,"rote",text, "请根据屏幕上闪烁的提示，按下对应的方向键完成视角操作。",nextButton2,allBlinkers,2));
//         states.Enqueue(new VideoTutorialState(textPanel, "vedioManager", videoPlayer, text, "每个方块的旋转变化，只能根据各自类型的那个轴进行旋转", jumpClip));
//         states.Enqueue(new MoveTutorialState(textPanel, "fix", text, "根据提示按键操作，对方块进行旋转", nextButton2, allBlinkers, 3));
//         states.Enqueue(new MoveTutorialState(textPanel, "down", text, "根据提示按键操作，将方块下落到地面", nextButton2, allBlinkers, 4));


//         // // 用户操作步骤
//         // states.Enqueue(new UserActionTutorialState(text, "请点击右侧按钮完成操作"));

//         // // 结束步骤
//         // states.Enqueue(new FinishTutorialState(text));

//         // 下一步按钮点击
//         nextButton.onClick.AddListener(() =>
//         {
//             currentState?.FinishManually();
//         });
//         nextButton2.onClick.AddListener(() =>
//         {
//             currentState?.FinishManually();
//         });
        

//         // 玩家操作按钮点击
//         // targetButton.onClick.AddListener(() =>
//         // {
//         //     currentState?.FinishManually();
//         // });

//         NextState();
//     }

//     void Update()
//     {
//         if (currentState == null) return;

//         currentState.Update();

//         if (currentState.IsFinished())
//         {
//             currentState.Exit();
//             NextState();
//         }
//     }
//     void OnEnable()
//     {
//         RestartTutorial();
//     }
//     void NextState()
//     {
//         if (states.Count > 0)
//         {
//             currentState = states.Dequeue();
//             currentState.Enter();
//         }
//         else
//         {
//             currentState = null;
//             Debug.Log("教程结束");
//         }
//     }
//     public void RestartTutorial()
//     {
//         Debug.Log("教程重新开始");

//         // 停止当前状态
//         currentState?.Exit();
//         currentState = null;

//         // 清空队列
//         states.Clear();

//         // 重建教程步骤
//         states.Enqueue(new VideoTutorialState(textPanel,"vedioManager",videoPlayer, text, "方块有3个类型，分别垂直于x轴，y轴，z轴", moveClip));
//         states.Enqueue(new MoveTutorialState(textPanel,"move",text, "请根据屏幕上闪烁的提示，按下对应的方向键完成移动操作。",nextButton2,allBlinkers,1));
//         states.Enqueue(new MoveTutorialState(textPanel,"rote",text, "请根据屏幕上闪烁的提示，按下对应的方向键完成视角操作。",nextButton2,allBlinkers,2));
//         states.Enqueue(new VideoTutorialState(textPanel, "vedioManager", videoPlayer, text, "每个方块的旋转变化，只能根据各自类型的那个轴进行旋转", jumpClip));
//         states.Enqueue(new MoveTutorialState(textPanel, "fix", text, "根据提示按键操作，对方块进行旋转", nextButton2, allBlinkers, 3));
//         states.Enqueue(new MoveTutorialState(textPanel, "down", text, "根据提示按键操作，将方块下落到地面", nextButton2, allBlinkers, 4));

//         // 启动第一步
//         NextState();
//     }
// }
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Video;
using TMPro;
using UnityEngine.UI;

public class TutorialManager : MonoBehaviour
{
    private ITutorialState currentState;
    private Queue<ITutorialState> states = new Queue<ITutorialState>();

    public GameObject textPanel;
    public TextMeshProUGUI text;
    public VideoPlayer videoPlayer;
    public List<TextBlinkTMP> allBlinkers;
    public Button nextButton;
    public Button nextButton2;
    public VideoClip moveClip;
    public VideoClip jumpClip;
    public VideoClip doNot;
    public VideoClip howClip;
    public VideoClip redmeClip;

    // Start：仅绑定按钮，不要初始化教程
    void Start()
    {
        nextButton.onClick.AddListener(() => currentState?.FinishManually());
        nextButton2.onClick.AddListener(() => currentState?.FinishManually());
    }

    // 组件每次激活时，都重置整个教程
    void OnEnable()
    {
        RestartTutorial();
    }

    // 每帧更新当前状态
    void Update()
    {
        if (currentState == null) return;

        currentState.Update();

        if (currentState.IsFinished())
        {
            currentState.Exit();
            NextState();
        }
    }

    // 创建一套全新的步骤队列
    private Queue<ITutorialState> BuildTutorialQueue()
    {
        var q = new Queue<ITutorialState>();

        q.Enqueue(new VideoTutorialState(
            textPanel, "vedioManager", videoPlayer, text,
            "方块有3个类型，分别垂直于x轴，y轴，z轴", moveClip));

        q.Enqueue(new MoveTutorialState(
            textPanel, "move", text,
            "请根据屏幕上闪烁的提示，按下对应的方向键完成移动操作。",
            nextButton2, allBlinkers, 1));

        q.Enqueue(new VideoTutorialState(
            textPanel, "vedioManager", videoPlayer, text,
            "方块碰到墙壁或其他方块时，将无法移动或旋转。", doNot));
        q.Enqueue(new VideoTutorialState(
            textPanel, "vedioManager", videoPlayer, text,
            "方块有3个类型，分别垂直于x轴，y轴，z轴", howClip));
        q.Enqueue(new VideoTutorialState(
            textPanel, "vedioManager", videoPlayer, text,
            "方块有3个类型，分别垂直于x轴，y轴，z轴", redmeClip));   
        q.Enqueue(new MoveTutorialState(
            textPanel, "rote", text,
            "请根据屏幕上闪烁的提示，按下对应的方向键完成视角操作。",
            nextButton2, allBlinkers, 2));

        q.Enqueue(new VideoTutorialState(
            textPanel, "vedioManager", videoPlayer, text,
            "每个方块的旋转变化，只能根据各自类型的那个轴进行旋转", jumpClip));

        q.Enqueue(new MoveTutorialState(
            textPanel, "fix", text,
            "根据提示按键操作，对方块进行旋转",
            nextButton2, allBlinkers, 3));

        q.Enqueue(new MoveTutorialState(
            textPanel, "down", text,
            "根据提示按键操作，将方块下落到地面",
            nextButton2, allBlinkers, 4));
         


        return q;
    }

    // 每次激活时调用，完全从头开始教程
    public void RestartTutorial()
    {
        Debug.Log("教程重新开始");

        // 停止当前状态
        currentState?.Exit();
        currentState = null;

        // 构建新的教程队列
        states = BuildTutorialQueue();

        // 开始第一步
        NextState();
    }

    // 进入下一步骤
    void NextState()
    {
        if (states.Count > 0)
        {
            currentState = states.Dequeue();
            currentState.Enter();
        }
        else
        {
            currentState = null;
            Debug.Log("教程结束");

            // 如果你想教程播放完后自动关闭自身：
            // gameObject.SetActive(false);
        }
    }
}
