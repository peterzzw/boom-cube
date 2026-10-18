using System.Collections;
using System.Collections.Generic;
using DG.Tweening;
using UnityEngine;
using UnityEngine.Rendering;

/// <summary>
/// 房子补给。第五关开局在地面预设 3 个房子方块，没有落位。
/// 第八关仍是落位：落到格子上才盖房子。第二章改成开局盖一块预设房子。
/// 贴图与效果：半尺寸房子 + 绿色呼吸辉光圈。
/// </summary>
public static class HouseSupplyPad
{
    public const string FaceRootName = "HouseSupplyFace";
    public const string GlowRootName = "HouseSupplyFaceGlow";
    const string FloorRootName = "HouseSupplyFloor";
    const float CellCenterOffset = -0.5f;
    const float FloorY = 0.12f;

    static float FloorDecalY()
    {
        if (Level8PushWall.Active)
            return Level8PushWall.FloorWorldY + FloorY;
        return FloorY;
    }
    const float IconLift = 0.08f;
    /// <summary>相对方块面宽：房子贴图约为面宽三分之一；外圈辉光另贴。</summary>
    const float HouseIconSize = 0.333f;
    const float HouseRingSize = 0.573f;
    static readonly List<(int x, int z)> pads = new List<(int x, int z)>();
    const int IconVersion = 13;
    const string IconResource = "UI/house_supply_icon";
    const string FaceResource = "UI/house_supply_face";

    static Transform s_floorRoot;
    static Texture2D s_tex;
    static Texture2D s_ringTex;
    static Texture2D s_uiTex;
    static Sprite s_uiSprite;
    static Sprite s_faceSprite;
    static Mesh s_quad;
    static readonly HashSet<GameObject> popping = new HashSet<GameObject>();
    static readonly HashSet<GameObject> readyToPool = new HashSet<GameObject>();
    static readonly HashSet<GameObject> popFinished = new HashSet<GameObject>();
    const string ClearPopTweenId = "HouseClearPop";
    const float ClearPopScale = 2f;
    const float ClearPopDuration = 0.24f;

    public static bool Active { get; private set; }

    /// <summary>已改为落位，不再开局单独盖块。</summary>
    public static bool TryStampOneInitial(IList<GameObject> blocks)
    {
        return false;
    }

    static bool UsesOpeningHouseStamps =>
        !EndlessMode.Active && StatusContant.levelIndex == ChapterUtil.OpenBoard7LevelId;

    public static void Begin()
    {
        Clear();
        if (EndlessMode.Active)
            return;
        if (UsesOpeningHouseStamps)
        {
            Active = false;
            return;
        }
        int n = ChapterUtil.HousePadCount;
        if (n > 0)
        {
            if (ChapterUtil.IsEarlyChapter34SpecialLevel())
                PickPadsFromExistingBoard(n);
            else
                PickScatteredPads(n);
        }
        else if (ChapterUtil.IsChapter1Level9)
            PickPadsInside(Level8PushWall.PlatformMin, Level8PushWall.PlatformMax, 3);
        else if (ChapterUtil.UsesLevel8BoardExtras)
            PickLevel8OuterPads();
        else
            return;
        Active = true;
        SpawnFloor();
        StampExistingBoard();
    }

    /// <summary>第二章：开局各盖一块房子 / 回收，拉开距离且不在同一层。</summary>
    public static void StampChapter2Presets()
    {
        if (EndlessMode.Active || !ChapterUtil.IsRoguelikeEncounter)
            return;
        if (RoguelikeMap.IsPhotoCampaign)
            return;
        PlayerController pc = PlayerController.Instance;
        if (pc == null)
            return;
        if (HasChapter2Presets(pc))
            return;

        if (!TryPickChapter2PresetPair(pc, out GameObject house, out GameObject recycle))
            SpawnChapter2PresetPair(pc, out house, out recycle);
        if (house != null)
            StampBlock(house);
        if (recycle != null)
            GoldRecycleFace.ApplyToBlock(recycle.GetComponent<Cube>());
    }

    public static void StampBlock(GameObject block)
    {
        if (block == null)
            return;
        ApplyStamp(block.transform);
    }

    const int Chapter2PresetMinChebyshev = 3;

    static bool HasChapter2Presets(PlayerController pc)
    {
        if (pc.blocks == null)
            return false;
        bool house = false;
        bool recycle = false;
        for (int i = 0; i < pc.blocks.Count; i++)
        {
            Cube cube = pc.blocks[i] != null ? pc.blocks[i].GetComponent<Cube>() : null;
            if (cube == null)
                continue;
            if (cube.houseStamped)
                house = true;
            if (cube.goldRecycleStamped)
                recycle = true;
            if (house && recycle)
                return true;
        }
        return false;
    }

