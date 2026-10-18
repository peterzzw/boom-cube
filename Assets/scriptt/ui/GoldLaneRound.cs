using System.Collections;
using System.Collections.Generic;
using DG.Tweening;
using UnityEngine;
using UnityEngine.Rendering;

/// <summary>
/// 每局在平台最底层铺金币区：肉鸽按平台百分比随机 5–7 格连片，其它关列/排或散点。
/// 开局已在金币区的方块、以及之后落到该区的方块，表面贴金币。
/// </summary>
public static class GoldLaneRound
{
    public const string FaceRootName = "GoldCoinFace";
    public const string GlowRootName = "GoldCoinFaceGlow";
    const int BaseMinCoord = -4;
    const int BaseMaxCoord = 5;
    public static int MinCoord =>
        ChapterUtil.IsRoguelikeEncounter ? Chapter2RunUpgrades.BoardMin : BaseMinCoord;
    public static int MaxCoord =>
        ChapterUtil.IsRoguelikeEncounter ? Chapter2RunUpgrades.BoardMax : BaseMaxCoord;

    const string FloorRootName = "GoldLaneFloor";
    /// <summary>逻辑格是整数，方块外观在 xz 上偏 -0.5，金币贴在格子中心。</summary>
    const float CellCenterOffset = -0.5f;
    const float FloorY = 0.12f;
    const float CoinLift = 0.08f;
    const float PlateSize = 0.92f;
    const float FloorCoinSize = 0.21f;
    const float FloorGlowSize = 0.39f;
    const float FaceCoreSize = 0.20f;
    const float FaceGlowSize = 0.39f;
    const string TexVer = "s1";
    const int StampPx = 256;
    public const float GlowPeakLum = 12f;
    public const float GlowDimLum = 1.5f;
    public static readonly Color GlowGold = new Color(1f, 0.84f, 0.18f, 1f);

    static readonly HashSet<int> selected = new HashSet<int>();
    static readonly HashSet<(int x, int z)> selectedCells = new HashSet<(int x, int z)>();
    static readonly Color PlateGold = new Color(1f, 0.78f, 0.18f, 1f);

    static Material s_plateMat;
    static Material s_coreMat;
    static Material s_glowMat;
    static Texture2D s_coreTex;
    static Texture2D s_glowTex;
    static Mesh s_quad;
    static Transform s_floorRoot;

    static bool s_stampQueued;

    /// <summary>true = 竖列（同 X）；false = 横排（同 Z）。散点模式忽略。</summary>
    public static bool IsColumnMode { get; private set; }
    public static bool Active { get; private set; }
    /// <summary>第 7 关：零散格子，不是整列/整排。</summary>
    public static bool CellMode { get; private set; }

    public static void BeginNewRound()
    {
        Clear();
        if (EndlessMode.Active)
            return;
        if (ChapterUtil.IsChapter1Level2 || ChapterUtil.IsChapter1Level3)
            return;
        if (ChapterUtil.UsesLevel8BoardExtras)
        {
            Active = true;
            PickLevel8GoldPads();
            SpawnFloorDecals();
            StampExistingBoard();
            return;
        }

        Active = true;
        if (ChapterUtil.IsRoguelikeEncounter)
            PickPercentClusters(Chapter2RunUpgrades.GoldZoneCells);
        else if (ChapterUtil.IsChapter1Level7)
            PickScatteredCells(20);
        else if (StatusContant.levelIndex == ChapterUtil.TeachRotateLevelId)
            PickLevel3GoldZone();
        else
        {
            IsColumnMode = Random.value < 0.5f;
            int count = Random.Range(1, 3);
            PickLanes(count);
        }
        SpawnFloorDecals();
        StampExistingBoard();
        if (CellMode)
            Debug.Log("[GoldLaneRound] 散点 n=" + selectedCells.Count);
        else
            Debug.Log("[GoldLaneRound] " + (IsColumnMode ? "列" : "排")
                      + " n=" + selected.Count + " ids=" + string.Join(",", selected));
    }

