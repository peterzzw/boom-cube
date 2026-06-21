using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using System;
using TMPro;
using DG.Tweening;

public class Level7:MonoBehaviour,LevelInterface{
    private int[] elvels = new int[] { 11, 12,21};
    private int elvelIndex=0;
    private int musicKey = 11;
    private int finishNum = 5;
    private int finishNumEd = 0;
    private int killHeight = 2;
    public BlockExplosion explosionController;
    public TextMeshProUGUI timerText;
    public PlayerController playerController;
    private int groundIndex=4;
    public GameObject dangban1;
    public GameObject dangban2;
    private int xzType = 1;
    private float xzValue = 2;
    private float yValue = 1;
    public static GroundInterface ground;
    private List<GameObject> cunes = new List<GameObject>();
    private Color color1 = new Color(1f, 1f, 1f);
    private Color color2 = new Color(200/255f, 60/255f, 60/255f);
    public Level7()
    {
       
    }
    void Awake() {
        this.musicKey = elvels[elvelIndex];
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
    void Setxz(){
        xzType = UnityEngine.Random.Range(1, 3);
        yValue = UnityEngine.Random.Range(0, 1);
        if(xzType==1){//z固定
            xzValue = UnityEngine.Random.Range(-4, 6);
            dangban1.SetActive(false);
            dangban2.SetActive(true);
            Vector3 pos = dangban2.transform.localPosition;
            pos.z = xzValue;
            pos.y = yValue;
            dangban2.transform.localPosition = pos;
        }else{
            xzValue = UnityEngine.Random.Range(-4, 6);
            dangban1.SetActive(true);
            dangban2.SetActive(false);
            Vector3 pos = dangban1.transform.localPosition;
            pos.x = xzValue;
            pos.y = yValue;
            dangban1.transform.localPosition = pos;
        }
    }
    void ready(){
        Setxz();
        TimerManager.Instance.timeLimit = StatusContant.levelDatas[1];
        finishNum = StatusContant.levelDatas[2];
        timerText.text = LocalizationManager.GetText("Info_ClearsNumLeft",finishNum).ToString();
        // finishNum = 30;
        List<Vector3> randomPoints =GameUtils.GetRandomPoints(playerController.blocks,2,1);   // 获取等级3的坐标;
        List<GameObject> cutList = MoreCube.Instance.getCutCubes();
        Sequence sequence = DOTween.Sequence();
        int index = 0;
        if(randomPoints.Count>=10){
            MainManager.FlyMusic();
        }
        foreach (var point in randomPoints)
        {   
            Vector3 zposition = cutList[0].transform.position;
            int randomValue = 1;
            if(randomValue==1){
                GameObject clone = CubeManager.Instance.GetCube(zposition, Quaternion.identity);
                // clone.transform.position = zposition;
                playerController.blocks.Add(clone);
                GameUtils.ShowBlockVisual(clone.transform);
                Color color = GameUtils.GetBlockVisualColor(clone.transform);
                // renderer.material.color = new Color(200/255f, 60/255f, 60/255f);
                // renderer.material.DOColor(color, .5f).OnStart(() => Debug.Log("1111111"));
                GameUtils.SetBlockVisualMaterial(clone.transform, playerController.staticMaterial);
                clone.transform.localScale = Vector3.zero;
                cunes.Add(clone);
                // 动画：在 0.5 秒内缩放到正常大小（1,1,1）
                //  Vector3 targetPosition = clone.transform.position;
                // Vector3 startPos = new Vector3(targetPosition.x, 10f, targetPosition.z);
                // 从 (0,0,0) 开始
                // clone.transform.position = startPos;
                if(randomPoints.Count<10){
                    sequence.Append(
                        clone.transform.DOScale(Vector3.one, .3f).SetEase(Ease.OutBack).OnStart(() => {
                            cutList[0].transform.localScale = Vector3.zero;
                            Debug.Log("缩放动画开始！");
                            MainManager.FlyMusic();
                            // 可以在这里播放声音、加高亮、特效等
                        })
                    )
                    .Join(
                        clone.transform.DOMove(point, 0.3f).SetEase(Ease.Linear)
                    ).OnStart(()=>{
                        
                    });
                }else{
                    sequence.Join(
                        clone.transform.DOScale(Vector3.one, .3f).SetEase(Ease.OutBack).OnStart(() => {
                            cutList[0].transform.localScale = Vector3.zero;
                            Debug.Log("缩放动画开始！");
                            // 可以在这里播放声音、加高亮、特效等
                        })
                    )
                    .Join(
                        clone.transform.DOMove(point, 0.3f).SetEase(Ease.Linear)
                    );
                }
                
                // clone.transform.DOScale(Vector3.one, 1f).SetEase(Ease.OutBack);
               

                // 动画移动到目标位置
                
            
            }else{
                
            }
        }
        
        sequence.OnComplete(() =>
        {
            TimerManager.Instance.StartTimer();
            StatusContant.UPDATEFLAG=1;
            StatusContant.FLAG=1;
            playerController.go();
        });
    }
    public void startGame(){
        hideAllGround(groundIndex);
        playerController.down1_speed = 0.05f;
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
        if(StatusContant.UPDATEFLAG!=2){
            LevelManager.Instance.Victory();
        }
        
    }
    public void Defeat(){
        LevelManager.Instance.Defeat();
    }
    private void PlayBoomLater()
    {
        timerText.text = LocalizationManager.GetText("Info_ClearsLeft",0).ToString();
        Victory();
        
    }
    public void PlayBoom(List<GameObject> list){
        float x1 = list[0].transform.position.x;
        float x2 = list[1].transform.position.x;
        float z1 = list[0].transform.position.z;
        float z2 = list[1].transform.position.z;
        float y = list[0].transform.position.y; 
        if(Mathf.Approximately(y,yValue)){
            if (Mathf.Approximately(x1, x2))
            {
                if(xzValue==x1){
                    dangban1.SetActive(false);
                    dangban2.SetActive(false);
                    if(finishNum==1){
                        timerText.text = LocalizationManager.GetText("Info_ClearsLeft",0).ToString();
                        TextAnimator.Instance.PlayRedFade(0.ToString());
                        StartCoroutine(GameUtils.SlowMotion(0.3f, .5f)); 
                        Invoke(nameof(PlayBoomLater),1f);
                        return;
                    }
                    finishNum--;
                    timerText.text = LocalizationManager.GetText("Info_ClearsLeft",finishNum).ToString();
                    TextAnimator.Instance.PlayRedFade(finishNum.ToString());
                    Setxz();
                }
                Debug.Log("两个方块在 X 轴对齐了");
            }
            else if (Mathf.Approximately(z1, z2))
            {
                if(xzValue==z1){
                    dangban1.SetActive(false);
                    dangban2.SetActive(false);
                    if(finishNum==1){
                        timerText.text = LocalizationManager.GetText("Info_ClearsLeft",0).ToString();
                        TextAnimator.Instance.PlayRedFade(0.ToString());
                        StartCoroutine(GameUtils.SlowMotion(0.3f, .5f)); 
                        Invoke(nameof(PlayBoomLater),1f);
                        return;
                    }
                    finishNum--;
                    timerText.text = LocalizationManager.GetText("Info_ClearsLeft",finishNum).ToString();
                    TextAnimator.Instance.PlayRedFade(finishNum.ToString());
                    Setxz();
                }
            }
            else
            {
                Debug.Log("两个方块既不在 X 对齐，也不在 Z 对齐");
            }
        }  
    }
}