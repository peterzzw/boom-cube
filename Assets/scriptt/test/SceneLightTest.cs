using UnityEngine;
using System.Collections;
using UnityEngine.InputSystem;
using DG.Tweening;
using System.Collections.Generic;

public class SceneLightTest : MonoBehaviour
{
    public static SceneLightTest Instance;
    public Transform a;
    public Transform b;

    public Material lightningMat;
    private float power = 0f;
    public PlayerController playerController;
    private (int rotation, int x, int z) currentResult;
    private int status = 0;
    private int starStatus = 1;
    int isFinish=0;

    float timer = 0f;

    HeightMapBot bot;
    int currentRotation = 0;
    int currentX = 0;
    int currentZ = 0;

    // 目标状态
    int targetRotation = 0;
    int targetX = 0;
    int targetZ = 0;

    void Awake()
    {
        if (Instance != null && Instance != this)
        {
            Destroy(gameObject);
            return;
        }

        Instance = this;
    }

    IEnumerator SimulateKey(Key key)
    {
        // 模拟按下
        InputSimulator.PressKey(key);

        // 等一帧或稍微延迟，让 Input System 处理事件
        yield return new WaitForSeconds(0.1f);

        // 释放所有按键
        InputSimulator.ReleaseAll();
    }

    public Key FromKeyCode(KeyCode code)
    {
        // Key 和 KeyCode 的枚举名字基本一致
        return (Key)System.Enum.Parse(typeof(Key), code.ToString());
    }

