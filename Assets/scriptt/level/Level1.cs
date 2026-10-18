using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;
using System;
using TMPro;
using DG.Tweening;
using System.Threading.Tasks;
public class Level1:MonoBehaviour,LevelInterface{
    /// <summary>第五、六关开局方块还在分帧生成，加载条要等它结束。</summary>
    public static bool BoardSpawnBusy { get; private set; }
    /// <summary>第五、六关金币和开局印章已在加载时铺好，go() 不要再铺一遍。</summary>
    public static bool SpreadOpeningReady { get; private set; }
    public static bool ConsumeSpreadOpening()
    {
        bool ready = SpreadOpeningReady;
        SpreadOpeningReady = false;
        return ready;
    }
    public static bool IsClearTutorialRunning { get; private set; }
    public static bool IsMoveKeyGuideRunning { get; private set; }
    /// <summary>第 1 关整段引导（开场蒙层→消除教学→形态→分数）进行中；此间不计分、不因能量空/堆高判失败。</summary>
    public static bool IsTutorialFlowActive { get; private set; }
    /// <summary>第一关引导最后一步：下一步会立刻弹窗，点击音改用短促款。</summary>
    public static bool UsesShortGuideAdvanceClick { get; private set; }
    public static bool IsLevel2GoldBalanceGuideRunning =>
        MainManager.ile is Level1 level && level.level2GoldBalanceGuideRunning;
    /// <summary>第二关不再弹教学/镂空/提示。</summary>
    const bool Level2GuidesEnabled = false;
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
    RectTransform cachedGuideNextBtn;
    bool guideOverlayAudioHeld;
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
    private bool level3GoldLaneGuideRunning;
    private bool level3GoldHudGuideRunning;
    private bool level2GoldBalanceGuideRunning;
    bool level2ClearHintArmed;
    bool level2HeightHintArmed;
    bool level2HeightHintShown;
    bool level2FirstClearDone;
    bool level2FifthClearDone;
    int level2ClearCount;
    bool level2ForceZClear;
    bool level2ForceY;
    bool level2ClearIntroduced;
    bool level2YIntroduced;
    bool level2RotateHintPending;
    bool level2LookHintPending;
    bool level2Score150HintPending;
    bool level2Score150HintShown;
    bool level3ZHintArmed;
    bool level3ZHintShown;
    bool level3GoldClearHintArmed;
    bool level3GoldClearHintShown;
    bool level4YHintArmed;
    bool level4YHintShown;
    bool level4WarehouseGuideRunning;
    GameObject level4WarehouseRuleList;
    bool level4RecycleHintShown;
    bool level4SkillTabHintShown;
    bool level5GoldClearHintArmed;
    bool level5GoldClearHintShown;
    bool level5CollapseHintShown;
    bool level5CollapseDemoRunning;
    bool level8WideHintShown;
    const string Chapter2PressureHintKey = "Info_yindi_Chapter2Pressure";
    const string Chapter3TimerHintKey = "Info_yindi_Chapter3Timer";
    const string Level3GoldLaneHintKey = "Info_yindi_Level3GoldLane";
    const string Level3GoldHudHintKey = "Info_yindi_Level3GoldHud";
    const string Level2GoldBalanceHintKey = "Info_yindi_Level2GoldBalance";
    const float Level2GoldBalanceMaskAlpha = 0.86f;
    const string GoldLaneGuideProxyName = "GoldLaneGuideProxy";
    const string Level4WarehouseGuideProxyName = "Level4WarehouseGuideProxy";
    const string Level4WarehouseHintKey = "Info_yindi_Level4Warehouse";
    const string Level4RecycleHintKey = "Info_yindi_Level4Recycle";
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
    /// <summary>分数 Fill 引导：提示文案与分数面板顶对齐；水平留在面板右侧。</summary>
    const float ScoreFillTipRightGap = 40f;
    const float ScoreFillTipRightPad = 40f;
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
    public void RebuildBoardForNextSection()
    {
        ready();
    }