    static bool TryPickChapter2PresetPair(PlayerController pc, out GameObject house, out GameObject recycle)
    {
        house = null;
        recycle = null;
        if (pc.blocks == null)
            return false;

        var list = new List<GameObject>();
        for (int i = 0; i < pc.blocks.Count; i++)
        {
            GameObject b = pc.blocks[i];
            if (IsChapter2StampCandidate(pc, b))
                list.Add(b);
        }
        if (list.Count < 2)
            return false;

        int best = -1;
        GameObject bestA = null;
        GameObject bestB = null;
        for (int i = 0; i < list.Count; i++)
        {
            Vector3 pa = list[i].transform.position;
            int ax = Mathf.RoundToInt(pa.x);
            int ay = Mathf.RoundToInt(pa.y);
            int az = Mathf.RoundToInt(pa.z);
            for (int j = i + 1; j < list.Count; j++)
            {
                Vector3 pb = list[j].transform.position;
                int by = Mathf.RoundToInt(pb.y);
                if (ay == by)
                    continue;
                int dx = Mathf.Abs(ax - Mathf.RoundToInt(pb.x));
                int dz = Mathf.Abs(az - Mathf.RoundToInt(pb.z));
                int dist = dx > dz ? dx : dz;
                if (dist < Chapter2PresetMinChebyshev)
                    continue;
                if (dist > best)
                {
                    best = dist;
                    bestA = list[i];
                    bestB = list[j];
                }
            }
        }
        if (bestA == null || bestB == null)
            return false;

        int ya = Mathf.RoundToInt(bestA.transform.position.y);
        int yb = Mathf.RoundToInt(bestB.transform.position.y);
        if (ya <= yb)
        {
            house = bestA;
            recycle = bestB;
        }
        else
        {
            house = bestB;
            recycle = bestA;
        }
        return true;
    }

    static bool IsChapter2StampCandidate(PlayerController pc, GameObject b)
    {
        if (b == null)
            return false;
        if (pc.clones != null && pc.clones.Contains(b))
            return false;
        if (pc.PreviewBlocks != null && pc.PreviewBlocks.Contains(b))
            return false;
        if (GameUtils.IsIndestructible(b) || GameUtils.IsClearHpBlock(b))
            return false;
        Cube cube = b.GetComponent<Cube>();
        if (cube != null && (cube.houseStamped || cube.goldRecycleStamped || cube.HasClearSkillStamp))
            return false;
        return true;
    }

    static void SpawnChapter2PresetPair(PlayerController pc, out GameObject house, out GameObject recycle)
    {
        house = null;
        recycle = null;
        PickChapter2SpawnCells(pc, out int hx, out int hz, out int rx, out int rz);
        BlockColorType color = GameUtils.PickUnifiedStartBoardColor();
        house = FindOrPlaceSettled(pc, hx, 0, hz, color);
        if (FindSettledAt(pc, rx, 0, rz) == null)
            FindOrPlaceSettled(pc, rx, 0, rz, color);
        recycle = FindOrPlaceSettled(pc, rx, 1, rz, color);
    }

    static void PickChapter2SpawnCells(PlayerController pc, out int hx, out int hz, out int rx, out int rz)
    {
        var corners = new (int x, int z)[]
        {
            (-3, -3), (4, 4), (-3, 4), (4, -3), (-4, 1), (5, -2)
        };
        hx = corners[0].x;
        hz = corners[0].z;
        rx = corners[1].x;
        rz = corners[1].z;
        for (int i = 0; i < corners.Length; i++)
        {
            for (int j = i + 1; j < corners.Length; j++)
            {
                int dx = Mathf.Abs(corners[i].x - corners[j].x);
                int dz = Mathf.Abs(corners[i].z - corners[j].z);
                int dist = dx > dz ? dx : dz;
                if (dist < Chapter2PresetMinChebyshev)
                    continue;
                hx = corners[i].x;
                hz = corners[i].z;
                rx = corners[j].x;
                rz = corners[j].z;
                if (FindSettledAt(pc, hx, 0, hz) == null || FindSettledAt(pc, rx, 1, rz) == null)
                    return;
            }
        }
    }

    static GameObject FindSettledAt(PlayerController pc, int x, int y, int z)
    {
        if (pc.blocks == null)
            return null;
        for (int i = 0; i < pc.blocks.Count; i++)
        {
            GameObject b = pc.blocks[i];
            if (b == null)
                continue;
            Vector3 p = b.transform.position;
            if (Mathf.RoundToInt(p.x) == x
                && Mathf.RoundToInt(p.y) == y
                && Mathf.RoundToInt(p.z) == z)
                return b;
        }
        return null;
    }

    static GameObject FindOrPlaceSettled(PlayerController pc, int x, int y, int z, BlockColorType color)
    {
        GameObject existing = FindSettledAt(pc, x, y, z);
        if (existing != null)
            return existing;
        return pc.PlaceSettledBlock(new Vector3(x, y, z), color);
    }

