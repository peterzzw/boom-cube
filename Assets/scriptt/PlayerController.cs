using System;
using System.Collections;
using System.Collections.Generic;
using UnityEngine.UI;
using System.Linq;
using DG.Tweening;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem;
public class PlayerController : MonoBehaviour
{
    public static PlayerController Instance;
    public GroupedDataSaver.DataGroup tempGroup = new GroupedDataSaver.DataGroup();
    public int lastGroupsIndex = 0;
    public int GroupsIndex = 0;
    private int keyDownFlag = 1;
    float lastWallHitFeedbackTime = -999f;

    public Material newMaterial; // 新材质
    public Material heightPanelmat;
    public List<GroupedDataSaver.DataGroup> allGroups;
    public Material skyboxMaterial;
    public Material TimeStopMaterial;
    public Material staticMaterial;    // 第一章正式材质「普通」
    public Material shakeMaterial;
    public Material dynamicMaterial;   // 类型 B 材质（继续掉）
    public Material doomMaterial;   // 类型 c 材质（继续掉）
    public Material m1Material;   // 类型 c 材质（继续掉）
    public Material collisionMaterial;   // 类型 d 材质（四周碰撞）
    public Material[] blockCycleMaterials = new Material[3];
    private int blockCycleMaterialIndex = -1;
    private Vector3 collPosition;
    public GameObject cubeInstance; // 拖拽预制体到这个变量
    private int autofuckIndex=0;//四周碰撞回调计数
    private int killCount = 0;//一次落下后发生的combe时间
    private Tween fadeTween;
    public GameObject kuangmain; // 拖拽预制体到这个变量
    public GameObject changePanel; // 拖拽预制体到这个变量
    public RulerManage rulerManage;
    public BlockExplosion explosionController;
    public PowerManage powerManage;
    public FlyToUI flyToUI;
    public DrawHighlightLines highlightLines;
    public MusicManager musicManager;
    // GameObject heightLight;
    private float fallTimer = 0f;
    private float yPosition = 0f;
    private int completedCount=0;
    private bool isWarning = false;
    private int shakeNum = 0;
    
    // Start is called before the first frame update
    int combinationY = 17; 
    float eulerAnglesY = 0;
    Transform viewRootTransform;
    Transform viewPitchTransform;
    public const float ViewPitchMin = 0f;
    public const float ViewPitchMax = 80f;
    public const float ViewPitchStep = 20f;
    public const float ViewPitchDefault = 20f;
    Quaternion viewRootInitialRotation;
    Quaternion viewPitchInitialLocalRotation;
    int frameTime = 0;
    // public int StatusContant.moveType =3;
    public int downType = 3;
    public  float down1_speed=0.006f;
    public int yCubeDownFlag = 1;
    public int downCubeType = 2;
    int animationCount = 0;
    int bgIndex = 1;
    public List<GameObject> clonesFront = new List<GameObject>();
    private int clonesFrontType=0;
    private int clonesType=0;
    public List<GameObject> clones = new List<GameObject>();
    public List<GameObject> tsCubes = new List<GameObject>();
    private List<GameObject> Lines = new List<GameObject>();
    public static HashSet<GameObject> AllBlocks = new HashSet<GameObject>();
    public List<GameObject> blocks = new List<GameObject>();
    readonly HashSet<GameObject> cloneSet = new HashSet<GameObject>();
    readonly Dictionary<long, List<float>> landedColYs = new Dictionary<long, List<float>>(128);

    /// <summary>下一组预览块（多排主题色刷色用）。</summary>
    public List<GameObject> PreviewBlocks => clonesFront;

    private List<Vector3> reosXz = new List<Vector3>();
    private Dictionary<Renderer, Color> originalColors = new Dictionary<Renderer, Color>();
    public List<List<Vector3>> randomArray;
    public List<List<Vector3>> randomArrayTemp;
    public int mangDownType=3;
    private int boxIndex=0;
    /// <summary>本关已生成的方块组数（含预览），第五关前三组用来指定田字朝向。</summary>
    int levelSpawnSeq;
    bool hasLastLandedXz;
    float lastLandedX;
    float lastLandedZ;
    bool skipNextLandedXz;
    private int[] elvels = new int[] { 11, 12,21};
    int elvelIndex = -1;
    private bool eventFlag = true;  // 控制是否触发事件
    float maxHegiht=0;
    float lastMaxHegiht=0;
    public GameObject skillPanel;
    public SkillManager selector;
    bool fastDropUsed = false;   // 当前方块是否已经触发过 fastdrop
    bool fastDropHolding = false; // 玩家是否还在按住
    public bool fastDropKeyHeld = false;
    float fastDropPressUnscaledTime = -1f;
    bool fastDropAccelActive = false;
    /// <summary>空格等绑定键：松手也不停，直到落地。</summary>
    bool fastDropSlamUntilLand;
    /// <summary>落地后若仍按住 ↓：忽略直到松手，避免下一块继续加速/误硬落。</summary>
    bool fastDropAwaitRelease;
    int stuckLandingFrames;
    /// <summary>第一关消除教学：暂停自动下落，仅允许快速下落。</summary>
    public bool clearTutorialPauseAutoFall = false;
    /// <summary>形态教学：单组 L 形悬停。</summary>
    public bool shapeGuideActive { get; private set; }

    class ShapeGuideGroup
    {
        public List<GameObject> cubes = new List<GameObject>();
        public List<List<Vector3>> shapeSets;
        public int shapeIndex;
        public Vector3 anchor;
    }

    ShapeGuideGroup activeShapeGuideGroup;
    /// <summary>消除链结束后若返回 true，则跳过 CreateBox（由 Level1 接管下一步）。</summary>
    public System.Func<bool> InterceptBoomChainFinish;
    private bool isDownboom = false;
    private bool isBoomCombe = false;
    /// <summary>多消表现：约 ≥2 排的块数阈值（变色/粒子，不决定崩塌）。</summary>
    const int CollapseMinClearCount = 20;
    /// <summary>单次消除超过两排或两列（≥3）才全局悬空崩塌。</summary>
    const int CollapseMinLinesPerAxis = 3;
    /// <summary>全局悬空扫描开关；局部列下落不受此影响。</summary>
    const bool EnableGlobalBlockCollapse = true;
    public bool IsInClearFallChain => isBoomCombe;

    /// <summary>补给/选技能弹窗真正打开时，场中消除、塌落、连消都停住。排队中不暂停。</summary>
    public static bool IsOverlayClearPaused()
    {
        return HouseSupplyUi.IsOpen
            || SkillPickPageUi.IsVisible
            || HintOverlayAudio.IsHolding
            || MergeOver10Focus.IsHolding
            || Chapter2UpgradeUi.IsOpen;
    }
    private bool isCombed = false;
    private int block3Nums = 0;
    private int block4Nums = 0;
    Vector3 hitPos = new Vector3(0, 5, -45);
    /// <summary>默认机位（与场景 Main Camera local 对齐；开局会再从相机采样）。第九关改用 Level9CameraHome。</summary>
    Vector3 normalPos = new Vector3(0, 6, -50);
    const float Level9CameraHomeY = 4f;
    const float Level9CameraHomeZ = -40f;
    Quaternion normalRot = Quaternion.identity;
    /// <summary>相对常位的推近：Y-1、Z+5，对应 (0,6,-50)→(0,5,-45)。</summary>
    static readonly Vector3 CamClearPunchDelta = new Vector3(0f, -1f, 5f);
    bool cameraHomeCaptured;
    const string CamClearMoveId = "CamClearMove";
    const string CamClearHoldId = "CamClearHold";
    /// <summary>消除推近 / 回位：OutBack 先冲过再回弹，带刹车感。</summary>
    const float CamClearMoveDuration = 0.42f;
    /// <summary>飞分/飞币还没排上时，推近后再等这一小段再判空闲。</summary>
    const float CamClearFlyGraceSeconds = 0.18f;
    const float CamClearReturnDuration = 0.5f;
    const float CamClearOvershoot = 1.45f;
    int camClearEpoch;

    /// <summary>消除回退用的默认机位（开局从相机采样）。</summary>
    public Vector3 CameraHomeLocalPos
    {
        get
        {
            return ResolveCameraHomeLocalPos();
        }
    }

    /// <summary>默认机位朝向（开局从相机采样）。</summary>
    public Quaternion CameraHomeLocalRot
    {
        get
        {
            CaptureCameraHomeIfNeeded();
            return normalRot;
        }
    }
    public Image kill3Bar;
    public Image kill4Bar;
    public Image killtotalBar;
    private int[] killNums = new int[] { 0, 0,0};
    private void Awake()
    {
        Instance = this;
    }
    void Start()
    {
        
        // heightLight = GameObject.FindWithTag("heightLight");
        // if (heightLight != null)
        // {
        //     highlightLines = heightLight.GetComponent<DrawHighlightLines>();
        // }
        // else
        // {
        //     Debug.LogError("找不到名为 'Player' 的物体！");
        // }
        DOTween.SetTweensCapacity(500, 200);
        Application.targetFrameRate = 60;
        initTSCube();
        CacheViewNodes();
        BlockExplosion fx = EnsureExplosionController();
        if (fx != null)
            fx.WarmUp(BlockExplosion.DefaultPoolSize);
    }
    public void reset(){
        EndShapeGuide();
        clearTutorialPauseAutoFall = false;
        SuppressDropUntilKeyRelease();
        InterceptBoomChainFinish = null;
        RestoreCameraHome();
        Chapter2Quad2ClearMove.KillAndSnapHome();
        PlayBlockPool.RecycleAllCubes();
        CubeEvelManager.Instance.RecycleAllCubes();
        // 2. 清空数据列表
        clonesFront.Clear();
        clones.Clear();
        Lines.Clear();
        AllBlocks.Clear();
        blocks.Clear();
        reosXz.Clear();
        GoldLaneRound.Clear();
        HouseSupplyPad.Clear();
        GoldRecycleFace.Clear();
        hasLastLandedXz = false;
        skipNextLandedXz = false;
        boxIndex = 0;
        levelSpawnSeq = 0;
        Level3ZIntro.Reset();
    }

    public void ClearTutorialBlocksOnly()
    {
        PlayBlockPool.RecycleAllCubes();
        CubeEvelManager.Instance.RecycleAllCubes();
        clonesFront.Clear();
        clones.Clear();
        AllBlocks.Clear();
        blocks.Clear();
        reosXz.Clear();
    }

    public GameObject PlaceSettledBlock(Vector3 pos, BlockColorType color)
    {
        GameObject clone = PlayBlockPool.GetCube(pos, Quaternion.identity);
        clone.transform.localScale = Vector3.one;
        AllBlocks.Add(clone);
        blocks.Add(clone);
        if (clone.GetComponent<Cube>() == null)
            clone.AddComponent<Cube>();
        GameUtils.InitializeBlockVisual(clone, color, true);
        HouseSupplyPad.StampLanded(new[] { clone });
        GoldLaneRound.StampLanded(new[] { clone });
        GoldRecycleFace.StampLanded(new[] { clone });
        return clone;
    }

    /// <summary>第二关凑行教学：悬停单格，左键硬落补进缺口。</summary>
    public void BeginSingleGuideCube(Vector3 pos)
    {
        clones.Clear();
        clonesFront.Clear();
        frameTime = 0;
        boxIndex = 0;
        clonesType = 0;
        downCubeType = 1;
        yCubeDownFlag = 1;
        ClearFastDropHoldState();
        isBoomCombe = false;
        isDownboom = false;
        isCombed = false;

        randomArray = new List<List<Vector3>> { new List<Vector3> { Vector3.zero } };
        randomArrayTemp = randomArray;

        GameObject clone = PlayBlockPool.GetCube(pos, Quaternion.identity);
        clone.transform.localScale = Vector3.one;
        AllBlocks.Add(clone);
        blocks.Add(clone);
        clones.Add(clone);
        if (clone.GetComponent<Cube>() == null)
            clone.AddComponent<Cube>();
        GameUtils.InitializeBlockVisual(clone, BlockColorType.Blue, false);
        GameUtils.ShowBlockVisual(clone.transform);
        GameUtils.SetBlockShadowCasting(clone.transform, false);

        StatusContant.GAMESTATUS = 1;
        clearTutorialPauseAutoFall = true;
        updateTS();
    }

    /// <summary>消除教学：在指定位置生成方块组合并悬停，仅 fastdrop 可落。</summary>
    public void BeginClearTutorialFall(Vector3 spawnPos)
    {
        ResetViewRotation();

        List<Vector3> shape = BlockDataX.GetBlockData(BlockType.TYPE_I)[1];

        clones.Clear();
        clonesFront.Clear();
        frameTime = 0;
        boxIndex = 0;
        clonesType = 0;
        downCubeType = 1;
        yCubeDownFlag = 1;
        ClearFastDropHoldState();
        isBoomCombe = false;
        isDownboom = false;
        isCombed = false;

        randomArray = new List<List<Vector3>> { shape };
        randomArrayTemp = randomArray;

        BlockColorType comboColor = BlockColorType.Blue;
        foreach (Vector3 offset in shape)
        {
            Vector3 pos = spawnPos + offset;
            GameObject clone = PlayBlockPool.GetCube(pos, Quaternion.identity);
            clone.transform.localScale = Vector3.one;
            AllBlocks.Add(clone);
            blocks.Add(clone);
            clones.Add(clone);
            if (clone.GetComponent<Cube>() == null)
                clone.AddComponent<Cube>();
            GameUtils.InitializeBlockVisual(clone, comboColor, false);
            GameUtils.ShowBlockVisual(clone.transform);
            GameUtils.SetBlockShadowCasting(clone.transform, false);
        }

        StatusContant.GAMESTATUS = 1;
        clearTutorialPauseAutoFall = true;
        updateTS();
    }

    /// <summary>形态教学：生成单组 L 形并悬停。</summary>
    public void BeginShapeGuideGroup(
        List<List<Vector3>> shapeSets,
        Vector3 anchor,
        BlockColorType color,
        int initialShapeIndex)
    {
        EndShapeGuide();
        if (shapeSets == null || shapeSets.Count == 0)
            return;

        shapeGuideActive = true;
        int shapeIndex = Mathf.Clamp(initialShapeIndex, 0, shapeSets.Count - 1);
        activeShapeGuideGroup = new ShapeGuideGroup
        {
            shapeSets = shapeSets,
            shapeIndex = shapeIndex,
            anchor = anchor
        };

        List<Vector3> shape = shapeSets[shapeIndex];
        for (int i = 0; i < shape.Count; i++)
        {
            GameObject clone = PlayBlockPool.GetCube(anchor + shape[i], Quaternion.identity);
            clone.transform.localScale = Vector3.one;
            AllBlocks.Add(clone);
            if (clone.GetComponent<Cube>() == null)
                clone.AddComponent<Cube>();
            GameUtils.InitializeBlockVisual(clone, color, false);
            GameUtils.ShowBlockVisual(clone.transform);
            GameUtils.SetBlockShadowCasting(clone.transform, false);
            activeShapeGuideGroup.cubes.Add(clone);
        }

        updateTS();
    }

    /// <summary>空格/形态切换：当前组切到下一形态。</summary>
    public void CycleShapeGuideGroup()
    {
        if (!shapeGuideActive || activeShapeGuideGroup == null)
            return;

        ShapeGuideGroup group = activeShapeGuideGroup;
        if (group.shapeSets == null || group.shapeSets.Count == 0 || group.cubes.Count == 0)
            return;

        group.shapeIndex = (group.shapeIndex + 1) % group.shapeSets.Count;
        List<Vector3> shape = group.shapeSets[group.shapeIndex];
        int count = Mathf.Min(group.cubes.Count, shape.Count);
        for (int i = 0; i < count; i++)
        {
            if (group.cubes[i] != null)
                group.cubes[i].transform.position = group.anchor + shape[i];
        }

        if (!Level1.IsMoveKeyGuideRunning)
            MainManager.changeCubeMusic();
        updateTS();
    }

    public void EndShapeGuide()
    {
        shapeGuideActive = false;
        HideTsCube();
        if (activeShapeGuideGroup == null)
            return;

        foreach (GameObject cube in activeShapeGuideGroup.cubes)
        {
            if (cube != null)
                AllBlocks.Remove(cube);
        }
        activeShapeGuideGroup.cubes.Clear();
        activeShapeGuideGroup = null;
        PlayBlockPool.RecycleAllCubes();
    }

    /// <summary>第二步开始前：补全列向底座（含 z=5）与交汇格，保证落块后可凑满 10 格。</summary>
    public void EnsureClearTutorialColBase(int colX, int rowZ, int gapZ, int minZ, int maxZ, int bufferY)
    {
        DOTween.Kill("LandingFallback");
        DOTween.Kill("BoomFallback");
        isBoomCombe = false;
        isDownboom = false;
        isCombed = false;
        reosXz.Clear();

        Vector3 overlap = new Vector3(colX, 0, rowZ);
        Vector3 bufferPos = new Vector3(colX, bufferY, rowZ);
        GameObject overlapBlock = null;
        GameObject bufferBlock = null;

        foreach (GameObject block in blocks)
        {
            if (block == null) continue;
            Vector3 p = block.transform.position;
            int x = Mathf.RoundToInt(p.x);
            int y = Mathf.RoundToInt(p.y);
            int z = Mathf.RoundToInt(p.z);
            if (x == colX && z == rowZ && y == 0)
                overlapBlock = block;
            if (x == colX && z == rowZ && y == bufferY)
                bufferBlock = block;
        }

        if (overlapBlock == null && bufferBlock != null)
        {
            bufferBlock.transform.position = overlap;
            overlapBlock = bufferBlock;
        }

        if (overlapBlock == null)
            overlapBlock = PlaceSettledBlock(overlap, BlockColorType.Yellow);
        else
            overlapBlock.transform.position = overlap;

        if (bufferBlock != null && bufferBlock != overlapBlock)
        {
            blocks.Remove(bufferBlock);
            clones.Remove(bufferBlock);
            PlayBlockPool.ReturnCube(bufferBlock);
        }

        for (int z = minZ; z <= maxZ; z++)
        {
            if (z == gapZ || z == rowZ)
                continue;
            Vector3 pos = new Vector3(colX, 0, z);
            bool exists = false;
            foreach (GameObject block in blocks)
            {
                if (block == null) continue;
                Vector3 p = block.transform.position;
                if (Mathf.RoundToInt(p.x) == colX
                    && Mathf.RoundToInt(p.y) == 0
                    && Mathf.RoundToInt(p.z) == z)
                {
                    exists = true;
                    break;
                }
            }
            if (!exists)
                PlaceSettledBlock(pos, BlockColorType.Yellow);
        }
    }

    void SnapBlocksToGrid()
    {
        foreach (GameObject block in blocks)
        {
            if (block == null) continue;
            Vector3 p = block.transform.position;
            block.transform.position = new Vector3(
                Mathf.Round(p.x), Mathf.Round(p.y), Mathf.Round(p.z));
        }
    }

    public void go(){
        
        MergeOver10Focus.Abort();
        overflowDeductEach = 1;
        // setEvelCubes();
        bool openingAlreadySpread = Level1.ConsumeSpreadOpening() && ChapterUtil.IsChapter1Level7;
        HouseSupplyPad.Begin();
        if (!openingAlreadySpread)
            GoldLaneRound.BeginNewRound();
        GoldRecycleFace.Begin();
        Level8PushWall.SpawnOpeningBlocks();
        PassiveOmniClearFace.StampOpening(blocks);
        PassiveRangeBlastFace.StampOpening(blocks);
        if (!openingAlreadySpread)
            PassiveSkillUtil.StampLevel6Opening(blocks);
        if (!openingAlreadySpread)
            HouseSupplyPad.StampOpeningHouses();
        Level9LinePressure.Refresh(this);
        int obstacles = ChapterUtil.BoardIndestructibleCount;
        if (obstacles > 0)
            GameUtils.MarkChapter2IndestructibleBlocks(blocks, obstacles);
        HouseSupplyPad.StampChapter2Presets();
        GameUtils.StampChapter2ClearHpPresets();
        GameUtils.StampChapter2IndestructiblePresets();
        GameUtils.StampChapter2PassiveBlastPresets();
        GameUtils.StampChapter2OrdinaryFloaters();
        Level9LinePressure.Refresh(this);
        SmartFillFace.BeginRound();
        downCubeType = yCubeDownFlag;
        if (!Level1.IsClearTutorialRunning && !Level1.IsMoveKeyGuideRunning)
            clearTutorialPauseAutoFall = false;
        SuppressDropUntilKeyRelease();
        StatusContant.GAMESTATUS = 1;
        if (PowerUI.Instance != null)
            PowerUI.Instance.EnsureBarVisible();
        AnalyticsManager.Instance?.NotifyLevelStart();
        HighlightRecorder.Begin();
        changePanelHeight();
        if(StatusContant.isAutogenerate==1){
            Autogenerate();
            HoldZoomCamera.RestoreIfAwayFromHome();
        }else{
            CreateBox();
        }
    }

    /// <summary>消除链结束后再开下一组下落件。</summary>
    public void SpawnNextFallingGroup()
    {
        CreateBox();
    }
    void Autogenerate(){
        downCubeType = yCubeDownFlag;
        int index = UnityEngine.Random.Range(0, allGroups.Count);
        
        // GroupsIndex = index;
        var groupObj = allGroups[GroupsIndex];
        BlockType type = (BlockType)System.Enum.Parse(typeof(BlockType), groupObj.blockType);
        lastGroupsIndex = GroupsIndex;
        GroupsIndex = (GroupsIndex + 1) % allGroups.Count;
        
        if(clonesFront.Count>0){
            // Color nextColor = GameUtils.GetRandomBrightColor();
            float activateDrop = EndlessMode.Active ? EndlessMode.PreviewAboveSpawn : 30f;
            foreach(GameObject c in clonesFront){
                c.SetActive(true);
                var cp = c.transform.position;
                cp.y -= activateDrop;
                c.transform.position = cp;
                ViewDepthOcclusion.ClearFromBlock(c.transform);

                Vector3 pos = new Vector3(c.transform.position.x, c.transform.position.y, c.transform.position.z);
                GameUtils.points.Add(pos);
                blocks.Add(c);
                clones.Add(c);
                if (c.GetComponent<Cube>() == null)
                    c.AddComponent<Cube>();
                GameUtils.ShowBlockVisual(c.transform);
                // 对齐场上色；勿强换 staticMaterial（二三章材质会不一致）
                GameUtils.SyncBlockToActivePlayColor(c.transform, this);
                Level8PushWall.OnBlockVisualReady(c);
                GameUtils.SetBlockShadowCasting(c.transform, false);
                
                c.transform.SetParent(null); // 将其设为场景根节点
            }
            Level8PushWall.ContainFalling(clones);
            clonesType=clonesFrontType;
            clonesFront.Clear();
            HighlightRecorder.OnNewPiece();
            randomArray = randomArrayTemp;
            randomArrayTemp = GetRandomFirstArray1(type,groupObj.id);
            var nowArray = PickSpawnRotation(randomArrayTemp);
            if (nowArray != null)
            {
                float previewLift = GetPreviewYLift();
                GameUtils.BeginEndlessScheme2PieceColor();
                foreach (Vector3 vtemp in PrepareSpawnPositions(nowArray, previewLift))
                {
                    // vtemp.x+=-10;
                    // vtemp.z+=5;
                    GameObject clone = PlayBlockPool.GetCube(vtemp, Quaternion.identity);
                    clone.transform.localScale = new Vector3(1f, 1f, 1f);
                    // GameObject clone = Instantiate(original, vtemp, Quaternion.identity);
                    AllBlocks.Add(clone);
                    BlockColorType ColorType = GameUtils.GetRandomType(StatusContant.colorTypes, StatusContant.levelConfig.difficultyObject.paramsData.colorProbabilities);
                    GameUtils.InitializeBlockVisual(clone, ColorType, false);
                    clonesFront.Add(clone);
                    // clone.transform.SetParent(initCube.transform); // 将其设为场景根节点
                }
                GameUtils.EndEndlessScheme2PieceColor();
                setInitCube(nowArray);
            }
        }else{
            randomArrayTemp = GetRandomFirstArray1(type,groupObj.id);
            var nowArray = PickSpawnRotation(randomArrayTemp);
            if (nowArray != null)
            {
                float previewLift = GetPreviewYLift();
                GameUtils.BeginEndlessScheme2PieceColor();
                foreach (Vector3 vtemp in PrepareSpawnPositions(nowArray, previewLift))
                {
                    GameObject clone = PlayBlockPool.GetCube(vtemp, Quaternion.identity);
                    clone.transform.localScale = new Vector3(1f, 1f, 1f);
                    // GameObject clone = Instantiate(original, vtemp, Quaternion.identity);
                    AllBlocks.Add(clone);
                    BlockColorType ColorType = GameUtils.GetRandomType(StatusContant.colorTypes, StatusContant.levelConfig.difficultyObject.paramsData.colorProbabilities);
                    GameUtils.InitializeBlockVisual(clone, ColorType, false);
                    clonesFront.Add(clone);
                    // clone.transform.SetParent(initCube.transform); // 将其设为场景根节点
                }
                GameUtils.EndEndlessScheme2PieceColor();
            }
            Autogenerate();
        }
    }
    void initTSCube(){
        // 直接用场景里调好的 yingzi（或带 tsCube 标签的同节点），不改材质/子物体缩放
        GameObject original = GameObject.Find("yingzi");
        if (original == null)
            original = GameObject.FindWithTag("tsCube");
        if (original == null)
        {
            Debug.LogWarning("[PlayerController] 找不到 yingzi / tsCube，落地预览不可用");
            return;
        }

        for (int i = 0; i < 4; i++)
        {
            GameObject clone = Instantiate(original);
            clone.name = "yingzi_ghost_" + i;
            clone.SetActive(false);
            tsCubes.Add(clone);
        }

        // 模板只用于克隆，避免留在场上参与显示/干扰
        original.SetActive(false);
    }
    int GetWeightedRandom()
    {
        float rand = UnityEngine.Random.value; // 得到一个 0 到 1 之间的随机数

        if (rand < 0.5f)
            return 1; // 50% 概率
        else if (rand < 0.75f)
            return 2; // 25% 概率
        else
            return 3; // 25% 概率
    }
    
    public void main(){
       
        
        // if(elvelIndex==2){
        //     heightLight.SetActive(false);
        //     // RenderSettings.skybox.SetColor("_Tint", new Color(0.3f, 0.2f, 0.7f) * 2f);
        // }
        // CreateBox();
    }
    bool IsBlockInManager(GameObject block)
    {
        return AllBlocks.Contains(block);
    }
    private void setInitCube(List<Vector3> nowArray){
        // GameObject initCube = GameObject.FindWithTag("initCube");
        // for (int i = 0; i < initCube.transform.childCount; i++)
        // {
        //     Vector3 position=nowArray[i];
        //     Transform cube = initCube.transform.GetChild(i);
        //     cube.transform.localPosition = new Vector3(position.x,position.y,position.z);
        //     Transform cubeTransform = cube.transform.Find("Cube");  
        //     cubeTransform.gameObject.AddComponent<Cube>();
        //     Renderer renderer = cubeTransform.GetComponent<Renderer>();
        //     renderer.sortingOrder = 5;
        //     renderer.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.On;
        //     renderer.receiveShadows = true;

        //     if(yCubeDownFlag==1){
        //         renderer.material = staticMaterial;
        //     }else if(yCubeDownFlag==2){
        //         renderer.material = dynamicMaterial;
        //         renderer.material.color = new Color(1,1,1);
        //     }
        // }
    }
    private bool IsSettledBlock(GameObject block)
    {
        return block != null && !cloneSet.Contains(block);
    }

    /// <summary>场上已落地块的最高层（取整 Y；空场为 0）。不含下落件/预览。</summary>
    public int GetSettledMaxLayer()
    {
        int maxLayer = 0;
        bool any = false;
        if (blocks == null) return 0;
        SyncCloneSet();
        for (int i = 0; i < blocks.Count; i++)
        {
            GameObject b = blocks[i];
            if (!IsSettledBlock(b)) continue;
            if (clonesFront != null && clonesFront.Contains(b)) continue;
            any = true;
            int layer = Mathf.RoundToInt(b.transform.position.y);
            if (layer > maxLayer) maxLayer = layer;
        }
        return any ? maxLayer : 0;
    }

    /// <summary>第 8 / 9 关：已落块达到 SidePileOverflowY 收到右边回收堆。</summary>
    static int SidePileOverflowY => ChapterUtil.SidePileOverflowY;
    /// <summary>到顶扣分：连续每次翻倍；中间落地没扣分则下次从 1 再起。</summary>
    int overflowDeductEach = 1;

    private bool checkOver(){
        if (ChapterUtil.UsesOverflowRecycle)
            return false;
        SyncCloneSet();
        foreach (GameObject block in blocks) {
            if (!IsSettledBlock(block))
                continue;
            Vector3 v= block.transform.position;
            if(v.y>9){
                return true;
            }
        }
        return false;
    }

    bool IsSidePileOverflowBlock(GameObject b)
    {
        if (!IsSettledBlock(b))
            return false;
        if (clonesFront != null && clonesFront.Contains(b))
            return false;
        return Mathf.RoundToInt(b.transform.position.y) >= SidePileOverflowY;
    }

    bool HasSidePileOverflow()
    {
        if (!ChapterUtil.UsesOverflowRecycle || blocks == null)
            return false;
        SyncCloneSet();
        for (int i = 0; i < blocks.Count; i++)
        {
            if (IsSidePileOverflowBlock(blocks[i]))
                return true;
        }
        return false;
    }

    bool CullLevel9Overflow()
    {
        if (!ChapterUtil.UsesOverflowRecycle || blocks == null)
            return false;
        SyncCloneSet();
        List<GameObject> over = null;
        for (int i = 0; i < blocks.Count; i++)
        {
            GameObject b = blocks[i];
            if (!IsSidePileOverflowBlock(b))
                continue;
            if (over == null)
                over = new List<GameObject>();
            over.Add(b);
        }
        if (over == null || over.Count == 0)
            return false;

        var deductAt = new List<Vector3>(over.Count);
        for (int i = 0; i < over.Count; i++)
        {
            GameObject b = over[i];
            if (b != null)
                deductAt.Add(GoldLaneRound.VisualCenter(b.transform.position));
            blocks.Remove(b);
            clones.Remove(b);
            AllBlocks.Remove(b);
            EndlessSpecialBlocks.Unregister(b);
            RecycleOverflowToRightPile(b);
        }

        int each = overflowDeductEach < 1 ? 1 : overflowDeductEach;
        int have = Score2Manager.Instance != null ? Score2Manager.Instance.LogicalScore : 0;
        if (have <= 0)
        {
            if (deductAt.Count > 0)
                ScoreDeductFloatFx.PlayAtWorlds(deductAt, each);
            MitBitSfxRuntime.PlayScoreDeduct();
            DoubleOverflowDeduct();
            return FailLevel9("score");
        }

        int remain = have;
        int total = 0;
        var costs = new List<int>(over.Count);
        for (int i = 0; i < over.Count; i++)
        {
            int cost = remain > 0 ? Mathf.Min(each, remain) : 0;
            costs.Add(cost);
            total += cost;
            remain -= cost;
        }
        if (total > 0 && Score2Manager.Instance != null)
            Score2Manager.Instance.AddScore(-total);
        ScoreDeductFloatFx.PlayAtWorlds(deductAt, costs);
        DoubleOverflowDeduct();
        return false;
    }

    void DoubleOverflowDeduct()
    {
        if (overflowDeductEach < 1)
            overflowDeductEach = 1;
        else if (overflowDeductEach <= int.MaxValue / 2)
            overflowDeductEach *= 2;
    }

    bool FailLevel9(string reason)
    {
        if (Level1.IsTutorialFlowActive || Level1.IsClearTutorialRunning || Level1.IsMoveKeyGuideRunning)
            return false;
        if (StatusContant.FLAG == 2 || StatusContant.UPDATEFLAG == 2)
            return true;
        AnalyticsManager.Instance?.SetFailReason(reason);
        MainManager.ile.Defeat();
        return true;
    }