    /// <summary>
    /// 第五、六关：金币格立刻定好，地板和贴图分帧铺，避免和开局方块挤在同一帧。
    /// </summary>
    public static IEnumerator CoPrepareOpeningSpread()
    {
        Clear();
        if (EndlessMode.Active)
            yield break;

        Active = true;
        PickScatteredCells(20);

        var go = new GameObject(FloorRootName);
        s_floorRoot = go.transform;

        int layer = 0;
        PlayerController pc = PlayerController.Instance;
        if (pc != null && pc.blocks != null)
        {
            for (int i = 0; i < pc.blocks.Count; i++)
            {
                if (pc.blocks[i] == null) continue;
                layer = pc.blocks[i].layer;
                break;
            }
        }

        int made = 0;
        foreach (var cell in selectedCells)
        {
            if (HouseSupplyPad.OccupiesCell(cell.x, cell.z))
                continue;
            float x = cell.x + CellCenterOffset;
            float z = cell.z + CellCenterOffset;
            CreateFloorCell(s_floorRoot, new Vector3(x, FloorDecalY(), z), layer);
            if (++made % 4 == 0)
                yield return null;
        }

        if (pc == null || pc.blocks == null)
            yield break;

        int stamped = 0;
        for (int i = 0; i < pc.blocks.Count; i++)
        {
            GameObject b = pc.blocks[i];
            if (b == null) continue;
            if (HouseSupplyPad.MatchesPad(b.transform.position)) continue;
            if (!MatchesLane(b.transform.position)) continue;
            Cube cube = b.GetComponent<Cube>();
            if (cube != null && (cube.houseStamped || cube.HasPassiveSkillStamp
                || cube.goldRecycleStamped || cube.goldCoinStamped))
                continue;
            ApplyCoinFaces(b);
            if (++stamped % 2 == 0)
                yield return null;
        }
    }

    public static void Clear()
    {
        Active = false;
        CellMode = false;
        s_stampQueued = false;
        selected.Clear();
        selectedCells.Clear();
        DOTween.Kill(GameUtils.GoldStampDelayId);
        if (s_floorRoot != null)
        {
            Object.Destroy(s_floorRoot.gameObject);
            s_floorRoot = null;
        }
    }

    public static void ShiftWorld(Vector3 delta)
    {
        if (s_floorRoot != null)
            s_floorRoot.position += delta;
    }

    public static bool MatchesLane(Vector3 worldPos)
    {
        if (!Active)
            return false;
        int x = Mathf.RoundToInt(worldPos.x);
        int z = Mathf.RoundToInt(worldPos.z);
        Level8PushWall.ToBoard(x, z, out x, out z);
        if (HouseSupplyPad.OccupiesCell(x, z))
            return false;
        if (CellMode)
            return selectedCells.Count > 0 && selectedCells.Contains((x, z));
        if (selected.Count == 0)
            return false;
        int v = IsColumnMode ? x : z;
        return selected.Contains(v);
    }

    public static bool OccupiesCell(int x, int z)
    {
        if (!Active)
            return false;
        if (HouseSupplyPad.OccupiesCell(x, z))
            return false;
        if (CellMode)
            return selectedCells.Contains((x, z));
        if (selected.Count == 0)
            return false;
        int v = IsColumnMode ? x : z;
        return selected.Contains(v);
    }

    public static void StampLanded(IList<GameObject> clones)
    {
        if (!Active || clones == null)
            return;
        var hits = new List<GameObject>();
        for (int i = 0; i < clones.Count; i++)
        {
            GameObject clone = clones[i];
            if (clone == null) continue;
            if (HouseSupplyPad.MatchesPad(clone.transform.position)) continue;
            if (!MatchesLane(clone.transform.position)) continue;
            Cube cube = clone.GetComponent<Cube>();
            if (cube != null && cube.houseStamped) continue;
            if (cube != null && cube.HasPassiveSkillStamp) continue;
            if (cube != null && cube.goldRecycleStamped) continue;
            if (cube != null && cube.goldCoinStamped)
            {
                Transform existing = GameUtils.FindDirectChild(clone.transform, GlowRootName);
                if (existing != null && existing.gameObject.activeSelf)
                    continue;
            }
            hits.Add(clone);
        }
        if (hits.Count == 0)
            return;

        GameUtils.StampWithFlash(hits, () =>
        {
            for (int i = 0; i < hits.Count; i++)
            {
                GameObject b = hits[i];
                if (b == null) continue;
                if (HouseSupplyPad.MatchesPad(b.transform.position)) continue;
                if (!MatchesLane(b.transform.position)) continue;
                Cube stamped = b.GetComponent<Cube>();
                if (stamped != null && stamped.houseStamped) continue;
                if (stamped != null && stamped.HasPassiveSkillStamp) continue;
                ApplyCoinFaces(b);
            }
        });
    }

    /// <summary>金币区划定后，给已经停在盘面上的方块补贴金币。</summary>
    public static void StampExistingBoard()
    {
        PlayerController pc = PlayerController.Instance;
        if (pc == null || pc.blocks == null || pc.blocks.Count == 0)
            return;
        StampLanded(pc.blocks);
    }