    /// <summary>第五关：地面正好 3 个房子方块，散开，上面没有叠块。不占方位消除格。</summary>
    public static void StampOpeningHouses()
    {
        if (!UsesOpeningHouseStamps)
            return;
        PlayerController pc = PlayerController.Instance;
        if (pc == null || pc.blocks == null || pc.blocks.Count == 0)
            return;

        var stacked = new HashSet<(int x, int z)>();
        for (int i = 0; i < pc.blocks.Count; i++)
        {
            GameObject b = pc.blocks[i];
            if (b == null) continue;
            Vector3 p = b.transform.position;
            if (Mathf.RoundToInt(p.y) <= 0) continue;
            stacked.Add((Mathf.RoundToInt(p.x), Mathf.RoundToInt(p.z)));
        }

        var prefer = new List<GameObject>();
        var fallback = new List<GameObject>();
        var seen = new HashSet<(int x, int z)>();
        for (int i = 0; i < pc.blocks.Count; i++)
        {
            GameObject b = pc.blocks[i];
            if (b == null) continue;
            Vector3 p = b.transform.position;
            if (Mathf.RoundToInt(p.y) != 0) continue;
            int x = Mathf.RoundToInt(p.x);
            int z = Mathf.RoundToInt(p.z);
            if (!seen.Add((x, z))) continue;
            if (GameUtils.IsLevel7OmniStampCell(x, z)) continue;
            Cube cube = b.GetComponent<Cube>();
            if (cube != null && cube.HasPassiveSkillStamp) continue;
            if (cube != null && cube.goldRecycleStamped) continue;
            if (cube != null && cube.houseStamped) continue;
            if (cube != null && cube.goldCoinStamped || stacked.Contains((x, z)))
                fallback.Add(b);
            else
                prefer.Add(b);
        }

        var pool = new List<GameObject>(prefer);
        if (pool.Count < 3)
        {
            for (int i = 0; i < fallback.Count && pool.Count < 3; i++)
                pool.Add(fallback[i]);
        }

        if (pool.Count <= 0)
            return;
        List<GameObject> picks = PickScatteredBlocks(pool, Mathf.Min(3, pool.Count));
        for (int i = 0; i < picks.Count; i++)
        {
            if (picks[i] != null)
                ApplyStamp(picks[i].transform);
        }
    }

    static List<GameObject> PickScatteredBlocks(List<GameObject> pool, int count)
    {
        var picks = new List<GameObject>(count);
        if (pool == null || pool.Count == 0 || count <= 0)
            return picks;

        for (int i = pool.Count - 1; i > 0; i--)
        {
            int j = Random.Range(0, i + 1);
            GameObject t = pool[i];
            pool[i] = pool[j];
            pool[j] = t;
        }

        for (int minDist = 3; minDist >= 1 && picks.Count < count; minDist--)
        {
            for (int i = 0; i < pool.Count && picks.Count < count; i++)
            {
                GameObject b = pool[i];
                if (b == null || picks.Contains(b)) continue;
                Vector3 p = b.transform.position;
                int x = Mathf.RoundToInt(p.x);
                int z = Mathf.RoundToInt(p.z);
                bool far = true;
                for (int k = 0; k < picks.Count; k++)
                {
                    Vector3 q = picks[k].transform.position;
                    int dx = Mathf.Abs(x - Mathf.RoundToInt(q.x));
                    int dz = Mathf.Abs(z - Mathf.RoundToInt(q.z));
                    if (Mathf.Max(dx, dz) < minDist)
                    {
                        far = false;
                        break;
                    }
                }
                if (far)
                    picks.Add(b);
            }
        }
        return picks;
    }