    void RecycleOverflowToRightPile(GameObject b)
    {
        if (b == null)
            return;
        DOTween.Kill(b.transform);
        HouseSupplyPad.ReturnClearedBlock(b);
    }
    private void CreateBox()
    {
        if (Level3RotateUnlock.IsBlocking)
            return;
        // 已通关 / 结算中：禁止再生成下落件，也禁止把 FLAG 改回 1
        if (StatusContant.FLAG == 2 || StatusContant.UPDATEFLAG == 2)
        {
            ClearFastDropHoldState();
            clones?.Clear();
            return;
        }

        if (PowerUI.Instance != null && PowerUI.Instance.isSucssese
            && !LevelClearPass.BlocksScoreVictory
            && LevelGoalUtil.GetTargetScore() <= 0)
        {
            PowerUI.Instance.OnPowerFull();
            return;
        }

        StatusContant.skillStatus=0;
        isDownboom=false;
        isBoomCombe=false;
        isCombed=false;
        if (!Level1.IsClearTutorialRunning && !Level1.IsMoveKeyGuideRunning)
            clearTutorialPauseAutoFall = false;
        DOTween.Kill("LandingFallback");
        DOTween.Kill("RangeBlast");
        rangeBlastAfterLineClear = false;
        passiveBlastRunning = false;
        pendingPassiveOrigins = null;
        pendingPassiveGone = null;
        pendingPassiveOmniOrigins = null;
        pendingPassiveOmniGone = null;
        ClearSkillTriggerQueue();
        skillClearMult = 1;
        skillClearMultLocked = false;
        ClearChainClearResume();
        DOTween.Kill("BlockMerge");
        GameUtils.KillMergeVictimGlow();
        DOTween.Kill("BlockMergePulse");
        DOTween.Kill(OmniClearLineFx.TweenId);
        DOTween.Kill("OmniClearFx");
        DOTween.Kill("ChainClear");
        DOTween.Kill(ChainClearFace.PulseTweenId);
        ChainClearFace.HideRouteHighlight(clones);
        ChainClearFace.HideRouteHighlight(blocks);
        DOTween.Kill(GameUtils.SkillFaceDelayId);
        DOTween.Kill(GameUtils.GoldStampDelayId);
        BlockMergeMagnetSfx.Stop();
        downCubeType =yCubeDownFlag;
        DoubleDropFace.ClearFromBlocks(clones);
        DoubleDropFace.Disarm();
        RangeBlastFace.ClearFromBlocks(clones);
        RangeBlastFace.Disarm();
        PassiveRangeBlastFace.ClearFromBlocks(clones);
        PassiveRangeBlastFace.Disarm();
        PassiveOmniClearFace.ClearFromBlocks(clones);
        PassiveOmniClearFace.Disarm();
        BlockMergeFace.ClearFromBlocks(clones);
        BlockMergeFace.Disarm();
        RangeMergeFace.ClearFromBlocks(clones);
        RangeMergeFace.Disarm();
        OmniClearFace.ClearFromBlocks(clones);
        OmniClearFace.Disarm();
        GlobalCollapseFace.ClearFromBlocks(clones);
        GlobalCollapseFace.Disarm();
        ChainClearFace.ClearFromBlocks(clones);
        ChainClearFace.Disarm();
        SmartFillFace.Disarm();
        OmniClearLineFx.Cancel();
        RangeBlastRangeFx.Cancel();
        frameTime = 0;
        boxIndex = 0;
        shakeNum = 0;
        killCount = 0;
        killNums[0] = 0;
        killNums[1] = 0;
        killNums[2] = 0;
        ResetKillBars();
        ClearFastDropHoldState();
        // ProgressUI.Instance.SetProgress(0);
        // if(!moreCubeobj.isRunning){
        //     setEvelCubes();
        maxfill2();
        changePanelHeight();
        if (CullLevel9Overflow())
            return;
        Level9LinePressure.Refresh(this);
        // }else{
        if(checkOver()){
            if (!(Level1.IsTutorialFlowActive || Level1.IsClearTutorialRunning || Level1.IsMoveKeyGuideRunning))
            {
                AnalyticsManager.Instance?.SetFailReason("height");
                MainManager.ile.Defeat();
                return;
            }
        }
        if (Level9RightPile.IsDepleted)
        {
            if (FailLevel9("pile"))
                return;
        }
        clones.Clear();
        // if(MainManager.ile.checkOver()){
        //     MainManager.ile.Victory();
        // }
        if (StatusContant.isAutogenerate == 0)
            goonCreate();
        else
            Autogenerate();
        HoldZoomCamera.RestoreIfAwayFromHome();

        StatusContant.FLAG = 1;
        StatusContant.UPDATEFLAG = 1;
        if (!Level1.IsClearTutorialRunning && !Level1.IsMoveKeyGuideRunning)
            clearTutorialPauseAutoFall = false;
        Level1.NotifyFallingPieceAxis(clonesType);
        if (clones != null && clones.Count > 0)
            Level9RightPile.NotifyFallingPiece();
        DOVirtual.DelayedCall(.2f, () =>
        {
            if (SceneLightTest.Instance != null)
                SceneLightTest.Instance.autoComtroler();
        });

        if (Level3ZIntro.TryHoldFalling(this))
        {
            StatusContant.GAMESTATUS = 1;
            return;
        }

        if (HouseSupplyUi.TryPresentAfterSpawn())
        {
            StatusContant.GAMESTATUS = 2;
            SuppressDropUntilKeyRelease();
            return;
        }

        StatusContant.GAMESTATUS = 1;

        // fastDropKeyHeld=false;
        // }
        
    }
    void maxfill2()
    {
        block3Nums = 0;
        killNums[0] = 0;
        killNums[1] = 0;
        killNums[2] = 0;

        if (kill3Bar != null)
        {
            kill3Bar.DOKill();
            kill3Bar.transform.DOKill();
            kill3Bar.fillAmount = 0f;
        }
        if (kill4Bar != null)
        {
            kill4Bar.DOKill();
            kill4Bar.transform.DOKill();
            kill4Bar.fillAmount = 0f;
        }
        if (killtotalBar != null)
        {
            killtotalBar.DOKill();
            killtotalBar.transform.DOKill();
            killtotalBar.fillAmount = 0f;
        }

        foreach (var block in blocks)
        {
            if (block == null) continue;
            DOTween.Kill(block);
            block.transform.localScale = Vector3.one;
        }
        RestoreBoardPassiveStamps();
    }
    void maxfill()
    {
        maxfill2();
    }

    void PlayLandingSoundIfNeeded()
    {
        if (Level1.IsMoveKeyGuideRunning)
            return;
        if (!isBoomCombe)
            MainManager.PlayDownMusic1();
    }
    const float CampaignPreviewGap = 25f;
    const float DefaultSpawnY = 25f;
    const float EarlyChapterSpawnY = 20f;
    const float Level9SpawnY = 20f;

    /// <summary>开落高度。第 1–7 关 20，第二章 10×10 与升过 10×10 的平台也是 20，侧堆关 20，其余 25。</summary>
    float GetCampaignSpawnHeight()
    {
        if (EndlessMode.Active)
            return EndlessMode.SpawnHeight;
        if (ChapterUtil.IsChapter1Level9)
            return Level9SpawnY;
        if (Level8PushWall.MatchesLevel7Platform
            || Level8PushWall.UsesChapter2TenBoard
            || ChapterUtil.IsChapter1Level7
            || (StatusContant.levelIndex >= 1 && StatusContant.levelIndex <= ChapterUtil.OpenBoard6LevelId))
            return EarlyChapterSpawnY;
        return DefaultSpawnY;
    }

    /// <summary>预览生成用的 Y 抬高；开落高度再加 25。</summary>
    float GetPreviewYLift() =>
        EndlessMode.Active ? EndlessMode.PreviewYOffset : GetCampaignSpawnHeight() + CampaignPreviewGap;

    void RememberLandedGroupXz()
    {
        if (skipNextLandedXz)
        {
            skipNextLandedXz = false;
            return;
        }
        if (clones == null) return;
        int n = 0;
        float x = 0f;
        float z = 0f;
        for (int i = 0; i < clones.Count; i++)
        {
            GameObject c = clones[i];
            if (c == null) continue;
            Vector3 p = c.transform.position;
            x += p.x;
            z += p.z;
            n++;
        }
        if (n == 0) return;
        hasLastLandedXz = true;
        lastLandedX = x / n;
        lastLandedZ = z / n;
    }

    /// <summary>下一组出生：整组沿前后平移到上一组落地那一排，不压扁侧墙型厚度。</summary>
    Vector3 AlignSpawnFrontBack(Vector3 spawn)
    {
        var pts = new List<Vector3> { spawn };
        AlignSpawnGroupFrontBack(pts);
        return pts[0];
    }

    List<Vector3> PrepareSpawnPositions(IList<Vector3> src, float yLift)
    {
        var pts = new List<Vector3>(src != null ? src.Count : 0);
        if (src == null)
            return pts;
        for (int i = 0; i < src.Count; i++)
        {
            Vector3 p = src[i];
            p.y += yLift;
            pts.Add(p);
        }
        AlignSpawnGroupFrontBack(pts);
        return pts;
    }

    static bool UsesBoardCenterSpawn =>
        !EndlessMode.Active
        && (StatusContant.levelIndex >= ChapterUtil.TeachFlatLevelId
            || ChapterUtil.IsChapter1Level9);

    void AlignSpawnGroupFrontBack(List<Vector3> pts)
    {
        if (pts == null || pts.Count == 0)
            return;
        if (hasLastLandedXz)
            AlignSpawnGroupToLastLandedXz(pts);
        else if (UsesBoardCenterSpawn)
            CenterSpawnGroup(pts);
        else if (ChapterUtil.IsChapter1Level2)
        {
            if (!TryGetCameraPlanarAxes(out Vector3 front, out _))
            {
                ClampSpawnGroupToPlatform(pts);
                return;
            }
            float targetFront = GetBoardFrontmostCoord(front);
            float sum = 0f;
            for (int i = 0; i < pts.Count; i++)
                sum += Vector3.Dot(new Vector3(pts[i].x, 0f, pts[i].z), front);
            float delta = targetFront - sum / pts.Count;
            Vector3 shift = front * Mathf.RoundToInt(delta);
            for (int i = 0; i < pts.Count; i++)
            {
                Vector3 p = pts[i] + shift;
                p.x = Mathf.Round(p.x);
                p.z = Mathf.Round(p.z);
                pts[i] = p;
            }
        }
        ClampSpawnGroupToPlatform(pts);
    }

    void AlignSpawnGroupToLastLandedXz(List<Vector3> pts)
    {
        float sx = 0f;
        float sz = 0f;
        for (int i = 0; i < pts.Count; i++)
        {
            sx += pts[i].x;
            sz += pts[i].z;
        }
        float inv = 1f / pts.Count;
        int dx = Mathf.RoundToInt(lastLandedX - sx * inv);
        int dz = Mathf.RoundToInt(lastLandedZ - sz * inv);
        for (int i = 0; i < pts.Count; i++)
        {
            Vector3 p = pts[i];
            p.x = Mathf.Round(p.x) + dx;
            p.z = Mathf.Round(p.z) + dz;
            pts[i] = p;
        }
    }

    /// <summary>无上一组落地时：整组放到平台中心。</summary>
    static void CenterSpawnGroup(List<Vector3> pts)
    {
        float sx = 0f;
        float sz = 0f;
        for (int i = 0; i < pts.Count; i++)
        {
            sx += pts[i].x;
            sz += pts[i].z;
        }
        float inv = 1f / pts.Count;
        int dx = Mathf.RoundToInt(0.5f - sx * inv);
        int dz = Mathf.RoundToInt(0.5f - sz * inv);
        for (int i = 0; i < pts.Count; i++)
        {
            Vector3 p = pts[i];
            p.x = Mathf.Round(p.x) + dx;
            p.z = Mathf.Round(p.z) + dz;
            pts[i] = p;
        }
    }

    /// <summary>整组只做整格平移，把探出平台的部分推回来。</summary>
    static void ClampSpawnGroupToPlatform(List<Vector3> pts)
    {
        Vector3 kick = GetBoundsKick(Vector3.zero, pts);
        if (kick.sqrMagnitude < 0.01f)
            return;
        for (int i = 0; i < pts.Count; i++)
            pts[i] += kick;
    }

    Vector3 AlignSpawnToFrontRow(Vector3 spawn)
    {
        if (!TryGetCameraPlanarAxes(out Vector3 front, out Vector3 right))
            return spawn;
        float frontCoord = GetBoardFrontmostCoord(front);
        float rightCoord = Vector3.Dot(new Vector3(spawn.x, 0f, spawn.z), right);
        Vector3 xz = front * frontCoord + right * rightCoord;
        spawn.x = Mathf.Round(xz.x);
        spawn.z = Mathf.Round(xz.z);
        return spawn;
    }

    /// <summary>第 2 关解锁某一排：把当前下落件挪到那一排；本次落地不改下次出生默认排。</summary>
    public void SnapFallingPieceToSecondRow()
    {
        SnapFallingPieceToRow(1, false);
    }

    public void SnapFallingPieceToRow(int rowFromFront, bool rememberAsDefault = false)
    {
        if (!ChapterUtil.IsChapter1Level2)
            return;
        if (rowFromFront < 0)
            return;
        if (clones == null || clones.Count == 0)
        {
            if (rememberAsDefault)
                RememberSpawnRowFromFront(rowFromFront);
            return;
        }
        if (!TryGetCameraPlanarAxes(out Vector3 front, out _))
            return;

        float target = GetBoardFrontmostCoord(front) + rowFromFront;
        float minFront = float.PositiveInfinity;
        for (int i = 0; i < clones.Count; i++)
        {
            GameObject c = clones[i];
            if (c == null) continue;
            Vector3 p = c.transform.position;
            minFront = Mathf.Min(minFront, Vector3.Dot(new Vector3(p.x, 0f, p.z), front));
        }
        if (float.IsPositiveInfinity(minFront))
            return;

        Vector3 delta = front * (target - minFront);
        delta.x = Mathf.Round(delta.x);
        delta.y = 0f;
        delta.z = Mathf.Round(delta.z);
        if (delta.sqrMagnitude >= 0.01f && checkMove(delta))
        {
            for (int i = 0; i < clones.Count; i++)
            {
                GameObject c = clones[i];
                if (c == null) continue;
                c.transform.position += delta;
            }
            Level8PushWall.ContainFalling(clones);
            updateTS();
        }
        skipNextLandedXz = !rememberAsDefault;
        if (rememberAsDefault)
        {
            RememberLandedGroupXz();
            RememberSpawnRowFromFront(rowFromFront);
        }
    }

    void RememberSpawnRowFromFront(int rowFromFront)
    {
        if (!TryGetCameraPlanarAxes(out Vector3 front, out Vector3 right))
            return;
        float frontCoord = GetBoardFrontmostCoord(front) + Mathf.Max(0, rowFromFront);
        Vector3 p = front * frontCoord;
        hasLastLandedXz = true;
        lastLandedX = Mathf.Round(p.x);
        lastLandedZ = Mathf.Round(p.z);
        skipNextLandedXz = false;
    }

    static float GetBoardFrontmostCoord(Vector3 front)
    {
        int min = Level8PushWall.DefaultWallMin;
        int max = Level8PushWall.DefaultWallMax;
        Camera cam = Camera.main;
        Vector3 origin = cam != null ? cam.transform.position : Vector3.zero;
        float bestDepth = float.PositiveInfinity;
        float bestCoord = 0f;
        for (int x = min; x <= max; x++)
        {
            for (int z = min; z <= max; z++)
            {
                Vector3 p = new Vector3(x, 0f, z);
                Vector3 planar = new Vector3(p.x - origin.x, 0f, p.z - origin.z);
                float depth = Vector3.Dot(planar, front);
                if (depth >= bestDepth)
                    continue;
                bestDepth = depth;
                bestCoord = Vector3.Dot(p, front);
            }
        }
        return bestCoord;
    }

    static bool TryGetCameraPlanarAxes(out Vector3 front, out Vector3 right)
    {
        front = Vector3.forward;
        right = Vector3.right;
        Camera cam = Camera.main;
        if (cam == null)
            return false;
        front = cam.transform.forward;
        front.y = 0f;
        if (front.sqrMagnitude < 0.0001f)
            return false;
        front.Normalize();
        right = Vector3.Cross(Vector3.up, front);
        if (right.sqrMagnitude < 0.0001f)
            return false;
        right.Normalize();
        return true;
    }

    /// <summary>从预览落到开落高度的下移量。</summary>
    float GetActivateYDrop()
    {
        if (EndlessMode.Active)
            return EndlessMode.PreviewAboveSpawn;
        if (StatusContant.levelIndex > 50)
            return 35f;
        return CampaignPreviewGap;
    }

    public int CurrentFallAxis() => clonesType;

    void ReplaceFrontPreviewIfLevel3Axis()
    {
        if (!ChapterUtil.IsChapter1Level3 || !Level3RotateUnlock.Unlocked)
            return;
        if (!Level3RotateUnlock.TryGetSpawn(out int axis, out _))
            return;
        if (clonesFront.Count == 0 || clonesFrontType == axis)
            return;

        for (int i = 0; i < clonesFront.Count; i++)
        {
            GameObject c = clonesFront[i];
            if (c == null) continue;
            AllBlocks.Remove(c);
            PlayBlockPool.ReturnCube(c);
        }
        clonesFront.Clear();

        randomArrayTemp = GetRandomFirstArray();
        var nowArray = PickSpawnRotation(randomArrayTemp);
        if (nowArray == null)
            return;

        float previewLift = GetPreviewYLift();
        GameUtils.BeginEndlessScheme2PieceColor();
        foreach (Vector3 vtemp in PrepareSpawnPositions(nowArray, previewLift))
        {
            GameObject clone = PlayBlockPool.GetCube(vtemp, Quaternion.identity);
            clone.transform.localScale = Vector3.one;
            AllBlocks.Add(clone);
            BlockColorType ColorType = GameUtils.GetRandomType(
                StatusContant.colorTypes,
                StatusContant.levelConfig.difficultyObject.paramsData.colorProbabilities);
            GameUtils.InitializeBlockVisual(clone, ColorType, false);
            clonesFront.Add(clone);
        }
        GameUtils.EndEndlessScheme2PieceColor();
        setInitCube(nowArray);
    }

    void ReplaceFrontPreviewIfLevel2Forced()
    {
        if (!Level1.HasLevel2ForcedFallAxis())
            return;

        for (int i = 0; i < clonesFront.Count; i++)
        {
            GameObject c = clonesFront[i];
            if (c == null) continue;
            AllBlocks.Remove(c);
            PlayBlockPool.ReturnCube(c);
        }
        clonesFront.Clear();

        randomArrayTemp = GetRandomFirstArray();
        var nowArray = PickSpawnRotation(randomArrayTemp);
        if (nowArray == null)
            return;

        float previewLift = GetPreviewYLift();
        GameUtils.BeginEndlessScheme2PieceColor();
        foreach (Vector3 vtemp in PrepareSpawnPositions(nowArray, previewLift))
        {
            GameObject clone = PlayBlockPool.GetCube(vtemp, Quaternion.identity);
            clone.transform.localScale = Vector3.one;
            AllBlocks.Add(clone);
            BlockColorType ColorType = GameUtils.GetRandomType(
                StatusContant.colorTypes,
                StatusContant.levelConfig.difficultyObject.paramsData.colorProbabilities);
            GameUtils.InitializeBlockVisual(clone, ColorType, false);
            clonesFront.Add(clone);
        }
        GameUtils.EndEndlessScheme2PieceColor();
        setInitCube(nowArray);
    }

    void  goonCreate(){
        ReplaceFrontPreviewIfLevel3Axis();
        ReplaceFrontPreviewIfLevel2Forced();
        if(clonesFront.Count>0){
            // Color nextColor = GameUtils.GetRandomBrightColor();
            float activateDrop = GetActivateYDrop();
            foreach(GameObject c in clonesFront){
                c.SetActive(true);
                var cp = c.transform.position;
                cp.y -= activateDrop;
                c.transform.position = cp;
                ViewDepthOcclusion.ClearFromBlock(c.transform);

                Vector3 pos = new Vector3(c.transform.position.x, c.transform.position.y, c.transform.position.z);
                GameUtils.points.Add(pos);
                blocks.Add(c);
                clones.Add(c);
                if (c.GetComponent<Cube>() == null)
                    c.AddComponent<Cube>();
                GameUtils.ShowBlockVisual(c.transform);
                // 预览生成时的色可能已落后于场上主题色，激活下落前强制对齐
                GameUtils.SyncBlockToActivePlayColor(c.transform, this);
                Level8PushWall.OnBlockVisualReady(c);
                GameUtils.SetBlockShadowCasting(c.transform, false);

                c.transform.SetParent(null); // 将其设为场景根节点
            }
            Level8PushWall.ContainFalling(clones);
            clonesType=clonesFrontType;
            clonesFront.Clear();
            HighlightRecorder.OnNewPiece();
            randomArray = randomArrayTemp;
            randomArrayTemp = GetRandomFirstArray();
            var nowArray = PickSpawnRotation(randomArrayTemp);
            if (nowArray != null)
            {
                float previewLift = GetPreviewYLift();
                GameUtils.BeginEndlessScheme2PieceColor();
                foreach (Vector3 vtemp in PrepareSpawnPositions(nowArray, previewLift))
                {
                    // vtemp.x+=-10;
                    // vtemp.z+=5;
                    GameObject clone = PlayBlockPool.GetCube(vtemp, Quaternion.identity);
                    
                    
                    clone.transform.localScale = new Vector3(1f, 1f, 1f);
                    // GameObject clone = Instantiate(original, vtemp, Quaternion.identity);
                    AllBlocks.Add(clone);
                    // Transform cubeTransform = clone.transform.Find("Cube");  
                    // Renderer renderer = cubeTransform.GetComponent<Renderer>();
                    // renderer.sortingOrder = 5;
                    // renderer.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
                    // renderer.receiveShadows = false;

                    BlockColorType ColorType = GameUtils.GetRandomType(StatusContant.colorTypes, StatusContant.levelConfig.difficultyObject.paramsData.colorProbabilities);
                    GameUtils.InitializeBlockVisual(clone, ColorType, false);

                    clonesFront.Add(clone);
                    // clone.transform.SetParent(initCube.transform); // 将其设为场景根节点
                }
                GameUtils.EndEndlessScheme2PieceColor();
                setInitCube(nowArray);
            }
        }else{
            randomArrayTemp = GetRandomFirstArray();
            var nowArray = PickSpawnRotation(randomArrayTemp);
            if (nowArray != null)
            {
                float previewLift = GetPreviewYLift();
                GameUtils.BeginEndlessScheme2PieceColor();
                foreach (Vector3 vtemp in PrepareSpawnPositions(nowArray, previewLift))
                {
                    GameObject clone = PlayBlockPool.GetCube(vtemp, Quaternion.identity);
                   
                    clone.transform.localScale = new Vector3(1f, 1f, 1f);
                    // GameObject clone = Instantiate(original, vtemp, Quaternion.identity);
                    AllBlocks.Add(clone);
                    BlockColorType ColorType = GameUtils.GetRandomType(StatusContant.colorTypes, StatusContant.levelConfig.difficultyObject.paramsData.colorProbabilities);
                    GameUtils.InitializeBlockVisual(clone, ColorType, false);
                    clonesFront.Add(clone);
                    // clone.transform.SetParent(initCube.transform); // 将其设为场景根节点
                }
                GameUtils.EndEndlessScheme2PieceColor();
            }
            goonCreate();
        }
    }
    public bool CurrentFallingHasSkill()
    {
        return ResolveArmedSkill() >= 0;
    }

    /// <summary>卸下当前下落件上的技能，交回选择栏。没有正在用的技能时返回 false。</summary>
    public bool TryReleaseArmedSkill(out int skillIndex)
    {
        skillIndex = ResolveArmedSkill();
        if (skillIndex < 0)
            return false;
        ClearFallingSkill();
        return true;
    }

    int ResolveArmedSkill()
    {
        if (DoubleDropFace.Armed || downCubeType == 3) return 0;
        if (RangeBlastFace.Armed || downCubeType == 4) return 1;
        if (BlockMergeFace.Armed || downCubeType == 6) return 2;
        if (OmniClearFace.Armed || downCubeType == 7) return 3;
        if (RangeMergeFace.Armed || downCubeType == 8) return 4;
        if (GlobalCollapseFace.Armed || downCubeType == 9) return 5;
        if (SmartFillFace.Armed || downCubeType == 10) return SmartFillFace.SkillIndex;
        if (PassiveRangeBlastFace.Armed || downCubeType == 11) return PassiveRangeBlastFace.SkillIndex;
        if (PassiveOmniClearFace.Armed || downCubeType == 12) return PassiveOmniClearFace.SkillIndex;
        if (ChainClearFace.Armed || downCubeType == 16) return 12;
        return -1;
    }

    void ClearFallingSkill()
    {
        DoubleDropFace.ClearFromBlocks(clones);
        DoubleDropFace.Disarm();
        RangeBlastFace.ClearFromBlocks(clones);
        RangeBlastFace.Disarm();
        PassiveRangeBlastFace.ClearFromBlocks(clones);
        PassiveRangeBlastFace.Disarm();
        PassiveOmniClearFace.ClearFromBlocks(clones);
        PassiveOmniClearFace.Disarm();
        BlockMergeFace.ClearFromBlocks(clones);
        BlockMergeFace.Disarm();
        RangeMergeFace.ClearFromBlocks(clones);
        RangeMergeFace.Disarm();
        OmniClearFace.ClearFromBlocks(clones);
        OmniClearFace.Disarm();
        GlobalCollapseFace.ClearFromBlocks(clones);
        GlobalCollapseFace.Disarm();
        ChainClearFace.ClearFromBlocks(clones);
        ChainClearFace.Disarm();
        SmartFillFace.Disarm();
        if (clones != null)
        {
            for (int i = 0; i < clones.Count; i++)
                SkillMarkArt.ClearFromBlock(clones[i]);
        }
        downCubeType = yCubeDownFlag;
    }

    public void ApplySkillFromLoadout(int skillIndex)
    {
        if (skillIndex == 0)
            changeDoingCubeType(3);
        else if (skillIndex == 1)
            changeDoingCubeType(4);
        else if (skillIndex == 2)
            changeDoingCubeType(6);
        else if (skillIndex == 3)
            changeDoingCubeType(7);
        else if (skillIndex == 4)
            changeDoingCubeType(8);
        else if (skillIndex == 5)
            changeDoingCubeType(9);
        else if (skillIndex == 6)
            changeDoingCubeType(10);
        else if (skillIndex == 7)
            changeDoingCubeType(11);
        else if (skillIndex == 8)
            changeDoingCubeType(12);
        else if (skillIndex == 12)
            changeDoingCubeType(16);
    }

    public void BeginSmartFill()
    {
        downCubeType = 10;
        SmartFillFace.Play(this);
    }

    public void FinishSmartFillLanding()
    {
        HighlightRecorder.OnPieceLanded();
        HouseSupplyPad.StampLanded(clones);
        GoldLaneRound.StampLanded(clones);
        GoldRecycleFace.StampLanded(clones);
        RememberLandedGroupXz();
        GameUtils.ApplyLandingBounceFromScore(this);
        EnableLandedBlockShadows();
        ScheduleLandingFallback();
        FinishLanding();
    }

    public void changeDoingCubeType(int type){
        downCubeType=type;
        if (type == 3)
        {
            DoubleDropFace.Arm(clones);
            return;
        }
        if (type == 4)
        {
            RangeBlastFace.Arm(clones);
            return;
        }
        if (type == 6)
        {
            BlockMergeFace.Arm(clones);
            return;
        }
        if (type == 7)
        {
            OmniClearFace.Arm(clones);
            return;
        }
        if (type == 8)
        {
            RangeMergeFace.Arm(clones);
            return;
        }
        if (type == 9)
        {
            GlobalCollapseFace.Arm(clones);
            return;
        }
        if (type == 10)
        {
            downCubeType = 10;
            SmartFillFace.Arm(this);
            return;
        }
        if (type == 11)
        {
            PassiveRangeBlastFace.Arm(clones);
            return;
        }
        if (type == 12)
        {
            PassiveOmniClearFace.Arm(clones);
            return;
        }
        if (type == 16)
        {
            ChainClearFace.Arm(clones);
            return;
        }
        if (clones == null || clones.Count == 0)
            return;
        Vector3 currentP = clones[0].transform.position;
        foreach (GameObject clone in clones)
        {
            if (clone != null)
            {
                if(type==4){
                    randomArray = GameUtils.cubeCombox();
                    GameUtils.SetBlockVisualMaterial(clone.transform, collisionMaterial);
                    Sequence sequence = DOTween.Sequence();
                    sequence.Append(
                        clone.transform.DOMove(currentP,  0.3f)
                        .SetEase(Ease.OutQuad)
                        .OnStart(() => Debug.Log("开始向上移动")) // 调试信息
                    );
                }
            }
        }
    }
    public void changeDoomCubeType()
    {
        foreach (GameObject c in clonesFront)
        {
            c.SetActive(true);
            if (yCubeDownFlag == 1)
                GameUtils.SetBlockVisualMaterial(c.transform, staticMaterial);
            else if (yCubeDownFlag == 2)
                GameUtils.SetBlockVisualMaterial(c.transform, dynamicMaterial);
            else if (yCubeDownFlag == 3)
                GameUtils.SetBlockVisualMaterial(c.transform, doomMaterial);
            c.transform.SetParent(null); // 将其设为场景根节点
        }
        GameObject initCube = GameObject.FindWithTag("initCube");
        for (int i = 0; i < initCube.transform.childCount; i++)
        {
            Transform cube = initCube.transform.GetChild(i);
            if (yCubeDownFlag == 1)
                GameUtils.SetBlockVisualMaterial(cube, staticMaterial);
            else if (yCubeDownFlag == 2)
                GameUtils.SetBlockVisualMaterial(cube, dynamicMaterial);
        }
        // foreach(GameObject tsCube in tsCubes){
        //     Transform cubeTransform = tsCube.transform.Find("Cube");  
        //     cubeTransform.gameObject.AddComponent<Cube>();
        //     Renderer renderer = cubeTransform.GetComponent<Renderer>();
        //     if(yCubeDownFlag==1){
        //         renderer.material = staticMaterial;
        //         // renderer.material.color = new Color(.3f,.3f,0);
        //     }else if(yCubeDownFlag==2){
        //         renderer.material = dynamicMaterial;
        //         // renderer.material.color = new Color(1,1,1);
        //     }
        // } 
    }
    List<List<Vector3>> GetRandomFirstArray1(BlockType type,int index)
    {
        
        // 随机获取方块类型
        BlockType randomType = type;

        // ✅ 通过 BlockData 的静态方法获取
        // List<List<Vector3>> blockList = BlockDataX.GetBlockData(randomType);
        // System.Random random = new System.Random();
        int indx= index;
        clonesFrontType= indx;
        if(indx == 0){
            yCubeDownFlag=2;
            return BlockDataY.GetBlockData(randomType);
        }else if(indx==1){
            yCubeDownFlag=1;
            return BlockDataX.GetBlockData(randomType);
        }else{
            yCubeDownFlag=1;
            return BlockDataZ.GetBlockData(randomType);
        } 
    }
    List<List<Vector3>> GetRandomFirstArray()
    {
        BlockType[] types = { BlockType.TYPE_L, BlockType.TYPE_T, BlockType.TYPE_Z, BlockType.TYPE_I, BlockType.TYPE_O };
        System.Random random = new System.Random();
        BlockType randomType = types[random.Next(types.Length)];
        if (Level3ZIntro.TryForceNext(out int zIntroAxis, out BlockType zIntroType))
        {
            randomType = zIntroType;
            levelSpawnSeq++;
            clonesFrontType = zIntroAxis;
            tempGroup.id = zIntroAxis;
            tempGroup.blockType = randomType.ToString();
            yCubeDownFlag = 1;
            if (zIntroAxis == 1)
                return BlockDataY.GetBlockData(randomType);
            if (zIntroAxis == 2)
                return BlockDataX.GetBlockData(randomType);
            return BlockDataZ.GetBlockData(randomType);
        }

        float[] ints;
        if (EndlessMode.Active)
        {
            int maxLayer = GetSettledMaxLayer();
            ints = EndlessMode.GetShapeProbabilityByHeight(maxLayer);
        }
        else
        {
            ints = StatusContant.levelConfig?.difficultyObject?.paramsData?.shapeProbability;
            if (ints == null || ints.Length < 3)
                ints = ChapterUtil.IsChapter3 ? new float[] { 0f, 1f, 1f } : new float[] { 1f, 1f, 1f };
        }
        int indx;
        if (Level3RotateUnlock.TryGetSpawn(out int level3Axis, out float[] level3Weights))
        {
            ints = level3Weights;
            indx = level3Axis > 0
                ? level3Axis
                : GameUtils.GetRandom123(level3Weights[0], level3Weights[1], level3Weights[2]);
        }
        else if (Level4Spawn.TryGetSpawn(out int level4Axis, out float[] level4Weights))
        {
            ints = level4Weights;
            indx = level4Axis > 0
                ? level4Axis
                : GameUtils.GetRandom123(level4Weights[0], level4Weights[1], level4Weights[2]);
        }
        else if (Level1.TryGetLevel2Spawn(out int forcedAxis, out float[] level2Weights))
        {
            ints = level2Weights;
            indx = forcedAxis > 0
                ? forcedAxis
                : GameUtils.GetRandom123(level2Weights[0], level2Weights[1], level2Weights[2]);
        }
        else
        {
            indx = GameUtils.GetRandom123(ints[0], ints[1], ints[2]);
        }

        levelSpawnSeq++;

        clonesFrontType = indx;
        tempGroup.id = indx;
        tempGroup.blockType = randomType.ToString();
        yCubeDownFlag = 1;
        if (indx == 1)
            return BlockDataY.GetBlockData(randomType);
        if (indx == 2)
            return BlockDataX.GetBlockData(randomType);
        return BlockDataZ.GetBlockData(randomType);
    }

    List<Vector3> PickSpawnRotation(List<List<Vector3>> sets)
    {
        if (sets == null || sets.Count == 0)
            return null;
        int i = boxIndex;
        if (i < 0 || i >= sets.Count)
            i = 0;
        return sets[i];
    }
    void CycleFallingShape(int dir)
    {
        if (randomArray == null || randomArray.Count == 0)
            return;
        int n = randomArray.Count;
        boxIndex = ((boxIndex + dir) % n + n) % n;
        changeCube(dir);
    }