    void ready(){
        InputStatus.SetAll(true);
        GameUtils.ApplyPlayColorForCurrentLevel();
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
        else
        {
            BlockColorType boardColor = GameUtils.PickUnifiedStartBoardColor();
            if (!GameUtils.ForceGrayBlocks)
                StatusContant.cubeColor = GameUtils.ColorFromBlockType(boardColor);
            BlockColorType[] boardColors = { boardColor };
            if (ChapterUtil.IsChapter1Level2)
            {
                randomPoints = new List<BlockSpawnData>();
                StatusContant.moveType = 1;
            }
            else if (ChapterUtil.UsesClearHpPresets)
            {
                randomPoints = GameUtils.GenerateChapter2SectionBoard(
                    Mathf.Max(0, RoguelikeMap.PendingId), boardColor);
                StatusContant.moveType = 1;
            }
            else if (ChapterUtil.IsChapter2Section1)
            {
                randomPoints = GameUtils.GenerateChapter2Section1Blocks(boardColor);
                StatusContant.moveType = 1;
            }
            else if (ChapterUtil.IsChapter2Section2)
            {
                randomPoints = GameUtils.GenerateChapter2Section2Blocks(boardColor);
                StatusContant.moveType = 1;
            }
            else if (ChapterUtil.IsChapter2Section3)
            {
                randomPoints = GameUtils.GenerateChapter2Section3Blocks(boardColor);
                StatusContant.moveType = 1;
            }
            else if (StatusContant.levelIndex == ChapterUtil.Chapter3FirstLevelId)
            {
                randomPoints = GameUtils.GenerateBlocks(
                    boardColors,
                    1,
                    20,
                    1,
                    3
                );
                StatusContant.moveType = 1;
            }
            else if (ChapterUtil.PlaysLikeChapter1Level2)
            {
                randomPoints = GameUtils.GenerateBlocks(
                    boardColors,
                    4,
                    40,
                    3,
                    3
                );
                StatusContant.moveType = 1;
            }
            else if (StatusContant.levelIndex == ChapterUtil.OpenBoard6LevelId)
            {
                randomPoints = GameUtils.GenerateLevel4GroundBlocks(boardColor);
                StatusContant.moveType = 1;
            }
            else if (StatusContant.levelIndex == ChapterUtil.TeachFlatLevelId)
            {
                randomPoints = new List<BlockSpawnData>();
                StatusContant.moveType = 1;
            }
            else if (ChapterUtil.IsChapter1Level7)
            {
                randomPoints = GameUtils.GenerateLevel7StartBlocks(boardColor);
                StatusContant.moveType = 1;
            }
            else if (StatusContant.levelIndex == ChapterUtil.TeachRotateLevelId)
            {
                randomPoints = GameUtils.GenerateLevel4StartBlocks(boardColor);
                StatusContant.moveType = 2;
            }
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
        if (ChapterUtil.IsChapter1Level7 && randomPoints.Count > 0)
        {
            if (spreadOpeningCo != null)
                StopCoroutine(spreadOpeningCo);
            BoardSpawnBusy = true;
            SpreadOpeningReady = false;
            spreadOpeningCo = StartCoroutine(CoSpreadLevel7Opening(randomPoints, sequence));
            return;
        }
        foreach (var datas in randomPoints)
        {   
            var point = datas.pos;
            Vector3 zposition = new Vector3(point.x,-1f,point.z);
            int randomValue = 1;
            if(randomValue==1){
                GameObject clone = PlayBlockPool.GetCube(zposition, Quaternion.identity);
                PlayerController.AllBlocks.Add(clone);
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
                clone.transform.position = point;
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
                clone.transform.position = point;
            }
        }

        if (ChapterUtil.IsChapter1Level2)
            Level2RowWalls.Spawn();
        Level8PushWall.Begin();
        if (sequence != null)
            sequence.Kill(false);
        BeginPlayAfterReady();
    }

    Coroutine spreadOpeningCo;

    void OnDisable()
    {
        BoardSpawnBusy = false;
        if (spreadOpeningCo != null)
        {
            StopCoroutine(spreadOpeningCo);
            spreadOpeningCo = null;
        }
    }

    /// <summary>第五、六关开局约 30 个方块加金币贴图，拆成多帧，避免卡住加载动画。</summary>
    IEnumerator CoSpreadLevel7Opening(List<BlockSpawnData> randomPoints, Sequence sequence)
    {
        const int batch = 3;
        int n = 0;
        for (int i = 0; i < randomPoints.Count; i++)
        {
            BlockSpawnData datas = randomPoints[i];
            Vector3 point = datas.pos;
            GameObject clone = PlayBlockPool.GetCube(new Vector3(point.x, -1f, point.z), Quaternion.identity);
            PlayerController.AllBlocks.Add(clone);
            playerController.blocks.Add(clone);
            clone.transform.localScale = Vector3.one;
            GameUtils.InitializeBlockVisual(clone, datas.color, true);
            clone.transform.position = point;
            if (++n >= batch)
            {
                n = 0;
                yield return null;
            }
        }

        yield return GoldLaneRound.CoPrepareOpeningSpread();
        yield return null;

        if (StatusContant.levelIndex == ChapterUtil.OpenBoard7CopyLevelId)
            PassiveSkillUtil.StampLevel6Opening(playerController != null ? playerController.blocks : null);
        else if (StatusContant.levelIndex == ChapterUtil.OpenBoard7LevelId)
        {
            yield return null;
            HouseSupplyPad.GetHouseFaceSprite();
            HouseSupplyPad.StampOpeningHouses();
        }

        Level8PushWall.Begin();
        if (sequence != null)
            sequence.Kill(false);
        SpreadOpeningReady = true;
        BoardSpawnBusy = false;
        spreadOpeningCo = null;
        BeginPlayAfterReady();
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
        if (!(RoguelikeMap.ActiveEncounter && !RoguelikeMap.IsFirstEncounter))
            GoldWallet.BeginRun();
        if (RoguelikeMap.ActiveEncounter)
            RoguelikeMap.MarkSectionStart();
        LevelScorePanel.Instance?.Refresh();
        if (!Level2GuidesEnabled && ChapterUtil.IsChapter1Level2 && yindao != null)
        {
            yindao.SetActive(false);
            SetGuideOverlayVisible(false);
        }
        ArmLevel2ClearHint();
        if (Level2GuidesEnabled)
            ArmLevel2ScoreShapeUnlock();
        else
            ResetLevel2ScoreShapeUnlock();
        ArmLevel3ZViewHint();
        ArmLevel3GoldHudHint();
        ArmLevel5GoldClearHint();
        ArmLevel4YCollapseHint();
        if (!EndlessMode.Active)
            LevelPlayTimer.StartRun();
        else
            LevelPlayTimer.Reset();
        if (ShouldStartLevel2GoldBalanceGuide())
        {
            level2GoldBalanceGuideRunning = true;
            InputStatus.SetAll(false);
            if (playerController != null)
                playerController.clearTutorialPauseAutoFall = true;
            StartCoroutine(CoStartLevel2GoldBalanceGuide());
        }
        else if (ChapterUtil.IsChapter1Level3)
            Level2KeysIntroUi.ShowDockReady(() => playerController.go(), true);
        else if (ChapterUtil.IsChapter1Level2Only)
            Level2KeysIntroUi.ShowDockReady(() => playerController.go());
        else if (ChapterUtil.IsChapter1Level2)
            Level2KeysIntroUi.Show(() => playerController.go());
        else if (StatusContant.levelIndex == ChapterUtil.TeachMoveLevelId)
        {
            playerController.go();
            playerController.clearTutorialPauseAutoFall = true;
            Level2PlayGuide.Begin();
        }
        else if (ChapterUtil.UsesLevel4Warehouse)
            StartCoroutine(CoStartLevel4WarehouseGuide());
        else if (StatusContant.levelIndex == ChapterUtil.OpenBoard7CopyLevelId)
            StartCoroutine(CoStartLevel6PassiveHint());
        else if (ChapterUtil.IsChapter1Level7)
            StartCoroutine(CoStartLevel5HouseHint());
        else if (!TryShowLevel5CollapseHint() && !TryShowLevel8WideHint())
            playerController.go();
        if (ChapterUtil.IsChapter2Section1)
        {
            if (playerController != null)
                playerController.clearTutorialPauseAutoFall = true;
            StartChapter2GoldIntro();
        }
        TryShowLevel3GoldZoneHint();
        TryShowLevel4SkillTabHint();

        // 选关第四章：有倒计时就开条；配了过关分则仍走得分通关（含第四章肉鸽）
        if (Chapter3TimedClearMode.UsesTimedClear)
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
        IsTutorialFlowActive = false;
        LevelAtmosphereGate.ApplyForCurrentLevel();
        Score2Manager.Instance?.resetScore();
        gameGo();
    }

    /// <summary>开场引导：镂空右侧按键说明面板，提示「按键说明」。</summary>
    void StartIntroKeyPanelGuide()
    {
        StartCoroutine(CoIntroKeyPanelGuide());
    }

    IEnumerator CoIntroKeyPanelGuide()
    {
        if (UIManager.Instance != null)
            UIManager.Instance.ShowSettingKeyPanelForGuide();

        yield return null;
        yield return null;
        Canvas.ForceUpdateCanvases();

        List<RectTransform> holeTargets = CollectKeyPanelHoleTargets();
        RectTransform primary = holeTargets.Count > 0 ? holeTargets[0] : null;
        if (primary == null)
        {
            if (guideHighlight != null)
                guideHighlight.initSatr();
            yield break;
        }

        SetupMaskGuideIntro(primary, "Info_KeyInfo");
        yield return null;
        Canvas.ForceUpdateCanvases();
        if (guideHighlight != null)
        {
            holeTargets = CollectKeyPanelHoleTargets();
            if (holeTargets.Count > 1)
                guideHighlight.FocusUnion(holeTargets);
            else if (holeTargets.Count == 1)
                guideHighlight.FocusTargetRect(holeTargets[0]);
        }
    }

    List<RectTransform> CollectKeyPanelHoleTargets()
    {
        var list = new List<RectTransform>();
        Transform root = UIManager.Instance != null && UIManager.Instance.settingPanel != null
            ? UIManager.Instance.settingPanel.transform
            : null;
        if (root != null)
        {
            var binds = root.GetComponentsInChildren<KeyBindButton>(true);
            var blinks = root.GetComponentsInChildren<TextBlinkTMP>(true);
            Transform smallest = null;
            int bindCount = binds != null ? binds.Length : 0;
            int blinkCount = blinks != null ? blinks.Length : 0;
            if (bindCount + blinkCount > 0)
            {
                Transform seed = bindCount > 0 ? binds[0].transform : blinks[0].transform;
                Transform t = seed;
                while (t != null)
                {
                    bool allInside = true;
                    for (int i = 0; i < bindCount; i++)
                    {
                        if (binds[i] == null) continue;
                        if (binds[i].transform != t && !binds[i].transform.IsChildOf(t))
                        {
                            allInside = false;
                            break;
                        }
                    }
                    if (allInside)
                    {
                        for (int i = 0; i < blinkCount; i++)
                        {
                            if (blinks[i] == null) continue;
                            if (blinks[i].transform != t && !blinks[i].transform.IsChildOf(t))
                            {
                                allInside = false;
                                break;
                            }
                        }
                    }
                    if (allInside && t is RectTransform)
                    {
                        smallest = t;
                        break;
                    }
                    t = t.parent;
                }
            }

            if (smallest is RectTransform sheet)
            {
                list.Add(sheet);
                PanelMove move = root.GetComponent<PanelMove>();
                if (move == null)
                    move = root.GetComponentInChildren<PanelMove>(true);
                if (move != null)
                {
                    if (move.button2 != null && move.button2.activeInHierarchy)
                    {
                        var iconRt = move.button2.transform as RectTransform;
                        if (iconRt != null)
                            list.Add(iconRt);
                    }
                    else if (move.button1 != null && move.button1.activeInHierarchy)
                    {
                        var iconRt = move.button1.transform as RectTransform;
                        if (iconRt != null)
                            list.Add(iconRt);
                    }
                }
                if (list.Count > 0)
                    return list;
            }
        }

        if (guideHighlight != null && guideHighlight.targetList != null)
        {
            for (int i = 0; i < guideHighlight.targetList.Count; i++)
            {
                if (guideHighlight.targetList[i] != null)
                    list.Add(guideHighlight.targetList[i]);
            }
            if (list.Count > 0)
                return list;
        }

        RectTransform fallback = UIManager.Instance != null
            ? UIManager.Instance.GetSettingKeyPanelRect()
            : null;
        if (fallback != null)
            list.Add(fallback);
        return list;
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
        UsesShortGuideAdvanceClick = false;
        chapter2PressureGuideRunning = false;
        chapter3TimerGuideRunning = false;
        level3GoldLaneGuideRunning = false;
        level3GoldHudGuideRunning = false;
        level2GoldBalanceGuideRunning = false;
        LevelScorePanel.Instance?.RestoreGoldBalanceAfterGuide();
        level2ClearHintArmed = false;
        level2HeightHintArmed = false;
        level2HeightHintShown = false;
        ResetLevel2ScoreShapeUnlock();
        level3ZHintArmed = false;
        level3ZHintShown = false;
        level3GoldClearHintArmed = false;
        level3GoldClearHintShown = false;
        level3GoldHudGuideRunning = false;
        level4YHintArmed = false;
        level4YHintShown = false;
        level4WarehouseGuideRunning = false;
        DestroyLevel4WarehouseRuleList();
        level4RecycleHintShown = false;
        level4SkillTabHintShown = false;
        level5GoldClearHintArmed = false;
        level5GoldClearHintShown = false;
        level5CollapseHintShown = false;
        level5CollapseDemoRunning = false;
        level8WideHintShown = false;
        GameUtils.StopClearPreviewBlink();
        Level2ClearHintUi.Hide();
        Level2KeysIntroUi.Hide();
        Level2PlayGuide.Hide();
        DestroyGoldLaneGuideProxy();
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
            if (textRoot != null)
                textRoot.gameObject.SetActive(true);

            yindao.SetActive(true);
        }

        SetGuideOverlayVisible(true);
        ResetGuideUiBottomOffset();
    }

    void ApplyGuideUiBottomOffset()
    {
        StyleYindaoContinueButton();
    }

    void ResetGuideUiBottomOffset()
    {
        StyleYindaoContinueButton();
    }

    void StyleYindaoContinueButton()
    {
        RectTransform nextBtn = GetGuideNextButtonRect();
        if (nextBtn == null)
            return;
        nextBtn.gameObject.SetActive(true);
        Level2ClearHintUi.ApplyContinueButtonStyle(nextBtn, yindao);
    }