    public static bool IsStamped(GameObject block)
    {
        if (block == null) return false;
        Cube cube = block.GetComponent<Cube>();
        return cube != null && cube.goldCoinStamped;
    }

    public static Vector3 VisualCenter(Vector3 logicPos)
    {
        return new Vector3(logicPos.x + CellCenterOffset, logicPos.y, logicPos.z + CellCenterOffset);
    }

    /// <summary>飞金币用：朝向镜头的数字面/金币面世界坐标，对上玩家看到的那一面。</summary>
    public static Vector3 HudFlyWorld(GameObject block)
    {
        if (block == null) return Vector3.zero;
        Camera cam = Camera.main;
        Vector3 camPos = cam != null ? cam.transform.position : Vector3.zero;

        Transform digit = block.transform.Find(BlockFaceDigit.RootName);
        if (digit != null && digit.gameObject.activeInHierarchy
            && TryClosestActiveChildWorld(digit, camPos, out Vector3 digitWorld))
            return digitWorld;

        Transform gold = block.transform.Find(FaceRootName);
        if (gold != null && gold.gameObject.activeInHierarchy
            && TryClosestActiveChildWorld(gold, camPos, out Vector3 goldWorld))
            return goldWorld;

        return VisualCenter(block.transform.position);
    }

    static bool TryClosestActiveChildWorld(Transform root, Vector3 camPos, out Vector3 world)
    {
        world = root.position;
        float best = float.MaxValue;
        bool any = false;
        for (int i = 0; i < root.childCount; i++)
        {
            Transform c = root.GetChild(i);
            if (c == null || !c.gameObject.activeSelf) continue;
            float d = (c.position - camPos).sqrMagnitude;
            if (!any || d < best)
            {
                best = d;
                world = c.position;
                any = true;
            }
        }
        return any;
    }

    /// <summary>地板金币格的世界包围盒，供开局引导镂空。</summary>
    public static bool TryGetWorldBounds(out Bounds bounds)
    {
        bounds = default;
        if (!Active)
            return false;

        bool any = false;
        if (CellMode)
        {
            if (selectedCells.Count == 0)
                return false;
            foreach (var cellCoord in selectedCells)
            {
                float x = cellCoord.x + CellCenterOffset;
                float z = cellCoord.z + CellCenterOffset;
                EncapsulateCell(ref bounds, ref any, x, z);
            }
            return any;
        }

        if (selected.Count == 0)
            return false;

        foreach (int lane in selected)
        {
            for (int other = MinCoord; other <= MaxCoord; other++)
            {
                float x = (IsColumnMode ? lane : other) + CellCenterOffset;
                float z = (IsColumnMode ? other : lane) + CellCenterOffset;
                EncapsulateCell(ref bounds, ref any, x, z);
            }
        }
        return any;
    }

    static float FloorDecalY()
    {
        if (Level8PushWall.Active)
            return Level8PushWall.FloorWorldY + FloorY;
        return FloorY;
    }

    /// <summary>平台升高后，把已经铺好的地面金币抬到当前台面上。</summary>
    public static void SyncFloorHeight()
    {
        if (s_floorRoot == null)
            return;
        float y = FloorDecalY();
        for (int i = 0; i < s_floorRoot.childCount; i++)
        {
            Transform child = s_floorRoot.GetChild(i);
            if (child == null)
                continue;
            Vector3 p = child.position;
            if (child.name == "GoldStar")
                p.y = y + CoinLift;
            else if (child.name == "GoldStarGlow")
                p.y = y + CoinLift - 0.004f;
            else
                p.y = y;
            child.position = p;
        }
    }

    static void EncapsulateCell(ref Bounds bounds, ref bool any, float x, float z)
    {
        var cell = new Bounds(
            new Vector3(x, FloorDecalY(), z),
            new Vector3(PlateSize, 0.4f, PlateSize));
        if (!any)
        {
            bounds = cell;
            any = true;
        }
        else
        {
            bounds.Encapsulate(cell);
        }
    }

    public static void ClearFromBlock(GameObject block)
    {
        if (block == null) return;
        Cube cube = block.GetComponent<Cube>();
        if (cube != null)
            cube.goldCoinStamped = false;
        Transform root = GameUtils.FindDirectChild(block.transform, FaceRootName);
        if (root != null)
            root.gameObject.SetActive(false);
        Transform glow = GameUtils.FindDirectChild(block.transform, GlowRootName);
        if (glow != null)
            glow.gameObject.SetActive(false);
    }

