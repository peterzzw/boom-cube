// SPDX-License-Identifier: MIT
using System.Collections.Generic;
using DG.Tweening;
using UnityEngine;
using UnityEngine.Rendering;

/// <summary>
/// 第 8 / 9 关：16×16 底座（10×10 内场 + 外白 3 圈），墙不显示。
/// 第二章同样藏墙，平台做成半格厚的台面，并随升级放大。
/// 平台升级后同样走外圈：白圈、推平台、外圈加速。
/// 下落件与平台相对走位，平台自己平移，让下落件留在屏幕中间；整组不能离开平台。
/// </summary>
public static class Level8PushWall
{
    public const int WidePlatformMin = -7;
    public const int WidePlatformMax = 8;
    public const int BasePlayMin = -4;
    public const int BasePlayMax = 5;
    public static int PlatformMin =>
        ChapterUtil.IsChapter1Level9 ? BasePlayMin
        : ChapterUtil.UsesExpandedPlatform ? Chapter2RunUpgrades.BoardMin : WidePlatformMin;
    public static int PlatformMax =>
        ChapterUtil.IsChapter1Level9 ? BasePlayMax
        : ChapterUtil.UsesExpandedPlatform ? Chapter2RunUpgrades.BoardMax : WidePlatformMax;
    /// <summary>镜头窗口始终 10×10；外圈按第 8 关推平台。</summary>
    public static int DefaultWallMin => BasePlayMin;
    public static int DefaultWallMax => BasePlayMax;
    static int WallOffsetMin => PlatformMin - BasePlayMin;
    static int WallOffsetMax => PlatformMax - BasePlayMax;
    static float PlatformScale => PlatformMax - PlatformMin + 1;
    /// <summary>与 GoldLaneRound 一致：逻辑格 n 的外观中心在 n-0.5，格子占 [n-1, n]。</summary>
    const float CellVisual = -0.5f;
    const string WallRootName = "qiang";
    const string LeftoverFrameName = "Level8WallWindow";
    const string LeftoverMadePrefix = "L8W_";
    const string RingFillName = "Level8RingFill";
    const string GridRootName = "Level8Grid";
    const string GroundSheetName = "Chapter2GroundSheet";
    const string Chapter2BaseName = "Chapter2Base";
    const float RingFillLift = 0.08f;
    const float GridLift = RingFillLift + 0.03f;
    const float GridLineWidth = 0.06f;
    /// <summary>第二章台面厚度：半个方块高。Unity Cube 本地高 1。</summary>
    const float Chapter2PlatformThickness = 0.5f;
    /// <summary>底座略下沉，避免盖住地面。</summary>
    const float Chapter2PlatformDrop = 0.2f;

    static bool active;
    static int ox;
    static int oz;
    static Transform g1;
    static Transform tai;
    static Transform qiang;
    static Transform cubeHeight;
    static Transform cubeHeightWrap;
    static readonly string[] OuterWallNames = { "Plane", "Plane (2)", "Plane (3)", "Plane (4)" };
    static readonly Transform[] outerWalls = new Transform[4];
    static readonly Vector3[] outerWallBasePos = new Vector3[4];
    static readonly Vector3[] outerWallBaseScale = new Vector3[4];
    static readonly bool[] outerWallCaptured = new bool[4];
    static Transform ringFill;
    static Transform l8Grid;
    static Transform groundSheet;
    static Material groundSheetMat;
    static Transform chapter2Base;
    static Material chapter2BaseMat;
    static Mesh chapter2BaseMesh;
    static readonly List<Renderer> taiRenderers = new List<Renderer>();
    static Vector3 taiBaseScale = Vector3.one;
    static Vector3 taiBasePos;
    static Vector3 taiPlayPos;
    static bool taiCaptured;
    static Vector3 qiangRestPos;
    static Vector3 qiangBaseScale = Vector3.one;
    static bool qiangRestCaptured;
    static Vector3 cubeHeightBasePos;
    static Vector3 cubeHeightBaseScale = Vector3.one;
    static bool cubeHeightCaptured;
    static Vector3 cubeHeightWrapBasePos;
    static Vector3 cubeHeightWrapBaseScale = Vector3.one;
    static bool cubeHeightWrapCaptured;
    static GridLineRenderer grid;
    static int gridBaseSize = 10;
    static Vector3 gridBaseOffset;
    static float gridBaseYOffset;
    static bool gridCaptured;
    static float floorTopY = -2f;
    static readonly List<Renderer> hiddenWallFloors = new List<Renderer>();
    static bool wallFxHidden;
    static readonly List<GameObject> wallFxObjs = new List<GameObject>();
    static readonly List<bool> wallFxWasActive = new List<bool>();
    static readonly List<GameObject> wellMeshHidden = new List<GameObject>();
    static readonly List<bool> wellMeshWasActive = new List<bool>();

    static bool openingSpawned;

    /// <summary>x, z, 高度(1–3)。墙内外都铺，最高 3 层。</summary>
    static readonly int[,] OpeningStacks =
    {
        { -3, -4, 2 },
        { -3, 1, 1 },
        { -3, 5, 2 },
        { 0, -3, 3 },
        { 0, 2, 1 },
        { 3, -4, 1 },
        { 3, 0, 2 },
        { 3, 4, 3 },
        { 5, -2, 2 },
        { 5, 3, 1 },
        { -1, 4, 2 },
        { 1, -1, 1 },
        { -6, -5, 2 },
        { -6, 2, 1 },
        { -6, 6, 2 },
        { -4, -2, 1 },
        { -4, 3, 2 },
        { -4, 5, 3 },
        { -2, -6, 2 },
        { -2, 2, 3 },
        { -2, 6, 1 },
        { -1, -4, 1 },
        { 0, 5, 2 },
        { 1, 2, 2 },
        { 2, -5, 3 },
        { 2, 3, 1 },
        { 4, -1, 2 },
        { 4, 6, 1 },
        { 6, -4, 2 },
        { 6, 1, 1 },
        { 6, 5, 3 },
        { 7, -1, 1 },
        { 7, 4, 2 },
        { -7, 0, 2 },
        { -5, -7, 1 },
        { 5, -6, 2 }
    };

    public static Transform GroundRoot => g1;
    public static Vector3 VisualFollowLocal => new Vector3(-ox, 0f, -oz);
    public static float FloorWorldY => floorTopY;

    public static bool Active =>
        active && !EndlessMode.Active && ChapterUtil.UsesWidePlatform;

    /// <summary>墙可隐藏，推平台从开局就开：下落件留在屏幕中间。第七关和升过级的第二章底座不推移。</summary>
    public static bool HasPushWall => Active && !MatchesLevel7Platform;

    /// <summary>围墙一律不显示；第二章用加厚平台代替。</summary>
    public static bool ShowsPushWall => false;

    public static bool UsesChapter2PlatformSlab =>
        ChapterUtil.IsRoguelikeEncounter
        && RoguelikeMap.Campaign == RoguelikeMap.CampaignChapter2;

    /// <summary>第七关，以及第二章平台升过 10×10：不推底座、不外圈加速、原格子铺满、消除不拉近。</summary>
    public static bool MatchesLevel7Platform =>
        ChapterUtil.IsChapter1Level8
        || (UsesChapter2PlatformSlab && ChapterUtil.UsesExpandedPlatform);

    /// <summary>第二章平台还是 10×10：开落高度和下落速度跟第 6 关。</summary>
    public static bool UsesChapter2TenBoard =>
        UsesChapter2PlatformSlab && !ChapterUtil.UsesExpandedPlatform;

    static readonly Color[] Chapter2GroundColors =
    {
        new Color(0.10f, 0.16f, 0.32f, 1f),
        new Color(0.08f, 0.26f, 0.28f, 1f),
        new Color(0.22f, 0.10f, 0.32f, 1f),
        new Color(0.32f, 0.10f, 0.14f, 1f),
        new Color(0.08f, 0.24f, 0.14f, 1f),
        new Color(0.32f, 0.20f, 0.08f, 1f),
        new Color(0.10f, 0.18f, 0.38f, 1f),
        new Color(0.28f, 0.08f, 0.22f, 1f)
    };
    static readonly Color[] Chapter2BaseGlowColors =
    {
        new Color(0.35f, 0.62f, 1.00f, 1f),
        new Color(0.22f, 0.92f, 0.95f, 1f),
        new Color(0.78f, 0.42f, 1.00f, 1f),
        new Color(1.00f, 0.42f, 0.48f, 1f),
        new Color(0.38f, 0.95f, 0.52f, 1f),
        new Color(1.00f, 0.76f, 0.28f, 1f),
        new Color(0.45f, 0.75f, 1.00f, 1f),
        new Color(1.00f, 0.42f, 0.85f, 1f)
    };
    static int taiColorIndex;
    static Tween taiColorTween;
    static readonly List<Renderer> taiPainted = new List<Renderer>();
    static readonly List<Material> taiSharedMats = new List<Material>();

    /// <summary>方块落地：第二章加厚平台换一色。</summary>
    public static void OnBlockLanded()
    {
        if (!UsesChapter2PlatformSlab)
            return;
        if (tai == null)
            BindScene();
        if (tai == null)
            return;
        taiColorIndex = (taiColorIndex + 1) % Chapter2GroundColors.Length;
        PaintChapter2Tai(true);
    }

    /// <summary>
    /// 消除 / 技能时藏外墙（mainPanel 下 Plane / Plane(2–4)）和内墙 cubeHeight。
    /// </summary>
    public static void HideWallForFx()
    {
        if (!ShowsPushWall || wallFxHidden)
            return;
        if (g1 == null)
            BindScene();
        wallFxHidden = true;
        HideMarkedWallNodes();
    }