    RectTransform GetGuideNextButtonRect()
    {
        if (cachedGuideNextBtn != null)
            return cachedGuideNextBtn;
        if (yindao == null)
            return null;

        Transform textRoot = yindao.transform.Find("GameObject");
        Transform nextBtn = textRoot != null ? textRoot.Find("Button") : null;
        if (nextBtn == null)
            nextBtn = yindao.transform.Find("Button");
        if (nextBtn == null)
        {
            Transform host = yindao.transform.Find("GuideContinueHost");
            if (host != null)
                nextBtn = host.Find("Button");
        }
        if (nextBtn == null)
        {
            Button[] buttons = yindao.GetComponentsInChildren<Button>(true);
            for (int i = 0; i < buttons.Length; i++)
            {
                if (buttons[i] != null && buttons[i].gameObject.name == "Button")
                {
                    nextBtn = buttons[i].transform;
                    break;
                }
            }
        }
        if (nextBtn == null)
        {
            GameObject host = GameObject.Find("GuideContinueHost");
            if (host != null)
                nextBtn = host.transform.Find("Button");
        }
        cachedGuideNextBtn = nextBtn as RectTransform;
        return cachedGuideNextBtn;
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

        UiButtonClickSfx.PlayClick();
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

        if (!visible)
        {
            if (keyGuideProgress != null)
                keyGuideProgress.End();
            RestoreGuideLocalizedTexts(texts);
            if (textRoot != null)
                textRoot.gameObject.SetActive(true);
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

        RectTransform hideBtn = GetGuideNextButtonRect();
        if (hideBtn != null)
            hideBtn.gameObject.SetActive(false);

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
            UiButtonClickSfx.PlayClickShort();
            scoreFillGuideRunning = false;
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

        if (level3GoldLaneGuideRunning)
        {
            FinishLevel3GoldLaneGuide();
            return;
        }

        if (level3GoldHudGuideRunning)
        {
            FinishLevel3GoldHudGuide();
            return;
        }

        if (level2GoldBalanceGuideRunning)
        {
            FinishLevel2GoldBalanceGuide();
            return;
        }

        if (level4WarehouseGuideRunning)
        {
            FinishLevel4WarehouseGuide();
            return;
        }

        yindao.SetActive(false);
        SetGuideOverlayVisible(false);
        StartPostClearMoveKeyGuide();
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

    /// <summary>形态引导后最后一步：过关分数进度（左上）。</summary>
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
        UsesShortGuideAdvanceClick = true;
        goldScoreGuideRunning = false;
    }

    void SetupMaskGuideIntro(RectTransform highlightTarget, string hintKey, RectTransform tipAnchorPanel = null)
    {
        if (yindao == null || guideHighlight == null || highlightTarget == null)
            return;

        List<TextMeshProUGUI> texts = (tishiTexts != null && tishiTexts.Count > 0)
            ? tishiTexts
            : guideHighlight.tishiTexts;

        yindao.SetActive(true);
        if (guideHighlight != null)
            guideHighlight.ResetMaskColor();
        SetGuideOverlayVisible(true);
        ApplyGuideUiBottomOffset();

        Transform textRoot = yindao.transform.Find("GameObject");
        Transform testBtn = yindao.transform.Find("test");

        if (testBtn != null)
            testBtn.gameObject.SetActive(false);
        if (textRoot != null)
            textRoot.gameObject.SetActive(true);
        StyleYindaoContinueButton();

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
                if (hintKey == Level4WarehouseHintKey)
                {
                    ShowLevel4WarehouseRuleList(texts[0]);
                }
                else
                {
                    if (tipAnchorPanel != null)
                        ApplyScoreFillTipLayout(texts[0], tipAnchorPanel);
                    else
                        ApplyClearTutorialTipLayout(texts[0], GetGuideNextButtonRect());
                    texts[0].text = LocalizationManager.GetText(hintKey);
                    SafeForceMeshUpdate(texts[0]);
                }
            }
        }