    static void PickLanes(int count)
    {
        CellMode = false;
        selected.Clear();
        selectedCells.Clear();
        var pool = new List<int>(MaxCoord - MinCoord + 1);
        for (int i = MinCoord; i <= MaxCoord; i++)
        {
            if (LaneHitsReservedPad(i))
                continue;
            pool.Add(i);
        }
        if (pool.Count == 0)
        {
            for (int i = MinCoord; i <= MaxCoord; i++)
                pool.Add(i);
        }
        count = Mathf.Clamp(count, 1, pool.Count);
        for (int n = 0; n < count; n++)
        {
            int pick = Random.Range(0, pool.Count);
            selected.Add(pool[pick]);
            pool.RemoveAt(pick);
        }
    }

    static bool LaneHitsReservedPad(int lane)
    {
        for (int other = MinCoord; other <= MaxCoord; other++)
        {
            int x = IsColumnMode ? lane : other;
            int z = IsColumnMode ? other : lane;
            if (HouseSupplyPad.OccupiesCell(x, z) || GoldRecycleFace.OccupiesCell(x, z))
                return true;
        }
        return false;
    }

    /// <summary>第 3 关：靠近镜头的两排（负 Z）作为金币区。</summary>
    static void PickLevel3GoldZone()
    {
        CellMode = false;
        IsColumnMode = false;
        selected.Clear();
        selectedCells.Clear();
        selected.Add(MinCoord);
        selected.Add(MinCoord + 1);
    }

    /// <summary>
    /// 按当前平台格子百分比铺金币区：随机 5–7 格四向相连的小片，不贴墙。
    /// </summary>
    static void PickPercentClusters(int target)
    {
        CellMode = true;
        IsColumnMode = false;
        selected.Clear();
        selectedCells.Clear();

        var pool = new List<(int x, int z)>(256);
        for (int x = MinCoord; x <= MaxCoord; x++)
        {
            for (int z = MinCoord; z <= MaxCoord; z++)
            {
                if (HouseSupplyPad.OccupiesCell(x, z) || GoldRecycleFace.OccupiesCell(x, z))
                    continue;
                pool.Add((x, z));
            }
        }
        target = Mathf.Clamp(target, 1, pool.Count);

        const int blobMin = 5;
        const int blobMax = 7;
        int guard = 0;
        while (selectedCells.Count < target && pool.Count > 0 && guard++ < 80)
        {
            int remaining = target - selectedCells.Count;
            int want = remaining < blobMin
                ? remaining
                : Mathf.Min(remaining, Random.Range(blobMin, blobMax + 1));
            if (!TryPlaceLevel8Cluster(want, pool))
            {
                FillScattered(remaining);
                break;
            }
        }
    }

    static void ShuffleInPlace<T>(IList<T> list)
    {
        for (int i = list.Count - 1; i > 0; i--)
        {
            int j = Random.Range(0, i + 1);
            T tmp = list[i];
            list[i] = list[j];
            list[j] = tmp;
        }
    }

    static bool CellReserved(int x, int z)
    {
        if (selectedCells.Contains((x, z)))
            return true;
        return HouseSupplyPad.OccupiesCell(x, z) || GoldRecycleFace.OccupiesCell(x, z);
    }

    static bool CellTouchesSelected(int x, int z)
    {
        foreach (var c in selectedCells)
        {
            if (Mathf.Abs(c.x - x) + Mathf.Abs(c.z - z) == 1)
                return true;
        }
        return false;
    }

    static void FillScattered(int need)
    {
        if (need <= 0)
            return;
        var pool = new List<(int x, int z)>(100);
        for (int x = MinCoord; x <= MaxCoord; x++)
        {
            for (int z = MinCoord; z <= MaxCoord; z++)
            {
                if (CellReserved(x, z))
                    continue;
                pool.Add((x, z));
            }
        }
        need = Mathf.Min(need, pool.Count);
        for (int n = 0; n < need; n++)
        {
            int pick = Random.Range(0, pool.Count);
            selectedCells.Add(pool[pick]);
            pool.RemoveAt(pick);
        }
    }

    /// <summary>
    /// 第 8 关：不铺最外圈。随机 3 堆，每堆 5–10 格四向相连。
    /// </summary>
    static void PickLevel8GoldPads()
    {
        CellMode = true;
        IsColumnMode = false;
        selected.Clear();
        selectedCells.Clear();

        int pmin = Level8PushWall.PlatformMin;
        int pmax = Level8PushWall.PlatformMax;
        var pool = new List<(int x, int z)>(169);
        for (int x = pmin + 1; x <= pmax - 1; x++)
        {
            for (int z = pmin + 1; z <= pmax - 1; z++)
            {
                if (HouseSupplyPad.OccupiesCell(x, z) || GoldRecycleFace.OccupiesCell(x, z))
                    continue;
                pool.Add((x, z));
            }
        }

        for (int n = 0; n < 3; n++)
        {
            int want = Random.Range(5, 11);
            if (!TryPlaceLevel8Cluster(want, pool))
                TryPlaceLevel8Cluster(Mathf.Min(5, pool.Count), pool);
        }
    }

