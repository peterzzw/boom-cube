using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using System;
using TMPro;
using DG.Tweening;

public class Level5:MonoBehaviour,LevelInterface{
    private int[] elvels = new int[] { 11, 12,21};
    private int elvelIndex=0;
    private int musicKey = 11;
    private int finishNum = 2;
    private int finishNumEd = 0;
    public BlockExplosion explosionController;
    public TextMeshProUGUI timerText;
    public Material m1Material;   // 类型 c 材质（继续掉）
    public PlayerController playerController;
    private int groundIndex=1;
    public static GroundInterface ground;
    Color[] cubeColors;
    private List<GameObject> cunes = new List<GameObject>();
    public Level5()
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
        // StatusContant.levelDatas
        cunes.Clear();
        cubeColors = GameUtils.GenerateLayerColors(StatusContant.cubeColor, 10);
        int xishu = StatusContant.levelDatas[0];
        TimerManager.Instance.timeLimit = StatusContant.levelDatas[1];
        
        finishNumEd =StatusContant.levelDatas[2];
        int height = StatusContant.levelDatas[3];
        int cubeNum= StatusContant.levelDatas[4];
        List<Vector3> randomPoints =GameUtils.GetRandomPoints(playerController.blocks,finishNumEd,height); 
        List<Vector3> cubesPoints =GameUtils.GetRandomPoints(playerController.blocks,cubeNum,height);
        // CubePositionGenerator.GenerateCubePositions();  // 获取等级3的坐标;
        List<GameObject> cutList = MoreCube.Instance.getCutCubes();
        Sequence sequence = DOTween.Sequence();
        int index = 0;
        // finishNumEd = randomPoints.Count;
        timerText.text = LocalizationManager.GetText("Info_ClearsNumLeft",finishNumEd).ToString();
        if(randomPoints.Count>=10){
            MainManager.FlyMusic();
        }
        foreach (var cubePoint in cubesPoints)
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

                // renderer.material.color = new Color(1f, 1f, 1f);
                clone.transform.localScale = Vector3.zero;
                // 动画：在 0.5 秒内缩放到正常大小（1,1,1）
                //  Vector3 targetPosition = clone.transform.position;
                // Vector3 startPos = new Vector3(targetPosition.x, 10f, targetPosition.z);
                // 从 (0,0,0) 开始
                // clone.transform.position = startPos;
                if(cubesPoints.Count<10){
                    sequence.Append(
                        clone.transform.DOScale(Vector3.one, .3f).SetEase(Ease.OutBack).OnStart(() => {
                            cutList[0].transform.localScale = Vector3.zero;
                            Debug.Log("缩放动画开始！");
                            MainManager.FlyMusic();
                            // 可以在这里播放声音、加高亮、特效等
                        })
                    )
                    .Join(
                        clone.transform.DOMove(cubePoint, 0.3f).SetEase(Ease.Linear)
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
                        clone.transform.DOMove(cubePoint, 0.3f).SetEase(Ease.Linear)
                    );
                }
                
                // clone.transform.DOScale(Vector3.one, 1f).SetEase(Ease.OutBack);
               

