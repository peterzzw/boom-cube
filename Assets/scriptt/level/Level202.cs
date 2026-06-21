using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using System;
using TMPro;
using DG.Tweening;
using UnityEngine.UI;
using System.Linq;

public class Level202:MonoBehaviour,LevelInterface{
    public Material newMaterial; // 新材质
    public CoordinateData allData;
    public Material lastMaterial; // 新材质
    public BlockExplosion explosionController;
    private Image targetImage;
    public Image nextObj1;
    public Image startIma;
    private int flagIndex = 0;
    
    Color[] cubeColors;
    private int finshNumEd = 0;

    public UIFlyToTarget uIFlyToTarget;
    public List<GameObject> gs;
    private int groupIndex = 0;
    private int finishNum = 0;
    private int finishTotal = 3;
    private int indexStup = 0;
    public GameObject UIprogess;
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
    private int groundIndex=6;
    private int codeIndex =0;
    // public TextMeshProUGUI hide;
    public List<TextBlinkTMP> allBlinkers;
    public static GroundInterface ground;
    private List<GameObject> cunes = new List<GameObject>();
    public Level202()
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
    // public void Nextup(){
    //     if(TimerManager.Instance!=null){
    //         TimerManager.Instance.ResumeGame();
    //     }
    //     StatusContant.UPDATEFLAG=1;
    //     MusicManager.Instance.musicMain.ResumeGame();
    //     nextObj.gameObject.SetActive(false);
    // }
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
        
        
    }
    void ready()
    {
        flagIndex = 0;
        TimerManager.Instance.timeLimit = 200;
        cubeColors = GameUtils.GenerateLayerColors(StatusContant.cubeColor, 10);
        allData = CoordinateManager.LoadData();
        if (false)
        {
            StatusContant.UPDATEFLAG = 1;
            StatusContant.FLAG = 1;
            StatusContant.isAutogenerate = 0;
            playerController.go();
            TimerManager.Instance.StartTimer();
            return;
        }
        Sequence sequence = DOTween.Sequence();
        
        foreach (var point in allData.coordinates)
        {
            Vector3 zposition = point;
            GameObject clone = CubeManager.Instance.GetCube(new Vector3(0, -5, 0), Quaternion.identity);
            // clone.transform.position = zposition;
            playerController.blocks.Add(clone);
            // Transform cubeTransform = clone.transform.Find("Cube");  
            // Renderer renderer = cubeTransform.GetComponent<Renderer>();
            // Color color =renderer.material.color;
            // // renderer.material.color = new Color(200/255f, 60/255f, 60/255f);
            // // renderer.material.DOColor(color, .5f).OnStart(() => Debug.Log("1111111"));
            // renderer.material = playerController.staticMaterial;

            // renderer.material.color = StatusContant.cubeColor;
            clone.transform.localScale = Vector3.zero;
            // 动画：在 0.5 秒内缩放到正常大小（1,1,1）
            //  Vector3 targetPosition = clone.transform.position;
            // Vector3 startPos = new Vector3(targetPosition.x, 10f, targetPosition.z);
            // 从 (0,0,0) 开始
            // clone.transform.position = startPos;
            // if(randomPoints.Count<10){
            //     sequence.Append(
            //         clone.transform.DOScale(Vector3.one, .3f).SetEase(Ease.OutBack).OnStart(() => {
            //             cutList[0].transform.localScale = Vector3.zero;
            //             Debug.Log("缩放动画开始！");
            //             MainManager.FlyMusic();
            //             // 可以在这里播放声音、加高亮、特效等
            //         })
            //     )
            //     .Join(
            //         clone.transform.DOMove(point, 0.3f).SetEase(Ease.Linear)
            //     ).OnStart(()=>{

            //     });
            // }else{
            sequence.Join(
                clone.transform.DOScale(Vector3.one, .3f).SetEase(Ease.OutBack).OnStart(() =>
                {
                    Debug.Log("缩放动画开始！");
                    // 可以在这里播放声音、加高亮、特效等
                })
            )
            .Join(
                clone.transform.DOMove(point, 0.3f).SetEase(Ease.Linear)
            );
        }
        sequence.OnComplete(() =>
        {
            UIprogess.SetActive(true);
            UIprogessHideOr();
            targetImage = GameObject.FindWithTag("scoreTarget").GetComponent<Image>();
            StatusContant.UPDATEFLAG = 1;
            StatusContant.FLAG = 1;
            StatusContant.isAutogenerate = 0;
            playerController.go();
            TimerManager.Instance.StartTimer();
        });
        // Nextup();
    }
    public static void SetAllKeysTrue()
    {
        foreach (var key in InputStatus.keyMap.Keys.ToList())
        {
            InputStatus.keyMap[key] = true;
        }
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
        startIma.gameObject.SetActive(true);
        nextObj1.gameObject.SetActive(true);
        hideAllGround(groundIndex);
        playerController.down1_speed = .01f;
        playerController.downType=1;
        playerController.reset();
        SetAllKeysTrue();
        ProgressUI.Instance.SetProgress(0, finishNum, finishTotal);
        indexStup = 0;
        DOVirtual.DelayedCall(1f, () =>
        {
            startIma.gameObject.SetActive(false);
        });
        // data = saver.LoadAllCoordinateGroupsFromFile();
        
        // MusicManager.Instance.nextPlay(this.musicKey);
        Debug.Log("Child: 333333333333");
    }
    public void Nextup()
    {
        
        if (indexStup==0)
        {
            nextObj1.gameObject.SetActive(false);
            ready();
        }
        indexStup++;
    }
    public void PlayDownMusic1(){

        // foreach (GameObject clone in playerController.clones)
        // {
        //     Vector3 currentPosition = clone.transform.position;
        //     CoordinateManager.AddCoordinate(new Vector3(currentPosition.x, currentPosition.y, currentPosition.z));
        // }  
        GameUtils.chengeColor(playerController.blocks,cubeColors);
        MusicManager.Instance.PlayDownMusic1();
    }
    public void PlayDownMusic2(){
        MusicManager.Instance.PlayDownMusic2(this.musicKey);
    }
    public bool KillMusic(){
        return true;
    }
    public bool DownMusic()
    {
        // Victory();
        return true;
    }
    
    
    public void KillflyMusic(){
        MusicManager.Instance.KillflyMusic(this.musicKey);
    }
    
    public void MusicDong(){
        ground.MusicDong();
    }
   
    public bool checkOver(){
        
        GameUtils.chengeColor(playerController.blocks,cubeColors);
        return false;
        
    }
    public void Victory(){
        LevelManager.Instance.Victory();
    }
    public void Defeat(){
        LevelManager.Instance.Defeat();
    }
    public void PlayBoom(List<GameObject> list){

        if (StatusContant.UPDATEFLAG == 2)
        {
            return;
        }
        
        finishNum+=list.Count/10;
        foreach(GameObject c in list){
            Vector3 ve = c.transform.position;
            
            DOVirtual.DelayedCall(0.1f, () =>
            {

                // uIFlyToTarget.FlyFromWorldToUI(targetImage, ve, 1f);
                // DOVirtual.DelayedCall(1f, () =>
                // {
                    
                    float length  = finishNum/finishTotal;
                    if(length>=1){
                        length=1;
                        ProgressUI.Instance.SetProgress(length,finishNum,finishTotal);
                        Victory();
                        return;
                    }else{
                        ProgressUI.Instance.SetProgress(length,finishNum,finishTotal);
                    }
                    
                // });   
            });           
            
        }
        // if(finishNum==1){
        //     StatusContant.UPDATEFLAG=2;
        //     //timerText.text = LocalizationManager.GetText("Info_ClearsLeft",0).ToString();
        //     //TextAnimator.Instance.PlayRedFade(0.ToString());
        //     StartCoroutine(GameUtils.SlowMotion(0.3f, .5f)); 
        //     Invoke(nameof(PlayBoomLater),1f);
        //     return;
        // }
        
        //timerText.text = LocalizationManager.'finishTotal'GetText("Info_ClearsLeft",finishNum).ToString();
        //TextAnimator.Instance.PlayRedFade(finishNum.ToString());
        
    }
}