    static bool TryPlaceLevel8Cluster(int want, List<(int x, int z)> pool)
    {
        if (want <= 0 || pool.Count == 0)
            return false;

        var seeds = new List<(int x, int z)>(pool.Count);
        for (int i = 0; i < pool.Count; i++)
        {
            var p = pool[i];
            if (CellTouchesSelected(p.x, p.z))
                continue;
            seeds.Add(p);
        }
        if (seeds.Count == 0)
        {
            seeds.AddRange(pool);
        }
        ShuffleInPlace(seeds);

        var poolSet = new HashSet<(int x, int z)>(pool);
        for (int s = 0; s < seeds.Count; s++)
        {
            var blob = GrowLevel8Cluster(seeds[s], want, poolSet);
            if (blob.Count < Mathf.Min(want, 5))
                continue;
            for (int i = 0; i < blob.Count; i++)
            {
                selectedCells.Add(blob[i]);
                pool.Remove(blob[i]);
            }
            return true;
        }
        return false;
    }

    static List<(int x, int z)> GrowLevel8Cluster(
        (int x, int z) seed, int want, HashSet<(int x, int z)> poolSet)
    {
        var blob = new List<(int x, int z)>(want) { seed };
        var inBlob = new HashSet<(int x, int z)> { seed };
        while (blob.Count < want)
        {
            var cand = new List<(int x, int z)>();
            for (int i = 0; i < blob.Count; i++)
            {
                CollectLevel8Neighbor(blob[i].x + 1, blob[i].z, inBlob, poolSet, cand);
                CollectLevel8Neighbor(blob[i].x - 1, blob[i].z, inBlob, poolSet, cand);
                CollectLevel8Neighbor(blob[i].x, blob[i].z + 1, inBlob, poolSet, cand);
                CollectLevel8Neighbor(blob[i].x, blob[i].z - 1, inBlob, poolSet, cand);
            }
            if (cand.Count == 0)
                break;
            var pick = cand[Random.Range(0, cand.Count)];
            blob.Add(pick);
            inBlob.Add(pick);
        }
        return blob;
    }

    static void CollectLevel8Neighbor(
        int x, int z,
        HashSet<(int x, int z)> inBlob,
        HashSet<(int x, int z)> poolSet,
        List<(int x, int z)> cand)
    {
        var cell = (x, z);
        if (inBlob.Contains(cell) || !poolSet.Contains(cell))
            return;
        if (selectedCells.Contains(cell) || CellTouchesSelected(x, z))
            return;
        if (cand.Contains(cell))
            return;
        cand.Add(cell);
    }

    static void PickScatteredCells(int count)
    {
        CellMode = true;
        IsColumnMode = false;
        selected.Clear();
        selectedCells.Clear();
        var pool = new List<(int x, int z)>(100);
        for (int x = MinCoord; x <= MaxCoord; x++)
        {
            for (int z = MinCoord; z <= MaxCoord; z++)
            {
                if (HouseSupplyPad.OccupiesCell(x, z) || GoldRecycleFace.OccupiesCell(x, z))
                    continue;
                if (GameUtils.IsLevel7OmniStampCell(x, z))
                    continue;
                pool.Add((x, z));
            }
        }
        count = Mathf.Clamp(count, 1, pool.Count);
        for (int n = 0; n < count; n++)
        {
            int pick = Random.Range(0, pool.Count);
            selectedCells.Add(pool[pick]);
            pool.RemoveAt(pick);
        }
    }