    static void HideMarkedWallNodes()
    {
        Transform cubeHeight = FindNamed(g1, "cubeHeight");
        RememberAndHide(cubeHeight);

        Transform groundRoot = g1 != null ? g1.parent : null;
        if (groundRoot == null)
        {
            GameObject groundGo = GameObject.FindWithTag("ground");
            if (groundGo != null)
                groundRoot = groundGo.transform;
        }
        Transform panel = groundRoot != null ? groundRoot.parent : null;
        if (panel == null)
            return;
        for (int i = 0; i < panel.childCount; i++)
        {
            Transform child = panel.GetChild(i);
            if (child == null)
                continue;
            string n = child.name;
            if (n == "Plane" || n == "Plane (2)" || n == "Plane (3)" || n == "Plane (4)")
                RememberAndHide(child);
        }
    }

    public static void ShowWallAfterFx()
    {
        if (!wallFxHidden)
            return;
        for (int i = 0; i < wallFxObjs.Count; i++)
        {
            GameObject go = wallFxObjs[i];
            if (go != null)
                go.SetActive(wallFxWasActive[i]);
        }
        wallFxObjs.Clear();
        wallFxWasActive.Clear();
        wallFxHidden = false;
        ApplyWallEnclosure();
        if (Active)
            ApplyWallVisual();
    }

    static void RememberAndHide(Transform t)
    {
        if (t != null)
            RememberAndHide(t.gameObject);
    }

    static void RememberAndHide(GameObject go)
    {
        if (go == null)
            return;
        for (int i = 0; i < wallFxObjs.Count; i++)
        {
            if (wallFxObjs[i] == go)
                return;
        }
        wallFxObjs.Add(go);
        wallFxWasActive.Add(go.activeSelf);
        if (go.activeSelf)
            go.SetActive(false);
    }

    static void ForgetWallFxHide()
    {
        wallFxObjs.Clear();
        wallFxWasActive.Clear();
        wallFxHidden = false;
    }

    public static int WallMinX => DefaultWallMin;
    public static int WallMaxX => DefaultWallMax;
    public static int WallMinZ => DefaultWallMin;
    public static int WallMaxZ => DefaultWallMax;

    public static int MoveMin => Active ? PlatformMin - ox : DefaultWallMin;
    public static int MoveMax => Active ? PlatformMax - ox : DefaultWallMax;

    public static bool IsInsideWall(int x, int z)
    {
        if (!HasPushWall)
        {
            return x >= DefaultWallMin && x <= DefaultWallMax
                && z >= DefaultWallMin && z <= DefaultWallMax;
        }
        return x >= WallMinX && x <= WallMaxX && z >= WallMinZ && z <= WallMaxZ;
    }

    public static bool IsOnPlatform(int x, int z) =>
        x >= PlatformMin && x <= PlatformMax && z >= PlatformMin && z <= PlatformMax;

    /// <summary>落在 16×16 外圈格上。</summary>
    public static bool IsOnColoredRing(Vector3 world)
    {
        if (!Active)
            return false;
        ToBoard(Mathf.RoundToInt(world.x), Mathf.RoundToInt(world.z), out int bx, out int bz);
        return CellRing(bx, bz) > 0;
    }

    /// <summary>世界格 → 平台格（平台平移后金币/房子落位仍按盘面坐标对）。</summary>
    public static void ToBoard(int worldX, int worldZ, out int boardX, out int boardZ)
    {
        if (!Active)
        {
            boardX = worldX;
            boardZ = worldZ;
            return;
        }
        boardX = worldX + ox;
        boardZ = worldZ + oz;
    }

    public static void GetMoveBounds(out int minX, out int maxX, out int minZ, out int maxZ)
    {
        if (!Active)
        {
            minX = minZ = DefaultWallMin;
            maxX = maxZ = DefaultWallMax;
            return;
        }
        minX = PlatformMin - ox;
        maxX = PlatformMax - ox;
        minZ = PlatformMin - oz;
        maxZ = PlatformMax - oz;
    }

    public static bool IsInsideMoveBounds(float x, float z) =>
        IsInsideMoveBounds(Mathf.RoundToInt(x), Mathf.RoundToInt(z));

    public static bool IsInsideMoveBounds(int x, int z)
    {
        if (!Active)
        {
            return x >= DefaultWallMin && x <= DefaultWallMax
                && z >= DefaultWallMin && z <= DefaultWallMax;
        }
        ToBoard(x, z, out int bx, out int bz);
        return IsOnPlatform(bx, bz);
    }

    public static bool IsInsideWall(Vector3 pos) =>
        IsInsideWall(Mathf.RoundToInt(pos.x), Mathf.RoundToInt(pos.z));

    /// <summary>范围爆炸覆盖：宽平台用整盘，其它关仍是 10×10。</summary>
    public static bool IsInsideBlastField(int x, int z)
    {
        if (Active)
            return IsInsideClearField(x, z);
        return IsInsideWall(x, z);
    }

    /// <summary>满行消除范围：第 8/9 关整块 16×16 平台，其它关仍是 10×10。</summary>
    public static bool IsInsideClearField(int x, int z)
    {
        if (!Active)
            return x >= DefaultWallMin && x <= DefaultWallMax
                && z >= DefaultWallMin && z <= DefaultWallMax;
        ToBoard(x, z, out int bx, out int bz);
        return IsOnPlatform(bx, bz);
    }

    /// <summary>墙内 1 倍。第七关外圈不加速；其它宽台超出 10×10 则整件加速。</summary>
    const float OutsideFallMul = 10f;

    /// <summary>下落件是否有任意一格超出镜头那块 10×10。</summary>
    public static bool AnyOutsideInnerTen(IList<GameObject> clones)
    {
        if (clones == null || clones.Count == 0)
            return false;
        if (Active)
            return MaxOutsideRing(clones) > 0;
        for (int i = 0; i < clones.Count; i++)
        {
            GameObject c = clones[i];
            if (c == null)
                continue;
            Vector3 p = c.transform.position;
            int x = Mathf.RoundToInt(p.x);
            int z = Mathf.RoundToInt(p.z);
            if (x < DefaultWallMin || x > DefaultWallMax || z < DefaultWallMin || z > DefaultWallMax)
                return true;
        }
        return false;
    }

    public static int MaxOutsideRing(IList<GameObject> clones)
    {
        if (!Active || clones == null)
            return 0;
        int max = 0;
        for (int i = 0; i < clones.Count; i++)
        {
            GameObject c = clones[i];
            if (c == null)
                continue;
            Vector3 p = c.transform.position;
            ToBoard(Mathf.RoundToInt(p.x), Mathf.RoundToInt(p.z), out int bx, out int bz);
            int ring = OutsideRing(bx, bz);
            if (ring > max)
                max = ring;
        }
        return max;
    }

    public static float FallSpeedMul(IList<GameObject> clones)
    {
        if (MatchesLevel7Platform)
            return 1f;
        return MaxOutsideRing(clones) > 0 ? OutsideFallMul : 1f;
    }

    static int OutsideRing(int x, int z)
    {
        int dx = 0;
        int dz = 0;
        if (x < DefaultWallMin) dx = DefaultWallMin - x;
        else if (x > DefaultWallMax) dx = x - DefaultWallMax;
        if (z < DefaultWallMin) dz = DefaultWallMin - z;
        else if (z > DefaultWallMax) dz = z - DefaultWallMax;
        return dx > dz ? dx : dz;
    }

    public static void Begin()
    {
        if (EndlessMode.Active)
        {
            Clear();
            return;
        }
        if (!ChapterUtil.UsesWidePlatform)
        {
            if (ChapterUtil.IsRoguelikeEncounter && LevelAtmosphereGate.UsesLevel5PhotoAtmosphere)
                BeginPhotoCampaignWarehouse();
            else if (ChapterUtil.UsesSidePilePlay)
                BeginTenBoardSidePile();
            else if (ChapterUtil.UsesLevel4Warehouse || ChapterUtil.IsChapter1Level7)
                Level9RightPile.Begin();
            else
                Clear();
            return;
        }

        GameUtils.ApplyPlayColorForCurrentLevel();

        BindScene();
        if (g1 == null)
            return;

        ScrapLeftovers();
        BindScene();
        ox = 0;
        oz = 0;
        active = true;
        openingSpawned = false;
        if (UsesChapter2PlatformSlab)
            taiColorIndex = 0;

        ApplyWallVisibility();
        ScalePlatform();
        if (!UsesChapter2PlatformSlab)
            BuildRingFills();
        if (MatchesLevel7Platform)
            ApplyLevel7PlatformLook();
        else
        {
            MakeTaiClear(!UsesChapter2PlatformSlab);
            HideDefaultGridLines(true);
        }
        ApplyWallVisual();
        if (ChapterUtil.UsesSidePilePlay)
        {
            Level9RightPile.Begin();
            Level9LinePressure.Begin();
        }
        else
        {
            Level9RightPile.Clear();
            Level9LinePressure.Clear();
        }
    }

    /// <summary>跟第七关一样：藏掉原台面，用原来的居中格子铺满当前平台。第二章扩大后保留整块不透明底座。</summary>
    static void ApplyLevel7PlatformLook()
    {
        MakeTaiClear(true);
        if (UsesChapter2PlatformSlab)
        {
            EnsureChapter2GroundSheet();
            EnsureChapter2Base();
            PublishChapter2FloorTop();
            GoldLaneRound.SyncFloorHeight();
        }
        else
        {
            if (groundSheet != null)
            {
                DestroyGo(groundSheet.gameObject);
                groundSheet = null;
            }
            DestroyChapter2Base();
        }
        HideDefaultGridLines(false);
        ApplyLevel7SourceGrid();
        GameUtils.ApplyLevelDownSpeed(0f, PlayerController.Instance);
    }