    public static void Clear()
    {
        Active = false;
        pads.Clear();
        KillClearPops();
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

    public static bool MatchesPad(Vector3 worldPos)
    {
        if (!Active || pads.Count == 0) return false;
        int x = Mathf.RoundToInt(worldPos.x);
        int z = Mathf.RoundToInt(worldPos.z);
        Level8PushWall.ToBoard(x, z, out x, out z);
        return OccupiesCell(x, z);
    }

    public static bool OccupiesCell(int x, int z)
    {
        if (!Active || pads.Count == 0) return false;
        for (int i = 0; i < pads.Count; i++)
        {
            if (pads[i].x == x && pads[i].z == z)
                return true;
        }
        return false;
    }

    static void PickLevel8OuterPads()
    {
        pads.Clear();
        pads.Add((-7, -2));
        pads.Add((7, 3));
        pads.Add((2, -7));
    }

    static void PickPadsInside(int min, int max, int count)
    {
        pads.Clear();
        var pool = new List<(int x, int z)>();
        for (int x = min; x <= max; x++)
        {
            for (int z = min; z <= max; z++)
            {
                if (GoldLaneRound.OccupiesCell(x, z) || GoldRecycleFace.OccupiesCell(x, z))
                    continue;
                pool.Add((x, z));
            }
        }
        count = Mathf.Clamp(count, 1, pool.Count);
        for (int n = 0; n < count && pool.Count > 0; n++)
        {
            int pick = Random.Range(0, pool.Count);
            pads.Add(pool[pick]);
            pool.RemoveAt(pick);
        }
    }

    static void PickScatteredPads(int count)
    {
        pads.Clear();
        var pool = new List<(int x, int z)>(100);
        for (int x = GoldLaneRound.MinCoord; x <= GoldLaneRound.MaxCoord; x++)
        {
            for (int z = GoldLaneRound.MinCoord; z <= GoldLaneRound.MaxCoord; z++)
            {
                if (GoldLaneRound.OccupiesCell(x, z))
                    continue;
                if (GoldRecycleFace.OccupiesCell(x, z))
                    continue;
                if (GameUtils.IsLevel7OmniStampCell(x, z))
                    continue;
                pool.Add((x, z));
            }
        }
        count = Mathf.Clamp(count, 1, pool.Count);
        for (int n = 0; n < count && pool.Count > 0; n++)
        {
            int pick = Random.Range(0, pool.Count);
            pads.Add(pool[pick]);
            pool.RemoveAt(pick);
        }
    }

    static void PickPadsFromExistingBoard(int count)
    {
        pads.Clear();
        PlayerController pc = PlayerController.Instance;
        if (pc == null || pc.blocks == null || pc.blocks.Count == 0)
        {
            PickScatteredPads(count);
            return;
        }

        var pool = new List<(int x, int z)>();
        var seen = new HashSet<(int x, int z)>();
        for (int i = 0; i < pc.blocks.Count; i++)
        {
            GameObject b = pc.blocks[i];
            if (b == null) continue;
            Vector3 p = b.transform.position;
            if (Mathf.RoundToInt(p.y) != 0) continue;
            int x = Mathf.RoundToInt(p.x);
            int z = Mathf.RoundToInt(p.z);
            if (!seen.Add((x, z))) continue;
            if (GoldLaneRound.OccupiesCell(x, z)) continue;
            if (GoldRecycleFace.OccupiesCell(x, z)) continue;
            if (GameUtils.IsLevel7OmniStampCell(x, z)) continue;
            pool.Add((x, z));
        }

        if (pool.Count == 0)
        {
            PickScatteredPads(count);
            return;
        }

        count = Mathf.Clamp(count, 1, pool.Count);
        for (int n = 0; n < count; n++)
        {
            int pick = Random.Range(0, pool.Count);
            pads.Add(pool[pick]);
            pool.RemoveAt(pick);
        }
    }

    public static bool IsStamped(GameObject block)
    {
        if (block == null) return false;
        Cube cube = block.GetComponent<Cube>();
        if (cube != null && cube.houseStamped)
            return true;
        Transform root = GameUtils.FindDirectChild(block.transform, FaceRootName);
        return root != null && root.gameObject.activeSelf;
    }

    public static void StampLanded(IList<GameObject> clones)
    {
        if (UsesOpeningHouseStamps)
            return;
        if (!Active || clones == null) return;
        var hits = new List<GameObject>();
        for (int i = 0; i < clones.Count; i++)
        {
            GameObject clone = clones[i];
            if (clone == null) continue;
            if (!MatchesPad(clone.transform.position)) continue;
            Cube cube = clone.GetComponent<Cube>();
            if (cube != null && cube.HasPassiveSkillStamp)
                continue;
            if (cube != null && cube.goldRecycleStamped)
                continue;
            if (cube != null && cube.houseStamped)
            {
                Transform existing = GameUtils.FindDirectChild(clone.transform, FaceRootName);
                if (existing != null && existing.gameObject.activeSelf)
                    continue;
            }
            hits.Add(clone);
        }
        if (hits.Count == 0) return;

        GameUtils.StampWithFlash(hits, () =>
        {
            for (int i = 0; i < hits.Count; i++)
            {
                GameObject b = hits[i];
                if (b == null) continue;
                if (!MatchesPad(b.transform.position)) continue;
                if (PassiveRangeBlastFace.IsStamped(b) || PassiveOmniClearFace.IsStamped(b)) continue;
                ApplyStamp(b.transform);
            }
        });
    }

    static void ApplyStamp(Transform root)
    {
        if (root == null) return;
        Texture2D house = GetHouseTexture();
        Texture2D ring = GetRingTexture();
        if (house == null) return;

        HouseSupplyFacePulse oldPulse = root.GetComponent<HouseSupplyFacePulse>();
        if (oldPulse != null)
            Object.Destroy(oldPulse);
        DestroyNamedChild(root, FaceRootName);
        DestroyNamedChild(root, GlowRootName);

        float span = LocalFaceSpan(root);
        float houseSize = HouseIconSize * span;
        float ringSize = HouseRingSize * span;
        GameUtils.ApplyBlockFaceDecals(root, FaceRootName, house, houseSize, 0.018f);
        ForceDecalScale(root, FaceRootName, houseSize);
        TintHouseFaceInk(root);
        if (ring != null)
        {
            GameUtils.ApplyBlockFaceDecals(root, GlowRootName, ring, ringSize, 0.028f);
            ForceDecalScale(root, GlowRootName, ringSize);
        }
        Cube cube = root.GetComponent<Cube>();
        if (cube != null)
        {
            cube.houseStamped = true;
            cube.goldCoinStamped = false;
        }
        GoldLaneRound.ClearFromBlock(root.gameObject);

        Transform glow = GameUtils.FindDirectChild(root, GlowRootName);
        if (glow != null)
        {
            HouseSupplyFacePulse pulse = glow.GetComponent<HouseSupplyFacePulse>();
            if (pulse == null) pulse = glow.gameObject.AddComponent<HouseSupplyFacePulse>();
            pulse.Bind(glow, ring);
        }
    }

    static void DestroyNamedChild(Transform parent, string name)
    {
        Transform t = GameUtils.FindDirectChild(parent, name);
        if (t == null) return;
        t.name = name + "_old";
        Object.Destroy(t.gameObject);
    }

    static void ForceDecalScale(Transform block, string rootName, float size)
    {
        Transform t = GameUtils.FindDirectChild(block, rootName);
        if (t == null) return;
        for (int i = 0; i < t.childCount; i++)
        {
            Transform face = t.GetChild(i);
            if (face == null) continue;
            face.localScale = new Vector3(size, size, size);
        }
    }

    static float LocalFaceSpan(Transform block)
    {
        Renderer[] rs = GameUtils.GetBlockVisualRenderers(block);
        float max = 0f;
        if (rs != null)
        {
            for (int i = 0; i < rs.Length; i++)
            {
                Renderer r = rs[i];
                if (r == null) continue;
                MeshFilter mf = r.GetComponent<MeshFilter>();
                if (mf == null || mf.sharedMesh == null) continue;
                Vector3 e = mf.sharedMesh.bounds.extents;
                Vector3 lossy = r.transform.lossyScale;
                Vector3 blockLossy = block.lossyScale;
                float world = Mathf.Max(
                    e.x * 2f * Mathf.Abs(lossy.x),
                    e.y * 2f * Mathf.Abs(lossy.y),
                    e.z * 2f * Mathf.Abs(lossy.z));
                float local = world / Mathf.Max(0.001f, Mathf.Abs(blockLossy.x));
                if (local > max)
                    max = local;
            }
        }
        return max > 0.2f ? max : 1f;
    }

    public static void StampExistingBoard()
    {
        PlayerController pc = PlayerController.Instance;
        if (pc == null || pc.blocks == null) return;
        StampLanded(pc.blocks);
    }

    public static bool IsClearPopping(GameObject block)
    {
        return block != null && popping.Contains(block);
    }

    public static bool IsHouseClearBlock(GameObject block)
    {
        return IsStamped(block) || IsClearPopping(block);
    }

    public static void PlayClearPopVisual(IList<GameObject> blocks)
    {
        if (blocks == null) return;
        for (int i = 0; i < blocks.Count; i++)
            TryBeginClearPop(blocks[i]);
    }

    public static void ReturnClearedBlock(GameObject block)
    {
        if (block == null) return;
        if (popping.Contains(block))
        {
            if (readyToPool.Add(block))
                Level9RightPile.NotifyCleared(1);
            return;
        }
        if (popFinished.Remove(block))
        {
            Level9RightPile.NotifyCleared(1);
            PoolCleared(block);
            return;
        }
        Level9RightPile.NotifyCleared(1);
        if (TryBeginClearPop(block))
        {
            if (!popping.Contains(block))
            {
                popFinished.Remove(block);
                PoolCleared(block);
                return;
            }
            readyToPool.Add(block);
            return;
        }
        PoolCleared(block);
    }

    static bool TryBeginClearPop(GameObject block)
    {
        if (block == null || popping.Contains(block)) return false;
        if (!IsStamped(block)) return false;
        popping.Add(block);
        DOTween.Kill(block.transform, ClearPopTweenId);
        block.transform.DOScale(ClearPopScale, ClearPopDuration)
            .SetEase(Ease.OutBack)
            .SetId(ClearPopTweenId)
            .SetUpdate(true)
            .SetTarget(block.transform)
            .OnComplete(() => FinishClearPop(block))
            .OnKill(() => FinishClearPop(block));
        return true;
    }

    static void FinishClearPop(GameObject block)
    {
        if (block != null && !popping.Contains(block))
            return;
        popping.Remove(block);
        if (readyToPool.Remove(block))
        {
            PoolCleared(block);
            return;
        }
        if (block != null)
            popFinished.Add(block);
    }

    static void PoolCleared(GameObject block)
    {
        if (block == null) return;
        popping.Remove(block);
        readyToPool.Remove(block);
        popFinished.Remove(block);
        DOTween.Kill(block.transform, ClearPopTweenId);
        block.transform.localScale = Vector3.one;
        PlayBlockPool.ReturnCube(block);
        if (block.activeSelf)
            block.SetActive(false);
    }

    static void KillClearPops()
    {
        var list = new List<GameObject>(popping);
        list.AddRange(popFinished);
        popping.Clear();
        popFinished.Clear();
        var pool = new HashSet<GameObject>(readyToPool);
        readyToPool.Clear();
        for (int i = 0; i < list.Count; i++)
        {
            GameObject b = list[i];
            if (b == null) continue;
            DOTween.Kill(b.transform, ClearPopTweenId);
            b.transform.localScale = Vector3.one;
            if (pool.Contains(b))
                PlayBlockPool.ReturnCube(b);
        }
    }

    public static void ClearFromBlock(GameObject block)
    {
        if (block == null) return;
        Cube cube = block.GetComponent<Cube>();
        if (cube != null)
            cube.houseStamped = false;
        HouseSupplyFacePulse pulse = block.GetComponent<HouseSupplyFacePulse>();
        if (pulse != null)
            Object.Destroy(pulse);
        Transform glowPulse = GameUtils.FindDirectChild(block.transform, GlowRootName);
        if (glowPulse != null)
        {
            HouseSupplyFacePulse gp = glowPulse.GetComponent<HouseSupplyFacePulse>();
            if (gp != null)
                Object.Destroy(gp);
        }
        Transform root = GameUtils.FindDirectChild(block.transform, FaceRootName);
        if (root != null)
            root.gameObject.SetActive(false);
        Transform glow = GameUtils.FindDirectChild(block.transform, GlowRootName);
        if (glow != null)
            glow.gameObject.SetActive(false);
    }

    public static void ConsumeStamped(IList<GameObject> blocks)
    {
        if (blocks == null) return;
        for (int i = 0; i < blocks.Count; i++)
        {
            GameObject b = blocks[i];
            if (b == null) continue;
            Cube cube = b.GetComponent<Cube>();
            if (cube != null && cube.houseStamped)
                cube.houseStamped = false;
        }
    }

    public static Vector3 HudFlyWorld(GameObject block)
    {
        if (block == null) return Vector3.zero;
        Camera cam = Camera.main;
        Vector3 camPos = cam != null ? cam.transform.position : Vector3.zero;
        Transform house = block.transform.Find(FaceRootName);
        if (house != null && house.gameObject.activeInHierarchy)
        {
            Vector3 best = house.position;
            float bestD = float.MaxValue;
            bool any = false;
            for (int i = 0; i < house.childCount; i++)
            {
                Transform c = house.GetChild(i);
                if (c == null || !c.gameObject.activeSelf) continue;
                float d = (c.position - camPos).sqrMagnitude;
                if (!any || d < bestD)
                {
                    bestD = d;
                    best = c.position;
                    any = true;
                }
            }
            if (any) return best;
        }
        return GoldLaneRound.HudFlyWorld(block);
    }

    public static Sprite GetHouseSprite()
    {
        Texture2D tex = GetUiTexture();
        if (tex == null) return null;
        if (s_uiSprite != null && s_uiSprite.texture == tex)
            return s_uiSprite;
        if (s_uiSprite != null)
            Object.Destroy(s_uiSprite);
        s_uiSprite = Sprite.Create(tex, new Rect(0f, 0f, tex.width, tex.height), new Vector2(0.5f, 0.5f), 100f);
        s_uiSprite.name = "HouseSupplyUiIcon_v" + IconVersion;
        return s_uiSprite;
    }

    public static void Prewarm()
    {
        GetHouseSprite();
        GetHouseFaceSprite();
        GetRingTexture();
    }

    public static IEnumerator CoPrewarm()
    {
        GetHouseSprite();
        GetHouseFaceSprite();
        GetRingTexture();
        yield break;
    }

    public static Sprite GetHouseFaceSprite()
    {
        Texture2D tex = GetHouseTexture();
        if (tex == null) return null;
        if (s_faceSprite != null && s_faceSprite.texture == tex)
            return s_faceSprite;
        if (s_faceSprite != null)
            Object.Destroy(s_faceSprite);
        s_faceSprite = Sprite.Create(tex, new Rect(0f, 0f, tex.width, tex.height), new Vector2(0.5f, 0.5f), 100f);
        s_faceSprite.name = "HouseSupplyFaceIcon_v" + IconVersion;
        return s_faceSprite;
    }

    public static Texture2D GetHouseTexture()
    {
        if (s_tex != null)
            return s_tex;

        Texture2D src = Resources.Load<Texture2D>(FaceResource);
        if (src == null)
            src = Resources.Load<Texture2D>(IconResource);
        if (src == null)
        {
            Debug.LogWarning("[HouseSupplyPad] 找不到贴图 Resources/" + FaceResource);
            return null;
        }

        src.wrapMode = TextureWrapMode.Clamp;
        src.filterMode = FilterMode.Bilinear;
        s_tex = src;
        return s_tex;
    }

    static void TintHouseFaceInk(Transform blockRoot)
    {
        Transform face = GameUtils.FindDirectChild(blockRoot, FaceRootName);
        if (face == null) return;
        MeshRenderer[] mrs = face.GetComponentsInChildren<MeshRenderer>(true);
        for (int i = 0; i < mrs.Length; i++)
        {
            Material m = mrs[i] != null ? mrs[i].sharedMaterial : null;
            if (m == null) continue;
            if (m.HasProperty("_Color")) m.SetColor("_Color", Color.white);
            if (m.HasProperty("_BaseColor")) m.SetColor("_BaseColor", Color.white);
            m.color = Color.white;
        }
    }

    static Texture2D GetUiTexture()
    {
        if (s_uiTex != null)
            return s_uiTex;
        Texture2D src = Resources.Load<Texture2D>(IconResource);
        if (src == null)
        {
            Debug.LogWarning("[HouseSupplyPad] 找不到 UI 贴图 Resources/" + IconResource);
            return null;
        }
        src.wrapMode = TextureWrapMode.Clamp;
        src.filterMode = FilterMode.Bilinear;
        s_uiTex = src;
        return s_uiTex;
    }

    static Texture2D GetRingTexture()
    {
        if (s_ringTex != null)
            return s_ringTex;
        const int px = 256;
        s_ringTex = new Texture2D(px, px, TextureFormat.RGBA32, false)
        {
            name = "HouseSupplyRing_v1",
            wrapMode = TextureWrapMode.Clamp,
            filterMode = FilterMode.Bilinear
        };
        Color32[] cols = new Color32[px * px];
        for (int y = 0; y < px; y++)
        {
            float v = (y + 0.5f) / px;
            for (int x = 0; x < px; x++)
            {
                float u = (x + 0.5f) / px;
                float dx = u - 0.5f;
                float dy = v - 0.5f;
                float d = Mathf.Sqrt(dx * dx + dy * dy);
                const float mid = 0.40f;
                float dist = Mathf.Abs(d - mid);
                if (d > 0.50f || d < 0.24f)
                {
                    cols[y * px + x] = new Color32(0, 0, 0, 0);
                    continue;
                }
                float stroke = 1f - Smooth01(dist / 0.028f);
                float halo = 1f - Smooth01(dist / 0.11f);
                float a = Mathf.Max(stroke, halo * 0.55f);
                if (a < 0.02f)
                    cols[y * px + x] = new Color32(0, 0, 0, 0);
                else
                {
                    byte b = (byte)Mathf.Clamp(Mathf.RoundToInt(a * 255f), 0, 255);
                    cols[y * px + x] = new Color32(b, b, b, b);
                }
            }
        }
        s_ringTex.SetPixels32(cols);
        s_ringTex.Apply(false, false);
        return s_ringTex;
    }

    static float Smooth01(float t)
    {
        t = Mathf.Clamp01(t);
        return t * t * (3f - 2f * t);
    }

    static Mesh GetQuadMesh()
    {
        if (s_quad != null) return s_quad;
        s_quad = new Mesh { name = "HouseSupplyQuad" };
        s_quad.vertices = new[]
        {
            new Vector3(-0.5f, -0.5f, 0f),
            new Vector3(0.5f, -0.5f, 0f),
            new Vector3(-0.5f, 0.5f, 0f),
            new Vector3(0.5f, 0.5f, 0f)
        };
        s_quad.uv = new[]
        {
            new Vector2(0f, 0f),
            new Vector2(1f, 0f),
            new Vector2(0f, 1f),
            new Vector2(1f, 1f)
        };
        s_quad.triangles = new[] { 0, 2, 1, 2, 3, 1 };
        s_quad.RecalculateNormals();
        s_quad.RecalculateBounds();
        return s_quad;
    }

    static void SpawnFloor()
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
        Sprite sprite = GetHouseFaceSprite();
        Texture2D ring = GetRingTexture();
        if (sprite == null) return;
        for (int i = 0; i < pads.Count; i++)
        {
            Vector3 pos = new Vector3(pads[i].x + CellCenterOffset, FloorDecalY(), pads[i].z + CellCenterOffset);
            if (ring != null)
            {
                var ringGo = new GameObject("HouseRing");
                ringGo.layer = layer;
                ringGo.transform.SetParent(s_floorRoot, false);
                ringGo.transform.position = pos + Vector3.up * (IconLift - 0.004f);
                ringGo.transform.rotation = Quaternion.Euler(90f, 0f, 0f);
                ringGo.transform.localScale = new Vector3(HouseRingSize, HouseRingSize, 1f);
                var mf = ringGo.AddComponent<MeshFilter>();
                mf.sharedMesh = GetQuadMesh();
                var mr = ringGo.AddComponent<MeshRenderer>();
                mr.sharedMaterial = CubeParticleBurstFx.MakeBloomStampMat(ring);
                mr.shadowCastingMode = ShadowCastingMode.Off;
                mr.receiveShadows = false;
                mr.sortingOrder = 119;
                ringGo.AddComponent<HouseSupplyFloorPulse>().Bind(mr);
            }

            var icon = new GameObject("HouseIcon");
            icon.layer = layer;
            icon.transform.SetParent(s_floorRoot, false);
            icon.transform.position = pos + Vector3.up * IconLift;
            icon.transform.rotation = Quaternion.Euler(90f, 0f, 0f);
            float w = sprite.rect.width / Mathf.Max(1f, sprite.pixelsPerUnit);
            float s = HouseIconSize / Mathf.Max(0.01f, w);
            icon.transform.localScale = new Vector3(s, s, s);
            var sr = icon.AddComponent<SpriteRenderer>();
            sr.sprite = sprite;
            sr.color = Color.white;
            sr.sortingOrder = 120;
            sr.shadowCastingMode = ShadowCastingMode.Off;
            sr.receiveShadows = false;
        }
    }
}

