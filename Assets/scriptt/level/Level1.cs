using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;
using System;
using TMPro;
using DG.Tweening;
using System.Threading.Tasks;
public class Level1:MonoBehaviour,LevelInterface{
    public static bool IsClearTutorialRunning { get; private set; }
    public static bool IsMoveKeyGuideRunning { get; private set; }
    /// <summary>第 1 关整段引导（开场蒙层→消除教学→形态→分数）进行中；此间不计分、不因能量空/堆高判失败。</summary>
    public static bool IsTutorialFlowActive { get; private set; }
    public static bool AwaitingColLineClear { get; private set; }
    public static bool ColLineClearDone { get; private set; }

    public static void NotifyColLineClear()
    {
        ColLineClearDone = true;
    }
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
    private MoveKeyGuideProgress keyGuideProgress;
    private bool keyGuideRunning;
    enum ShapeGuidePhase
    {
        None,
        PerpZ,
        PerpY,
        PerpX
    }

    private ShapeGuidePhase shapeGuidePhase = ShapeGuidePhase.None;
    private bool shapeGuideRunning;
    private bool scoreFillGuideRunning;
    private bool goldScoreGuideRunning;
    private bool chapter2PressureGuideRunning;
    private bool chapter3TimerGuideRunning;
    bool level2ClearHintArmed;
    bool level2HeightHintArmed;
    bool level2HeightHintShown;
    bool level3ZHintArmed;
    bool level3ZHintShown;
    bool level4YHintArmed;
    bool level4YHintShown;
    const string Chapter2PressureHintKey = "Info_yindi_Chapter2Pressure";
    const string Chapter3TimerHintKey = "Info_yindi_Chapter3Timer";
    private PostClearKeyGuidePhase postClearKeyGuidePhase = PostClearKeyGuidePhase.None;
    private int hiobeindex = 0;
    const int KeyGuideRequiredPresses = 3;
    /// <summary>引导文案与按键圆环距底边的留白。</summary>
    const float GuideUiBottomPadding = 56f;
    /// <summary>按键圆环练习：提示文案距屏幕顶部的距离。</summary>
    const float KeyGuideTipTopOffset = 100f;
    const float GuideNextButtonBaseBottomY = 89f;
    const float IntroGuideTipFontSize = 36f;
    static readonly Vector2 IntroGuideTipSize = new Vector2(800f, 50f);
    static readonly Vector2[] IntroGuideTipPositions =
    {
        new Vector2(398f, 280f),
        new Vector2(397f, 0f),
        new Vector2(428f, -227f),
    };
    /// <summary>分数 Fill 引导：提示文案与分数面板垂直居中对齐；水平留在面板右侧。</summary>
    const float ScoreFillTipRightGap = 24f;
    const string MovePracticeHintKey = "Info_yindi_MovePractice";
    const string RotatePracticeHintKey = "Info_yindi_RotatePractice";
    const string LookPracticeHintKey = "Info_yindi_LookPractice";

    static readonly string[] MoveGuideActions =
    {
        "moveforward", "movebackward", "moveleft", "moveright"
    };
    static readonly string[] RotateGuideActions =
    {
        "roteleft", "roteright"
    };
    static readonly string[] LookGuideActions =
    {
        "lookdown", "lookup"
    };

    enum PostClearKeyGuidePhase
    {
        None,
        Move,
        Rotate,
        Look
    }
    private int clearTutorialStep = 0;
    string clearTutorialHintKey;
    Coroutine clearTutorialArrowBlink;
    Text clearTutorialArrowTip;
    static Font clearTutorialArrowOsFont;
    const string ClearTutorialArrowTipName = "ClearTutorialArrowTip";
    const string ClearRowHintKey = "Info_yindi_ClearRow";
    const string ClearColHintKey = "Info_yindi_ClearCol";
    const string ShapeGuidePerpZKey = "Info_yindi_ShapePerpZ";
    const string ShapeGuidePerpYKey = "Info_yindi_ShapePerpY";
    const string ShapeGuidePerpXKey = "Info_yindi_ShapePerpX";
    const string ScoreFillHintKey = "Info_yindi_ScoreFill";
    const string GoldScoreHintKey = "Info_yindi_GoldScore";