    /// <summary>第七关，以及升过 10×10 的第二章：沿用场景里原来的格子铺满平台，中心不变。</summary>
    static void ApplyLevel7SourceGrid()
    {
        if (grid == null)
            return;
        int size = Mathf.Max(1, PlatformMax - PlatformMin + 1);
        if (grid.gridSize != size)
            grid.Rebuild(size);
        grid.yOffset = gridBaseYOffset;
        grid.SetOffset(gridBaseOffset);
    }

    /// <summary>第三章静图肉鸽：跟第二章一样藏井壁/围墙，只留静图 house 气氛和右侧仓库。</summary>
    static void BeginPhotoCampaignWarehouse()
    {
        GameUtils.ApplyPlayColorForCurrentLevel();
        BindScene();
        if (g1 == null)
            return;

        ScrapLeftovers();
        BindScene();
        ox = 0;
        oz = 0;
        active = false;
        openingSpawned = false;
        DestroyRingFills();
        if (tai != null && taiCaptured)
        {
            tai.localScale = taiBaseScale;
            tai.localPosition = taiBasePos;
        }
        HideDefaultGridLines(false);
        MakeTaiClear(false);
        if (qiang != null)
            qiang.gameObject.SetActive(false);
        HideLooseWallPlanes(true);
        HideQiangFloors(false);
        HideWellMeshes(true);
        Level9RightPile.Begin();
        Level9LinePressure.Begin();
    }

    /// <summary>第二章未升级平台：10×10 半格厚台面，开右侧回收堆。</summary>
    static void BeginTenBoardSidePile()
    {
        GameUtils.ApplyPlayColorForCurrentLevel();
        BindScene();
        if (g1 == null)
            return;

        ScrapLeftovers();
        BindScene();
        ox = 0;
        oz = 0;
        active = false;
        openingSpawned = false;
        DestroyRingFills();
        taiColorIndex = 0;
        if (tai != null && taiCaptured)
        {
            tai.localScale = taiBaseScale;
            tai.localPosition = taiBasePos;
        }
        ApplyTenBoardVisual();
        HideDefaultGridLines(false);
        EnsureChapter2Base();
        MakeTaiClear(true);
        ApplyWallVisibility();
        EnsureChapter2GroundSheet();
        Level9RightPile.Begin();
        Level9LinePressure.Begin();
        GameUtils.ApplyLevelDownSpeed(0f, PlayerController.Instance);
    }

    static void ApplyTenBoardVisual()
    {
        int size = ChapterUtil.IsRoguelikeEncounter ? Chapter2RunUpgrades.PlatformSize : 10;
        int bMin = ChapterUtil.IsRoguelikeEncounter ? Chapter2RunUpgrades.BoardMin : BasePlayMin;
        int bMax = bMin + size - 1;
        float shift = TaiCenterShift(bMin, bMax);
        ApplyTaiBoard(size / 10f, shift);
        if (grid != null && gridCaptured)
        {
            if (grid.gridSize != size)
                grid.Rebuild(size);
            grid.yOffset = gridBaseYOffset;
            Vector3 off = gridBaseOffset;
            if (!grid.centerGrid)
                off += new Vector3(CellLo(bMin) - CellLo(BasePlayMin), 0f, CellLo(bMin) - CellLo(BasePlayMin));
            grid.SetOffset(off);
        }
        PaintChapter2Tai(false);
        if (UsesChapter2PlatformSlab)
            EnsureChapter2Base();
    }

    public static void Clear()
    {
        BindScene();
        ScrapLeftovers();
        ForgetWallFxHide();
        active = false;
        DestroyRingFills();
        ox = 0;
        oz = 0;
        ApplyWallVisual();
        HideLooseWallPlanes(false);
        HideQiangFloors(false);
        HideWellMeshes(false);
        HideDefaultGridLines(false);
        MakeTaiClear(false);
        RestoreChapter2TaiColor();
        DestroyGroundSheet();
        DestroyChapter2Base();
        if (tai != null && taiCaptured)
        {
            tai.localScale = taiBaseScale;
            tai.localPosition = taiBasePos;
        }
        if (qiang != null && qiangRestCaptured)
        {
            qiang.localScale = qiangBaseScale;
            qiang.localPosition = qiangRestPos;
        }
        if (cubeHeight != null && cubeHeightCaptured)
        {
            cubeHeight.localScale = cubeHeightBaseScale;
            cubeHeight.localPosition = cubeHeightBasePos;
        }
        if (cubeHeightWrap != null && cubeHeightWrapCaptured)
        {
            cubeHeightWrap.localScale = cubeHeightWrapBaseScale;
            cubeHeightWrap.localPosition = cubeHeightWrapBasePos;
        }
        RestoreOuterWalls();
        if (grid != null && gridCaptured)
        {
            if (grid.gridSize != gridBaseSize)
                grid.Rebuild(gridBaseSize);
            grid.yOffset = gridBaseYOffset;
            grid.SetOffset(gridBaseOffset);
        }
        active = false;
        openingSpawned = false;
        qiang = null;
        cubeHeight = null;
        cubeHeightWrap = null;
        l8Grid = null;
        Level9RightPile.Clear();
        Level9LinePressure.Clear();
    }

    /// <summary>开局多铺矮堆，最高 3 层；避开补给/金币落位。</summary>
    public static void SpawnOpeningBlocks()
    {
        if (EndlessMode.Active || !ChapterUtil.UsesLevel8BoardExtras)
            return;
        if (!Active)
            Begin();
        if (!Active || openingSpawned)
            return;
        PlayerController pc = PlayerController.Instance;
        if (pc == null)
            return;
        openingSpawned = true;
        var placed = new HashSet<(int x, int z)>();
        for (int i = 0; i < OpeningStacks.GetLength(0); i++)
        {
            int x = OpeningStacks[i, 0];
            int z = OpeningStacks[i, 1];
            int h = OpeningStacks[i, 2];
            if (ChapterUtil.IsChapter1Level9 && !IsOnPlatform(x, z))
                continue;
            if (GameUtils.IsOpeningOmniStampCell(x, z))
                h = 1;
            if (HouseSupplyPad.OccupiesCell(x, z) || GoldLaneRound.OccupiesCell(x, z))
                continue;
            for (int y = 0; y < h; y++)
                pc.PlaceSettledBlock(new Vector3(x, y, z), BlockColorType.Blue);
            placed.Add((x, z));
        }
        Vector2Int[] omni = GameUtils.OpeningOmniStampCells();
        if (omni != null)
        {
            for (int i = 0; i < omni.Length; i++)
            {
                int x = omni[i].x;
                int z = omni[i].y;
                if (ChapterUtil.IsChapter1Level9 && !IsOnPlatform(x, z))
                    continue;
                if (placed.Contains((x, z)))
                    continue;
                if (HouseSupplyPad.OccupiesCell(x, z) || GoldLaneRound.OccupiesCell(x, z))
                    continue;
                pc.PlaceSettledBlock(new Vector3(x, 0, z), BlockColorType.Blue);
            }
        }
        Vector2Int[] blasts = GameUtils.OpeningRangeBlastStampCells();
        if (blasts != null)
        {
            for (int i = 0; i < blasts.Length; i++)
            {
                int x = blasts[i].x;
                int z = blasts[i].y;
                if (placed.Contains((x, z)))
                    continue;
                if (HouseSupplyPad.OccupiesCell(x, z))
                    continue;
                pc.PlaceSettledBlock(new Vector3(x, 0, z), BlockColorType.Blue);
                placed.Add((x, z));
            }
        }
    }

    public static bool AllowsMove(IList<GameObject> clones, Vector3 delta)
    {
        if (!Active || clones == null)
            return true;
        return TryComputeShift(clones, delta, out _, out _);
    }

    public static void ContainFalling(IList<GameObject> clones)
    {
        if (!Active || clones == null)
            return;
        if (HasPushWall && TryComputeShift(clones, Vector3.zero, out int sx, out int sz))
            ApplyShift(sx, sz);
        KickFallingOntoPlatform(clones);
    }

    public static bool AllowsFallingCells(IList<Vector3> cells)
    {
        if (!Active || cells == null)
            return true;
        return TryComputeShiftCells(cells, out _, out _);
    }

    /// <summary>整组只做整格平移，把探出平台的部分推回来。</summary>
    static void KickFallingOntoPlatform(IList<GameObject> clones)
    {
        int minX = int.MaxValue, maxX = int.MinValue;
        int minZ = int.MaxValue, maxZ = int.MinValue;
        bool any = false;
        for (int i = 0; i < clones.Count; i++)
        {
            GameObject clone = clones[i];
            if (clone == null)
                continue;
            Vector3 p = clone.transform.position;
            int x = Mathf.RoundToInt(p.x);
            int z = Mathf.RoundToInt(p.z);
            if (x < minX) minX = x;
            if (x > maxX) maxX = x;
            if (z < minZ) minZ = z;
            if (z > maxZ) maxZ = z;
            any = true;
        }
        if (!any)
            return;

        GetMoveBounds(out int boundMinX, out int boundMaxX, out int boundMinZ, out int boundMaxZ);
        int kx = 0, kz = 0;
        if (minX < boundMinX) kx = boundMinX - minX;
        else if (maxX > boundMaxX) kx = boundMaxX - maxX;
        if (minZ < boundMinZ) kz = boundMinZ - minZ;
        else if (maxZ > boundMaxZ) kz = boundMaxZ - maxZ;
        if (kx == 0 && kz == 0)
            return;

        Vector3 d = new Vector3(kx, 0f, kz);
        for (int i = 0; i < clones.Count; i++)
        {
            GameObject clone = clones[i];
            if (clone == null)
                continue;
            clone.transform.position += d;
        }
    }

