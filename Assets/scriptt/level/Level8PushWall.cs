// SPDX-License-Identifier: MIT
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;

/// <summary>
/// 第 8 / 9 关：16×16 底座（10×10 内场 + 外白 3 圈），墙不显示。
/// 第二章平台升级后同样走外圈：白圈、推平台、外圈加速；内场仍是 10×10。
/// 下落件与平台相对走位，平台自己平移，让下落件留在屏幕中间；整组不能离开平台。
/// </summary>
public static class Level8PushWall
{
    public const int WidePlatformMin = -7;
    public const int WidePlatformMax = 8;
    public const int BasePlayMin = -4;
    public const int BasePlayMax = 5;
    public static int PlatformMin =>
        ChapterUtil.UsesExpandedPlatform ? Chapter2RunUpgrades.BoardMin : WidePlatformMin;
    public static int PlatformMax =>
        ChapterUtil.UsesExpandedPlatform ? Chapter2RunUpgrades.BoardMax : WidePlatformMax;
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
    const float RingFillLift = 0.08f;
    const float GridLift = 0.11f;
    const float GridLineWidth = 0.06f;

    static bool active;
    static int ox;
    static int oz;
    static Transform g1;
    static Transform tai;
    static Transform qiang;
    static Transform ringFill;
    static Transform l8Grid;
    static readonly List<Renderer> taiRenderers = new List<Renderer>();
    static Vector3 taiBaseScale = Vector3.one;
    static Vector3 taiBasePos;
    static Vector3 taiPlayPos;
    static bool taiCaptured;
    static Vector3 qiangRestPos;
    static bool qiangRestCaptured;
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

    /// <summary>墙可隐藏，推平台从开局就开：下落件留在屏幕中间。</summary>
    public static bool HasPushWall => Active;

    /// <summary>第 8 / 9 关都不显示墙。</summary>
    public static bool ShowsPushWall => false;

    /// <summary>
    /// 消除 / 技能时藏你圈的那两组墙：cubeHeight 下的 Plane，以及 mainPanel 下 Plane / Plane(2–4)。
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

    /// <summary>墙内 1 倍；任一格超出 10×10 则整件 5 倍。</summary>
    const float OutsideFallMul = 10f;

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

        if (qiang != null)
            qiang.gameObject.SetActive(ShowsPushWall);
        HideLooseWallPlanes(true);
        if (ShowsPushWall)
        {
            HideQiangFloors(true);
            HideWellMeshes(false);
        }
        else
        {
            HideQiangFloors(false);
            HideWellMeshes(true);
        }
        ScalePlatform();
        BuildRingFills();
        MakeTaiClear(true);
        HideDefaultGridLines(true);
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

