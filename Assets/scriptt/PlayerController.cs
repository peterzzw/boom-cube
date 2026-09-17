using System;
using System.Collections;
using System.Collections.Generic;
using UnityEngine.UI;
using System.Linq;
using DG.Tweening;
using UnityEngine;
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
    private List<GameObject> clonesFront = new List<GameObject>();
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
    private bool isCombed = false;
    private int block3Nums = 0;
    private int block4Nums = 0;
    Vector3 hitPos = new Vector3(0, 5, -45);
    /// <summary>默认机位（与场景 Main Camera local 对齐；开局会再从相机采样）。</summary>
    Vector3 normalPos = new Vector3(0, 6, -50);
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
            CaptureCameraHomeIfNeeded();
            return normalPos;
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
        ClearFastDropHoldState();
        fastDropAwaitRelease = false;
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
        boxIndex = 0;
        levelSpawnSeq = 0;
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
        GoldLaneRound.StampLanded(new[] { clone });
        HouseSupplyPad.StampLanded(new[] { clone });
        return clone;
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
        
        // setEvelCubes();
        GoldLaneRound.BeginNewRound();
        HouseSupplyPad.Begin();
        SmartFillFace.BeginRound();
        GoldRecycleFace.TryStampOneInitial(blocks);
        HouseSupplyPad.TryStampOneInitial(blocks);
        downCubeType = yCubeDownFlag;
        if (!Level1.IsClearTutorialRunning && !Level1.IsMoveKeyGuideRunning)
            clearTutorialPauseAutoFall = false;
        StatusContant.GAMESTATUS = 1;
        if (PowerUI.Instance != null)
            PowerUI.Instance.EnsureBarVisible();
        changePanelHeight();
        if(StatusContant.isAutogenerate==1){
            Autogenerate();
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
                // if(StatusContant.levelIndex>50){
                    c.transform.position = new Vector3(cp.x, cp.y - activateDrop, cp.z);
                // }else{
                //     c.transform.position = new Vector3(cp.x, cp.y-25, cp.z);
                // }

                Vector3 pos = new Vector3(c.transform.position.x, c.transform.position.y, c.transform.position.z);
                GameUtils.points.Add(pos);
                blocks.Add(c);
                clones.Add(c);
                if (c.GetComponent<Cube>() == null)
                    c.AddComponent<Cube>();
                GameUtils.ShowBlockVisual(c.transform);
                // 对齐场上色；勿强换 staticMaterial（二三章材质会不一致）
                GameUtils.SyncBlockToActivePlayColor(c.transform, this);
                GameUtils.SetBlockShadowCasting(c.transform, false);
                
                c.transform.SetParent(null); // 将其设为场景根节点
            }
            clonesType=clonesFrontType;
            clonesFront.Clear();
            randomArray = randomArrayTemp;
            randomArrayTemp = GetRandomFirstArray1(type,groupObj.id);
            var nowArray = PickSpawnRotation(randomArrayTemp);
            if (nowArray != null)
            {
                float previewLift = GetPreviewYLift();
                GameUtils.BeginEndlessScheme2PieceColor();
                foreach (Vector3 v in nowArray)
                {   
                    Vector3 vtemp = v;
                    vtemp.y += previewLift;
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
                foreach (Vector3 v in nowArray)
                {   
                    Vector3 vtemp = v;
                    vtemp.y += previewLift;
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

    private bool checkOver(){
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
    private void CreateBox()
    {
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
        DOTween.Kill("BlockMerge");
        DOTween.Kill("BlockMergePulse");
        DOTween.Kill(OmniClearLineFx.TweenId);
        DOTween.Kill("OmniClearFx");
        DOTween.Kill(GameUtils.SkillFaceDelayId);
        DOTween.Kill(GameUtils.GoldStampDelayId);
        BlockMergeMagnetSfx.Stop();
        downCubeType =yCubeDownFlag;
        DoubleDropFace.ClearFromBlocks(clones);
        DoubleDropFace.Disarm();
        RangeBlastFace.ClearFromBlocks(clones);
        RangeBlastFace.Disarm();
        BlockMergeFace.ClearFromBlocks(clones);
        BlockMergeFace.Disarm();
        RangeMergeFace.ClearFromBlocks(clones);
        RangeMergeFace.Disarm();
        OmniClearFace.ClearFromBlocks(clones);
        OmniClearFace.Disarm();
        GlobalCollapseFace.ClearFromBlocks(clones);
        GlobalCollapseFace.Disarm();
        SmartFillFace.Disarm();
        OmniClearLineFx.Cancel();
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
        // }else{
        if(checkOver()){
            if (!(Level1.IsTutorialFlowActive || Level1.IsClearTutorialRunning || Level1.IsMoveKeyGuideRunning))
            {
                MainManager.ile.Defeat();
                return;
            }
        }
        clones.Clear();
        // if(MainManager.ile.checkOver()){
        //     MainManager.ile.Victory();
        // }
        if (StatusContant.isAutogenerate == 0)
        {
            goonCreate();
            // 回镜由消除拉近后的 1 秒延时负责，这里不再立刻推回
        }
        else
        {
            Autogenerate();
        }

        // 确保生成后处于可下落状态
        StatusContant.GAMESTATUS = 1;
        StatusContant.FLAG = 1;
        StatusContant.UPDATEFLAG = 1;
        if (!Level1.IsClearTutorialRunning && !Level1.IsMoveKeyGuideRunning)
            clearTutorialPauseAutoFall = false;

        Level1.NotifyFallingPieceAxis(clonesType);
        //     tsCube.SetActive(true);
        // } 
        // updateTS();
        DOVirtual.DelayedCall(.2f, () =>
        {
            if (SceneLightTest.Instance != null)
                SceneLightTest.Instance.autoComtroler();
        });
        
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
    /// <summary>预览生成用的 Y 抬高；无限模式跟滑杆，其它关固定 50。</summary>
    float GetPreviewYLift() =>
        EndlessMode.Active ? EndlessMode.PreviewYOffset : 50f;

    /// <summary>从预览落到开落高度的下移量。</summary>
    float GetActivateYDrop()
    {
        if (EndlessMode.Active)
            return EndlessMode.PreviewAboveSpawn;
        return StatusContant.levelIndex > 50 ? 35f : 25f;
    }

    public int CurrentFallAxis() => clonesType;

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
        foreach (Vector3 v in nowArray)
        {
            Vector3 vtemp = v;
            vtemp.y += previewLift;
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
        ReplaceFrontPreviewIfLevel2Forced();
        if(clonesFront.Count>0){
            // Color nextColor = GameUtils.GetRandomBrightColor();
            float activateDrop = GetActivateYDrop();
            foreach(GameObject c in clonesFront){
                c.SetActive(true);
                var cp = c.transform.position;
                c.transform.position = new Vector3(cp.x, cp.y - activateDrop, cp.z);

                Vector3 pos = new Vector3(c.transform.position.x, c.transform.position.y, c.transform.position.z);
                GameUtils.points.Add(pos);
                blocks.Add(c);
                clones.Add(c);
                if (c.GetComponent<Cube>() == null)
                    c.AddComponent<Cube>();
                GameUtils.ShowBlockVisual(c.transform);
                // 预览生成时的色可能已落后于场上主题色，激活下落前强制对齐
                GameUtils.SyncBlockToActivePlayColor(c.transform, this);
                GameUtils.SetBlockShadowCasting(c.transform, false);

                c.transform.SetParent(null); // 将其设为场景根节点
            }
            clonesType=clonesFrontType;
            clonesFront.Clear();
            randomArray = randomArrayTemp;
            randomArrayTemp = GetRandomFirstArray();
            var nowArray = PickSpawnRotation(randomArrayTemp);
            if (nowArray != null)
            {
                float previewLift = GetPreviewYLift();
                GameUtils.BeginEndlessScheme2PieceColor();
                foreach (Vector3 v in nowArray)
                {   
                    Vector3 vtemp = v;
                    vtemp.y += previewLift;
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
                foreach (Vector3 v in nowArray)
                {   
                    Vector3 vtemp = v;
                    vtemp.y += previewLift;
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
        if (DoubleDropFace.Armed || RangeBlastFace.Armed || BlockMergeFace.Armed
            || RangeMergeFace.Armed || OmniClearFace.Armed || GlobalCollapseFace.Armed
            || SmartFillFace.Armed)
            return true;
        return downCubeType == 3 || downCubeType == 4 || downCubeType == 6 || downCubeType == 7
            || downCubeType == 8 || downCubeType == 9 || downCubeType == 10;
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
    }

    public void BeginSmartFill()
    {
        downCubeType = 10;
        SmartFillFace.Play(this);
    }

    public void FinishSmartFillLanding()
    {
        GoldLaneRound.StampLanded(clones);
        HouseSupplyPad.StampLanded(clones);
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

        float[] ints;
        if (EndlessMode.Active)
        {
            int maxLayer = GetSettledMaxLayer();
            ints = EndlessMode.GetShapeProbabilityByHeight(maxLayer);
        }
        else
        {
            ints = StatusContant.levelConfig?.difficultyObject?.paramsData?.shapeProbability;
            if (!EndlessMode.Active && StatusContant.levelIndex == 3)
                ints = new float[] { 0f, 0.8f, 0.2f };
            else if (!EndlessMode.Active && StatusContant.levelIndex == 4)
                ints = new float[] { 0.1f, 0.2f, 0.7f };
            else if (ints == null || ints.Length < 3)
                ints = ChapterUtil.IsChapter3 ? new float[] { 0f, 1f, 1f } : new float[] { 1f, 1f, 1f };
        }
        int indx;
        if (Level1.TryGetLevel2Spawn(out int forcedAxis, out float[] level2Weights))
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

        // 第五关前三块：田字 × 躺地 / 竖板 / 侧墙
        if (!EndlessMode.Active && StatusContant.levelIndex == 5 && levelSpawnSeq < 3)
        {
            randomType = BlockType.TYPE_O;
            indx = levelSpawnSeq + 1;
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
    void changeCube() {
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
            --boxIndex;
            if (boxIndex < 0)
                boxIndex = randomArray.Count - 1;
            FlashRed();
            return;
        }
        for (int i = 0; i < dest.Count; i++)
        {
            Vector3 p = dest[i];
            clones[i].transform.position = new Vector3(Mathf.Round(p.x), p.y, Mathf.Round(p.z));
        }
        if (!Level1.IsMoveKeyGuideRunning)
            MainManager.changeCubeMusic();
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
        if (minX < -4) kx = -4 - minX;
        else if (maxX > 5) kx = 5 - maxX;
        if (minZ < -4) kz = -4 - minZ;
        else if (maxZ > 5) kz = 5 - maxZ;
        if (minY < 0) ky = -minY;
        return new Vector3(kx, ky, kz);
    }

    bool IsTransformCellValid(Vector3 trs)
    {
        int x = Mathf.RoundToInt(trs.x);
        int y = Mathf.RoundToInt(trs.y);
        int z = Mathf.RoundToInt(trs.z);
        if (x < -4 || x > 5 || z < -4 || z > 5)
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
            viewPitchInitialLocalRotation = viewPitchTransform.localRotation;

        CaptureCameraHomeIfNeeded();
    }

    /// <summary>记录场景里调好的默认机位，消除回退用它（避免写死旧坐标）。</summary>
    void CaptureCameraHomeIfNeeded()
    {
        if (cameraHomeCaptured) return;
        Camera cam = Camera.main;
        if (cam == null) return;
        normalPos = cam.transform.localPosition;
        normalRot = cam.transform.localRotation;
        hitPos = normalPos + CamClearPunchDelta;
        cameraHomeCaptured = true;
    }

    /// <summary>左右旋转（cMain）与 Q/E 俯视仰视（c1）恢复为场景初始朝向。</summary>
    public void ResetViewRotation()
    {
        CacheViewNodes();
        if (viewRootTransform == null)
            return;

        DOTween.Kill(viewRootTransform);
        viewRootTransform.rotation = viewRootInitialRotation;

        if (viewPitchTransform != null)
        {
            DOTween.Kill(viewPitchTransform);
            viewPitchTransform.localRotation = viewPitchInitialLocalRotation;
        }

        eventFlag = true;
        eulerAnglesY = viewRootTransform.eulerAngles.y;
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
        PlayChapter1MoveSfx();
    }

    static void PlayChapter1MoveSfx()
    {
        if (ChapterUtil.GetChapter() != 1)
            return;
        if (Level1.IsMoveKeyGuideRunning)
            return;
        try
        {
            if (MusicManager.Instance != null && MusicManager.Instance.musicMain != null)
                MusicManager.Instance.musicMain.PlayMoveMusic();
        }
        catch { /* 第一章移动音失败不影响操作 */ }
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
            foreach (GameObject clone in clones)
                {
                    if (clone != null) 
                    {
                        Vector3 currentPosition = clone.transform.position;
                        currentPosition.y -= StatusContant.down1_speed;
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
            foreach (GameObject clone in clones)
                {
                    if (clone != null) 
                    {
                        Vector3 currentPosition = clone.transform.position;
                        currentPosition.y -= StatusContant.down1_speed;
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
        GoldLaneRound.StampLanded(clones);
        HouseSupplyPad.StampLanded(clones);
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
            if (currentPosition.x < -4 ||
                currentPosition.x > 5 ||
                currentPosition.z < -4 ||
                currentPosition.z > 5
            )
            {
                FlashRed(trs);
                return false;
            }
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
            bool hitLeft = next.x < -4f;
            bool hitRight = next.x > 5f;
            bool hitBack = next.z < -4f;
            bool hitFront = next.z > 5f;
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
        if (trs.x < -4 ||
            trs.x > 5 ||
            trs.z < -4 ||
            trs.z > 5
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
            if (!DoubleDropFace.Armed && GoldLaneRound.MatchesLane(clone.transform.position))
                continue;
            GameUtils.PlayLandingHighlight(clone.transform);
        }
        EnableLandedBlockShadows();
        GameUtils.RefreshPrefabStackDepth(blocks);
        ClampBlocksAboveGround();
        if (!DoubleDropFace.Armed)
        {
            GoldLaneRound.StampLanded(clones);
            HouseSupplyPad.StampLanded(clones);
        }
    }

    void SettleDoubleDropThenLand(float distance)
    {
        StatusContant.GAMESTATUS = 2;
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


    const float RangeBlastRingDelay = 0.2f;
    const int RangeBlastMaxDist = 3;

    void StartRangeBlast()
    {
        RangeBlastFace.StopPulseAndReset(clones);
        StatusContant.GAMESTATUS = 2;
        SnapClonesToGrid();
        var origins = new List<Vector3>();
        for (int i = 0; i < clones.Count; i++)
        {
            if (clones[i] == null) continue;
            Vector3 p = clones[i].transform.position;
            origins.Add(new Vector3(Mathf.Round(p.x), Mathf.Round(p.y), Mathf.Round(p.z)));
        }
        ScheduleLandingFallback(4f);
        Dictionary<(int, int, int), int> cellDist = BuildRangeBlastCellDist(origins);
        RangeBlastRing(cellDist, 0, new List<Vector3>(), new HashSet<GameObject>(), new HashSet<(int, int, int)>());
    }

    static readonly Vector3Int[] RangeBlastDirs =
    {
        Vector3Int.right, Vector3Int.left, Vector3Int.up, Vector3Int.down,
        new Vector3Int(0, 0, 1), new Vector3Int(0, 0, -1)
    };

    Dictionary<(int x, int y, int z), int> BuildRangeBlastCellDist(List<Vector3> origins)
    {
        var distMap = new Dictionary<(int x, int y, int z), int>();
        var q = new Queue<(int x, int y, int z)>();
        if (origins == null) return distMap;
        for (int i = 0; i < origins.Count; i++)
        {
            Vector3 p = origins[i];
            var key = (Mathf.RoundToInt(p.x), Mathf.RoundToInt(p.y), Mathf.RoundToInt(p.z));
            if (distMap.ContainsKey(key)) continue;
            distMap[key] = 0;
            q.Enqueue(key);
        }
        while (q.Count > 0)
        {
            var c = q.Dequeue();
            int d = distMap[c];
            if (d >= RangeBlastMaxDist) continue;
            for (int i = 0; i < RangeBlastDirs.Length; i++)
            {
                Vector3Int dir = RangeBlastDirs[i];
                var n = (c.x + dir.x, c.y + dir.y, c.z + dir.z);
                if (distMap.ContainsKey(n)) continue;
                distMap[n] = d + 1;
                q.Enqueue(n);
            }
        }
        return distMap;
    }

    void RangeBlastRing(
        Dictionary<(int x, int y, int z), int> cellDist,
        int dist,
        List<Vector3> cleared,
        HashSet<GameObject> blasted,
        HashSet<(int x, int y, int z)> blastedCells)
    {
        List<GameObject> victims = CollectRangeBlastVictims(cellDist, dist, blasted, blastedCells);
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
                blastedCells.Add((cx, cy, cz));
                cleared.Add(new Vector3(cx, cy, cz));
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
            MainManager.KillMusic(dist + 1);
            AwardRangeBlastScore(victims, dist);
            MainManager.PlayBoomFx(victims);
            for (int i = 0; i < victims.Count; i++)
            {
                GameObject b = victims[i];
                if (b == null) continue;
                while (blocks.Remove(b)) { }
                clones.Remove(b);
                HouseSupplyPad.ReturnClearedBlock(b);
            }
        }

        if (dist < RangeBlastMaxDist)
        {
            DOVirtual.DelayedCall(RangeBlastRingDelay, () => RangeBlastRing(cellDist, dist + 1, cleared, blasted, blastedCells))
                .SetUpdate(true)
                .SetId("RangeBlast");
            return;
        }

        FinishRangeBlast(cleared);
    }

    List<GameObject> CollectRangeBlastVictims(
        Dictionary<(int x, int y, int z), int> cellDist,
        int dist,
        HashSet<GameObject> blasted,
        HashSet<(int x, int y, int z)> blastedCells)
    {
        var list = new List<GameObject>();
        var unique = new HashSet<GameObject>();
        IList<GameObject> source = dist == 0 ? clones : blocks;
        if (source == null || cellDist == null) return list;

        for (int i = 0; i < source.Count; i++)
        {
            GameObject b = source[i];
            if (b == null || blasted.Contains(b) || !unique.Add(b))
                continue;
            if (dist > 0 && GameUtils.IsIndestructible(b))
                continue;
            Vector3 p = b.transform.position;
            var cell = (Mathf.RoundToInt(p.x), Mathf.RoundToInt(p.y), Mathf.RoundToInt(p.z));
            if (blastedCells.Contains(cell))
                continue;
            if (!cellDist.TryGetValue(cell, out int d) || d != dist)
                continue;
            list.Add(b);
        }
        return list;
    }

    void AwardRangeBlastScore(List<GameObject> victims, int dist)
    {
        if (victims == null || victims.Count == 0) return;
        int m = Mathf.Max(1, RangeBlastMaxDist + 1 - dist);
        var scores = new List<int>(victims.Count);
        int n = 0;
        int gained = 0;
        for (int i = 0; i < victims.Count; i++)
        {
            GameObject b = victims[i];
            int s = 0;
            if (b != null && !GameUtils.IsGoldClearBlock(b))
                s = m * GameUtils.GetClearValueMultiplier(b);
            scores.Add(s);
            if (s > 0)
            {
                n++;
                gained += s;
            }
        }
        if (gained <= 0) return;
        MitBitSfxRuntime.ResetHudFlyNoteRound();
        GameUtils.ShowBlockClearScore(gained, 1, m, 1);
        LevelScorePanel.ShowClearFormula(n, 1, m, gained);
        if (!ScoreNumberBurstFx.PlayFromBlocks(victims, scores) && Score2Manager.Instance != null)
        {
            MitBitSfxRuntime.PlayScoreHudLand();
            Score2Manager.Instance.AddScore(gained);
        }
        HouseSupplyUi.NotifyCleared(victims, gained);
        ScoreNumberBurstFx.WaitUntilIdle(() => Score2Manager.Instance?.FlushPendingVictory());
    }

    void FinishRangeBlast(List<Vector3> cleared)
    {
        RangeBlastFace.Disarm();
        DOTween.Kill("RangeBlast");
        if (cleared == null || cleared.Count == 0)
        {
            FinishLanding();
            return;
        }
        QueueLocalColumnFallAfterClear(cleared);
    }

    void StartOmniClear()
    {
        OmniClearFace.StopPulseAndReset(clones);
        StatusContant.GAMESTATUS = 2;
        SnapClonesToGrid();
        ScheduleLandingFallback(4f);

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
            FinishLanding();
            return;
        }

        OmniClearLineFx.Show(originCells, victimCells, () =>
        {
            ExecuteOmniClear(victims, cleared);
        });
    }

    void ExecuteOmniClear(List<GameObject> victims, List<Vector3> cleared)
    {
        if (victims == null || victims.Count == 0)
        {
            OmniClearFace.ClearFromBlocks(clones);
            OmniClearFace.Disarm();
            FinishLanding();
            return;
        }

        OmniClearSfx.Play();
        PlayLineClearPresentation(victims, 1, 0, 0, asRowColClear: true);
        OmniClearFace.ClearFromBlocks(clones);
        OmniClearFace.Disarm();

        List<GameObject> captured = victims;
        List<Vector3> capturedCleared = cleared;
        DOVirtual.DelayedCall(0.08f, () =>
        {
            AwardOmniClearScore(captured);
            for (int i = 0; i < captured.Count; i++)
            {
                GameObject b = captured[i];
                if (b == null) continue;
                while (blocks.Remove(b)) { }
                clones.Remove(b);
                HouseSupplyPad.ReturnClearedBlock(b);
            }
            if (capturedCleared == null || capturedCleared.Count == 0)
                FinishLanding();
            else
                QueueLocalColumnFallAfterClear(capturedCleared);
        }).SetUpdate(true).SetId("OmniClearFx");
    }

    void StartGlobalCollapse()
    {
        GlobalCollapseFace.StopPulseAndReset(clones);
        StatusContant.GAMESTATUS = 2;
        SnapClonesToGrid();
        ScheduleLandingFallback(4f);
        isBoomCombe = true;
        GlobalCollapseFace.ClearFromBlocks(clones);
        GlobalCollapseFace.Disarm();
        skillShakeGround();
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
            var cell = (Mathf.RoundToInt(p.x), Mathf.RoundToInt(p.y), Mathf.RoundToInt(p.z));
            if (originCells.Contains(cell) || !uniqueCells.Add(cell))
                continue;
            if (!OmniCellOnAnyAxis(cell, originCells))
                continue;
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
        if (victims == null || victims.Count == 0) return;
        var scores = new List<int>(victims.Count);
        int n = 0;
        int gained = 0;
        for (int i = 0; i < victims.Count; i++)
        {
            GameObject b = victims[i];
            int s = GameUtils.GetBlockClearScore(b);
            scores.Add(s);
            if (s > 0)
            {
                n++;
                gained += s;
            }
        }
        if (gained <= 0) return;
        MitBitSfxRuntime.ResetHudFlyNoteRound();
        GameUtils.ShowBlockClearScore(gained, 1, 1, 1);
        LevelScorePanel.ShowClearFormula(n, 1, 1, gained);
        if (!ScoreNumberBurstFx.PlayFromBlocks(victims, scores) && Score2Manager.Instance != null)
        {
            MitBitSfxRuntime.PlayScoreHudLand();
            Score2Manager.Instance.AddScore(gained);
        }
        HouseSupplyUi.NotifyCleared(victims, gained);
        ScoreNumberBurstFx.WaitUntilIdle(() => Score2Manager.Instance?.FlushPendingVictory());
    }

    bool blockMergeFinishing;
    bool mergeColumnFallPending;

    void StartBlockMerge()
    {
        bool range3 = RangeMergeFace.Armed;
        blockMergeFinishing = false;
        mergeColumnFallPending = false;
        BlockMergeFace.StopPulseAndReset(clones);
        RangeMergeFace.StopPulseAndReset(clones);
        StatusContant.GAMESTATUS = 2;
        SnapClonesToGrid();

        var cores = new List<GameObject>();
        var originCells = new HashSet<(int x, int y, int z)>();
        if (clones != null)
        {
            for (int i = 0; i < clones.Count; i++)
            {
                GameObject b = clones[i];
                if (b == null || cores.Contains(b)) continue;
                cores.Add(b);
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
        if (claimed.Count == 0)
        {
            FinishBlockMergeAfterAbsorb(cores, null, new List<Vector3>());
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

        var absorbByCore = new Dictionary<GameObject, int>();
        var cleared = new List<Vector3>();
        var clearedCells = new HashSet<(int, int, int)>();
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
        ScheduleLandingFallback(total + 2.5f);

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

        DOVirtual.Float(0f, total, total, elapsed =>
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
        })
            .SetEase(Ease.Linear)
            .SetUpdate(true)
            .SetId("BlockMerge")
            .OnComplete(AbsorbRemainingAndFinish);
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
        BlockMergeMagnetSfx.Stop();
        BlockMergeFace.ClearFromBlocks(cores);
        BlockMergeFace.Disarm();
        RangeMergeFace.ClearFromBlocks(cores);
        RangeMergeFace.Disarm();
        StampMergeNumbers(absorbByCore);

        if (cleared == null || cleared.Count == 0)
        {
            FinishLanding();
            return;
        }
        mergeColumnFallPending = true;
        QueueLocalColumnFallAfterClear(cleared);
    }

    void cubeDownEndType2(float distance){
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
        if (reosXz.Count == 0)
        {
            mergeColumnFallPending = false;
            OnClearFallAnimationComplete();
            return;
        }
        bool playMergeFallSfx = mergeColumnFallPending;
        mergeColumnFallPending = false;
        ScheduleLandingFallback();
        Sequence sequence = DOTween.Sequence().SetUpdate(true);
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
                sequence.Join(landed.transform.DOMoveY(targetY, .5f).SetEase(Ease.OutBounce).SetUpdate(true).OnStart(() => {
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
            if (anyFell && MusicManager.Instance != null)
                MusicManager.Instance.PlayDownMusic1();
            OnClearFallAnimationComplete();
        });  
    }

    /// <summary>局部列下落或全局崩塌动画结束后：大消除已走震塌则继续检测；否则进入消除检测链。</summary>
    void OnClearFallAnimationComplete()
    {
        GameUtils.RefreshPrefabStackDepth(blocks);
        if (!isBoomCombe)
        {
            FinishLanding();
            return;
        }
        checkLineBoomActor();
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
                foreach (GameObject a in lis1)
                {
                    blocks.Remove(a);
                    PlayBlockPool.ReturnCube(a);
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
                    foreach (GameObject a in result)
                    {
                        blocks.Remove(a);
                        PlayBlockPool.ReturnCube(a);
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
        if (Level1.AwaitingColLineClear)
            SnapBlocksToGrid();
        GameUtils.RefreshPrefabStackDepth(blocks);
        MitBitSfxRuntime.ResetHudFlyNoteRound();
        checkLineBoomActor();
        PlayLandingSoundIfNeeded();
    }

    void FinishBoomChain()
    {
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
        shakeNum = 0;
        reosXz.Clear();
        ResetKillBars();
        EndlessSpecialBlocks.EnsureQuotaForCurrentScheme();

        // 通关演出已开始：不再开新块
        if (StatusContant.FLAG == 2 || StatusContant.UPDATEFLAG == 2)
        {
            ClearFastDropHoldState();
            clones?.Clear();
            return;
        }

        StatusContant.GAMESTATUS = 1;
        if (InterceptBoomChainFinish != null && InterceptBoomChainFinish.Invoke())
            return;
        DOTween.Kill("LineClearFx");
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
            Debug.LogWarning("Landing fallback: forcing next box");
            isBoomCombe = false;
            isDownboom = false;
            isCombed = false;
            StatusContant.GAMESTATUS = 1;
            CreateBox();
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
            return;
        }
        nextUpNew();
    }
    void skillShakeGround(){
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
        if (killCount >= 2)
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
                foreach (GameObject b in desList)
                {
                    if (b == null) continue;
                    blocks.Remove(b);
                    clones.Remove(b);
                    HouseSupplyPad.ReturnClearedBlock(b);
                }  
                DOVirtual.DelayedCall(0.1f, () =>
                {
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
            cam.transform.localPosition = normalPos;
            cam.transform.localRotation = normalRot;
        }
    }

    /// <summary>
    /// 消除后镜头推近 / 回位：非线性减速刹车，并轻微过冲回弹。
    /// </summary>
    void TweenCameraPose(Vector3 targetLocalPos, Quaternion targetLocalRot, float duration)
    {
        Camera cam = Camera.main;
        if (cam == null) return;

        DOTween.Kill(CamClearMoveId);
        Sequence seq = DOTween.Sequence().SetUpdate(true).SetId(CamClearMoveId);
        seq.Join(cam.transform.DOLocalMove(targetLocalPos, duration)
            .SetEase(Ease.OutBack, CamClearOvershoot));
        seq.Join(cam.transform.DOLocalRotateQuaternion(targetLocalRot, duration)
            .SetEase(Ease.InOutCubic));
    }

    /// <summary>拉近后停住等金币/分数飞进 HUD，飞完再回常位。</summary>
    void ZoomCameraInThenHoldReturn()
    {
        if (HoldZoomCamera.IsHeld) return;
        CaptureCameraHomeIfNeeded();
        Camera cam = Camera.main;
        if (cam == null) return;
        int epoch = ++camClearEpoch;
        DOTween.Kill(CamClearHoldId);
        TweenCameraPose(hitPos, normalRot, CamClearMoveDuration);
        Chapter2Quad2ClearMove.PunchIn(CamClearMoveDuration, CamClearOvershoot);
        DOVirtual.DelayedCall(CamClearMoveDuration, () =>
        {
            if (epoch != camClearEpoch) return;
            BeginCamHoldUntilHudFlyIdle(epoch);
        }).SetId(CamClearHoldId).SetUpdate(true);
    }

    void BeginCamHoldUntilHudFlyIdle(int epoch)
    {
        if (GoldCoinBurstFx.IsBusy || ScoreNumberBurstFx.IsBusy)
        {
            WaitHudFlyIdleThenReturn(epoch);
            return;
        }

        DOTween.Kill(CamClearHoldId);
        DOVirtual.DelayedCall(CamClearFlyGraceSeconds, () =>
        {
            if (epoch != camClearEpoch) return;
            WaitHudFlyIdleThenReturn(epoch);
        }).SetId(CamClearHoldId).SetUpdate(true);
    }

    void WaitHudFlyIdleThenReturn(int epoch)
    {
        WaitHudFlyIdle(() =>
        {
            if (epoch != camClearEpoch) return;
            TweenCameraPose(normalPos, normalRot, CamClearReturnDuration);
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
        TweenCameraPose(normalPos, normalRot, CamClearReturnDuration);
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
        ZoomCameraInThenHoldReturn();
        isBoomCombe = true;
        ScheduleBoomFallback();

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
        bool shouldThemeRecolor = !EndlessMode.Active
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

        // 无限模式：只有崩塌才粒子大爆；其它消除走碎块。非无限：多消+主题色仍用粒子。
        bool useParticleBurst = EndlessMode.Active
            ? ShouldGlobalCollapse(xyLineCount, zyLineCount, killCount)
            : (multiRow && GameUtils.PlayColorThemeEnabled);

        if (useParticleBurst)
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
                // 普通消除：碎块跟被消方块同色；连消/多消：跟主题色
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
        MainManager.PlayBoom(desList, killCount, lineCount, lineBases);
        foreach (GameObject b in desList)
        {
            if (b == null) continue;
            EndlessSpecialBlocks.Unregister(b);
            blocks.Remove(b);
            clones.Remove(b);
            HouseSupplyPad.ReturnClearedBlock(b);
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
        if (!Level1.IsClearTutorialRunning && !Level1.IsMoveKeyGuideRunning)
            HideTsCube();
        reosXz.Clear();

        var eval = TetrisChecker.EvaluateFullLineClear(blocks);
        List<GameObject> desList = eval.destroyBlocks;
        List<GameObject> digitHits = eval.digitHitBlocks;
        if (desList.Count == 0 && (digitHits == null || digitHits.Count == 0))
        {
            EndlessSpecialBlocks.EnsureQuotaForCurrentScheme();
            checkLineBoomNext(0);
            return;
        }

        int lineCount = Mathf.Max(1, eval.lineCount);
        int xyLines = eval.xyLineCount;
        int zyLines = eval.zyLineCount;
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
        DOVirtual.DelayedCall(0.08f, () =>
        {
            try
            {
                ApplyLineClearRemoval(desList, clearLines, lineBases);
                EndlessSpecialBlocks.ApplyDigitHits(digitHits);
                // 仅数字扣血、没有炸掉任何块：行仍满，不能立刻再判消，否则会死循环
                if (desList.Count == 0)
                {
                    FinishBoomChain();
                    return;
                }
                if (ShouldGlobalCollapse(xyLines, zyLines, killCount))
                    skillShakeGround();
                else
                    QueueLocalColumnFallAfterClear(clearedCells);
            }
            catch (System.Exception e)
            {
                Debug.LogException(e);
                FinishBoomChain();
            }
        }).SetId("LineClearFx");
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
            tsCube.transform.position = new Vector3(Mathf.Round(p.x), landY, Mathf.Round(p.z));
            tsCube.transform.rotation = clone.transform.rotation;

            index++;
        }

        for (int i = index; i < tsCubes.Count; i++)
            tsCubes[i].SetActive(false);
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
        float height = (maxY+1)/10f;
        changePanel.transform.DOScaleY(height,.3f);
        // 最高超过 6 层开始红闪警告（原先 >8）
        if (maxY > 6)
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

    void ClearFastDropHoldState()
    {
        if (fastDropAccelActive)
            RestoreFastDropAccelSpeed();
        fastDropPressUnscaledTime = -1f;
        fastDropAccelActive = false;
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

    void RestoreFastDropAccelSpeed()
    {
        if (StatusContant.down1_speedTemp > 0.0001f)
            StatusContant.down1_speed = StatusContant.down1_speedTemp;
    }

    void BeginFastDropAccel()
    {
        if (fastDropAccelActive)
            return;
        fastDropAccelActive = true;
        RefreshFastDropAccelSpeed();
        FallingBlockAccelTrail.Attach(clones);
        if (!Level1.IsMoveKeyGuideRunning)
            FastDropAccelSfx.Start();
    }

    /// <summary>兼容旧名（已不再参与计算）。</summary>
    public const float FastDropAccelMul = 120f;

    /// <summary>
    /// 按 ↓ 固定每帧位移 2.4（全关统一，不乘自然下落速度）。
    /// </summary>
    public const float FastDropFixedSpeed = 2.4f;

    /// <summary>按 ↓ 中：写入固定下落速度（不读关卡 downSpeed1）。</summary>
    public void RefreshFastDropAccelSpeed()
    {
        if (!fastDropAccelActive)
            return;
        StatusContant.down1_speed = FastDropFixedSpeed;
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

        float remaining = FastDropFixedSpeed;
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

    /// <summary>
    /// 按下 ↓：立刻以固定速度下落，松手也不停，一直落到落地。
    /// 落地后若仍按住，需先松手再认下一次按下。
    /// </summary>
    void UpdateFastDropTapHold()
    {
        KeyCode fastDropKeyCode = GameUtils.GetKeyForAction("fastdrop");
        if (fastDropKeyCode == KeyCode.None)
            fastDropKeyCode = KeyCode.DownArrow;

        var key2 = KeyUtils.ToKey(fastDropKeyCode);

        bool physicallyHeld = Input.GetKey(fastDropKeyCode);
        if (Keyboard.current != null && key2 != UnityEngine.InputSystem.Key.None)
            physicallyHeld = physicallyHeld || Keyboard.current[key2].isPressed;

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

        bool canStartDrop = InputStatus.GetKey("fastdrop")
            && StatusContant.GAMESTATUS == 1
            && clones != null && clones.Count > 0
            && !fastDropAccelActive;

        // 按下沿：立刻以固定速度下落，直到落地（松手不取消）
        if (canStartDrop && physicallyHeld && !fastDropKeyHeld)
        {
            fastDropKeyHeld = true;
            fastDropPressUnscaledTime = Time.unscaledTime;
            BeginFastDropAccel();
        }

        if (!physicallyHeld)
            fastDropKeyHeld = false;

        // 落地过程中清状态
        if (fastDropAccelActive
            && StatusContant.GAMESTATUS != 1
            && !(Level1.IsClearTutorialRunning || Level1.IsMoveKeyGuideRunning))
        {
            EndFastDropForLanding();
        }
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
        if (clearTutorialPauseAutoFall)
            return;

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
        Keyboard kb = Keyboard.current;
        return kb != null && kb.tabKey.wasPressedThisFrame;
    }

    // bool setEvelCubes();
    void Update()
    {
        // K 毛玻璃预览改由 VictoryScreenFx.Update 处理（避免本脚本未跑 Update 时无反应）

        if (PressedSkillTab()
            && SkillLoadout.MaxPicks > 0
            && SkillLoadout.RemainingCount <= 0
            && !SkillUseOverlayUi.IsOpen
            && !HouseSupplyUi.IsOpen
            && !Level2ClearHintUi.IsVisible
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
        if (SkillPickPageUi.IsVisible)
            return;
        if(StatusContant.UPDATEFLAG==2){
           return;
        }

        // 落地卡死时 GAMESTATUS=2，也要能恢复（不能放进下面 GAMESTATUS==1 分支）
        RecoverStuckFallingState();

        if (SmartFillFace.Waiting)
            SmartFillFace.TryLaunch(this);

        // CreateBox();
        
        if(StatusContant.GAMESTATUS==1 || Level1.IsClearTutorialRunning || Level1.IsMoveKeyGuideRunning){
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

            if (canControlFallingPiece && Input.GetKey(GameUtils.GetKeyForAction("moveforward")))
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
                        if (eulerAnglesY == 0)
                        {
                            if (checkMove(new Vector3(0, 0, 1)))
                                moveCube(2, false);
                        }
                        if (eulerAnglesY == 90)
                        {
                            if (checkMove(new Vector3(1, 0, 0)))
                                moveCube(1, true);
                        }
                        if (eulerAnglesY == 180)
                        {
                            if (checkMove(new Vector3(0, 0, -1)))
                                moveCube(2, true);
                        }
                        if (eulerAnglesY == 270)
                        {
                            if (checkMove(new Vector3(-1, 0, 0)))
                                moveCube(1, false);
                        }
                    }
                }
            }

            if (canControlFallingPiece && Input.GetKey(GameUtils.GetKeyForAction("movebackward")))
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
                        if (eulerAnglesY == 0)
                        {
                            if (checkMove(new Vector3(0, 0, -1)))
                                moveCube(2, true);
                        }
                        if (eulerAnglesY == 90)
                        {
                            if (checkMove(new Vector3(-1, 0, 0)))
                                moveCube(1, false);
                        }
                        if (eulerAnglesY == 270)
                        {
                            if (checkMove(new Vector3(1, 0, 0)))
                                moveCube(1, true);
                        }
                        if (eulerAnglesY == 180)
                        {
                            if (checkMove(new Vector3(0, 0, 1)))
                                moveCube(2, false);
                        }
                    }
                }
            }

            if (canControlFallingPiece && Input.GetKey(GameUtils.GetKeyForAction("moveleft")))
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
                        if (eulerAnglesY == 0)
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

            if (canControlFallingPiece && Input.GetKey(GameUtils.GetKeyForAction("moveright")))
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
                        if (eulerAnglesY == 0)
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

           
            if (canControlFallingPiece
                && Input.GetKeyDown(GameUtils.GetKeyForAction("shapeswitch"))
                && InputStatus.GetKey("shapeswitch")
                && !shapeGuideActive)
            {
                boxIndex++;
                boxIndex %= randomArray.Count;
                changeCube();
            }

            // 智能填充等待时 yingzi 停在预定飞入格，不要被落地预览覆盖
            if (!SmartFillFace.Waiting
                && (StatusContant.GAMESTATUS == 1
                    || ((Level1.IsClearTutorialRunning || Level1.IsMoveKeyGuideRunning) && clones != null && clones.Count > 0)))
                updateTS();
        }
        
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
            if(eventFlag){
                CacheViewNodes();
                if (viewRootTransform == null)
                    return;
                eventFlag = false;
                Quaternion originalRot = viewRootTransform.rotation;
                Quaternion targetRotation = originalRot * Quaternion.Euler(0, -90, 0);
                viewRootTransform.DORotateQuaternion(targetRotation, 0.2f)
                    .OnComplete(() => 
                    {
                        eventFlag = true;
                        setAngles();
                    });
            }
        }
        if (Input.GetKey(GameUtils.GetKeyForAction("lookdown")) && InputStatus.GetKey("lookdown"))
        {
            if(eventFlag){
                CacheViewNodes();
                Transform cubeTransform = viewPitchTransform;
                if (cubeTransform == null)
                    return;
                eventFlag = false;
                const float pitchStep = 20f;
                const float maxPitch = 80f;
                float currentX = cubeTransform.eulerAngles.x;
                if(currentX < maxPitch){
                    float targetX = Mathf.Min(currentX + pitchStep, maxPitch);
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
                const float pitchStep = 20f;
                const float minPitch = 0f;
                float currentX = cubeTransform.eulerAngles.x;
                if(currentX > minPitch){
                    float targetX = Mathf.Max(currentX - pitchStep, minPitch);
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
        if (Input.GetKeyDown(KeyCode.R))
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
        
        if (Input.GetKeyDown(KeyCode.T))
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