public sealed class HouseSupplyFacePulse : MonoBehaviour
{
    static readonly Color RingGreen = new Color(0.04f, 1f, 0.12f, 1f);
    const float PeakLum = 22f;
    const float DimLum = 4.2f;

    readonly List<MeshRenderer> rings = new List<MeshRenderer>(8);
    readonly List<Transform> faces = new List<Transform>(8);
    readonly List<Vector3> baseScale = new List<Vector3>(8);
    Material glowMat;

    Color tint = RingGreen;
    bool scalePulse = true;

    public void Bind(Transform glowRoot, Texture ringTex)
    {
        Bind(glowRoot, ringTex, RingGreen, true);
    }

    public void Bind(Transform glowRoot, Texture ringTex, Color color)
    {
        Bind(glowRoot, ringTex, color, true);
    }

    public void Bind(Transform glowRoot, Texture ringTex, Color color, bool pulseScale)
    {
        tint = color;
        scalePulse = pulseScale;
        rings.Clear();
        faces.Clear();
        baseScale.Clear();
        if (glowMat != null)
        {
            Destroy(glowMat);
            glowMat = null;
        }
        if (glowRoot == null || ringTex == null) return;

        glowMat = CubeParticleBurstFx.MakeBloomStampMat(ringTex);
        ApplyRingColor(glowMat, tint, DimLum);
        glowRoot.GetComponentsInChildren(true, rings);
        for (int i = 0; i < rings.Count; i++)
        {
            MeshRenderer mr = rings[i];
            if (mr == null) continue;
            mr.sharedMaterial = glowMat;
            mr.enabled = true;
            mr.shadowCastingMode = ShadowCastingMode.Off;
            mr.receiveShadows = false;
        }
        for (int i = 0; i < glowRoot.childCount; i++)
        {
            Transform face = glowRoot.GetChild(i);
            if (face == null) continue;
            faces.Add(face);
            baseScale.Add(face.localScale);
        }
    }

