using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using System;
using TMPro;
using DG.Tweening;
using UnityEngine.UI;
using System.Linq;

public class Level201:MonoBehaviour,LevelInterface{
    public GroupedDataSaver saver;
    public Material newMaterial; // 新材质
    public Material lastMaterial; // 新材质
    private List<GroupedDataSaver.DataGroup> allGroups;
    public BlockExplosion explosionController;
    private Image targetImage;
    public Image nextObj;
    public Image nextObj1;
    public Image startIma;
    private int flagIndex = 0;
    private int finshNum = 100;
    private int finshNumEd = 0;
    public GameObject UIprogess;
    public UIFlyToTarget uIFlyToTarget;
    public List<GameObject> gs;
    private int groupIndex = 0;
    
    // public List<List<Vector3>> data;
    private string[] keyNames = new string[]
    {
        "A",
        "D",
        "W",
        "S",
        "\u2190",
        "\u2192",
        "Q",
        "E",
        "\u2193",
        "\u2423"
    };
    private string[] actionKeysGroup1 = new string[]
    {
        "moveleft",
        "moveright",
        "moveforward",
        "movebackward",
    };
    private string[] actionKeysGroup2 = new string[]
    {
        "roteleft",
        "roteright",
        "lookdown",
        "lookup",
        "fastdrop",
        "shapeswitch"
    };
    private int musicKey = 11;
    public PlayerController playerController;
    private int groundIndex=5;
    private int codeIndex =0;
    // public TextMeshProUGUI hide;
    public List<TextBlinkTMP> allBlinkers;
    public static GroundInterface ground;
    private List<GameObject> cunes = new List<GameObject>();
    public Level201()
    {
       
    }
    void Awake() {
    //    GameObject musicManagerObj = GameObject.FindWithTag("musicManager");
    //     if (musicManagerObj != null)
    //     {
    //         MusicManager.in = musicManagerObj.GetComponent<MusicManager>();
    //     }
    //     else
    //     {
    //         Debug.LogError("找不到名为 'Player' 的物体！");
    //     }
        ground = CreateGround(groundIndex);
        ground.showGround();
        // timerText.text = LocalizationManager.GetText("Info_ClearsNumLeft",finishNum).ToString();
    }
    public void StartSpecificBlink(string buttonName)
    {
        foreach (var blinker in allBlinkers)
        {
            if (blinker.actionName == buttonName)
            {
                blinker.SetKeyBind();
            }
        }
    }
    void Update(){
            // if (Input.GetKeyDown(GameUtils.GetKeyForAction("moveleft")))
            // {
            //     if(!InputStatus.GetKey("moveleft")){
            //         return;
            //     }else{
            //         StartSpecificBlink("moveleft");
            //     }
            // }    
    }
    void OnEnable(){
        GameUtils.SetUIProgressVisible(false);
        // hide.SetActive(false);
    }
    public void Nextup(){
        if(TimerManager.Instance!=null){
            TimerManager.Instance.ResumeGame();
        }
        StatusContant.UPDATEFLAG=1;
        MusicManager.Instance.musicMain.ResumeGame();
        nextObj.gameObject.SetActive(false);
    }
    void hideAllGround(int index){
        GameObject ground = GameObject.FindWithTag("ground");
        Transform parentTransform = ground.transform; // 获取父物体的 Transform
        for (int i = 0; i < parentTransform.childCount; i++)
        {
            Transform child = parentTransform.GetChild(i);
            string name="g"+index;
            if (child.name == name)
            {
               child.gameObject.SetActive(true);
            }else{
                child.gameObject.SetActive(false);
            }
            Debug.Log("Child: " + child.name);
        }
       
    }
    public static GroundInterface CreateGround(int groundNumber)
    {
        string className = "Ground" + groundNumber;
        Type type = Type.GetType(className);
        if (type != null && typeof(GroundInterface).IsAssignableFrom(type))
        {
            return Activator.CreateInstance(type) as GroundInterface;
        }
        Debug.LogError("找不到类：" + className);
        return null;
    }
    private void Setconfig(){

    }
    void intPositions()
    {
        var groupObj = playerController.allGroups[playerController.lastGroupsIndex];
        int index = 0;
        foreach (GameObject goObject in gs)
        {
            if (goObject != null)
            {
                goObject.SetActive(true);
                Vector3 firstPos = groupObj.coords[index].ToVector3();
                goObject.transform.position = firstPos;
                GameUtils.ShowBlockVisual(goObject.transform);
                GameUtils.SetBlockVisualMaterial(goObject.transform, lastMaterial);
            }
            index++;
        }
        
    }
    void ready()
    {
        flagIndex = 0;
        finshNum = 100;
        finshNumEd = 0;
        TimerManager.Instance.timeLimit = 200;
        StatusContant.UPDATEFLAG = 1;
        StatusContant.FLAG = 1;
        StatusContant.isAutogenerate = 1;
        playerController.go();
        TimerManager.Instance.StartTimer();
        ProgressUI.Instance.SetProgress(0,finshNumEd,finshNum);
        intPositions();
        
        // Nextup();
    }
    public static void SetAllKeysTrue()
    {
        foreach (var key in InputStatus.keyMap.Keys.ToList())
        {
            InputStatus.keyMap[key] = true;
        }
    }
    public void NextStart()
    {
        nextObj1.gameObject.SetActive(false);
        ready();
        UIprogess.SetActive(true);
        UIprogessHideOr();
        GameObject obj = GameObject.FindWithTag("scoreTarget");
        targetImage = obj.GetComponent<Image>();
    }
    private void UIprogessHideOr()
    {
        Transform cubeTransform = UIprogess.transform.Find("shakeJindu");
        cubeTransform.gameObject.SetActive(false);
        Transform cubeTransform1 = UIprogess.transform.Find("shakeJindu1");
        cubeTransform1.gameObject.SetActive(false);
    }
    public void startGame(){
        UIprogess.SetActive(false);
        nextObj1.gameObject.SetActive(true);
        startIma.gameObject.SetActive(true);
        hideAllGround(groundIndex);
        // playerController.down1_speed = .01f;
        playerController.downType=1;
        playerController.reset();
        SetAllKeysTrue();
        playerController.allGroups = saver.GetAllGroups();
        // data = saver.LoadAllCoordinateGroupsFromFile();
        DOVirtual.DelayedCall(1f, () =>
        {
            startIma.gameObject.SetActive(false);
        });
        // MusicManager.Instance.nextPlay(this.musicKey);
        Debug.Log("Child: 333333333333");
    }
    