    void changeCube(int revertDir)
    {
        if (randomArray == null || randomArray.Count == 0)
            return;
        if (clones == null || clones.Count == 0)
            return;
        if (boxIndex < 0 || boxIndex >= randomArray.Count)
            boxIndex = 0;
        var tempPs = randomArray[boxIndex];
        if (tempPs == null || tempPs.Count == 0 || clones.Count < tempPs.Count)
            return;
        var fp = clones[0].transform.position;
        var offsets = new List<Vector3>(tempPs.Count);
        offsets.Add(Vector3.zero);
        for (int i = 1; i < tempPs.Count; i++)
            offsets.Add(new Vector3(tempPs[i].x, tempPs[i].y, tempPs[i].z));

        if (!TryResolveTransform(fp, offsets, out List<Vector3> dest))
        {
            int n = randomArray.Count;
            boxIndex = ((boxIndex - revertDir) % n + n) % n;
            FlashRed();
            return;
        }
        for (int i = 0; i < dest.Count; i++)
        {
            Vector3 p = dest[i];
            clones[i].transform.position = new Vector3(Mathf.Round(p.x), p.y, Mathf.Round(p.z));
        }
        Level8PushWall.ContainFalling(clones);
        if (!Level1.IsMoveKeyGuideRunning)
            MainManager.changeCubeMusic();
        AnalyticsManager.Instance?.CountRotate();
    }

    /// <summary>
    /// 变换后若贴墙/出界，把整组挪到不碰撞的位置再落形。
    /// </summary>
    bool TryResolveTransform(Vector3 pivot, List<Vector3> offsets, out List<Vector3> dest)
    {
        dest = null;
        RebuildLandedColumns();
        Vector3 wallKick = GetBoundsKick(pivot, offsets);
        var kicks = new List<Vector3>(24);
        AddKick(kicks, Vector3.zero);
        AddKick(kicks, wallKick);
        int[] d = { 1, -1, 2, -2, 3, -3 };
        for (int i = 0; i < d.Length; i++)
        {
            AddKick(kicks, wallKick + new Vector3(d[i], 0f, 0f));
            AddKick(kicks, wallKick + new Vector3(0f, 0f, d[i]));
        }
        int[] one = { 1, -1 };
        for (int i = 0; i < one.Length; i++)
            for (int j = 0; j < one.Length; j++)
                AddKick(kicks, wallKick + new Vector3(one[i], 0f, one[j]));
        AddKick(kicks, wallKick + Vector3.up);
        AddKick(kicks, wallKick + new Vector3(0f, 2f, 0f));

        for (int k = 0; k < kicks.Count; k++)
        {
            Vector3 kick = kicks[k];
            var trial = new List<Vector3>(offsets.Count);
            bool ok = true;
            for (int i = 0; i < offsets.Count; i++)
            {
                Vector3 p = pivot + offsets[i] + kick;
                if (!IsTransformCellValid(p))
                {
                    ok = false;
                    break;
                }
                trial.Add(p);
            }
            if (!ok) continue;
            if (!Level8PushWall.AllowsFallingCells(trial))
                continue;
            dest = trial;
            return true;
        }
        return false;
    }

    static void AddKick(List<Vector3> kicks, Vector3 kick)
    {
        kick = new Vector3(Mathf.Round(kick.x), Mathf.Round(kick.y), Mathf.Round(kick.z));
        for (int i = 0; i < kicks.Count; i++)
        {
            if (kicks[i] == kick)
                return;
        }
        kicks.Add(kick);
    }

    static Vector3 GetBoundsKick(Vector3 pivot, List<Vector3> offsets)
    {
        int minX = int.MaxValue, maxX = int.MinValue;
        int minZ = int.MaxValue, maxZ = int.MinValue;
        int minY = int.MaxValue;
        for (int i = 0; i < offsets.Count; i++)
        {
            Vector3 p = pivot + offsets[i];
            int x = Mathf.RoundToInt(p.x);
            int y = Mathf.RoundToInt(p.y);
            int z = Mathf.RoundToInt(p.z);
            if (x < minX) minX = x;
            if (x > maxX) maxX = x;
            if (z < minZ) minZ = z;
            if (z > maxZ) maxZ = z;
            if (y < minY) minY = y;
        }
        int kx = 0, ky = 0, kz = 0;
        Level8PushWall.GetMoveBounds(out int boundMinX, out int boundMaxX, out int boundMinZ, out int boundMaxZ);
        if (minX < boundMinX) kx = boundMinX - minX;
        else if (maxX > boundMaxX) kx = boundMaxX - maxX;
        if (minZ < boundMinZ) kz = boundMinZ - minZ;
        else if (maxZ > boundMaxZ) kz = boundMaxZ - maxZ;
        if (minY < 0) ky = -minY;
        return new Vector3(kx, ky, kz);
    }

    bool IsTransformCellValid(Vector3 trs)
    {
        int x = Mathf.RoundToInt(trs.x);
        int y = Mathf.RoundToInt(trs.y);
        int z = Mathf.RoundToInt(trs.z);
        if (!Level8PushWall.IsInsideMoveBounds(x, z))
            return false;
        if (y < 0)
            return false;
        foreach (GameObject block in blocks)
        {
            if (block == null || clones.Contains(block))
                continue;
            Vector3 bp = block.transform.position;
            if (Mathf.RoundToInt(bp.x) == x
                && Mathf.RoundToInt(bp.z) == z
                && Mathf.Abs(trs.y - bp.y) < 1f)
                return false;
        }
        return true;
    }
    // Update is called once per frame
    void setAngles(){
        CacheViewNodes();
        if (viewRootTransform != null)
            eulerAnglesY = viewRootTransform.eulerAngles.y;
    }

    /// <summary>与按右旋转键相同：平台绕竖直轴转 -90°。</summary>
    public void RotateViewRight(System.Action onDone = null)
    {
        CacheViewNodes();
        if (viewRootTransform == null)
        {
            onDone?.Invoke();
            return;
        }
        eventFlag = false;
        DOTween.Kill(viewRootTransform);
        Quaternion originalRot = viewRootTransform.rotation;
        Quaternion targetRotation = originalRot * Quaternion.Euler(0, -90, 0);
        viewRootTransform.DORotateQuaternion(targetRotation, 0.2f)
            .OnComplete(() =>
            {
                eventFlag = true;
                setAngles();
                onDone?.Invoke();
            });
    }

    void CacheViewNodes()
    {
        if (viewRootTransform != null)
            return;

        GameObject targetObject = GameObject.FindWithTag("cMain");
        if (targetObject == null)
            return;

        viewRootTransform = targetObject.transform;
        viewRootInitialRotation = viewRootTransform.rotation;
        viewPitchTransform = viewRootTransform.Find("c1");
        if (viewPitchTransform != null)
        {
            ApplyDefaultViewPitch();
            viewPitchInitialLocalRotation = viewPitchTransform.localRotation;
        }

        UnwrapColumnCamDollyIfNeeded();
        CaptureCameraHomeIfNeeded();
    }

    const string ColumnCamDollyName = "ColumnCamDolly";

    void UnwrapColumnCamDollyIfNeeded()
    {
        Camera cam = Camera.main;
        if (cam == null)
            return;
        Transform camT = cam.transform;
        Transform p = camT.parent;
        if (p == null || p.name != ColumnCamDollyName)
            return;
        Transform grand = p.parent;
        camT.SetParent(grand, true);
        if (Application.isPlaying)
            UnityEngine.Object.Destroy(p.gameObject);
        if (cameraHomeCaptured)
        {
            camT.localPosition = ResolveCameraHomeLocalPos();
            camT.localRotation = normalRot;
        }
    }

    /// <summary>记录场景里调好的默认机位，消除回退用它（避免写死旧坐标）。</summary>
    void CaptureCameraHomeIfNeeded()
    {
        if (cameraHomeCaptured) return;
        Camera cam = Camera.main;
        if (cam == null) return;
        normalPos = cam.transform.localPosition;
        normalRot = cam.transform.localRotation;
        cameraHomeCaptured = true;
        hitPos = ResolveCameraHomeLocalPos() + CamClearPunchDelta;
    }

    /// <summary>回位目标。第九关固定 y=4、z=-40，其它关用场景采样。</summary>
    Vector3 ResolveCameraHomeLocalPos()
    {
        CaptureCameraHomeIfNeeded();
        if (!ChapterUtil.IsChapter1Level9)
            return normalPos;
        return new Vector3(normalPos.x, Level9CameraHomeY, Level9CameraHomeZ);
    }

    /// <summary>左右旋转（cMain）与俯仰（c1）恢复为当前关默认朝向。</summary>
    public void ResetViewRotation()
    {
        CacheViewNodes();
        if (viewRootTransform == null)
            return;

        DOTween.Kill(viewRootTransform);
        viewRootTransform.rotation = viewRootInitialRotation;

        ApplyDefaultViewPitch();

        eventFlag = true;
        eulerAnglesY = viewRootTransform.eulerAngles.y;
        Level2StageReveal.BeginForLevel();
        Level3RotateUnlock.Reset();
        Level4Spawn.Reset();
        Level8PushWall.Begin();
    }

    public static float DefaultViewPitchForLevel()
    {
        if (ChapterUtil.IsChapter1Level2Only && Level2StageReveal.LookUnlocked)
            return Level2StageReveal.ThirdRowPitch;
        return ChapterUtil.IsChapter1Level2 ? ViewPitchMin : ViewPitchDefault;
    }

    void ApplyDefaultViewPitch()
    {
        if (viewPitchTransform == null)
            return;
        DOTween.Kill(viewPitchTransform);
        Vector3 e = viewPitchTransform.eulerAngles;
        e.x = DefaultViewPitchForLevel();
        viewPitchTransform.rotation = Quaternion.Euler(e);
    }

    /// <summary>仅 0° 平视：近处半透明、远处半透明；下落列不透明。</summary>
    public bool IsFlatViewPitch()
    {
        float pitch = GetViewPitchDegrees();
        return !float.IsNaN(pitch) && pitch <= ViewPitchMin + 0.5f;
    }

    /// <summary>c1 当前俯仰角（有符号度数，与按键逻辑同一节点）。</summary>
    public float GetViewPitchDegrees()
    {
        CacheViewNodes();
        if (viewPitchTransform == null)
            return float.NaN;
        float x = viewPitchTransform.eulerAngles.x;
        if (x > 180f)
            x -= 360f;
        return x;
    }

    /// <summary>把 c1 俯仰平滑转到指定角度（有符号度数）。</summary>
    public void AnimateViewPitchTo(float degrees, float duration, System.Action onDone)
    {
        CacheViewNodes();
        if (viewPitchTransform == null)
        {
            onDone?.Invoke();
            return;
        }
        degrees = Mathf.Clamp(degrees, ViewPitchMin, ViewPitchMax);
        DOTween.Kill(viewPitchTransform);
        eventFlag = false;
        float from = GetViewPitchDegrees();
        DOTween.To(() => from, x =>
        {
            from = x;
            Vector3 e = viewPitchTransform.eulerAngles;
            e.x = x;
            viewPitchTransform.rotation = Quaternion.Euler(e);
        }, degrees, Mathf.Max(0.05f, duration))
            .SetEase(Ease.OutCubic)
            .SetUpdate(true)
            .OnComplete(() =>
            {
                eventFlag = true;
                onDone?.Invoke();
            });
    }

    /// <summary>调试：直接把 c1 俯仰设到 0–80。</summary>
    public void DebugSetViewPitchDegrees(float degrees)
    {
        CacheViewNodes();
        if (viewPitchTransform == null)
            return;
        DOTween.Kill(viewPitchTransform);
        Vector3 e = viewPitchTransform.eulerAngles;
        e.x = Mathf.Clamp(degrees, ViewPitchMin, ViewPitchMax);
        viewPitchTransform.rotation = Quaternion.Euler(e);
        eventFlag = true;
    }

    void moveCube(int key, bool flag) {
        if (key == 1) {
            foreach (GameObject clone in clones)
            {
                
                if (clone != null) 
                {
                    
                    Vector3 currentPosition = clone.transform.position;
                    currentPosition = new Vector3(
                        flag ? currentPosition.x + 1 : currentPosition.x - 1, // X 轴增减
                        currentPosition.y,                                    // 保持 Y 轴
                        currentPosition.z                                     // 保持 Z 轴
                    );
                    clone.transform.position = currentPosition;
                }
            }
        }
        if (key == 2) {
            foreach (GameObject clone in clones)
            {
                if (clone != null) 
                {
                    Vector3 currentPosition = clone.transform.position;
                    currentPosition = new Vector3(
                        currentPosition.x,   
                        currentPosition.y,                                   
                        flag ? currentPosition.z - 1 : currentPosition.z + 1 // X 轴增减                                 
                    );
                    clone.transform.position = currentPosition;
                }
            }
        }
        Level8PushWall.ContainFalling(clones);
        PlayMoveSfx();
        AnalyticsManager.Instance?.CountMove();
    }

    void PlayMoveSfx()
    {
        if (Level1.IsMoveKeyGuideRunning)
            return;
        try
        {
            if (MusicManager.Instance != null && MusicManager.Instance.musicMain != null)
                MusicManager.Instance.musicMain.PlayMoveMusic(Level8PushWall.AnyOutsideInnerTen(clones));
        }
        catch { /* 移动音失败不影响操作 */ }
    }
    public void MusicDong(){
        if(StatusContant.GAMESTATUS!=1){
            return;
        }
        MainManager.MusicDong();
        // GameObject mainPanel = GameObject.FindWithTag("mainPanel");

        // Renderer renderer = mainPanel.GetComponent<Renderer>();
               
       
        // // 停止之前的动画
        // if (fadeTween != null && fadeTween.IsActive())
        // {
        //     fadeTween.Kill(false);
        //     Color randomColor = UnityEngine.Random.ColorHSV(0f, 1f, 0.6f, 1f, 0.8f, 1f, 1f, 1f);
        //     renderer.material.color = randomColor;
        // }

        // // 立刻设置为高亮色（瞬间）
        

        // // 然后开始淡出动画
        // fadeTween =  renderer.material.DOColor(new Color(1, 1, 1,1), 2f);
        // System.Random random = new System.Random();
        // float c1 = random.Next(0, 255) / 255f;
        // float c2 = random.Next(0, 255) / 255f;
        // float c3 = random.Next(0, 255) / 255f;
        // System.Random random = new System.Random();
        // int randomType = random.Next(5);
        // Color randomCol1 = bongColors1[4];
        // Color randomCol2 = bongColors2[4];
        // // highlightLines.UpdateLineColor(randomCol);

        // highlightLines.UpdateLineColor(randomCol1);
        // highlightLines.FadeToColor(randomCol2, .2f);
        // List<GameObject> highestCubes = new List<GameObject>();
        // float maxY = float.MinValue;
        //--------------------------------------------
        // Dictionary<Vector2, GameObject> highestCubes = new Dictionary<Vector2, GameObject>();
        // foreach (GameObject block in blocks) {
        //     if(clones.Contains(block)){
        //         continue;
        //     }
        //     Vector3 pos = block.transform.position;
        //     Vector2 key = new Vector2(pos.x, pos.z);  // 以 x 和 z 组成 key

        //     if (!highestCubes.ContainsKey(key))
        //     {
        //         highestCubes[key] = block;
        //     }
        //     else if (pos.y > highestCubes[key].transform.position.y)
        //     {
        //         highestCubes[key] = block;
        //     }
        // }
        // foreach (GameObject cube in highestCubes.Values)
        // {
        //     Transform cubeTransform = cube.transform.Find("Cube");  
        //     float cy = cubeTransform.transform.position.y;
        //     Sequence sequence = DOTween.Sequence();
        //     sequence.Append(
        //         cubeTransform.transform.DOMoveY(cy + .5f, 0.05f)
        //         .SetEase(Ease.OutQuad)
        //         .OnStart(() => Debug.Log("开始向上移动")) // 调试信息
        //     );
        //     sequence.Append(
        //         cubeTransform.transform.DOMoveY(cy, 0.1f)
        //         .SetEase(Ease.InQuad)
        //         .OnStart(() => Debug.Log("开始向下移动"))
        //     );
        //     sequence.Play();
        // }
        // Debug.Log($"wwwwwww"); // 输出示例：当前角度: 270.5°
    }
    public static float AcceleratedMotionDistanceOptimized(float time, float initialSpeed, float acceleration)
    {
        // 用 time*time 替代 Mathf.Pow 提高性能
        return initialSpeed * time*0.0005f + 0.005f * acceleration * time ;
    }
    Color[] GetRandomBrightColor()
    {
        Color[] colors = new Color[] 
        {
            new Color(0, 1, 0),         // 红色
            new Color(0, 130/255f, 255 / 255f),         // 蓝色
            new Color(255 / 255f, 255 / 255f, 0), // 黄色
            new Color(255 / 255f, 0, 255 / 255f), // 品红
            new Color(0, 255 / 255f, 255 / 255f)  // 青色
        };
        return colors;
    }
    List<GameObject> GetLowestYClones()
    {
        List<GameObject> result = new List<GameObject>();
        RebuildLandedColumns();
        foreach (GameObject clone in clones)
        {
            if (clone == null) continue;
            Vector3 clonePosition = clone.transform.position;
            if (Math.Round(clonePosition.y) == 0)
            {
                result.Add(clone);
                continue;
            }
            if (HasLandedAtY(
                    Mathf.RoundToInt(clonePosition.x),
                    Mathf.RoundToInt(clonePosition.z),
                    clonePosition.y - 1f))
                result.Add(clone);
        }
        return result;
    }
    void yCubeDownFlagFoo(){
        foreach (GameObject clone in clones)
        {
            if (clone != null) 
            {
                Vector3 blockPosition = clone.transform.position;
                reosXz.Add(blockPosition);
            }
        }
    }
    void autoDownType2(){
        frameTime++;
        if(StatusContant.moveType==1){
            float step = StatusContant.down1_speed * Level8PushWall.FallSpeedMul(clones);
            foreach (GameObject clone in clones)
                {
                    if (clone != null) 
                    {
                        Vector3 currentPosition = clone.transform.position;
                        currentPosition.y -= step;
                        clone.transform.position = currentPosition;
                    }
                }
            (bool isBoom, float distance) = checkBoom();
            if(isBoom){
                StatusContant.GAMESTATUS = 2;
                if(downCubeType==2){
                    yCubeDownFlagFoo();
                }
                cubeDownEndType2(distance);
            }
        }
        if(StatusContant.moveType==2){
            
            if(frameTime%StatusContant.down2_speed==0){
                foreach (GameObject clone in clones)
                    {
                        if (clone != null) 
                        {
                            Vector3 currentPosition = clone.transform.position;
                            currentPosition.y -= .5F;
                            clone.transform.position = currentPosition;
                        }
                    }
            }
            (bool isBoom, float distance2) = checkBoom();
            if (isBoom)
            {
                if(downCubeType==2){
                    yCubeDownFlagFoo();
                }
                StatusContant.GAMESTATUS = 2;
                cubeDownEndType2(distance2);
            }
            // let state = this.checkBoom()
        }
        if (StatusContant.moveType == 3) {
            float initialSpeed = 0.002f; // 通过Inspector配置初始速度
            float acceleration = 0.0005f; // 通过Inspector配置加速度
            float distance = AcceleratedMotionDistanceOptimized(
                frameTime,
                initialSpeed,
                acceleration
            );
            foreach (GameObject clone in clones)
                {
                    if (clone != null) 
                    {
                        Vector3 currentPosition = clone.transform.position;
                        currentPosition.y -= distance;
                        clone.transform.position = currentPosition;
                    }
                }
            (bool isBoom, float distance3) = checkBoom();
            if(isBoom){
                if(downCubeType==2){
                    yCubeDownFlagFoo();
                }
                StatusContant.GAMESTATUS = 2;
                cubeDownEndType2(distance3);
            }
        }
    }
    void autoDown(){
        frameTime++;
        if(StatusContant.moveType==1){
            float step = StatusContant.down1_speed * Level8PushWall.FallSpeedMul(clones);
            foreach (GameObject clone in clones)
                {
                    if (clone != null) 
                    {
                        Vector3 currentPosition = clone.transform.position;
                        currentPosition.y -= step;
                        clone.transform.position = currentPosition;
                    }
                }
            (bool isBoom, float distance) = checkBoom();
            if(isBoom){
                cubeDownEnd(distance);
            }
        }
        if(StatusContant.moveType==2){
            
            if(frameTime%StatusContant.down2_speed==0){
                foreach (GameObject clone in clones)
                    {
                        if (clone != null) 
                        {
                            Vector3 currentPosition = clone.transform.position;
                            currentPosition.y -= .5F;
                            clone.transform.position = currentPosition;
                        }
                    }
            }
            (bool isBoom, float distance2) = checkBoom();
            if (isBoom)
            {
                cubeDownEnd(distance2);
            }
            // let state = this.checkBoom()
        }
        if (StatusContant.moveType == 3) {
            float initialSpeed = 0.002f; // 通过Inspector配置初始速度
            float acceleration = 0.0005f; // 通过Inspector配置加速度
            float distance = AcceleratedMotionDistanceOptimized(
                frameTime,
                initialSpeed,
                acceleration
            );
            foreach (GameObject clone in clones)
                {
                    if (clone != null) 
                    {
                        Vector3 currentPosition = clone.transform.position;
                        currentPosition.y -= distance;
                        clone.transform.position = currentPosition;
                    }
                }
            (bool isBoom, float distance3) = checkBoom();
            if(isBoom){
                cubeDownEnd(distance3);
            }
        }
    }
    
    
    void cubeDownEnd(float distance){
        if (DoubleDropFace.Armed)
        {
            SettleDoubleDropThenLand(distance);
            return;
        }
        HouseSupplyPad.StampLanded(clones);
        GoldLaneRound.StampLanded(clones);
        GoldRecycleFace.StampLanded(clones);
        RememberLandedGroupXz();
        GameUtils.ApplyLandingBounceFromScore(this);
        EnableLandedBlockShadows();
        ScheduleLandingFallback();
        if(downType==1){
            StatusContant.GAMESTATUS = 2;
            FinishLanding();
            return;
        }
        if(downType==3){
            StatusContant.GAMESTATUS = 2;
            float jumpHeight = .3f;
            float duration =1f;
            int pendingBounces = 0;
            foreach (GameObject clone in clones)
            {
                if (clone == null) continue;
                pendingBounces++;
                Vector3 currentPosition = clone.transform.position;
                Sequence sequence = DOTween.Sequence();
                sequence.Append(
                    clone.transform.DOMoveY(currentPosition.y + jumpHeight, duration * 0.1f)
                    .SetEase(Ease.OutQuad)
                );
                sequence.Append(
                    clone.transform.DOMoveY(currentPosition.y, duration * 0.2f)
                    .SetEase(Ease.InQuad)
                );
                sequence.OnComplete(() =>
                {
                    pendingBounces--;
                    if (pendingBounces <= 0)
                        FinishLanding();
                });
                sequence.Play();
            }
            if (pendingBounces == 0)
                FinishLanding();
            return;
        }
        if(downType==2){
            StatusContant.GAMESTATUS = 2;
            float duration =.5f;
            List<GameObject> result2 = GetLowestYClones();
            int pendingBounces = 0;
            
            foreach (GameObject clone in clones)
            {
                if (clone == null) continue;
                pendingBounces++;
                if (result2.Contains(clone))
                {
                    Sequence sequence = DOTween.Sequence();
                    sequence.Append(
                        clone.transform.DOScaleY(.5f, duration * 0.1f)
                        .SetEase(Ease.OutQuad)
                    );
                    sequence.Append(
                        clone.transform.DOScaleY(1f, duration * 0.3f)
                        .SetEase(Ease.InQuad)
                    );
                    sequence.OnComplete(() =>
                    {
                        pendingBounces--;
                        if (pendingBounces <= 0)
                            FinishLanding();
                    });
                    sequence.Play();
                }else{
                    Sequence sequence = DOTween.Sequence();
                    Vector3 currentPosition = clone.transform.position;
                    sequence.Append(
                        clone.transform.DOMoveY(currentPosition.y - .5f, duration * 0.1f)
                        .SetEase(Ease.OutQuad)
                    );
                    sequence.Append(
                        clone.transform.DOMoveY(currentPosition.y, duration * 0.3f)
                        .SetEase(Ease.InQuad)
                    );
                    sequence.OnComplete(() =>
                    {
                        pendingBounces--;
                        if (pendingBounces <= 0)
                            FinishLanding();
                    });
                    sequence.Play();
                }
            }
            if (pendingBounces == 0)
                FinishLanding();
            return;
        }
        if (downType == 4) {
            if (clones.Count == 0)
            {
                StatusContant.GAMESTATUS = 2;
                FinishLanding();
                return;
            }
            StatusContant.GAMESTATUS = 2;
            float jumpHeight = 1f;
            float duration =.5f;
            int pendingBounces = 0;
            foreach (GameObject block in blocks)
            {
                Vector3 currentPosition = block.transform.position;
                if(Math.Round(currentPosition.y)>Math.Round(distance)){
                    pendingBounces++;
                    Sequence sequence = DOTween.Sequence();
                    sequence.Append(
                        block.transform.DOMoveY(currentPosition.y + jumpHeight, duration * 0.3f)
                        .SetEase(Ease.OutQuad)
                    );
                    sequence.Append(
                        block.transform.DOMoveY(currentPosition.y, duration * 0.3f)
                        .SetEase(Ease.InQuad)
                    );
                    sequence.OnComplete(() =>
                    {   
                        pendingBounces--;
                        if (pendingBounces <= 0)
                            FinishLanding();
                    });
                    sequence.Play();
                }
            }
            if (pendingBounces == 0)
                FinishLanding();
        }
    }

    bool CanShiftFalling(Vector3 delta)
    {
        return checkMove(delta) && Level2StageReveal.AllowsDisplacement(clones, delta);
    }

    bool checkMove(Vector3 trs)
    {
        RebuildLandedColumns();
        foreach (GameObject clone in clones)
        {
            if (clone != null)
            {
                Vector3 currentPosition = clone.transform.position;
                currentPosition.x += trs.x;
                currentPosition.y += trs.y;
                currentPosition.z += trs.z;
                if (TryLandedHit(
                        Mathf.RoundToInt(currentPosition.x),
                        Mathf.RoundToInt(currentPosition.z),
                        currentPosition.y,
                        out _))
                {
                    FlashRed();
                    return false;
                }
            }
        }
        foreach (GameObject clone in clones)
        {
            Vector3 currentPosition = clone.transform.position;
            currentPosition.x += trs.x;
            currentPosition.y += trs.y;
            currentPosition.z += trs.z;
            if (!Level8PushWall.IsInsideMoveBounds(currentPosition.x, currentPosition.z))
            {
                FlashRed(trs);
                return false;
            }
        }
        if (!Level8PushWall.AllowsMove(clones, trs))
        {
            FlashRed(trs);
            return false;
        }
        return true;
    }
    public void FlashRed(float duration = 0.3f)
    {
        FlashRed(Vector3.zero, duration);
    }

    public void FlashRed(Vector3 moveDelta, float duration = 0.3f)
    {
        // 碰壁反馈：音效节流 + 贴墙火花；不改方块颜色
        float now = Time.unscaledTime;
        bool pulse = now - lastWallHitFeedbackTime >= 0.12f;
        if (pulse)
        {
            lastWallHitFeedbackTime = now;
            try { MainManager.donotMusic(); } catch { /* MusicManager 未就绪时仍走视觉 */ }
            if (moveDelta.sqrMagnitude > 0.01f)
                SpawnWallHitSparks(moveDelta);
        }
    }

    /// <summary>
    /// 只在会撞墙的小方块上，于「朝墙那一面的中心」喷火花。
    /// 面中心用外观网格包围盒算（轴心常不在几何中心，不能用 position±0.5）。
    /// </summary>
    void SpawnWallHitSparks(Vector3 moveDelta)
    {
        if (clones == null || clones.Count == 0) return;

        for (int i = 0; i < clones.Count; i++)
        {
            GameObject clone = clones[i];
            if (clone == null) continue;

            Vector3 p = clone.transform.position;
            Vector3 next = p + moveDelta;
            Level8PushWall.GetMoveBounds(out int hitMinX, out int hitMaxX, out int hitMinZ, out int hitMaxZ);
            bool hitLeft = next.x < hitMinX;
            bool hitRight = next.x > hitMaxX;
            bool hitBack = next.z < hitMinZ;
            bool hitFront = next.z > hitMaxZ;
            if (!hitLeft && !hitRight && !hitBack && !hitFront) continue;

            if (!TryGetBlockVisualBounds(clone.transform, out Bounds wb))
                wb = new Bounds(p, Vector3.one);

            bool preferX = Mathf.Abs(moveDelta.x) >= Mathf.Abs(moveDelta.z);
            Vector3 faceCenter = wb.center;
            Vector3 outward = Vector3.zero;

            if (preferX && (hitLeft || hitRight))
            {
                if (hitLeft) { faceCenter.x = wb.min.x; outward = Vector3.left; }
                else { faceCenter.x = wb.max.x; outward = Vector3.right; }
                // 该面中心：左右取边界，上下/前后用包围盒中心
                faceCenter.y = wb.center.y;
                faceCenter.z = wb.center.z;
            }
            else if (hitBack || hitFront)
            {
                if (hitBack) { faceCenter.z = wb.min.z; outward = Vector3.back; }
                else { faceCenter.z = wb.max.z; outward = Vector3.forward; }
                faceCenter.x = wb.center.x;
                faceCenter.y = wb.center.y;
            }
            else if (hitLeft || hitRight)
            {
                if (hitLeft) { faceCenter.x = wb.min.x; outward = Vector3.left; }
                else { faceCenter.x = wb.max.x; outward = Vector3.right; }
                faceCenter.y = wb.center.y;
                faceCenter.z = wb.center.z;
            }

            if (outward.sqrMagnitude < 0.01f) continue;
            Color col = GameUtils.GetBlockVisualColor(clone.transform);
            WallHitSparkFx.BurstAt(faceCenter, outward, col);
        }
    }

    static bool TryGetBlockVisualBounds(Transform blockRoot, out Bounds bounds)
    {
        bounds = default;
        Renderer[] renderers = GameUtils.GetBlockVisualRenderers(blockRoot);
        bool any = false;
        for (int i = 0; i < renderers.Length; i++)
        {
            Renderer r = renderers[i];
            if (r == null || !r.enabled || !r.gameObject.activeInHierarchy) continue;
            if (!any)
            {
                bounds = r.bounds;
                any = true;
            }
            else
                bounds.Encapsulate(r.bounds);
        }
        return any;
    }
    public void HideTsCube(){
        if (tsCubes == null) return;
        foreach (GameObject tsCube in tsCubes)
        {
            if (tsCube != null)
                tsCube.SetActive(false);
        }
    }

    /// <summary>智能填充：用 yingzi 幽灵标出预定飞入格，不改材质。</summary>
    public void PlaceYingziGhosts(IList<Vector3> positions)
    {
        if (positions == null || positions.Count == 0)
        {
            HideTsCube();
            return;
        }
        EnsureYingziCount(positions.Count);
        if (tsCubes == null) return;
        int n = Mathf.Min(positions.Count, tsCubes.Count);
        for (int i = 0; i < n; i++)
        {
            GameObject ts = tsCubes[i];
            if (ts == null) continue;
            Vector3 p = positions[i];
            ts.transform.position = new Vector3(Mathf.Round(p.x), Mathf.Round(p.y), Mathf.Round(p.z));
            ts.transform.rotation = Quaternion.identity;
            ts.SetActive(true);
        }
        for (int i = n; i < tsCubes.Count; i++)
        {
            if (tsCubes[i] != null)
                tsCubes[i].SetActive(false);
        }
    }

    void EnsureYingziCount(int n)
    {
        if (tsCubes == null)
            tsCubes = new List<GameObject>();
        GameObject proto = null;
        for (int i = 0; i < tsCubes.Count; i++)
        {
            if (tsCubes[i] != null)
            {
                proto = tsCubes[i];
                break;
            }
        }
        if (proto == null)
        {
            proto = GameObject.Find("yingzi");
            if (proto == null)
                proto = GameObject.FindWithTag("tsCube");
        }
        if (proto == null)
            return;
        while (tsCubes.Count < n)
        {
            GameObject clone = Instantiate(proto);
            clone.name = "yingzi_ghost_" + tsCubes.Count;
            clone.SetActive(false);
            tsCubes.Add(clone);
        }
    }
    /// <summary>
    /// 整块落到地面：以当前最低块为准抬到 y=0，保持形状相对高度。
    /// 修复旧逻辑用 shape 相对值当世界 y，导致部分块落到地面下。
    /// </summary>
    void SnapFallingPieceToGround()
    {
        float minY = float.PositiveInfinity;
        for (int i = 0; i < clones.Count; i++)
        {
            if (clones[i] == null) continue;
            minY = Mathf.Min(minY, clones[i].transform.position.y);
        }
        if (float.IsPositiveInfinity(minY))
            return;

        float dy = 0f - minY;
        for (int i = 0; i < clones.Count; i++)
        {
            if (clones[i] == null) continue;
            Vector3 p = clones[i].transform.position;
            p.y = Mathf.Max(0f, p.y + dy);
            // 对齐整数格，避免浮点残留在地面下
            p.y = Mathf.Max(0f, Mathf.Round(p.y));
            clones[i].transform.position = p;
        }
    }

    /// <summary>安全网：场上任何块不得低于地面 y=0。</summary>
    public void ClampBlocksAboveGround()
    {
        if (blocks == null) return;
        foreach (GameObject block in blocks)
        {
            if (block == null) continue;
            Vector3 p = block.transform.position;
            if (p.y < 0f)
            {
                p.y = 0f;
                block.transform.position = p;
            }
        }
        if (clones == null) return;
        foreach (GameObject clone in clones)
        {
            if (clone == null) continue;
            Vector3 p = clone.transform.position;
            if (p.y < 0f)
            {
                p.y = 0f;
                clone.transform.position = p;
            }
        }
    }

    (bool, float) checkBoom() {
        if (randomArray == null)
            return (false, 0);
        RebuildLandedColumns();
        return CheckBoomAgainstLanded();
    }

