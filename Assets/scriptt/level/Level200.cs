using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using System;
using TMPro;
using DG.Tweening;
using UnityEngine.UI;

public class Level200:MonoBehaviour,LevelInterface{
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
    public GroupedDataSaver saver;
    private List<GroupedDataSaver.DataGroup> allGroups;
    public TextMeshProUGUI redmeText;
    public TextMeshProUGUI codeText;
    public PlayerController playerController;
    private int groundIndex=2;
    private int codeIndex =0;
    public TextMeshProUGUI hide;
    public List<TextBlinkTMP> allBlinkers;
    public static GroundInterface ground;
    public GameObject UIprogess; 
    public Image startIma;
    public Image BACK;
    private List<GameObject> cunes = new List<GameObject>();
    public Level200()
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
        codeIndex++;
        InputStatus.SetKey("moveleft",true);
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

    void ready(){
        startIma.gameObject.SetActive(true);
        codeIndex = 0;
        StatusContant.UPDATEFLAG=1;
        StatusContant.FLAG=1;
        StatusContant.isAutogenerate=1;
        playerController.go();
        InputStatus.SetAll(false);
        BACK.gameObject.SetActive(false);
        Nextup();
        DOVirtual.DelayedCall(1f, () =>
        {
            startIma.gameObject.SetActive(false);
        });
    }
    public void startGame(){
        hideAllGround(groundIndex);
        // playerController.down1_speed = 0f;
        playerController.downType=1;
        StatusContant.down1_speed = 0f;
        playerController.reset();
        playerController.allGroups = saver.GetAllGroups();
        ready();
        foreach (var block in playerController.clones)
        {
            Vector3 pos = block.transform.position;
            block.transform.position = new Vector3(pos.x, pos.y-10, pos.z);
        }    
                    // cunes.Remove(objB);
                    // explosionController
        // MusicManager.Instance.nextPlay(this.musicKey);
        Debug.Log("Child: 333333333333");
    }
    
    public void PlayDownMusic1(){
        StatusContant.UPDATEFLAG=2;
        BACK.gameObject.SetActive(true);
    }
    public void PlayDownMusic2(){
        MusicManager.Instance.PlayDownMusic2(this.musicKey);
    }
    public bool KillMusic(){
        return true;
    }
    public bool DownMusic(){
        
        return true;    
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