    public void PlayDownMusic1(){

        // foreach (GameObject clone in playerController.clones)
        // {
        //     Vector3 currentPosition = clone.transform.position;
        //     playerController.tempGroup.coords.Add(new GroupedDataSaver.Coordinate(new Vector3(currentPosition.x, currentPosition.y, currentPosition.z)));

        // }
        // saver.AddGroup(playerController.tempGroup.id, playerController.tempGroup.blockType, new List<Vector3> {
        //     playerController.tempGroup.coords[0].ToVector3(),
        //     playerController.tempGroup.coords[1].ToVector3(),
        //     playerController.tempGroup.coords[2].ToVector3(),
        //     playerController.tempGroup.coords[3].ToVector3()
        // });
        // playerController.tempGroup.coords.Clear();
        foreach (GameObject goObject in gs)
        {
            if (goObject != null)
            {
                goObject.SetActive(false);
            }
        }
        FuckPier();
        Invoke(nameof(intPositions), .8f);

        MusicManager.Instance.PlayDownMusic1();
        if (flagIndex==0)
        {
            flagIndex = 1;
            DOVirtual.DelayedCall(3f, () =>
            {
                if(TimerManager.Instance!=null){
                    TimerManager.Instance.PauseGame();
                }
                StatusContant.UPDATEFLAG=2;
                MusicManager.Instance.musicMain.PauseGame();
                
                nextObj.gameObject.SetActive(true);
            });            
            
        }
    }
    public void PlayDownMusic2(){
        MusicManager.Instance.PlayDownMusic2(this.musicKey);
    }
    public bool KillMusic(){
        return true;
    }
    public bool DownMusic()
    {
        Victory();
        return true;
    }
    
    public void FuckPier(){
        if (PlayerController.Instance != null && PlayerController.Instance.IsInClearFallChain)
            return;
        // foreach (GameObject goObject in gs)
        // {
        //     if (goObject != null)
        //     {
        //         Vector3 firstPos = groupObj.coords[index].ToVector3();
        //         goObject.transform.position = firstPos;
        //     }
        //     index++;
        // }
        if(StatusContant.FLAG==2){
            return;
        }
        foreach (var objA in gs)
        {
            foreach (var objB in playerController.clones)
            {
                if (Vector3.Distance(objA.transform.position, objB.transform.position) <= 0.1f)
                {
                    finshNumEd++;
                    // cunes.Remove(objB);
                    // explosionController.ExplodeAtPosition(objA.transform.position, 0);
                    objA.SetActive(true);
                    GameUtils.ShowBlockVisual(objA.transform);
                    GameUtils.SetBlockVisualMaterial(objA.transform, newMaterial);
                    DOVirtual.DelayedCall(0.5f, () =>
                    {
                        MusicManager.Instance.BlockbreakingMusic();
                        objA.SetActive(false);
                        uIFlyToTarget.FlyFromWorldToUI(targetImage, objB.transform.position, .5f);
                        DOVirtual.DelayedCall(1f, () =>
                        {
                            float length  = (float)finshNumEd/finshNum;
                            
                            if (length>=1)
                            {
                                ProgressUI.Instance.SetProgress(1,finshNum,finshNum);
                                DOVirtual.DelayedCall(1f, () =>
                                {
                                    Victory();
                                });
                            }
                            else
                            {
                               ProgressUI.Instance.SetProgress(length,finshNumEd,finshNum); 
                            }
                        });
                    });
                    // objB.transform.DOScale(Vector3.one, 1f).SetEase(Ease.OutBack).OnComplete(() => {
                    //     Victory();
                    //     StatusContant.UPDATEFLAG=2;
                    // });
                    // StartCoroutine(GameUtils.SlowMotion(0.3f, 1f)); 
                    // explosionController.ExplodeAtPosition(objA.transform.position,0);
                    // CubeManager.Instance.ReturnCube(objA);
                    // objA.GetComponent<BlockController>().TriggerExplosion();

                    // 如果不想重复添加，可以判断一下 sameBlocks 里是否已经存在
                    
                }
                CubeManager.Instance.ReturnCube(objB);
                playerController.blocks.Remove(objB);
                
            }
        }
    }
    public void KillflyMusic(){
        MusicManager.Instance.KillflyMusic(this.musicKey);
    }
    
    public void MusicDong(){
        ground.MusicDong();
    }
   
    public bool checkOver(){
        
        
        return false;
        
    }
    public void Victory(){
        LevelManager.Instance.Victory();
    }
    public void Defeat(){
        LevelManager.Instance.Defeat();
    }
    public void  PlayBoom(List<GameObject> list){
    }
}