    static void SpawnFloorDecals()
    {
        var go = new GameObject(FloorRootName);
        s_floorRoot = go.transform;

        int layer = 0;
        PlayerController pc = PlayerController.Instance;
        if (pc != null && pc.blocks != null)
        {
            for (int i = 0; i < pc.blocks.Count; i++)
            {
                if (pc.blocks[i] == null) continue;
                layer = pc.blocks[i].layer;
                break;
            }
        }

        if (CellMode)
        {
            foreach (var cell in selectedCells)
            {
                if (HouseSupplyPad.OccupiesCell(cell.x, cell.z))
                    continue;
                float x = cell.x + CellCenterOffset;
                float z = cell.z + CellCenterOffset;
                CreateFloorCell(s_floorRoot, new Vector3(x, FloorDecalY(), z), layer);
            }
            return;
        }

        foreach (int lane in selected)
        {
            for (int other = MinCoord; other <= MaxCoord; other++)
            {
                int gx = IsColumnMode ? lane : other;
                int gz = IsColumnMode ? other : lane;
                if (HouseSupplyPad.OccupiesCell(gx, gz))
                    continue;
                float x = gx + CellCenterOffset;
                float z = gz + CellCenterOffset;
                CreateFloorCell(s_floorRoot, new Vector3(x, FloorDecalY(), z), layer);
            }
        }
    }

    static void CreateFloorCell(Transform parent, Vector3 pos, int layer)
    {
        var plate = new GameObject("GoldPlate");
        plate.layer = layer;
        plate.transform.SetParent(parent, false);
        plate.transform.position = pos;
        plate.transform.rotation = Quaternion.Euler(90f, 0f, 0f);
        plate.transform.localScale = new Vector3(PlateSize, PlateSize, 1f);
        var mf = plate.AddComponent<MeshFilter>();
        mf.sharedMesh = GetQuadMesh();
        var mr = plate.AddComponent<MeshRenderer>();
        mr.sharedMaterial = ResolvePlateMaterial();
        mr.shadowCastingMode = ShadowCastingMode.Off;
        mr.receiveShadows = false;
        mr.sortingOrder = GameUtils.FaceDecalSortOrder;

        EnsureStampAssets();
        PlaceFloorStamp(parent, "GoldStar", pos + Vector3.up * CoinLift, layer, FloorCoinSize, s_coreMat, false);
        PlaceFloorStamp(parent, "GoldStarGlow", pos + Vector3.up * (CoinLift - 0.004f), layer, FloorGlowSize, s_glowMat, true);
    }

    static void PlaceFloorStamp(Transform parent, string name, Vector3 pos, int layer, float size, Material mat, bool pulse)
    {
        if (mat == null) return;
        var go = new GameObject(name);
        go.layer = layer;
        go.transform.SetParent(parent, false);
        go.transform.position = pos;
        go.transform.rotation = Quaternion.Euler(90f, 0f, 0f);
        go.transform.localScale = new Vector3(size, size, 1f);
        var mf = go.AddComponent<MeshFilter>();
        mf.sharedMesh = GetQuadMesh();
        var mr = go.AddComponent<MeshRenderer>();
        mr.sharedMaterial = mat;
        mr.shadowCastingMode = ShadowCastingMode.Off;
        mr.receiveShadows = false;
        mr.sortingOrder = GameUtils.FaceDecalSortOrder;
        if (pulse)
            go.AddComponent<GoldStarGlowPulse>().Bind();
    }

    static void ApplyCoinFaces(GameObject block)
    {
        if (block == null) return;
        Cube cube = block.GetComponent<Cube>();
        if (cube != null && cube.goldRecycleStamped)
            return;

        EnsureStampAssets();
        if (s_coreTex == null || s_glowTex == null) return;

        DestroyNamedChild(block.transform, FaceRootName);
        DestroyNamedChild(block.transform, GlowRootName);

        GameUtils.ApplyBlockFaceDecals(block.transform, FaceRootName, s_coreTex, FaceCoreSize, 0.018f);
        GameUtils.ApplyBlockFaceDecals(block.transform, GlowRootName, s_glowTex, FaceGlowSize, 0.028f);
        AssignMat(GameUtils.FindDirectChild(block.transform, FaceRootName), s_coreMat);
        Transform glowRoot = GameUtils.FindDirectChild(block.transform, GlowRootName);
        AssignMat(glowRoot, s_glowMat);
        if (glowRoot != null)
        {
            GoldStarGlowPulse pulse = glowRoot.GetComponent<GoldStarGlowPulse>();
            if (pulse == null) pulse = glowRoot.gameObject.AddComponent<GoldStarGlowPulse>();
            pulse.Bind();
        }

        if (cube != null)
            cube.goldCoinStamped = true;
        BlockFaceDigit.RestackAboveGold(block);
    }

    static void DestroyNamedChild(Transform parent, string name)
    {
        Transform t = GameUtils.FindDirectChild(parent, name);
        if (t == null) return;
        t.name = name + "_old";
        Object.Destroy(t.gameObject);
    }