        guideHighlight.FocusTargetRect(highlightTarget);
        Canvas.ForceUpdateCanvases();
        if (tipAnchorPanel != null && texts != null && texts.Count > 0)
            StartCoroutine(RefreshScoreFillGuideNextFrame(highlightTarget, texts[0], tipAnchorPanel));
        else
            StartCoroutine(RefreshMaskGuideNextFrame(highlightTarget));
    }

    IEnumerator CoStartChapter2Open()
    {
        yield return null;
        yield return null;
        StartChapter2GoldIntro();
    }

    void StartChapter2GoldIntro()
    {
        if (EndlessMode.Active || !RoguelikeMap.ActiveEncounter || !ChapterUtil.IsChapter2Section1)
            return;
        if (UIManager.Instance != null)
            UIManager.Instance.CollapseSettingKeyPanel(animated: false);
        if (playerController != null)
            playerController.clearTutorialPauseAutoFall = true;
        Chapter2GoldRecycleIntroUi.Show(OnChapter2GoldIntroClosed);
    }

    void OnChapter2GoldIntroClosed()
    {
        if (EndlessMode.Active)
            return;
        if (playerController != null)
        {
            playerController.SuppressDropUntilKeyRelease();
            playerController.clearTutorialPauseAutoFall = false;
        }
        if (UIManager.Instance != null)
            UIManager.Instance.ScheduleSettingKeyExpandAfterStart(2f);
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
        {
            if (playerController != null)
                playerController.clearTutorialPauseAutoFall = false;
            return;
        }
        if (yindao == null)
        {
            if (playerController != null)
                playerController.clearTutorialPauseAutoFall = false;
            return;
        }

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

    IEnumerator CoStartChapter3Intro()
    {
        yield return null;
        yield return null;
        StartChapter3Intro();
    }

    void StartChapter3Intro()
    {
        if (EndlessMode.Active)
            return;
        if (RoguelikeMap.ActiveEncounter)
        {
            if (!RoguelikeMap.IsPhotoCampaign || !RoguelikeMap.IsFirstEncounter)
                return;
        }
        else if (StatusContant.levelIndex != ChapterUtil.Chapter2FirstLevelId)
            return;
        if (UIManager.Instance != null)
            UIManager.Instance.CollapseSettingKeyPanel(animated: false);
        HousePanelClearPressure.SetFrozenForGuide(true);
        if (playerController != null)
            playerController.clearTutorialPauseAutoFall = true;
        Chapter3IntroUi.Show(OnChapter3IntroClosed);
    }

    void OnChapter3IntroClosed()
    {
        Chapter3IntroUi.Hide();
        HousePanelClearPressure.SetFrozenForGuide(false);
        HousePanelClearPressure.NotifyGameplayStarted();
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
        if (EndlessMode.Active)
        {
            Chapter3TimedClearMode.SetFrozenForGuide(false);
            return;
        }
        if (RoguelikeMap.ActiveEncounter)
        {
            if (RoguelikeMap.Campaign != RoguelikeMap.CampaignChapter4
                || !RoguelikeMap.IsFirstEncounter)
            {
                Chapter3TimedClearMode.SetFrozenForGuide(false);
                return;
            }
        }
        else if (StatusContant.levelIndex != ChapterUtil.Chapter3FirstLevelId)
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
        Chapter3TimedClearMode.SetFrozenForGuide(true);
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

        Chapter3TimerBar.BringToGuideFront(yindao.transform);
        if (playerController != null)
            playerController.clearTutorialPauseAutoFall = true;

        SetupMaskGuideIntro(bar, Chapter3TimerHintKey, bar);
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

    IEnumerator CoStartLevel3GoldLaneGuide()
    {
        if (playerController != null)
            playerController.clearTutorialPauseAutoFall = true;
        InputStatus.SetAll(false);
        yield return null;
        yield return null;
        StartLevel3GoldLaneGuide();
    }

    void StartLevel3GoldLaneGuide()
    {
        if (EndlessMode.Active || !ChapterUtil.IsChapter1Level3)
        {
            AbortLevel3GoldLaneGuide();
            return;
        }
        if (yindao == null || !GoldLaneRound.TryGetWorldBounds(out Bounds world))
        {
            AbortLevel3GoldLaneGuide();
            return;
        }

        if (UIManager.Instance != null)
            UIManager.Instance.CollapseSettingKeyPanel(animated: false);

        LevelScorePanel.EnsureVisible();
        if (LevelScorePanel.Instance != null && yindao != null)
            LevelScorePanel.Instance.BringAboveGuide(yindao.transform);

        if (guideHighlight == null)
            guideHighlight = yindao.GetComponent<GuideHighlight>();
        if (guideHighlight == null)
        {
            AbortLevel3GoldLaneGuide();
            return;
        }

        RectTransform proxy = EnsureGoldLaneGuideProxy();
        if (!PlaceWorldGuideProxy(proxy, world))
        {
            AbortLevel3GoldLaneGuide();
            return;
        }

        if (playerController != null)
            playerController.clearTutorialPauseAutoFall = true;
        InputStatus.SetAll(false);

        SetupMaskGuideIntro(proxy, Level3GoldLaneHintKey);
        level3GoldLaneGuideRunning = true;
        StartCoroutine(RefreshGoldLaneGuideNextFrame(proxy, world));
    }

    IEnumerator RefreshGoldLaneGuideNextFrame(RectTransform proxy, Bounds world)
    {
        yield return null;
        if (!level3GoldLaneGuideRunning || proxy == null)
            yield break;
        PlaceWorldGuideProxy(proxy, world);
        if (guideHighlight != null)
            guideHighlight.FocusTargetRect(proxy);
    }

    RectTransform EnsureGoldLaneGuideProxy()
    {
        Transform existing = yindao != null ? yindao.transform.Find(GoldLaneGuideProxyName) : null;
        if (existing is RectTransform found)
            return found;

        var go = new GameObject(GoldLaneGuideProxyName, typeof(RectTransform));
        go.transform.SetParent(yindao.transform, false);
        RectTransform rt = go.GetComponent<RectTransform>();
        rt.anchorMin = rt.anchorMax = new Vector2(0.5f, 0.5f);
        rt.pivot = new Vector2(0.5f, 0.5f);
        rt.sizeDelta = new Vector2(8f, 8f);
        return rt;
    }

    bool PlaceWorldGuideProxy(RectTransform proxy, Bounds world)
    {
        if (proxy == null)
            return false;
        Camera cam = Camera.main;
        if (cam == null)
            cam = UnityEngine.Object.FindObjectOfType<Camera>();
        if (cam == null)
            return false;

        RectTransform maskRoot = guideHighlight != null && guideHighlight.hole != null
            ? guideHighlight.hole.parent as RectTransform
            : yindao != null ? yindao.transform as RectTransform : null;
        if (maskRoot == null)
            return false;

        Canvas canvas = maskRoot.GetComponentInParent<Canvas>();
        Camera uiCam = null;
        if (canvas != null && canvas.renderMode != RenderMode.ScreenSpaceOverlay)
            uiCam = canvas.worldCamera;

        Vector3 c = world.center;
        Vector3 e = world.extents;
        Vector3[] corners =
        {
            c + new Vector3( e.x,  e.y,  e.z),
            c + new Vector3( e.x,  e.y, -e.z),
            c + new Vector3( e.x, -e.y,  e.z),
            c + new Vector3( e.x, -e.y, -e.z),
            c + new Vector3(-e.x,  e.y,  e.z),
            c + new Vector3(-e.x,  e.y, -e.z),
            c + new Vector3(-e.x, -e.y,  e.z),
            c + new Vector3(-e.x, -e.y, -e.z),
        };

        Vector2 min = new Vector2(float.PositiveInfinity, float.PositiveInfinity);
        Vector2 max = new Vector2(float.NegativeInfinity, float.NegativeInfinity);
        int hit = 0;
        for (int i = 0; i < corners.Length; i++)
        {
            Vector3 sp = cam.WorldToScreenPoint(corners[i]);
            if (sp.z <= 0.05f)
                continue;
            if (!RectTransformUtility.ScreenPointToLocalPointInRectangle(
                    maskRoot, new Vector2(sp.x, sp.y), uiCam, out Vector2 lp))
                continue;
            min = Vector2.Min(min, lp);
            max = Vector2.Max(max, lp);
            hit++;
        }
        if (hit < 2)
            return false;

        Vector2 size = max - min + new Vector2(28f, 28f);
        if (size.x < 16f || size.y < 16f)
            return false;

        proxy.SetParent(maskRoot, false);
        proxy.anchorMin = proxy.anchorMax = new Vector2(0.5f, 0.5f);
        proxy.pivot = new Vector2(0.5f, 0.5f);
        proxy.localRotation = Quaternion.identity;
        proxy.localScale = Vector3.one;
        proxy.sizeDelta = size;
        proxy.localPosition = new Vector3((min.x + max.x) * 0.5f, (min.y + max.y) * 0.5f, 0f);
        return true;
    }

    void DestroyGoldLaneGuideProxy()
    {
        if (yindao == null)
            return;
        Transform t = yindao.transform.Find(GoldLaneGuideProxyName);
        if (t == null && guideHighlight != null && guideHighlight.hole != null && guideHighlight.hole.parent != null)
            t = guideHighlight.hole.parent.Find(GoldLaneGuideProxyName);
        if (t != null)
            Destroy(t.gameObject);
    }

    void AbortLevel3GoldLaneGuide()
    {
        level3GoldLaneGuideRunning = false;
        DestroyGoldLaneGuideProxy();
        LevelScorePanel.Instance?.RestoreAfterGuide();
        if (playerController != null)
            playerController.clearTutorialPauseAutoFall = false;
        InputStatus.SetAll(true);
    }

    void FinishLevel3GoldLaneGuide()
    {
        level3GoldLaneGuideRunning = false;
        DestroyGoldLaneGuideProxy();
        if (yindao != null)
            yindao.SetActive(false);
        SetGuideOverlayVisible(false);
        LevelScorePanel.Instance?.RestoreAfterGuide();

        if (playerController != null)
            playerController.clearTutorialPauseAutoFall = false;
        InputStatus.SetAll(true);

        if (UIManager.Instance != null)
            UIManager.Instance.ScheduleSettingKeyExpandAfterStart(2f);
    }

    public static void NotifyGoldBlocksCleared()
    {
        if (!(MainManager.ile is Level1 level))
            return;
        level.OnLevel3GoldBlocksCleared();
        level.OnLevel5GoldBlocksCleared();
    }

    void ArmLevel5GoldClearHint()
    {
        level5GoldClearHintArmed = false;
        level5GoldClearHintShown = false;
        if (EndlessMode.Active || !ChapterUtil.IsChapter1Level4)
            return;
        level5GoldClearHintArmed = true;
    }

    void OnLevel5GoldBlocksCleared()
    {
        if (!level5GoldClearHintArmed || level5GoldClearHintShown)
            return;
        if (EndlessMode.Active || !ChapterUtil.IsChapter1Level4)
            return;
        TryShowLevel5GoldClearHint();
    }

    void TryShowLevel5GoldClearHint()
    {
        if (!level5GoldClearHintArmed || level5GoldClearHintShown)
            return;
        if (EndlessMode.Active || !ChapterUtil.IsChapter1Level4)
            return;
        if (Level2ClearHintUi.IsVisible)
            return;

        level5GoldClearHintArmed = false;
        level5GoldClearHintShown = true;
        if (playerController != null)
            playerController.clearTutorialPauseAutoFall = true;
        InputStatus.SetAll(false);
        GoldCoinBurstFx.WaitUntilIdle(ShowLevel5GoldClearHint);
    }

    void ShowLevel5GoldClearHint()
    {
        if (EndlessMode.Active || !ChapterUtil.IsChapter1Level4)
        {
            ResumeAfterLevel5GoldClearHint();
            return;
        }

        if (playerController != null)
            playerController.clearTutorialPauseAutoFall = true;
        InputStatus.SetAll(false);
        Level2ClearHintUi.Show(
            ResumeAfterLevel5GoldClearHint,
            "Info_yindi_Level5GoldClear",
            "消除金币方块会得到金币，留到后面的关卡购买技能。金币方块不加分数。");
    }

    void ResumeAfterLevel5GoldClearHint()
    {
        if (playerController != null)
        {
            playerController.clearTutorialPauseAutoFall = false;
            playerController.SuppressDropUntilKeyRelease();
        }
        InputStatus.SetAll(true);
    }

    void ArmLevel3GoldHudHint()
    {
        level3GoldClearHintArmed = false;
        level3GoldClearHintShown = false;
        if (ChapterUtil.IsChapter1Level3)
            return;
        if (EndlessMode.Active || !ChapterUtil.IsChapter1Level3)
            return;
        level3GoldClearHintArmed = true;
    }

    void OnLevel3GoldBlocksCleared()
    {
        if (!level3GoldClearHintArmed || level3GoldClearHintShown)
            return;
        if (EndlessMode.Active || !ChapterUtil.IsChapter1Level3)
            return;
        TryShowLevel3GoldNoScoreHint();
    }

    void TryShowLevel3GoldNoScoreHint()
    {
        if (!level3GoldClearHintArmed || level3GoldClearHintShown)
            return;
        if (EndlessMode.Active || !ChapterUtil.IsChapter1Level3)
            return;
        if (Level2ClearHintUi.IsVisible)
            return;

        level3GoldClearHintArmed = false;
        level3GoldClearHintShown = true;
        if (playerController != null)
            playerController.clearTutorialPauseAutoFall = true;
        InputStatus.SetAll(false);
        GoldCoinBurstFx.WaitUntilIdle(ShowLevel3GoldNoScoreHint);
    }

    void ShowLevel3GoldNoScoreHint()
    {
        if (EndlessMode.Active || !ChapterUtil.IsChapter1Level3)
        {
            AbortLevel3GoldHudGuide();
            return;
        }

        if (playerController != null)
            playerController.clearTutorialPauseAutoFall = true;
        InputStatus.SetAll(false);
        Level2ClearHintUi.Show(
            ResumeAfterLevel3GoldNoScoreHint,
            "Info_yindi_Level3GoldNoScore",
            "金币方块只增加金币不增加分数");
    }

    void ResumeAfterLevel3GoldNoScoreHint()
    {
        level3GoldHudGuideRunning = false;
        if (playerController != null)
            playerController.clearTutorialPauseAutoFall = false;
        InputStatus.SetAll(true);
        if (playerController != null)
            TryShowLevel3ZViewHint(playerController.CurrentFallAxis());
    }

    void StartLevel3GoldHudGuide()
    {
        if (EndlessMode.Active || !ChapterUtil.IsChapter1Level3 || StatusContant.GAMESTATUS != 1)
        {
            AbortLevel3GoldHudGuide();
            return;
        }
        if (yindao == null)
        {
            AbortLevel3GoldHudGuide();
            return;
        }

        if (UIManager.Instance != null)
            UIManager.Instance.CollapseSettingKeyPanel(animated: false);

        LevelScorePanel.EnsureVisible();
        LevelScorePanel.Instance?.BringGoldHudToGuideFront(yindao.transform);
        RectTransform goldTarget = LevelScorePanel.TryGetGoldHudRect();
        if (goldTarget == null || !goldTarget.gameObject.activeInHierarchy)
        {
            AbortLevel3GoldHudGuide();
            return;
        }

        if (guideHighlight == null)
            guideHighlight = yindao.GetComponent<GuideHighlight>();
        if (guideHighlight == null)
        {
            AbortLevel3GoldHudGuide();
            return;
        }

        if (playerController != null)
            playerController.clearTutorialPauseAutoFall = true;
        InputStatus.SetAll(false);

        SetupMaskGuideIntro(goldTarget, Level3GoldHudHintKey, goldTarget);
        level3GoldHudGuideRunning = true;
    }

    void AbortLevel3GoldHudGuide()
    {
        level3GoldHudGuideRunning = false;
        LevelScorePanel.Instance?.RestoreGoldHudAfterGuide();
        if (playerController != null)
            playerController.clearTutorialPauseAutoFall = false;
        InputStatus.SetAll(true);
    }

    void FinishLevel3GoldHudGuide()
    {
        level3GoldHudGuideRunning = false;
        if (yindao != null)
            yindao.SetActive(false);
        SetGuideOverlayVisible(false);
        LevelScorePanel.Instance?.RestoreGoldHudAfterGuide();

        if (playerController != null)
            playerController.clearTutorialPauseAutoFall = false;
        InputStatus.SetAll(true);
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
        Transform nextBtn = GetGuideNextButtonRect();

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

        return TextBlinkTMP.ToSymbol(GameUtils.GetDefaultKeyForAction("fastdrop"));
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
        rt.pivot = new Vector2(0f, 1f);

        RectTransform parent = rt.parent as RectTransform;
        if (parent == null)
            return;

        Canvas.ForceUpdateCanvases();

        Vector3 panelTopRight = scorePanel.TransformPoint(
            new Vector3(scorePanel.rect.xMax, scorePanel.rect.yMax, 0f));
        Vector3 localTopRight = parent.InverseTransformPoint(panelTopRight);

        float maxRight = parent.rect.xMax - ScoreFillTipRightPad;
        float width = Mathf.Clamp(maxRight - (localTopRight.x + ScoreFillTipRightGap), 280f, 820f);

        rt.anchorMin = new Vector2(0.5f, 0.5f);
        rt.anchorMax = new Vector2(0.5f, 0.5f);
        rt.sizeDelta = new Vector2(width, 200f);
        rt.anchoredPosition = new Vector2(localTopRight.x + ScoreFillTipRightGap, localTopRight.y);

        tip.fontSize = 28f;
        tip.color = Color.white;
        tip.richText = true;
        tip.margin = Vector4.zero;
        ApplyTipFont(tip, GetClearTutorialTipFont());
        tip.alignment = TextAlignmentOptions.Left;
        tip.horizontalAlignment = HorizontalAlignmentOptions.Left;
        tip.verticalAlignment = VerticalAlignmentOptions.Top;
        tip.enableWordWrapping = true;
        SafeForceMeshUpdate(tip);

        float height = Mathf.Clamp(tip.preferredHeight + 8f, 36f, 220f);
        rt.sizeDelta = new Vector2(width, height);

        Bounds tipBounds = RectTransformUtility.CalculateRelativeRectTransformBounds(parent, rt);
        Bounds barBounds = RectTransformUtility.CalculateRelativeRectTransformBounds(parent, scorePanel);
        if (!tipBounds.Intersects(barBounds))
            return;

        Vector3 panelBottomLeft = scorePanel.TransformPoint(
            new Vector3(scorePanel.rect.xMin, scorePanel.rect.yMin, 0f));
        Vector3 localBottomLeft = parent.InverseTransformPoint(panelBottomLeft);
        float belowWidth = Mathf.Clamp(parent.rect.xMax - localBottomLeft.x - ScoreFillTipRightPad, 280f, 820f);
        rt.sizeDelta = new Vector2(belowWidth, 200f);
        rt.anchoredPosition = new Vector2(localBottomLeft.x, localBottomLeft.y - 18f);
        SafeForceMeshUpdate(tip);
        rt.sizeDelta = new Vector2(belowWidth, Mathf.Clamp(tip.preferredHeight + 8f, 36f, 220f));
    }

    static void ApplyGoldBalanceTipLayout(TextMeshProUGUI tip, RectTransform chip)
    {
        if (tip == null || chip == null)
            return;

        RectTransform rt = tip.rectTransform;
        rt.localScale = Vector3.one;
        rt.pivot = new Vector2(1f, 1f);

        RectTransform parent = rt.parent as RectTransform;
        if (parent == null)
            return;

        Canvas.ForceUpdateCanvases();

        Vector3 chipTopLeft = chip.TransformPoint(
            new Vector3(chip.rect.xMin, chip.rect.yMax, 0f));
        Vector3 localTopLeft = parent.InverseTransformPoint(chipTopLeft);

        float gap = 24f;
        float width = 420f;
        rt.anchorMin = new Vector2(0.5f, 0.5f);
        rt.anchorMax = new Vector2(0.5f, 0.5f);
        rt.sizeDelta = new Vector2(width, 80f);
        rt.anchoredPosition = new Vector2(localTopLeft.x - gap, localTopLeft.y);

        tip.fontSize = 28f;
        tip.color = Color.white;
        tip.richText = true;
        tip.margin = Vector4.zero;
        ApplyTipFont(tip, GetClearTutorialTipFont());
        tip.alignment = TextAlignmentOptions.Right;
        tip.horizontalAlignment = HorizontalAlignmentOptions.Right;
        tip.verticalAlignment = VerticalAlignmentOptions.Top;
        tip.enableWordWrapping = true;
        SafeForceMeshUpdate(tip);

        float height = Mathf.Clamp(tip.preferredHeight + 8f, 36f, 120f);
        rt.sizeDelta = new Vector2(width, height);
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
        if (visible)
            guideHighlight.UnifyMaskAppearance();

        if (visible)
        {
            if (!guideOverlayAudioHeld)
            {
                guideOverlayAudioHeld = true;
                HintOverlayAudio.Pause();
            }
        }
        else if (guideOverlayAudioHeld)
        {
            guideOverlayAudioHeld = false;
            HintOverlayAudio.Resume();
        }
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
        UsesShortGuideAdvanceClick = false;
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
        UsesShortGuideAdvanceClick = false;
    }

    bool ShouldStartLevel2GoldBalanceGuide()
    {
        return Level2GuidesEnabled && !EndlessMode.Active && ChapterUtil.IsChapter1Level2Only && yindao != null;
    }

    IEnumerator CoStartLevel2GoldBalanceGuide()
    {
        yield return null;
        yield return null;
        StartLevel2GoldBalanceGuide();
    }

    void StartLevel2GoldBalanceGuide()
    {
        if (!ShouldStartLevel2GoldBalanceGuide() || StatusContant.GAMESTATUS != 1)
        {
            AbortLevel2GoldBalanceGuide();
            return;
        }

        if (UIManager.Instance != null)
            UIManager.Instance.CollapseSettingKeyPanel(animated: false);

        LevelScorePanel.EnsureVisible();
        if (LevelScorePanel.Instance != null)
            LevelScorePanel.Instance.BringToGuideFront(yindao.transform);
        LevelScorePanel.Instance?.BringGoldBalanceToGuideFront(yindao.transform);
        RectTransform goldTarget = LevelScorePanel.TryGetGoldBalanceRect();
        if (goldTarget == null || !goldTarget.gameObject.activeInHierarchy)
        {
            AbortLevel2GoldBalanceGuide();
            return;
        }

        if (guideHighlight == null)
            guideHighlight = yindao.GetComponent<GuideHighlight>();
        if (guideHighlight == null)
        {
            AbortLevel2GoldBalanceGuide();
            return;
        }

        if (playerController != null)
            playerController.clearTutorialPauseAutoFall = true;
        InputStatus.SetAll(false);

        SetupMaskGuideIntro(goldTarget, Level2GoldBalanceHintKey);
        if (guideHighlight != null)
            guideHighlight.SetMaskAlpha(Level2GoldBalanceMaskAlpha);
        StartCoroutine(RefreshGoldBalanceGuideNextFrame(goldTarget));
        level2GoldBalanceGuideRunning = true;
    }

    IEnumerator RefreshGoldBalanceGuideNextFrame(RectTransform goldTarget)
    {
        yield return null;
        if (!level2GoldBalanceGuideRunning || guideHighlight == null || goldTarget == null)
            yield break;

        Canvas.ForceUpdateCanvases();
        guideHighlight.FocusTargetRect(goldTarget);
        guideHighlight.SetMaskAlpha(Level2GoldBalanceMaskAlpha);
        TextMeshProUGUI tip = GetGuideBodyTip();
        if (tip != null)
            ApplyGoldBalanceTipLayout(tip, goldTarget);
    }

    void AbortLevel2GoldBalanceGuide()
    {
        level2GoldBalanceGuideRunning = false;
        if (guideHighlight != null)
            guideHighlight.ResetMaskColor();
        LevelScorePanel.Instance?.RestoreGoldBalanceAfterGuide();
        LevelScorePanel.Instance?.RestoreAfterGuide();
        if (playerController != null)
            playerController.clearTutorialPauseAutoFall = false;
        InputStatus.SetAll(true);
        if (playerController != null
            && StatusContant.FLAG == 1
            && StatusContant.UPDATEFLAG == 1)
            playerController.go();
    }

    void FinishLevel2GoldBalanceGuide()
    {
        level2GoldBalanceGuideRunning = false;
        if (guideHighlight != null)
            guideHighlight.ResetMaskColor();
        if (yindao != null)
            yindao.SetActive(false);
        SetGuideOverlayVisible(false);
        LevelScorePanel.Instance?.RestoreGoldBalanceAfterGuide();
        LevelScorePanel.Instance?.RestoreAfterGuide();

        if (playerController != null)
            playerController.clearTutorialPauseAutoFall = false;
        InputStatus.SetAll(true);

        if (UIManager.Instance != null)
            UIManager.Instance.ScheduleSettingKeyExpandAfterStart(2f);

        if (playerController != null
            && StatusContant.FLAG == 1
            && StatusContant.UPDATEFLAG == 1)
            playerController.go();
    }

    const string Level6PassiveHintKey = "Info_yindi_Level6Passive";

    IEnumerator CoStartLevel6PassiveHint()
    {
        if (playerController != null)
            playerController.clearTutorialPauseAutoFall = true;
        InputStatus.SetAll(false);
        yield return null;
        Level2ClearHintUi.Show(
            FinishLevel6PassiveHint,
            Level6PassiveHintKey,
            "带矩形边框的是被动技能。消除后才会触发，并且会连锁。");
    }

    void FinishLevel6PassiveHint()
    {
        if (playerController != null)
            playerController.clearTutorialPauseAutoFall = false;
        InputStatus.SetAll(true);
        if (playerController != null
            && StatusContant.FLAG == 1
            && StatusContant.UPDATEFLAG == 1
            && (playerController.clones == null || playerController.clones.Count == 0))
            playerController.go();
    }

    const string Level5HouseHintKey = "Info_yindi_Level5House";

    IEnumerator CoStartLevel5HouseHint()
    {
        if (playerController != null)
            playerController.clearTutorialPauseAutoFall = true;
        InputStatus.SetAll(false);
        yield return null;
        Level2ClearHintUi.ShowWithIcon(
            FinishLevel5HouseHint,
            Level5HouseHintKey,
            "消除这种房子方块，会打开局内购买技能。",
            HouseSupplyPad.GetHouseFaceSprite());
    }

    void FinishLevel5HouseHint()
    {
        if (playerController != null)
            playerController.clearTutorialPauseAutoFall = false;
        InputStatus.SetAll(true);
        if (playerController != null
            && StatusContant.FLAG == 1
            && StatusContant.UPDATEFLAG == 1
            && (playerController.clones == null || playerController.clones.Count == 0))
            playerController.go();
    }

    IEnumerator CoStartLevel4WarehouseGuide()
    {
        if (playerController != null)
            playerController.clearTutorialPauseAutoFall = true;
        InputStatus.SetAll(false);
        Level9RightPile.Begin();
        yield return null;
        yield return null;
        StartLevel4WarehouseGuide();
    }

    void StartLevel4WarehouseGuide()
    {
        if (!ChapterUtil.UsesLevel4Warehouse)
        {
            FinishLevel4WarehouseGuide();
            return;
        }
        if (yindao == null || !Level9RightPile.TryGetWorldBounds(out Bounds world))
        {
            AbortLevel4WarehouseGuide();
            return;
        }

        if (guideHighlight == null)
            guideHighlight = yindao.GetComponent<GuideHighlight>();
        if (guideHighlight == null)
        {
            AbortLevel4WarehouseGuide();
            return;
        }

        RectTransform proxy = EnsureLevel4WarehouseGuideProxy();
        if (!PlaceWorldGuideProxy(proxy, world))
        {
            AbortLevel4WarehouseGuide();
            return;
        }

        if (playerController != null)
            playerController.clearTutorialPauseAutoFall = true;
        InputStatus.SetAll(false);
        SetupMaskGuideIntro(proxy, Level4WarehouseHintKey);
        level4WarehouseGuideRunning = true;
        StartCoroutine(RefreshLevel4WarehouseGuideNextFrame(proxy));
    }

    IEnumerator RefreshLevel4WarehouseGuideNextFrame(RectTransform proxy)
    {
        yield return null;
        if (!level4WarehouseGuideRunning || proxy == null)
            yield break;
        ReflowLevel4WarehouseRuleList();
        if (!Level9RightPile.TryGetWorldBounds(out Bounds world))
            yield break;
        PlaceWorldGuideProxy(proxy, world);
        if (guideHighlight != null)
            guideHighlight.FocusTargetRect(proxy);
    }

    void FinishLevel4WarehouseGuide()
    {
        level4WarehouseGuideRunning = false;
        if (yindao != null)
            yindao.SetActive(false);
        SetGuideOverlayVisible(false);
        DestroyLevel4WarehouseGuideProxy();
        if (playerController != null)
            playerController.clearTutorialPauseAutoFall = false;
        InputStatus.SetAll(true);
        if (playerController != null
            && StatusContant.FLAG == 1
            && StatusContant.UPDATEFLAG == 1
            && (playerController.clones == null || playerController.clones.Count == 0))
            playerController.go();
    }

    void AbortLevel4WarehouseGuide()
    {
        level4WarehouseGuideRunning = false;
        if (yindao != null)
            yindao.SetActive(false);
        SetGuideOverlayVisible(false);
        DestroyLevel4WarehouseGuideProxy();
        if (playerController != null)
            playerController.clearTutorialPauseAutoFall = false;
        InputStatus.SetAll(true);
        if (playerController != null
            && StatusContant.FLAG == 1
            && StatusContant.UPDATEFLAG == 1)
            playerController.go();
    }

    RectTransform EnsureLevel4WarehouseGuideProxy()
    {
        Transform existing = yindao != null ? yindao.transform.Find(Level4WarehouseGuideProxyName) : null;
        if (existing is RectTransform found)
            return found;
        var go = new GameObject(Level4WarehouseGuideProxyName, typeof(RectTransform));
        go.transform.SetParent(yindao.transform, false);
        return go.GetComponent<RectTransform>();
    }

    const float Level4RuleListWidth = 1280f;
    const float Level4RuleNumWidth = 36f;
    const float Level4RuleNumGap = 16f;
    const float Level4RuleRowGap = 18f;
    static readonly Color Level4RuleNumColor = new Color(0.45f, 0.92f, 1f, 1f);

    void ShowLevel4WarehouseRuleList(TextMeshProUGUI tip)
    {
        DestroyLevel4WarehouseRuleList();
        if (tip == null)
            return;
        tip.gameObject.SetActive(false);

        string raw = LocalizationManager.GetText(Level4WarehouseHintKey);
        string[] lines = raw.Split(new[] { '\n' }, StringSplitOptions.RemoveEmptyEntries);
        if (lines.Length == 0)
            return;

        var rootGo = new GameObject("Level4WarehouseRuleList", typeof(RectTransform));
        rootGo.transform.SetParent(tip.transform.parent, false);
        rootGo.transform.SetAsLastSibling();
        var root = rootGo.GetComponent<RectTransform>();
        root.anchorMin = new Vector2(0.5f, 1f);
        root.anchorMax = new Vector2(0.5f, 1f);
        root.pivot = new Vector2(0.5f, 1f);
        root.anchoredPosition = new Vector2(0f, -KeyGuideTipTopOffset);
        root.localScale = Vector3.one;

        float bodyWidth = Level4RuleListWidth - Level4RuleNumWidth - Level4RuleNumGap;
        float y = 0f;
        float totalH = 0f;
        for (int i = 0; i < lines.Length; i++)
        {
            string line = lines[i].Trim();
            if (line.Length == 0)
                continue;
            float rowH = AddLevel4WarehouseRuleRow(root, i + 1, line, y, bodyWidth);
            y -= rowH + Level4RuleRowGap;
            totalH += rowH + Level4RuleRowGap;
        }
        if (totalH > Level4RuleRowGap)
            totalH -= Level4RuleRowGap;
        root.sizeDelta = new Vector2(Level4RuleListWidth, Mathf.Max(40f, totalH));
        level4WarehouseRuleList = rootGo;
    }

    float AddLevel4WarehouseRuleRow(RectTransform root, int index, string body, float y, float bodyWidth)
    {
        var rowGo = new GameObject("Rule" + index, typeof(RectTransform));
        rowGo.transform.SetParent(root, false);
        var row = rowGo.GetComponent<RectTransform>();
        row.anchorMin = new Vector2(0.5f, 1f);
        row.anchorMax = new Vector2(0.5f, 1f);
        row.pivot = new Vector2(0.5f, 1f);
        row.anchoredPosition = new Vector2(0f, y);
        row.sizeDelta = new Vector2(Level4RuleListWidth, 40f);

        TextMeshProUGUI num = CreateLevel4RuleLabel(row, "Num", index.ToString(), 28f, Level4RuleNumColor, false);
        var numRt = num.rectTransform;
        numRt.anchorMin = new Vector2(0f, 1f);
        numRt.anchorMax = new Vector2(0f, 1f);
        numRt.pivot = new Vector2(0f, 1f);
        numRt.anchoredPosition = Vector2.zero;
        numRt.sizeDelta = new Vector2(Level4RuleNumWidth, 36f);
        num.alignment = TextAlignmentOptions.Top;
        num.horizontalAlignment = HorizontalAlignmentOptions.Center;

        TextMeshProUGUI text = CreateLevel4RuleLabel(row, "Body", body, 26f, Color.white, true);
        var textRt = text.rectTransform;
        textRt.anchorMin = new Vector2(0f, 1f);
        textRt.anchorMax = new Vector2(0f, 1f);
        textRt.pivot = new Vector2(0f, 1f);
        textRt.anchoredPosition = new Vector2(Level4RuleNumWidth + Level4RuleNumGap, 0f);
        textRt.sizeDelta = new Vector2(bodyWidth, 80f);
        text.alignment = TextAlignmentOptions.TopLeft;
        SafeForceMeshUpdate(text);
        float h = Mathf.Max(34f, text.preferredHeight);
        numRt.sizeDelta = new Vector2(Level4RuleNumWidth, h);
        textRt.sizeDelta = new Vector2(bodyWidth, h);
        row.sizeDelta = new Vector2(Level4RuleListWidth, h);
        return h;
    }

    static TextMeshProUGUI CreateLevel4RuleLabel(
        RectTransform parent, string name, string value, float size, Color color, bool wrap)
    {
        var go = new GameObject(name, typeof(RectTransform));
        go.transform.SetParent(parent, false);
        var tmp = go.AddComponent<TextMeshProUGUI>();
        ApplyTipFont(tmp, GetClearTutorialTipFont());
        tmp.text = value;
        tmp.fontSize = size;
        tmp.color = color;
        tmp.richText = false;
        tmp.raycastTarget = false;
        tmp.enableWordWrapping = wrap;
        tmp.overflowMode = TextOverflowModes.Overflow;
        tmp.margin = Vector4.zero;
        return tmp;
    }

    void ReflowLevel4WarehouseRuleList()
    {
        if (level4WarehouseRuleList == null)
            return;
        var root = level4WarehouseRuleList.GetComponent<RectTransform>();
        if (root == null)
            return;

        float bodyWidth = Level4RuleListWidth - Level4RuleNumWidth - Level4RuleNumGap;
        float y = 0f;
        float totalH = 0f;
        for (int i = 0; i < root.childCount; i++)
        {
            var row = root.GetChild(i) as RectTransform;
            if (row == null)
                continue;
            var body = row.Find("Body") as RectTransform;
            var num = row.Find("Num") as RectTransform;
            var tmp = body != null ? body.GetComponent<TextMeshProUGUI>() : null;
            if (tmp != null)
            {
                var bodySize = body.sizeDelta;
                bodySize.x = bodyWidth;
                body.sizeDelta = bodySize;
                SafeForceMeshUpdate(tmp);
            }
            float h = Mathf.Max(34f, tmp != null ? tmp.preferredHeight : 34f);
            if (num != null)
                num.sizeDelta = new Vector2(Level4RuleNumWidth, h);
            if (body != null)
                body.sizeDelta = new Vector2(bodyWidth, h);
            row.sizeDelta = new Vector2(Level4RuleListWidth, h);
            row.anchoredPosition = new Vector2(0f, y);
            y -= h + Level4RuleRowGap;
            totalH += h + Level4RuleRowGap;
        }
        if (totalH > Level4RuleRowGap)
            totalH -= Level4RuleRowGap;
        root.sizeDelta = new Vector2(Level4RuleListWidth, Mathf.Max(40f, totalH));
    }

    void DestroyLevel4WarehouseRuleList()
    {
        if (level4WarehouseRuleList == null)
            return;
        Destroy(level4WarehouseRuleList);
        level4WarehouseRuleList = null;
    }

    void DestroyLevel4WarehouseGuideProxy()
    {
        DestroyLevel4WarehouseRuleList();
        if (yindao == null)
            return;
        Transform t = yindao.transform.Find(Level4WarehouseGuideProxyName);
        if (t == null && guideHighlight != null && guideHighlight.hole != null && guideHighlight.hole.parent != null)
            t = guideHighlight.hole.parent.Find(Level4WarehouseGuideProxyName);
        if (t != null)
            Destroy(t.gameObject);
    }

    public static bool TryHoldLevel4RecycleHint()
    {
        if (!(MainManager.ile is Level1 level))
            return false;
        return level.HoldLevel4RecycleHint();
    }

    bool HoldLevel4RecycleHint()
    {
        if (level4RecycleHintShown || !ChapterUtil.UsesLevel4Warehouse)
            return false;
        if (Level2ClearHintUi.IsVisible || level4WarehouseGuideRunning)
            return false;
        level4RecycleHintShown = true;
        if (playerController != null)
            playerController.clearTutorialPauseAutoFall = true;
        InputStatus.SetAll(false);
        Level2ClearHintUi.Show(
            ResumeAfterLevel4RecycleHint,
            Level4RecycleHintKey,
            "消除掉的方块会回到右侧仓库，库存会增加。多消除，仓库才不会见底。");
        return true;
    }

    void ResumeAfterLevel4RecycleHint()
    {
        if (playerController != null)
        {
            playerController.clearTutorialPauseAutoFall = false;
            playerController.SuppressDropUntilKeyRelease();
        }
        InputStatus.SetAll(true);
        if (playerController != null
            && StatusContant.FLAG == 1
            && StatusContant.UPDATEFLAG == 1)
            playerController.SpawnNextFallingGroup();
    }

    void ArmLevel2ClearHint()
    {
        Level2ClearHintUi.Hide();
        level2ClearHintArmed = false;
        level2HeightHintArmed = false;
        level2HeightHintShown = false;
        if (!Level2GuidesEnabled || EndlessMode.Active || !ChapterUtil.IsChapter1Level2Only)
            return;
        if (playerController == null)
            return;

        level2ClearHintArmed = true;
        playerController.InterceptBoomChainFinish = OnLevel2FirstLandFinished;
    }

    bool OnLevel2FirstLandFinished()
    {
        if (!level2ClearHintArmed || !ChapterUtil.IsChapter1Level2Only)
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
        if (ChapterUtil.IsChapter1Level3)
            return;
        if (EndlessMode.Active || !ChapterUtil.IsChapter1Level3)
            return;
        level3ZHintArmed = true;
    }

    void ArmLevel4YCollapseHint()
    {
        level4YHintArmed = false;
        level4YHintShown = false;
        if (EndlessMode.Active || !ChapterUtil.IsChapter1Level4)
            return;
        level4YHintArmed = true;
    }

    public static void NotifyFallingPieceAxis(int axisId)
    {
        if (!(MainManager.ile is Level1 level))
            return;
        level.TryShowLevel2RotateHint(axisId);
        level.TryShowLevel2LookHint(axisId);
        level.TryShowLevel3ZViewHint(axisId);
        level.TryShowLevel4YCollapseHint(axisId);
    }

    public static void NotifyScoreChanged(int score)
    {
        Level2StageReveal.NotifyScore(score);
        if (!(MainManager.ile is Level1 level))
            return;
        level.OnLevel2ScoreChanged(score);
    }

    public static void NotifyLevel2FirstClear()
    {
        if (!(MainManager.ile is Level1 level))
            return;
        level.OnLevel2FirstClear();
    }

    public static bool HasLevel2ForcedFallAxis()
    {
        if (!(MainManager.ile is Level1 level))
            return false;
        return level.level2ForceZClear || level.level2ForceY;
    }

    /// <summary>第 2 关落向：只要竖板。</summary>
    public static bool TryGetLevel2Spawn(out int forcedAxis, out float[] weights)
    {
        forcedAxis = 0;
        weights = null;
        if (EndlessMode.Active || !ChapterUtil.IsChapter1Level2Only)
            return false;
        if (!(MainManager.ile is Level1))
            return false;
        weights = new float[] { 0f, 1f, 0f };
        return true;
    }

    void ResetLevel2ScoreShapeUnlock()
    {
        level2FirstClearDone = false;
        level2FifthClearDone = false;
        level2ClearCount = 0;
        level2ForceZClear = false;
        level2ForceY = false;
        level2ClearIntroduced = false;
        level2YIntroduced = false;
        level2RotateHintPending = false;
        level2LookHintPending = false;
        level2Score150HintPending = false;
        level2Score150HintShown = false;
    }

    void ArmLevel2ScoreShapeUnlock()
    {
        ResetLevel2ScoreShapeUnlock();
        if (!Level2GuidesEnabled || EndlessMode.Active || !ChapterUtil.IsChapter1Level2Only)
            return;
    }

    void OnLevel2FirstClear()
    {
        if (!Level2GuidesEnabled || EndlessMode.Active || !ChapterUtil.IsChapter1Level2Only)
            return;

        level2ClearCount++;
        if (!level2FirstClearDone && level2ClearCount >= 1)
        {
            level2FirstClearDone = true;
            level2RotateHintPending = true;
        }
    }

    void OnLevel2ScoreChanged(int score)
    {
        if (!Level2GuidesEnabled || EndlessMode.Active || !ChapterUtil.IsChapter1Level2Only)
            return;
        if (score > 150 && !level2Score150HintShown && !level2Score150HintPending)
        {
            level2Score150HintPending = true;
            TryShowLevel2Score150Hint();
        }
    }

    void TryShowLevel2RotateHint(int axisId)
    {
        if (!Level2GuidesEnabled || !level2RotateHintPending)
            return;
        if (EndlessMode.Active || !ChapterUtil.IsChapter1Level2Only)
            return;
        if (axisId < 1)
            return;
        if (Level2ClearHintUi.IsVisible)
            return;

        level2RotateHintPending = false;
        if (playerController != null)
            playerController.clearTutorialPauseAutoFall = true;
        InputStatus.SetAll(false);
        Level2ClearHintUi.Show(
            ResumeAfterLevel2ScoreHint,
            "Info_yindi_Level2RotateView",
            "按 {0} {1} 旋转场景，更方便观察不同的横纵消除情况",
            "roteleft", "roteright");
    }

    void TryShowLevel2LookHint(int axisId)
    {
        if (!Level2GuidesEnabled || !level2LookHintPending)
            return;
        if (EndlessMode.Active || !ChapterUtil.IsChapter1Level2Only)
            return;
        if (axisId != 3)
            return;
        if (Level2ClearHintUi.IsVisible)
            return;

        level2LookHintPending = false;
        if (playerController != null)
            playerController.clearTutorialPauseAutoFall = true;
        InputStatus.SetAll(false);
        Level2ClearHintUi.Show(
            ResumeAfterLevel2ScoreHint,
            "Info_yindi_Level2LookView",
            "按 {0} {1} 俯视仰视，更方便观察前后排远近方块的位置",
            "lookdown", "lookup");
    }

    void TryShowLevel2Score150Hint()
    {
        if (!Level2GuidesEnabled || !level2Score150HintPending || level2Score150HintShown)
            return;
        if (EndlessMode.Active || !ChapterUtil.IsChapter1Level2Only)
            return;
        if (Level2ClearHintUi.IsVisible)
            return;

        level2Score150HintPending = false;
        level2Score150HintShown = true;
        if (playerController != null)
            playerController.clearTutorialPauseAutoFall = true;
        InputStatus.SetAll(false);
        Level2ClearHintUi.Show(
            ResumeAfterLevel2ScoreHint,
            "Info_yindi_Level2ComboScore",
            "连消或者单次多消分数会翻倍");
    }

    void ResumeAfterLevel2ScoreHint()
    {
        if (playerController != null)
            playerController.clearTutorialPauseAutoFall = false;
        InputStatus.SetAll(true);
        if (playerController != null)
        {
            TryShowLevel2RotateHint(playerController.CurrentFallAxis());
            TryShowLevel2LookHint(playerController.CurrentFallAxis());
            TryShowLevel2Score150Hint();
        }
    }

    void TryShowLevel3ZViewHint(int axisId)
    {
        if (ChapterUtil.IsChapter1Level3)
            return;
        if (!level3ZHintArmed || level3ZHintShown)
            return;
        if (EndlessMode.Active || !ChapterUtil.IsChapter1Level3)
            return;
        if (axisId != 3)
            return;
        if (Level2ClearHintUi.IsVisible
            || level3GoldLaneGuideRunning || level3GoldHudGuideRunning)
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

    void TryShowLevel3GoldZoneHint()
    {
        if (ChapterUtil.IsChapter1Level3)
            return;
        if (EndlessMode.Active || !ChapterUtil.IsChapter1Level3)
            return;
        if (Level2ClearHintUi.IsVisible)
            return;

        if (playerController != null)
            playerController.clearTutorialPauseAutoFall = true;
        InputStatus.SetAll(false);
        Level2ClearHintUi.Show(
            ResumeAfterLevel3GoldZoneHint,
            "Info_yindi_Level3GoldLane",
            "方块落到金币区将变成金币方块，消除后将获得金币");
    }

    void ResumeAfterLevel3GoldZoneHint()
    {
        if (playerController != null)
            playerController.clearTutorialPauseAutoFall = false;
        InputStatus.SetAll(true);
        if (playerController != null)
            TryShowLevel3ZViewHint(playerController.CurrentFallAxis());
    }

    void ResumeAfterLevel3ZHint()
    {
        if (playerController != null)
            playerController.clearTutorialPauseAutoFall = false;
        InputStatus.SetAll(true);
    }

    void TryShowLevel4SkillTabHint()
    {
        if (EndlessMode.Active || StatusContant.levelIndex != 6)
            return;
        if (level4SkillTabHintShown)
            return;
        if (Level2ClearHintUi.IsVisible)
            return;

        level4SkillTabHintShown = true;
        if (playerController != null)
            playerController.clearTutorialPauseAutoFall = true;
        InputStatus.SetAll(false);
        Level2ClearHintUi.Show(
            ResumeAfterLevel4SkillTabHint,
            "Info_yindi_Level4SkillTab",
            "按 Tab 可选择使用已购买的技能");
    }

    void ResumeAfterLevel4SkillTabHint()
    {
        if (playerController != null)
            playerController.clearTutorialPauseAutoFall = false;
        InputStatus.SetAll(true);
    }

    void TryShowLevel4YCollapseHint(int axisId)
    {
        if (!level4YHintArmed || level4YHintShown)
            return;
        if (Level3ZIntro.BlocksOtherHints)
            return;
        if (EndlessMode.Active || !ChapterUtil.IsChapter1Level4)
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
            "平行于地面的方块类型容易造成悬空，需谨慎调整落位。");
    }

    void ResumeAfterLevel4YHint()
    {
        if (playerController != null)
            playerController.clearTutorialPauseAutoFall = false;
        InputStatus.SetAll(true);
    }

    const string Level5CollapseHintKey = "Info_yindi_Level5Collapse";
    const string Level8WideHintKey = "Info_yindi_Level8Wide";

    bool TryShowLevel8WideHint()
    {
        if (EndlessMode.Active || !ChapterUtil.IsChapter1Level8)
            return false;
        if (level8WideHintShown)
            return false;
        if (Level2ClearHintUi.IsVisible)
            return false;

        level8WideHintShown = true;
        if (playerController != null)
            playerController.clearTutorialPauseAutoFall = true;
        InputStatus.SetAll(false);
        Level2ClearHintUi.Show(
            ResumeAfterLevel8WideHint,
            Level8WideHintKey,
            "平台扩大，横纵10个连续便可消除");
        return true;
    }

    void ResumeAfterLevel8WideHint()
    {
        if (playerController != null)
        {
            playerController.clearTutorialPauseAutoFall = false;
            playerController.SuppressDropUntilKeyRelease();
        }
        InputStatus.SetAll(true);
        if (playerController != null
            && StatusContant.FLAG == 1
            && StatusContant.UPDATEFLAG == 1)
            playerController.go();
    }

    bool TryShowLevel5CollapseHint()
    {
        return false;
    }

    void StartLevel5ClearPreviewBlink()
    {
        if (playerController == null || playerController.blocks == null)
            return;
        GameUtils.StartClearPreviewBlink(TetrisChecker.GetFullLineBlocks(playerController.blocks));
    }

    void StopLevel5ClearPreviewBlink()
    {
        GameUtils.StopClearPreviewBlink();
    }

    void OnLevel5CollapseHintContinue()
    {
        if (playerController == null)
        {
            FinishLevel5CollapseDemo();
            return;
        }
        playerController.clearTutorialPauseAutoFall = true;
        InputStatus.SetAll(false);
        StopLevel5ClearPreviewBlink();
        playerController.InterceptBoomChainFinish = OnLevel5CollapseDemoFinished;
        playerController.TriggerSettledLineClear();
    }

    bool OnLevel5CollapseDemoFinished()
    {
        FinishLevel5CollapseDemo();
        if (playerController != null
            && StatusContant.FLAG == 1
            && StatusContant.UPDATEFLAG == 1)
            playerController.go();
        return true;
    }

    void FinishLevel5CollapseDemo()
    {
        level5CollapseDemoRunning = false;
        StopLevel5ClearPreviewBlink();
        if (playerController != null)
        {
            playerController.InterceptBoomChainFinish = null;
            playerController.clearTutorialPauseAutoFall = false;
        }
        InputStatus.SetAll(true);
    }

    void ArmLevel2HeightHint()
    {
        level2HeightHintArmed = false;
        if (!Level2GuidesEnabled || EndlessMode.Active || !ChapterUtil.IsChapter1Level2Only)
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
        if (!Level2GuidesEnabled || !level2HeightHintArmed || level2HeightHintShown)
            return false;
        if (EndlessMode.Active || !ChapterUtil.IsChapter1Level2Only)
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
            "高度达到10，游戏将失败，可优先将方块放置更低处");
        return true;
    }

    void ResumeLevel2AfterHint()
    {
        Level2StageReveal.OnClearChainEnded();
        if (playerController != null)
            playerController.clearTutorialPauseAutoFall = false;
        InputStatus.SetAll(true);
        if (playerController != null
            && StatusContant.FLAG == 1
            && StatusContant.UPDATEFLAG == 1)
            playerController.SpawnNextFallingGroup();
        if (playerController != null)
        {
            TryShowLevel2RotateHint(playerController.CurrentFallAxis());
            TryShowLevel2LookHint(playerController.CurrentFallAxis());
            TryShowLevel2Score150Hint();
        }
    }

    /// <summary>Esc 回首页：关掉引导蒙层 / 提示弹窗，不重开关卡。</summary>
    public static void AbortGuidesForLeave()
    {
        Level2ClearHintUi.Hide();
        Level2KeysIntroUi.Hide();
        Level2PlayGuide.Hide();
        Level1ChallengeOffer.Hide();
        if (MainManager.ile is Level1 level)
            level.AbortGuidesInternal();
    }

    void AbortGuidesInternal()
    {
        if (yindao != null)
            yindao.SetActive(false);
        SetGuideOverlayVisible(false);
        DestroyGoldLaneGuideProxy();
        DestroyLevel4WarehouseGuideProxy();
        StopClearTutorialArrowBlink();
        GameUtils.StopClearPreviewBlink();
        level2ClearHintArmed = false;
        level2HeightHintArmed = false;
        level2HeightHintShown = false;
        ResetLevel2ScoreShapeUnlock();
        level3ZHintArmed = false;
        level3ZHintShown = false;
        level3GoldClearHintArmed = false;
        level3GoldClearHintShown = false;
        level4YHintArmed = false;
        level4YHintShown = false;
        level4WarehouseGuideRunning = false;
        DestroyLevel4WarehouseRuleList();
        level4RecycleHintShown = false;
        level4SkillTabHintShown = false;
        level5GoldClearHintArmed = false;
        level5GoldClearHintShown = false;
        level5CollapseHintShown = false;
        level5CollapseDemoRunning = false;
        level8WideHintShown = false;
        IsClearTutorialRunning = false;
        IsMoveKeyGuideRunning = false;
        IsTutorialFlowActive = false;
        shapeGuideRunning = false;
        scoreFillGuideRunning = false;
        goldScoreGuideRunning = false;
        UsesShortGuideAdvanceClick = false;
        chapter2PressureGuideRunning = false;
        chapter3TimerGuideRunning = false;
        level3GoldLaneGuideRunning = false;
        level3GoldHudGuideRunning = false;
        level2GoldBalanceGuideRunning = false;
        Chapter3TimedClearMode.SetFrozenForGuide(false);
        Chapter3TimerBar.RestoreAfterGuide();
        shapeGuidePhase = ShapeGuidePhase.None;
        postClearKeyGuidePhase = PostClearKeyGuidePhase.None;
        keyGuideRunning = false;
        AwaitingColLineClear = false;
        ColLineClearDone = false;
        LocalizationManager.OnLanguageChanged -= OnClearTutorialLanguageChanged;
        clearTutorialHintKey = null;
        LevelScorePanel.Instance?.RestoreAfterGuide();
        LevelScorePanel.Instance?.RestoreGoldHudAfterGuide();
        LevelScorePanel.Instance?.RestoreGoldBalanceAfterGuide();
        if (guideHighlight != null)
            guideHighlight.ResetMaskColor();
        if (playerController != null)
        {
            playerController.EndShapeGuide();
            playerController.clearTutorialPauseAutoFall = false;
            playerController.InterceptBoomChainFinish = null;
        }
        InputStatus.SetAll(true);
    }

    void gameGo()
    {
        Level2ClearHintUi.Hide();
        Level2KeysIntroUi.Hide();
        Level2PlayGuide.Hide();
        level2ClearHintArmed = false;
        level2HeightHintArmed = false;
        level2HeightHintShown = false;
        ResetLevel2ScoreShapeUnlock();
        level3ZHintArmed = false;
        level3ZHintShown = false;
        level3GoldClearHintArmed = false;
        level3GoldClearHintShown = false;
        level4YHintArmed = false;
        level4YHintShown = false;
        level4WarehouseGuideRunning = false;
        DestroyLevel4WarehouseRuleList();
        level4RecycleHintShown = false;
        level4SkillTabHintShown = false;
        level5GoldClearHintArmed = false;
        level5GoldClearHintShown = false;
        level5CollapseHintShown = false;
        level5CollapseDemoRunning = false;
        level8WideHintShown = false;
        GameUtils.StopClearPreviewBlink();
        StopClearTutorialArrowBlink();
        IsClearTutorialRunning = false;
        IsMoveKeyGuideRunning = false;
        IsTutorialFlowActive = false;
        shapeGuideRunning = false;
        scoreFillGuideRunning = false;
        goldScoreGuideRunning = false;
        UsesShortGuideAdvanceClick = false;
        chapter2PressureGuideRunning = false;
        chapter3TimerGuideRunning = false;
        level3GoldLaneGuideRunning = false;
        level3GoldHudGuideRunning = false;
        level2GoldBalanceGuideRunning = false;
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
            if (ChapterUtil.HidesSettingKeyPanel)
                UIManager.Instance.HideSettingKeyPanel();
            else
                UIManager.Instance.ScheduleSettingKeyExpandAfterStart(2f);
        }
        LevelScorePanel.EnsureVisible();
        LevelScorePanel.Instance?.RestoreAfterGuide();
        LevelScorePanel.Instance?.RestoreGoldHudAfterGuide();
        LevelScorePanel.Instance?.RestoreGoldBalanceAfterGuide();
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

        if (!EndlessMode.Active && RoguelikeMap.ActiveEncounter && RoguelikeMap.IsPhotoCampaign
            && RoguelikeMap.IsFirstEncounter)
            StartCoroutine(CoStartChapter3Intro());
        else if (!EndlessMode.Active && !RoguelikeMap.ActiveEncounter
            && StatusContant.levelIndex == ChapterUtil.Chapter2FirstLevelId)
            StartCoroutine(CoStartChapter3Intro());
        else if (!EndlessMode.Active && RoguelikeMap.ActiveEncounter
            && RoguelikeMap.Campaign == RoguelikeMap.CampaignChapter4
            && RoguelikeMap.IsFirstEncounter)
            StartCoroutine(CoStartChapter3TimerGuide());
        else if (!EndlessMode.Active && !RoguelikeMap.ActiveEncounter
            && StatusContant.levelIndex == ChapterUtil.Chapter3FirstLevelId)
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