    (bool, float) CheckBoomAgainstLanded()
    {
        if (randomArray == null || clones == null)
            return (false, 0);
        bool extraPanel = clonesType == 2;
        for (var i = 0; i < clones.Count; i++)
        {
            if (clones[i] == null) continue;
            Vector3 currentPosition = clones[i].transform.position;
            if (currentPosition.y <= 0f)
            {
                SnapFallingPieceToGround();
                if (extraPanel) changePanelHeight();
                HideTsCube();
                DoShake();
                return (true, 0);
            }
            if (!TryLandedHit(
                    Mathf.RoundToInt(currentPosition.x),
                    Mathf.RoundToInt(currentPosition.z),
                    currentPosition.y,
                    out float hitY))
                continue;
            float temp = Mathf.Max(0f, hitY + 1f);
            for (int c = 0; c < clones.Count; c++)
            {
                GameObject clone = clones[c];
                if (clone == null) continue;
                Vector3 tepPosition = clone.transform.position;
                var cha = tepPosition.y - currentPosition.y;
                clone.transform.position = new Vector3(tepPosition.x, Mathf.Max(0f, temp + cha), tepPosition.z);
            }
            if (extraPanel) changePanelHeight();
            HideTsCube();
            DoShake();
            return (true, temp);
        }
        return (false, 0);
    }

    static long ColKey(int x, int z)
    {
        return ((long)(x + 1024) << 20) | (uint)(z + 1024);
    }

    void RebuildLandedColumns()
    {
        SyncCloneSet();
        foreach (var kv in landedColYs)
            kv.Value.Clear();
        if (blocks == null) return;
        for (int i = 0; i < blocks.Count; i++)
        {
            GameObject b = blocks[i];
            if (b == null || cloneSet.Contains(b)) continue;
            Vector3 p = b.transform.position;
            long k = ColKey(Mathf.RoundToInt(p.x), Mathf.RoundToInt(p.z));
            if (!landedColYs.TryGetValue(k, out List<float> ys))
            {
                ys = new List<float>(8);
                landedColYs[k] = ys;
            }
            ys.Add(p.y);
        }
    }

    void SyncCloneSet()
    {
        cloneSet.Clear();
        if (clones == null) return;
        for (int i = 0; i < clones.Count; i++)
        {
            GameObject c = clones[i];
            if (c != null) cloneSet.Add(c);
        }
    }

    bool TryLandedHit(int x, int z, float y, out float hitY)
    {
        hitY = 0f;
        if (!landedColYs.TryGetValue(ColKey(x, z), out List<float> ys))
            return false;
        for (int i = 0; i < ys.Count; i++)
        {
            float dy = y - ys[i];
            if (dy < 1f && dy > -1f)
            {
                hitY = ys[i];
                return true;
            }
        }
        return false;
    }

    bool HasLandedAtY(int x, int z, float approxY)
    {
        if (!landedColYs.TryGetValue(ColKey(x, z), out List<float> ys))
            return false;
        float target = Mathf.Round(approxY);
        for (int i = 0; i < ys.Count; i++)
        {
            if (Mathf.Round(ys[i]) == target)
                return true;
        }
        return false;
    }

    float SupportYInColumn(int x, int z, float belowY)
    {
        float height = -1f;
        if (!landedColYs.TryGetValue(ColKey(x, z), out List<float> ys))
            return height;
        for (int i = 0; i < ys.Count; i++)
        {
            float by = ys[i];
            if (by < belowY - 0.001f && by > height)
                height = by;
        }
        return height;
    }
    // public void FlashRed(GameObject block)
    // {
    //     if (block == null) return;
    //     Transform cubeTransform = block.transform.Find("Cube");  
    //     Renderer renderer = cubeTransform.GetComponent<Renderer>();
    //     if (renderer == null) return;

    //     // 保证拿到同一个 material（sharedMaterial 不会复制）
    //     Material mat = renderer.material;

    //     // 记录原始颜色
    //     if (!originalColors.ContainsKey(renderer))
    //         originalColors[renderer] = mat.color;

    //     // 先杀掉旧动画
    //     DOTween.Kill(mat);

    //     // 瞬间变红
    //     mat.color = Color.red;

    //     // 再渐变回原始颜色
    //     mat.DOColor(originalColors[renderer], 0.6f).SetEase(Ease.Linear).SetTarget(mat);
    // }
     bool checkChange(Vector3 trs,GameObject clone) {    
        foreach (GameObject block in blocks) {
            if(clones.Contains(block)){
                continue;
            }
            Vector3 blockPosition = block.transform.position;
            if (blockPosition.x == trs.x && blockPosition.z == trs.z&& Mathf.Abs(trs.y - blockPosition.y) < 1 ) {
                FlashRed();
                return false;
            }
            // if(block.GetInstanceID()!=clone.GetInstanceID()){
                
            // }
            // // 对每个方块执行操作
            // block.SetActive(false); // 示例：禁用所有方块
        }
        if (trs.x < Level8PushWall.DefaultWallMin ||
            trs.x > Level8PushWall.DefaultWallMax ||
            trs.z < Level8PushWall.DefaultWallMin ||
            trs.z > Level8PushWall.DefaultWallMax
        ) {
                return false;
            
        }    
        return true;
    }
    void event2MoveCube(int moveCode,List<GameObject> list,System.Action<bool> onCompleteCallback){
        Sequence sequence = DOTween.Sequence();
        foreach (GameObject obj in list){
            Vector3 clonePosition = obj.transform.position;
            if(moveCode==1){
                sequence.Join(
                    obj.transform.DOMoveX(clonePosition.x + 1, .2f).SetEase(Ease.Linear).OnStart(() => 
                    {
                    })
                );
            }
            if(moveCode==2){
                sequence.Join(
                    obj.transform.DOMoveX(clonePosition.x - 1, .2f).SetEase(Ease.Linear).OnStart(() => 
                    {
                    })
                );
            }
            if(moveCode==3){
                sequence.Join(
                    obj.transform.DOMoveZ(clonePosition.z + 1, .2f).SetEase(Ease.Linear).OnStart(() => 
                    {
                    })
                );
            }
            if(moveCode==4){
                sequence.Join(
                    obj.transform.DOMoveZ(clonePosition.z - 1, .2f).SetEase(Ease.Linear).OnStart(() => 
                    {
                    })
                );
            }
        }
        
        sequence.OnComplete(()=>{
            onCompleteCallback?.Invoke(true);  // 这里传回 true，表示成功
        });
    }
    void goOnCheck(int anctionCode,GameObject clone,List<GameObject> moveCubesLeftx){
        Vector3 clonePosition = clone.transform.position;
        if(anctionCode==1){
            clonePosition.x+=1f;
        }
        if(anctionCode==2){
            clonePosition.x-=1f;
        }
        if(anctionCode==3){
            clonePosition.z+=1f;
        }
        if(anctionCode==4){
            clonePosition.z-=1f;
        }
        GameObject cube = isComte(clonePosition);
        if(cube){
            moveCubesLeftx.Add(cube);
            goOnCheck(anctionCode,cube,moveCubesLeftx);
        }
    }
    public GameObject isComte(Vector3 clonePosition){
        foreach (GameObject block in blocks){
            Vector3 blockPosition = block.transform.position;
            
            if(clones.Contains(block)){
                continue;
            }
            
            if (Math.Round(blockPosition.x) == Math.Round(clonePosition.x) && blockPosition.z == clonePosition.z && Math.Round(clonePosition.y) == Math.Round(blockPosition.y)){
                return block;
            }
        }
        return null;
    }
    void autoMoveEvent2(){
        autofuckIndex=0;
        Vector3 clonePosition = clones[0].transform.position;
        collPosition.x = clonePosition.x;
        collPosition.y = clonePosition.y;
        collPosition.z = clonePosition.z;
        // clonePosition.x+=1;
        // List<GameObject> moveCubesLeftx= new List<GameObject>();
        // GameObject cube = isComte(clonePosition);
        // if(cube){
        //     moveCubesLeftx.Add(cube);
        //     goOnCheck(cube,moveCubesLeftx);
            
        //     event2MoveCube(1,moveCubesLeftx);
        // }
        int index = 1;
        foreach (GameObject block in clones){
            List<GameObject> moveCubesLeftx= new List<GameObject>();
            moveCubesLeftx.Add(block);
            Vector3 lastBlockPosition = block.transform.position;
            Debug.Log(lastBlockPosition.y);
            autofuck(index,moveCubesLeftx);
            index++;
        }
        // clones.Clear();
    }
    // reosXz.Add(blockPosition);
    public void autofuck(int actionCode,List<GameObject> moveCubesLeftx){
        goOnCheck(actionCode,moveCubesLeftx[0],moveCubesLeftx);
        GameObject lastBlock = moveCubesLeftx[moveCubesLeftx.Count - 1];
        Vector3 lastBlockPosition = lastBlock.transform.position;
        if(lastBlockPosition.x<5&&lastBlockPosition.x>-4&&lastBlockPosition.z<5&&lastBlockPosition.z>-4){
            event2MoveCube(actionCode,moveCubesLeftx,(result)=>{
                if (result)
                {
                    autofuck(actionCode,moveCubesLeftx);
                    Debug.Log("动画完成，可以执行后续逻辑了！");
                }
            });
        }else{
            blocks.Remove(moveCubesLeftx[0]);
            PlayBlockPool.ReturnCube(moveCubesLeftx[0]);
            autofuckIndex++;
            Debug.Log(autofuckIndex);
            if(autofuckIndex==4){
                findTopNoCube();
            }
            
        }
        
       
    }
    void findTopNoCube(){
        for(float i=-4f;i<6;i++){
            Vector3 position = new Vector3();
            position.x = i;
            position.y = collPosition.y;
            position.z = collPosition.z;
            bool flag =  GameUtils.isComte(position,blocks);
            if(!flag){
                reosXz.Add(position);
            }

            Vector3 position2 = new Vector3();
            position2.z = i;
            position2.y = collPosition.y;
            position2.x = collPosition.x;
            bool flag2 =  GameUtils.isComte(position2,blocks);
            if(!flag2){
                reosXz.Add(position2);
            }
        }
        autoMove();
        
    }
    void autoMoveEvent3(){
        List<Vector3> newPositions = GameUtils.GenerateRandomUniquePositions(blocks.Count);
        Sequence sequence = DOTween.Sequence();
        // 给方块分配：
        for (int i = 0; i < blocks.Count; i++)
        {
            GameObject obj = blocks[i];
            sequence.Join(
                obj.transform.DOMove(newPositions[i], 1f).SetEase(Ease.OutBounce).OnStart(() => 
                {
                    
                })
            );
            // allBlocks[i].transform.position = newPositions[i];
        }
        sequence.OnComplete(() =>
        {
            //  autoMoveEvent(0);
            checkLineBoomActor();
        }); 
       
        // List<GameObject> allBlocks = GameUtils.GetHighestBlocks(blocks);
        // Sequence sequence = DOTween.Sequence();
        // sequence.Append(
        //     obj.transform.DOMoveY(y + i + 1, .2f).SetEase(Ease.OutBounce).OnStart(() => 
        //     {
        //         var key = elvels[elvelIndex];
        //         musicManager.PlayMoveMusic(key);
        //     })
        // );
    }
    void EnableLandedBlockShadows()
    {
        foreach (GameObject clone in clones)
        {
            if (clone == null) continue;
            GameUtils.SetBlockShadowCasting(clone.transform, true);
        }
    }

    public void blockdown2()
    {
        ClampBlocksAboveGround();
        GameUtils.PlayLandingScreenShake();
        // 落地灰尘：默认喷「与下方接触」的块；调参面板可改成喷整件
        List<GameObject> dustTargets = LandingDustFx.BurstAllClones
            ? clones
            : GetLowestYClones();
        if (dustTargets == null || dustTargets.Count == 0)
            dustTargets = clones;
        LandingDustFx.BurstMany(dustTargets);
        foreach (GameObject clone in clones)
        {
            if (clone == null) continue;
            GameUtils.CaptureBlockRestColor(clone.transform);
            GameUtils.ShowBlockVisual(clone.transform);
            if (Level8PushWall.IsOnColoredRing(clone.transform.position))
                continue;
            if (!DoubleDropFace.Armed && GoldLaneRound.MatchesLane(clone.transform.position))
                continue;
            GameUtils.PlayLandingHighlight(clone.transform);
        }
        EnableLandedBlockShadows();
        GameUtils.RefreshPrefabStackDepth(blocks);
        Level9LinePressure.Refresh(this);
        ClampBlocksAboveGround();
        if (!DoubleDropFace.Armed)
        {
            HouseSupplyPad.StampLanded(clones);
            GoldLaneRound.StampLanded(clones);
            GoldRecycleFace.StampLanded(clones);
        }
    }

    void SettleDoubleDropThenLand(float distance)
    {
        StatusContant.GAMESTATUS = 2;
        RunAfterFxZoom(() =>
        {
            SnapClonesToGrid();

            var piece = new List<GameObject>(clones.Count);
            for (int i = 0; i < clones.Count; i++)
            {
                if (clones[i] != null)
                    piece.Add(clones[i]);
            }
            piece.Sort((a, b) => a.transform.position.y.CompareTo(b.transform.position.y));

            var occ = new HashSet<(int x, int y, int z)>();
            for (int i = 0; i < blocks.Count; i++)
            {
                GameObject b = blocks[i];
                if (b == null || piece.Contains(b)) continue;
                Vector3 p = b.transform.position;
                occ.Add((Mathf.RoundToInt(p.x), Mathf.RoundToInt(p.y), Mathf.RoundToInt(p.z)));
            }

            Sequence seq = DOTween.Sequence().SetUpdate(true).SetId("DoubleDropSettle");
            bool any = false;
            for (int i = 0; i < piece.Count; i++)
            {
                GameObject go = piece[i];
                Vector3 p = go.transform.position;
                int x = Mathf.RoundToInt(p.x);
                int y = Mathf.RoundToInt(p.y);
                int z = Mathf.RoundToInt(p.z);
                int support = -1;
                for (int ty = 0; ty < y; ty++)
                {
                    if (occ.Contains((x, ty, z)))
                        support = ty;
                }
                int targetY = Mathf.Max(0, support + 1);
                occ.Add((x, targetY, z));
                if (targetY >= y)
                    continue;

                any = true;
                GameObject landed = go;
                int toY = targetY;
                seq.Join(landed.transform.DOMoveY(toY, 0.16f).SetEase(Ease.InQuad).OnComplete(() =>
                {
                    Vector3 q = landed.transform.position;
                    q.x = Mathf.Round(q.x);
                    q.y = toY;
                    q.z = Mathf.Round(q.z);
                    landed.transform.position = q;
                }));
            }

            if (!any)
            {
                FinishDoubleDropThenLand(distance);
                return;
            }

            seq.OnComplete(() => FinishDoubleDropThenLand(distance));
        });
    }

    void SnapClonesToGrid()
    {
        for (int i = 0; i < clones.Count; i++)
        {
            GameObject c = clones[i];
            if (c == null) continue;
            Vector3 p = c.transform.position;
            c.transform.position = new Vector3(Mathf.Round(p.x), Mathf.Max(0f, Mathf.Round(p.y)), Mathf.Round(p.z));
        }
    }

    void FinishDoubleDropThenLand(float distance)
    {
        DoubleDropFace.ClearFromBlocks(clones);
        DoubleDropFace.ClearFromBlocks(blocks);
        DoubleDropFace.Disarm();
        cubeDownEnd(distance);
    }


    const int RangeBlastMaxDist = 3;
    static readonly Color MergePreviewTint = new Color(0.42f, 0.08f, 0.68f, 0.46f);
    bool rangeBlastAfterLineClear;
    bool passiveBlastRunning;
    List<Vector3> pendingPassiveOrigins;
    HashSet<(int x, int y, int z)> pendingPassiveGone;
    List<Vector3> pendingPassiveOmniOrigins;
    HashSet<(int x, int y, int z)> pendingPassiveOmniGone;
    List<GameObject> chainResumeRoute;
    int chainResumeIndex;
    List<Vector3> chainResumeCleared;
    readonly Queue<QueuedSkillTrigger> skillTriggerQueue = new Queue<QueuedSkillTrigger>();
    readonly HashSet<GameObject> skillTriggerQueued = new HashSet<GameObject>();
    readonly HashSet<GameObject> skillFireSelf = new HashSet<GameObject>();
    int skillClearMult = 1;
    bool skillClearMultLocked;

    enum QueuedSkillKind
    {
        Range,
        Omni,
        Chain
    }

    struct QueuedSkillTrigger
    {
        public QueuedSkillKind kind;
        public GameObject block;
    }

    /// <summary>先拉近镜头，拉近结束（或已在近景）再执行消除 / 技能。第七关不拉近。</summary>
    void RunAfterFxZoom(Action action)
    {
        if (Level8PushWall.MatchesLevel7Platform)
        {
            HoldZoomCamera.DropFxLock();
            action?.Invoke();
            return;
        }
        Level8PushWall.HideWallForFx();
        HoldZoomCamera.HoldForFx(action);
    }

    void StartRangeBlast()
    {
        rangeBlastAfterLineClear = false;
        RangeBlastFace.StopPulseAndReset(clones);
        StatusContant.GAMESTATUS = 2;
        RunAfterFxZoom(() =>
        {
            SnapClonesToGrid();
            passiveBlastRunning = true;
            var origins = new List<Vector3>();
            for (int i = 0; i < clones.Count; i++)
            {
                GameObject c = clones[i];
                if (c == null) continue;
                Vector3 p = c.transform.position;
                origins.Add(new Vector3(Mathf.Round(p.x), Mathf.Round(p.y), Mathf.Round(p.z)));
                RangeBlastFace.ConsumeStamp(c);
            }
            ScheduleLandingFallback(4f);
            Dictionary<(int, int, int), int> cellDist = BuildRangeBlastCellDist(origins);
            RangeBlastRangeFx.Show(cellDist, () =>
            {
                if (IsLevelCleared())
                    return;
                RangeBlastAll(cellDist, new List<Vector3>());
            });
        });
    }

    Dictionary<(int x, int y, int z), int> BuildRangeBlastCellDist(List<Vector3> origins)
    {
        var distMap = new Dictionary<(int x, int y, int z), int>();
        if (origins == null) return distMap;
        var centers = new List<(int x, int y, int z)>();
        for (int i = 0; i < origins.Count; i++)
        {
            Vector3 p = origins[i];
            var key = (x: Mathf.RoundToInt(p.x), y: Mathf.RoundToInt(p.y), z: Mathf.RoundToInt(p.z));
            bool seen = false;
            for (int j = 0; j < centers.Count; j++)
            {
                if (centers[j].Equals(key))
                {
                    seen = true;
                    break;
                }
            }
            if (!seen)
                centers.Add(key);
        }
        for (int ci = 0; ci < centers.Count; ci++)
        {
            var o = centers[ci];
            for (int dx = -RangeBlastMaxDist; dx <= RangeBlastMaxDist; dx++)
            {
                for (int dy = -RangeBlastMaxDist; dy <= RangeBlastMaxDist; dy++)
                {
                    for (int dz = -RangeBlastMaxDist; dz <= RangeBlastMaxDist; dz++)
                    {
                        int x = o.x + dx;
                        int y = o.y + dy;
                        int z = o.z + dz;
                        if (y < 0) continue;
                        if (!Level8PushWall.IsInsideBlastField(x, z)) continue;
                        int d = Mathf.Max(Mathf.Abs(dx), Mathf.Max(Mathf.Abs(dy), Mathf.Abs(dz)));
                        var n = (x, y, z);
                        if (!distMap.TryGetValue(n, out int old) || d < old)
                            distMap[n] = d;
                    }
                }
            }
        }
        return distMap;
    }

    void RangeBlastAll(
        Dictionary<(int x, int y, int z), int> cellDist,
        List<Vector3> cleared)
    {
        if (IsLevelCleared())
            return;
        if (cleared == null)
            cleared = new List<Vector3>();
        var blasted = new HashSet<GameObject>();
        var blastedCells = new HashSet<(int x, int y, int z)>();
        List<GameObject> victims = CollectRangeBlastVictims(cellDist, blasted, blastedCells);
        if (victims.Count > 0)
        {
            HouseSupplyPad.PlayClearPopVisual(victims);
            BlockExplosion fx = EnsureExplosionController();
            for (int i = 0; i < victims.Count; i++)
            {
                GameObject b = victims[i];
                if (b == null) continue;
                Vector3 p = b.transform.position;
                int cx = Mathf.RoundToInt(p.x);
                int cy = Mathf.RoundToInt(p.y);
                int cz = Mathf.RoundToInt(p.z);
                blasted.Add(b);
                if (blastedCells.Add((cx, cy, cz)))
                    cleared.Add(new Vector3(cx, cy, cz));
                ChainClearFace.HideGlow(b);
                if (HouseSupplyPad.IsHouseClearBlock(b) || HouseSupplyPad.IsStamped(b))
                    continue;
                if (fx != null)
                    fx.ExplodeAtPosition(
                        p,
                        GameUtils.GetBlockVisualColor(b.transform),
                        4f,
                        -1f,
                        0.5f,
                        0.3f);
            }
            MainManager.KillMusic(1);
            AwardRangeBlastScore(victims, cellDist);
            MainManager.PlayBoomFx(victims);
            NotePassiveCleared(victims);
            for (int i = 0; i < victims.Count; i++)
            {
                GameObject b = victims[i];
                if (b == null) continue;
                while (blocks.Remove(b)) { }
                clones.Remove(b);
                HouseSupplyPad.ReturnClearedBlock(b);
            }
            ContinueAfterBigScoreHud(victims, () => FinishRangeBlast(cleared));
            return;
        }
        FinishRangeBlast(cleared);
    }

    List<GameObject> CollectRangeBlastVictims(
        Dictionary<(int x, int y, int z), int> cellDist,
        HashSet<GameObject> blasted,
        HashSet<(int x, int y, int z)> blastedCells)
    {
        var list = new List<GameObject>();
        var unique = new HashSet<GameObject>();
        if (cellDist == null)
            return list;
        CollectRangeBlastFromSource(clones, cellDist, blasted, blastedCells, unique, list);
        CollectRangeBlastFromSource(blocks, cellDist, blasted, blastedCells, unique, list);
        return list;
    }

    void CollectRangeBlastFromSource(
        IList<GameObject> source,
        Dictionary<(int x, int y, int z), int> cellDist,
        HashSet<GameObject> blasted,
        HashSet<(int x, int y, int z)> blastedCells,
        HashSet<GameObject> unique,
        List<GameObject> list)
    {
        if (source == null)
            return;
        for (int i = 0; i < source.Count; i++)
        {
            GameObject b = source[i];
            if (b == null || blasted.Contains(b) || !unique.Add(b))
                continue;
            Vector3 p = b.transform.position;
            var cell = (Mathf.RoundToInt(p.x), Mathf.RoundToInt(p.y), Mathf.RoundToInt(p.z));
            if (blastedCells.Contains(cell))
                continue;
            if (!cellDist.TryGetValue(cell, out int d))
                continue;
            if (d > 0 && GameUtils.IsIndestructible(b))
                continue;
            if (d > 0 && GameUtils.TryAbsorbClearHit(b))
                continue;
            if (IsProtectedSkillBlock(b))
            {
                EnqueueHitSkill(b);
                continue;
            }
            if (!blastedCells.Add(cell))
                continue;
            list.Add(b);
        }
    }

    void BeginSkillScoreTrigger(int totalBlocks)
    {
        skillClearMult = GameUtils.ClearCountMultiplier(totalBlocks);
        skillClearMultLocked = true;
    }

    void BeginSkillScoreTrigger(IList<GameObject> blocks)
    {
        BeginSkillScoreTrigger(GameUtils.CountScoringBlocks(blocks));
    }

    void EndSkillScoreTrigger()
    {
        skillClearMult = 1;
        skillClearMultLocked = false;
    }

    int ConsumeSkillBlockScore(GameObject block)
    {
        int s = GameUtils.GetBlockClearScore(block);
        if (s <= 0)
            return 0;
        return s * Mathf.Max(1, skillClearMult);
    }

    void AwardSkillClearScore(List<GameObject> victims)
    {
        if (victims == null || victims.Count == 0) return;
        if (!skillClearMultLocked)
            skillClearMult = GameUtils.ClearCountMultiplier(GameUtils.CountScoringBlocks(victims));
        var scores = new List<int>(victims.Count);
        int n = 0;
        int gained = 0;
        for (int i = 0; i < victims.Count; i++)
        {
            int s = Chapter2RunUpgrades.ApplyScore(ConsumeSkillBlockScore(victims[i]));
            scores.Add(s);
            if (s > 0)
            {
                n++;
                gained += s;
            }
        }
        if (gained <= 0) return;
        MitBitSfxRuntime.ResetHudFlyNoteRound();
        if (!ScoreNumberBurstFx.IsBigBatch(victims))
        {
            GameUtils.ShowBlockClearScore(gained, 1, 1, 1);
            LevelScorePanel.ShowClearFormula(n, 1, skillClearMult * Chapter2RunUpgrades.ScoreMultiplier, gained);
        }
        if (!ScoreNumberBurstFx.PlayFromBlocks(victims, scores) && Score2Manager.Instance != null)
        {
            MitBitSfxRuntime.PlayScoreHudLand();
            Score2Manager.Instance.AddScore(gained);
        }
        HouseSupplyUi.NotifyCleared(victims, gained);
        ScoreNumberBurstFx.WaitUntilIdle(() => Score2Manager.Instance?.FlushPendingVictory());
    }

    /// <summary>大批总分飞到得分栏后再走下落/连锁；普通消除不挡流程。</summary>
    void ContinueAfterBigScoreHud(IList<GameObject> batch, System.Action next)
    {
        if (next == null) return;
        if (ScoreNumberBurstFx.IsBigBatch(batch))
            ScoreNumberBurstFx.WaitUntilIdle(next);
        else
            next();
    }

    void AwardRangeBlastScore(
        List<GameObject> victims,
        Dictionary<(int x, int y, int z), int> cellDist)
    {
        AwardSkillClearScore(victims);
    }

    void FinishRangeBlast(List<Vector3> cleared)
    {
        RangeBlastFace.Disarm();
        PassiveRangeBlastFace.Disarm();
        RangeBlastRangeFx.Cancel();
        DOTween.Kill("RangeBlast");
        if (IsLevelCleared())
        {
            skillFireSelf.Clear();
            passiveBlastRunning = false;
            ClearSkillTriggerQueue();
            return;
        }
        bool afterLine = rangeBlastAfterLineClear;
        rangeBlastAfterLineClear = false;
        skillFireSelf.Clear();
        passiveBlastRunning = false;
        if (TryFlushPendingPassiveBlast(cleared))
            return;
        if (TryResumeChainClear(cleared))
            return;
        if (cleared == null || cleared.Count == 0)
        {
            if (afterLine)
                FinishBoomChain();
            else
                FinishLanding();
            return;
        }
        QueueLocalColumnFallAfterClear(cleared);
    }

    /// <summary>满行或技能消除碰到技能块时入队，随后 FIFO 逐个发动；技能块本身先留在场上。</summary>
    void NotePassiveCleared(IList<GameObject> victims)
    {
        if (victims == null || victims.Count == 0)
            return;
        for (int i = 0; i < victims.Count; i++)
            EnqueueHitSkill(victims[i]);
    }

    bool IsProtectedSkillBlock(GameObject block)
    {
        if (block == null)
            return false;
        if (skillFireSelf != null && skillFireSelf.Contains(block))
            return false;
        return TryResolveQueuedKind(block, out _);
    }

    static bool IsSkillStampBlock(GameObject block)
    {
        if (block == null) return false;
        Cube cube = block.GetComponent<Cube>();
        return cube != null && cube.HasClearSkillStamp;
    }

    bool TryResolveQueuedKind(GameObject block, out QueuedSkillKind kind)
    {
        if (PassiveRangeBlastFace.IsStamped(block) || RangeBlastFace.IsStamped(block))
        {
            kind = QueuedSkillKind.Range;
            return true;
        }
        Cube cube = block != null ? block.GetComponent<Cube>() : null;
        if (PassiveOmniClearFace.IsStamped(block) || (cube != null && cube.omniClearStamped))
        {
            kind = QueuedSkillKind.Omni;
            return true;
        }
        if (cube != null && cube.chainClearStamped)
        {
            kind = QueuedSkillKind.Chain;
            return true;
        }
        kind = QueuedSkillKind.Range;
        return false;
    }

    void EnqueueHitSkill(GameObject block)
    {
        if (IsLevelCleared())
            return;
        if (!IsProtectedSkillBlock(block))
            return;
        if (!TryResolveQueuedKind(block, out QueuedSkillKind kind))
            return;
        if (!skillTriggerQueued.Add(block))
            return;
        skillTriggerQueue.Enqueue(new QueuedSkillTrigger { kind = kind, block = block });
    }

    int StripAndEnqueueProtected(List<GameObject> list)
    {
        if (list == null)
            return 0;
        int n = 0;
        for (int i = list.Count - 1; i >= 0; i--)
        {
            GameObject b = list[i];
            if (!IsProtectedSkillBlock(b))
                continue;
            EnqueueHitSkill(b);
            list.RemoveAt(i);
            n++;
        }
        return n;
    }

    void ClearSkillTriggerQueue()
    {
        skillTriggerQueue.Clear();
        skillTriggerQueued.Clear();
        skillFireSelf.Clear();
    }

    void ConsumeQueuedSkillStamp(GameObject block, QueuedSkillKind kind)
    {
        if (block == null)
            return;
        if (kind == QueuedSkillKind.Range)
        {
            RangeBlastFace.ConsumeStamp(block);
            PassiveRangeBlastFace.ConsumeStamp(block);
            return;
        }
        if (kind == QueuedSkillKind.Omni)
        {
            OmniClearFace.ClearFromBlock(block);
            PassiveOmniClearFace.ConsumeStamp(block);
            return;
        }
        ChainClearFace.ClearFromBlock(block);
    }

    bool TryFlushPendingPassiveBlast(List<Vector3> extraCleared = null)
    {
        if (IsLevelCleared())
        {
            ClearSkillTriggerQueue();
            return false;
        }
        if (IsOverlayClearPaused())
            return false;
        if (passiveBlastRunning)
            return false;

        var rangeBatch = new List<GameObject>();
        var rangeSeen = new HashSet<GameObject>();
        var leftover = new List<QueuedSkillTrigger>();
        while (skillTriggerQueue.Count > 0)
        {
            QueuedSkillTrigger next = skillTriggerQueue.Dequeue();
            if (next.block != null)
                skillTriggerQueued.Remove(next.block);
            if (!IsChainRouteBlockLive(next.block))
                continue;
            if (next.kind == QueuedSkillKind.Range)
            {
                if (rangeSeen.Add(next.block))
                    rangeBatch.Add(next.block);
                continue;
            }
            leftover.Add(next);
        }
        for (int i = 0; i < leftover.Count; i++)
        {
            QueuedSkillTrigger keep = leftover[i];
            if (keep.block != null)
                skillTriggerQueued.Add(keep.block);
            skillTriggerQueue.Enqueue(keep);
        }

        if (rangeBatch.Count > 0)
        {
            FireRangeBatch(rangeBatch, extraCleared);
            return true;
        }

        while (skillTriggerQueue.Count > 0)
        {
            QueuedSkillTrigger next = skillTriggerQueue.Dequeue();
            if (next.block != null)
                skillTriggerQueued.Remove(next.block);
            if (!IsChainRouteBlockLive(next.block))
                continue;
            FireQueuedSkill(next, extraCleared);
            return true;
        }
        return false;
    }

    void FireRangeBatch(List<GameObject> cubes, List<Vector3> extraCleared)
    {
        if (IsLevelCleared())
            return;
        skillFireSelf.Clear();
        var origins = new List<Vector3>();
        var seenCell = new HashSet<(int x, int y, int z)>();
        var seenGo = new HashSet<GameObject>();
        if (cubes != null)
        {
            for (int i = 0; i < cubes.Count; i++)
            {
                GameObject b = cubes[i];
                if (b == null || !seenGo.Add(b) || !IsChainRouteBlockLive(b))
                    continue;
                skillFireSelf.Add(b);
                ConsumeQueuedSkillStamp(b, QueuedSkillKind.Range);
                Vector3 p = b.transform.position;
                var cell = (x: Mathf.RoundToInt(p.x), y: Mathf.RoundToInt(p.y), z: Mathf.RoundToInt(p.z));
                if (!seenCell.Add(cell))
                    continue;
                origins.Add(new Vector3(cell.x, cell.y, cell.z));
            }
        }
        if (origins.Count == 0)
        {
            skillFireSelf.Clear();
            if (!TryFlushPendingPassiveBlast(extraCleared))
                QueueLocalColumnFallAfterClear(extraCleared);
            return;
        }
        StartPassiveRangeBlast(origins, extraCleared);
    }

    void FireQueuedSkill(QueuedSkillTrigger next, List<Vector3> extraCleared)
    {
        skillFireSelf.Clear();
        skillFireSelf.Add(next.block);
        ConsumeQueuedSkillStamp(next.block, next.kind);
        if (next.kind == QueuedSkillKind.Omni)
        {
            StartPassiveOmniClearFromBlock(next.block, extraCleared);
            return;
        }
        StartQueuedChainClear(next.block, extraCleared);
    }