    static void AssignMat(Transform root, Material mat)
    {
        if (root == null || mat == null) return;
        MeshRenderer[] rs = root.GetComponentsInChildren<MeshRenderer>(true);
        for (int i = 0; i < rs.Length; i++)
        {
            if (rs[i] != null)
                rs[i].sharedMaterial = mat;
        }
    }

    static void EnsureStampAssets()
    {
        EnsureTextures();
        if (s_coreTex == null || s_glowTex == null) return;
        if (s_coreMat == null)
        {
            Shader sh = PlayerShaderUtil.GetStampAlpha();
            if (sh == null) sh = Shader.Find("Custom/UnlitStampAlpha");
            if (sh == null) sh = Shader.Find("Sprites/Default");
            s_coreMat = new Material(sh) { name = "GoldStarCore" };
            s_coreMat.SetTexture("_MainTex", s_coreTex);
            s_coreMat.mainTexture = s_coreTex;
            if (s_coreMat.HasProperty("_Color")) s_coreMat.SetColor("_Color", GlowGold);
            if (s_coreMat.HasProperty("_BaseColor")) s_coreMat.SetColor("_BaseColor", GlowGold);
            s_coreMat.color = GlowGold;
            s_coreMat.renderQueue = 3000;
        }
        if (s_glowMat == null)
        {
            s_glowMat = CubeParticleBurstFx.MakeBloomStampMat(s_glowTex);
            s_glowMat.name = "GoldStarGlow";
            PulseSharedGlow(1f);
        }
    }

    static int s_pulseFrame = -1;

    public static void PulseSharedGlow(float flash)
    {
        if (s_glowMat == null) return;
        if (s_pulseFrame == Time.frameCount)
            return;
        s_pulseFrame = Time.frameCount;
        Color c = GlowGold;
        float targetLum = Mathf.Lerp(GlowDimLum, GlowPeakLum, flash);
        float lum = 0.2126f * c.r + 0.7152f * c.g + 0.0722f * c.b;
        if (lum < 0.04f) lum = 0.04f;
        float k = targetLum / lum;
        c.r *= k;
        c.g *= k;
        c.b *= k;
        c.a = 1f;
        if (s_glowMat.HasProperty("_Color")) s_glowMat.SetColor("_Color", c);
        s_glowMat.color = c;
    }

    static void EnsureTextures()
    {
        if (s_coreTex != null && s_coreTex.name == "GoldStarCore_" + TexVer
            && s_glowTex != null && s_glowTex.name == "GoldStarRing_" + TexVer)
            return;
        s_coreTex = BuildTex("GoldStarCore_" + TexVer, SampleCore);
        s_glowTex = BuildTex("GoldStarRing_" + TexVer, SampleOutline);
        s_coreMat = null;
        s_glowMat = null;
    }

    static Texture2D BuildTex(string name, System.Func<float, float, Color32> sample)
    {
        var tex = new Texture2D(StampPx, StampPx, TextureFormat.RGBA32, false)
        {
            name = name,
            wrapMode = TextureWrapMode.Clamp,
            filterMode = FilterMode.Bilinear
        };
        Color32[] px = new Color32[StampPx * StampPx];
        for (int y = 0; y < StampPx; y++)
        {
            float v = (y + 0.5f) / StampPx;
            for (int x = 0; x < StampPx; x++)
            {
                float u = (x + 0.5f) / StampPx;
                px[y * StampPx + x] = sample(u, v);
            }
        }
        tex.SetPixels32(px);
        tex.Apply(false, false);
        return tex;
    }

    static Color32 SampleCore(float u, float v)
    {
        float d = SdStar(u, v, 0.44f);
        if (d > 0.04f) return new Color32(0, 0, 0, 0);
        float a = 1f - Smooth01(d / 0.04f);
        return new Color(1f, 1f, 1f, a);
    }

    static Color32 SampleOutline(float u, float v)
    {
        float d = SdStar(u, v, 0.46f);
        const float mid = -0.04f;
        float dist = Mathf.Abs(d - mid);
        if (d > 0.07f || d < -0.14f) return new Color32(0, 0, 0, 0);
        float stroke = 1f - Smooth01(dist / 0.03f);
        float halo = 1f - Smooth01(dist / 0.10f);
        float a = Mathf.Max(stroke, halo * 0.55f);
        if (a < 0.02f) return new Color32(0, 0, 0, 0);
        return new Color(a, a, a, a);
    }

