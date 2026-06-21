using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using System;
using TMPro;
using DG.Tweening;

public class Level8:MonoBehaviour,LevelInterface{
    private int[] elvels = new int[] { 11, 12,21};
    private int elvelIndex=0;
    private int musicKey = 11;
    private int finishNum = 5;
    private int finishNumEd = 0;
    private int killHeight = 2;
    public BlockExplosion explosionController;
    public TextMeshProUGUI timerText;
    public PlayerController playerController;
    private int groundIndex=1;
    private int maxHeight=1;
    public static GroundInterface ground;
    private List<GameObject> cunes = new List<GameObject>();
    private int removeNum = 0;
    private Color color1 = new Color(1f, 1f, 1f);
    private Color color2 = new Color(200/255f, 60/255f, 60/255f);
    public Level8()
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
    
    void ready(){
        cunes.Clear();
        StatusContant.cubeColor = new Color(1f, 1f,1f);
        TimerManager.Instance.timeLimit = StatusContant.levelDatas[1];
        finishNum = StatusContant.levelDatas[2];
        maxHeight = StatusContant.levelDatas[3];
        timerText.text = LocalizationManager.GetText("Info_ClearsNumLeft",finishNum).ToString();
        // finishNum = 30;
        List<Vector3> randomPoints = GameUtils.GetRandomPoints(playerController.blocks,finishNum,1); 
        //  CubePositionGenerator.GenerateCubePositions(10);  // 获取等级3的坐标;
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
            removeNum=cunes.Count;
            timerText.text = LocalizationManager.GetText("Info_ClearsNumLeft",removeNum).ToString();
            // chengeCunesPosition();
        });
    }
    private void chengeCunesPosition(){
        Sequence seq = DOTween.Sequence();
        foreach(GameObject cube in cunes){
            if (cube != null)
            {
                GameUtils.ShowBlockVisual(cube.transform);
                foreach (Renderer renderer in GameUtils.GetBlockVisualRenderers(cube.transform))
                {
                    renderer.material.color = Color.red;
                    seq.Join(renderer.material.DOColor(Color.green, 20f));
                }
            }
        }
        seq.OnComplete(()=>{
            chengeMain();
        });
    }
    private void chengeMain(){
        Sequence seq = DOTween.Sequence();
        int length = cunes.Count;
        List<Vector3> list = GameUtils.GetRandomPoints(playerController.blocks,length,maxHeight);
        int index = 0;
        foreach(GameObject cube in cunes){
            Vector3 targetPos = list[index];
            if (cube != null)
            {
                seq.Join(cube.transform.DOMove(targetPos, 1f));
            }
            index++;
        }
        seq.OnComplete(()=>{
            // chengeCunesPosition();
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
        timerText.text = LocalizationManager.GetText("Info_ClearsNumLeft",0).ToString();
        Victory();
        
    }
    public void PlayBoom(List<GameObject> list){
        foreach(GameObject c in list){
            if(cunes.Contains(c)){
                
                timerText.text = LocalizationManager.GetText("Info_ClearsNumLeft",removeNum).ToString();
                TextAnimator.Instance.PlayRedFade(removeNum.ToString());
                if(1==cunes.Count){
                    // timerText.text = LocalizationManager.GetText("Info_ClearsLeft",0).ToString();
                    StartCoroutine(GameUtils.SlowMotion(0.3f, .5f)); 
                    Invoke(nameof(PlayBoomLater),1f);
                }   
                cunes.Remove(c);
                removeNum=cunes.Count;
                chengeMain();
            }
        }
        
    }
}