    void OnDestroy()
    {
        if (glowMat != null)
        {
            Destroy(glowMat);
            glowMat = null;
        }
    }

    void LateUpdate()
    {
        if (glowMat == null) return;

        float breath = 0.5f + 0.5f * Mathf.Sin(Time.unscaledTime * 2.4f);
        float flash = breath * breath;

        Color c = tint;
        float targetLum = Mathf.Lerp(DimLum, PeakLum, flash);
        ApplyRingColor(glowMat, c, targetLum);

        if (!scalePulse) return;
        float s = 0.94f + 0.10f * breath;
        for (int i = 0; i < faces.Count; i++)
        {
            if (faces[i] == null) continue;
            faces[i].localScale = baseScale[i] * s;
        }
    }

    static void ApplyRingColor(Material mat, Color c, float targetLum)
    {
        if (mat == null) return;
        c.a = 1f;
        float lum = 0.2126f * c.r + 0.7152f * c.g + 0.0722f * c.b;
        if (lum < 0.04f) lum = 0.04f;
        float scale = targetLum / lum;
        c.r *= scale;
        c.g *= scale;
        c.b *= scale;
        mat.SetColor("_Color", c);
        if (mat.HasProperty("_BaseColor")) mat.SetColor("_BaseColor", c);
        mat.color = c;
    }
}