    void Start()
    {
        bot = new HeightMapBot();

        if (Keyboard.current == null)
            Debug.Log("No keyboard detected");
        else
            Debug.Log("Keyboard detected");
    }
    public void StepOneAction()
    {
        isFinish=0;
        // 1️⃣ 先旋转
        if (currentRotation != targetRotation)
        {
            currentRotation = (currentRotation + 1) % playerController.randomArray.Count;
            ApplyShape(currentRotation, currentX, currentZ);
            return;
        }

        // 2️⃣ 再移动 X
        if (currentX < targetX)
        {
            currentX++;
            ApplyShape(currentRotation, currentX, currentZ);
            return;
        }
        else if (currentX > targetX)
        {
            currentX--;
            ApplyShape(currentRotation, currentX, currentZ);
            return;
        }

        // 3️⃣ 再移动 Z
        if (currentZ < targetZ)
        {
            currentZ++;
            ApplyShape(currentRotation, currentX, currentZ);
            return;
        }
        else if (currentZ > targetZ)
        {
            currentZ--;
            ApplyShape(currentRotation, currentX, currentZ);
            return;
        }
        isFinish=1;
        // 到达目标（啥也不做）
    }
    public void ResetToInitial()
    {
        currentRotation = 0;
        currentX = 0;
        currentZ = 0;

        ApplyShape(currentRotation, currentX, currentZ);
    }
    public void SnapToTarget(int rotation, int x, int z)
    {
        targetRotation = rotation;
        targetX = x;
        targetZ = z;

        currentRotation = rotation;
        currentX = x;
        currentZ = z;

        ApplyShape(currentRotation, currentX, currentZ);
    }
    void ApplyShape(int rotation, int baseX, int baseZ)
    {
        var shape = playerController.randomArray[rotation];

        for (int i = 0; i < shape.Count; i++)
        {
            Vector3 pos = playerController.clones[i].transform.position;

            pos.x = baseX + shape[i].x;
            pos.z = baseZ + shape[i].z;
            pos.y = shape[i].y + 15;

            playerController.clones[i].transform.position = pos;
        }
    }
    void queryCubeFoo()
    {
        bot.BuildHeightMap(playerController.blocks);

        var result = bot.FindBestPlacement(playerController.randomArray);

        // for (var i = 0; i < playerController.clones.Count; i++)
        // {
        //     Vector3 currentPosition = playerController.clones[i].transform.position;

        //     currentPosition.z = result.z + playerController.randomArray[result.rotation][i].z;
        //     currentPosition.x = result.x + playerController.randomArray[result.rotation][i].x;
        //     currentPosition.y = playerController.randomArray[result.rotation][i].y + 15;

        //     playerController.clones[i].transform.position = currentPosition;
        // }
        currentResult=result;
        targetRotation = result.rotation;
        targetX = result.x;
        targetZ = result.z;
        Debug.Log("旋转形态: " + result.rotation);
        Debug.Log("目标X: " + result.x);
        Debug.Log("目标Z: " + result.z);
    }
    public void autoComtroler()
    {
         if (starStatus == 2){
            queryCubeFoo();
            // playerController.fastDropKeyHeld=true;
            // KeyCode oldKey = GameUtils.GetKeyForAction("fastdrop");
            // Key newKey = FromKeyCode(oldKey);
            DOVirtual.DelayedCall(.5f, () =>
            {
                goNext();
            }); 
            // StartCoroutine(SimulateKey(newKey));
        }
    }
    void goNext()
    {
        if (isFinish==1)
        {
            playerController.fastDropKeyHeld=true;
            isFinish=0;
        }
        else
        {
            StepOneAction();
            DOVirtual.DelayedCall(.1f, () =>
            {
                goNext();
            }); 
        }
        
    }
    void GenerateRandomAchievements()
    {
        List<Achievement> all = AchievementManager.Instance.GetAllAchievements();

        foreach (Achievement a in all)
        {
            // 根据 target 或 completed 设置随机 current
            // 假设 a.completed 是目标完成值
            int target = a.target;

            // 随机当前进度 0 ~ target
            a.current = 0;
            a.completed=false;
        }
        AchievementManager.Instance.achievements = all;
        // 保存到系统（调用你已有的 Save 方法）
        AchievementManager.Instance.SaveAchievements();

        // 刷新 UI
        DynamicGridLayout.Instance.RefreshPanels();

        Debug.Log("随机测试成就已生成并保存");
    }
    void Update()
    {
        // if (starStatus == 2)
        // {
        //     if (!playerController.fastDropKeyHeld)
        //     {
        //         starStatus = 1;

        //         DOVirtual.DelayedCall(2, () =>
        //         {
                    

        //             starStatus = 2;
        //         });
        //     }
        // }

        if (Keyboard.current.aKey.wasPressedThisFrame)
        {
            Debug.Log("Player pressed A");
        }

        if (status == 1)
        {
            if (playerController.clones.Count == 0)
            {
                Debug.Log("11111111------------------111111111");
                InputSimulator.ReleaseAll();
                status = 0;
            }
        }

        if (Keyboard.current.cKey.wasPressedThisFrame)
        {
            starStatus = 2;
        }

        if (Input.GetKeyDown(KeyCode.M))
        {
            ResetToInitial();
        }
        if (Input.GetKeyDown(KeyCode.B))
        {
            // StepOneAction();
            goNext();
        }
        if (Input.GetKeyDown(KeyCode.H))
        {
            // Transform cubeTransform = a.transform.Find("Cube"); 
            // Transform cubeTransform2 = b.transform.Find("Cube"); 
            //  LightningSearch.DrawMeshToMeshLightning(
            //     cubeTransform,
            //     cubeTransform2,
            //     lightningMat
            // );
        }

        if (Input.GetKeyDown(KeyCode.N))
        {
            // PowerUI ui = PowerUI.Instance;
            // ui.power = 0;
            // ui.SetProgress(ui.power, 0.2f);
            GenerateRandomAchievements();
        }

        if (Input.GetKeyDown(KeyCode.O))
        {
            // PowerUI ui = PowerUI.Instance;
            // ui.StopFlashAndPulseY();
            // SaveManager.ClearProgress();
            // FloatTextManager.Instance.Show("+10");
            StatusContant.skillStatus=1;
        }

        if (Input.GetKeyDown(KeyCode.P))
        {
            SceneLightManager1.Instance.ExitIntense();
        }
    }
}