using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using System;
using TMPro;
using DG.Tweening;
using System.Threading.Tasks;
public class Level1:MonoBehaviour,LevelInterface{
    private int[] elvels = new int[] { 11, 12,21};
    private int elvelIndex=0;
    private int musicKey = 11;
   
    public PlayerController playerController;
    private int groundIndex=1;
    private Color nextColor = new Color(0, 1, 0);
    public static GroundInterface ground;
    Color[] cubeColors;
    private List<GameObject> cunes = new List<GameObject>();
    public RectTransform barRect;

    public float targetY = 20f;

    public GameObject yindao;
    public List<TextMeshProUGUI> tishiTexts;
    private GuideHighlight guideHighlight;
    private int hiobeindex = 0;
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
    }
    // void Update(){
    //     timerText.text = Mathf.CeilToInt(finishNum).ToString();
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
    void ready(){
        InputStatus.SetAll(true);
        cubeColors = GameUtils.GenerateLayerColors(StatusContant.cubeColor, 10);
        playerController.HideTsCube();
        // int xishu = StatusContant.levelIndex%10+1;
        // finishNum = 10;
        // finishTotal = 10;
        int createNums = 40;
        //timerText.text = LocalizationManager.GetText("Info_ClearsLeft",finishNum).ToString();
        int height = 5;
        // List<Vector3> randomPoints =GameUtils.GetRandomPoints(playerController.blocks,createNums,height); 
        List<BlockSpawnData> randomPoints =new List<BlockSpawnData>();
        if (StatusContant.levelIndex==1)
        {
            BlockColorType[] colors = new BlockColorType[]
            {
                BlockColorType.Blue,
                BlockColorType.Green,
                BlockColorType.Yellow,
            };
            randomPoints =  GameUtils.GenerateBlocks(
                colors,
                5,
                50,
                3,
                3
            );
            StatusContant.moveType=1;
        }
        else if (StatusContant.levelIndex==2)
        {
            BlockColorType[] colors = new BlockColorType[]
            {
                BlockColorType.Blue,
                BlockColorType.Red,
                BlockColorType.Green
            };
            randomPoints =  GameUtils.GenerateBlocks(
                colors,
                4,
                40,
                3,
                3
            );
            StatusContant.moveType=1;
        }
        else if (StatusContant.levelIndex==3)
        {
            randomPoints =  GameUtils.GenerateBlocks(
                StatusContant.colorTypes,
                3,
                40,
                2,
                4
            );
            StatusContant.moveType=2;
        }
        else if (StatusContant.levelIndex==4)
        {
            randomPoints =  GameUtils.GenerateBlocks(
                StatusContant.colorTypes,
                3,
                40,
                2,
                4
            );
            StatusContant.moveType=1;
        }
        // List<GameObject> cutList = MoreCube.Instance.getCutCubes();
        Sequence sequence = DOTween.Sequence();
        // int index = 0;
        // playerController.go();
        //     // UIprogessHideOr();
        //     StatusContant.isAutogenerate = 0;
        //     StatusContant.UPDATEFLAG=1;
        //     StatusContant.FLAG=1;
        //     StatusContant.moveType=1;
        // return;
        if(randomPoints.Count>=10){
            MainManager.FlyMusic();
        }
        foreach (var datas in randomPoints)
        {   
            var point = datas.pos;
            Vector3 zposition = new Vector3(point.x,-1f,point.z);
            int randomValue = 1;
            if(randomValue==1){
                GameObject clone = CubeManager.Instance.GetCube(zposition, Quaternion.identity);
                playerController.blocks.Add(clone);   
                    
                clone.transform.localScale = new Vector3(1f, 1f, 1f);
                BlockColorType ColorType = datas.color;
                GameUtils.InitializeBlockVisual(clone, ColorType, true);

                // GameObject clone = CubeManager.Instance.GetCube(zposition, Quaternion.identity);
                // Transform cube = clone.transform.Find("Cube");
                // Transform cube1 = clone.transform.Find("Cube1");
                // cube.gameObject.SetActive(true);
                // cube1.gameObject.SetActive(false);
                
                // // clone.transform.position = zposition;
                // playerController.blocks.Add(clone);
                // Transform cubeTransform = clone.transform.Find("Cube");  
                // Renderer renderer = cubeTransform.GetComponent<Renderer>();
                // Color color =renderer.material.color;
                // // renderer.material.color = new Color(200/255f, 60/255f, 60/255f);
                // // renderer.material.DOColor(color, .5f).OnStart(() => Debug.Log("1111111"));
                // renderer.material = playerController.staticMaterial;

                // renderer.material.color = StatusContant.cubeColor;
                // // clone.transform.localScale = Vector3.zero;
                // clone.transform.position = new Vector3(point.x, -1f, point.z);
                // cunes.Add(clone);
                // 动画：在 0.5 秒内缩放到正常大小（1,1,1）
                //  Vector3 targetPosition = clone.transform.position;
                // Vector3 startPos = new Vector3(targetPosition.x, 10f, targetPosition.z);
                // 从 (0,0,0) 开始
                // clone.transform.position = startPos;
                // if(randomPoints.Count<10){
                //     // sequence.Append(
                //     //     clone.transform.DOScale(Vector3.one, .3f).SetEase(Ease.OutBack).OnStart(() => {
                //     //         // cutList[0].transform.localScale = Vector3.zero;
                //     //         Debug.Log("缩放动画开始！");
                //     //         MainManager.FlyMusic();
                //     //         // 可以在这里播放声音、加高亮、特效等
                //     //     })
                //     // )
                //     // .Join(
                //     //     clone.transform.DOMove(point, 0.3f).SetEase(Ease.Linear)
                //     // ).OnStart(()=>{
                        
                //     // });
                // }else{
                    sequence.Join(
                        clone.transform.DOMove(point, 0.5f).SetEase(Ease.Linear)
                    );
                // }
                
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
                // clone.transform.localScale = Vector3.zero;
                cunes.Add(clone);
                // 动画：在 0.5 秒内缩放到正常大小（1,1,1）
                // clone.transform.DOScale(Vector3.one, 1f).SetEase(Ease.OutBack);
                // Vector3 targetPosition = clone.transform.position;

                // 从 (0,0,0) 开始
                // Vector3 startPos = new Vector3(targetPosition.x, 10f, targetPosition.z);
                // 从 (0,0,0) 开始
                clone.transform.position = new Vector3(point.x, -1f, point.z);
                // clone.transform.position.z = point.z;
                // clone.transform.position.x = point.x;
                // clone.transform.position.y = -1f;

                // 动画移动到目标位置
                // sequence.Join(
                //     // clone.transform.DOScale(Vector3.one, .1f).SetEase(Ease.OutBack).OnStart(() => {
                //     //     // cutList[0].transform.localScale = Vector3.zero;
                //     // })
                // )
                sequence.Join(
                    clone.transform.DOMove(point, 0.5f).SetEase(Ease.Linear)
                );
            }
        }
        
        sequence.OnComplete(() =>
        {
           playerController.go();
            // UIprogessHideOr();
            StatusContant.isAutogenerate = 0;
            StatusContant.UPDATEFLAG=1;
            StatusContant.FLAG=1;
            
            
        });
    }
    public void startGame(){
        if (StatusContant.levelIndex==1)
        {
            hiobeindex=0;
            yindao.SetActive(true);
            guideHighlight = yindao.GetComponent<GuideHighlight>();
            guideHighlight.initSatr();
        }
        else
        {
            gameGo();
        }
        
    }     
    public void showText()
    {
        if (hiobeindex==2)
        {
            yindao.SetActive(false);
            gameGo();
        }
        else
        {
            hiobeindex++;
            guideHighlight.SwitchTarget();
        }
        
    }
    void gameGo()
    {
        hideAllGround(1);
       
        // playerController.down1_speed = StatusContant.down1_speed;
        // playerController.downType=1;
        playerController.reset();
        PowerUI.Instance.GenerateTicks(); 
        PowerUI.Instance.reset();
        ready();
    }
    public void PlayDownMusic1(){
        // EnergyLightingController.Instance.LoseEnergy();
        // GameUtils.chengeColor(playerController.blocks,cubeColors);
        MusicManager.Instance.PlayDownMusic1();
    }
    public void PlayDownMusic2(){
        MusicManager.Instance.PlayDownMusic1();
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
    public static List<GameObject> GetDistances(List<GameObject> cubes)
    {
        var targetPos = new Vector3(0,0,0);
        List<GameObject> result = new List<GameObject>();

        foreach (GameObject cube in cubes)
        {
            if (cube == null) continue;
            float dist = Vector3.Distance(cube.transform.position, targetPos);
            if(dist<3){
                result.Add(cube);
            }
            
        }

        return result;
    }

    public  bool checkOver(){
       
        // if (FourStemMusicController4.Instance.musicLevel>2)
        // {
        //     GameUtils.chengeMaterial(playerController.blocks,playerController.collisionMaterial);
        //     GameUtils.chengeColor2(playerController.blocks,nextColor);
        // }
        // else
        // {
        //     GameUtils.chengeColor(playerController.blocks,cubeColors);
        // }
        
       return false;
    }
    public void Victory()
    {
        
    }
    public void Defeat()
    {
        LevelManager.Instance.Defeat();
    }
    // private void PlayBoomLater()
    // {       
    //     //TextAnimator.Instance.PlayRedFade(0.ToString());
    //     //timerText.text = LocalizationManager.GetText("Info_ClearsLeft",0).ToString();
    //     Victory();
        
    // }
    
    public void PlayBoom(List<GameObject> list){
            if (StatusContant.isToFuck==1)
            {
                StatusContant.isToFuck=2;
            }
        
        
        // FourStemMusicController.Instance.EnterIntense();
        // LoopCountdown.Instance.ResetCountdown();
        // StartCoroutine(RecoverMusic());
        if(StatusContant.UPDATEFLAG==2){
            return;
        }
        
    }
}