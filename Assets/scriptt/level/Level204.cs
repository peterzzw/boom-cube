using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using System;
using TMPro;
using DG.Tweening;
public class Level204:MonoBehaviour,LevelInterface{
    private int[] elvels = new int[] { 11, 12,21};
    private int elvelIndex=1;
    private int musicKey = 11;
    public PlayerController playerController;
    private int groundIndex=2;
    public GameObject remarke;
    public GameObject remarke2;
    public static GroundInterface ground;
    private int stupIndex=0;
    //public TextMeshProUGUI timerText;
    private int removeNum = 0;
    Color[] cubeColors;
    private List<GameObject> cunes = new List<GameObject>();
    public Level204()
    {
       
    }
    void Awake() {
        this.musicKey = elvels[elvelIndex];
    //    GameObject musicManagerObj = GameObject.FindWithTag("musicManager");
    //     if (musicManagerObj != null)
    //     {
    //         this.musicManager = musicManagerObj.GetComponent<MusicManager>();
    //     }
    //     else
    //     {
    //         Debug.LogError("找不到名为 'Player' 的物体！");
    //     }
        ground = CreateGround(groundIndex);
        ground.showGround();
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
    void ready(){
        InputStatus.SetAll(true);
        cubeColors = GameUtils.GenerateLayerColors(StatusContant.cubeColor, 10);
        int xishu =  3; 
        TimerManager.Instance.timeLimit = 200;
        int height = 1;
        List<Vector3> randomPoints =GameUtils.GetRandomPoints(playerController.blocks,xishu,height); 
        List<GameObject> cutList = MoreCube.Instance.getCutCubes();
        Sequence sequence = DOTween.Sequence();
        int index = 0;
        MainManager.FlyMusic();
        //timerText.text = LocalizationManager.GetText("Info_ClearsNumLeft",randomPoints.Count).ToString();
        foreach (var point in randomPoints)
        {   
            Vector3 zposition = cutList[0].transform.position;
            int randomValue = 2;
            if(randomValue==1){
                GameObject clone = CubeManager.Instance.GetCube(zposition, Quaternion.identity);
                // clone.transform.position = zposition;
                playerController.blocks.Add(clone);
                GameUtils.ShowBlockVisual(clone.transform);
                Color color = GameUtils.GetBlockVisualColor(clone.transform);
                // renderer.material.color = new Color(200/255f, 60/255f, 60/255f);
                // renderer.material.DOColor(color, .5f).OnStart(() => Debug.Log("1111111"));
                clone.transform.localScale = Vector3.zero;
                cunes.Add(clone);
                // 动画：在 0.5 秒内缩放到正常大小（1,1,1）
                //  Vector3 targetPosition = clone.transform.position;

                // Vector3 startPos = new Vector3(targetPosition.x, 10f, targetPosition.z);
                // 从 (0,0,0) 开始
                // clone.transform.position = startPos;
                sequence.Append(
                    clone.transform.DOScale(Vector3.one, .3f).SetEase(Ease.OutBack).OnStart(() => {
                        cutList[0].transform.localScale = Vector3.zero;
                        Debug.Log("缩放动画开始！");
                        // 可以在这里播放声音、加高亮、特效等
                    })
                )
                .Join(
                    clone.transform.DOMove(point, 0.3f).SetEase(Ease.Linear)
                );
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
                GetComponent<Renderer>().material.color = StatusContant.cubeColor;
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
    public void Nextup()
    {
        
        if(stupIndex==0){
            remarke.SetActive(false);
        }else{
            remarke2.SetActive(false);
            ready();
        }
        stupIndex++;
        
        
        
       
    }
    public void startGame(){
        stupIndex=0;
        hideAllGround(1);
        playerController.down1_speed = 0.02f;
        playerController.downType=2;
        playerController.reset();
        remarke.SetActive(true);
        remarke2.SetActive(true);
        // ready();
        // MusicManager.Instance.nextPlay(this.musicKey);
        Debug.Log("Child: 333333333333");
    }
    public void PlayDownMusic1(){
        GameUtils.chengeColor(playerController.blocks,cubeColors);
        MusicManager.Instance.PlayDownMusic1();
    }
    public void PlayDownMusic2(){
        MusicManager.Instance.PlayDownMusic2(this.musicKey);
    }
   
    public void KillflyMusic(){
        MusicManager.Instance.KillflyMusic(this.musicKey);
    }
    
    public bool KillMusic(){
        return true;
    }
    public bool DownMusic(){
        return true;    
    }
    public void MusicDong(){
        ground.MusicDong();
    }
    
    public bool checkOver(){
        // foreach(GameObject c in cunes){
        //     if(c.activeSelf){
        //         return false;
        //     }
        // }
        GameUtils.chengeColor(playerController.blocks,cubeColors);
        return false;
    }
    public void Victory(){
        LevelManager.Instance.Victory();
    }
    public void Defeat(){
        LevelManager.Instance.Defeat();
    }
    // public void Victory(){
    //     StatusContant.UPDATEFLAG=2;
    //     StatusContant.FLAG=2;
    //     TimerManager.Instance.StopTimer();
    //     UIManager.Instance.ShowOnly("victory");
    //     Debug.Log("时间结束，游戏失败！");
    // }
    // public void Defeat(){
    //     StatusContant.UPDATEFLAG=2;
    //     StatusContant.FLAG=2;
    //     UIManager.Instance.ShowOnly("defeat");
    //     Debug.Log("时间结束，游戏失败！");
    // }
    private void PlayBoomLater()
    {
        Victory();
    }
    public void PlayBoom(List<GameObject> list){
        
        List<GameObject> lists =new List<GameObject>();
        foreach(GameObject c in list){
            if(cunes.Contains(c)){
                lists.Add(c);
            }
        }
        foreach(GameObject cube in lists){
            cunes.Remove(cube);
            //timerText.text = LocalizationManager.GetText("Info_ClearsNumLeft",cunes.Count).ToString();
            TextAnimator.Instance.PlayRedFade((cunes.Count).ToString());
            if(cunes.Count==0){
                // timerText.text = LocalizationManager.GetText("Info_ClearsLeft",0).ToString();
                StartCoroutine(GameUtils.SlowMotion(0.3f, .5f)); 
                Invoke(nameof(PlayBoomLater),1f);
            }   
        }
        //  if(cunes.Contains(c)){
        //         removeNum++;
        
        //     }
        
    }
}