    static readonly string[] ShapeGuideActions = { "shapeswitch" };
    const int ShapeGuideLVariant = 1;
    const int ClearBoardMin = -4;
    const int ClearBoardMax = 5;
    const float ClearTutorialSpawnY = 12f;
    const int ClearTutorialRowZ = 0;
    /// <summary>第二步列消除所在 Z 平面（负 Z 靠近镜头）。</summary>
    const int ClearTutorialColPlaneZ = ClearBoardMin;
    /// <summary>L[1] 锚点 X：横臂 +2，需 ≤ ClearBoardMax-2，落点覆盖 x=3,4,5。</summary>
    const int ClearTutorialLAnchorX = ClearBoardMax - 2;
    const int ClearTutorialColX = 0;
    /// <summary>第二步列消除缺口 Z（负 Z 靠近镜头）。</summary>
    const int ClearTutorialColFallZ = ClearBoardMin;
    /// <summary>第二步 L[1] 落点 X：锚点左移 2 格，使横臂末端落在 x=0 的 z=-4 缺口。</summary>
    const int ClearTutorialColSpawnX = ClearTutorialColX - 2;
    const int ClearTutorialOverlapBufferY = 2;
    /// <summary>按键圆环练习阶段 L 形悬停位置（居中，便于移动/旋转/视角练习）。</summary>
    static readonly Vector3 ClearTutorialKeyGuideSpawn = new Vector3(0f, ClearTutorialSpawnY, ClearTutorialRowZ);
    static readonly Vector3 ShapeGuideSpawnAnchor = new Vector3(0f, ClearTutorialSpawnY, ClearTutorialRowZ);
    const string AlibabaFontResourcePath = "Fonts/AlibabaPuHuiTi-3-55-Regular SDF";
    static TMP_FontAsset clearTutorialTipFont;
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
        // 无限模式：空场开局，不种初始盘面方块
        if (EndlessMode.Active)
        {
            StatusContant.moveType = EndlessMode.UseClassicFall ? 2 : 1;
        }
        else if (StatusContant.levelIndex==1)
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
        else if (StatusContant.levelIndex == 2)
        {
            randomPoints = GameUtils.GenerateLevel2ClusterBlocks();
            StatusContant.moveType = 1;
        }
        else if (StatusContant.levelIndex == ChapterUtil.Chapter2FirstLevelId)
        {
            BlockColorType fixedColor = BlockColorType.Blue;
            if (StatusContant.colorTypes != null && StatusContant.colorTypes.Length > 0)
                fixedColor = StatusContant.colorTypes[0];
            randomPoints = GameUtils.GenerateBlocks(
                new BlockColorType[] { fixedColor },
                1,
                40,
                3,
                3
            );
            StatusContant.moveType = 1;
        }
        else if (StatusContant.levelIndex == ChapterUtil.Chapter3FirstLevelId)
        {
            BlockColorType fixedColor = BlockColorType.Blue;
            if (StatusContant.colorTypes != null && StatusContant.colorTypes.Length > 0)
                fixedColor = StatusContant.colorTypes[0];
            randomPoints = GameUtils.GenerateBlocks(
                new BlockColorType[] { fixedColor },
                1,
                20,
                1,
                3
            );
            StatusContant.moveType = 1;
        }
        else if (ChapterUtil.PlaysLikeChapter1Level2)
        {
            BlockColorType fixedColor = BlockColorType.Blue;
            if (StatusContant.colorTypes != null && StatusContant.colorTypes.Length > 0)
                fixedColor = StatusContant.colorTypes[0];
            randomPoints = GameUtils.GenerateBlocks(
                new BlockColorType[] { fixedColor },
                4,
                40,
                3,
                3
            );
            StatusContant.moveType = 1;
        }
        else if (StatusContant.levelIndex==3 || StatusContant.levelIndex==4)
        {
            randomPoints = GameUtils.GenerateLevel3ClusterBlocks();
            StatusContant.moveType=2;
        }
        // List<GameObject> cutList = MoreCube.Instance.getCutCubes();
        Sequence sequence = DOTween.Sequence().SetUpdate(true);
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
                GameObject clone = PlayBlockPool.GetCube(zposition, Quaternion.identity);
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
                if (StatusContant.levelIndex == 1)
                {
                    sequence.Join(
                        clone.transform.DOMove(point, 0.5f).SetEase(Ease.Linear).SetUpdate(true)
                    );
                }
                else
                {
                    clone.transform.position = point;
                }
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
                if (StatusContant.levelIndex == 1)
                {
                    sequence.Join(
                        clone.transform.DOMove(point, 0.5f).SetEase(Ease.Linear).SetUpdate(true)
                    );
                }
                else
                {
                    clone.transform.position = point;
                }
            }
        }

        if (StatusContant.levelIndex != 1)
        {
            if (sequence != null)
                sequence.Kill(false);
            BeginPlayAfterReady();
            return;
        }
        
        sequence.OnComplete(() =>
        {
           BeginPlayAfterReady();
        });
    }

    void BeginPlayAfterReady()
    {
        Time.timeScale = 1f;
        Time.fixedDeltaTime = 0.02f;

        if (playerController != null)
            playerController.clearTutorialPauseAutoFall = false;

        StatusContant.isAutogenerate = 0;
        StatusContant.UPDATEFLAG = 1;
        StatusContant.FLAG = 1;
        StatusContant.GAMESTATUS = 1;
        if (ChapterUtil.PlaysLikeChapter1Level2)
        {
            StatusContant.moveType = 1;
            StatusContant.FILDTYPE = 1;
        }

        GameUtils.RefreshPrefabStackDepth(playerController != null ? playerController.blocks : null);

        if (EndlessMode.Active)
            EndlessMode.ApplyFallModeToStatus();
        else if (StatusContant.down1_speed <= 0.0001f)
            StatusContant.down1_speed = 0.02f;

        InputStatus.SetAll(true);
        GoldWallet.BeginRun();
        LevelScorePanel.Instance?.Refresh();
        GoldLaneRound.BeginNewRound();
        ArmLevel2ClearHint();
        ArmLevel3ZViewHint();
        ArmLevel4YCollapseHint();
        if (!EndlessMode.Active)
            LevelPlayTimer.StartRun();
        else
            LevelPlayTimer.Reset();
        playerController.go();

        // 第三章：有倒计时就开条；配了过关分则仍走得分通关
        if (ChapterUtil.IsChapter3 && !EndlessMode.Active && Chapter3TimedClearMode.UsesTimedClear)
        {
            if (Chapter3TimedClearMode.UsesClearCountVictory)
                GameUtils.SetUIProgressVisible(true);
            Chapter3TimedClearMode.BeginForCurrentLevel();
        }
        else
        {
            Chapter3TimedClearMode.End();
        }

        // 无限模式：只保留累计得分，藏能量条
        if (EndlessMode.Active)
        {
            EndlessMode.MarkPlayStarted();
            EndlessMode.ApplyFallModeToStatus();
            GameUtils.SetUIProgressVisible(false);
            if (PowerUI.Instance != null)
            {
                PowerUI.Instance.reset();
                PowerUI.Instance.gameObject.SetActive(false);
            }
            LevelScorePanel.EnsureVisible();
        }
    }
    public void startGame(){
        if (StatusContant.levelIndex==1)
        {
            // 每次进第 1 关都跑引导；已完成过挑战的人引导结束后直接自由打（见 FinishTutorialOfferChallenge）
            LevelAtmosphereGate.ApplyForCurrentLevel();
            Level1BlackBackdrop.Apply();
            IsTutorialFlowActive = true;
            ResetLevel1TutorialState();
            GameUtils.ApplyPlayColorForCurrentLevel();
            Score2Manager.Instance?.resetScore();
            if (PowerUI.Instance != null)
            {
                PowerUI.Instance.reset();
                PowerUI.Instance.gameObject.SetActive(false);
            }
            if (UIManager.Instance != null)
                UIManager.Instance.PrepareGuideUI();
            if (yindao == null)
            {
                Debug.LogError("[Level1] yindao 未绑定，跳过引导直接开打");
                gameGo();
                return;
            }
            yindao.SetActive(true);
            guideHighlight = yindao.GetComponent<GuideHighlight>();
            ApplyGuideUiBottomOffset();
            if (guideHighlight != null)
                guideHighlight.initSatr();
            else
                Debug.LogError("[Level1] GuideHighlight 缺失");
        }
        else
        {
            // 含无限模式（代理第 2 关）：直接开打，不进引导
            LevelAtmosphereGate.ApplyForCurrentLevel();
            Score2Manager.Instance?.resetScore();
            gameGo();
        }
        
    }

    /// <summary>第 1 关完整引导流程是否已走完（与星数解耦，避免有星就永远跳过引导）。</summary>
    const string Level1TutorialFlowDonePref = "Level1_TutorialFlowDone";

    /// <summary>第 1 关引导/挑战过渡是否已完成。</summary>
    static bool HasCompletedLevel1Tutorial()
    {
        return PlayerPrefs.GetInt(Level1TutorialFlowDonePref, 0) == 1;
    }

    public static void MarkLevel1TutorialFlowDone()
    {
        PlayerPrefs.SetInt(Level1TutorialFlowDonePref, 1);
        PlayerPrefs.Save();
    }

    /// <summary>重进第一关时恢复引导、方块与教学状态。</summary>
    void ResetLevel1TutorialState()
    {
        DOTween.Kill(this);

        StopClearTutorialArrowBlink();
        HideClearTutorialArrowTip();
        LocalizationManager.OnLanguageChanged -= OnClearTutorialLanguageChanged;

        hiobeindex = 0;
        clearTutorialStep = 0;
        keyGuideRunning = false;
        shapeGuideRunning = false;
        scoreFillGuideRunning = false;
        goldScoreGuideRunning = false;
        chapter2PressureGuideRunning = false;
        chapter3TimerGuideRunning = false;
        level2ClearHintArmed = false;
        level2HeightHintArmed = false;
        level2HeightHintShown = false;
        level3ZHintArmed = false;
        level3ZHintShown = false;
        level4YHintArmed = false;
        level4YHintShown = false;
        Level2ClearHintUi.Hide();
        Chapter3TimedClearMode.SetFrozenForGuide(false);
        Chapter3TimerBar.RestoreAfterGuide();
        shapeGuidePhase = ShapeGuidePhase.None;
        postClearKeyGuidePhase = PostClearKeyGuidePhase.None;
        clearTutorialHintKey = null;

        IsClearTutorialRunning = false;
        IsMoveKeyGuideRunning = false;
        AwaitingColLineClear = false;
        ColLineClearDone = false;
        // 注意：不在这里清 IsTutorialFlowActive，整段引导结束才清

        if (keyGuideProgress != null)
            keyGuideProgress.End();

        if (playerController != null)
        {
            playerController.EndShapeGuide();
            playerController.reset();
            playerController.clearTutorialPauseAutoFall = false;
            playerController.InterceptBoomChainFinish = null;
            playerController.ResetViewRotation();
        }

        StatusContant.isAutogenerate = 0;
        StatusContant.GAMESTATUS = 0;
        StatusContant.UPDATEFLAG = 1;
        StatusContant.FLAG = 1;
        InputStatus.Reset();

        hideAllGround(1);

        if (yindao != null)
        {
            if (guideHighlight == null)
                guideHighlight = yindao.GetComponent<GuideHighlight>();

            List<TextMeshProUGUI> texts = (tishiTexts != null && tishiTexts.Count > 0)
                ? tishiTexts
                : guideHighlight != null ? guideHighlight.tishiTexts : null;

            RestoreGuideLocalizedTexts(texts);

            Transform textRoot = yindao.transform.Find("GameObject");
            RestoreIntroGuideTipLayouts(texts, textRoot);
            Transform nextBtn = textRoot != null ? textRoot.Find("Button") : null;
            if (textRoot != null)
                textRoot.gameObject.SetActive(true);
            if (nextBtn != null)
                nextBtn.gameObject.SetActive(true);

            yindao.SetActive(true);
        }

        SetGuideOverlayVisible(true);
        ResetGuideUiBottomOffset();
    }

    void ApplyGuideUiBottomOffset()
    {
        RectTransform nextBtn = GetGuideNextButtonRect();
        if (nextBtn == null)
            return;

        nextBtn.anchoredPosition = new Vector2(
            nextBtn.anchoredPosition.x,
            GuideNextButtonBaseBottomY + GuideUiBottomPadding);
    }

    void ResetGuideUiBottomOffset()
    {
        RectTransform nextBtn = GetGuideNextButtonRect();
        if (nextBtn == null)
            return;

        nextBtn.anchoredPosition = new Vector2(
            nextBtn.anchoredPosition.x,
            GuideNextButtonBaseBottomY);
    }

    RectTransform GetGuideNextButtonRect()
    {
        if (yindao == null)
            return null;

        Transform textRoot = yindao.transform.Find("GameObject");
        Transform nextBtn = textRoot != null ? textRoot.Find("Button") : null;
        return nextBtn as RectTransform;
    }

    bool IsGuideNextButtonReady()
    {
        if (yindao == null || !yindao.activeInHierarchy)
            return false;

        RectTransform nextBtn = GetGuideNextButtonRect();
        if (nextBtn == null || !nextBtn.gameObject.activeInHierarchy)
            return false;

        Button btn = nextBtn.GetComponent<Button>();
        return btn == null || btn.interactable;
    }

    bool TryAdvanceGuideWithEnter()
    {
        if (!Input.GetKeyDown(KeyCode.Return) && !Input.GetKeyDown(KeyCode.KeypadEnter))
            return false;
        if (!IsGuideNextButtonReady())
            return false;

        showText();
        return true;
    }

    void Update()
    {
        // 引导 Next 可见时：Enter / 小键盘 Enter 等同点击下一步
        if (TryAdvanceGuideWithEnter())
            return;

        if (shapeGuideRunning && keyGuideProgress != null)
        {
            if (Input.GetKeyDown(GameUtils.GetKeyForAction("shapeswitch"))
                && InputStatus.GetKey("shapeswitch"))
            {
                playerController.CycleShapeGuideGroup();
            }

            if (!keyGuideProgress.IsComplete)
                return;

            EndKeyGuideUi();

            switch (shapeGuidePhase)
            {
                case ShapeGuidePhase.PerpZ:
                    StartShapeGuideStep(
                        ShapeGuidePhase.PerpY,
                        BlockDataY.GetBlockData(BlockType.TYPE_L),
                        BlockColorType.Green,
                        ShapeGuidePerpYKey,
                        "ShapeGuideKeyRowY");
                    break;
                case ShapeGuidePhase.PerpY:
                    StartShapeGuideStep(
                        ShapeGuidePhase.PerpX,
                        BlockDataZ.GetBlockData(BlockType.TYPE_L),
                        BlockColorType.Blue,
                        ShapeGuidePerpXKey,
                        "ShapeGuideKeyRowX");
                    break;
                case ShapeGuidePhase.PerpX:
                    shapeGuideRunning = false;
                    shapeGuidePhase = ShapeGuidePhase.None;
                    IsMoveKeyGuideRunning = false;
                    playerController.EndShapeGuide();
                    EndKeyGuideUi();
                    StartScoreFillGuide();
                    break;
            }
            return;
        }

        if (!keyGuideRunning || keyGuideProgress == null || !keyGuideProgress.IsComplete)
            return;

        switch (postClearKeyGuidePhase)
        {
            case PostClearKeyGuidePhase.Move:
                EndKeyGuideUi();
                StartPostClearRotateKeyGuide();
                break;
            case PostClearKeyGuidePhase.Rotate:
                EndKeyGuideUi();
                StartPostClearLookKeyGuide();
                break;
            case PostClearKeyGuidePhase.Look:
                keyGuideRunning = false;
                IsMoveKeyGuideRunning = false;
                postClearKeyGuidePhase = PostClearKeyGuidePhase.None;
                EndKeyGuideUi();
                yindao.SetActive(false);
                StartClearTutorial();
                break;
        }
    }

    /// <summary>按键圆环练习：四向移动 → 旋转 → 视角。</summary>
    void StartPostClearMoveKeyGuide()
    {
        postClearKeyGuidePhase = PostClearKeyGuidePhase.Move;
        StartPostClearKeyGuide(MoveGuideActions, MovePracticeHintKey, "MoveGuideKeyRow");
    }

    void StartPostClearRotateKeyGuide()
    {
        postClearKeyGuidePhase = PostClearKeyGuidePhase.Rotate;
        StartPostClearKeyGuide(RotateGuideActions, RotatePracticeHintKey, "RotateGuideKeyRow");
    }

    void StartPostClearLookKeyGuide()
    {
        postClearKeyGuidePhase = PostClearKeyGuidePhase.Look;
        StartPostClearKeyGuide(LookGuideActions, LookPracticeHintKey, "LookGuideKeyRow");
    }

    void StartPostClearKeyGuide(string[] actions, string hintKey, string rowName)
    {
        if (UIManager.Instance != null)
            UIManager.Instance.PrepareClearTutorialUI();

        InputStatus.Reset();
        foreach (string action in actions)
            InputStatus.SetKey(action, true);

        StatusContant.GAMESTATUS = 1;
        StatusContant.UPDATEFLAG = 1;
        StatusContant.FLAG = 1;
        playerController.clearTutorialPauseAutoFall = true;

        if (playerController.clones == null || playerController.clones.Count == 0)
            playerController.BeginClearTutorialFall(ClearTutorialKeyGuideSpawn);

        keyGuideProgress = GetComponent<MoveKeyGuideProgress>();
        if (keyGuideProgress == null)
            keyGuideProgress = gameObject.AddComponent<MoveKeyGuideProgress>();

        SetKeyGuideUi(true, hintKey);

        TextMeshProUGUI bodyTip = GetGuideBodyTip();
        if (bodyTip != null)
            keyGuideProgress.Begin(bodyTip, actions, KeyGuideRequiredPresses, rowName);

        keyGuideRunning = true;
        IsMoveKeyGuideRunning = true;
    }

    TextMeshProUGUI GetGuideBodyTip()
    {
        List<TextMeshProUGUI> texts = (tishiTexts != null && tishiTexts.Count > 0)
            ? tishiTexts
            : guideHighlight != null ? guideHighlight.tishiTexts : null;

        if (texts == null || texts.Count == 0)
            return null;

        return texts[0];
    }

    void SetKeyGuideUi(bool visible, string hintKey)
    {
        if (yindao == null)
            return;

        if (guideHighlight == null)
            guideHighlight = yindao.GetComponent<GuideHighlight>();

        List<TextMeshProUGUI> texts = (tishiTexts != null && tishiTexts.Count > 0)
            ? tishiTexts
            : guideHighlight != null ? guideHighlight.tishiTexts : null;

        Transform textRoot = yindao.transform.Find("GameObject");
        Transform nextBtn = textRoot != null ? textRoot.Find("Button") : null;

        if (!visible)
        {
            if (keyGuideProgress != null)
                keyGuideProgress.End();
            RestoreGuideLocalizedTexts(texts);
            if (textRoot != null)
                textRoot.gameObject.SetActive(true);
            if (nextBtn != null)
                nextBtn.gameObject.SetActive(true);
            return;
        }

        if (texts != null)
        {
            foreach (TextMeshProUGUI t in texts)
            {
                if (t == null)
                    continue;
                LocalizedText localized = t.GetComponent<LocalizedText>();
                if (localized != null)
                    localized.enabled = false;
                t.gameObject.SetActive(false);
            }
        }

        yindao.SetActive(true);
        SetGuideOverlayVisible(false);

        Transform testBtn = yindao.transform.Find("test");
        if (testBtn != null)
            testBtn.gameObject.SetActive(false);

        if (nextBtn != null)
            nextBtn.gameObject.SetActive(false);

        if (textRoot != null)
            textRoot.gameObject.SetActive(true);

        if (texts != null && texts.Count > 0 && texts[0] != null)
        {
            ApplyKeyGuideTipLayout(texts[0]);
            texts[0].text = LocalizationManager.GetText(hintKey);
            texts[0].gameObject.SetActive(true);
            SafeForceMeshUpdate(texts[0]);
            if (keyGuideProgress != null)
                keyGuideProgress.Relayout(texts[0]);
        }

        Canvas.ForceUpdateCanvases();
    }

    void EndKeyGuideUi()
    {
        SetKeyGuideUi(false, null);
    }

    public void showText()
    {
        if (scoreFillGuideRunning)
        {
            scoreFillGuideRunning = false;
            StartGoldScoreGuide();
            return;
        }

        if (goldScoreGuideRunning)
        {
            goldScoreGuideRunning = false;
            yindao.SetActive(false);
            SetGuideOverlayVisible(false);
            FinishTutorialOfferChallenge();
            return;
        }

        if (chapter2PressureGuideRunning)
        {
            FinishChapter2PressureGuide();
            return;
        }

        if (chapter3TimerGuideRunning)
        {
            FinishChapter3TimerGuide();
            return;
        }

        if (hiobeindex==2)
        {
            yindao.SetActive(false);
            StartPostClearMoveKeyGuide();
        }
        else
        {
            hiobeindex++;
            guideHighlight.SwitchTarget();
        }
        
    }

    void StartClearTutorial()
    {
        GameUtils.ApplyPlayColorForCurrentLevel();
        IsClearTutorialRunning = true;
        AwaitingColLineClear = false;
        ColLineClearDone = false;
        hideAllGround(1);
        playerController.reset();
        if (UIManager.Instance != null)
            UIManager.Instance.PrepareClearTutorialUI();
        else
            SetPowerBarVisible(false);

        StatusContant.isAutogenerate = 0;
        StatusContant.moveType = 1;
        StatusContant.UPDATEFLAG = 1;
        StatusContant.FLAG = 1;
        StatusContant.GAMESTATUS = 1;
        StatusContant.FILDTYPE = 1;

        InputStatus.Reset();
        InputStatus.SetKey("fastdrop", true);

        clearTutorialStep = 1;
        playerController.InterceptBoomChainFinish = OnClearTutorialBoomFinished;
        SetupClearTutorialSettledBlocks();
        BeginClearTutorialRowStep();
    }

    bool OnClearTutorialBoomFinished()
    {
        if (clearTutorialStep == 1)
        {
            // 过渡态：避免缓冲块下落等收尾再次触发 FinishBoomChain 时误进第二步
            clearTutorialStep = -1;
            StatusContant.GAMESTATUS = 1;
            DOVirtual.DelayedCall(1.5f, BeginClearTutorialColStep).SetTarget(this);
            return true;
        }
        if (clearTutorialStep == -1)
            return true;
        if (clearTutorialStep == 2)
        {
            if (!ColLineClearDone)
                return true;
            clearTutorialStep = 0;
            AwaitingColLineClear = false;
            // 仍视为引导流程：短暂空窗内消行不加分、不判失败；形态教学会接着接管
            playerController.clearTutorialPauseAutoFall = true;
            playerController.InterceptBoomChainFinish = null;
            SetClearTutorialUi(null, false);
            DOVirtual.DelayedCall(0.4f, StartThreeAxisShapeGuide).SetTarget(this);
            return true;
        }
        return false;
    }

    /// <summary>摆好行/列底座：行向满格，列向沿 Z 留缺口，交汇格 y=2 缓冲。</summary>
    void SetupClearTutorialSettledBlocks()
    {
        for (int x = ClearBoardMin; x < ClearBoardMax; x++)
            playerController.PlaceSettledBlock(new Vector3(x, 0, ClearTutorialRowZ), BlockColorType.Green);

        for (int z = ClearBoardMin; z <= ClearBoardMax; z++)
        {
            if (z == ClearTutorialRowZ || z == ClearTutorialColFallZ)
                continue;
            playerController.PlaceSettledBlock(new Vector3(ClearTutorialColX, 0, z), BlockColorType.Yellow);
        }

        playerController.PlaceSettledBlock(
            new Vector3(ClearTutorialColX, ClearTutorialOverlapBufferY, ClearTutorialRowZ),
            BlockColorType.Yellow);
    }

    /// <summary>第一步：X 方向凑满一行后消除。</summary>
    void BeginClearTutorialRowStep()
    {
        playerController.BeginClearTutorialFall(
            new Vector3(ClearBoardMax, ClearTutorialSpawnY, ClearTutorialRowZ));
        SetClearTutorialUi(ClearRowHintKey, true);
    }

    /// <summary>第二步：Z 方向凑满一列后消除。</summary>
    void BeginClearTutorialColStep()
    {
        clearTutorialStep = 2;
        AwaitingColLineClear = true;
        ColLineClearDone = false;
        playerController.EnsureClearTutorialColBase(
            ClearTutorialColX, ClearTutorialRowZ, ClearTutorialColFallZ,
            ClearBoardMin, ClearBoardMax, ClearTutorialOverlapBufferY);
        playerController.InterceptBoomChainFinish = OnClearTutorialBoomFinished;
        InputStatus.Reset();
        InputStatus.SetKey("fastdrop", true);
        StatusContant.GAMESTATUS = 1;
        StatusContant.UPDATEFLAG = 1;
        StatusContant.FLAG = 1;
        playerController.clearTutorialPauseAutoFall = true;

        playerController.BeginClearTutorialFall(
            new Vector3(ClearTutorialColX, ClearTutorialSpawnY, ClearTutorialColFallZ));
        SetClearTutorialUi(ClearColHintKey, true);
    }

    /// <summary>引导最后一步：分三小步介绍 Z / Y / X 三种落向，每步按空格 3 次。</summary>
    void StartThreeAxisShapeGuide()
    {
        GameUtils.ApplyPlayColorForCurrentLevel();
        IsClearTutorialRunning = false;
        hideAllGround(1);

        if (UIManager.Instance != null)
            UIManager.Instance.PrepareClearTutorialUI();

        StatusContant.isAutogenerate = 0;
        StatusContant.moveType = 1;
        StatusContant.UPDATEFLAG = 1;
        StatusContant.FLAG = 1;
        StatusContant.GAMESTATUS = 1;

        StartShapeGuideStep(
            ShapeGuidePhase.PerpZ,
            BlockDataX.GetBlockData(BlockType.TYPE_L),
            BlockColorType.Yellow,
            ShapeGuidePerpZKey,
            "ShapeGuideKeyRowZ");
    }

    void StartShapeGuideStep(
        ShapeGuidePhase phase,
        List<List<Vector3>> shapeSets,
        BlockColorType color,
        string hintKey,
        string rowName)
    {
        shapeGuidePhase = phase;
        playerController.reset();
        playerController.ResetViewRotation();
        playerController.clearTutorialPauseAutoFall = true;

        InputStatus.Reset();
        InputStatus.SetKey("shapeswitch", true);

        playerController.BeginShapeGuideGroup(
            shapeSets,
            ShapeGuideSpawnAnchor,
            color,
            ShapeGuideLVariant);

        keyGuideProgress = GetComponent<MoveKeyGuideProgress>();
        if (keyGuideProgress == null)
            keyGuideProgress = gameObject.AddComponent<MoveKeyGuideProgress>();

        SetKeyGuideUi(true, hintKey);

        TextMeshProUGUI bodyTip = GetGuideBodyTip();
        if (bodyTip != null)
            keyGuideProgress.Begin(bodyTip, ShapeGuideActions, KeyGuideRequiredPresses, rowName);

        shapeGuideRunning = true;
        IsMoveKeyGuideRunning = true;
    }

    /// <summary>形态引导后最后两步：过关消除进度（上框）→ 金币（下框）。</summary>
    void StartScoreFillGuide()
    {
        if (UIManager.Instance != null)
            UIManager.Instance.PrepareGuideUI();

        LevelScorePanel.EnsureVisible();
        LevelScorePanel.Instance?.Refresh();
        if (LevelScorePanel.Instance != null && yindao != null)
            LevelScorePanel.Instance.BringToGuideFront(yindao.transform);

        RectTransform fillTarget = LevelScorePanel.GetBlockGoalBoxRect();
        if (fillTarget == null)
            fillTarget = LevelScorePanel.GetPanelHighlightRect();
        if (fillTarget == null || yindao == null)
        {
            FinishTutorialOfferChallenge();
            return;
        }

        if (guideHighlight == null)
            guideHighlight = yindao.GetComponent<GuideHighlight>();

        SetupMaskGuideIntro(fillTarget, ScoreFillHintKey, fillTarget);
        scoreFillGuideRunning = true;
        goldScoreGuideRunning = false;
    }

    /// <summary>第二步：介绍消除获得金币（左下金币数）。</summary>
    void StartGoldScoreGuide()
    {
        if (UIManager.Instance != null)
            UIManager.Instance.PrepareGuideUI();

        LevelScorePanel.EnsureVisible();
        LevelScorePanel.Instance?.Refresh();
        if (LevelScorePanel.Instance != null && yindao != null)
            LevelScorePanel.Instance.BringToGuideFront(yindao.transform);

        RectTransform goldTarget = LevelScorePanel.TryGetGoldHudRect();
        if (goldTarget == null)
            goldTarget = LevelScorePanel.GetPanelHighlightRect();
        if (goldTarget == null || yindao == null)
        {
            FinishTutorialOfferChallenge();
            return;
        }

        if (guideHighlight == null)
            guideHighlight = yindao.GetComponent<GuideHighlight>();

        SetupMaskGuideIntro(goldTarget, GoldScoreHintKey, goldTarget);
        goldScoreGuideRunning = true;
        scoreFillGuideRunning = false;
    }

    void SetupMaskGuideIntro(RectTransform highlightTarget, string hintKey, RectTransform tipAnchorPanel = null)
    {
        if (yindao == null || guideHighlight == null || highlightTarget == null)
            return;

        List<TextMeshProUGUI> texts = (tishiTexts != null && tishiTexts.Count > 0)
            ? tishiTexts
            : guideHighlight.tishiTexts;

        yindao.SetActive(true);
        SetGuideOverlayVisible(true);
        ApplyGuideUiBottomOffset();

        Transform textRoot = yindao.transform.Find("GameObject");
        Transform nextBtn = textRoot != null ? textRoot.Find("Button") : null;
        Transform testBtn = yindao.transform.Find("test");

        if (testBtn != null)
            testBtn.gameObject.SetActive(false);
        if (textRoot != null)
            textRoot.gameObject.SetActive(true);
        if (nextBtn != null)
            nextBtn.gameObject.SetActive(true);

        if (texts != null)
        {
            RestoreGuideLocalizedTexts(texts);
            for (int i = 0; i < texts.Count; i++)
            {
                if (texts[i] == null)
                    continue;
                LocalizedText localized = texts[i].GetComponent<LocalizedText>();
                if (localized != null)
                    localized.enabled = false;
                texts[i].gameObject.SetActive(i == 0);
            }

            if (texts.Count > 0 && texts[0] != null)
            {
                if (tipAnchorPanel != null)
                    ApplyScoreFillTipLayout(texts[0], tipAnchorPanel);
                else
                    ApplyClearTutorialTipLayout(texts[0], nextBtn as RectTransform);
                texts[0].text = LocalizationManager.GetText(hintKey);
                SafeForceMeshUpdate(texts[0]);
            }
        }

        guideHighlight.FocusTargetRect(highlightTarget);
        Canvas.ForceUpdateCanvases();
        if (tipAnchorPanel != null && texts != null && texts.Count > 0)
            StartCoroutine(RefreshScoreFillGuideNextFrame(highlightTarget, texts[0], tipAnchorPanel));
        else
            StartCoroutine(RefreshMaskGuideNextFrame(highlightTarget));
    }

    IEnumerator CoStartChapter2PressureGuide()
    {
        yield return null;
        yield return null;
        StartChapter2PressureGuide();
    }

    void StartChapter2PressureGuide()
    {
        if (EndlessMode.Active || StatusContant.levelIndex != ChapterUtil.Chapter2FirstLevelId)
            return;
        if (yindao == null)
            return;

        if (UIManager.Instance != null)
            UIManager.Instance.CollapseSettingKeyPanel(animated: false);

        LevelScorePanel.EnsureVisible();
        HousePanelClearPressure.SetFrozenForGuide(true);
        RectTransform ring = HousePanelClearPressure.GetRingHighlightRect();
        if (ring == null)
        {
            HousePanelClearPressure.SetFrozenForGuide(false);
            return;
        }

        if (guideHighlight == null)
            guideHighlight = yindao.GetComponent<GuideHighlight>();
        if (guideHighlight == null)
        {
            HousePanelClearPressure.SetFrozenForGuide(false);
            return;
        }

        if (LevelScorePanel.Instance != null)
            LevelScorePanel.Instance.BringToGuideFront(yindao.transform);

        if (playerController != null)
            playerController.clearTutorialPauseAutoFall = true;

        SetupMaskGuideIntro(ring, Chapter2PressureHintKey, ring);
        chapter2PressureGuideRunning = true;
    }

    void FinishChapter2PressureGuide()
    {
        chapter2PressureGuideRunning = false;
        if (yindao != null)
            yindao.SetActive(false);
        SetGuideOverlayVisible(false);

        HousePanelClearPressure.SetFrozenForGuide(false);
        HousePanelClearPressure.RestoreRingAfterGuide();
        LevelScorePanel.Instance?.RestoreAfterGuide();

        if (playerController != null)
            playerController.clearTutorialPauseAutoFall = false;

        if (UIManager.Instance != null)
            UIManager.Instance.ScheduleSettingKeyExpandAfterStart(2f);
    }

    IEnumerator CoStartChapter3TimerGuide()
    {
        Chapter3TimedClearMode.SetFrozenForGuide(true);
        yield return null;
        yield return null;
        StartChapter3TimerGuide();
    }

    void StartChapter3TimerGuide()
    {
        if (EndlessMode.Active || StatusContant.levelIndex != ChapterUtil.Chapter3FirstLevelId)
        {
            Chapter3TimedClearMode.SetFrozenForGuide(false);
            return;
        }
        if (yindao == null)
        {
            Chapter3TimedClearMode.SetFrozenForGuide(false);
            return;
        }

        if (UIManager.Instance != null)
            UIManager.Instance.CollapseSettingKeyPanel(animated: false);

        Chapter3TimerBar.Show();
        RectTransform bar = Chapter3TimerBar.GetHighlightRect();
        if (bar == null)
        {
            Chapter3TimedClearMode.SetFrozenForGuide(false);
            return;
        }

        if (guideHighlight == null)
            guideHighlight = yindao.GetComponent<GuideHighlight>();
        if (guideHighlight == null)
        {
            Chapter3TimedClearMode.SetFrozenForGuide(false);
            return;
        }

        if (playerController != null)
            playerController.clearTutorialPauseAutoFall = true;

        Chapter3TimerBar.BringToGuideFront(yindao.transform);
        SetupMaskGuideIntro(bar, Chapter3TimerHintKey);
        chapter3TimerGuideRunning = true;
    }

    void FinishChapter3TimerGuide()
    {
        chapter3TimerGuideRunning = false;
        if (yindao != null)
            yindao.SetActive(false);
        SetGuideOverlayVisible(false);

        Chapter3TimedClearMode.SetFrozenForGuide(false);
        Chapter3TimerBar.RestoreAfterGuide();

        if (playerController != null)
            playerController.clearTutorialPauseAutoFall = false;

        if (UIManager.Instance != null)
            UIManager.Instance.ScheduleSettingKeyExpandAfterStart(2f);
    }

    IEnumerator RefreshScoreFillGuideNextFrame(
        RectTransform highlightTarget,
        TextMeshProUGUI tip,
        RectTransform scorePanel)
    {
        yield return null;
        if (guideHighlight == null || highlightTarget == null)
            yield break;

        Canvas.ForceUpdateCanvases();
        guideHighlight.FocusTargetRect(highlightTarget);
        if (tip != null && scorePanel != null)
            ApplyScoreFillTipLayout(tip, scorePanel);
    }

    IEnumerator RefreshMaskGuideNextFrame(RectTransform highlightTarget)
    {
        yield return null;
        if (guideHighlight == null || highlightTarget == null)
            yield break;

        Canvas.ForceUpdateCanvases();
        guideHighlight.FocusTargetRect(highlightTarget);
    }

    void SetPowerBarVisible(bool visible)
    {
        if (PowerUI.Instance == null)
            return;

        if (!visible)
            PowerUI.Instance.ResetBar();

        PowerUI.Instance.gameObject.SetActive(visible);
    }

    void SetClearTutorialUi(string localizationKey, bool visible)
    {
        if (yindao == null)
            return;

        if (guideHighlight == null)
            guideHighlight = yindao.GetComponent<GuideHighlight>();

        List<TextMeshProUGUI> texts = (tishiTexts != null && tishiTexts.Count > 0)
            ? tishiTexts
            : guideHighlight != null ? guideHighlight.tishiTexts : null;

        Transform textRoot = yindao.transform.Find("GameObject");
        Transform nextBtn = textRoot != null ? textRoot.Find("Button") : null;

        if (!visible)
        {
            StopClearTutorialArrowBlink();
            HideClearTutorialArrowTip();
            LocalizationManager.OnLanguageChanged -= OnClearTutorialLanguageChanged;
            clearTutorialHintKey = null;
            yindao.SetActive(false);
            RestoreGuideLocalizedTexts(texts);
            if (textRoot != null)
                textRoot.gameObject.SetActive(true);
            if (nextBtn != null)
                nextBtn.gameObject.SetActive(true);
            return;
        }

        clearTutorialHintKey = localizationKey;

        if (texts != null)
        {
            foreach (TextMeshProUGUI t in texts)
            {
                if (t == null)
                    continue;
                LocalizedText localized = t.GetComponent<LocalizedText>();
                if (localized != null)
                    localized.enabled = false;
                t.gameObject.SetActive(false);
            }
        }

        yindao.SetActive(true);
        SetGuideOverlayVisible(false);

        Transform testBtn = yindao.transform.Find("test");
        if (testBtn != null)
            testBtn.gameObject.SetActive(false);

        if (nextBtn != null)
            nextBtn.gameObject.SetActive(false);

        if (textRoot != null)
            textRoot.gameObject.SetActive(true);

        if (texts != null && texts.Count > 0 && texts[0] != null)
        {
            ApplyClearTutorialTipLayout(texts[0], nextBtn as RectTransform);
            UpdateClearTutorialTipText();
            texts[0].gameObject.SetActive(true);
            SafeForceMeshUpdate(texts[0]);
            LayoutClearTutorialArrowTip(texts[0]);
        }

        LocalizationManager.OnLanguageChanged += OnClearTutorialLanguageChanged;
        Canvas.ForceUpdateCanvases();
    }

    void OnClearTutorialLanguageChanged()
    {
        UpdateClearTutorialTipText();
    }

    void UpdateClearTutorialTipText()
    {
        if (string.IsNullOrEmpty(clearTutorialHintKey))
            return;

        List<TextMeshProUGUI> texts = (tishiTexts != null && tishiTexts.Count > 0)
            ? tishiTexts
            : guideHighlight != null ? guideHighlight.tishiTexts : null;

        if (texts == null || texts.Count == 0 || texts[0] == null)
            return;

        string body = LocalizationManager.GetText(clearTutorialHintKey);
        texts[0].text = body;
        SafeForceMeshUpdate(texts[0]);
        EnsureClearTutorialArrowTip(texts[0]);
        LayoutClearTutorialArrowTip(texts[0]);
        StopClearTutorialArrowBlink();
        clearTutorialArrowBlink = StartCoroutine(BlinkClearTutorialArrow());
    }

    void HideClearTutorialArrowTip()
    {
        if (clearTutorialArrowTip != null)
            clearTutorialArrowTip.gameObject.SetActive(false);
    }

    void EnsureClearTutorialArrowTip(TextMeshProUGUI bodyTip)
    {
        Transform parent = bodyTip.rectTransform.parent;
        if (clearTutorialArrowTip == null)
        {
            Transform existing = parent.Find(ClearTutorialArrowTipName);
            if (existing != null)
            {
                // 旧版可能是 TMP，统一换成 UI.Text 才能稳定显示 ↓
                var oldTmp = existing.GetComponent<TextMeshProUGUI>();
                if (oldTmp != null)
                    Destroy(oldTmp);
                clearTutorialArrowTip = existing.GetComponent<Text>();
                if (clearTutorialArrowTip == null)
                    clearTutorialArrowTip = existing.gameObject.AddComponent<Text>();
            }
            else
            {
                GameObject go = new GameObject(ClearTutorialArrowTipName, typeof(RectTransform));
                go.transform.SetParent(parent, false);
                clearTutorialArrowTip = go.AddComponent<Text>();
            }
        }

        ApplyFastDropKeyStyle(clearTutorialArrowTip);
        clearTutorialArrowTip.fontSize = 52;
        clearTutorialArrowTip.fontStyle = FontStyle.Bold;
        clearTutorialArrowTip.color = Color.white;
        clearTutorialArrowTip.alignment = TextAnchor.MiddleCenter;
        clearTutorialArrowTip.horizontalOverflow = HorizontalWrapMode.Overflow;
        clearTutorialArrowTip.verticalOverflow = VerticalWrapMode.Overflow;
        clearTutorialArrowTip.supportRichText = false;
        clearTutorialArrowTip.raycastTarget = false;
        clearTutorialArrowTip.gameObject.SetActive(true);
        SetArrowTipAlpha(1f);
    }

    void LayoutClearTutorialArrowTip(TextMeshProUGUI bodyTip)
    {
        if (clearTutorialArrowTip == null)
            return;

        RectTransform bodyRt = bodyTip.rectTransform;
        RectTransform arrowRt = clearTutorialArrowTip.rectTransform;
        RectTransform parent = bodyRt.parent as RectTransform;
        if (parent != null && arrowRt.parent != parent)
            arrowRt.SetParent(parent, false);

        // 与顶部提示同区域：紧贴提示文案下方
        arrowRt.anchorMin = new Vector2(0.5f, 1f);
        arrowRt.anchorMax = new Vector2(0.5f, 1f);
        arrowRt.pivot = new Vector2(0.5f, 1f);
        arrowRt.sizeDelta = new Vector2(72f, 72f);
        arrowRt.localScale = Vector3.one;

        float tipBottomFromTop = KeyGuideTipTopOffset + Mathf.Max(bodyRt.sizeDelta.y, 72f);
        arrowRt.anchoredPosition = new Vector2(0f, -(tipBottomFromTop + 8f));
    }

    void StopClearTutorialArrowBlink()
    {
        if (clearTutorialArrowBlink != null)
        {
            StopCoroutine(clearTutorialArrowBlink);
            clearTutorialArrowBlink = null;
        }
        SetArrowTipAlpha(1f);
    }

    IEnumerator BlinkClearTutorialArrow()
    {
        while (clearTutorialArrowTip != null && !string.IsNullOrEmpty(clearTutorialHintKey))
        {
            SetArrowTipAlpha(1f);
            yield return new WaitForSeconds(0.45f);
            if (clearTutorialArrowTip == null)
                break;
            SetArrowTipAlpha(0.12f);
            yield return new WaitForSeconds(0.45f);
        }
    }

    void SetArrowTipAlpha(float a)
    {
        if (clearTutorialArrowTip == null)
            return;
        Color c = clearTutorialArrowTip.color;
        c.a = a;
        clearTutorialArrowTip.color = c;
    }

    static TextMeshProUGUI fastDropKeyTextSource;

    /// <summary>与右侧 settingPanel 中 fastdrop 按键显示一致。</summary>
    static TextMeshProUGUI GetFastDropKeyText()
    {
        if (fastDropKeyTextSource != null)
            return fastDropKeyTextSource;

        TextBlinkTMP[] blinkers = UnityEngine.Object.FindObjectsOfType<TextBlinkTMP>(true);
        foreach (TextBlinkTMP blinker in blinkers)
        {
            if (blinker.actionName == "fastdrop" && blinker.keyText != null)
            {
                fastDropKeyTextSource = blinker.keyText;
                return fastDropKeyTextSource;
            }
        }

        return null;
    }

    static string GetFastDropKeySymbol()
    {
        string savedKey = PlayerPrefs.GetString("KeyBind_fastdrop", "");
        if (!string.IsNullOrEmpty(savedKey) && savedKey != "下")
            return savedKey;

        return TextBlinkTMP.ToSymbol(KeyCode.DownArrow); // ↓
    }

    static void ApplyFastDropKeyStyle(Text tip)
    {
        if (tip == null)
            return;

        // TMP 普惠体图集没有 ↓，用系统字体画真正的向下箭头
        tip.font = ResolveArrowOsFont();
        tip.text = GetFastDropKeySymbol();
    }

    static Font ResolveArrowOsFont()
    {
        if (clearTutorialArrowOsFont != null)
            return clearTutorialArrowOsFont;

        clearTutorialArrowOsFont = Font.CreateDynamicFontFromOSFont(new[]
        {
            "Segoe UI Symbol",
            "Segoe UI",
            "Microsoft YaHei UI",
            "Microsoft YaHei",
            "Arial Unicode MS",
            "Arial"
        }, 52);
        return clearTutorialArrowOsFont;
    }

    /// <summary>给主字体补一个带箭头符号的 fallback，避免 ↓ 缺字乱码。</summary>
    static void EnsureSymbolFallback(TMP_FontAsset primary)
    {
        LocalizationManager.EnsureSymbolFallback(primary);
    }

    static TMP_FontAsset GetClearTutorialTipFont()
    {
        // 固定用项目内阿里巴巴普惠体 SDF（Resources/Fonts）；不要因 atlas 检测过严退回英文默认字体
        if (clearTutorialTipFont != null && clearTutorialTipFont.name.Contains("AlibabaPuHuiTi"))
            return clearTutorialTipFont;

        clearTutorialTipFont = Resources.Load<TMP_FontAsset>(AlibabaFontResourcePath);
        if (clearTutorialTipFont != null)
            return clearTutorialTipFont;

        TMP_FontAsset[] fonts = Resources.FindObjectsOfTypeAll<TMP_FontAsset>();
        foreach (TMP_FontAsset font in fonts)
        {
            if (font != null && font.name.Contains("AlibabaPuHuiTi"))
            {
                clearTutorialTipFont = font;
                return clearTutorialTipFont;
            }
        }

        TMP_FontAsset langFont = LocalizationManager.GetChineseUiFont();
        if (langFont != null)
            return langFont;

        return TMP_Settings.defaultFontAsset;
    }

    static bool IsUsableTmpFont(TMP_FontAsset font)
    {
        return font != null && HasValidTmpAtlas(font.material);
    }

    static bool HasValidTmpAtlas(Material mat)
    {
        if (mat == null)
            return false;

        Texture tex = mat.HasProperty(ShaderUtilities.ID_MainTex)
            ? mat.GetTexture(ShaderUtilities.ID_MainTex)
            : mat.mainTexture;
        return tex != null;
    }

    /// <summary>赋值字体时必须同步材质，否则 ForceMeshUpdate / fallback 会 NRE。</summary>
    static void ApplyTipFont(TextMeshProUGUI tip, TMP_FontAsset font)
    {
        if (tip == null || font == null)
            return;

        SanitizeFontFallbacks(font);
        tip.font = font;
        if (font.material != null)
            tip.fontSharedMaterial = font.material;
    }

    /// <summary>去掉 null fallback；不要按 atlas 误判删掉中文字体。</summary>
    static void SanitizeFontFallbacks(TMP_FontAsset font)
    {
        LocalizationManager.SanitizeFontFallbacks(font);
    }

    static void SafeForceMeshUpdate(TextMeshProUGUI tip)
    {
        if (tip == null)
            return;

        ApplyTipFont(tip, GetClearTutorialTipFont());
        EnsureSymbolFallback(tip.font);
        if (tip.font == null || !HasValidTmpAtlas(tip.fontSharedMaterial))
            return;

        try
        {
            tip.ForceMeshUpdate(true);
        }
        catch (System.Exception)
        {
            // TMP 3.0.6：缺字形走 fallback 时 target atlas 可能为 null
        }
    }

    static void ApplyClearTutorialTipLayout(TextMeshProUGUI tip, RectTransform nextButton)
    {
        if (tip == null)
            return;

        // 与按键引导一致：文案放屏幕顶部，不再贴在下方 Next 按钮旁
        RectTransform rt = tip.rectTransform;
        rt.localScale = Vector3.one;
        rt.pivot = new Vector2(0.5f, 1f);
        rt.anchorMin = new Vector2(0f, 1f);
        rt.anchorMax = new Vector2(1f, 1f);
        rt.sizeDelta = new Vector2(0f, 72f);
        rt.anchoredPosition = new Vector2(0f, -KeyGuideTipTopOffset);

        tip.fontSize = 28f;
        tip.color = Color.white;
        tip.richText = true;
        tip.margin = Vector4.zero;
        ApplyTipFont(tip, GetClearTutorialTipFont());
        tip.alignment = TextAlignmentOptions.Center;
        tip.horizontalAlignment = HorizontalAlignmentOptions.Center;
        tip.verticalAlignment = VerticalAlignmentOptions.Middle;
        tip.enableWordWrapping = true;
    }

    static void ApplyKeyGuideTipLayout(TextMeshProUGUI tip)
    {
        if (tip == null)
            return;

        RectTransform rt = tip.rectTransform;
        rt.localScale = Vector3.one;
        rt.pivot = new Vector2(0.5f, 1f);
        rt.anchorMin = new Vector2(0f, 1f);
        rt.anchorMax = new Vector2(1f, 1f);
        rt.sizeDelta = new Vector2(0f, 72f);
        rt.anchoredPosition = new Vector2(0f, -KeyGuideTipTopOffset);

        tip.fontSize = 28f;
        tip.color = Color.white;
        tip.richText = true;
        tip.margin = Vector4.zero;
        ApplyTipFont(tip, GetClearTutorialTipFont());
        tip.alignment = TextAlignmentOptions.Center;
        tip.horizontalAlignment = HorizontalAlignmentOptions.Center;
        tip.verticalAlignment = VerticalAlignmentOptions.Middle;
        tip.enableWordWrapping = true;
    }

    static void ApplyScoreFillTipLayout(TextMeshProUGUI tip, RectTransform scorePanel)
    {
        if (tip == null || scorePanel == null)
            return;

        RectTransform rt = tip.rectTransform;
        rt.localScale = Vector3.one;
        rt.pivot = new Vector2(0f, 0.5f);

        RectTransform parent = rt.parent as RectTransform;
        if (parent == null)
            return;

        Canvas.ForceUpdateCanvases();

        // 与分数面板同一高度（垂直居中对齐），文字放在面板右侧
        Vector3 panelCenter = scorePanel.TransformPoint(scorePanel.rect.center);
        Vector3 panelRightCenter = scorePanel.TransformPoint(
            new Vector3(scorePanel.rect.xMax, scorePanel.rect.center.y, 0f));
        Vector3 localCenter = parent.InverseTransformPoint(panelCenter);
        Vector3 localRight = parent.InverseTransformPoint(panelRightCenter);

        rt.anchorMin = new Vector2(0.5f, 0.5f);
        rt.anchorMax = new Vector2(0.5f, 0.5f);
        rt.sizeDelta = new Vector2(460f, 110f);
        rt.anchoredPosition = new Vector2(localRight.x + ScoreFillTipRightGap, localCenter.y);

        tip.fontSize = 28f;
        tip.color = Color.white;
        tip.richText = true;
        tip.margin = Vector4.zero;
        ApplyTipFont(tip, GetClearTutorialTipFont());
        tip.alignment = TextAlignmentOptions.Left;
        tip.horizontalAlignment = HorizontalAlignmentOptions.Left;
        tip.verticalAlignment = VerticalAlignmentOptions.Middle;
        tip.enableWordWrapping = true;
    }

    static void RestoreGuideLocalizedTexts(List<TextMeshProUGUI> texts)
    {
        if (texts == null)
            return;

        foreach (TextMeshProUGUI t in texts)
        {
            if (t == null)
                continue;
            LocalizedText localized = t.GetComponent<LocalizedText>();
            if (localized != null)
                localized.enabled = true;
        }
    }

    static void RestoreIntroGuideTipLayouts(List<TextMeshProUGUI> texts, Transform textRoot)
    {
        if (texts == null || textRoot == null)
            return;

        RectTransform parent = textRoot as RectTransform;
        if (parent == null)
            return;

        for (int i = 0; i < texts.Count && i < IntroGuideTipPositions.Length; i++)
        {
            TextMeshProUGUI tip = texts[i];
            if (tip == null)
                continue;

            RectTransform rt = tip.rectTransform;
            if (rt.parent != parent)
                rt.SetParent(parent, false);

            rt.localScale = Vector3.one;
            rt.pivot = new Vector2(0.5f, 0.5f);
            rt.anchorMin = new Vector2(0.5f, 0.5f);
            rt.anchorMax = new Vector2(0.5f, 0.5f);
            rt.sizeDelta = IntroGuideTipSize;
            rt.anchoredPosition = IntroGuideTipPositions[i];

            tip.fontSize = IntroGuideTipFontSize;
            tip.alignment = TextAlignmentOptions.Center;
            tip.horizontalAlignment = HorizontalAlignmentOptions.Center;
            tip.verticalAlignment = VerticalAlignmentOptions.Middle;
            tip.enableWordWrapping = true;
        }
    }

    void SetGuideOverlayVisible(bool visible)
    {
        if (guideHighlight == null)
            return;

        if (guideHighlight.maskTop != null)
            guideHighlight.maskTop.gameObject.SetActive(visible);
        if (guideHighlight.maskBottom != null)
            guideHighlight.maskBottom.gameObject.SetActive(visible);
        if (guideHighlight.maskLeft != null)
            guideHighlight.maskLeft.gameObject.SetActive(visible);
        if (guideHighlight.maskRight != null)
            guideHighlight.maskRight.gameObject.SetActive(visible);
        if (guideHighlight.hole != null)
            guideHighlight.hole.gameObject.SetActive(visible);
    }

    /// <summary>引导全部结束后：收束 UI，弹「开启挑战」，不直接开打。</summary>
    void FinishTutorialOfferChallenge()
    {
        StopClearTutorialArrowBlink();
        IsClearTutorialRunning = false;
        IsMoveKeyGuideRunning = false;
        shapeGuideRunning = false;
        scoreFillGuideRunning = false;
        goldScoreGuideRunning = false;
        shapeGuidePhase = ShapeGuidePhase.None;
        postClearKeyGuidePhase = PostClearKeyGuidePhase.None;
        keyGuideRunning = false;
        AwaitingColLineClear = false;
        ColLineClearDone = false;
        LocalizationManager.OnLanguageChanged -= OnClearTutorialLanguageChanged;
        clearTutorialHintKey = null;

        if (yindao != null)
            yindao.SetActive(false);
        SetGuideOverlayVisible(false);

        LevelScorePanel.Instance?.RestoreAfterGuide();
        if (UIManager.Instance != null)
            UIManager.Instance.CollapseSettingKeyPanel(animated: true);
        if (playerController != null)
        {
            playerController.EndShapeGuide();
            playerController.ResetViewRotation();
            playerController.clearTutorialPauseAutoFall = false;
            playerController.InterceptBoomChainFinish = null;
            playerController.reset();
        }

        // 先锁死失败判定：停能量条，再关引导标记
        InputStatus.SetAll(false);
        StatusContant.GAMESTATUS = 0;
        StatusContant.FLAG = 1;
        StatusContant.UPDATEFLAG = 1;
        Score2Manager.Instance?.resetScore();
        if (PowerUI.Instance != null)
        {
            PowerUI.Instance.reset();
            PowerUI.Instance.gameObject.SetActive(false);
            // 不要 SetActive(false) 整棵 Canvas root，否则会把主 UI 一起关掉
        }

        if (LevelScorePanel.Instance != null)
            LevelScorePanel.Instance.gameObject.SetActive(false);

        IsTutorialFlowActive = false;

        // 引导结束一律弹「准备就绪 / 开启挑战」，不再因 Pref 直接 gameGo（会误判失败且看不到弹窗）
        Level1ChallengeOffer.Show();
    }

    void ArmLevel2ClearHint()
    {
        Level2ClearHintUi.Hide();
        level2ClearHintArmed = false;
        level2HeightHintArmed = false;
        level2HeightHintShown = false;
        if (EndlessMode.Active || StatusContant.levelIndex != 2)
            return;
        if (playerController == null)
            return;

        level2ClearHintArmed = true;
        playerController.InterceptBoomChainFinish = OnLevel2FirstLandFinished;
    }

    bool OnLevel2FirstLandFinished()
    {
        if (!level2ClearHintArmed || StatusContant.levelIndex != 2)
            return false;

        level2ClearHintArmed = false;
        if (playerController != null)
        {
            playerController.InterceptBoomChainFinish = null;
            playerController.clearTutorialPauseAutoFall = true;
        }
        InputStatus.SetAll(false);
        Level2ClearHintUi.Show(FinishLevel2ClearHint);
        return true;
    }

    void FinishLevel2ClearHint()
    {
        ArmLevel2HeightHint();
        if (TryShowLevel2HeightHint())
            return;
        ResumeLevel2AfterHint();
    }

    void ArmLevel3ZViewHint()
    {
        level3ZHintArmed = false;
        level3ZHintShown = false;
        if (EndlessMode.Active || StatusContant.levelIndex != 3)
            return;
        level3ZHintArmed = true;
    }

    void ArmLevel4YCollapseHint()
    {
        level4YHintArmed = false;
        level4YHintShown = false;
        if (EndlessMode.Active || StatusContant.levelIndex != 4)
            return;
        level4YHintArmed = true;
    }

    public static void NotifyFallingPieceAxis(int axisId)
    {
        if (!(MainManager.ile is Level1 level))
            return;
        level.TryShowLevel3ZViewHint(axisId);
        level.TryShowLevel4YCollapseHint(axisId);
    }

    void TryShowLevel3ZViewHint(int axisId)
    {
        if (!level3ZHintArmed || level3ZHintShown)
            return;
        if (EndlessMode.Active || StatusContant.levelIndex != 3)
            return;
        if (axisId != 3)
            return;
        if (Level2ClearHintUi.IsVisible)
            return;

        level3ZHintArmed = false;
        level3ZHintShown = true;
        if (playerController != null)
            playerController.clearTutorialPauseAutoFall = true;
        InputStatus.SetAll(false);
        Level2ClearHintUi.Show(
            ResumeAfterLevel3ZHint,
            "Info_yindi_Level3ZView",
            "出现侧墙型方块了。按 {0} {1} 旋转视角，会更好安排这类方块的摆放。",
            "roteleft", "roteright");
    }

    void ResumeAfterLevel3ZHint()
    {
        if (playerController != null)
            playerController.clearTutorialPauseAutoFall = false;
        InputStatus.SetAll(true);
    }

    void TryShowLevel4YCollapseHint(int axisId)
    {
        if (!level4YHintArmed || level4YHintShown)
            return;
        if (EndlessMode.Active || StatusContant.levelIndex != 4)
            return;
        if (axisId != 1)
            return;
        if (Level2ClearHintUi.IsVisible)
            return;

        level4YHintArmed = false;
        level4YHintShown = true;
        if (playerController != null)
            playerController.clearTutorialPauseAutoFall = true;
        InputStatus.SetAll(false);
        Level2ClearHintUi.Show(
            ResumeAfterLevel4YHint,
            "Info_yindi_Level4YCollapse",
            "单次三排消除可发生全局坍塌可以使悬空方块下落");
    }

    void ResumeAfterLevel4YHint()
    {
        if (playerController != null)
            playerController.clearTutorialPauseAutoFall = false;
        InputStatus.SetAll(true);
    }

    void ArmLevel2HeightHint()
    {
        level2HeightHintArmed = false;
        if (EndlessMode.Active || StatusContant.levelIndex != 2)
            return;
        if (level2HeightHintShown || playerController == null)
            return;
        level2HeightHintArmed = true;
        playerController.InterceptBoomChainFinish = OnLevel2HeightHintLand;
    }

    bool OnLevel2HeightHintLand()
    {
        return TryShowLevel2HeightHint();
    }

    bool TryShowLevel2HeightHint()
    {
        if (!level2HeightHintArmed || level2HeightHintShown)
            return false;
        if (EndlessMode.Active || StatusContant.levelIndex != 2)
            return false;
        if (playerController == null)
            return false;
        if (playerController.GetSettledMaxLayer() <= 4)
            return false;

        level2HeightHintArmed = false;
        level2HeightHintShown = true;
        playerController.InterceptBoomChainFinish = null;
        playerController.clearTutorialPauseAutoFall = true;
        InputStatus.SetAll(false);
        Level2ClearHintUi.Show(
            ResumeLevel2AfterHint,
            "Info_yindi_Level2Stack",
            "把边缘当成消除的主要区域，先在这里凑齐方块；暂时用不上的，就堆到后面的第二、三、四排暂存");
        return true;
    }

    void ResumeLevel2AfterHint()
    {
        if (playerController != null)
            playerController.clearTutorialPauseAutoFall = false;
        InputStatus.SetAll(true);
        if (playerController != null
            && StatusContant.FLAG == 1
            && StatusContant.UPDATEFLAG == 1)
            playerController.SpawnNextFallingGroup();
    }

    void gameGo()
    {
        Level2ClearHintUi.Hide();
        level2ClearHintArmed = false;
        level2HeightHintArmed = false;
        level2HeightHintShown = false;
        level3ZHintArmed = false;
        level3ZHintShown = false;
        level4YHintArmed = false;
        level4YHintShown = false;
        StopClearTutorialArrowBlink();
        IsClearTutorialRunning = false;
        IsMoveKeyGuideRunning = false;
        IsTutorialFlowActive = false;
        shapeGuideRunning = false;
        scoreFillGuideRunning = false;
        goldScoreGuideRunning = false;
        chapter2PressureGuideRunning = false;
        chapter3TimerGuideRunning = false;
        Chapter3TimedClearMode.SetFrozenForGuide(false);
        Chapter3TimerBar.RestoreAfterGuide();
        shapeGuidePhase = ShapeGuidePhase.None;
        postClearKeyGuidePhase = PostClearKeyGuidePhase.None;
        keyGuideRunning = false;
        AwaitingColLineClear = false;
        ColLineClearDone = false;
        LocalizationManager.OnLanguageChanged -= OnClearTutorialLanguageChanged;
        clearTutorialHintKey = null;
        if (UIManager.Instance != null)
        {
            UIManager.Instance.ShowOnly("no");
            UIManager.Instance.ScheduleSettingKeyExpandAfterStart(2f);
        }
        LevelScorePanel.EnsureVisible();
        LevelScorePanel.Instance?.RestoreAfterGuide();
        hideAllGround(1);

        Time.timeScale = 1f;
        Time.fixedDeltaTime = 0.02f;
        playerController.EndShapeGuide();
        playerController.ResetViewRotation();
        playerController.clearTutorialPauseAutoFall = false;
        playerController.InterceptBoomChainFinish = null;
        // 回第 1 关时清掉第 2 关留下的 downType=2
        playerController.downType = 1;
        playerController.reset();
        InputStatus.SetAll(true);
        StatusContant.isAutogenerate = 0;
        StatusContant.UPDATEFLAG = 1;
        StatusContant.FLAG = 1;
        StatusContant.GAMESTATUS = 1;
        StatusContant.moveType = 1;
        GameUtils.ForceGrayBlocks = false;
        StatusContant.cubeColor = GameUtils.Chapter1Level1BlockColor;
        GameUtils.ApplyLevelDownSpeed(0f, playerController);
        if (StatusContant.down1_speed <= 0.0001f)
            StatusContant.down1_speed = 0.02f;
        if (PowerUI.Instance != null)
        {
            // 先 reset 再显示，避免启用瞬间 power=0 且 isFinish=false 误判失败
            PowerUI.Instance.reset();
            PowerUI.Instance.gameObject.SetActive(true);
            if (PowerUI.Instance.transform.root != null)
                PowerUI.Instance.transform.root.gameObject.SetActive(true);
            PowerUI.Instance.GenerateTicks();
            PowerUI.Instance.reset();
        }
        ready();

        if (!EndlessMode.Active && StatusContant.levelIndex == ChapterUtil.Chapter2FirstLevelId)
            StartCoroutine(CoStartChapter2PressureGuide());
        else if (!EndlessMode.Active && StatusContant.levelIndex == ChapterUtil.Chapter3FirstLevelId)
            StartCoroutine(CoStartChapter3TimerGuide());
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