    void StartPassiveOmniClearFromBlock(GameObject origin, List<Vector3> extraCleared)
    {
        if (origin == null)
        {
            skillFireSelf.Clear();
            if (!TryFlushPendingPassiveBlast(extraCleared))
                QueueLocalColumnFallAfterClear(extraCleared);
            return;
        }
        Vector3 p = origin.transform.position;
        var origins = new List<Vector3>
        {
            new Vector3(Mathf.Round(p.x), Mathf.Round(p.y), Mathf.Round(p.z))
        };
        StartPassiveOmniClear(origins, null, extraCleared);
    }

    void StartQueuedChainClear(GameObject origin, List<Vector3> extraCleared)
    {
        if (origin == null)
        {
            skillFireSelf.Clear();
            if (!TryFlushPendingPassiveBlast(extraCleared))
            {
                HoldZoomCamera.ReleaseFxHold();
                QueueLocalColumnFallAfterClear(extraCleared);
            }
            return;
        }
        passiveBlastRunning = true;
        StatusContant.GAMESTATUS = 2;
        List<GameObject> roots = new List<GameObject> { origin };
        List<GameObject> route = ChainClearFace.FindLockedRoute(roots, blocks);
        if (route == null)
            route = new List<GameObject>();
        IncludeSkillSelfInRoute(route, roots);
        if (route.Count > 0)
            isBoomCombe = true;
        if (route.Count == 0)
        {
            var one = new List<GameObject> { origin };
            var cleared = MergeClearedCells(extraCleared, null);
            AppendBlockCell(origin, cleared);
            MainManager.PlayBoomFx(one);
            while (blocks.Remove(origin)) { }
            clones.Remove(origin);
            HouseSupplyPad.ReturnClearedBlock(origin);
            skillFireSelf.Clear();
            passiveBlastRunning = false;
            if (TryFlushPendingPassiveBlast(cleared))
                return;
            if (TryResumeChainClear(cleared))
                return;
            HoldZoomCamera.ReleaseFxHold();
            if (cleared == null || cleared.Count == 0)
                FinishLanding();
            else
                QueueLocalColumnFallAfterClear(cleared);
            return;
        }
        BeginSkillScoreTrigger(route);
        ScheduleLandingFallback(0.5f + route.Count * (ChainClearStepDelay + 0.04f) + 2f);
        ChainClearFace.ShowRouteHighlight(route);
        List<Vector3> startCleared = MergeClearedCells(extraCleared, null);
        DOVirtual.DelayedCall(ChainClearHighlightHold, () =>
        {
            ChainClearStep(route, 0, startCleared);
        }).SetId("ChainClear");
    }

    static void AppendBlockCell(GameObject b, List<Vector3> cleared)
    {
        if (b == null || cleared == null)
            return;
        Vector3 p = b.transform.position;
        cleared.Add(new Vector3(Mathf.RoundToInt(p.x), Mathf.RoundToInt(p.y), Mathf.RoundToInt(p.z)));
    }

    void StartPassiveRangeBlast(
        List<Vector3> origins,
        List<Vector3> extraCleared = null)
    {
        if (IsLevelCleared())
            return;
        if (origins == null || origins.Count == 0)
            return;
        passiveBlastRunning = true;
        rangeBlastAfterLineClear = true;
        StatusContant.GAMESTATUS = 2;
        RunAfterFxZoom(() =>
        {
            ScheduleLandingFallback(4f);

        var cleared = extraCleared != null
            ? MergeClearedCells(extraCleared, null)
            : new List<Vector3>();

        Dictionary<(int, int, int), int> cellDist = BuildRangeBlastCellDist(origins);
        RangeBlastRangeFx.Show(cellDist, () =>
        {
            if (IsLevelCleared())
                return;
            RangeBlastAll(cellDist, cleared);
        });
        });
    }

    void StartPassiveOmniClear(
        List<Vector3> origins,
        HashSet<(int x, int y, int z)> alreadyGone,
        List<Vector3> extraCleared = null)
    {
        if (IsLevelCleared())
            return;
        if (origins == null || origins.Count == 0)
            return;
        passiveBlastRunning = true;
        StatusContant.GAMESTATUS = 2;
        RunAfterFxZoom(() =>
        {
            ScheduleLandingFallback(4f);

            var originCells = new HashSet<(int x, int y, int z)>();
        var cores = new HashSet<GameObject>();
        for (int i = 0; i < origins.Count; i++)
        {
            Vector3 o = origins[i];
            var cell = (Mathf.RoundToInt(o.x), Mathf.RoundToInt(o.y), Mathf.RoundToInt(o.z));
            originCells.Add(cell);
            if (alreadyGone != null && alreadyGone.Contains(cell))
                continue;
            GameObject b = FindBlockAtCell(cell);
            if (b != null)
                cores.Add(b);
        }

        List<GameObject> victims = CollectOmniLineVictims(cores, originCells);
        foreach (GameObject c in cores)
        {
            if (c != null && !victims.Contains(c))
                victims.Add(c);
        }
        var cleared = new List<Vector3>();
        var victimCells = new HashSet<(int x, int y, int z)>();
        for (int i = 0; i < victims.Count; i++)
        {
            GameObject b = victims[i];
            if (b == null) continue;
            Vector3 p = b.transform.position;
            var cell = (Mathf.RoundToInt(p.x), Mathf.RoundToInt(p.y), Mathf.RoundToInt(p.z));
            if (victimCells.Add(cell))
                cleared.Add(new Vector3(cell.Item1, cell.Item2, cell.Item3));
        }
        if (extraCleared != null)
        {
            for (int i = 0; i < extraCleared.Count; i++)
            {
                Vector3 p = extraCleared[i];
                var cell = (Mathf.RoundToInt(p.x), Mathf.RoundToInt(p.y), Mathf.RoundToInt(p.z));
                if (victimCells.Add(cell))
                    cleared.Add(new Vector3(cell.Item1, cell.Item2, cell.Item3));
            }
        }

        if (victims.Count == 0)
        {
            passiveBlastRunning = false;
            if (TryFlushPendingPassiveBlast(cleared))
                return;
            if (TryResumeChainClear(cleared))
                return;
            if (cleared.Count == 0)
                FinishLanding();
            else
                QueueLocalColumnFallAfterClear(cleared);
            return;
        }

        OmniClearLineFx.Show(originCells, victimCells, () =>
        {
            if (IsLevelCleared())
                return;
            ExecuteOmniClear(victims, cleared, false);
        });
        });
    }

    GameObject FindBlockAtCell((int x, int y, int z) cell)
    {
        if (blocks == null) return null;
        for (int i = 0; i < blocks.Count; i++)
        {
            GameObject b = blocks[i];
            if (b == null) continue;
            Vector3 p = b.transform.position;
            if (Mathf.RoundToInt(p.x) == cell.x
                && Mathf.RoundToInt(p.y) == cell.y
                && Mathf.RoundToInt(p.z) == cell.z)
                return b;
        }
        return null;
    }

    void StartOmniClear()
    {
        OmniClearFace.StopPulseAndReset(clones);
        StatusContant.GAMESTATUS = 2;
        RunAfterFxZoom(() =>
        {
            SnapClonesToGrid();
            ScheduleLandingFallback(4f);
            skillFireSelf.Clear();
            for (int i = 0; i < clones.Count; i++)
            {
                if (clones[i] != null)
                    skillFireSelf.Add(clones[i]);
            }
            passiveBlastRunning = true;

            var cores = new HashSet<GameObject>();
        var originCells = new HashSet<(int x, int y, int z)>();
        for (int i = 0; i < clones.Count; i++)
        {
            GameObject c = clones[i];
            if (c == null) continue;
            cores.Add(c);
            Vector3 p = c.transform.position;
            originCells.Add((Mathf.RoundToInt(p.x), Mathf.RoundToInt(p.y), Mathf.RoundToInt(p.z)));
        }

        List<GameObject> victims = CollectOmniLineVictims(cores, originCells);
        foreach (GameObject c in cores)
        {
            if (c != null && !victims.Contains(c))
                victims.Add(c);
        }
        var cleared = new List<Vector3>();
        var victimCells = new HashSet<(int x, int y, int z)>();
        for (int i = 0; i < victims.Count; i++)
        {
            GameObject b = victims[i];
            if (b == null) continue;
            Vector3 p = b.transform.position;
            var cell = (Mathf.RoundToInt(p.x), Mathf.RoundToInt(p.y), Mathf.RoundToInt(p.z));
            if (victimCells.Add(cell))
                cleared.Add(new Vector3(cell.Item1, cell.Item2, cell.Item3));
        }

        if (victims.Count == 0)
        {
            OmniClearFace.ClearFromBlocks(clones);
            OmniClearFace.Disarm();
            passiveBlastRunning = false;
            FinishLanding();
            return;
        }

        OmniClearLineFx.Show(originCells, victimCells, () =>
        {
            if (IsLevelCleared())
                return;
            ExecuteOmniClear(victims, cleared);
        });
        });
    }

    void ExecuteOmniClear(List<GameObject> victims, List<Vector3> cleared, bool clearFallingSkill = true)
    {
        if (IsLevelCleared())
        {
            if (clearFallingSkill)
            {
                OmniClearFace.ClearFromBlocks(clones);
                OmniClearFace.Disarm();
            }
            PassiveOmniClearFace.Disarm();
            passiveBlastRunning = false;
            ClearSkillTriggerQueue();
            return;
        }
        if (victims == null || victims.Count == 0)
        {
            if (clearFallingSkill)
            {
                OmniClearFace.ClearFromBlocks(clones);
                OmniClearFace.Disarm();
            }
            passiveBlastRunning = false;
            if (TryFlushPendingPassiveBlast(cleared))
                return;
            if (TryResumeChainClear(cleared))
                return;
            FinishLanding();
            return;
        }

        OmniClearSfx.Play();
        PlayLineClearPresentation(victims, 1, 0, 0, asRowColClear: true);
        if (clearFallingSkill)
        {
            OmniClearFace.ClearFromBlocks(clones);
            OmniClearFace.Disarm();
        }

        List<GameObject> captured = victims;
        List<Vector3> capturedCleared = cleared;
        DOVirtual.DelayedCall(0.08f, () =>
        {
            AwardOmniClearScore(captured);
            NotePassiveCleared(captured);
            for (int i = 0; i < captured.Count; i++)
            {
                GameObject b = captured[i];
                if (b == null) continue;
                while (blocks.Remove(b)) { }
                clones.Remove(b);
                HouseSupplyPad.ReturnClearedBlock(b);
            }
            passiveBlastRunning = false;
            skillFireSelf.Clear();
            ContinueAfterBigScoreHud(captured, () =>
            {
                if (TryFlushPendingPassiveBlast(capturedCleared))
                    return;
                if (TryResumeChainClear(capturedCleared))
                    return;
                if (capturedCleared == null || capturedCleared.Count == 0)
                    FinishLanding();
                else
                    QueueLocalColumnFallAfterClear(capturedCleared);
            });
        }).SetId("OmniClearFx");
    }

    const float ChainClearHighlightHold = 0.52f;
    const float ChainClearStepDelay = 0.04f;

    static void IncludeSkillSelfInRoute(List<GameObject> route, IList<GameObject> self)
    {
        if (route == null || self == null)
            return;
        var have = new HashSet<GameObject>();
        for (int i = 0; i < route.Count; i++)
        {
            if (route[i] != null)
                have.Add(route[i]);
        }
        int insert = 0;
        for (int i = 0; i < self.Count; i++)
        {
            GameObject b = self[i];
            if (b == null || !have.Add(b))
                continue;
            route.Insert(insert, b);
            insert++;
        }
    }

    void StartChainClear()
    {
        ClearChainClearResume();
        ChainClearFace.StopPulseAndReset(clones);
        StatusContant.GAMESTATUS = 2;
        RunAfterFxZoom(() =>
        {
            SnapClonesToGrid();

            List<GameObject> route = ChainClearFace.FindLockedRoute(clones, blocks);
            if (route == null)
                route = new List<GameObject>();
            IncludeSkillSelfInRoute(route, clones);
            if (route.Count == 0)
            {
                ChainClearFace.ClearFromBlocks(clones);
                ChainClearFace.Disarm();
                HoldZoomCamera.ReleaseFxHold();
                FinishLanding();
                return;
            }

            BeginSkillScoreTrigger(route);
            skillFireSelf.Clear();
            for (int i = 0; i < clones.Count; i++)
            {
                if (clones[i] != null)
                    skillFireSelf.Add(clones[i]);
            }
            isBoomCombe = true;
            passiveBlastRunning = true;
            ScheduleLandingFallback(0.5f + route.Count * (ChainClearStepDelay + 0.04f) + 2f);

            ChainClearFace.ShowRouteHighlight(route);
            List<GameObject> locked = route;
            DOVirtual.DelayedCall(ChainClearHighlightHold, () =>
            {
                ChainClearStep(locked, 0, new List<Vector3>());
            }).SetId("ChainClear");
        });
    }

    void ChainClearStep(List<GameObject> route, int index, List<Vector3> cleared)
    {
        if (IsOverlayClearPaused())
        {
            ScheduleChainClearContinue(route, index, cleared);
            return;
        }
        if (route == null)
        {
            FinishChainClear(cleared);
            return;
        }
        while (index < route.Count && !IsChainRouteBlockLive(route[index]))
            index++;
        if (index >= route.Count)
        {
            FinishChainClear(cleared);
            return;
        }

        GameObject b = route[index];
        if (IsProtectedSkillBlock(b))
        {
            EnqueueHitSkill(b);
            ScheduleChainClearContinue(route, index + 1, cleared);
            return;
        }
        if (GameUtils.TryAbsorbClearHit(b))
        {
            ChainClearFace.HideGlow(b);
            ScheduleChainClearContinue(route, index + 1, cleared);
            return;
        }
        bool houseHit = HouseSupplyPad.IsStamped(b);
        var one = new List<GameObject> { b };
        HouseSupplyPad.PlayClearPopVisual(one);
        Vector3 p = b.transform.position;
        int cx = Mathf.RoundToInt(p.x);
        int cy = Mathf.RoundToInt(p.y);
        int cz = Mathf.RoundToInt(p.z);
        cleared.Add(new Vector3(cx, cy, cz));
        if (!HouseSupplyPad.IsHouseClearBlock(b) && !HouseSupplyPad.IsStamped(b))
        {
            BlockExplosion fx = EnsureExplosionController();
            if (fx != null)
                fx.ExplodeAtPosition(
                    p,
                    GameUtils.GetBlockVisualColor(b.transform),
                    4f,
                    -1f,
                    0.5f,
                    0.3f);
        }
        MainManager.KillMusic(index + 1);
        AwardOmniClearScore(one);
        if (houseHit && !HouseSupplyUi.IsBusy)
            HouseSupplyUi.NotifyCleared(one, 0);
        MainManager.PlayBoomFx(one);
        NotePassiveCleared(one);
        ChainClearFace.HideGlow(b);
        while (blocks.Remove(b)) { }
        clones.Remove(b);
        HouseSupplyPad.ReturnClearedBlock(b);

        ScheduleChainClearContinue(route, index + 1, cleared);
    }

    void ScheduleChainClearContinue(List<GameObject> route, int index, List<Vector3> cleared)
    {
        if (IsOverlayClearPaused())
        {
            DOVirtual.DelayedCall(0.08f, () => ScheduleChainClearContinue(route, index, cleared))
                .SetId("ChainClear");
            return;
        }
        DOVirtual.DelayedCall(ChainClearStepDelay, () => ChainClearStep(route, index, cleared))
            .SetId("ChainClear");
    }

    void FinishChainClear(List<Vector3> cleared)
    {
        EndSkillScoreTrigger();
        GameUtils.KillMergeVictimGlow();
        ChainClearFace.HideRouteHighlight(clones);
        ChainClearFace.HideRouteHighlight(blocks);
        ChainClearFace.StopPulseAndReset(clones);
        ChainClearFace.ClearFromBlocks(clones);
        ChainClearFace.Disarm();
        DOTween.Kill("ChainClear");
        DOTween.Kill(ChainClearFace.PulseTweenId);
        skillFireSelf.Clear();
        passiveBlastRunning = false;
        if (TryFlushPendingPassiveBlast(cleared))
            return;
        if (TryResumeChainClear(cleared))
            return;
        HoldZoomCamera.ReleaseFxHold();
        if (cleared == null || cleared.Count == 0)
            FinishLanding();
        else
            QueueLocalColumnFallAfterClear(cleared);
    }

    void ClearChainClearResume()
    {
        chainResumeRoute = null;
        chainResumeIndex = 0;
        chainResumeCleared = null;
    }

    void HoldChainClearResume(List<GameObject> route, int index, List<Vector3> cleared)
    {
        chainResumeRoute = route;
        chainResumeIndex = index;
        chainResumeCleared = cleared;
    }

    bool IsChainRouteBlockLive(GameObject b)
    {
        if (b == null) return false;
        if (blocks != null && blocks.Contains(b)) return true;
        if (clones != null && clones.Contains(b)) return true;
        return false;
    }

    bool TryResumeChainClear(List<Vector3> extraCleared = null)
    {
        if (chainResumeRoute == null)
            return false;
        List<GameObject> route = chainResumeRoute;
        int index = chainResumeIndex;
        List<Vector3> cleared = MergeClearedCells(chainResumeCleared, extraCleared);
        ClearChainClearResume();
        while (index < route.Count && !IsChainRouteBlockLive(route[index]))
            index++;
        if (index >= route.Count)
        {
            FinishChainClear(cleared);
            return true;
        }
        ScheduleLandingFallback(4f);
        ScheduleChainClearContinue(route, index, cleared);
        return true;
    }

    static List<Vector3> MergeClearedCells(List<Vector3> a, List<Vector3> b)
    {
        var list = new List<Vector3>();
        var seen = new HashSet<(int, int, int)>();
        AppendClearedCells(a, list, seen);
        AppendClearedCells(b, list, seen);
        return list;
    }

    static void AppendClearedCells(List<Vector3> src, List<Vector3> dst, HashSet<(int, int, int)> seen)
    {
        if (src == null) return;
        for (int i = 0; i < src.Count; i++)
        {
            Vector3 p = src[i];
            var cell = (Mathf.RoundToInt(p.x), Mathf.RoundToInt(p.y), Mathf.RoundToInt(p.z));
            if (seen.Add(cell))
                dst.Add(new Vector3(cell.Item1, cell.Item2, cell.Item3));
        }
    }

    void StartGlobalCollapse()
    {
        GlobalCollapseFace.StopPulseAndReset(clones);
        StatusContant.GAMESTATUS = 2;
        RunAfterFxZoom(() =>
        {
            SnapClonesToGrid();
            ScheduleLandingFallback(4f);
            isBoomCombe = true;
            GlobalCollapseFace.ClearFromBlocks(clones);
            GlobalCollapseFace.Disarm();
            skillShakeGround();
        });
    }

    /// <summary>
    /// 技能块所在的整排（X）、整纵（Z）、整列（Y）上的场上方块；方块和格子都去重。
    /// </summary>
    List<GameObject> CollectOmniLineVictims(HashSet<GameObject> cores, HashSet<(int x, int y, int z)> originCells)
    {
        var list = new List<GameObject>();
        var uniqueGo = new HashSet<GameObject>();
        var uniqueCells = new HashSet<(int x, int y, int z)>();
        if (blocks == null || originCells == null || originCells.Count == 0)
            return list;
        for (int i = 0; i < blocks.Count; i++)
        {
            GameObject b = blocks[i];
            if (b == null || (cores != null && cores.Contains(b)) || !uniqueGo.Add(b))
                continue;
            if (GameUtils.IsIndestructible(b))
                continue;
            Vector3 p = b.transform.position;
            var cell = (x: Mathf.RoundToInt(p.x), y: Mathf.RoundToInt(p.y), z: Mathf.RoundToInt(p.z));
            if (originCells.Contains(cell) || !uniqueCells.Add(cell))
                continue;
            if (!Level8PushWall.IsInsideClearField(cell.x, cell.z))
                continue;
            if (!OmniCellOnAnyAxis(cell, originCells))
                continue;
            if (GameUtils.TryAbsorbClearHit(b))
                continue;
            if (IsProtectedSkillBlock(b))
            {
                EnqueueHitSkill(b);
                continue;
            }
            list.Add(b);
        }
        return list;
    }

    static bool OmniCellOnAnyAxis((int x, int y, int z) cell, HashSet<(int x, int y, int z)> origins)
    {
        foreach (var o in origins)
        {
            bool rowX = cell.y == o.y && cell.z == o.z;
            bool rowZ = cell.x == o.x && cell.y == o.y;
            bool colY = cell.x == o.x && cell.z == o.z;
            if (rowX || rowZ || colY)
                return true;
        }
        return false;
    }

    void AwardOmniClearScore(List<GameObject> victims)
    {
        AwardSkillClearScore(victims);
    }

    bool blockMergeFinishing;
    bool mergeColumnFallPending;

    void StartBlockMerge()
    {
        bool range3 = RangeMergeFace.Armed;
        BlockMergeFace.StopPulseAndReset(clones);
        RangeMergeFace.StopPulseAndReset(clones);
        SnapClonesToGrid();

        var cores = new List<GameObject>();
        if (clones != null)
        {
            for (int i = 0; i < clones.Count; i++)
            {
                GameObject b = clones[i];
                if (b == null || cores.Contains(b)) continue;
                cores.Add(b);
            }
        }
        StartBlockMergeWithCores(cores, range3);
    }

    void StartBlockMergeWithCores(List<GameObject> cores, bool range3, List<Vector3> extraCleared = null)
    {
        blockMergeFinishing = false;
        mergeColumnFallPending = false;
        StatusContant.GAMESTATUS = 2;
        RunAfterFxZoom(() =>
        {
            passiveBlastRunning = true;
            RunBlockMergeWithCores(cores, range3, extraCleared);
        });
    }

    void RunBlockMergeWithCores(List<GameObject> cores, bool range3, List<Vector3> extraCleared)
    {
        var originCells = new HashSet<(int x, int y, int z)>();
        if (cores != null)
        {
            for (int i = 0; i < cores.Count; i++)
            {
                GameObject b = cores[i];
                if (b == null) continue;
                Vector3 p = b.transform.position;
                originCells.Add((Mathf.RoundToInt(p.x), Mathf.RoundToInt(p.y), Mathf.RoundToInt(p.z)));
            }
        }

        List<GameObject> pulled = CollectBlockMergeVictims(cores, originCells, range3);
        var ownerOf = new Dictionary<GameObject, GameObject>();
        var claimed = new List<GameObject>();
        for (int i = 0; i < pulled.Count; i++)
        {
            GameObject b = pulled[i];
            if (b == null) continue;
            GameObject owner = PickMergeOwner(b, cores, range3);
            if (owner == null) continue;
            ownerOf[b] = owner;
            claimed.Add(b);
        }

        var absorbByCore = new Dictionary<GameObject, int>();
        var cleared = new List<Vector3>();
        var clearedCells = new HashSet<(int, int, int)>();
        if (extraCleared != null)
        {
            for (int i = 0; i < extraCleared.Count; i++)
            {
                Vector3 p = extraCleared[i];
                var cell = (Mathf.RoundToInt(p.x), Mathf.RoundToInt(p.y), Mathf.RoundToInt(p.z));
                if (clearedCells.Add(cell))
                    cleared.Add(new Vector3(cell.Item1, cell.Item2, cell.Item3));
            }
        }
        if (claimed.Count == 0)
        {
            FinishBlockMergeAfterAbsorb(cores, null, cleared);
            return;
        }

        claimed.Sort((a, b) =>
        {
            Vector3 oa = MergeCoreCell(ownerOf[a]);
            Vector3 ob = MergeCoreCell(ownerOf[b]);
            float da = (a.transform.position - oa).sqrMagnitude;
            float db = (b.transform.position - ob).sqrMagnitude;
            return da.CompareTo(db);
        });
        int n = claimed.Count;
        var movers = new GameObject[n];
        var owners = new GameObject[n];
        var fromPos = new Vector3[n];
        var destPos = new Vector3[n];
        var startCells = new (int x, int y, int z)[n];
        var absorbed = new bool[n];
        var snapPlayed = new bool[n];
        int alive = 0;
        for (int i = 0; i < n; i++)
        {
            GameObject b = claimed[i];
            if (b == null) continue;
            GameObject owner = ownerOf[b];
            Vector3 from = b.transform.position;
            movers[alive] = b;
            owners[alive] = owner;
            fromPos[alive] = from;
            destPos[alive] = owner != null ? MergeCoreCell(owner) : from;
            startCells[alive] = (Mathf.RoundToInt(from.x), Mathf.RoundToInt(from.y), Mathf.RoundToInt(from.z));
            alive++;
        }
        if (alive == 0)
        {
            FinishBlockMergeAfterAbsorb(cores, absorbByCore, cleared);
            return;
        }

        const float moveDur = 0.38f;
        float stagger = alive <= 1 ? 0f : Mathf.Min(0.55f, (alive - 1) * 0.012f);
        float total = stagger + moveDur;
        ScheduleLandingFallback(RangeBlastRangeFx.PreviewSec + total + 2.5f);

        void AbsorbAt(int i)
        {
            if (i < 0 || i >= alive || absorbed[i])
                return;
            absorbed[i] = true;
            GameObject captured = movers[i];
            GameObject capturedOwner = owners[i];
            if (captured == null || !blocks.Contains(captured))
                return;
            if (capturedOwner != null)
            {
                int add = MergeAbsorbValue(captured);
                if (!absorbByCore.ContainsKey(capturedOwner))
                    absorbByCore[capturedOwner] = 0;
                absorbByCore[capturedOwner] += add;
                StampMergeNumber(capturedOwner, absorbByCore[capturedOwner]);
            }
            SwallowMergeVictim(captured, startCells[i], cleared, clearedCells);
        }

        void AbsorbRemainingAndFinish()
        {
            if (blockMergeFinishing)
                return;
            for (int i = 0; i < alive; i++)
            {
                if (absorbed[i] || movers[i] == null)
                    continue;
                movers[i].transform.position = destPos[i];
                AbsorbAt(i);
            }
            FinishBlockMergeAfterAbsorb(cores, absorbByCore, cleared);
        }

        void StartPull()
        {
            if (IsLevelCleared() || blockMergeFinishing)
                return;
            Sequence mergeSeq = DOTween.Sequence()
                .SetUpdate(true)
                .SetId("BlockMerge");
            mergeSeq.AppendCallback(() => BlockMergeMagnetSfx.Start());
            mergeSeq.Append(DOVirtual.Float(0f, total, total, elapsed =>
            {
                if (blockMergeFinishing)
                    return;
                for (int i = 0; i < alive; i++)
                {
                    GameObject captured = movers[i];
                    if (captured == null || absorbed[i])
                        continue;
                    float t0 = alive <= 1 ? 0f : stagger * i / (alive - 1);
                    if (elapsed + 0.0001f < t0)
                        continue;
                    if (!snapPlayed[i])
                    {
                        snapPlayed[i] = true;
                        BlockMergeMagnetSfx.PlaySnap();
                    }
                    float u = moveDur <= 0.0001f ? 1f : Mathf.Clamp01((elapsed - t0) / moveDur);
                    u = EaseInExpo01(u);
                    captured.transform.position = Vector3.LerpUnclamped(fromPos[i], destPos[i], u);
                    if (u >= 1f - 0.0001f)
                        AbsorbAt(i);
                }
            }).SetEase(Ease.Linear));
            mergeSeq.OnComplete(AbsorbRemainingAndFinish);
        }

        if (range3)
        {
            var origins = new List<Vector3>(originCells.Count);
            foreach (var c in originCells)
                origins.Add(new Vector3(c.x, c.y, c.z));
            RangeBlastRangeFx.Show(BuildRangeBlastCellDist(origins), StartPull, MergePreviewTint);
        }
        else
        {
            var victimCells = new HashSet<(int x, int y, int z)>();
            for (int i = 0; i < claimed.Count; i++)
            {
                GameObject b = claimed[i];
                if (b == null) continue;
                Vector3 p = b.transform.position;
                victimCells.Add((Mathf.RoundToInt(p.x), Mathf.RoundToInt(p.y), Mathf.RoundToInt(p.z)));
            }
            OmniClearLineFx.Show(originCells, victimCells, StartPull, MergePreviewTint);
        }
    }

    static float EaseInExpo01(float u)
    {
        if (u <= 0f) return 0f;
        if (u >= 1f) return 1f;
        return Mathf.Pow(2f, 10f * (u - 1f));
    }

    static Vector3 MergeCoreCell(GameObject core)
    {
        if (core == null) return Vector3.zero;
        Vector3 p = core.transform.position;
        return new Vector3(Mathf.Round(p.x), Mathf.Round(p.y), Mathf.Round(p.z));
    }

    /// <summary>
    /// 一块只归一个技能块。多个技能块都能吸时：范围合并取更近的；方位合并给更靠前（更靠近相机）的那个。
    /// </summary>
    static GameObject PickMergeOwner(GameObject victim, List<GameObject> cores, bool range3)
    {
        if (victim == null || cores == null) return null;
        Vector3 vp = victim.transform.position;
        int vx = Mathf.RoundToInt(vp.x);
        int vy = Mathf.RoundToInt(vp.y);
        int vz = Mathf.RoundToInt(vp.z);
        bool hasCam = Camera.main != null;
        Vector3 camPos = hasCam ? Camera.main.transform.position : Vector3.zero;
        GameObject best = null;
        float bestFront = float.MaxValue;
        float bestVic = float.MaxValue;
        for (int i = 0; i < cores.Count; i++)
        {
            GameObject c = cores[i];
            if (c == null) continue;
            Vector3 p = c.transform.position;
            int cx = Mathf.RoundToInt(p.x);
            int cy = Mathf.RoundToInt(p.y);
            int cz = Mathf.RoundToInt(p.z);
            if (range3)
            {
                if (Chebyshev(vx, vy, vz, cx, cy, cz) > RangeMergeFace.Radius)
                    continue;
            }
            else if (!OnMergeAxis(vx, vy, vz, cx, cy, cz))
            {
                continue;
            }
            Vector3 cell = new Vector3(cx, cy, cz);
            float front = hasCam ? (cell - camPos).sqrMagnitude : -(cz * 1000f + cx);
            float vic = (cell - new Vector3(vx, vy, vz)).sqrMagnitude;
            if (range3)
            {
                if (best != null && vic > bestVic + 0.01f)
                    continue;
                if (best != null && Mathf.Abs(vic - bestVic) <= 0.01f && front >= bestFront)
                    continue;
            }
            else
            {
                if (best != null && front > bestFront + 0.01f)
                    continue;
                if (best != null && Mathf.Abs(front - bestFront) <= 0.01f && vic >= bestVic)
                    continue;
            }
            best = c;
            bestFront = front;
            bestVic = vic;
        }
        return best;
    }

    static int Chebyshev(int ax, int ay, int az, int bx, int by, int bz)
    {
        return Mathf.Max(Mathf.Abs(ax - bx), Mathf.Max(Mathf.Abs(ay - by), Mathf.Abs(az - bz)));
    }

    /// <summary>过同一格的排/列/纵（上下左右前后整轴）。</summary>
    static bool OnMergeAxis(int ax, int ay, int az, int bx, int by, int bz)
    {
        int n = 0;
        if (ax == bx) n++;
        if (ay == by) n++;
        if (az == bz) n++;
        return n >= 2;
    }

    static bool IsOnAnyCoreAxis((int x, int y, int z) cell, List<GameObject> cores)
    {
        if (cores == null) return false;
        for (int i = 0; i < cores.Count; i++)
        {
            GameObject c = cores[i];
            if (c == null) continue;
            Vector3 p = c.transform.position;
            if (OnMergeAxis(cell.x, cell.y, cell.z,
                    Mathf.RoundToInt(p.x), Mathf.RoundToInt(p.y), Mathf.RoundToInt(p.z)))
                return true;
        }
        return false;
    }

    List<GameObject> CollectBlockMergeVictims(
        List<GameObject> cores,
        HashSet<(int x, int y, int z)> originCells,
        bool range3)
    {
        var list = new List<GameObject>();
        var unique = new HashSet<GameObject>();
        var cells = new HashSet<(int x, int y, int z)>();
        if (blocks == null) return list;
        for (int i = 0; i < blocks.Count; i++)
        {
            GameObject b = blocks[i];
            if (b == null || cores.Contains(b) || !unique.Add(b))
                continue;
            if (GameUtils.IsIndestructible(b))
                continue;
            Vector3 p = b.transform.position;
            var cell = (Mathf.RoundToInt(p.x), Mathf.RoundToInt(p.y), Mathf.RoundToInt(p.z));
            if (originCells.Contains(cell) || !cells.Add(cell))
                continue;
            if (range3)
            {
                if (!IsInRangeMerge(cell, cores))
                    continue;
            }
            else if (!IsOnAnyCoreAxis(cell, cores))
            {
                continue;
            }
            if (GameUtils.TryAbsorbClearHit(b))
                continue;
            if (IsSkillStampBlock(b))
                continue;
            if (BlockFaceDigit.IsMergeLocked(b))
                continue;
            list.Add(b);
        }
        return list;
    }

    static bool IsInRangeMerge((int x, int y, int z) cell, List<GameObject> cores)
    {
        if (cores == null) return false;
        for (int i = 0; i < cores.Count; i++)
        {
            GameObject c = cores[i];
            if (c == null) continue;
            Vector3 p = c.transform.position;
            if (Chebyshev(cell.x, cell.y, cell.z,
                    Mathf.RoundToInt(p.x), Mathf.RoundToInt(p.y), Mathf.RoundToInt(p.z))
                <= RangeMergeFace.Radius)
                return true;
        }
        return false;
    }

    static int MergeAbsorbValue(GameObject b)
    {
        if (b == null) return 0;
        Cube cube = b.GetComponent<Cube>();
        if (cube != null && cube.faceDigit >= 0)
            return cube.faceDigit;
        return 1;
    }