    public static Vector3 GetWindowKick(Vector3 pivot, List<Vector3> offsets)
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

        int boundMin = HasPushWall ? DefaultWallMin : PlatformMin - ox;
        int boundMax = HasPushWall ? DefaultWallMax : PlatformMax - ox;
        int kx = 0, ky = 0, kz = 0;
        if (minX < boundMin) kx = boundMin - minX;
        else if (maxX > boundMax) kx = boundMax - maxX;
        if (minZ < boundMin) kz = boundMin - minZ;
        else if (maxZ > boundMax) kz = boundMax - maxZ;
        if (minY < 0) ky = -minY;
        return new Vector3(kx, ky, kz);
    }

    public static void OnBlockVisualReady(GameObject block)
    {
    }

    public static void RecolorAll()
    {
    }

    static bool TryComputeShift(IList<GameObject> clones, Vector3 delta, out int shiftX, out int shiftZ)
    {
        var cells = new List<Vector3>(clones != null ? clones.Count : 0);
        if (clones != null)
        {
            for (int i = 0; i < clones.Count; i++)
            {
                GameObject clone = clones[i];
                if (clone == null)
                    continue;
                cells.Add(clone.transform.position + delta);
            }
        }
        return TryComputeShiftCells(cells, out shiftX, out shiftZ);
    }

    static bool TryComputeShiftCells(IList<Vector3> cells, out int shiftX, out int shiftZ)
    {
        shiftX = 0;
        shiftZ = 0;
        int minX = int.MaxValue, maxX = int.MinValue;
        int minZ = int.MaxValue, maxZ = int.MinValue;
        bool any = false;
        if (cells != null)
        {
            for (int i = 0; i < cells.Count; i++)
            {
                Vector3 p = cells[i];
                int x = Mathf.RoundToInt(p.x);
                int z = Mathf.RoundToInt(p.z);
                ToBoard(x, z, out int bx, out int bz);
                if (!IsOnPlatform(bx, bz))
                    return false;
                if (x < minX) minX = x;
                if (x > maxX) maxX = x;
                if (z < minZ) minZ = z;
                if (z > maxZ) maxZ = z;
                any = true;
            }
        }
        if (!any)
            return true;

        if (!HasPushWall)
            return true;

        int sxLo = maxX - DefaultWallMax;
        int sxHi = minX - DefaultWallMin;
        int szLo = maxZ - DefaultWallMax;
        int szHi = minZ - DefaultWallMin;
        int nxLo = Mathf.Max(ox + sxLo, WallOffsetMin);
        int nxHi = Mathf.Min(ox + sxHi, WallOffsetMax);
        int nzLo = Mathf.Max(oz + szLo, WallOffsetMin);
        int nzHi = Mathf.Min(oz + szHi, WallOffsetMax);
        if (nxLo > nxHi || nzLo > nzHi)
            return false;

        int nx = Mathf.Clamp(ox, nxLo, nxHi);
        int nz = Mathf.Clamp(oz, nzLo, nzHi);
        shiftX = nx - ox;
        shiftZ = nz - oz;
        return true;
    }

    static void ApplyShift(int sx, int sz)
    {
        if (sx == 0 && sz == 0)
            return;
        ox += sx;
        oz += sz;
        ShiftWorldContent(-sx, -sz);
        ApplyWallVisual();
    }

    static void ShiftWorldContent(int dx, int dz)
    {
        if (dx == 0 && dz == 0)
            return;
        Vector3 d = new Vector3(dx, 0f, dz);
        PlayerController pc = PlayerController.Instance;
        if (pc != null && pc.blocks != null)
        {
            for (int i = 0; i < pc.blocks.Count; i++)
            {
                GameObject block = pc.blocks[i];
                if (block == null)
                    continue;
                block.transform.position += d;
            }
        }
        GoldLaneRound.ShiftWorld(d);
        HouseSupplyPad.ShiftWorld(d);
    }

    static void BindScene()
    {
        g1 = null;
        tai = null;
        qiang = null;
        cubeHeight = null;
        cubeHeightWrap = null;
        grid = null;
        GameObject ground = GameObject.FindWithTag("ground");
        if (ground == null)
            return;
        Transform parent = ground.transform;
        for (int i = 0; i < parent.childCount; i++)
        {
            Transform child = parent.GetChild(i);
            if (child != null && child.name == "g1")
            {
                g1 = child;
                break;
            }
        }
        if (g1 == null)
            return;
        for (int i = 0; i < g1.childCount; i++)
        {
            Transform child = g1.GetChild(i);
            if (child == null)
                continue;
            if (child.name == "tai")
                tai = child;
            else if (child.name == WallRootName)
                qiang = child;
        }
        grid = g1.GetComponent<GridLineRenderer>();
        if (qiang == null)
            qiang = FindNamed(g1, WallRootName);
        if (qiang == null)
            qiang = FindNamed(g1, "kuang");
        cubeHeight = FindNamed(g1, "cubeHeight");
        if (cubeHeight == null && g1.parent != null)
            cubeHeight = FindNamed(g1.parent, "cubeHeight");
        if (!taiCaptured && tai != null)
        {
            taiBaseScale = tai.localScale;
            taiBasePos = tai.localPosition;
            taiCaptured = true;
        }
        if (!qiangRestCaptured && qiang != null)
        {
            qiangRestPos = qiang.localPosition;
            qiangBaseScale = qiang.localScale;
            qiangRestCaptured = true;
        }
        if (cubeHeight != null && cubeHeight.childCount > 0)
            cubeHeightWrap = cubeHeight.GetChild(0);
        if (!cubeHeightCaptured && cubeHeight != null)
        {
            cubeHeightBasePos = cubeHeight.localPosition;
            cubeHeightBaseScale = cubeHeight.localScale;
            cubeHeightCaptured = true;
        }
        if (!cubeHeightWrapCaptured && cubeHeightWrap != null)
        {
            cubeHeightWrapBasePos = cubeHeightWrap.localPosition;
            cubeHeightWrapBaseScale = cubeHeightWrap.localScale;
            cubeHeightWrapCaptured = true;
        }
        if (!gridCaptured && grid != null)
        {
            gridBaseSize = grid.gridSize;
            gridBaseOffset = grid.offset;
            gridBaseYOffset = grid.yOffset;
            gridCaptured = true;
        }
        BindOuterWalls();
    }

    static Transform MainPanelRoot()
    {
        Transform groundRoot = g1 != null ? g1.parent : null;
        if (groundRoot == null)
        {
            GameObject groundGo = GameObject.FindWithTag("ground");
            if (groundGo != null)
                groundRoot = groundGo.transform;
        }
        return groundRoot != null ? groundRoot.parent : null;
    }

    static void BindOuterWalls()
    {
        for (int i = 0; i < outerWalls.Length; i++)
            outerWalls[i] = null;
        Transform panel = MainPanelRoot();
        if (panel == null)
            return;
        for (int i = 0; i < panel.childCount; i++)
        {
            Transform child = panel.GetChild(i);
            if (child == null)
                continue;
            for (int w = 0; w < OuterWallNames.Length; w++)
            {
                if (child.name != OuterWallNames[w])
                    continue;
                outerWalls[w] = child;
                if (!outerWallCaptured[w])
                {
                    outerWallBasePos[w] = child.localPosition;
                    outerWallBaseScale[w] = child.localScale;
                    outerWallCaptured[w] = true;
                }
                break;
            }
        }
    }

    static void RestoreOuterWalls()
    {
        for (int i = 0; i < outerWalls.Length; i++)
        {
            if (outerWalls[i] == null || !outerWallCaptured[i])
                continue;
            outerWalls[i].localPosition = outerWallBasePos[i];
            outerWalls[i].localScale = outerWallBaseScale[i];
        }
    }

    static Transform FindNamed(Transform root, string name)
    {
        if (root == null || string.IsNullOrEmpty(name))
            return null;
        if (root.name == name)
            return root;
        for (int i = 0; i < root.childCount; i++)
        {
            Transform found = FindNamed(root.GetChild(i), name);
            if (found != null)
                return found;
        }
        return null;
    }

    static void HideLooseWallPlanes(bool hide)
    {
        if (g1 == null)
            return;
        for (int i = 0; i < g1.childCount; i++)
        {
            Transform child = g1.GetChild(i);
            if (child == null)
                continue;
            string n = child.name;
            if (n != "Plane" && n != "Plane (1)" && n != "Plane (2)" && n != "Plane (3)")
                continue;
            child.gameObject.SetActive(!hide);
        }
    }

    /// <summary>第九关藏井壁：qiang / cubeHeight，以及 mainPanel 上那几块 Plane。</summary>
    static void HideWellMeshes(bool hide)
    {
        if (!hide)
        {
            for (int i = 0; i < wellMeshHidden.Count; i++)
            {
                if (wellMeshHidden[i] != null)
                    wellMeshHidden[i].SetActive(wellMeshWasActive[i]);
            }
            wellMeshHidden.Clear();
            wellMeshWasActive.Clear();
            return;
        }

        HideWellMeshes(false);
        Transform groundRoot = g1 != null ? g1.parent : null;
        if (groundRoot == null)
        {
            GameObject groundGo = GameObject.FindWithTag("ground");
            if (groundGo != null)
                groundRoot = groundGo.transform;
        }
        Transform panel = groundRoot != null ? groundRoot.parent : null;
        Transform search = panel != null ? panel : (groundRoot != null ? groundRoot : g1);

        TakeWellMesh(qiang);
        TakeWellMesh(FindNamed(search, WallRootName));
        TakeWellMesh(FindNamed(search, "kuang"));
        TakeWellMesh(FindNamed(search, "cubeHeight"));

        if (panel == null)
            return;
        for (int i = 0; i < panel.childCount; i++)
        {
            Transform child = panel.GetChild(i);
            if (child == null)
                continue;
            string n = child.name;
            if (n == "Plane" || n == "Plane (1)" || n == "Plane (2)"
                || n == "Plane (3)" || n == "Plane (4)")
                TakeWellMesh(child);
        }
    }

    static void TakeWellMesh(Transform t)
    {
        if (t == null)
            return;
        GameObject go = t.gameObject;
        for (int i = 0; i < wellMeshHidden.Count; i++)
        {
            if (wellMeshHidden[i] == go)
                return;
        }
        wellMeshHidden.Add(go);
        wellMeshWasActive.Add(go.activeSelf);
        if (go.activeSelf)
            go.SetActive(false);
    }

    /// <summary>藏墙盒子的底板，墙内只留格子线，让平台圈色透出来。</summary>
    static void HideQiangFloors(bool hide)
    {
        if (!hide)
        {
            for (int i = 0; i < hiddenWallFloors.Count; i++)
            {
                if (hiddenWallFloors[i] != null)
                    hiddenWallFloors[i].enabled = true;
            }
            hiddenWallFloors.Clear();
            return;
        }

        hiddenWallFloors.Clear();
        if (qiang == null)
            return;
        Renderer[] rs = qiang.GetComponentsInChildren<Renderer>(true);
        for (int i = 0; i < rs.Length; i++)
        {
            Renderer r = rs[i];
            if (r == null || !IsWallFloorRenderer(r))
                continue;
            r.enabled = false;
            hiddenWallFloors.Add(r);
        }
    }

    static bool IsWallFloorRenderer(Renderer r)
    {
        if (tai != null && (r.transform == tai || r.transform.IsChildOf(tai)))
            return false;
        Bounds b = r.bounds;
        return b.size.y < 0.55f && b.size.x > 4f && b.size.z > 4f;
    }

    public static void RefreshPlatformScale()
    {
        BindScene();
        if (ChapterUtil.UsesWidePlatform && !active && ChapterUtil.IsRoguelikeEncounter)
            PromoteToWidePlatform();
        if (active)
            ScalePlatform();
        else
            ApplyTenBoardVisual();
        ApplyWallEnclosure();
        if (active)
        {
            if (!UsesChapter2PlatformSlab)
                BuildRingFills();
            if (MatchesLevel7Platform)
                ApplyLevel7PlatformLook();
            ApplyWallVisual();
        }
    }

    static void PromoteToWidePlatform()
    {
        ox = 0;
        oz = 0;
        active = true;
        ApplyWallVisibility();
        MakeTaiClear(!UsesChapter2PlatformSlab);
        HideDefaultGridLines(true);
    }

    /// <summary>tai 是中心锚点的 Cube。扩大后仍以台面中心为原点，不能用格子左下角差去平移。</summary>
    static float TaiCenterShift(int bMin, int bMax)
    {
        float center = (CellLo(bMin) + CellHi(bMax)) * 0.5f;
        float rest = (CellLo(BasePlayMin) + CellHi(BasePlayMax)) * 0.5f;
        return center - rest;
    }

    static void ApplyTaiBoard(float xzMul, float shift)
    {
        if (tai == null || !taiCaptured)
            return;
        float yScale = taiBaseScale.y;
        float y = taiBasePos.y;
        if (UsesChapter2PlatformSlab)
        {
            yScale = Chapter2PlatformThickness;
            y = taiBasePos.y + taiBaseScale.y * 0.5f - Chapter2PlatformThickness * 0.5f
                - Chapter2PlatformDrop;
        }
        tai.localScale = new Vector3(taiBaseScale.x * xzMul, yScale, taiBaseScale.z * xzMul);
        Vector3 p = taiBasePos + new Vector3(shift, 0f, shift);
        p.y = y;
        tai.localPosition = p;
        taiPlayPos = p;
        EnsureChapter2GroundSheet();
        PaintChapter2Tai(false);
    }

    static int ColorSlot =>
        Mathf.Clamp(taiColorIndex, 0, Chapter2GroundColors.Length - 1);

    static Color ActiveGroundColor => Chapter2GroundColors[ColorSlot];

    static Color ActiveBaseColor => Chapter2BaseGlowColors[ColorSlot];

    static Color ActiveBaseEmission
    {
        get
        {
            Color c = ActiveBaseColor;
            return new Color(c.r * 1.85f, c.g * 1.85f, c.b * 1.85f, 1f);
        }
    }

    static void PaintChapter2Tai(bool tween)
    {
        if (!UsesChapter2PlatformSlab || tai == null)
            return;
        if (taiPainted.Count == 0)
        {
            Renderer[] rs = tai.GetComponentsInChildren<Renderer>(true);
            for (int i = 0; i < rs.Length; i++)
            {
                Renderer r = rs[i];
                if (r == null || r is LineRenderer || r is ParticleSystemRenderer)
                    continue;
                if (r.transform.name == GroundSheetName)
                    continue;
                taiPainted.Add(r);
                taiSharedMats.Add(r.sharedMaterial);
            }
        }
        Color ground = ActiveGroundColor;
        Color baseCol = ActiveBaseColor;
        Color emis = ActiveBaseEmission;
        if (taiColorTween != null && taiColorTween.IsActive())
            taiColorTween.Kill();
        Sequence seq = tween ? DOTween.Sequence() : null;
        for (int i = 0; i < taiPainted.Count; i++)
        {
            Renderer r = taiPainted[i];
            if (r == null)
                continue;
            Material mat = r.material;
            if (mat.HasProperty("_Surface"))
                mat.SetFloat("_Surface", 0f);
            if (mat.HasProperty("_SrcBlend"))
                mat.SetFloat("_SrcBlend", (float)BlendMode.One);
            if (mat.HasProperty("_DstBlend"))
                mat.SetFloat("_DstBlend", (float)BlendMode.Zero);
            if (mat.HasProperty("_ZWrite"))
                mat.SetFloat("_ZWrite", 1f);
            mat.DisableKeyword("_SURFACE_TYPE_TRANSPARENT");
            mat.renderQueue = (int)RenderQueue.Geometry;
            mat.SetOverrideTag("RenderType", "Opaque");
            if (mat.HasProperty("_EmissionColor"))
            {
                mat.EnableKeyword("_EMISSION");
                mat.globalIlluminationFlags = MaterialGlobalIlluminationFlags.RealtimeEmissive;
            }
            if (tween && seq != null)
            {
                if (mat.HasProperty("_BaseColor"))
                    seq.Join(mat.DOColor(baseCol, "_BaseColor", 0.22f).SetEase(Ease.OutSine));
                if (mat.HasProperty("_Color"))
                    seq.Join(mat.DOColor(baseCol, "_Color", 0.22f).SetEase(Ease.OutSine));
                if (mat.HasProperty("_EmissionColor"))
                    seq.Join(mat.DOColor(emis, "_EmissionColor", 0.22f).SetEase(Ease.OutSine));
            }
            else
            {
                if (mat.HasProperty("_BaseColor"))
                    mat.SetColor("_BaseColor", baseCol);
                if (mat.HasProperty("_Color"))
                    mat.SetColor("_Color", baseCol);
                if (mat.HasProperty("_EmissionColor"))
                    mat.SetColor("_EmissionColor", emis);
            }
        }
        if (groundSheetMat != null)
        {
            if (groundSheetMat.HasProperty("_EmissionColor"))
            {
                groundSheetMat.SetColor("_EmissionColor", Color.black);
                groundSheetMat.DisableKeyword("_EMISSION");
            }
            if (tween && seq != null)
            {
                if (groundSheetMat.HasProperty("_BaseColor"))
                    seq.Join(groundSheetMat.DOColor(ground, "_BaseColor", 0.22f).SetEase(Ease.OutSine));
                if (groundSheetMat.HasProperty("_Color"))
                    seq.Join(groundSheetMat.DOColor(ground, "_Color", 0.22f).SetEase(Ease.OutSine));
            }
            else
            {
                if (groundSheetMat.HasProperty("_BaseColor"))
                    groundSheetMat.SetColor("_BaseColor", ground);
                if (groundSheetMat.HasProperty("_Color"))
                    groundSheetMat.SetColor("_Color", ground);
            }
        }
        TintChapter2Base(ActiveBaseColor);
        if (seq != null)
        {
            seq.SetUpdate(true);
            taiColorTween = seq;
        }
    }

    static void RestoreChapter2TaiColor()
    {
        if (taiColorTween != null && taiColorTween.IsActive())
            taiColorTween.Kill();
        taiColorTween = null;
        taiColorIndex = 0;
        for (int i = 0; i < taiPainted.Count; i++)
        {
            if (taiPainted[i] != null)
                taiPainted[i].sharedMaterial = taiSharedMats[i];
        }
        taiPainted.Clear();
        taiSharedMats.Clear();
    }

    static void EnsureChapter2GroundSheet()
    {
        if (!UsesChapter2PlatformSlab || tai == null)
        {
            DestroyGroundSheet();
            return;
        }

        if (groundSheet == null)
        {
            Transform existing = tai.Find(GroundSheetName);
            if (existing == null && g1 != null)
                existing = g1.Find(GroundSheetName);
            if (existing != null)
                groundSheet = existing;
            else
            {
                var go = new GameObject(GroundSheetName);
                groundSheet = go.transform;
                go.AddComponent<MeshFilter>();
                go.AddComponent<MeshRenderer>();
            }
        }

        groundSheet.SetParent(tai, false);
        groundSheet.gameObject.layer = tai.gameObject.layer;
        float yLocal = 0.08f / Mathf.Max(0.05f, tai.localScale.y);
        float coverCells = ChapterUtil.UsesExpandedPlatform
            ? Mathf.Max(1, PlatformMax - PlatformMin + 1)
            : DefaultWallMax - DefaultWallMin + 1f;
        float xz = coverCells / Mathf.Max(0.01f, tai.localScale.x);
        groundSheet.localRotation = Quaternion.identity;
        groundSheet.localScale = new Vector3(xz, yLocal, xz);
        groundSheet.localPosition = new Vector3(0f, 0.5f + yLocal * 0.5f, 0f);

        var mf = groundSheet.GetComponent<MeshFilter>();
        var taiMf = tai.GetComponent<MeshFilter>();
        if (mf != null && taiMf != null && taiMf.sharedMesh != null)
            mf.sharedMesh = taiMf.sharedMesh;

        var mr = groundSheet.GetComponent<MeshRenderer>();
        if (mr != null)
        {
            mr.shadowCastingMode = ShadowCastingMode.Off;
            mr.receiveShadows = false;
            mr.lightProbeUsage = LightProbeUsage.Off;
            mr.reflectionProbeUsage = ReflectionProbeUsage.Off;
            mr.allowOcclusionWhenDynamic = false;
            if (groundSheetMat == null)
                groundSheetMat = MakeGroundSheetMat(ActiveGroundColor);
            if (groundSheetMat != null)
                mr.sharedMaterial = groundSheetMat;
        }

        if (grid != null && gridCaptured && !active)
        {
            int want = Mathf.Max(1, gridBaseSize);
            if (grid.gridSize != want)
                grid.Rebuild(want);
            grid.SetOffset(gridBaseOffset);
            grid.yOffset = gridBaseYOffset;
        }
    }

    static Material MakeGroundSheetMat(Color col)
    {
        Material mat = null;
        Renderer taiR = tai != null ? tai.GetComponent<Renderer>() : null;
        if (taiR != null && taiR.sharedMaterial != null)
            mat = new Material(taiR.sharedMaterial);
        if (mat == null)
            mat = PlayerShaderUtil.NewUnlitColorMat(col, GroundSheetName);
        if (mat == null)
            return null;
        mat.name = GroundSheetName;
        if (mat.HasProperty("_MainTex"))
            mat.SetTexture("_MainTex", Texture2D.whiteTexture);
        if (mat.HasProperty("_BaseMap"))
            mat.SetTexture("_BaseMap", Texture2D.whiteTexture);
        if (mat.HasProperty("_BaseColor"))
            mat.SetColor("_BaseColor", col);
        if (mat.HasProperty("_Color"))
            mat.SetColor("_Color", col);
        if (mat.HasProperty("_EmissionColor"))
        {
            mat.SetColor("_EmissionColor", Color.black);
            mat.DisableKeyword("_EMISSION");
        }
        if (mat.HasProperty("_Surface"))
            mat.SetFloat("_Surface", 0f);
        if (mat.HasProperty("_ZWrite"))
            mat.SetFloat("_ZWrite", 1f);
        mat.DisableKeyword("_SURFACE_TYPE_TRANSPARENT");
        mat.SetOverrideTag("RenderType", "Opaque");
        mat.renderQueue = 2450;
        return mat;
    }

    static void DestroyGo(GameObject go)
    {
        if (go == null)
            return;
        if (Application.isPlaying)
            Object.Destroy(go);
        else
            Object.DestroyImmediate(go);
    }

    static void DestroyGroundSheet()
    {
        if (groundSheet != null)
        {
            DestroyGo(groundSheet.gameObject);
            groundSheet = null;
        }
        if (tai != null)
        {
            Transform leftover = tai.Find(GroundSheetName);
            if (leftover != null)
                DestroyGo(leftover.gameObject);
        }
        if (g1 != null)
        {
            Transform leftover = g1.Find(GroundSheetName);
            if (leftover != null)
                DestroyGo(leftover.gameObject);
        }
    }

    /// <summary>第二章整块平台下的实心底座，从台面往下半个方块，避免地面透出背景。</summary>
    static void EnsureChapter2Base()
    {
        if (!UsesChapter2PlatformSlab || g1 == null)
        {
            DestroyChapter2Base();
            return;
        }

        int bMin = ChapterUtil.UsesExpandedPlatform ? PlatformMin : Chapter2RunUpgrades.BoardMin;
        int size = ChapterUtil.UsesExpandedPlatform
            ? PlatformMax - PlatformMin + 1
            : Chapter2RunUpgrades.PlatformSize;
        int bMax = bMin + Mathf.Max(1, size) - 1;
        float top = SamplePlatformTopY();
        float yTop = g1.InverseTransformPoint(new Vector3(0f, top, 0f)).y;
        float yBot = g1.InverseTransformPoint(new Vector3(0f, top - Chapter2PlatformThickness, 0f)).y;
        float x0 = CellLo(bMin);
        float x1 = CellHi(bMax);
        float z0 = CellLo(bMin);
        float z1 = CellHi(bMax);

        if (chapter2Base == null)
        {
            var go = new GameObject(Chapter2BaseName);
            chapter2Base = go.transform;
            go.AddComponent<MeshFilter>();
            go.AddComponent<MeshRenderer>();
        }

        chapter2Base.SetParent(g1, false);
        chapter2Base.gameObject.layer = g1.gameObject.layer;
        chapter2Base.localRotation = Quaternion.identity;
        chapter2Base.localScale = Vector3.one;
        chapter2Base.localPosition = new Vector3(-ox, 0f, -oz);

        if (chapter2BaseMesh == null)
            chapter2BaseMesh = new Mesh { name = Chapter2BaseName };
        FillBoxMesh(chapter2BaseMesh, x0, x1, yBot, yTop, z0, z1);
        var mf = chapter2Base.GetComponent<MeshFilter>();
        if (mf != null)
            mf.sharedMesh = chapter2BaseMesh;

        if (chapter2BaseMat == null)
            chapter2BaseMat = PlayerShaderUtil.NewUnlitColorMat(ActiveBaseColor, Chapter2BaseName);
        TintChapter2Base(ActiveBaseColor);
        var mr = chapter2Base.GetComponent<MeshRenderer>();
        if (mr != null && chapter2BaseMat != null)
        {
            mr.sharedMaterial = chapter2BaseMat;
            mr.shadowCastingMode = ShadowCastingMode.Off;
            mr.receiveShadows = false;
            mr.lightProbeUsage = LightProbeUsage.Off;
            mr.reflectionProbeUsage = ReflectionProbeUsage.Off;
        }
    }

    /// <summary>金币贴图跟这块台面的顶，不沿用没铺环面时留下的 -2。</summary>
    static void PublishChapter2FloorTop()
    {
        float top = SamplePlatformTopY();
        if (top <= -1.9f && tai != null)
            top = tai.position.y + Mathf.Abs(tai.lossyScale.y) * 0.5f;
        if (top > -1.9f)
            floorTopY = top;
    }

    static float SamplePlatformTopY()
    {
        if (tai != null)
        {
            Renderer[] rs = tai.GetComponentsInChildren<Renderer>(true);
            float maxY = float.NegativeInfinity;
            for (int i = 0; i < rs.Length; i++)
            {
                if (rs[i] == null || rs[i] is LineRenderer || rs[i] is ParticleSystemRenderer)
                    continue;
                string n = rs[i].transform.name;
                if (n == GroundSheetName || n == Chapter2BaseName)
                    continue;
                float y = rs[i].bounds.max.y;
                if (y > maxY)
                    maxY = y;
            }
            if (maxY > float.NegativeInfinity / 2f)
                return maxY;
        }
        return floorTopY;
    }

    static void FillBoxMesh(Mesh mesh, float x0, float x1, float y0, float y1, float z0, float z1)
    {
        var v = new Vector3[24];
        var t = new int[36];
        int vi = 0;
        int ti = 0;
        AddFace(v, t, ref vi, ref ti, new Vector3(x0, y0, z0), new Vector3(x1, y0, z0), new Vector3(x1, y1, z0), new Vector3(x0, y1, z0));
        AddFace(v, t, ref vi, ref ti, new Vector3(x1, y0, z1), new Vector3(x0, y0, z1), new Vector3(x0, y1, z1), new Vector3(x1, y1, z1));
        AddFace(v, t, ref vi, ref ti, new Vector3(x0, y0, z1), new Vector3(x0, y0, z0), new Vector3(x0, y1, z0), new Vector3(x0, y1, z1));
        AddFace(v, t, ref vi, ref ti, new Vector3(x1, y0, z0), new Vector3(x1, y0, z1), new Vector3(x1, y1, z1), new Vector3(x1, y1, z0));
        AddFace(v, t, ref vi, ref ti, new Vector3(x0, y1, z0), new Vector3(x1, y1, z0), new Vector3(x1, y1, z1), new Vector3(x0, y1, z1));
        AddFace(v, t, ref vi, ref ti, new Vector3(x0, y0, z1), new Vector3(x1, y0, z1), new Vector3(x1, y0, z0), new Vector3(x0, y0, z0));
        mesh.Clear();
        mesh.vertices = v;
        mesh.triangles = t;
        mesh.RecalculateNormals();
        mesh.RecalculateBounds();
    }

    static void AddFace(Vector3[] v, int[] tris, ref int vi, ref int ti, Vector3 a, Vector3 b, Vector3 c, Vector3 d)
    {
        v[vi] = a;
        v[vi + 1] = b;
        v[vi + 2] = c;
        v[vi + 3] = d;
        tris[ti] = vi;
        tris[ti + 1] = vi + 1;
        tris[ti + 2] = vi + 2;
        tris[ti + 3] = vi;
        tris[ti + 4] = vi + 2;
        tris[ti + 5] = vi + 3;
        vi += 4;
        ti += 6;
    }

    static void TintChapter2Base(Color col)
    {
        if (chapter2BaseMat == null)
            return;
        col.a = 1f;
        if (chapter2BaseMat.HasProperty("_BaseColor"))
            chapter2BaseMat.SetColor("_BaseColor", col);
        if (chapter2BaseMat.HasProperty("_Color"))
            chapter2BaseMat.SetColor("_Color", col);
    }

    static void DestroyChapter2Base()
    {
        if (chapter2Base != null)
        {
            DestroyGo(chapter2Base.gameObject);
            chapter2Base = null;
        }
        if (chapter2BaseMesh != null)
        {
            DestroyGoMesh(chapter2BaseMesh);
            chapter2BaseMesh = null;
        }
        if (g1 != null)
        {
            Transform leftover = g1.Find(Chapter2BaseName);
            if (leftover != null)
                DestroyGo(leftover.gameObject);
        }
    }

    static void DestroyGoMesh(Mesh mesh)
    {
        if (mesh == null)
            return;
        if (Application.isPlaying)
            Object.Destroy(mesh);
        else
            Object.DestroyImmediate(mesh);
    }

    static void ScalePlatform()
    {
        if (tai == null)
            return;
        if (ChapterUtil.UsesExpandedPlatform && taiCaptured)
        {
            ApplyTaiBoard(PlatformScale / 10f, TaiCenterShift(PlatformMin, PlatformMax));
            return;
        }
        Vector3 s = tai.localScale;
        s.x = PlatformScale;
        s.z = PlatformScale;
        tai.localScale = s;
        Vector3 rest = taiCaptured ? taiBasePos : tai.localPosition;
        tai.localPosition = rest;
        taiPlayPos = rest;
    }

    static void DestroyRingFills()
    {
        ringFill = null;
        l8Grid = null;
        if (g1 == null)
            return;
        for (int i = g1.childCount - 1; i >= 0; i--)
        {
            Transform child = g1.GetChild(i);
            if (child == null)
                continue;
            if (child.name == RingFillName || child.name == GridRootName
                || child.name == "Level8InteriorFill" || child.name == Level8WindFx.RootName)
                Object.DestroyImmediate(child.gameObject);
        }
    }

    /// <summary>
    /// 10×10 外按切比雪夫圈铺亮色：第 1 圈青、第 2 圈黄、第 3 圈粉。不改格子线。
    /// </summary>
    static readonly Color[] RingColors =
    {
        new Color(0.38f, 1.00f, 0.92f, 1f),
        new Color(1.00f, 0.90f, 0.22f, 1f),
        new Color(1.00f, 0.40f, 0.68f, 1f),
        new Color(0.62f, 0.48f, 1.00f, 1f)
    };

    static readonly Color InteriorFloorColor = new Color(0.16f, 0.16f, 0.18f, 1f);
    static readonly Color OuterFloorWhite = new Color(0.96f, 0.96f, 0.97f, 1f);

    static Color RingFillColor(int ring)
    {
        if (ring <= 0)
            return InteriorFloorColor;
        if (ChapterUtil.UsesSidePilePlay)
            return OuterFloorWhite;
        return RingColors[Mathf.Clamp(ring, 1, RingColors.Length) - 1];
    }

    static void BuildRingFills()
    {
        DestroyRingFills();
        if (g1 == null)
            return;

        float worldY = -2f;
        floorTopY = -2f;
        if (tai != null)
        {
            Renderer[] rs = tai.GetComponentsInChildren<Renderer>(true);
            float maxY = float.NegativeInfinity;
            for (int i = 0; i < rs.Length; i++)
            {
                if (rs[i] == null || rs[i] is LineRenderer || rs[i] is ParticleSystemRenderer)
                    continue;
                if (rs[i].transform.name == GroundSheetName)
                    continue;
                float y = rs[i].bounds.max.y;
                if (y > maxY)
                    maxY = y;
            }
            if (maxY > float.NegativeInfinity / 2f)
            {
                floorTopY = maxY;
                worldY = maxY + RingFillLift;
            }
        }

        int cells = PlatformMax - PlatformMin + 1;
        var verts = new List<Vector3>(cells * cells * 4);
        const int MatCount = 5;
        var subTris = new List<int>[MatCount];
        for (int s = 0; s < MatCount; s++)
            subTris[s] = new List<int>();

        for (int z = PlatformMin; z <= PlatformMax; z++)
        {
            for (int x = PlatformMin; x <= PlatformMax; x++)
            {
                int si = Mathf.Clamp(CellRing(x, z), 0, MatCount - 1);
                if (UsesChapter2PlatformSlab && !MatchesLevel7Platform && si <= 0)
                    continue;
                int i = verts.Count;
                verts.Add(AtLocal(CellLo(x), CellLo(z), worldY));
                verts.Add(AtLocal(CellHi(x), CellLo(z), worldY));
                verts.Add(AtLocal(CellHi(x), CellHi(z), worldY));
                verts.Add(AtLocal(CellLo(x), CellHi(z), worldY));
                subTris[si].Add(i);
                subTris[si].Add(i + 1);
                subTris[si].Add(i + 2);
                subTris[si].Add(i);
                subTris[si].Add(i + 2);
                subTris[si].Add(i + 3);
            }
        }

        var mesh = new Mesh { name = RingFillName };
        mesh.SetVertices(verts);
        mesh.subMeshCount = MatCount;
        for (int s = 0; s < MatCount; s++)
            mesh.SetTriangles(subTris[s], s, true);
        mesh.RecalculateNormals();
        mesh.RecalculateBounds();

        var go = new GameObject(RingFillName);
        ringFill = go.transform;
        go.transform.SetParent(g1, false);
        go.transform.localPosition = Vector3.zero;
        go.transform.localRotation = Quaternion.identity;
        go.transform.localScale = Vector3.one;
        go.AddComponent<MeshFilter>().sharedMesh = mesh;
        var mr = go.AddComponent<MeshRenderer>();
        mr.sharedMaterials = MakeRingFillMats();
        mr.shadowCastingMode = ShadowCastingMode.Off;
        mr.receiveShadows = false;
        mr.lightProbeUsage = LightProbeUsage.Off;
        mr.reflectionProbeUsage = ReflectionProbeUsage.Off;
    }

    static int CellRing(int x, int z)
    {
        int dx = 0;
        int dz = 0;
        if (x < DefaultWallMin) dx = DefaultWallMin - x;
        else if (x > DefaultWallMax) dx = x - DefaultWallMax;
        if (z < DefaultWallMin) dz = DefaultWallMin - z;
        else if (z > DefaultWallMax) dz = z - DefaultWallMax;
        return dx > dz ? dx : dz;
    }

    static Material[] MakeRingFillMats()
    {
        var mats = new Material[5];
        for (int i = 0; i < mats.Length; i++)
            mats[i] = MakeRingFillMat(RingFillColor(i));
        return mats;
    }

    static Material MakeRingFillMat(Color col)
    {
        var mat = PlayerShaderUtil.NewUnlitColorMat(col, "Level8RingFillMat");
        if (mat == null)
            return null;
        if (mat.HasProperty("_Surface"))
            mat.SetFloat("_Surface", 0f);
        if (mat.HasProperty("_ZWrite"))
            mat.SetFloat("_ZWrite", 1f);
        mat.DisableKeyword("_SURFACE_TYPE_TRANSPARENT");
        return mat;
    }

    static void ScrapLeftovers()
    {
        var all = Object.FindObjectsOfType<Transform>(true);
        for (int i = 0; i < all.Length; i++)
        {
            Transform t = all[i];
            if (t == null)
                continue;
            string n = t.name;
            if (n != LeftoverFrameName && !n.StartsWith(LeftoverMadePrefix))
                continue;
            Object.DestroyImmediate(t.gameObject);
        }
    }

    static void ApplyWallVisibility()
    {
        HideLooseWallPlanes(true);
        if (!ShowsPushWall)
        {
            if (qiang != null)
                qiang.gameObject.SetActive(false);
            HideQiangFloors(false);
            HideWellMeshes(true);
            return;
        }

        HideWellMeshes(false);
        if (qiang != null)
            qiang.gameObject.SetActive(false);
        ApplyWallEnclosure();
    }

    static int EnclosureSize =>
        ChapterUtil.IsRoguelikeEncounter
            ? Chapter2RunUpgrades.PlatformSize
            : Mathf.RoundToInt(PlatformScale);

    static void ApplyWallEnclosure()
    {
        if (!ShowsPushWall)
            return;
        BindOuterWalls();
        float mul = EnclosureSize / 10f;
        for (int i = 0; i < outerWalls.Length; i++)
            FitOuterWall(i, mul);
        FitInnerHeightWallXZ(mul);
    }

    static void FitInnerHeightWallXZ(float mul)
    {
        if (cubeHeight == null || !cubeHeightCaptured)
            return;
        Vector3 p = cubeHeight.localPosition;
        p.x = cubeHeightBasePos.x;
        p.z = cubeHeightBasePos.z;
        if (active)
        {
            p.x -= ox;
            p.z -= oz;
        }
        cubeHeight.localPosition = p;
        Vector3 s = cubeHeight.localScale;
        cubeHeight.localScale = new Vector3(
            cubeHeightBaseScale.x * mul,
            s.y,
            cubeHeightBaseScale.z * mul);
    }

    static void FitOuterWall(int i, float mul)
    {
        Transform t = outerWalls[i];
        if (t == null || !outerWallCaptured[i])
            return;
        t.gameObject.SetActive(true);
        Vector3 p = outerWallBasePos[i];
        p.x *= mul;
        p.z *= mul;
        if (active)
        {
            p.x -= ox;
            p.z -= oz;
        }
        t.localPosition = p;

        Vector3 s = outerWallBaseScale[i];
        Vector3 rx = t.TransformDirection(Vector3.right);
        Vector3 rz = t.TransformDirection(Vector3.forward);
        if (Mathf.Abs(rx.y) >= Mathf.Abs(rz.y))
            s.z *= mul;
        else
            s.x *= mul;
        t.localScale = s;
    }

    static void ApplyWallVisual()
    {
        ApplyWallEnclosure();
        if (tai != null && taiCaptured)
        {
            Vector3 p = taiPlayPos;
            p.x -= ox;
            p.z -= oz;
            tai.localPosition = p;
        }
        if (ringFill != null)
            ringFill.localPosition = new Vector3(-ox, 0f, -oz);
        if (chapter2Base != null)
            chapter2Base.localPosition = new Vector3(-ox, 0f, -oz);
        if (UsesChapter2PlatformSlab && !MatchesLevel7Platform)
            EnsureChapter2GroundSheet();
        if (active && !MatchesLevel7Platform)
        {
            if (l8Grid == null)
                RefreshLevel8Grid();
            else
                l8Grid.localPosition = new Vector3(-ox, 0f, -oz);
        }
        else if (l8Grid != null)
        {
            DestroyGo(l8Grid.gameObject);
            l8Grid = null;
        }
    }

    static readonly List<LineRenderer> hiddenDefaultLines = new List<LineRenderer>();

    static void HideDefaultGridLines(bool hide)
    {
        if (!hide)
        {
            for (int i = 0; i < hiddenDefaultLines.Count; i++)
            {
                if (hiddenDefaultLines[i] != null)
                    hiddenDefaultLines[i].enabled = true;
            }
            hiddenDefaultLines.Clear();
            return;
        }

        hiddenDefaultLines.Clear();
        if (g1 == null)
            return;
        LineRenderer[] lrs = g1.GetComponentsInChildren<LineRenderer>(true);
        for (int i = 0; i < lrs.Length; i++)
        {
            LineRenderer lr = lrs[i];
            if (lr == null)
                continue;
            if (l8Grid != null && lr.transform.IsChildOf(l8Grid))
                continue;
            if (!lr.name.StartsWith("Line_"))
                continue;
            lr.enabled = false;
            hiddenDefaultLines.Add(lr);
        }
    }

    static void MakeTaiClear(bool clear)
    {
        if (!clear)
        {
            for (int i = 0; i < taiRenderers.Count; i++)
            {
                Renderer r = taiRenderers[i];
                if (r == null)
                    continue;
                r.enabled = true;
            }
            taiRenderers.Clear();
            return;
        }

        if (tai == null)
            return;
        if (taiRenderers.Count == 0)
        {
            Renderer[] rs = tai.GetComponentsInChildren<Renderer>(true);
            for (int i = 0; i < rs.Length; i++)
            {
                Renderer r = rs[i];
                if (r == null || r is LineRenderer || r is ParticleSystemRenderer)
                    continue;
                if (r.transform.name == GroundSheetName)
                    continue;
                taiRenderers.Add(r);
            }
        }
        for (int i = 0; i < taiRenderers.Count; i++)
        {
            if (taiRenderers[i] != null)
                taiRenderers[i].enabled = false;
        }
    }

    static Material gridLineMat;

    static Material GridLineMat()
    {
        if (gridLineMat != null)
            return gridLineMat;
        Shader sh = Shader.Find("Sprites/Default");
        if (sh == null)
            sh = Shader.Find("Universal Render Pipeline/Unlit");
        if (sh == null)
            return null;
        gridLineMat = new Material(sh) { name = "Level8GridLineMat" };
        return gridLineMat;
    }

    static void EmitSpan(float gx0, float gz0, float gx1, float gz1, Color col, float worldY, float width)
    {
        if (Mathf.Abs(gx1 - gx0) < 0.0001f && Mathf.Abs(gz1 - gz0) < 0.0001f)
            return;
        if (l8Grid == null || g1 == null)
            return;
        Material mat = GridLineMat();
        if (mat == null)
            return;

        var child = new GameObject("L8Line");
        child.transform.SetParent(l8Grid, false);
        child.transform.rotation = Quaternion.Euler(90f, 0f, 0f);
        var lr = child.AddComponent<LineRenderer>();
        lr.sharedMaterial = mat;
        lr.alignment = LineAlignment.TransformZ;
        lr.startColor = lr.endColor = col;
        lr.startWidth = lr.endWidth = width;
        lr.positionCount = 2;
        lr.useWorldSpace = true;
        lr.numCapVertices = 0;
        lr.numCornerVertices = 0;
        lr.shadowCastingMode = ShadowCastingMode.Off;
        lr.receiveShadows = false;
        lr.SetPosition(0, l8Grid.TransformPoint(AtLocal(gx0, gz0, worldY)));
        lr.SetPosition(1, l8Grid.TransformPoint(AtLocal(gx1, gz1, worldY)));
    }

    static void RefreshLevel8Grid()
    {
        if (g1 == null)
            return;

        if (l8Grid != null)
        {
            MeshFilter[] old = l8Grid.GetComponentsInChildren<MeshFilter>(true);
            for (int i = 0; i < old.Length; i++)
            {
                if (old[i] != null && old[i].sharedMesh != null)
                    Object.DestroyImmediate(old[i].sharedMesh);
            }
            Object.DestroyImmediate(l8Grid.gameObject);
        }
        l8Grid = null;

        float worldY = floorTopY + GridLift;

        var go = new GameObject(GridRootName);
        l8Grid = go.transform;
        l8Grid.SetParent(g1, false);
        l8Grid.localPosition = new Vector3(-ox, 0f, -oz);
        l8Grid.localRotation = Quaternion.identity;
        l8Grid.localScale = Vector3.one;

        float gmin = CellLo(PlatformMin);
        float gmax = CellHi(PlatformMax);
        float lo = CellLo(DefaultWallMin);
        float hi = CellHi(DefaultWallMax);
        float width = grid != null ? Mathf.Max(0.04f, grid.lineWidth * 0.45f) : GridLineWidth;
        int n = PlatformMax - PlatformMin + 1;

        for (int i = 0; i <= n; i++)
        {
            float gz = gmin + i;
            EmitHLine(gz, gmin, gmax, lo, hi, worldY, width);
        }
        for (int i = 0; i <= n; i++)
        {
            float gx = gmin + i;
            EmitVLine(gx, gmin, gmax, lo, hi, worldY, width);
        }
    }

    static readonly Color GridWhite = Color.white;
    static readonly Color GridBlack = Color.black;

    static void EmitHLine(float gz, float gmin, float gmax, float lo, float hi, float worldY, float width)
    {
        bool level7 = ChapterUtil.IsChapter1Level8;
        Color outer = level7 ? GridWhite : GridBlack;
        if (gz < lo || gz > hi)
        {
            EmitSpan(gmin, gz, gmax, gz, outer, worldY, width);
            return;
        }
        EmitSplitSpan(gmin, gmax, lo, hi, gz, true, worldY, width, outer, level7);
    }

    static void EmitVLine(float gx, float gmin, float gmax, float lo, float hi, float worldY, float width)
    {
        bool level7 = ChapterUtil.IsChapter1Level8;
        Color outer = level7 ? GridWhite : GridBlack;
        if (gx < lo || gx > hi)
        {
            EmitSpan(gx, gmin, gx, gmax, outer, worldY, width);
            return;
        }
        EmitSplitSpan(gmin, gmax, lo, hi, gx, false, worldY, width, outer, level7);
    }

    static void EmitSplitSpan(float gmin, float gmax, float whiteLo, float whiteHi, float fixedAxis, bool horizontal, float worldY, float width, Color outerCol, bool hideInner)
    {
        float a = Mathf.Max(gmin, whiteLo);
        float b = Mathf.Min(gmax, whiteHi);
        if (a >= b)
        {
            if (horizontal)
                EmitSpan(gmin, fixedAxis, gmax, fixedAxis, outerCol, worldY, width);
            else
                EmitSpan(fixedAxis, gmin, fixedAxis, gmax, outerCol, worldY, width);
            return;
        }
        if (gmin < a - 0.0001f)
        {
            if (horizontal)
                EmitSpan(gmin, fixedAxis, a, fixedAxis, outerCol, worldY, width);
            else
                EmitSpan(fixedAxis, gmin, fixedAxis, a, outerCol, worldY, width);
        }
        if (!hideInner)
        {
            if (horizontal)
                EmitSpan(a, fixedAxis, b, fixedAxis, GridWhite, worldY, width);
            else
                EmitSpan(fixedAxis, a, fixedAxis, b, GridWhite, worldY, width);
        }
        if (gmax > b + 0.0001f)
        {
            if (horizontal)
                EmitSpan(b, fixedAxis, gmax, fixedAxis, outerCol, worldY, width);
            else
                EmitSpan(fixedAxis, b, fixedAxis, gmax, outerCol, worldY, width);
        }
    }

    static float CellLo(int n) => n + CellVisual - 0.5f;

    static float CellHi(int n) => n + CellVisual + 0.5f;

    static Vector3 AtLocal(float lx, float lz, float worldY)
    {
        float ly = g1.InverseTransformPoint(new Vector3(0f, worldY, 0f)).y;
        return new Vector3(lx, ly, lz);
    }
}
