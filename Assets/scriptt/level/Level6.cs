using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using System;
using TMPro;
using DG.Tweening;

public class Level6:MonoBehaviour,LevelInterface{
    private int[] elvels = new int[] { 11, 12,21};
    private int elvelIndex=0;
    private int musicKey = 11;
    private int finishNum = 5;
    private int finishNumEd = 0;
    private int killHeight = 2;
    public BlockExplosion explosionController;
    public TextMeshProUGUI timerText;
    public Material m1Material;   // 类型 c 材质（继续掉）
    public PlayerController playerController;
    private int groundIndex=1;
    public static GroundInterface ground;
    private List<GameObject> cunes = new List<GameObject>();
    private Color color1 = new Color(1f, 1f, 1f);
    private Color color2 = new Color(200/255f, 60/255f, 60/255f);
    public Level6()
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
        int xishu =  StatusContant.levelDatas[0]; 
        TimerManager.Instance.timeLimit = StatusContant.levelDatas[1];
        finishNum = StatusContant.levelDatas[2];
        int createNums = StatusContant.levelDatas[3];
        killHeight = StatusContant.levelDatas[4]-1;


        timerText.text = LocalizationManager.GetText("Info_ClearsLeft",finishNum).ToString();
        List<Vector3> randomPoints = CubePositionGenerator.GenerateCubePositions(createNums);  // 获取等级3的坐标;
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

                GetComponent<Renderer>().material.color = new Color(1f, 1f, 1f);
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
                int skillType = 100;//UnityEngine.Random.Range(0, 1);
                GameObject clone = CubeEvelManager.Instance.GetCube(zposition, Quaternion.identity);
                // clone.transform.position = zposition;
                Cube attr = clone.GetComponent<Cube>();
                attr.type=2;
                attr.skillType=skillType;
                PlayerController.AllBlocks.Add(clone);
                playerController.blocks.Add(clone);
                Debug.Log(point);

                GameUtils.ShowBlockVisual(clone.transform);
                if(skillType==100){
                    GameUtils.SetBlockVisualMaterial(clone.transform, playerController.m1Material);
                }
                // Color color =renderer.material.color;
                // renderer.material.color = new Color(0,0,0);
                // renderer.material.DOColor(color, .5f).OnStart(() => Debug.Log("1111111"));
                clone.transform.localScale = Vector3.zero;
                cunes.Add(clone);
                // 动画：在 0.5 秒内缩放到正常大小（1,1,1）
                // clone.transform.DOScale(Vector3.one, 1f).SetEase(Ease.OutBack);
                // Vector3 targetPosition = clone.transform.position;

                // 从 (0,0,0) 开始
                // Vector3 startPos = new Vector3(targetPosition.x, 10f, targetPosition.z);
                // 从 (0,0,0) 开始
                // clone.transform.position = startPos;

                // 动画移动到目标位置
                sequence.Join(
                    clone.transform.DOScale(Vector3.one, .5f).SetEase(Ease.OutBack).OnStart(() => {
                        cutList[0].transform.localScale = Vector3.zero;
                    })
                )
                .Join(
                    clone.transform.DOMove(point, 0.3f).SetEase(Ease.Linear)
                );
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
    public void chengeColor(){
        foreach (GameObject block in playerController.blocks)
        {
            Vector3 currentPosition = block.transform.position;
            var y = (int)Math.Round(currentPosition.y);
            
            if(y==killHeight){
                GameUtils.SetBlockVisualColor(block.transform, color2);
            }else{
                GameUtils.SetBlockVisualColor(block.transform, color1);
            }
        }    
    }
    public void PlayDownMusic1(){
        chengeColor();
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
        chengeColor();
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
        // Vector3 currentPosition = list[0].transform.position;
        // var y = (int)Math.Round(currentPosition.y);
        int length = 0;
        foreach(GameObject cube in list){
            Vector3 currentPosition = cube.transform.position;
            var y = (int)Math.Round(currentPosition.y);
            if(y==killHeight){
                length++;
            }
        }
        for(int index=0;index<length/10;index++){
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
        }
        // if(y==killHeight){
            
        // }
        
    }
}