    /// <summary>第二章未升级平台：10×10，只藏墙、开右侧回收堆。</summary>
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
        if (tai != null && taiCaptured)
        {
            tai.localScale = taiBaseScale;
            tai.localPosition = taiBasePos;
        }
        ApplyTenBoardVisual();
        HideDefaultGridLines(false);
        MakeTaiClear(false);
        HideLooseWallPlanes(true);
        HideQiangFloors(false);
        HideWellMeshes(true);
        Level9RightPile.Begin();
        Level9LinePressure.Begin();
    }

    static void ApplyTenBoardVisual()
    {
        int size = ChapterUtil.IsRoguelikeEncounter ? Chapter2RunUpgrades.PlatformSize : 10;
        int bMin = ChapterUtil.IsRoguelikeEncounter ? Chapter2RunUpgrades.BoardMin : BasePlayMin;
        float shift = CellLo(bMin) - CellLo(BasePlayMin);
        if (tai != null && taiCaptured)
        {
            float s = size / 10f;
            tai.localScale = new Vector3(taiBaseScale.x * s, taiBaseScale.y, taiBaseScale.z * s);
            tai.localPosition = taiBasePos + new Vector3(shift, 0f, shift);
        }
        if (grid != null && gridCaptured)
        {
            if (grid.gridSize != size)
                grid.Rebuild(size);
            grid.yOffset = gridBaseYOffset;
            grid.SetOffset(gridBaseOffset + new Vector3(shift, 0f, shift));
        }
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
        if (tai != null && taiCaptured)
        {
            tai.localScale = taiBaseScale;
            tai.localPosition = taiBasePos;
        }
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
        if (!taiCaptured && tai != null)
        {
            taiBaseScale = tai.localScale;
            taiBasePos = tai.localPosition;
            taiCaptured = true;
        }
        if (!qiangRestCaptured && qiang != null)
        {
            qiangRestPos = qiang.localPosition;
            qiangRestCaptured = true;
        }
        if (!gridCaptured && grid != null)
        {
            gridBaseSize = grid.gridSize;
            gridBaseOffset = grid.offset;
            gridBaseYOffset = grid.yOffset;
            gridCaptured = true;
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

    static void ScalePlatform()
    {
        if (tai == null)
            return;
        Vector3 s = tai.localScale;
        if (ChapterUtil.UsesExpandedPlatform && taiCaptured)
        {
            float mul = PlatformScale / 10f;
            s.x = taiBaseScale.x * mul;
            s.z = taiBaseScale.z * mul;
            tai.localScale = s;
            float shift = CellLo(PlatformMin) - CellLo(BasePlayMin);
            Vector3 p = taiBasePos + new Vector3(shift, 0f, shift);
            tai.localPosition = p;
            taiPlayPos = p;
            return;
        }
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
                if (rs[i] == null || rs[i] is LineRenderer)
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
        Shader sh = Shader.Find("Universal Render Pipeline/Unlit");
        if (sh == null)
            sh = Shader.Find("Unlit/Color");
        if (sh == null)
            sh = Shader.Find("Sprites/Default");
        var mat = new Material(sh != null ? sh : Shader.Find("Sprites/Default"));
        mat.name = "Level8RingFillMat";
        if (mat.HasProperty("_Color"))
            mat.SetColor("_Color", col);
        if (mat.HasProperty("_BaseColor"))
            mat.SetColor("_BaseColor", col);
        if (mat.HasProperty("_Cull"))
            mat.SetFloat("_Cull", 0f);
        if (mat.HasProperty("_Surface"))
            mat.SetFloat("_Surface", 0f);
        if (mat.HasProperty("_ZWrite"))
            mat.SetFloat("_ZWrite", 1f);
        mat.DisableKeyword("_SURFACE_TYPE_TRANSPARENT");
        mat.renderQueue = 2000;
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

    static void ApplyWallVisual()
    {
        if (qiang != null)
            qiang.localPosition = qiangRestPos;
        if (tai != null && taiCaptured)
        {
            Vector3 p = taiPlayPos;
            p.x -= ox;
            p.z -= oz;
            tai.localPosition = p;
        }
        if (ringFill != null)
            ringFill.localPosition = new Vector3(-ox, 0f, -oz);
        if (active && l8Grid == null)
            RefreshLevel8Grid();
        else if (l8Grid != null)
            l8Grid.localPosition = new Vector3(-ox, 0f, -oz);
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
                taiRenderers.Add(r);
            }
        }
        for (int i = 0; i < taiRenderers.Count; i++)
        {
            if (taiRenderers[i] != null)
                taiRenderers[i].enabled = false;
        }
    }

    static Material l8LineMat;

    static Material GetGridLineMat()
    {
        if (l8LineMat != null)
            return l8LineMat;
        Shader sh = Shader.Find("Sprites/Default");
        if (sh == null)
            sh = Shader.Find("Unlit/Color");
        l8LineMat = new Material(sh != null ? sh : Shader.Find("Sprites/Default"));
        l8LineMat.name = "Level8GridLineMat";
        if (l8LineMat.HasProperty("_Color"))
            l8LineMat.SetColor("_Color", Color.white);
        return l8LineMat;
    }

    static void RefreshLevel8Grid()
    {
        if (g1 == null)
            return;

        if (l8Grid != null)
            Object.DestroyImmediate(l8Grid.gameObject);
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
        if (gz < lo || gz > hi)
        {
            EmitSpan(gmin, gz, gmax, gz, GridBlack, worldY, width);
            return;
        }
        EmitSplitSpan(gmin, gmax, lo, hi, gz, true, worldY, width);
    }

    static void EmitVLine(float gx, float gmin, float gmax, float lo, float hi, float worldY, float width)
    {
        if (gx < lo || gx > hi)
        {
            EmitSpan(gx, gmin, gx, gmax, GridBlack, worldY, width);
            return;
        }
        EmitSplitSpan(gmin, gmax, lo, hi, gx, false, worldY, width);
    }

    static void EmitSplitSpan(float gmin, float gmax, float whiteLo, float whiteHi, float fixedAxis, bool horizontal, float worldY, float width)
    {
        float a = Mathf.Max(gmin, whiteLo);
        float b = Mathf.Min(gmax, whiteHi);
        if (a >= b)
        {
            if (horizontal)
                EmitSpan(gmin, fixedAxis, gmax, fixedAxis, GridBlack, worldY, width);
            else
                EmitSpan(fixedAxis, gmin, fixedAxis, gmax, GridBlack, worldY, width);
            return;
        }
        if (gmin < a - 0.0001f)
        {
            if (horizontal)
                EmitSpan(gmin, fixedAxis, a, fixedAxis, GridBlack, worldY, width);
            else
                EmitSpan(fixedAxis, gmin, fixedAxis, a, GridBlack, worldY, width);
        }
        if (horizontal)
            EmitSpan(a, fixedAxis, b, fixedAxis, GridWhite, worldY, width);
        else
            EmitSpan(fixedAxis, a, fixedAxis, b, GridWhite, worldY, width);
        if (gmax > b + 0.0001f)
        {
            if (horizontal)
                EmitSpan(b, fixedAxis, gmax, fixedAxis, GridBlack, worldY, width);
            else
                EmitSpan(fixedAxis, b, fixedAxis, gmax, GridBlack, worldY, width);
        }
    }

    static void EmitSpan(float gx0, float gz0, float gx1, float gz1, Color col, float worldY, float width)
    {
        if (Mathf.Abs(gx1 - gx0) < 0.0001f && Mathf.Abs(gz1 - gz0) < 0.0001f)
            return;
        if (l8Grid == null || g1 == null)
            return;
        var child = new GameObject("L8Line");
        child.transform.SetParent(l8Grid, false);
        var lr = child.AddComponent<LineRenderer>();
        lr.sharedMaterial = GetGridLineMat();
        lr.startColor = lr.endColor = col;
        lr.startWidth = lr.endWidth = width;
        lr.positionCount = 2;
        lr.useWorldSpace = false;
        lr.shadowCastingMode = ShadowCastingMode.Off;
        lr.receiveShadows = false;
        lr.numCapVertices = 2;
        lr.sortingOrder = 10;
        lr.SetPosition(0, AtLocal(gx0, gz0, worldY));
        lr.SetPosition(1, AtLocal(gx1, gz1, worldY));
    }

    static float CellLo(int n) => n + CellVisual - 0.5f;

    static float CellHi(int n) => n + CellVisual + 0.5f;

    static Vector3 AtLocal(float lx, float lz, float worldY)
    {
        float ly = g1.InverseTransformPoint(new Vector3(0f, worldY, 0f)).y;
        return new Vector3(lx, ly, lz);
    }
}
