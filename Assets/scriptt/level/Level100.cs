using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using System;
using TMPro;
using DG.Tweening;


public class Level100:MonoBehaviour,LevelInterface{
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
    private string[] actionKeys = new string[]
    {
        "Info_MoveLeft",
        "Info_MoveRight",
        "Info_MoveForward",
        "Info_MoveBackward",
        "Info_RotateLeft",
        "Info_RotateRight",
        "Info_LookDown",
        "Info_LookUp",
        "Info_FastDrop",
        "Info_ShapeSwitch"
    };
    private int[] elvels = new int[] { 11, 12,21};
    private int musicKey = 11;
    public TextMeshProUGUI redmeText;
    public TextMeshProUGUI codeText;
    public PlayerController playerController;
    private int groundIndex=2;
    private int codeIndex =0;
    public TextMeshProUGUI hide;
    public static GroundInterface ground;
    private List<GameObject> cunes = new List<GameObject>();
    public Level100()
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
    void Update(){
            
    }
    void OnEnable(){
        // hide.SetActive(false);
    }
    public void Nextup(){
        codeIndex++;
        redmeText.text = LocalizationManager.GetText(actionKeys[codeIndex]).ToString();
        codeText.text = keyNames[codeIndex];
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
        StatusContant.UPDATEFLAG=1;
        StatusContant.FLAG=1;
        playerController.go();
        redmeText.text = LocalizationManager.GetText(actionKeys[codeIndex]).ToString();
        codeText.text = keyNames[codeIndex];
    }
    public void startGame(){
        hideAllGround(groundIndex);
        // playerController.down1_speed = 0.005f;
        playerController.downType=1;
        playerController.reset();
        ready();
        // MusicManager.Instance.nextPlay(this.musicKey);
        Debug.Log("Child: 333333333333");
    }
    
    public void PlayDownMusic1(){
        MusicManager.Instance.PlayDownMusic1();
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