    void SwallowMergeVictim(
        GameObject b,
        (int x, int y, int z) startCell,
        List<Vector3> cleared,
        HashSet<(int, int, int)> clearedCells)
    {
        if (b == null) return;
        if (GameUtils.TryAbsorbClearHit(b))
            return;
        ChainClearFace.HideGlow(b);
        DOTween.Kill(b.transform);
        if (clearedCells != null && clearedCells.Add(startCell))
            cleared.Add(new Vector3(startCell.x, startCell.y, startCell.z));
        while (blocks.Remove(b)) { }
        clones.Remove(b);
        HouseSupplyPad.ReturnClearedBlock(b);
    }

    static void StampMergeNumber(GameObject core, int total)
    {
        if (core == null || total <= 0) return;
        if (HouseSupplyPad.IsStamped(core) || HouseSupplyPad.MatchesPad(core.transform.position))
            return;
        BlockMergeFace.ClearFromBlock(core);
        RangeMergeFace.ClearFromBlock(core);
        BlockFaceDigit.ApplyDigit(core, total, Color.white, 0.9f);
    }

    static void StampMergeNumbers(Dictionary<GameObject, int> absorbByCore)
    {
        if (absorbByCore == null) return;
        foreach (var kv in absorbByCore)
            StampMergeNumber(kv.Key, kv.Value);
    }

    void FinishBlockMergeAfterAbsorb(List<GameObject> cores, Dictionary<GameObject, int> absorbByCore, List<Vector3> cleared)
    {
        if (blockMergeFinishing) return;
        blockMergeFinishing = true;
        DOTween.Kill("BlockMerge");
        RangeBlastRangeFx.Cancel();
        OmniClearLineFx.Cancel();
        GameUtils.KillMergeVictimGlow();
        ChainClearFace.HideRouteHighlight(clones);
        ChainClearFace.HideRouteHighlight(blocks);
        BlockMergeMagnetSfx.Stop();
        BlockMergeFace.ClearFromBlocks(cores);
        BlockMergeFace.Disarm();
        RangeMergeFace.ClearFromBlocks(cores);
        RangeMergeFace.Disarm();
        StampMergeNumbers(absorbByCore);

        if (MergeOver10Focus.TryPlay(cores, absorbByCore, () => ContinueAfterMergeOver10(cleared)))
            return;

        ContinueAfterMergeOver10(cleared);
    }

    void ContinueAfterMergeOver10(List<Vector3> cleared)
    {
        passiveBlastRunning = false;
        if (TryFlushPendingPassiveBlast(cleared))
            return;

        if (cleared == null || cleared.Count == 0)
        {
            FinishLanding();
            return;
        }
        mergeColumnFallPending = true;
        QueueLocalColumnFallAfterClear(cleared);
    }

    void cubeDownEndType2(float distance){
        HighlightRecorder.OnPieceLanded();
        if (!Level1.IsClearTutorialRunning && !Level1.IsMoveKeyGuideRunning)
            HideTsCube();
        blockdown2();
        maxfill();
        ScheduleLandingFallback();
        if (DoubleDropFace.Armed)
        {
            SettleDoubleDropThenLand(distance);
            return;
        }
        if (RangeBlastFace.Armed)
        {
            StartRangeBlast();
            return;
        }
        if (PassiveSkillUtil.AnyArmed)
        {
            PassiveSkillUtil.StopPulseAndReset(clones);
            PassiveSkillUtil.DisarmAll();
            SkillMarkArt.EnsurePassiveGlow(clones);
            cubeDownEnd(distance);
            return;
        }
        if (BlockMergeFace.Armed || RangeMergeFace.Armed)
        {
            StartBlockMerge();
            return;
        }
        if (OmniClearFace.Armed || downCubeType == 7)
        {
            StartOmniClear();
            return;
        }
        if (ChainClearFace.Armed || downCubeType == 16)
        {
            StartChainClear();
            return;
        }
        if (GlobalCollapseFace.Armed || downCubeType == 9)
        {
            StartGlobalCollapse();
            return;
        }
        if(downCubeType==1){
            cubeDownEnd(distance);
        }else if(downCubeType==3){
            if (EnableGlobalBlockCollapse)
                autoMoveEvent(0);
            else
                cubeDownEnd(distance);
        }else if(downCubeType==4){
            autoMoveEvent2();
        }else if(downCubeType==5){
            autoMoveEvent3();
        }else if(downCubeType==2){
            if (reosXz.Count == 0)
            {
                cubeDownEnd(distance);
                return;
            }
            Sequence sequence = DOTween.Sequence();
            int noBoomCount = 0;
            foreach (var position in reosXz)
            {
                List<GameObject> objectsTop = new List<GameObject>();
                List<GameObject> objectsBottm = new List<GameObject>();
                foreach (GameObject block in blocks)
                {
                    Vector3 blockPosition = block.transform.position;
                    if (Math.Round(position.z) == Math.Round(blockPosition.z) && Math.Round(position.x) == Math.Round(blockPosition.x))
                    {
                        // if (blockPosition.y == position.y)
                        if(clones.Contains(block))
                        {
                            continue;
                        }
                        objectsBottm.Add(block);
                    }    
                }
                foreach (GameObject clone in clones)
                {
                    Vector3 clonePosition = clone.transform.position;
                    if (Math.Round(position.z) == Math.Round(clonePosition.z) && Math.Round(position.x) == Math.Round(clonePosition.x))
                    {
                        objectsTop.Add(clone);
                    }    
                    
                }
                objectsTop.Sort((a, b) => a.transform.position.y.CompareTo(b.transform.position.y));
                GameObject maxYCube = null;
                float y = -1f;
                if(objectsBottm.Count>0){
                    maxYCube= objectsBottm.OrderByDescending(cube => cube.transform.position.y).FirstOrDefault();
                    y = maxYCube.transform.position.y;
                }
        //     foreach (GameObject clone in clones)
        // {
        //     if (clone != null)
        //     {
        //         Vector3 currentPosition = clone.transform.position;
        //         if(currentPosition.y>15){
        //             StatusContant.GAMESTATUS=10;
        //             return;
        //         }
        //         Transform cubeTransform = clone.transform.Find("Cube");  
        //         cubeTransform.gameObject.AddComponent<Cube>();
        //         Renderer renderer = cubeTransform.GetComponent<Renderer>();
             
               
        //             renderer.material = staticMaterial;
        //             // renderer.material.color = new Color(.3f,.3f,0);
               
        //             // renderer.material = dynamicMaterial;
        //             // renderer.material.color = new Color(1,1,1);
                
        //     }
        // }
                for(var i=0;i<objectsTop.Count;i++){
                    var obj = objectsTop[i];
                    if(Math.Round(obj.transform.position.y)>y + i + 1){
                        noBoomCount++;
                        // StatusContant.UPDATEFLAG=2;
                        if(mangDownType==1){
                            sequence.Append(
                                obj.transform.DOMoveY(y + i + 1, .2f).SetEase(Ease.OutBounce).OnStart(() => 
                                {
                                    var key = elvels[elvelIndex];
                                    musicManager.PlayMoveMusic(key);
                                })
                            );
                        }
                        if(mangDownType==2){
                            sequence.Join(obj.transform.DOMoveY(y + i + 1, .5f).SetEase(Ease.OutBounce).OnStart(() => {
                                Debug.Log("Move Tween Started!");
                            }));
                        }
                    }
                }
            
            }  
            
            if (noBoomCount == 0)
            {
                StatusContant.UPDATEFLAG = 1;
                cubeDownEnd(distance);
                return;
            }

            sequence.OnComplete(() =>
                {
                    StatusContant.UPDATEFLAG=1;
                    FinishLanding();
                });  
        }
        
    }
    public void DoShake()//震动
    {
        // 落地震动在 blockdown2 中触发，避免在 checkBoom 阶段干扰下落逻辑
    }

    void EnsureBlockCycleMaterials()
    {
        if (blockCycleMaterials == null || blockCycleMaterials.Length < 3)
            blockCycleMaterials = new Material[3];

        if (blockCycleMaterials[0] == null)
            blockCycleMaterials[0] = Resources.Load<Material>("BlockCycle/BlockCycleMetal1");
        if (blockCycleMaterials[1] == null)
            blockCycleMaterials[1] = Resources.Load<Material>("BlockCycle/BlockCycleMetal2");
        if (blockCycleMaterials[2] == null)
            blockCycleMaterials[2] = Resources.Load<Material>("BlockCycle/BlockCycleMetal3");
    }

    public void CycleBlockMaterials()
    {
        EnsureBlockCycleMaterials();
        blockCycleMaterialIndex = (blockCycleMaterialIndex + 1) % blockCycleMaterials.Length;
        Material mat = blockCycleMaterials[blockCycleMaterialIndex];
        if (mat == null)
        {
            Debug.LogWarning("方块材质切换失败：材质未配置");
            return;
        }

        var applied = new HashSet<GameObject>();
        foreach (GameObject block in blocks)
            ApplyBlockCycleMaterial(block, mat, applied);
        foreach (GameObject block in clones)
            ApplyBlockCycleMaterial(block, mat, applied);
        foreach (GameObject block in clonesFront)
            ApplyBlockCycleMaterial(block, mat, applied);
    }

    void ApplyBlockCycleMaterial(GameObject block, Material mat, HashSet<GameObject> applied)
    {
        if (block == null || !applied.Add(block))
            return;
        GameUtils.SetBlockVisualMaterial(block.transform, mat);
    }

    void autoMoveEvent(float yMin){
        if (!EnableGlobalBlockCollapse)
            return;

        reosXz.Clear();
        List<GameObject> floating = GameUtils.GetFloatingBlocks(blocks,yMin);
            if (floating.Count > 0)
        {
            if (!ChapterUtil.UsesSidePilePlay)
                CollapseColorWashFx.Play();
            // 崩塌不再切歌；曲目播完才切方案/速度
        }

        foreach (GameObject f in floating)
        {
            if (f == null) continue;
            Vector3 blockPosition = f.transform.position;
            blockPosition.y -= 1f;
            bool exists = false;
            foreach (Vector3 p in reosXz)
            {
                if (Mathf.Round(p.x) == Mathf.Round(blockPosition.x)
                    && Mathf.Round(p.y) == Mathf.Round(blockPosition.y)
                    && Mathf.Round(p.z) == Mathf.Round(blockPosition.z))
                {
                    exists = true;
                    break;
                }
            }
            if (!exists)
                reosXz.Add(blockPosition);
        }
        autoMove();
    }

    /// <summary>消除/合并后：每个受影响列只塌一次，从最低空位往上整列摞实。</summary>
    void QueueLocalColumnFallAfterClear(List<Vector3> clearedCellPositions)
    {
        reosXz.Clear();
        var lowestHole = new Dictionary<(int x, int z), int>();
        foreach (Vector3 p in clearedCellPositions)
        {
            int x = Mathf.RoundToInt(p.x);
            int y = Mathf.RoundToInt(p.y);
            int z = Mathf.RoundToInt(p.z);
            var key = (x, z);
            if (!lowestHole.TryGetValue(key, out int hy) || y < hy)
                lowestHole[key] = y;
        }
        foreach (var kv in lowestHole)
            reosXz.Add(new Vector3(kv.Key.x, kv.Value, kv.Key.z));

        if (reosXz.Count == 0)
        {
            checkLineBoomActor();
            return;
        }

        StatusContant.GAMESTATUS = 2;
        autoMove();
    }

    void autoMove(){
        if (IsOverlayClearPaused())
        {
            DOVirtual.DelayedCall(0.05f, autoMove).SetId("ClearColumnFall");
            return;
        }
        if (reosXz.Count == 0)
        {
            mergeColumnFallPending = false;
            OnClearFallAnimationComplete();
            return;
        }
        bool playMergeFallSfx = mergeColumnFallPending;
        mergeColumnFallPending = false;
        ScheduleLandingFallback();
        Sequence sequence = DOTween.Sequence().SetId("ClearColumnFall");
        bool anyFell = false;
        bool fallSfxPlayed = false;
        foreach (var position in reosXz)
        {
            List<GameObject> objectsTop = new List<GameObject>();
            List<GameObject> objectsBottm = new List<GameObject>();
            int px = Mathf.RoundToInt(position.x);
            int py = Mathf.RoundToInt(position.y);
            int pz = Mathf.RoundToInt(position.z);
            foreach (GameObject block in blocks)
            {
                Vector3 blockPosition = block.transform.position;
                if (Mathf.RoundToInt(blockPosition.z) != pz || Mathf.RoundToInt(blockPosition.x) != px)
                    continue;
                int by = Mathf.RoundToInt(blockPosition.y);
                if (by == py)
                    continue;
                if (by > py)
                    objectsTop.Add(block);
                else
                    objectsBottm.Add(block);
            }
            
            objectsTop.Sort((a, b) => a.transform.position.y.CompareTo(b.transform.position.y));
            GameObject maxYCube = null;
            // 空列时支撑面视为地面下方一格，使 y+i+1 从 0 起堆
            float y = -1f;
            if(objectsBottm.Count>0){
                maxYCube= objectsBottm.OrderByDescending(cube => cube.transform.position.y).FirstOrDefault();
                y = maxYCube.transform.position.y;
                // 地下残留块不能当支撑
                if (y < -0.01f)
                    y = -1f;
            }
           
            float supportY = y;
            for (var i = 0; i < objectsTop.Count; i++)
            {
                var obj = objectsTop[i];
                if (obj == null) continue;

                // 不可消静态块：留在原位，并成为上方块的支撑面
                if (GameUtils.ShouldIgnoreGravity(obj))
                {
                    supportY = Mathf.Max(supportY, obj.transform.position.y);
                    continue;
                }

                float targetY = Mathf.Max(0f, supportY + 1f);
                GameObject landed = obj;
                float fromY = landed.transform.position.y;
                bool willFall = Mathf.Abs(fromY - targetY) > 0.01f;
                if (willFall)
                    anyFell = true;
                sequence.Join(landed.transform.DOMoveY(targetY, .5f).SetEase(Ease.OutBounce).OnStart(() => {
                    if (playMergeFallSfx && willFall && !fallSfxPlayed)
                    {
                        fallSfxPlayed = true;
                        BlockMergeMagnetSfx.PlayFall();
                    }
                }).OnComplete(() =>
                {
                    Vector3 pos = landed.transform.position;
                    pos.x = Mathf.Round(pos.x);
                    pos.y = Mathf.Max(0f, Mathf.Round(pos.y));
                    pos.z = Mathf.Round(pos.z);
                    landed.transform.position = pos;
                    if (willFall)
                    {
                        LandingDustFx.BurstAtContact(landed.transform);
                        if (playMergeFallSfx)
                            BlockMergeMagnetSfx.PlayLand();
                    }
                }));
                supportY = targetY;
            }
           
        }
        if (playMergeFallSfx && anyFell)
            BlockMergeMagnetSfx.PlayFall();
        sequence.OnComplete(() =>
        {
            ClampBlocksAboveGround();
            RestoreBoardPassiveStamps();
            if (anyFell && MusicManager.Instance != null)
                MusicManager.Instance.PlayDownMusic1();
            OnClearFallAnimationComplete();
        });  
    }

    /// <summary>局部列下落或全局崩塌动画结束后：大消除已走震塌则继续检测；否则进入消除检测链。</summary>
    void OnClearFallAnimationComplete()
    {
        GameUtils.RefreshPrefabStackDepth(blocks);
        RestoreBoardPassiveStamps();
        Level9LinePressure.Refresh(this);
        if (!isBoomCombe)
        {
            FinishLanding();
            return;
        }
        checkLineBoomActor();
    }

    static bool IsPassiveStampBlock(GameObject block)
    {
        if (block == null) return false;
        Cube cube = block.GetComponent<Cube>();
        return cube != null && cube.HasPassiveSkillStamp;
    }

    /// <summary>列塌落后只改位置：补回被动贴图和辉光，不重新走落位/发动。</summary>
    void RestoreBoardPassiveStamps()
    {
        if (blocks == null) return;
        var stamped = new List<GameObject>();
        for (int i = 0; i < blocks.Count; i++)
        {
            GameObject b = blocks[i];
            if (!IsPassiveStampBlock(b)) continue;
            GameUtils.RevealFaceDecals(b.transform);
            stamped.Add(b);
        }
        if (stamped.Count > 0)
            SkillMarkArt.EnsurePassiveGlow(stamped);
    }
    void foo(){

    }
    void boomSkillDoing(List<List<GameObject>> list)
    {
        if (list.Count==0)
        {
            checkLineBoomNext(1);
        }
        else
        {
        // DOVirtual.DelayedCall(0.05f, () =>
        //     {
                List<GameObject> lis1 = list[0];
                list.RemoveAt(0);
                boomSkillDoing(list);
                
                MainManager.PlayBoom(lis1);
                NotePassiveCleared(lis1);
                GameUtils.StripAndHitClearHp(lis1);
                foreach (GameObject a in lis1)
                {
                    if (a == null) continue;
                    blocks.Remove(a);
                    HouseSupplyPad.ReturnClearedBlock(a);
                }
                foreach (GameObject b in lis1)
                {
                    Vector3 currentPosition = b.transform.position;
                    Color blockColor = GameUtils.GetBlockVisualColor(b.transform);
                    explosionController.ExplodeAtPosition(currentPosition, blockColor, 4f);
                }
                // length+=result.Count;
                // lightSkill(result,++index,length);
            // });
        }
        
    }
    void queryBoom(List<List<GameObject>> list,float fange)
    {
        List<GameObject> result = new List<GameObject>();
        foreach (GameObject b in clones)
        {
            result = LightningSearch.GetBlocksInRange(blocks, b, fange);

            // 👉 已存在的全部方块
            var exist = list.SelectMany(x => x).ToHashSet();

            // 👉 过滤 + 去重
            result = result
                .Where(x => x != null && !exist.Contains(x))
                .Distinct()
                .ToList();

            // 👉 只有有内容才加入
            if (result.Count > 0)
            {
                list.Add(result);
            }
        }
        if (fange<3)
        {
            DOVirtual.DelayedCall(0.1f, () =>
            {
                fange++;
                queryBoom(list,fange);
                // MainManager.KillMusic(index);
                // MainManager.PlayBoom(result);
                foreach (GameObject b in result)
                {
                    GameUtils.ShowBlockVisual(b.transform);
                    Transform visual = GameUtils.GetBlockVisualRoot(b.transform);
                    if (visual == null) continue;

                    foreach (Renderer renderer in visual.GetComponentsInChildren<Renderer>(true))
                    {
                        renderer.material.color = Color.white;
                        renderer.material.SetColor("_EmissionColor", Color.white * 3f);
                    }
                }

                // length+=result.Count;
                // lightSkill(result,++index,length);
            });
        }
        else
        {
            Sequence seq = DOTween.Sequence();
            
            foreach (List<GameObject> blist in list)
            {
                foreach (GameObject aobj in blist)
                {
                    seq.Join(
                        aobj.transform.DOScale(.8f, 0.2f)
                            .SetLoops(2, LoopType.Yoyo)
                    );
                }
            }
            seq.AppendCallback(() =>
            {
                MainManager.KillMusic(1);
                boomSkillDoing(list);
            });
            
        }
        

    }
     void boomSkill()
    {
        List<List<GameObject>> result =new List<List<GameObject>>();
        
        queryBoom(result,1);
    }    
    void lightSkill(List<GameObject> resultClones,int index,int length)
    {
        List<GameObject> result = new List<GameObject>();
        HashSet<GameObject> currentGroup = new HashSet<GameObject>(resultClones);
        foreach (GameObject clone in resultClones)
        {
            List<GameObject> result1 = LightningSearch.GetNeighbors(blocks,clone,currentGroup);
            result.AddRange(result1);
        }
        
        foreach (GameObject b in result)
        {
            Color blockColor = GameUtils.GetBlockVisualColor(b.transform);
            Vector3 currentPosition = b.transform.position;
            explosionController.ExplodeAtPosition(currentPosition, blockColor, 4f);
                
            
        }
            if (result.Count!=0)
            {
                
                DOVirtual.DelayedCall(0.03f, () =>
                {
                    MainManager.KillMusic(index);
                    MainManager.PlayBoom(result);
                    NotePassiveCleared(result);
                    GameUtils.StripAndHitClearHp(result);
                    foreach (GameObject a in result)
                    {
                        if (a == null) continue;
                        blocks.Remove(a);
                        HouseSupplyPad.ReturnClearedBlock(a);
                    }
                    length+=result.Count;
                    lightSkill(result,++index,length);
                });
            }
            else
            {
                checkLineBoomNext(1);
            }
        
        
        
         
    }
    void FinishLanding()
    {
        DoubleDropFace.ClearFromBlocks(clones);
        DoubleDropFace.ClearFromBlocks(blocks);
        DoubleDropFace.Disarm();
        clones.Clear();
        DOTween.Kill("LandingFallback");
        completedCount = 0;
        animationCount = 0;
        AtmosphereLightCycle.CycleNext();
        Level8PushWall.OnBlockLanded();
        if (Level1.AwaitingColLineClear)
            SnapBlocksToGrid();
        GameUtils.RefreshPrefabStackDepth(blocks);
        MitBitSfxRuntime.ResetHudFlyNoteRound();
        AnalyticsManager.Instance?.CountBlockPlaced();
        bool overflowed = HasSidePileOverflow();
        if (CullLevel9Overflow())
        {
            HoldZoomCamera.ReleaseFxHold();
            return;
        }
        if (!overflowed)
            overflowDeductEach = 1;
        Level9LinePressure.Refresh(this);
        checkLineBoomActor();
        PlayLandingSoundIfNeeded();
    }

    void FinishBoomChain()
    {
        HighlightRecorder.OnRoundQuiet();
        MitBitSfxRuntime.ResetHudFlyNoteRound();
        DOTween.Kill("LandingFallback");
        DOTween.Kill("BoomFallback");
        DOTween.Kill("GamePlay");
        int endedCombo = killCount;
        if (endedCombo >= 2)
            AtmosphereProxy.OnClearComboEnd(endedCombo);
        // 第三章：落地消除链结束；仅连消/多消时收回 Quad3 已画曲线
        if (endedCombo >= 1)
            Chapter3CurveBackdrop.OnClearChainEnd(endedCombo);

        isBoomCombe = false;
        isDownboom = false;
        isCombed = false;
        killCount = 0;
        ViewDepthOcclusion.EndClearing();
        shakeNum = 0;
        reosXz.Clear();
        ResetKillBars();
        EndlessSpecialBlocks.EnsureQuotaForCurrentScheme();

        // 连消/多消也要在出下一块之前把第 3 关的墙队列刷掉
        Level2StageReveal.OnClearChainEnded();

        // 通关演出已开始：不再开新块
        if (StatusContant.FLAG == 2 || StatusContant.UPDATEFLAG == 2)
        {
            HoldZoomCamera.ReleaseFxHold();
            ClearFastDropHoldState();
            clones?.Clear();
            return;
        }

        StatusContant.GAMESTATUS = 1;
        if (TryFlushPendingPassiveBlast())
            return;
        HoldZoomCamera.ReleaseFxHold();
        if (InterceptBoomChainFinish != null && InterceptBoomChainFinish.Invoke())
            return;
        DOTween.Kill("LineClearFx");
        if (Level3RotateUnlock.TryBeginAfterClear())
            return;
        if (endedCombo >= 1)
            Level3RotateUnlock.AdvanceAxisAfterClear();
        if (CullLevel9Overflow())
            return;
        Level9LinePressure.Refresh(this);
        if (endedCombo >= 1 && Level1.TryHoldLevel4RecycleHint())
            return;
        CreateBox();
    }

    void ResetKillBars()
    {
        if (kill3Bar != null)
        {
            kill3Bar.DOKill();
            kill3Bar.fillAmount = 0f;
        }
        if (kill4Bar != null)
        {
            kill4Bar.DOKill();
            kill4Bar.fillAmount = 0f;
        }
        if (killtotalBar != null)
        {
            killtotalBar.DOKill();
            killtotalBar.fillAmount = 0f;
        }
    }

    void ScheduleLandingFallback(float delay = 3f)
    {
        DOTween.Kill("LandingFallback");
        DOVirtual.DelayedCall(delay, () =>
        {
            if (StatusContant.GAMESTATUS != 2 || StatusContant.UPDATEFLAG != 1)
                return;
            if (IsOverlayClearPaused())
            {
                ScheduleLandingFallback(2f);
                return;
            }
            Debug.LogWarning("Landing fallback: forcing next box");
            isBoomCombe = false;
            isDownboom = false;
            isCombed = false;
            StatusContant.GAMESTATUS = 1;
            HoldZoomCamera.ReleaseFxHold();
            CreateBox();
            Level2StageReveal.OnClearChainEnded();
        }).SetId("LandingFallback");
    }

    void ScheduleBoomFallback(float delay = 4f)
    {
        DOTween.Kill("BoomFallback");
        DOVirtual.DelayedCall(delay, () =>
        {
            if (StatusContant.GAMESTATUS == 2 && (isBoomCombe || isCombed))
            {
                Debug.LogWarning("Boom fallback: forcing next box");
                FinishBoomChain();
            }
        }).SetId("BoomFallback");
    }

    void OnSequenceComplete()
    {
        if (StatusContant.skillStatus==1)
        {
            lightSkill(clones,1,0);
        }
        else if(StatusContant.skillStatus==2)
        {
            boomSkill();
        }
        else
        {
            completedCount++;
            if (completedCount == animationCount)
            {
                
                // var result =  checkLineBoom();
                // checkLineBoomNext(result);
                checkLineBoomActor();
            }
        }
        
    }
    void nextUp()
    {
        StatusContant.GAMESTATUS = 2;
        autoMove();
    }
    void commitCubes()
    {
        FinishBoomChain();
    }
    void nextUpNew()
    {
        if(StatusContant.GAMESTATUS==2)
            FinishBoomChain();
    }
    void checkLineBoomNext(int index){
            if (Level1.AwaitingColLineClear && !Level1.ColLineClearDone)
            {
                StatusContant.GAMESTATUS = 1;
                HoldZoomCamera.ReleaseFxHold();
                return;
            }
        nextUpNew();
    }
    void skillShakeGround(){
        RunAfterFxZoom(() =>
        {
        // float threshold = 1f;
        // Color c =  new Color(1f, 1f, 1f);
        // // skyboxMaterial.SetColor("_Tint", new Color(1f, 1f, 1f));
        // foreach (var r in blocks)
        // {
        //     if (r == null) continue;
        //     float y = r.transform.position.y;
        //     Transform cubeTransform = r.transform.Find("Cube"); 
        //     Renderer renderer = cubeTransform.GetComponent<Renderer>();
        //     Color ctemp= renderer.material.color;
        //     renderer.material = shakeMaterial;
        //     renderer.material.color = ctemp;
        // }
        
        // DOTween.To(
        //     () => skyboxMaterial.GetColor("_Tint"),
        //     x => skyboxMaterial.SetColor("_Tint", x),
        //     c,
        //     1f
        // );
        
        Sequence seq = DOTween.Sequence();
            MainManager.ShakeMusic();
            if (blocks.Count == 0)
            {
                FinishBoomChain();
                return;
            }
            foreach (var b in blocks)
            {
                if (b == null) continue;
                if (GameUtils.ShouldIgnoreGravity(b)) continue;

                Transform t = b.transform;

                Vector3 startPos = t.position;
                Vector3 upPos = startPos + Vector3.up * 1f;

                t.DOKill(); // 防止叠加动画

                Sequence one = DOTween.Sequence();

                one.Append(t.DOMove(upPos, 0.15f).SetEase(Ease.OutQuad));
                one.Append(t.DOMove(startPos, 0.07f).SetEase(Ease.InQuad));

                seq.Join(one); // ⭐ 同时播放
            }

            seq.OnComplete(() =>
            {
                if (EnableGlobalBlockCollapse)
                    autoMoveEvent(0);
                else
                    checkLineBoomActor();
            });
        // DOTween.To(() => threshold, x => threshold = x, 10f, .1f)
            // .OnUpdate(() =>
            // {
            //     foreach (var r in blocks)
            //     {
            //         if (r == null) continue;

            //         float y = r.transform.position.y;
            //         Transform cubeTransform = r.transform.Find("Cube"); 
            //         Renderer renderer = cubeTransform.GetComponent<Renderer>();
            //         if (y <= threshold)
                         
            //             renderer.material.color = Color.red;
            //         else
            //             renderer.material.color = Color.white;
            //     }
            // })
            // .OnComplete(()=>{
                
                
            // });
        
        });
    }
    void skillTimeStopGround(){
        // float threshold = 1f;
        // Color c =  new Color(0/255f, 43/255f, 43/255f);
        // // skyboxMaterial.SetColor("_Tint", new Color(1f, 1f, 1f));
        
        
        // DOTween.To(
        //     () => skyboxMaterial.GetColor("_Tint"),
        //     x => skyboxMaterial.SetColor("_Tint", x),
        //     c,
        //     1f
        // );
        MainManager.ShakeMusic();
        // DOTween.To(() => threshold, x => threshold = x, 10f, .1f)
            // .OnUpdate(() =>
            // {
            //     foreach (var r in blocks)
            //     {
            //         if (r == null) continue;

            //         float y = r.transform.position.y;
            //         Transform cubeTransform = r.transform.Find("Cube"); 
            //         Renderer renderer = cubeTransform.GetComponent<Renderer>();
            //         if (y <= threshold)
                         
            //             renderer.material.color = Color.red;
            //         else
            //             renderer.material.color = Color.white;
            //     }
            // })
            // .OnComplete(()=>{
                
                autoMoveTimeStopEvent();
            // });
        
    }
    void autoMoveTimeStopEvent(){
        Sequence seq = DOTween.Sequence();
        Camera cam = Camera.main;
        if (cam == null)
        {
            Debug.LogWarning("没有找到 MainCamera！");
            return;
        }
        // seq.Append(cam.transform.DOLocalMoveZ(-300, 0.4f).SetEase(Ease.OutQuad).OnComplete(()=>{
        //     foreach (var r in blocks)
        //     {
        //         if (r == null) continue;
        //         float y = r.transform.position.y;
        //         Transform cubeTransform = r.transform.Find("Cube"); 
        //         Renderer renderer = cubeTransform.GetComponent<Renderer>();
        //         Color ctemp= renderer.material.color;
        //         renderer.material = TimeStopMaterial;
        //         renderer.material.color = ctemp;
        //     }
        // })); // 局部Z到100
        // seq.Append(cam.transform.DOLocalMoveZ(-50, .1f).SetEase(Ease.OutQuad));  // 局部Z到50

        // seq.OnComplete(() =>
        // {
            ManycubeDown();
            Debug.Log("相机缩放动画完成！");
        // });
        // Camera.main.transform.DOShakePosition(2f, 0.2f, 10, 90, false, true).OnComplete(() =>
        // {
        //     foreach (var r in blocks)
        //         {
        //             if (r == null) continue;
        //             float y = r.transform.position.y;
        //             Transform cubeTransform = r.transform.Find("Cube"); 
        //             Renderer renderer = cubeTransform.GetComponent<Renderer>();
        //                 Color ctemp= renderer.material.color;
        //             renderer.material = staticMaterial;
        //             renderer.material.color = ctemp;
        //         }
        //         // skyboxMaterial.SetColor("_Tint", new Color(0f, 0f, 0f));
        //     DOTween.To(
        //         () => skyboxMaterial.GetColor("_Tint"),
        //         x => skyboxMaterial.SetColor("_Tint", x),
        //         new Color(0f, 0f, 0f),
        //         1f
        //     );
        //     // 在这里执行震动结束后的逻辑
        // });
    
    }
    void ManycubeDown()
    {
        
        // int num = UnityEngine.Random.Range(16, 20);
        // List<GameObject> objList = new List<GameObject>();
        // List<GameObject> boomCubeList = new List<GameObject>();
        // List<float> maxYList = new List<float>();
        // for (int i=0;i<num;i++)
        // {
        //     int randomX = UnityEngine.Random.Range(-4, 5);
        //     int randomZ = UnityEngine.Random.Range(-4, 5);
        //     Vector3 randomPos = new Vector3(randomX, 15f, randomZ);
        //     GameObject clone = FlyingBlockManager.Instance.SpawnAndFly(randomPos, Vector3.one);
        //     // GameObject clone = PlayBlockPool.GetCube(randomPos, Quaternion.identity);
        //     // Transform cubeTransform = clone.transform.Find("Cube");
        //     // // cubeTransform.gameObject.SetActive(false);
        //     // // Transform boom = clone.transform.Find("boom");
        //     // // boom.gameObject.SetActive(true);
        //     // Renderer renderer = cubeTransform.GetComponent<Renderer>();
        //     // if (renderer != null)
        //     // {
        //     //     // renderer.material = TimeStopMaterial; // 注意：material 会实例化材质
        //     // }
        //     float maxY = -1f;
        //     GameObject boomCube=null;
        //     foreach (GameObject block in blocks)
        //     {
        //         Vector3 blockPosition = block.transform.position;
        //         if (randomPos.x==Math.Round(blockPosition.x)&&randomPos.z==Math.Round(blockPosition.z))
        //         {
        //             if (blockPosition.y>maxY)
        //             {
        //                 maxY = blockPosition.y;
        //                 boomCube=block;
        //             }
        //         }
        //     }   
        //     // float delay = UnityEngine.Random.Range(.5f, 2f);
        //     boomCubeList.Add(boomCube);
        //     maxYList.Add(maxY);
        //     objList.Add(clone);
        //     // sequence.AppendInterval(delay);  // 在 sequence 内延迟
        // }
        
        // DOVirtual.DelayedCall(1, () =>
        //     {   
        //         Sequence sequence = DOTween.Sequence();
        //         int index = 0;
        //         foreach (GameObject fLYobj in objList)
        //         {
        //             float maxY =maxYList[index];
        //             GameObject boomCube=boomCubeList[index];
        //             sequence.Append(
        //                 fLYobj.transform.DOMoveY(maxY+1, .2f)
        //                 .SetEase(Ease.OutQuad)
        //                 .OnStart(() =>
        //                 {
        //                         MainManager.speedDownMusic();
        //                 })
        //                 .OnComplete(() =>
        //                 {
        //                     if (boomCube!=null)
        //                     {
                                
        //                         MainManager.KillMusic();
        //                         // boomCube.GetComponent<BlockController>().TriggerExplosion();
        //                         Vector3 currentPosition = boomCube.transform.position;
        //                         explosionController.ExplodeAtPosition(currentPosition,1);
        //                         PlayBlockPool.ReturnCube(boomCube);
        //                         blocks.Remove(boomCube);
        //                     }
        //                     fLYobj.SetActive(false);
        //                     DOVirtual.DelayedCall(1, () =>
        //                     {
        //                         Destroy(fLYobj);
        //                     });
                            
        //                 })
        //             );
        //             index++;
        //         }
        //         sequence.OnComplete(() =>
        //         {
        //             foreach (var r in blocks)
        //                 {
        //                     if (r == null) continue;
        //                     Transform cubeTransform = r.transform.Find("Cube"); 
        //                     Renderer renderer = cubeTransform.GetComponent<Renderer>();
        //                     Color ctemp= renderer.material.color;
        //                     renderer.material = staticMaterial;
        //                     renderer.material.color = ctemp;
        //                 }
        //                 // skyboxMaterial.SetColor("_Tint", new Color(0f, 0f, 0f));
        //             DOTween.To(
        //                 () => skyboxMaterial.GetColor("_Tint"),
        //                 x => skyboxMaterial.SetColor("_Tint", x),
        //                 new Color(0f, 0f, 0f),
        //                 1f
        //             );
        //             autoMove();
        //         });
        //     });
        // AtmosphereProxy.SetTracksPitch(.5f);  
        // SlowBorderController.Instance.Play(killCount);
        killCount=0;
        if (EnableGlobalBlockCollapse)
            autoMove();
        
    }
    void BoomNextSetup(List<GameObject> rblock,List<List<GameObject>> result)
    {
        List<GameObject> desList = new List<GameObject>();
        foreach (GameObject rts in rblock)
        {
            if (rts == null) continue;
            desList.Add(rts);
        }
        GameUtils.StripAndHitClearHp(desList);
        if (desList.Count == 0)
        {
            BoomSetup(result);
            return;
        }
        killCount++;
        // 旧技能链路径：按块数粗估行数，并驱动 BGM
        int approxLines = Mathf.Max(1, desList.Count / 10);
        AtmosphereProxy.OnClearReact(approxLines, killCount, desList.Count);
        // 仅连消才刷统一色；首次普通消除不变色
        if (killCount >= 2 && !ChapterUtil.UsesChapter2BlockColors)
        {
            GameUtils.EnablePostClearGrayFromPlayer(this);
            Chapter3CurveBackdrop.NotifySpecialClear();
        }

        float time = (0.1f-killCount*.01f)<0.01f?0.01f:(0.5f-killCount*.1f);
        DOVirtual.DelayedCall(time, () =>
            {
                BlockExplosion fx = EnsureExplosionController();
                foreach (GameObject b in desList)
                {
                    if (b == null) continue;
                    if (fx != null)
                    {
                        Color blockColor = GameUtils.GetBlockVisualColor(b.transform);
                        fx.ExplodeAtPosition(b.transform.position, blockColor, 4f);
                    }
                }
                if (desList.Count > 0)
                {
                    Color c = GameUtils.GetBlockVisualColor(desList[0].transform);
                    if (SlowBorderPowerController.Instance != null)
                        SlowBorderPowerController.Instance.SetColor(c);
                    AtmosphereProxy.SetTheme(c);
                }
                MainManager.KillMusic(ComboPraiseText.ResolveLevel(killCount, approxLines));
                MainManager.PlayBoom(desList, killCount, approxLines);
                NotePassiveCleared(desList);
                foreach (GameObject b in desList)
                {
                    if (b == null) continue;
                    blocks.Remove(b);
                    clones.Remove(b);
                    HouseSupplyPad.ReturnClearedBlock(b);
                }  
                DOVirtual.DelayedCall(0.1f, () =>
                {
                    if (TryFlushPendingPassiveBlast())
                        return;
                    BoomSetup(result);
                });
            });
                
    }
    void RestoreCameraHome()
    {
        camClearEpoch++;
        HoldZoomCamera.NotifyExternalSnapHome();
        DOTween.Kill(CamClearHoldId);
        DOTween.Kill(CamClearMoveId);
        Camera cam = Camera.main;
        if (cam != null && cameraHomeCaptured)
        {
            cam.transform.localPosition = ResolveCameraHomeLocalPos();
            cam.transform.localRotation = normalRot;
        }
    }

