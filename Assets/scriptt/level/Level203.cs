using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using System;
using TMPro;
using DG.Tweening;
using System.Threading.Tasks;
public class Level203:MonoBehaviour,LevelInterface{
    private int[] elvels = new int[] { 11, 12,21};
    private int elvelIndex=0;
    private int musicKey = 11;
   
    public PlayerController playerController;
    private int groundIndex=1;
    private Color nextColor = new Color(0, 1, 0);
    public GameObject UIprogess;
    public static GroundInterface ground;
    Color[] cubeColors;
    private List<GameObject> cunes = new List<GameObject>();
    public RectTransform barRect;

    public float targetY = 20f;
    public Level203()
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
        // int xishu = StatusContant.levelIndex%10+1;
        // finishNum = 10;
        // finishTotal = 10;
        int createNums = 10;
        //timerText.text = LocalizationManager.GetText("Info_ClearsLeft",finishNum).ToString();
        int height = 1;
        List<Vector3> randomPoints =GameUtils.GetRandomPoints(playerController.blocks,createNums,height); 
        // List<GameObject> cutList = MoreCube.Instance.getCutCubes();
        Sequence sequence = DOTween.Sequence();
        int index = 0;
        if(randomPoints.Count>=10){
            MainManager.FlyMusic();
        }
        foreach (var point in randomPoints)
        {   
            Vector3 zposition = new Vector3(0,0,0);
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

                GetComponent<Renderer>().material.color = StatusContant.cubeColor;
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
                            // cutList[0].transform.localScale = Vector3.zero;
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
                            // cutList[0].transform.localScale = Vector3.zero;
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
                        // cutList[0].transform.localScale = Vector3.zero;
                    })
                )
                .Join(
                    clone.transform.DOMove(point, 0.3f).SetEase(Ease.Linear)
                );
            }
        }
        
        sequence.OnComplete(() =>
        {
            // UIprogessHideOr();
            StatusContant.isAutogenerate = 0;
            StatusContant.UPDATEFLAG=1;
            StatusContant.FLAG=1;
            playerController.go();
        });
    }
    public void startGame(){
        hideAllGround(1);
        StatusContant.down1_speed=0.1f;
        StatusContant.down1_speedTemp = .1f;
        // playerController.down1_speed = StatusContant.down1_speed;
        playerController.downType=1;
        playerController.reset();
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
       
        // if (FourStemMusicController.Instance.musicLevel>2)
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
    public void Victory(){
    }
    public void Defeat(){
    }
    // private void PlayBoomLater()
    // {       
    //     //TextAnimator.Instance.PlayRedFade(0.ToString());
    //     //timerText.text = LocalizationManager.GetText("Info_ClearsLeft",0).ToString();
    //     Victory();
        
    // }
    public void ShowBarFromBottom()
    {
        barRect.DOKill();

        float height = barRect.rect.height;
        barRect.anchoredPosition = new Vector2(0, -height - 150f);

        Sequence seq = DOTween.Sequence();

        seq.Append(
            barRect.DOAnchorPosY(40f, 0.35f)
                .SetEase(Ease.OutQuad)
        );

        seq.Append(
            barRect.DOAnchorPosY(20f, 0.15f)
                .SetEase(Ease.OutBack)
        );
    }
    public void PlayBoom(List<GameObject> list){
        if (StatusContant.isToFuck==1)
        {
            StatusContant.isToFuck=2;
        }
        ParticleBreath.Instance.AddParticles(10);
        // FourStemMusicController.Instance.EnterIntense();
        // LoopCountdown.Instance.ResetCountdown();
        // StartCoroutine(RecoverMusic());
        if(StatusContant.UPDATEFLAG==2){
            return;
        }
        
    }
}