    static float SdStar(float u, float v, float radius)
    {
        const float cx = 0.5f;
        const float cy = 0.48f;
        const float inner = 0.40f;
        const float step = Mathf.PI / 5f;
        var verts = new Vector2[10];
        for (int i = 0; i < 10; i++)
        {
            float ang = Mathf.PI * 0.5f + i * step;
            float r = (i & 1) == 0 ? radius : radius * inner;
            verts[i] = new Vector2(cx + Mathf.Cos(ang) * r, cy + Mathf.Sin(ang) * r);
        }
        return SdPolygon(u, v, verts);
    }

    static float SdPolygon(float px, float py, Vector2[] v)
    {
        Vector2 p = new Vector2(px, py);
        float d = Vector2.Dot(p - v[0], p - v[0]);
        float s = 1f;
        int n = v.Length;
        for (int i = 0, j = n - 1; i < n; j = i++)
        {
            Vector2 e = v[j] - v[i];
            Vector2 w = p - v[i];
            float ee = Vector2.Dot(e, e);
            Vector2 b = w - e * (ee > 1e-8f ? Mathf.Clamp01(Vector2.Dot(w, e) / ee) : 0f);
            d = Mathf.Min(d, Vector2.Dot(b, b));
            bool c0 = p.y >= v[i].y;
            bool c1 = p.y < v[j].y;
            bool c2 = e.x * w.y > e.y * w.x;
            if ((c0 && c1 && c2) || (!c0 && !c1 && !c2))
                s = -s;
        }
        return s * Mathf.Sqrt(d);
    }

    static float Smooth01(float t)
    {
        t = Mathf.Clamp01(t);
        return t * t * (3f - 2f * t);
    }


    static Material ResolvePlateMaterial()
    {
        if (s_plateMat != null)
            return s_plateMat;

        Shader shader = Shader.Find("Custom/UnlitTextureNoFog");
        if (shader == null)
            shader = Shader.Find("Universal Render Pipeline/Unlit");
        if (shader == null)
            shader = Shader.Find("Sprites/Default");
        if (shader == null)
            shader = Shader.Find("Unlit/Color");

        s_plateMat = new Material(shader) { name = "GoldLanePlate" };
        Texture2D white = Texture2D.whiteTexture;
        if (s_plateMat.HasProperty("_MainTex"))
            s_plateMat.SetTexture("_MainTex", white);
        if (s_plateMat.HasProperty("_BaseMap"))
            s_plateMat.SetTexture("_BaseMap", white);
        s_plateMat.mainTexture = white;
        if (s_plateMat.HasProperty("_Color"))
            s_plateMat.SetColor("_Color", PlateGold);
        if (s_plateMat.HasProperty("_BaseColor"))
            s_plateMat.SetColor("_BaseColor", PlateGold);
        s_plateMat.color = PlateGold;
        s_plateMat.renderQueue = 2500;
        return s_plateMat;
    }

    static Mesh GetQuadMesh()
    {
        if (s_quad != null)
            return s_quad;
        var mesh = new Mesh { name = "GoldLaneQuad" };
        mesh.vertices = new[]
        {
            new Vector3(-0.5f, -0.5f, 0f),
            new Vector3( 0.5f, -0.5f, 0f),
            new Vector3(-0.5f,  0.5f, 0f),
            new Vector3( 0.5f,  0.5f, 0f),
        };
        mesh.uv = new[]
        {
            new Vector2(0f, 0f),
            new Vector2(1f, 0f),
            new Vector2(0f, 1f),
            new Vector2(1f, 1f),
        };
        mesh.triangles = new[] { 0, 2, 1, 2, 3, 1 };
        mesh.RecalculateNormals();
        mesh.RecalculateBounds();
        s_quad = mesh;
        return s_quad;
    }
}

public sealed class GoldStarGlowPulse : MonoBehaviour
{
    readonly List<Transform> faces = new List<Transform>(8);
    readonly List<Vector3> baseScale = new List<Vector3>(8);

    public void Bind()
    {
        faces.Clear();
        baseScale.Clear();
        if (transform.childCount == 0)
        {
            faces.Add(transform);
            baseScale.Add(transform.localScale);
            return;
        }
        for (int i = 0; i < transform.childCount; i++)
        {
            Transform c = transform.GetChild(i);
            if (c == null) continue;
            faces.Add(c);
            baseScale.Add(c.localScale);
        }
    }

    void LateUpdate()
    {
        float breath = 0.5f + 0.5f * Mathf.Sin(Time.unscaledTime * 2.4f);
        float flash = breath * breath;
        GoldLaneRound.PulseSharedGlow(flash);
        float s = 0.94f + 0.10f * breath;
        for (int i = 0; i < faces.Count; i++)
        {
            if (faces[i] == null) continue;
            faces[i].localScale = baseScale[i] * s;
        }
    }
}