    /// <summary>
    /// 消除后镜头推近 / 回位：非线性减速刹车，并轻微过冲回弹。
    /// </summary>
    void TweenCameraPose(Vector3 targetLocalPos, Quaternion targetLocalRot, float duration)
    {
        if (HoldZoomCamera.IsHeld) return;
        Camera cam = Camera.main;
        if (cam == null) return;

        DOTween.Kill(CamClearMoveId);
        Sequence seq = DOTween.Sequence().SetUpdate(true).SetId(CamClearMoveId);
        seq.Join(cam.transform.DOLocalMove(targetLocalPos, duration)
            .SetEase(Ease.OutBack, CamClearOvershoot));
        seq.Join(cam.transform.DOLocalRotateQuaternion(targetLocalRot, duration)
            .SetEase(Ease.InOutCubic));
    }

    void BeginCamHoldUntilHudFlyIdle(int epoch)
    {
        if (HoldZoomCamera.IsHeld) return;
        if (GoldCoinBurstFx.IsBusy || ScoreNumberBurstFx.IsBusy)
        {
            WaitHudFlyIdleThenReturn(epoch);
            return;
        }

        DOTween.Kill(CamClearHoldId);
        DOVirtual.DelayedCall(CamClearFlyGraceSeconds, () =>
        {
            if (epoch != camClearEpoch) return;
            if (HoldZoomCamera.IsHeld) return;
            WaitHudFlyIdleThenReturn(epoch);
        }).SetId(CamClearHoldId).SetUpdate(true);
    }

    void WaitHudFlyIdleThenReturn(int epoch)
    {
        WaitHudFlyIdle(() =>
        {
            if (epoch != camClearEpoch) return;
            if (HoldZoomCamera.IsHeld) return;
            TweenCameraPose(ResolveCameraHomeLocalPos(), normalRot, CamClearReturnDuration);
            Chapter2Quad2ClearMove.ReturnHome(CamClearReturnDuration, CamClearOvershoot);
        });
    }

    static void WaitHudFlyIdle(System.Action done)
    {
        if (done == null) return;
        bool goldDone = false;
        bool scoreDone = false;
        void tryFire()
        {
            if (goldDone && scoreDone)
                done();
        }
        GoldCoinBurstFx.WaitUntilIdle(() => { goldDone = true; tryFire(); });
        ScoreNumberBurstFx.WaitUntilIdle(() => { scoreDone = true; tryFire(); });
    }

    /// <summary>开局/结算等：立刻取消延时，镜头回常位。</summary>
    void ResetCameraToNormalImmediate()
    {
        CaptureCameraHomeIfNeeded();
        RestoreCameraHome();
        TweenCameraPose(ResolveCameraHomeLocalPos(), normalRot, CamClearReturnDuration);
        Chapter2Quad2ClearMove.KillAndSnapHome();
    }

    BlockExplosion EnsureExplosionController()
    {
        if (explosionController != null)
            return explosionController;

        explosionController = FindObjectOfType<BlockExplosion>(true);
        if (explosionController != null && !explosionController.gameObject.activeSelf)
            explosionController.gameObject.SetActive(true);

        return explosionController;
    }

    void BoomSetup(List<List<GameObject>> result)
    {
        FinishBoomChain();
    }
    void PlayLineClearPresentation(List<GameObject> desList, int lineCount = 1, int xyLineCount = 0, int zyLineCount = 0, bool asRowColClear = false)
    {
        isBoomCombe = true;
        if (Level8PushWall.MatchesLevel7Platform)
            HoldZoomCamera.DropFxLock();
        if (!Level8PushWall.MatchesLevel7Platform)
        {
            HoldZoomCamera.HoldForFx();
            Level8PushWall.HideWallForFx();
        }
        ScheduleBoomFallback();
        ViewDepthOcclusion.NotifyClearing(desList);
        Level2StageReveal.NotifyLineClear(desList);
        Level3RotateUnlock.NotifyLineClear();

        if (asRowColClear)
        {
            lineCount = 1;
            xyLineCount = 0;
            zyLineCount = 0;
        }

        killCount++;
        AtmosphereProxy.OnClearReact(Mathf.Max(1, lineCount), killCount, desList != null ? desList.Count : 0);

        int distinctYs = 0;
        if (desList != null && desList.Count > 0)
        {
            var ys = new HashSet<int>();
            foreach (GameObject b in desList)
            {
                if (b == null) continue;
                ys.Add(Mathf.RoundToInt(b.transform.position.y));
            }
            distinctYs = ys.Count;
        }
        if (asRowColClear)
            distinctYs = 1;

        // 无限模式：单次消 ≥2 排切独立场景
        EndlessMode.OnLineClear(lineCount, distinctYs);

        bool multiRow = !asRowColClear && (lineCount >= 2 || distinctYs >= 2 || desList.Count >= CollapseMinClearCount);
        bool isCombo = killCount >= 2;
        bool chapter3StrokeRecolor = ChapterUtil.UsesChapter3Scene && !EndlessMode.Active;
        // 第二章曲线场景：每次消除跟刚画的线同色。其它关：连消/多消才整场变色。
        bool shouldThemeRecolor = !ChapterUtil.UsesChapter2BlockColors
            && !EndlessMode.Active
            && GameUtils.PlayColorThemeEnabled
            && (chapter3StrokeRecolor || multiRow || isCombo);
        // 曲线收回只认：连消，或一次消 ≥2 行（不要用 distinctYs/块数，避免单消误缩）
        bool shouldRetractCurves = isCombo || lineCount >= 2;

        // 先记下消除块原色，供普通消除爆炸用（变色前采样）
        var fxData = new List<(Vector3 pos, Color color)>(desList.Count);
        foreach (GameObject b in desList)
        {
            if (b == null || HouseSupplyPad.IsHouseClearBlock(b)) continue;
            fxData.Add((b.transform.position, ResolveClearBoomColor(b)));
        }
        GoldCoinBurstFx.PlayFromBlocks(desList);
        HouseSupplyPad.PlayClearPopVisual(desList);

        Color clearColor = Color.white;
        if (shouldThemeRecolor)
        {
            clearColor = chapter3StrokeRecolor
                ? GameUtils.ProcessMultiClearThemeColor(Chapter3CurveBackdrop.LastStrokeColor)
                : GameUtils.NextMultiClearThemeColor();
            GameUtils.EnableForcedPlayColorFromPlayer(this, clearColor);
            GameUtils.PaintClearRowRandomColor(desList, clearColor);
            if (SlowBorderPowerController.Instance != null)
                SlowBorderPowerController.Instance.SetColor(clearColor);
            AtmosphereProxy.SetTheme(clearColor);
            if (chapter3StrokeRecolor || multiRow || isCombo)
                Chapter3CurveBackdrop.SetBackdropColor(clearColor);
        }
        if (shouldRetractCurves)
            Chapter3CurveBackdrop.NotifySpecialClear();

        foreach (GameObject b in desList)
        {
            if (b == null) continue;
            Cube attr = b.GetComponent<Cube>();
            if (attr != null && attr.type == 2)
                flyToUI.Fly(b, attr);
        }

        // 多行：场上原块高亮后消失。高分大消除（≥40）仍走碎块爆炸，总分飞入 UI 不变。
        bool multiLineClear = !asRowColClear && (lineCount >= 2 || distinctYs >= 2);
        bool bigScoreBatch = ScoreNumberBurstFx.IsBigBatch(desList);
        bool useParticleBurst = !multiLineClear && EndlessMode.Active
            && ShouldGlobalCollapse(xyLineCount, zyLineCount, killCount);

        if (multiLineClear && !bigScoreBatch)
        {
            GameUtils.PlayClearHighlightVanish(desList);
        }
        else if (useParticleBurst)
        {
            Color particleColor = shouldThemeRecolor
                ? clearColor
                : (fxData.Count > 0 ? fxData[0].color : Color.white);
            if (shouldThemeRecolor)
                particleColor = GameUtils.ApplyMultiClearParticleBoost(particleColor);
            CubeParticleBurstFx.BurstBlocksGameplay(NonHouseClearBlocks(desList), particleColor);
        }
        else
        {
            foreach (GameObject c in desList)
            {
                if (c == null || HouseSupplyPad.IsHouseClearBlock(c)) continue;
                GameUtils.ShowBoomVisual(c.transform);
            }

            BlockExplosion fx = EnsureExplosionController();
            foreach (var item in fxData)
            {
                Color boomColor = shouldThemeRecolor ? clearColor : item.color;
                if (fx != null)
                    fx.ExplodeAtPosition(item.pos, boomColor, 4f);
            }

            if (!shouldThemeRecolor && !EndlessMode.Active && desList.Count > 0 && fxData.Count > 0)
            {
                Color c = fxData[0].color;
                if (SlowBorderPowerController.Instance != null)
                    SlowBorderPowerController.Instance.SetColor(c);
                AtmosphereProxy.SetTheme(c);
            }
        }
    }

    static List<GameObject> NonHouseClearBlocks(List<GameObject> blocks)
    {
        var list = new List<GameObject>();
        if (blocks == null) return list;
        for (int i = 0; i < blocks.Count; i++)
        {
            GameObject b = blocks[i];
            if (b == null || HouseSupplyPad.IsHouseClearBlock(b)) continue;
            list.Add(b);
        }
        return list;
    }

    /// <summary>消除爆炸取色：优先方块当前外观色；读到近白时退回玩法色 / Cube 记录色。</summary>
    static Color ResolveClearBoomColor(GameObject block)
    {
        if (block == null)
            return GameUtils.GetActivePlayColor();

        Color c = GameUtils.GetBlockVisualColor(block.transform);
        if (IsNearWhite(c))
        {
            Cube cube = block.GetComponent<Cube>();
            if (cube != null && cube.originalColor.maxColorComponent > 0.05f && !IsNearWhite(cube.originalColor))
                c = cube.originalColor;
            else
                c = GameUtils.GetActivePlayColor();
        }
        c.a = 1f;
        return c;
    }

    static bool IsNearWhite(Color c)
    {
        return c.r > 0.92f && c.g > 0.92f && c.b > 0.92f;
    }

    void ApplyLineClearRemoval(List<GameObject> desList, int lineCount = 1, List<int> lineBases = null)
    {
        // 移除前取每条满行的高度基数；多排时每排×20 再相加
        if (lineBases == null || lineBases.Count == 0)
        {
            lineBases = TetrisChecker.GetFullLineHeightBases(blocks);
            if (lineBases == null || lineBases.Count == 0)
            {
                int fallback = TetrisChecker.SumUniqueBlockHeightBases(desList);
                lineBases = fallback > 0 ? new List<int> { fallback } : new List<int>();
            }
        }
        MainManager.KillMusic(ComboPraiseText.ResolveLevel(killCount, lineCount));
        if (lineCount > 0)
            AnalyticsManager.Instance?.CountLineClear(lineCount);
        try
        {
            MainManager.PlayBoom(desList, killCount, lineCount, lineBases);
        }
        finally
        {
            if (desList != null)
            {
                for (int i = 0; i < desList.Count; i++)
                {
                    GameObject b = desList[i];
                    if (b == null) continue;
                    EndlessSpecialBlocks.Unregister(b);
                    while (blocks.Remove(b)) { }
                    clones.Remove(b);
                    HouseSupplyPad.ReturnClearedBlock(b);
                }
            }
        }
        LevelClearPass.FlushPendingVictory();
        Chapter3TimedClearMode.FlushPendingVictory();
    }

    /// <summary>全局崩塌：单次超过两排或两列，或连消第三次。</summary>
    static bool ShouldGlobalCollapse(int xyLineCount, int zyLineCount, int comboStep = 0)
    {
        return xyLineCount >= CollapseMinLinesPerAxis
            || zyLineCount >= CollapseMinLinesPerAxis
            || comboStep >= 3;
    }

    /// <summary>对当前盘面立刻做一次满行检测（第 5 关开局演示崩塌）。</summary>
    public void TriggerSettledLineClear()
    {
        StatusContant.GAMESTATUS = 2;
        checkLineBoomActor();
    }

    void checkLineBoomActor(){
        if (IsOverlayClearPaused())
        {
            DOVirtual.DelayedCall(0.05f, checkLineBoomActor).SetId("LineClearFx");
            return;
        }
        if (!Level1.IsClearTutorialRunning && !Level1.IsMoveKeyGuideRunning)
            HideTsCube();
        reosXz.Clear();

        var eval = TetrisChecker.EvaluateFullLineClear(blocks);
        List<GameObject> desList = eval.destroyBlocks;
        List<GameObject> digitHits = eval.digitHitBlocks;
        StripAndEnqueueProtected(desList);
        if (desList.Count == 0 && (digitHits == null || digitHits.Count == 0))
        {
            if (TryFlushPendingPassiveBlast())
                return;
            EndlessSpecialBlocks.EnsureQuotaForCurrentScheme();
            checkLineBoomNext(0);
            return;
        }

        int lineCount = Mathf.Max(1, eval.lineCount);
        int xyLines = eval.xyLineCount;
        int zyLines = eval.zyLineCount;
        RunAfterFxZoom(() =>
        {
            PlayLineClearPresentation(desList, lineCount, xyLines, zyLines);

            if (Level1.AwaitingColLineClear)
                Level1.NotifyColLineClear();

            var clearedCells = new List<Vector3>(desList.Count);
            foreach (GameObject b in desList)
            {
                if (b == null) continue;
                clearedCells.Add(b.transform.position);
            }

            List<int> lineBases = eval.lineHeightBases;
            int clearLines = lineCount;
            float fxWait = lineCount >= 2 ? 0.3f : 0.08f;
            DOVirtual.DelayedCall(fxWait, () =>
            {
                try
                {
                    NotePassiveCleared(desList);
                    ApplyLineClearRemoval(desList, clearLines, lineBases);
                    GameUtils.ApplyClearHpHits(digitHits);
                    // 仅数字扣血、没有炸掉任何块：行仍满，不能立刻再判消，否则会死循环
                    if (desList.Count == 0)
                    {
                        FinishBoomChain();
                        return;
                    }
                    ContinueAfterBigScoreHud(desList, () =>
                    {
                        if (TryFlushPendingPassiveBlast(clearedCells))
                            return;
                        if (ShouldGlobalCollapse(xyLines, zyLines, killCount))
                            skillShakeGround();
                        else
                            QueueLocalColumnFallAfterClear(clearedCells);
                    });
                }
                catch (System.Exception e)
                {
                    Debug.LogException(e);
                    FinishBoomChain();
                }
            }).SetId("LineClearFx");
        });
    }
   
    (List<(int x, int y)>, List<(int z, int y)>) checkLineBoom(){
        reosXz.Clear();
        var result = TetrisChecker.CheckTetrisLayers(blocks);
        List<(int x, int y)> listXy = result.Item1;
        List<(int z, int y)> listZy = result.Item2;
        List<GameObject> desList = new List<GameObject>();
        if(listXy.Count!=0){
            foreach (GameObject block in blocks)
            {
                Vector3 blockPosition = block.transform.position;
                foreach (var row in listXy)
                {
                    if(row.y==Math.Round(blockPosition.y)&&row.x==Math.Round(blockPosition.x)){
                        reosXz.Add(blockPosition);
                        desList.Add(block);
                        Destroy(block);
                    }
                }
            }    
        }
        if(listZy.Count!=0){
            foreach (GameObject block in blocks)
            {
                Vector3 blockPosition = block.transform.position;
                foreach (var col in listZy)
                {
                    if(col.y==Math.Round(blockPosition.y)&&col.z==Math.Round(blockPosition.z)){
                        reosXz.Add(blockPosition);
                        desList.Add(block);
                        Destroy(block);
                    }
                }
            }    
        }
        int? value = GameUtils.GetCommonXorZ(desList);
        foreach (GameObject b in desList)
            {
                blocks.Remove(b);
            } 

        
        if(desList.Count!=0){
            int score = GameUtils.CalculateScore((int)value);
        }      
             
        return result;
    }
    void hideOrShow(){
        CacheViewNodes();
        if (viewPitchTransform == null || clonesFront == null)
            return;
        Quaternion originalRot = viewPitchTransform.rotation;
        bool hide = originalRot.eulerAngles.x > 50;
        for (int i = 0; i < clonesFront.Count; i++)
        {
            if (clonesFront[i] != null)
                clonesFront[i].SetActive(!hide);
        }
    }
    /// <summary>
    /// 同列支撑高度：已落块最高点；无块为 -1（与 setOneTup 一致，落点 = support + 1）。
    /// </summary>
    float GetColumnSupportY(float x, float z, float belowThisY)
    {
        return SupportYInColumn(Mathf.RoundToInt(x), Mathf.RoundToInt(z), belowThisY);
    }

    /// <summary>
    /// 整件还能下落的距离。落点与 checkBoom / setOneTup 相同（整格：支撑 + 1），
    /// 不按 moveType 的 0.5 步进，避免提示方块停在半格上偏低 0.5。
    /// </summary>
    float GetLandingDropDistance()
    {
        if (clones == null || clones.Count == 0)
            return 0f;

        RebuildLandedColumns();
        float minDrop = float.MaxValue;
        bool any = false;
        foreach (GameObject clone in clones)
        {
            if (clone == null)
                continue;
            Vector3 p = clone.transform.position;
            float support = GetColumnSupportY(p.x, p.z, p.y);
            float landY = Mathf.Max(0f, support + 1f);
            float drop = p.y - landY;
            if (drop < minDrop)
                minDrop = drop;
            any = true;
        }

        if (!any || minDrop <= 0.001f)
            return 0f;
        return minDrop;
    }

    void updateTS(){
        if (tsCubes == null || tsCubes.Count == 0)
            return;

        bool tutorialActive = Level1.IsClearTutorialRunning || Level1.IsMoveKeyGuideRunning;
        if (clones == null || clones.Count == 0)
        {
            if (!tutorialActive)
                HideTsCube();
            return;
        }

        if (StatusContant.GAMESTATUS != 1 && !tutorialActive)
        {
            HideTsCube();
            return;
        }

        // 幽灵块 = 整件按真实落点规则放下后的位置
        float drop = GetLandingDropDistance();
        if (drop <= 0.001f)
        {
            HideTsCube();
            return;
        }

        int index = 0;
        foreach (GameObject clone in clones)
        {
            if (index >= tsCubes.Count)
                break;
            if (clone == null)
                continue;

            GameObject tsCube = tsCubes[index];
            tsCube.SetActive(true);

            Vector3 p = clone.transform.position;
            // 与落地后 Round 对齐，避免半格预览
            float landY = Mathf.Max(0f, Mathf.Round(p.y - drop));
            Vector3 land = new Vector3(Mathf.Round(p.x), landY, Mathf.Round(p.z));
            if (ChapterUtil.UsesLevel9Ghost)
                SlideLevel9Ghost(tsCube, index, land);
            else
                tsCube.transform.position = land;
            tsCube.transform.rotation = clone.transform.rotation;

            index++;
        }

        for (int i = index; i < tsCubes.Count; i++)
        {
            tsCubes[i].SetActive(false);
            if (level9GhostOn != null && i < level9GhostOn.Length)
                level9GhostOn[i] = false;
        }
    }

    const float Level9GhostSlideSec = 0.1f;
    Vector3[] level9GhostFrom;
    Vector3[] level9GhostTo;
    float[] level9GhostT0;
    bool[] level9GhostOn;
    bool level9ViewDragging;
    bool level9ViewDragMoved;
    bool level9LeftPressOnBoard;
    Vector2 level9ViewDragLast;
    float level9YawPending;
    float level9PitchPending;
    const float Level9ViewDamp = 6f;

    /// <summary>侧堆关、第三关：影子换格子时滑过去，100 毫秒。</summary>
    void SlideLevel9Ghost(GameObject ts, int index, Vector3 target)
    {
        int need = index + 1;
        if (level9GhostOn == null || level9GhostOn.Length < need)
        {
            int n = Mathf.Max(need, 8);
            level9GhostFrom = new Vector3[n];
            level9GhostTo = new Vector3[n];
            level9GhostT0 = new float[n];
            level9GhostOn = new bool[n];
        }

        bool xzChanged = level9GhostOn[index]
            && (Mathf.RoundToInt(level9GhostTo[index].x) != Mathf.RoundToInt(target.x)
                || Mathf.RoundToInt(level9GhostTo[index].z) != Mathf.RoundToInt(target.z));
        if (!level9GhostOn[index])
        {
            level9GhostFrom[index] = target;
            level9GhostTo[index] = target;
            level9GhostT0[index] = Time.unscaledTime;
            level9GhostOn[index] = true;
        }
        else if (xzChanged)
        {
            level9GhostFrom[index] = ts.transform.position;
            level9GhostTo[index] = target;
            level9GhostT0[index] = Time.unscaledTime;
        }
        else
        {
            level9GhostTo[index] = target;
        }

        float u = Mathf.Clamp01((Time.unscaledTime - level9GhostT0[index]) / Level9GhostSlideSec);
        float t = u * u * (3f - 2f * u);
        ts.transform.position = Vector3.Lerp(level9GhostFrom[index], level9GhostTo[index], t);
    }
    void changePanelHeight(){
        SyncCloneSet();
        var settledBlocks = blocks.Where(IsSettledBlock).ToList();
        if (settledBlocks.Count == 0)
        {
            heightPanelmat.DOKill();
            heightPanelmat.SetColor("_BaseColor", new Color(0f, 0f, 0f, 0.5f));
            return;
        }
        float maxY = settledBlocks.Max(b => b.transform.position.y);
        float cap = ChapterUtil.UsesOverflowRecycle ? SidePileOverflowY : 10f;
        float height = (maxY + 1f) / cap;
        changePanel.transform.DOScaleY(height,.3f);
        float warnY = ChapterUtil.UsesOverflowRecycle ? SidePileOverflowY - 4f : 6f;
        if (maxY > warnY)
        {
            if (!isWarning)
            {
                isWarning = true;
                heightPanelmat.DOColor(Color.red, "_BaseColor", 0.5f)
                    .SetLoops(-1, LoopType.Yoyo)
                    .SetEase(Ease.InOutSine);
            }
        }
        else
        {   
            isWarning = false;
            heightPanelmat.DOKill();
            heightPanelmat.SetColor("_BaseColor", new Color(0f, 0f, 0f, 0.5f));
        }
    }
    
    private float setOneTup(){
        List<float> ylist = new List<float>();
        List<float> heilist = new List<float>();
        RebuildLandedColumns();
        for (var i = 0; i < clones.Count; i++)
        {
            Vector3 currentPosition = clones[i].transform.position;
            float height = SupportYInColumn(
                Mathf.RoundToInt(currentPosition.x),
                Mathf.RoundToInt(currentPosition.z),
                currentPosition.y);
            float value = currentPosition.y - height;
            ylist.Add(value);
            heilist.Add(height);
        }
        float yVal = ylist[0];
        int index = 0;
        for (var i = 0; i < ylist.Count; i++)
        {
            float value = ylist[i];
            if(yVal>value){
                yVal = value;
                index = i;
            }
        }
        List<float> heiTemps = new List<float>();
        for (var idex = 0; idex < clones.Count; idex++)
        {
            Vector3 currentPosition = clones[idex].transform.position;
            heiTemps.Add(currentPosition.y);
        }    

        for (var i = 0; i < clones.Count; i++)
        {
            Vector3 currentPosition = clones[i].transform.position;
            currentPosition.y = heilist[index]+1+(heiTemps[i] - heiTemps[index]);
            clones[i].transform.position = currentPosition;
        }    
        if(downCubeType==2){
            yCubeDownFlagFoo();
        }
        return heilist[index];
    }

    /// <summary>通关瞬间：停加速、清下落件、掐断延迟出块。</summary>
    public void StopGameplayForVictory()
    {
        MergeOver10Focus.Abort();
        AbortSkillBlastsForVictory();
        ClearFastDropHoldState();
        fastDropAwaitRelease = false;
        DOTween.Kill("LandingFallback");
        DOTween.Kill("BoomFallback");
        DOTween.Kill("GamePlay");
        DOTween.Kill("LineClearFx");
        RestoreCameraHome();
        Chapter2Quad2ClearMove.KillAndSnapHome();
        clearTutorialPauseAutoFall = false;
        isBoomCombe = false;
        isDownboom = false;
        isCombed = false;
        StatusContant.GAMESTATUS = 2;

        if (clones != null)
        {
            for (int i = 0; i < clones.Count; i++)
            {
                GameObject c = clones[i];
                if (c == null) continue;
                DOTween.Kill(c.transform);
            }
            clones.Clear();
        }

        HideTsCube();
    }

    static bool IsLevelCleared()
    {
        return StatusContant.FLAG == 2 || Chapter2SectionComplete.IsOpen;
    }

    void AbortSkillBlastsForVictory()
    {
        ClearSkillTriggerQueue();
        pendingPassiveOrigins = null;
        pendingPassiveGone = null;
        pendingPassiveOmniOrigins = null;
        pendingPassiveOmniGone = null;
        chainResumeRoute = null;
        chainResumeIndex = 0;
        chainResumeCleared = null;
        skillClearMultLocked = false;
        rangeBlastAfterLineClear = false;
        passiveBlastRunning = false;
        RangeBlastFace.Disarm();
        OmniClearFace.Disarm();
        ChainClearFace.Disarm();
        PassiveSkillUtil.DisarmAll();
        RangeBlastRangeFx.Cancel();
        OmniClearLineFx.Cancel();
        DOTween.Kill("RangeBlast");
        DOTween.Kill("OmniClearFx");
        DOTween.Kill("ChainClear");
    }

    public bool IsFastDropAccelActive => fastDropAccelActive;

    void ClearFastDropHoldState()
    {
        if (fastDropAccelActive)
            RestoreFastDropAccelSpeed();
        fastDropPressUnscaledTime = -1f;
        fastDropAccelActive = false;
        fastDropSlamUntilLand = false;
        fastDropKeyHeld = false;
        FallingBlockAccelTrail.Clear();
        FastDropAccelSfx.Stop();
    }

    /// <summary>落地结束本次按键下落：清状态，并要求先松手再认下一次按下。</summary>
    void EndFastDropForLanding()
    {
        ClearFastDropHoldState();
        fastDropAwaitRelease = true;
    }

    /// <summary>技能确认等 UI 用了 Enter/空格后，避免同一按键立刻当成软降/硬落。</summary>
    public void SuppressDropUntilKeyRelease()
    {
        ClearFastDropHoldState();
        fastDropAwaitRelease = true;
    }

    void RestoreFastDropAccelSpeed()
    {
        if (StatusContant.down1_speedTemp > 0.0001f)
            StatusContant.down1_speed = StatusContant.down1_speedTemp;
    }

    void BeginFastDropAccel(bool slamUntilLand)
    {
        if (slamUntilLand && !fastDropSlamUntilLand)
            AnalyticsManager.Instance?.CountHardDrop();
        if (slamUntilLand)
            fastDropSlamUntilLand = true;

        if (fastDropAccelActive)
        {
            RefreshFastDropAccelSpeed();
            if (slamUntilLand)
            {
                FallingBlockAccelTrail.Attach(clones);
                if (!Level1.IsMoveKeyGuideRunning)
                    FastDropAccelSfx.Start();
            }
            return;
        }

        fastDropAccelActive = true;
        RefreshFastDropAccelSpeed();
        if (slamUntilLand)
        {
            FallingBlockAccelTrail.Attach(clones);
            if (!Level1.IsMoveKeyGuideRunning)
                FastDropAccelSfx.Start();
        }
    }

    /// <summary>兼容旧名（已不再参与计算）。</summary>
    public const float FastDropAccelMul = 120f;

    /// <summary>
    /// 空格瞬间下落：固定每帧位移 2.4（全关统一，不乘自然下落速度）。
    /// </summary>
    public const float FastDropFixedSpeed = 2.4f;

    public const float SoftDropMin = 0.04f;
    public const float SoftDropMax = 0.60f;
    public const float SoftDropDefault = 0.16f;
    const string SoftDropPrefKey = "Debug_SoftDropSpeed";
    static float softDropSpeed = SoftDropDefault;
    static bool softDropLoaded;

    /// <summary>Enter 按住加速速度（每帧位移），可在局内滑条调节。</summary>
    public static float SoftDropSpeed
    {
        get
        {
            EnsureSoftDropLoaded();
            return softDropSpeed;
        }
        set
        {
            EnsureSoftDropLoaded();
            softDropSpeed = Mathf.Clamp(value, SoftDropMin, SoftDropMax);
            PlayerPrefs.SetFloat(SoftDropPrefKey, softDropSpeed);
            if (Instance != null && Instance.fastDropAccelActive && !Instance.fastDropSlamUntilLand)
                Instance.RefreshFastDropAccelSpeed();
        }
    }