                // 动画移动到目标位置
                
            
            } 
        }
        foreach (var point in randomPoints)
        {   
            Vector3 zposition = cutList[0].transform.position;
            int randomValue = 1;
            if(randomValue==1){
                GameObject clone = CubeEvelManager.Instance.GetCube(zposition, Quaternion.identity);;
                // clone.transform.position = zposition;
                
                GameUtils.ShowBlockVisual(clone.transform);
                Color color = GameUtils.GetBlockVisualColor(clone.transform);
               GameUtils.SetBlockVisualColor(clone.transform, new Color(1f, 1f, 1f));
                // renderer.material.DOColor(color, .5f).OnStart(() => Debug.Log("1111111"));
                GameUtils.SetBlockVisualMaterial(clone.transform, m1Material);
                clone.transform.localScale = Vector3.zero;
                clone.transform.localScale *= 0.5f;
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
        playerController.down1_speed = 0.1f;
        playerController.downType=1;
        playerController.reset();
        ready();
        // MusicManager.Instance.nextPlay(this.musicKey);
        Debug.Log("Child: 333333333333");
    }
    Color GetRandomBrightColor()
    {
        Color[] colors = new Color[] 
        {
            new Color(1f, 0f, 0f),                // 红色
            new Color(0f, 130f / 255f, 1f),       // 蓝色
            new Color(1f, 1f, 0f),                // 黄色
            new Color(1f, 0f, 1f),                // 品红
            new Color(0f, 1f, 1f)                 // 青色
        };

        // 随机取一个
        int index = UnityEngine.Random.Range(0, colors.Length);
        return colors[index];
    }
   
    public void PlayDownMusic1(){
        FuckPier();
        GameUtils.chengeColor(playerController.blocks,cubeColors);
        MusicManager.Instance.PlayDownMusic1();
    }
    public void PlayDownMusic2(){
        MusicManager.Instance.PlayDownMusic2(this.musicKey);
    }
    public bool KillMusic(){
        return true;
    }
    public bool DownMusic(){
        FuckPier();
        return true;    
    }
    public void KillflyMusic(){
        MusicManager.Instance.KillflyMusic(this.musicKey);
    }
    
    public void MusicDong(){
        ground.MusicDong();
    }
    public void FuckPier(){
        if (PlayerController.Instance != null && PlayerController.Instance.IsInClearFallChain)
            return;
        if(StatusContant.FLAG==2){
            return;
        }
        List<GameObject> sameBlocks = new List<GameObject>();
        List<GameObject> sameBlocks2 = new List<GameObject>();
        foreach (var objA in playerController.blocks)
        {
            foreach (var objB in cunes)
            {
                if (Vector3.Distance(objA.transform.position, objB.transform.position) <= 0.1f)
                {   
                    
                    if(cunes.Count==1){
                        timerText.text = LocalizationManager.GetText("Info_ClearsNumLeft",0).ToString();
                        TextAnimator.Instance.PlayRedFade(0.ToString());
                        StatusContant.FLAG=2;
                        // cunes.Remove(objB);
                        MusicManager.Instance.BlockbreakingMusic();
                        CubeManager.Instance.ReturnCube(objA);
                        CubeEvelManager.Instance.ReturnCube(objB);
                        // explosionController.ExplodeAtPosition(objA.transform.position,0);
                        
                        objB.transform.DOScale(Vector3.one, 1f).SetEase(Ease.OutBack).OnComplete(() => {
                            Victory();
                            StatusContant.UPDATEFLAG=2;
                        });
                        StartCoroutine(GameUtils.SlowMotion(0.3f, 1f)); 
                        return;
                    }
                    // explosionController.ExplodeAtPosition(objA.transform.position,0);
                    // CubeManager.Instance.ReturnCube(objA);
                    objA.GetComponent<BlockController>().TriggerExplosion();
                    CubeEvelManager.Instance.ReturnCube(objB);
                    // playerController.blocks.Remove(resobj);
                    sameBlocks.Add(objA);
                    sameBlocks2.Add(objB);
                    objB.transform.DOScale(Vector3.one, .3f).SetEase(Ease.OutBack).OnStart(() => {
                       
                    });
                    
                    MusicManager.Instance.BlockbreakingMusic();
                    // 如果不想重复添加，可以判断一下 sameBlocks 里是否已经存在
                    
                }
            }
        }
        foreach (var resobj in sameBlocks)
        {
            if(playerController.blocks.Contains(resobj)){
                playerController.blocks.Remove(resobj);
            }
        }
        foreach (var resobj2 in sameBlocks2)
        {
            if(cunes.Contains(resobj2)){
                cunes.Remove(resobj2);
            }
        }
        timerText.text = LocalizationManager.GetText("Info_ClearsNumLeft",cunes.Count).ToString();
        TextAnimator.Instance.PlayRedFade(cunes.Count.ToString());
    }
    public bool checkOver(){
        
        // List<GameObject> sameBlocks = new List<GameObject>();
        // List<GameObject> sameBlocks2 = new List<GameObject>();
        // foreach (var objA in playerController.blocks)
        // {
        //     foreach (var objB in cunes)
        //     {
        //         if (Vector3.Distance(objA.transform.position, objB.transform.position) <= 0.001f)
        //         {
        //             if(cunes.Count==1){
                        
        //                 MusicManager.Instance.BlockbreakingMusic();
        //                 explosionController.ExplodeAtPosition(objA.transform.position,0);
        //                 objB.transform.DOScale(Vector3.one, 1.5f).SetEase(Ease.OutBack).OnComplete(() => {
        //                     Victory();
        //                     StatusContant.UPDATEFLAG=2;
        //                 });
        //                 StartCoroutine(GameUtils.SlowMotion(0.3f, 1f)); 
                        
                        
                        
        //                 return false;
        //             }
        //             explosionController.ExplodeAtPosition(objA.transform.position,0);
        //             CubeManager.Instance.ReturnCube(objA);
        //             CubeEvelManager.Instance.ReturnCube(objB);
        //             // playerController.blocks.Remove(resobj);
        //             sameBlocks.Add(objA);
        //             sameBlocks2.Add(objB);
        //             objB.transform.DOScale(Vector3.one, .3f).SetEase(Ease.OutBack).OnStart(() => {
                       
        //             });

        //             MusicManager.Instance.BlockbreakingMusic();
        //             // 如果不想重复添加，可以判断一下 sameBlocks 里是否已经存在
                    
        //         }
        //     }
        // }
        // foreach (var resobj in sameBlocks)
        // {
        //     if(playerController.blocks.Contains(resobj)){
        //         playerController.blocks.Remove(resobj);
        //     }
        // }
        // foreach (var resobj2 in sameBlocks2)
        // {
        //     if(cunes.Contains(resobj2)){
        //         cunes.Remove(resobj2);
        //     }
        // }
        // if(cunes.Count==0){
        //     return true;
        // }
        GameUtils.chengeColor(playerController.blocks,cubeColors);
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
    public void  PlayBoom(List<GameObject> list){
        
        // if(cunes.Count==0){
        //     return true;
        // }
    }
}