public sealed class HouseSupplyFloorPulse : MonoBehaviour
{
    static readonly Color RingGreen = new Color(0.04f, 1f, 0.12f, 1f);
    const float PeakLum = 22f;
    const float DimLum = 4.2f;

    MeshRenderer ring;
    Material glowMat;
    Vector3 baseScale = Vector3.one;

    public void Bind(MeshRenderer mr)
    {
        ring = mr;
        if (ring == null) return;
        glowMat = ring.sharedMaterial;
        baseScale = transform.localScale;
    }

    void LateUpdate()
    {
        if (glowMat == null) return;
        float breath = 0.5f + 0.5f * Mathf.Sin(Time.unscaledTime * 2.4f);
        float flash = breath * breath;
        Color c = RingGreen;
        c.a = 1f;
        float targetLum = Mathf.Lerp(DimLum, PeakLum, flash);
        float lum = 0.2126f * c.r + 0.7152f * c.g + 0.0722f * c.b;
        if (lum < 0.04f) lum = 0.04f;
        float scale = targetLum / lum;
        c.r *= scale;
        c.g *= scale;
        c.b *= scale;
        glowMat.SetColor("_Color", c);
        if (glowMat.HasProperty("_BaseColor")) glowMat.SetColor("_BaseColor", c);
        glowMat.color = c;
        transform.localScale = baseScale * (0.94f + 0.10f * breath);
    }
}