    static void EnsureSoftDropLoaded()
    {
        if (softDropLoaded)
            return;
        softDropLoaded = true;
        if (PlayerPrefs.HasKey(SoftDropPrefKey))
            softDropSpeed = Mathf.Clamp(PlayerPrefs.GetFloat(SoftDropPrefKey), SoftDropMin, SoftDropMax);
    }

    float CurrentFastDropStep =>
        fastDropSlamUntilLand ? FastDropFixedSpeed : SoftDropSpeed;

    /// <summary>按 ↓ 中：写入当前下落速度（不读关卡 downSpeed1）。</summary>
    public void RefreshFastDropAccelSpeed()
    {
        if (!fastDropAccelActive)
            return;
        StatusContant.down1_speed = CurrentFastDropStep;
    }

    /// <summary>按 ↓：固定速度连续下落；大步长拆成小步进，避免穿模导致落地链卡死。</summary>
    void ApplyFastDropAccelFall()
    {
        if (StatusContant.GAMESTATUS != 1 || clones == null || clones.Count == 0)
        {
            if (StatusContant.GAMESTATUS != 1)
                EndFastDropForLanding();
            else
                ClearFastDropHoldState();
            return;
        }

        float remaining = CurrentFastDropStep;
        // checkBoom 只认约 1 格内接触；单帧掉太多会穿堆叠/漏落地
        const float MaxSubStep = 0.35f;
        RebuildLandedColumns();
        while (remaining > 0.0001f && StatusContant.GAMESTATUS == 1)
        {
            float step = Mathf.Min(MaxSubStep, remaining);
            remaining -= step;
            for (int i = 0; i < clones.Count; i++)
            {
                if (clones[i] == null) continue;
                Vector3 currentPosition = clones[i].transform.position;
                currentPosition.y -= step;
                clones[i].transform.position = currentPosition;
            }

            (bool isBoom, float distance) = CheckBoomAgainstLanded();
            if (!isBoom)
                continue;

            StatusContant.GAMESTATUS = 2;
            if (downCubeType == 2)
                yCubeDownFlagFoo();
            EndFastDropForLanding();
            cubeDownEndType2(distance);
            return;
        }
    }

    bool IsBoundFastDropHeld()
    {
        KeyCode fastDropKeyCode = GameUtils.GetKeyForAction("fastdrop");
        if (fastDropKeyCode == KeyCode.None)
            fastDropKeyCode = GameUtils.GetDefaultKeyForAction("fastdrop");

        bool held = Input.GetKey(fastDropKeyCode);
        var boundKey = KeyUtils.ToKey(fastDropKeyCode);
        if (Keyboard.current != null && boundKey != UnityEngine.InputSystem.Key.None)
            held = held || Keyboard.current[boundKey].isPressed;
        return held;
    }

    bool IsEnterDropHeld()
    {
        KeyCode accelKey = GameUtils.GetKeyForAction("fastdrop_enter");
        if (accelKey == KeyCode.None)
            accelKey = GameUtils.GetDefaultKeyForAction("fastdrop_enter");

        bool held = Input.GetKey(accelKey);
        bool isEnter = accelKey == KeyCode.Return || accelKey == KeyCode.KeypadEnter;
        if (isEnter)
            held = held || Input.GetKey(KeyCode.Return) || Input.GetKey(KeyCode.KeypadEnter);

        var boundKey = KeyUtils.ToKey(accelKey);
        if (Keyboard.current != null && boundKey != UnityEngine.InputSystem.Key.None)
            held = held || Keyboard.current[boundKey].isPressed;
        if (isEnter && Keyboard.current != null)
            held = held || Keyboard.current.enterKey.isPressed || Keyboard.current.numpadEnterKey.isPressed;
        return held;
    }

    /// <summary>
    /// 空格（绑定键）：按下瞬间砸地，松手不停直到落地。
    /// Enter：按住加速，松开恢复普通下落。
    /// 落地后若仍按住，需先松手再认下一次按下。
    /// </summary>
    void UpdateFastDropTapHold()
    {
        if (ChapterUtil.UsesLevel5PointerPlay)
            return;
        bool boundHeld = IsBoundFastDropHeld();
        bool enterHeld = IsEnterDropHeld();
        bool physicallyHeld = boundHeld || enterHeld;

        // 落地后仍按住：必须先松手，才认下一次按下
        if (fastDropAwaitRelease)
        {
            if (!physicallyHeld)
                fastDropAwaitRelease = false;
            else
            {
                fastDropKeyHeld = false;
                return;
            }
        }

        bool canOperate = InputStatus.GetKey("fastdrop")
            && StatusContant.GAMESTATUS == 1
            && clones != null && clones.Count > 0;

        if (canOperate && boundHeld && (!fastDropAccelActive || !fastDropSlamUntilLand))
        {
            fastDropKeyHeld = true;
            fastDropPressUnscaledTime = Time.unscaledTime;
            BeginFastDropAccel(slamUntilLand: true);
        }
        else if (canOperate && enterHeld && !fastDropAccelActive && !fastDropKeyHeld)
        {
            fastDropKeyHeld = true;
            fastDropPressUnscaledTime = Time.unscaledTime;
            BeginFastDropAccel(slamUntilLand: false);
        }

        if (!physicallyHeld)
            fastDropKeyHeld = false;

        // Enter 软降：松开即停。空格砸地不受影响。
        if (!fastDropSlamUntilLand
            && !enterHeld
            && fastDropAccelActive
            && StatusContant.GAMESTATUS == 1)
        {
            ClearFastDropHoldState();
        }

        if (fastDropAccelActive
            && StatusContant.GAMESTATUS != 1
            && !(Level1.IsClearTutorialRunning || Level1.IsMoveKeyGuideRunning))
        {
            EndFastDropForLanding();
        }
    }

    /// <summary>第九关：按视角把按键收成平台前后左右，每次只走一格。不是第九关时返回 false。</summary>
    bool Level9ShiftByView(int viewRight, int viewForward, bool useShiftCheck)
    {
        if (!ChapterUtil.UsesLevel9Mouse)
            return false;
        float yaw = Mathf.Repeat(eulerAnglesY, 360f);
        int sector = Mathf.FloorToInt((yaw + 45f) / 90f) % 4;
        float rad = sector * 90f * Mathf.Deg2Rad;
        Vector3 fwd = new Vector3(Mathf.Sin(rad), 0f, Mathf.Cos(rad));
        Vector3 right = new Vector3(Mathf.Cos(rad), 0f, -Mathf.Sin(rad));
        Vector3 dir = right * viewRight + fwd * viewForward;
        int dx = Mathf.RoundToInt(dir.x);
        int dz = Mathf.RoundToInt(dir.z);
        if (dx == 0 && dz == 0)
            return true;
        Vector3 delta = new Vector3(dx, 0f, dz);
        bool ok = useShiftCheck ? CanShiftFalling(delta) : checkMove(delta);
        if (!ok)
            return true;
        foreach (GameObject clone in clones)
        {
            if (clone == null)
                continue;
            Vector3 p = clone.transform.position;
            p.x += dx;
            p.z += dz;
            clone.transform.position = p;
        }
        Level8PushWall.ContainFalling(clones);
        PlayMoveSfx();
        AnalyticsManager.Instance?.CountMove();
        return true;
    }

    /// <summary>第九关：记下左键按下，并在松开前判定是否已经滑过阈值。</summary>
    void TryLevel9MousePress()
    {
        if (!ChapterUtil.UsesLevel9Mouse)
            return;
        bool down = Mouse.current != null
            ? Mouse.current.leftButton.wasPressedThisFrame
            : Input.GetMouseButtonDown(0);
        bool up = Mouse.current != null
            ? Mouse.current.leftButton.wasReleasedThisFrame
            : Input.GetMouseButtonUp(0);
        bool held = Mouse.current != null
            ? Mouse.current.leftButton.isPressed
            : Input.GetMouseButton(0);
        Vector2 pos = Mouse.current != null
            ? Mouse.current.position.ReadValue()
            : (Vector2)Input.mousePosition;
        if (down)
        {
            bool onUi = EventSystem.current != null && EventSystem.current.IsPointerOverGameObject();
            level9LeftPressOnBoard = !onUi;
            level9ViewDragging = level9LeftPressOnBoard;
            level9ViewDragMoved = false;
            level9ViewDragLast = pos;
            level9YawPending = 0f;
            level9PitchPending = 0f;
        }
        if ((!held && !up) || !level9ViewDragging)
            return;
        Vector2 delta = pos - level9ViewDragLast;
        const float dead = 8f;
        const float pixelsPerDegree = 5f;
        if (!level9ViewDragMoved)
        {
            bool pitchDrag = Mathf.Abs(delta.y) >= dead && Mathf.Abs(delta.y) >= Mathf.Abs(delta.x);
            bool yawDrag = Mathf.Abs(delta.x) >= dead && Mathf.Abs(delta.x) >= Mathf.Abs(delta.y);
            if (!pitchDrag && !yawDrag)
                return;
            level9ViewDragMoved = true;
        }
        if (Mathf.Abs(delta.y) >= Mathf.Abs(delta.x))
        {
            float visual = GetViewPitchDegrees();
            if (!float.IsNaN(visual))
            {
                float desired = Mathf.Clamp(
                    visual + level9PitchPending - delta.y / pixelsPerDegree,
                    ViewPitchMin,
                    ViewPitchMax);
                level9PitchPending = desired - visual;
            }
        }
        else
            level9YawPending += delta.x / pixelsPerDegree;
        level9ViewDragLast = pos;
        EaseLevel9ViewDrag();
    }

    void TryPadLook()
    {
        if (!ChapterUtil.UsesLevel9Mouse)
            return;
        Vector2 stick = PadInput.Look;
        if (stick.sqrMagnitude < 0.001f)
            return;
        float speed = 80f * Time.deltaTime;
        level9YawPending += stick.x * speed;
        float visual = GetViewPitchDegrees();
        if (!float.IsNaN(visual))
        {
            float desired = Mathf.Clamp(
                visual + level9PitchPending - stick.y * speed,
                ViewPitchMin,
                ViewPitchMax);
            level9PitchPending = desired - visual;
        }
        EaseLevel9ViewDrag();
    }

    bool MoveInputHeld(string action)
    {
        return Input.GetKey(GameUtils.GetKeyForAction(action)) || PadInput.MoveHeld(action);
    }

    /// <summary>按住时视角追上鼠标留下的目标角度，松手后不再继续。</summary>
    void EaseLevel9ViewDrag()
    {
        float t = 1f - Mathf.Exp(-Level9ViewDamp * Time.deltaTime);
        if (t <= 0f)
            return;
        if (Mathf.Abs(level9YawPending) > 0.02f)
        {
            float step = level9YawPending * t;
            level9YawPending -= step;
            AddViewYaw(step);
        }
        else
            level9YawPending = 0f;
        if (Mathf.Abs(level9PitchPending) > 0.02f)
        {
            float current = GetViewPitchDegrees();
            if (float.IsNaN(current))
                return;
            float step = level9PitchPending * t;
            level9PitchPending -= step;
            SetViewPitch(current + step);
        }
        else
            level9PitchPending = 0f;
    }

    /// <summary>第九关：松开后清掉这次按下。单击判定在这之前完成。</summary>
    void TryLevel9MouseView()
    {
        if (!ChapterUtil.UsesLevel9Mouse)
            return;
        bool up = Mouse.current != null
            ? Mouse.current.leftButton.wasReleasedThisFrame
            : Input.GetMouseButtonUp(0);
        if (!up)
            return;
        level9ViewDragging = false;
        level9LeftPressOnBoard = false;
        level9ViewDragMoved = false;
        level9YawPending = 0f;
        level9PitchPending = 0f;
    }

    void AddViewYaw(float degrees)
    {
        CacheViewNodes();
        if (viewRootTransform == null)
            return;
        DOTween.Kill(viewRootTransform);
        viewRootTransform.rotation = viewRootTransform.rotation * Quaternion.Euler(0f, degrees, 0f);
        eventFlag = true;
        setAngles();
    }

    void YawView(float degrees)
    {
        CacheViewNodes();
        if (viewRootTransform == null || !eventFlag)
            return;
        eventFlag = false;
        DOTween.Kill(viewRootTransform);
        Quaternion target = viewRootTransform.rotation * Quaternion.Euler(0f, degrees, 0f);
        viewRootTransform.DORotateQuaternion(target, 0.2f)
            .OnComplete(() =>
            {
                eventFlag = true;
                setAngles();
            });
    }

    void SetViewPitch(float degrees)
    {
        CacheViewNodes();
        if (viewPitchTransform == null)
            return;
        degrees = Mathf.Clamp(degrees, ViewPitchMin, ViewPitchMax);
        DOTween.Kill(viewPitchTransform);
        Vector3 euler = viewPitchTransform.eulerAngles;
        euler.x = degrees;
        viewPitchTransform.rotation = Quaternion.Euler(euler);
    }

    void PitchView(float delta)
    {
        CacheViewNodes();
        if (viewPitchTransform == null || !eventFlag)
            return;
        float currentX = viewPitchTransform.eulerAngles.x;
        if (currentX > 180f)
            currentX -= 360f;
        float targetX = Mathf.Clamp(currentX + delta, ViewPitchMin, ViewPitchMax);
        if (Mathf.Abs(targetX - currentX) < 0.01f)
            return;
        eventFlag = false;
        DOTween.Kill(viewPitchTransform);
        Vector3 euler = viewPitchTransform.eulerAngles;
        euler.x = targetX;
        viewPitchTransform.DORotateQuaternion(Quaternion.Euler(euler), 0.1f)
            .OnComplete(() =>
            {
                eventFlag = true;
            });
    }

    /// <summary>第九关：右键把当前下落件切到下一形态。</summary>
    void TryLevel9MouseShape()
    {
        if (!ChapterUtil.UsesLevel9Mouse || shapeGuideActive) return;
        if (StatusContant.GAMESTATUS != 1 || clones == null || clones.Count == 0) return;
        if ((clearTutorialPauseAutoFall && !Level2PlayGuide.AllowsShape) || SmartFillFace.Waiting || SkillUseOverlayUi.IsOpen) return;
        bool click = Mouse.current != null
            ? Mouse.current.rightButton.wasPressedThisFrame
            : Input.GetMouseButtonDown(1);
        if (!click && !PadInput.ShapePressed)
            return;
        if (click && EventSystem.current != null && EventSystem.current.IsPointerOverGameObject())
            return;

        CycleFallingShape(1);
    }

    /// <summary>左键单击（按下后没滑动就松开）：带拖尾加速落到影子位置，不是瞬间贴地。</summary>
    void TryLevel9MouseHardDrop()
    {
        if (!ChapterUtil.UsesLevel9Mouse) return;
        if (StatusContant.GAMESTATUS != 1 || clones == null || clones.Count == 0) return;
        if ((clearTutorialPauseAutoFall && !Level2PlayGuide.AllowsHardDrop) || SmartFillFace.Waiting || SkillUseOverlayUi.IsOpen) return;
        if (PadInput.DropPressed)
        {
            BeginFastDropAccel(slamUntilLand: true);
            return;
        }

        bool up = Mouse.current != null
            ? Mouse.current.leftButton.wasReleasedThisFrame
            : Input.GetMouseButtonUp(0);
        if (!up || level9ViewDragMoved || !level9LeftPressOnBoard)
            return;
        if (EventSystem.current != null && EventSystem.current.IsPointerOverGameObject())
            return;

        BeginFastDropAccel(slamUntilLand: true);
    }

    // 旧短按硬落入口保留，当前流程不再调用
    void TryHardDropFromTap()
    {
        if (!InputStatus.GetKey("fastdrop"))
            return;
        if (StatusContant.GAMESTATUS != 1 || clones == null || clones.Count == 0)
            return;

        HideTsCube();
        DoShake();
        MainManager.CallDownAction();
        StatusContant.GAMESTATUS = 2;
        float distance = setOneTup();
        EndFastDropForLanding();
        cubeDownEndType2(distance);
    }

    /// <summary>下落件丢失或落地超时：强制恢复可操作，避免整局卡死。</summary>
    void RecoverStuckFallingState()
    {
        if (StatusContant.UPDATEFLAG != 1 || StatusContant.FLAG != 1)
            return;
        if (Level1.IsClearTutorialRunning || Level1.IsMoveKeyGuideRunning || shapeGuideActive)
            return;
        if (clearTutorialPauseAutoFall || Level3RotateUnlock.IsBlocking)
            return;
        if (passiveBlastRunning || DOTween.IsTweening("ChainClear") || ChainClearFace.Armed
            || MergeOver10Focus.IsHolding || Chapter2UpgradeUi.IsOpen)
        {
            stuckLandingFrames = 0;
            return;
        }

        // GAMESTATUS=1 却没有下落件
        if (StatusContant.GAMESTATUS == 1
            && (clones == null || clones.Count == 0)
            && !isBoomCombe && !isDownboom)
        {
            Debug.LogWarning("[PlayerController] Recover: empty clones while GAMESTATUS=1");
            ClearFastDropHoldState();
            CreateBox();
            return;
        }

        // 落地态过久且无消除动画：缩短等待，别干等到 3 秒 fallback
        if (StatusContant.GAMESTATUS == 2
            && !isBoomCombe && !isDownboom && !isCombed
            && (clones == null || clones.Count == 0))
        {
            stuckLandingFrames++;
            if (stuckLandingFrames > 90) // ~1.5s @60fps
            {
                Debug.LogWarning("[PlayerController] Recover: landing stuck, force next box");
                stuckLandingFrames = 0;
                ClearFastDropHoldState();
                DOTween.Kill("LandingFallback");
                StatusContant.GAMESTATUS = 1;
                CreateBox();
                Level2StageReveal.OnClearChainEnded();
            }
        }
        else
        {
            stuckLandingFrames = 0;
        }
    }

    public void FreezeColorEffect()
    {
        // 获取场景中心（原点）
        Vector3 center = Vector3.zero;

        // 获取场景中所有 Renderer
        Renderer[] allRenderersArray = FindObjectsOfType<Renderer>();
        List<Renderer> allRenderers = new List<Renderer>(allRenderersArray);

        if (allRenderers.Count == 0) return;

        // 冻结颜色
        Color freezeColor = Color.cyan;

        // 保存原色
        Dictionary<Renderer, Color> originalColors = new Dictionary<Renderer, Color>();
        foreach (var rend in allRenderers)
        {
            if (rend == null) continue;
            rend.material = new Material(rend.material); // 克隆材质
            originalColors[rend] = rend.material.color;
        }

        float radius = 0f;
        float maxRadius = 50f;
        float duration = 10f;

        DOTween.To(() => radius, r => radius = r, maxRadius, duration)
            .OnUpdate(() =>
            {
                foreach (var rend in allRenderers)
                {
                    if (rend == null) continue;
                    float distance = Vector3.Distance(rend.transform.position, center);
                    float t = Mathf.Clamp01(1 - distance / radius);
                    rend.material.color = Color.Lerp(originalColors[rend], freezeColor, t);
                }
            })
            .OnComplete(() =>
            {
                foreach (var rend in allRenderers)
                {
                    if (rend == null) continue;
                    rend.material.color = originalColors[rend];
                }
            });
    }
    static bool PressedSkillTab()
    {
        if (Input.GetKeyDown(KeyCode.Tab))
            return true;
        if (PadInput.SkillPressed)
            return true;
        Keyboard kb = Keyboard.current;
        return kb != null && kb.tabKey.wasPressedThisFrame;
    }

    // bool setEvelCubes();
    void LateUpdate()
    {
        Level9FallColumnFx.Sync(this);
    }

    void Update()
    {
        // K 毛玻璃预览改由 VictoryScreenFx.Update 处理（避免本脚本未跑 Update 时无反应）

        if (PressedSkillTab()
            && !ChapterUtil.UsesLevel5PointerPlay
            && !CurrentFallingHasSkill()
            && SkillLoadout.MaxPicks > 0
            && SkillLoadout.RemainingCount <= 0
            && !SkillUseOverlayUi.IsOpen
            && !Chapter2UpgradeUi.IsOpen
            && !HouseSupplyUi.IsOpen
            && !Level2ClearHintUi.IsVisible
            && !Level2KeysIntroUi.IsBlocking
            && !Level2StageReveal.IsBlocking
            && !Level3RotateUnlock.IsBlocking
            && !InGameKeyBindPopupUi.IsOpen
            && !Chapter2GoldRecycleIntroUi.IsVisible
            && !Chapter3IntroUi.IsVisible
            && LevelScorePanel.Instance != null
            && LevelScorePanel.Instance.gameObject.activeInHierarchy)
            LevelScorePanel.PingNoSkill();

        if(StatusContant.FLAG==2){
            return;
        }
        if (HintOverlayAudio.IsHolding)
            return;
        if (HouseSupplyUi.IsOpen)
            return;
        if (MergeOver10Focus.IsHolding || Chapter2UpgradeUi.IsOpen)
            return;
        if (SkillPickPageUi.IsVisible)
            return;
        if(StatusContant.UPDATEFLAG==2){
           return;
        }

        // 落地卡死时 GAMESTATUS=2，也要能恢复（不能放进下面 GAMESTATUS==1 分支）
        RecoverStuckFallingState();

        if (SmartFillFace.Waiting)
            SmartFillFace.TryLaunch(this);

        // 第七关，以及跟它一样不拉近的平台：消除过程中按住左键或右摇杆仍能转视角。
        if (Level8PushWall.MatchesLevel7Platform && StatusContant.GAMESTATUS != 1)
        {
            TryLevel9MousePress();
            TryPadLook();
        }

        // CreateBox();
        
        if(StatusContant.GAMESTATUS==1 || Level1.IsClearTutorialRunning || Level1.IsMoveKeyGuideRunning){
            if (Level2KeysIntroUi.IsBlocking || Level2StageReveal.IsBlocking || Level3RotateUnlock.IsBlocking
                || InGameKeyBindPopupUi.IsOpen
                || Chapter2GoldRecycleIntroUi.IsVisible
                || Chapter3IntroUi.IsVisible)
                return;
            // fallTimer += Time.deltaTime;

            // float speed = musicAnalyzer.Speed;

            // if (fallTimer >= 1f / speed)
            // {
            //     fallTimer = 0f;
            // if(clonesType==0){
                MainManager.CallMyAction();
                // 先更新短按/长按状态，再下落（避免跨过 200ms 当帧仍用普通速度）
                if (!SmartFillFace.Waiting)
                {
                    UpdateFastDropTapHold();
                    if (fastDropAccelActive && StatusContant.GAMESTATUS == 1)
                        ApplyFastDropAccelFall();
                    else if (!clearTutorialPauseAutoFall)
                        autoDownType2();
                }
                hideOrShow();
            // }else{
            // autoDown();
            // }
            // }

            // 短按硬落等同帧可能已清空 clones：后面移动/变形全部跳过
            bool canControlFallingPiece = clones != null && clones.Count > 0
                && randomArray != null && randomArray.Count > 0
                && (StatusContant.GAMESTATUS == 1
                    || Level1.IsClearTutorialRunning
                    || Level1.IsMoveKeyGuideRunning);
            bool canSlidePiece = canControlFallingPiece && !Level2PlayGuide.LocksPiece;

            TryLevel9MousePress();
            TryPadLook();
            if (canControlFallingPiece)
            {
                TryLevel9MouseShape();
                TryLevel9MouseHardDrop();
            }

            if (canSlidePiece && MoveInputHeld("moveforward"))
            {
                if (keyDownFlag == 1)
                {
                    keyDownFlag = 0;
                    DOVirtual.DelayedCall(.1f, () =>
                    {
                        keyDownFlag = 1;
                    });
                    if (InputStatus.GetKey("moveforward"))
                    {
                        if (Level9ShiftByView(0, 1, true))
                        {
                        }
                        else if (eulerAnglesY == 0)
                        {
                            if (CanShiftFalling(new Vector3(0, 0, 1)))
                                moveCube(2, false);
                        }
                        if (eulerAnglesY == 90)
                        {
                            if (CanShiftFalling(new Vector3(1, 0, 0)))
                                moveCube(1, true);
                        }
                        if (eulerAnglesY == 180)
                        {
                            if (CanShiftFalling(new Vector3(0, 0, -1)))
                                moveCube(2, true);
                        }
                        if (eulerAnglesY == 270)
                        {
                            if (CanShiftFalling(new Vector3(-1, 0, 0)))
                                moveCube(1, false);
                        }
                    }
                }
            }

            if (canSlidePiece && MoveInputHeld("movebackward"))
            {
                if (keyDownFlag == 1)
                {
                    keyDownFlag = 0;
                    DOVirtual.DelayedCall(.1f, () =>
                    {
                        keyDownFlag = 1;
                    });
                    if (InputStatus.GetKey("movebackward"))
                    {
                        if (Level9ShiftByView(0, -1, true))
                        {
                        }
                        else if (eulerAnglesY == 0)
                        {
                            if (CanShiftFalling(new Vector3(0, 0, -1)))
                                moveCube(2, true);
                        }
                        if (eulerAnglesY == 90)
                        {
                            if (CanShiftFalling(new Vector3(-1, 0, 0)))
                                moveCube(1, false);
                        }
                        if (eulerAnglesY == 270)
                        {
                            if (CanShiftFalling(new Vector3(1, 0, 0)))
                                moveCube(1, true);
                        }
                        if (eulerAnglesY == 180)
                        {
                            if (CanShiftFalling(new Vector3(0, 0, 1)))
                                moveCube(2, false);
                        }
                    }
                }
            }

            if (canSlidePiece && MoveInputHeld("moveleft"))
            {
                if (keyDownFlag == 1)
                {
                    keyDownFlag = 0;
                    DOVirtual.DelayedCall(.1f, () =>
                    {
                        keyDownFlag = 1;
                    });
                    if (InputStatus.GetKey("moveleft"))
                    {
                        if (Level9ShiftByView(-1, 0, false))
                        {
                        }
                        else if (eulerAnglesY == 0)
                        {
                            if (checkMove(new Vector3(-1, 0, 0)))
                                moveCube(1, false);
                        }
                        if (eulerAnglesY == 90)
                        {
                            if (checkMove(new Vector3(0, 0, 1)))
                                moveCube(2, false);
                        }
                        if (eulerAnglesY == 180)
                        {
                            if (checkMove(new Vector3(1, 0, 0)))
                                moveCube(1, true);
                        }
                        if (eulerAnglesY == 270)
                        {
                            if (checkMove(new Vector3(0, 0, -1)))
                                moveCube(2, true);
                        }
                    }
                }
            }

            if (canSlidePiece && MoveInputHeld("moveright"))
            {
                if (keyDownFlag == 1)
                {
                    keyDownFlag = 0;
                    DOVirtual.DelayedCall(.1f, () =>
                    {
                        keyDownFlag = 1;
                    });
                    if (InputStatus.GetKey("moveright"))
                    {
                        if (Level9ShiftByView(1, 0, false))
                        {
                        }
                        else if (eulerAnglesY == 0)
                        {
                            if (checkMove(new Vector3(1, 0, 0)))
                                moveCube(1, true);
                        }
                        if (eulerAnglesY == 90)
                        {
                            if (checkMove(new Vector3(0, 0, -1)))
                                moveCube(2, true);
                        }
                        if (eulerAnglesY == 180)
                        {
                            if (checkMove(new Vector3(-1, 0, 0)))
                                moveCube(1, false);
                        }
                        if (eulerAnglesY == 270)
                        {
                            if (checkMove(new Vector3(0, 0, 1)))
                                moveCube(2, false);
                        }
                    }
                }
            }

           
            if (canSlidePiece
                && Input.GetKeyDown(GameUtils.GetKeyForAction("shapeswitch"))
                && InputStatus.GetKey("shapeswitch")
                && !shapeGuideActive)
            {
                CycleFallingShape(1);
            }
            else if (canSlidePiece
                && Input.GetKeyDown(GameUtils.GetKeyForAction("shapeswitchback"))
                && InputStatus.GetKey("shapeswitchback")
                && !shapeGuideActive)
            {
                CycleFallingShape(-1);
            }

            // 智能填充等待时 yingzi 停在预定飞入格，不要被落地预览覆盖
            if (!SmartFillFace.Waiting
                && (StatusContant.GAMESTATUS == 1
                    || ((Level1.IsClearTutorialRunning || Level1.IsMoveKeyGuideRunning) && clones != null && clones.Count > 0)))
                updateTS();
        }
        
        TryLevel9MouseView();

        if (Input.GetKey(GameUtils.GetKeyForAction("roteleft")) && InputStatus.GetKey("roteleft"))
        {
            if(eventFlag){
                CacheViewNodes();
                if (viewRootTransform == null)
                    return;
                eventFlag = false;
                Quaternion originalRot = viewRootTransform.rotation;
                Quaternion targetRotation = originalRot * Quaternion.Euler(0, 90, 0);
                viewRootTransform.DORotateQuaternion(targetRotation, 0.2f)
                    .OnComplete(() => 
                    {
                        eventFlag = true;
                        setAngles();
                    });
            }
        }
        else if (Input.GetKey(GameUtils.GetKeyForAction("roteright")) && InputStatus.GetKey("roteright"))
        {
            if (eventFlag)
                RotateViewRight();
        }
        if (Input.GetKey(GameUtils.GetKeyForAction("lookdown")) && InputStatus.GetKey("lookdown"))
        {
            if(eventFlag){
                CacheViewNodes();
                Transform cubeTransform = viewPitchTransform;
                if (cubeTransform == null)
                    return;
                eventFlag = false;
                float currentX = cubeTransform.eulerAngles.x;
                if(currentX < ViewPitchMax){
                    float targetX = Mathf.Min(currentX + ViewPitchStep, ViewPitchMax);
                    Vector3 targetEuler = cubeTransform.eulerAngles;
                    targetEuler.x = targetX;
                    Quaternion targetRotation = Quaternion.Euler(targetEuler);
                    cubeTransform.DORotateQuaternion(targetRotation, 0.1f)
                    .OnComplete(() => 
                    {
                        eventFlag = true;
                    });
                }else{
                    eventFlag = true;
                }
            }
        }
        // 检测上下键（纵向移动）
        if (Input.GetKey(GameUtils.GetKeyForAction("lookup")) && InputStatus.GetKey("lookup"))
        {
            if(eventFlag){
                CacheViewNodes();
                Transform cubeTransform = viewPitchTransform;
                if (cubeTransform == null)
                    return;
                eventFlag = false;
                float currentX = cubeTransform.eulerAngles.x;
                if(currentX > ViewPitchMin){
                    float targetX = Mathf.Max(currentX - ViewPitchStep, ViewPitchMin);
                    Vector3 targetEuler = cubeTransform.eulerAngles;
                    targetEuler.x = targetX;
                    Quaternion targetRotation = Quaternion.Euler(targetEuler);
                    cubeTransform.DORotateQuaternion(targetRotation, 0.1f)
                    .OnComplete(() => 
                    {
                        eventFlag = true;
                    });
                }else{
                    eventFlag = true;
                }
            }
        }                         // 转成新系统 Key

        // if (Keyboard.current[KeyUtils.ToKey(GameUtils.GetKeyForAction("fastdrop"))].isPressed)
        // // if (Input.GetKey(GameUtils.GetKeyForAction("fastdrop")))
        // {
        //     if(!InputStatus.GetKey("fastdrop")){
        //         return;
        //     }
        //     if(StatusContant.FILDTYPE==1){
        //         if(StatusContant.GAMESTATUS == 1){
        //             (bool isBoom, float distance) = checkBoom();
        //             if (isBoom)
        //                 {
        //                     // if(clonesType==0){
        //                         cubeDownEndType2(distance);
        //                     // }else{
        //                     //     cubeDownEnd(distance);
        //                     // }
        //                 }else{
        //                     foreach (GameObject clone in clones)
        //                     {
        //                         if (clone != null) 
        //                         {
        //                             Vector3 currentPosition = clone.transform.position;
        //                             currentPosition.y -= .8f;
        //                             clone.transform.position = currentPosition;
        //                         }
        //                     }
        //                 }
        //         }
        //     }
        
        // }
        if (!ChapterUtil.UsesLevel5PointerPlay && Input.GetKeyDown(KeyCode.R))
        {
            // GameObject kuangmain = GameObject.FindGameObjectsWithTag("kuangmain")[0];
            // LineMain scaler = kuangmain.GetComponent<LineMain>();
            // scaler.MoveAndScale(new Vector3(0, 2, 0), new Vector3(1, 1, 1), 1.5f);
            // canvasRenderer.DrawRectangle(0, 0, 500, 500, new Color(0, 0, 1, 0.5f));
            skillPanel.SetActive(true);
            selector.defutSelect();
            AudioListener.pause = true; 
            StatusContant.UPDATEFLAG=2;
            // elvelIndex++;
        }
        
        if (!ChapterUtil.UsesLevel5PointerPlay && Input.GetKeyDown(KeyCode.T))
        {
            // CubeExplosion explosion = cubeInstance.GetComponent<CubeExplosion>();
            // explosion.Explode();
            ProgressUI.Instance.SetProgress(UnityEngine.Random.Range(0f, 1f));
            // GameObject kuangmain = GameObject.FindGameObjectsWithTag("kuangmain")[0];
            // LineMain scaler = kuangmain.GetComponent<LineMain>();
            // scaler.MoveAndScale(new Vector3(0, 2, 0), new Vector3(1, 1, 1), 1.5f);
            // canvasRenderer.DrawRectangle(0, 0, 500, 500, new Color(0, 0, 1, 0.5f));
            // main();
            // downCubeType = 5;
            // setEvelCubes();
            // elvelIndex++;
        }

    }
}
