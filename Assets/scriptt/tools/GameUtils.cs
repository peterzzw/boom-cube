using UnityEngine;
using UnityEngine.Rendering;
using System.Collections;
using System.Linq;
using System.Collections.Generic;
using System.Threading.Tasks;
using DG.Tweening;
public class BlockSpawnData
{
    public Vector3Int pos;

    public BlockColorType color;
}
public static class GameUtils
{
    public const string Chapter1Level3BlockVisualNodeName = "Cube0";
    public const string Chapter1BlockVisualNodeName = "Cube1";
    public const string Chapter2BlockVisualNodeName = "Cube2";
    /// <summary>无限模式方块预制体根名（独立池，与 Cube 无关）。</summary>
    public const string EndlessBlockPrefabName = "Cubewu";
    public const string EndlessScheme1SubVisualName = "c1";
    public const string EndlessScheme2SubVisualName = "c2";
    public const string EndlessScheme3SubVisualName = "c3";
    private const string LegacyBlockVisualNodeName = "boom-temp";
    private static readonly string[] BoomVisualNodeNames = { "boom", "boom1" };
    private static readonly string[] AllBlockVisualNodeNames =
    {
        Chapter1Level3BlockVisualNodeName,
        Chapter1BlockVisualNodeName,
        Chapter2BlockVisualNodeName,
        LegacyBlockVisualNodeName
    };
    private static readonly string[] EndlessSchemeSubVisualNames =
    {
        EndlessScheme1SubVisualName,
        EndlessScheme2SubVisualName,
        EndlessScheme3SubVisualName
    };

    /// <summary>
    /// 关卡：第一/二/三章都用 Cube1。第二章场景先跟第三章对齐。
    /// 无限模式不走此属性（固定 Cubewu/c2）。
    /// </summary>
    public static string BlockVisualNodeName
    {
        get
        {
            return Chapter1BlockVisualNodeName;
        }
    }

    public static string GetBlockVisualNodeName() => BlockVisualNodeName;

    /// <summary>无限模式：Cubewu 下只亮 c2。</summary>
    public static bool UsesCubewuC2Visual => EndlessMode.Active;

    /// <summary>无限模式外观固定用 Cubewu/c2；切方案只改统一色，不换节点。</summary>
    public static string GetEndlessSchemeSubVisualName()
    {
        return EndlessScheme2SubVisualName;
    }

    /// <summary>不可消除障碍外观（已改为与无限模式相同：黑身 + 禁止符贴图）。</summary>
    public const string IndestructibleVisualNodeName = "an";
    static readonly Color IndestructibleBodyColor = Color.black;
    const string FaceDigitChildName = "FaceDigit";
    static int s_indestructibleLookDepth;
    const int Level3IndestructibleCount = 4;

    public static bool IsIndestructible(GameObject block)
    {
        if (block == null) return false;
        Cube cube = block.GetComponent<Cube>();
        return cube != null && cube.isIndestructible;
    }

    public static bool IsIndestructible(Transform blockRoot)
    {
        return blockRoot != null && IsIndestructible(blockRoot.gameObject);
    }

    public static bool IsClearHpBlock(GameObject block)
    {
        if (block == null) return false;
        if (EndlessSpecialBlocks.IsActiveHpBlock(block)) return true;
        Cube cube = block.GetComponent<Cube>();
        return cube != null && cube.clearHitsLeft > 1;
    }

    public static bool IsClearHpBlock(Transform blockRoot)
    {
        return blockRoot != null && IsClearHpBlock(blockRoot.gameObject);
    }

    /// <summary>技能/链式消除不能炸掉：永久障碍或扣血数字块。</summary>
    public static bool ResistsClear(GameObject block)
    {
        return IsIndestructible(block) || IsClearHpBlock(block);
    }

    /// <summary>HUD 大数：≥1000 显示为 1.00K（两位小数）。</summary>
    public static string FormatHudK(int n)
    {
        if (n < 1000)
            return n.ToString();
        return (n / 1000f).ToString("0.00", System.Globalization.CultureInfo.InvariantCulture) + "K";
    }

    /// <summary>合并数字块消除/爆炸时，该块得分与金币按面值倍数；无数字为 1。</summary>
    public static int GetClearValueMultiplier(GameObject block)
    {
        if (block == null) return 1;
        Cube cube = block.GetComponent<Cube>();
        if (cube != null && cube.faceDigit >= 1)
            return cube.faceDigit;
        return 1;
    }

    /// <summary>把一块的总分拆成 copies 份，合计等于 amount。copies≤1 时原样返回。</summary>
    public static void SplitAmountByCopies(int amount, int copies, List<int> dest)
    {
        if (dest == null || amount <= 0)
            return;
        copies = Mathf.Max(1, copies);
        if (copies == 1)
        {
            dest.Add(amount);
            return;
        }

        int part = amount / copies;
        int remain = amount % copies;
        for (int i = 0; i < copies; i++)
        {
            int s = part + (i < remain ? 1 : 0);
            if (s > 0)
                dest.Add(s);
        }
    }

    /// <summary>金币贴面块：消除只飞金币，不计分数。只认标记，不看对象池里藏着的旧节点。</summary>
    public static bool IsGoldClearBlock(GameObject block)
    {
        return GoldLaneRound.IsStamped(block);
    }

    /// <summary>单块可飞向得分栏的分数；金币块为 0。</summary>
    public static int GetBlockClearScore(GameObject block)
    {
        if (block == null || IsGoldClearBlock(block)) return 0;
        return GetClearValueMultiplier(block);
    }

    /// <summary>这一次清掉的块数（含金币，不含空引用）。</summary>
    public static int CountClearBlocks(IList<GameObject> list)
    {
        if (list == null)
            return 0;
        int n = 0;
        for (int i = 0; i < list.Count; i++)
        {
            if (list[i] != null)
                n++;
        }
        return n;
    }

    /// <summary>这一次真正计分的块数（金币为 0，不定档）。</summary>
    public static int CountScoringBlocks(IList<GameObject> list)
    {
        if (list == null)
            return 0;
        int n = 0;
        for (int i = 0; i < list.Count; i++)
        {
            if (GetBlockClearScore(list[i]) > 0)
                n++;
        }
        return n;
    }

    /// <summary>每满 10 个一块：1–10 → ×1，11–20 → ×2，21–30 → ×3，31 块起 → ×4。金币不抬档。</summary>
    public const int MaxClearCountMultiplier = 4;

    public static int ClearCountMultiplier(int scoringCount)
    {
        if (scoringCount <= 0)
            return 1;
        int tier = (scoringCount - 1) / 10;
        return Mathf.Min(MaxClearCountMultiplier, tier + 1);
    }

    /// <summary>按这次计分块数定档，所有计分块共用该倍数。金币不计分、不抬档。</summary>
    public static int SumClearCountScore(IList<GameObject> list)
    {
        int n = CountScoringBlocks(list);
        int mult = ClearCountMultiplier(n);
        if (list == null || n <= 0)
            return 0;
        int sum = 0;
        for (int i = 0; i < list.Count; i++)
            sum += GetBlockClearScore(list[i]);
        return sum * mult;
    }

    /// <summary>把整次消除的基础分按各块面值加权；金币块不参与。</summary>
    public static int ApplyDigitScoreScale(IList<GameObject> list, int baseScore)
    {
        if (baseScore <= 0 || list == null || list.Count == 0)
            return 0;
        int sum = 0;
        int n = 0;
        for (int i = 0; i < list.Count; i++)
        {
            GameObject b = list[i];
            if (b == null || IsGoldClearBlock(b)) continue;
            n++;
            sum += GetClearValueMultiplier(b);
        }
        if (n <= 0)
            return 0;
        if (sum == n)
            return baseScore;
        return Mathf.Max(1, Mathf.RoundToInt(baseScore * (sum / (float)n)));
    }

    /// <summary>把总分按面值分到各块；金币为 0，合计等于 total。</summary>
    public static List<int> BuildPerBlockClearScores(IList<GameObject> list, int total)
    {
        int n = list != null ? list.Count : 0;
        var scores = new List<int>(n);
        if (n == 0)
            return scores;

        var weights = new int[n];
        int weightSum = 0;
        for (int i = 0; i < n; i++)
        {
            GameObject b = list[i];
            int w = GetBlockClearScore(b);
            weights[i] = w;
            weightSum += w;
        }

        if (total <= 0 || weightSum <= 0)
        {
            for (int i = 0; i < n; i++)
                scores.Add(0);
            return scores;
        }

        int given = 0;
        for (int i = 0; i < n; i++)
        {
            int w = weights[i];
            if (w <= 0)
            {
                scores.Add(0);
                continue;
            }
            int s = total * w / weightSum;
            scores.Add(s);
            given += s;
        }

        int remain = total - given;
        for (int i = 0; i < n && remain > 0; i++)
        {
            if (weights[i] <= 0) continue;
            scores[i]++;
            remain--;
        }
        return scores;
    }

    /// <summary>不参与悬空下落：关卡静态障碍，或无限模式方案3不可消块。数字块（方案4）与普通块相同，会下落。</summary>
    public static bool ShouldIgnoreGravity(GameObject block)
    {
        if (IsIndestructible(block)) return true;
        return EndlessSpecialBlocks.IsActiveScheme3Obstacle(block);
    }

    /// <summary>第 3 关：从初始块里挑若干个标成不可消除静态障碍。</summary>
    public static void MarkRandomIndestructibleBlocks(IList<GameObject> blocks, int count = Level3IndestructibleCount)
    {
        if (blocks == null || count <= 0) return;
        var candidates = new List<GameObject>();
        for (int i = 0; i < blocks.Count; i++)
        {
            GameObject b = blocks[i];
            if (b == null || IsIndestructible(b)) continue;
            candidates.Add(b);
        }
        if (candidates.Count == 0) return;

        // 优先底层，当障碍更明显
        candidates.Sort((a, b) =>
            a.transform.position.y.CompareTo(b.transform.position.y));
        int poolSize = Mathf.Max(count, Mathf.Min(candidates.Count, candidates.Count / 2 + count));
        poolSize = Mathf.Min(poolSize, candidates.Count);
        var pool = candidates.GetRange(0, poolSize);

        int n = Mathf.Min(count, pool.Count);
        for (int i = 0; i < n; i++)
        {
            int idx = Random.Range(0, pool.Count);
            SetIndestructible(pool[idx], true);
            pool.RemoveAt(idx);
        }
    }

    /// <summary>
    /// 第二章二/三节：从已有盘面挑少量不可消块。避开落位和近满行/列，免得把「差 1 就能消」锁死。
    /// </summary>
    public static void MarkChapter2IndestructibleBlocks(IList<GameObject> blocks, int count)
    {
        if (blocks == null || count <= 0) return;

        int CountLineX(int y, int z)
        {
            var seen = new HashSet<int>();
            for (int i = 0; i < blocks.Count; i++)
            {
                GameObject b = blocks[i];
                if (b == null) continue;
                Vector3 p = b.transform.position;
                if (Mathf.RoundToInt(p.y) != y || Mathf.RoundToInt(p.z) != z) continue;
                seen.Add(Mathf.RoundToInt(p.x));
            }
            return seen.Count;
        }

        int CountLineZ(int x, int y)
        {
            var seen = new HashSet<int>();
            for (int i = 0; i < blocks.Count; i++)
            {
                GameObject b = blocks[i];
                if (b == null) continue;
                Vector3 p = b.transform.position;
                if (Mathf.RoundToInt(p.x) != x || Mathf.RoundToInt(p.y) != y) continue;
                seen.Add(Mathf.RoundToInt(p.z));
            }
            return seen.Count;
        }

        bool OnReservedPad(int x, int z)
        {
            Level8PushWall.ToBoard(x, z, out int bx, out int bz);
            return HouseSupplyPad.OccupiesCell(bx, bz)
                || GoldRecycleFace.OccupiesCell(bx, bz)
                || GoldLaneRound.OccupiesCell(bx, bz);
        }

        var candidates = new List<GameObject>();
        for (int i = 0; i < blocks.Count; i++)
        {
            GameObject b = blocks[i];
            if (b == null || IsIndestructible(b)) continue;
            Vector3 p = b.transform.position;
            int x = Mathf.RoundToInt(p.x);
            int y = Mathf.RoundToInt(p.y);
            int z = Mathf.RoundToInt(p.z);
            if (y > 0) continue;
            if (OnReservedPad(x, z)) continue;
            if (CountLineX(y, z) >= 7 || CountLineZ(x, y) >= 7) continue;
            candidates.Add(b);
        }

        if (candidates.Count < count)
        {
            for (int i = 0; i < blocks.Count; i++)
            {
                GameObject b = blocks[i];
                if (b == null || IsIndestructible(b) || candidates.Contains(b)) continue;
                Vector3 p = b.transform.position;
                int x = Mathf.RoundToInt(p.x);
                int z = Mathf.RoundToInt(p.z);
                if (OnReservedPad(x, z)) continue;
                candidates.Add(b);
            }
        }

        if (candidates.Count == 0) return;
        candidates.Sort((a, b) =>
            a.transform.position.y.CompareTo(b.transform.position.y));

        var usedX = new HashSet<int>();
        var usedZ = new HashSet<int>();
        int marked = 0;
        var remain = new List<GameObject>(candidates);
        var rejected = new List<GameObject>();

        void TryPick(List<GameObject> source, bool requireSpread)
        {
            while (source.Count > 0 && marked < count)
            {
                int idx = Random.Range(0, source.Count);
                GameObject b = source[idx];
                source.RemoveAt(idx);
                if (b == null) continue;
                int x = Mathf.RoundToInt(b.transform.position.x);
                int z = Mathf.RoundToInt(b.transform.position.z);
                if (requireSpread && (usedX.Contains(x) || usedZ.Contains(z)))
                {
                    rejected.Add(b);
                    continue;
                }
                SetIndestructible(b, true);
                usedX.Add(x);
                usedZ.Add(z);
                marked++;
            }
        }

        TryPick(remain, true);
        if (marked < count)
        {
            rejected.AddRange(remain);
            TryPick(rejected, false);
        }
    }

    public static void SetIndestructible(GameObject block, bool on)
    {
        if (block == null) return;
        Cube cube = block.GetComponent<Cube>();
        if (cube == null)
            cube = block.AddComponent<Cube>();
        cube.isIndestructible = on;
        if (on)
            ApplyIndestructibleVisual(block);
        else
            ClearIndestructibleVisual(block);
    }

    public static void ClearIndestructibleState(GameObject block)
    {
        if (block == null) return;
        Cube cube = block.GetComponent<Cube>();
        if (cube != null)
            cube.isIndestructible = false;
        ClearIndestructibleVisual(block);
    }

    /// <summary>不可消除：与无限模式方案3相同——正常外观节点、黑身、四面禁止符。</summary>
    public static void ApplyIndestructibleVisual(GameObject block)
    {
        ApplyEndlessStyleIndestructibleLook(block);
    }

    /// <summary>无限模式方案3 / 第 3 关静态障碍共用外观。</summary>
    public static void ApplyEndlessStyleIndestructibleLook(GameObject block)
    {
        if (block == null) return;
        if (s_indestructibleLookDepth > 0) return;
        s_indestructibleLookDepth++;
        try
        {
            Transform root = block.transform;
            ShowBlockVisual(root);

            ForceSetSpecialBlockBodyColor(root, IndestructibleBodyColor);
            BlockFaceDigit.ApplyIndestructibleIcon(block);
        }
        finally
        {
            s_indestructibleLookDepth--;
        }
    }

    static void ClearIndestructibleVisual(GameObject block)
    {
        if (block == null) return;
        Cube cube = block.GetComponent<Cube>();
        if (cube != null)
            cube.indestructibleRestoreMat = null;
        BlockFaceDigit.Clear(block);
        if (!IsIndestructible(block))
        {
            ShowBlockVisual(block.transform);
            ForceSetBlockVisualColor(block.transform, GetActivePlayColor(), ForceGrayBlocks ? -1f : 0f);
        }
    }

    public static void StampChapter2ClearHpPresets()
    {
        if (!ChapterUtil.UsesClearHpPresets)
            return;
        PlayerController pc = PlayerController.Instance;
        if (pc == null)
            return;
        if (HasClearHpPresets(pc))
            return;

        ChapterUtil.GetClearHpPreset(out int count, out int height, out int hpMin, out int hpMax);
        if (count <= 0)
            return;

        CollectChapter2PresetCells(out List<(int x, int z)> interior, out List<(int x, int z)> edges, out List<(int x, int z)> corners);
        ShufflePairs(interior);
        var used = new HashSet<(int x, int z)>();
        PlaceChapter2Stacks(pc, interior, count, height, used, true, true, hpMin, hpMax);
        if (used.Count < count)
            PlaceChapter2Stacks(pc, interior, count, height, used, false, true, hpMin, hpMax);
        if (used.Count < count)
        {
            var rim = new List<(int x, int z)>(edges.Count + corners.Count);
            rim.AddRange(edges);
            rim.AddRange(corners);
            ShufflePairs(rim);
            PlaceChapter2Stacks(pc, rim, count, height, used, false, true, hpMin, hpMax);
        }
    }

    public static void StampChapter2IndestructiblePresets()
    {
        if (!ChapterUtil.UsesIndestructiblePresets)
            return;
        PlayerController pc = PlayerController.Instance;
        if (pc == null)
            return;
        if (HasIndestructiblePresets(pc))
            return;

        ChapterUtil.GetIndestructiblePreset(out int count, out int height, out int landingCols);
        if (count <= 0)
            return;

        CollectChapter2PresetCells(out List<(int x, int z)> interior, out List<(int x, int z)> edges, out List<(int x, int z)> corners);
        ShufflePairs(interior);
        ShufflePairs(edges);
        ShufflePairs(corners);

        var used = new HashSet<(int x, int z)>();
        int landingWant = Mathf.Clamp(landingCols, 0, count);
        bool preferCorner = RoguelikeMap.PendingId < 4;

        if (landingWant >= 2)
        {
            PlaceChapter2Stacks(pc, corners, 1, height, used, true, false, 0, 0);
            PlaceChapter2Stacks(pc, edges, used.Count + 1, height, used, true, false, 0, 0);
            if (used.Count < landingWant)
            {
                var rim = new List<(int x, int z)>(corners.Count + edges.Count);
                rim.AddRange(corners);
                rim.AddRange(edges);
                ShufflePairs(rim);
                PlaceChapter2Stacks(pc, rim, landingWant, height, used, false, false, 0, 0);
            }
        }
        else if (landingWant == 1)
        {
            var first = preferCorner ? corners : edges;
            var second = preferCorner ? edges : corners;
            PlaceChapter2Stacks(pc, first, 1, height, used, true, false, 0, 0);
            if (used.Count < 1)
                PlaceChapter2Stacks(pc, second, 1, height, used, true, false, 0, 0);
        }

        if (used.Count < count)
            PlaceChapter2Stacks(pc, interior, count, height, used, true, false, 0, 0);
        if (used.Count < count)
        {
            var leftover = new List<(int x, int z)>(interior.Count + edges.Count + corners.Count);
            leftover.AddRange(interior);
            leftover.AddRange(edges);
            leftover.AddRange(corners);
            ShufflePairs(leftover);
            PlaceChapter2Stacks(pc, leftover, count, height, used, false, false, 0, 0);
        }
    }

    static readonly int[] Chapter2PassiveBlastCounts = { 8, 6, 5, 4, 3 };

    /// <summary>前五节：第一层多铺被动爆炸块（范围/方位），按小节递减。第一节单独铺满可串爆。</summary>
    public static void StampChapter2PassiveBlastPresets()
    {
        if (!ChapterUtil.UsesClearHpPresets)
            return;
        int node = RoguelikeMap.PendingId;
        if (node < 0 || node >= Chapter2PassiveBlastCounts.Length)
            return;
        PlayerController pc = PlayerController.Instance;
        if (pc == null)
            return;

        if (node == 0)
        {
            StampChapter2Section1Passives(pc);
            return;
        }

        int total = Chapter2PassiveBlastCounts[node];
        int rangeWant = (total + 1) / 2;
        int omniWant = total - rangeWant;
        CollectChapter2PresetCells(out List<(int x, int z)> interior, out List<(int x, int z)> edges, out List<(int x, int z)> corners);
        ShufflePairs(interior);
        var used = new HashSet<(int x, int z)>();
        PlaceChapter2PassiveBlasts(pc, interior, rangeWant, true, used);
        PlaceChapter2PassiveBlasts(pc, interior, omniWant, false, used);
        if (used.Count < total)
        {
            var rim = new List<(int x, int z)>(edges.Count + corners.Count);
            rim.AddRange(edges);
            rim.AddRange(corners);
            ShufflePairs(rim);
            PlaceChapter2PassiveBlasts(pc, rim, rangeWant, true, used);
            PlaceChapter2PassiveBlasts(pc, rim, omniWant, false, used);
        }
    }

    static void PlaceChapter2PassiveBlasts(
        PlayerController pc,
        List<(int x, int z)> cells,
        int want,
        bool rangeBlast,
        HashSet<(int x, int z)> used)
    {
        if (pc == null || cells == null || used == null || want <= 0)
            return;
        int have = 0;
        for (int i = 0; i < pc.blocks.Count; i++)
        {
            GameObject b = pc.blocks[i];
            if (b == null)
                continue;
            if (rangeBlast ? PassiveRangeBlastFace.IsStamped(b) : PassiveOmniClearFace.IsStamped(b))
                have++;
        }
        if (have >= want)
            return;

        var usedX = new HashSet<int>();
        var usedZ = new HashSet<int>();
        foreach (var cell in used)
        {
            usedX.Add(cell.x);
            usedZ.Add(cell.z);
        }

        for (int i = 0; i < cells.Count && have < want; i++)
        {
            int x = cells[i].x;
            int z = cells[i].z;
            if (used.Contains((x, z)) || usedX.Contains(x) || usedZ.Contains(z))
                continue;
            if (IsCenterSpawnColumn(x, z))
                continue;
            if (IsClearHpCellBlocked(x, z, null))
                continue;
            if (ColumnHasReservedStamp(pc, x, z))
                continue;
            if (FindSettledAt(pc, x, 0, z) != null)
                continue;
            if (WouldFillLine(pc, x, 0, z))
                continue;
            GameObject b = pc.PlaceSettledBlock(new Vector3(x, 0, z), PickUnifiedStartBoardColor());
            if (b == null)
                continue;
            if (rangeBlast)
                PassiveRangeBlastFace.ApplyToBlocks(new[] { b });
            else
                PassiveOmniClearFace.ApplyToBlocks(new[] { b });
            used.Add((x, z));
            usedX.Add(x);
            usedZ.Add(z);
            have++;
        }
    }

    /// <summary>第二章肉鸽：第一节贴地铺满便于一消串爆；2–5 节带缺口贴地线；其后仍只悬空 3–5 个。</summary>
    public static void StampChapter2OrdinaryFloaters()
    {
        if (!ChapterUtil.UsesClearHpPresets)
            return;
        PlayerController pc = PlayerController.Instance;
        if (pc == null)
            return;

        if (RoguelikeMap.PendingId == 0)
            StampChapter2Section1Ordinary(pc);
        else if (RoguelikeMap.PendingId < 5)
            StampChapter2EasyOrdinary(pc);
        else
            StampChapter2TokenFloaters(pc);
    }

    /// <summary>第一节：每行每列至少一颗范围爆炸，开局消任意一行就能引爆。</summary>
    static void StampChapter2Section1Passives(PlayerController pc)
    {
        if (pc == null)
            return;
        int min = Chapter2RunUpgrades.BoardMin;
        int max = Chapter2RunUpgrades.BoardMax;
        var used = new HashSet<(int x, int z)>();
        var usedX = new HashSet<int>();
        var usedZ = new HashSet<int>();
        var xOrder = new List<int>(max - min + 1);
        for (int x = min; x <= max; x++)
            xOrder.Add(x);
        xOrder.Sort(CompareSection1BlastAxis);
        var zOrder = new List<int>(xOrder);

        for (int zi = 0; zi < zOrder.Count; zi++)
        {
            int z = zOrder[zi];
            for (int i = 0; i < xOrder.Count; i++)
            {
                int x = xOrder[i];
                if (!TryPlaceSection1Range(pc, x, z, used))
                    continue;
                usedX.Add(x);
                usedZ.Add(z);
                break;
            }
        }
        for (int i = 0; i < xOrder.Count; i++)
        {
            int x = xOrder[i];
            if (usedX.Contains(x))
                continue;
            for (int zi = 0; zi < zOrder.Count; zi++)
            {
                int z = zOrder[zi];
                if (!TryPlaceSection1Range(pc, x, z, used))
                    continue;
                usedX.Add(x);
                usedZ.Add(z);
                break;
            }
        }
    }

    static int CompareSection1BlastAxis(int a, int b)
    {
        bool ac = a == 0 || a == 1;
        bool bc = b == 0 || b == 1;
        if (ac != bc)
            return ac ? 1 : -1;
        return Mathf.Abs(a - 0.5f).CompareTo(Mathf.Abs(b - 0.5f));
    }

    static bool TryPlaceSection1Range(PlayerController pc, int x, int z, HashSet<(int x, int z)> used)
    {
        if (pc == null || used == null || used.Contains((x, z)))
            return false;
        if (IsCenterSpawnColumn(x, z))
            return false;
        if (IsClearHpCellBlocked(x, z, null))
            return false;
        if (ColumnHasReservedStamp(pc, x, z))
            return false;
        if (FindSettledAt(pc, x, 0, z) != null)
            return false;
        if (WouldFillLine(pc, x, 0, z))
            return false;
        GameObject b = pc.PlaceSettledBlock(new Vector3(x, 0, z), PickUnifiedStartBoardColor());
        if (b == null)
            return false;
        PassiveRangeBlastFace.ApplyToBlocks(new[] { b });
        used.Add((x, z));
        return true;
    }

    /// <summary>第一节：在爆炸块周围把第一层尽量铺满，留缺口避免开局自消。</summary>
    static void StampChapter2Section1Ordinary(PlayerController pc)
    {
        if (pc == null)
            return;
        CollectChapter2PresetCells(out List<(int x, int z)> interior, out List<(int x, int z)> edges, out List<(int x, int z)> corners);
        var cells = new List<(int x, int z)>(interior.Count + edges.Count + corners.Count);
        cells.AddRange(interior);
        cells.AddRange(edges);
        cells.AddRange(corners);
        ShufflePairs(cells);
        for (int i = 0; i < cells.Count; i++)
            TryPlaceChapter2FlatOrdinary(pc, cells[i].x, 0, cells[i].z);
    }

    static bool TryPlaceChapter2FlatOrdinary(PlayerController pc, int x, int y, int z)
    {
        if (pc == null)
            return false;
        if (IsCenterSpawnColumn(x, z))
            return false;
        if (IsClearHpCellBlocked(x, z, null))
            return false;
        if (ColumnHasReservedStamp(pc, x, z))
            return false;
        if (FindSettledAt(pc, x, y, z) != null)
            return false;
        if (WouldCompleteLine(pc, x, y, z))
            return false;
        return pc.PlaceSettledBlock(new Vector3(x, y, z), PickUnifiedStartBoardColor()) != null;
    }

    static bool WouldCompleteLine(PlayerController pc, int x, int y, int z)
    {
        int size = Chapter2RunUpgrades.PlatformSize;
        bool has = FindSettledAt(pc, x, y, z) != null;
        int cx = CountLineX(pc, y, z);
        int cz = CountLineZ(pc, x, y);
        if (!has)
        {
            cx++;
            cz++;
        }
        return cx >= size || cz >= size;
    }

    static void StampChapter2TokenFloaters(PlayerController pc)
    {
        int want = Random.Range(3, 6);
        CollectChapter2PresetCells(out List<(int x, int z)> interior, out List<(int x, int z)> edges, out List<(int x, int z)> corners);
        ShufflePairs(interior);
        var used = new HashSet<(int x, int z)>();
        PlaceChapter2OrdinaryFloaters(pc, interior, want, used);
        if (used.Count < want)
        {
            var rim = new List<(int x, int z)>(edges.Count + corners.Count);
            rim.AddRange(edges);
            rim.AddRange(corners);
            ShufflePairs(rim);
            PlaceChapter2OrdinaryFloaters(pc, rim, want, used);
        }
    }

    static void StampChapter2EasyOrdinary(PlayerController pc)
    {
        if (pc == null)
            return;
        int node = Mathf.Max(0, RoguelikeMap.PendingId);
        int linesWant = node <= 1 ? 2 : 3;
        int fillWant = node <= 1 ? Random.Range(5, 7) : Random.Range(6, 8);
        bool alongX = Random.value < 0.5f;
        int placed = PlaceChapter2EasyLines(pc, alongX, linesWant, fillWant);
        if (placed < linesWant)
            PlaceChapter2EasyLines(pc, !alongX, linesWant - placed, fillWant);
    }

    static int PlaceChapter2EasyLines(PlayerController pc, bool alongX, int linesWant, int fillWant)
    {
        int min = Chapter2RunUpgrades.BoardMin;
        int max = Chapter2RunUpgrades.BoardMax;
        var lanes = new List<int>(max - min + 1);
        for (int lane = min; lane <= max; lane++)
            lanes.Add(lane);
        ShuffleInts(lanes);

        var usedLanes = new List<int>();
        int placedLines = 0;
        for (int i = 0; i < lanes.Count && placedLines < linesWant; i++)
        {
            int lane = lanes[i];
            bool near = false;
            for (int u = 0; u < usedLanes.Count; u++)
            {
                if (Mathf.Abs(usedLanes[u] - lane) < 3)
                {
                    near = true;
                    break;
                }
            }
            if (near)
                continue;
            int n = PlaceScatteredOrdinaryLine(pc, alongX, lane, fillWant);
            if (n < 4)
                continue;
            usedLanes.Add(lane);
            placedLines++;
        }
        return placedLines;
    }

    static int PlaceScatteredOrdinaryLine(PlayerController pc, bool alongX, int lane, int want)
    {
        int min = Chapter2RunUpgrades.BoardMin;
        int max = Chapter2RunUpgrades.BoardMax;
        int placed = 0;
        int i = min + Random.Range(0, 2);
        while (i <= max && placed < want)
        {
            int group = Random.Range(2, 4);
            int g = 0;
            while (g < group && i <= max && placed < want)
            {
                int x = alongX ? i : lane;
                int z = alongX ? lane : i;
                if (TryPlaceChapter2Ordinary(pc, x, 0, z, alongX, lane, i))
                {
                    placed++;
                    g++;
                }
                i++;
            }
            i += Random.Range(1, 3);
        }
        return placed;
    }

    static bool TryPlaceChapter2Ordinary(
        PlayerController pc, int x, int y, int z, bool alongX, int lane, int coord)
    {
        if (pc == null)
            return false;
        if (IsCenterSpawnColumn(x, z))
            return false;
        if (IsClearHpCellBlocked(x, z, null))
            return false;
        if (ColumnHasReservedStamp(pc, x, z))
            return false;
        if (ColumnOccupied(pc, x, z))
            return false;
        if (FindSettledAt(pc, x, y, z) != null)
            return false;
        if (ConsecutiveIfPlace(pc, alongX, lane, coord, y) > 3)
            return false;
        if (WouldFillLine(pc, x, y, z))
            return false;
        GameObject b = pc.PlaceSettledBlock(new Vector3(x, y, z), PickUnifiedStartBoardColor());
        return b != null;
    }

    static int ConsecutiveIfPlace(PlayerController pc, bool alongX, int lane, int coord, int y)
    {
        int min = Chapter2RunUpgrades.BoardMin;
        int max = Chapter2RunUpgrades.BoardMax;
        int n = 1;
        for (int d = coord - 1; d >= min; d--)
        {
            int x = alongX ? d : lane;
            int z = alongX ? lane : d;
            if (FindSettledAt(pc, x, y, z) == null)
                break;
            n++;
        }
        for (int d = coord + 1; d <= max; d++)
        {
            int x = alongX ? d : lane;
            int z = alongX ? lane : d;
            if (FindSettledAt(pc, x, y, z) == null)
                break;
            n++;
        }
        return n;
    }

    static void ShuffleInts(List<int> list)
    {
        if (list == null || list.Count <= 1)
            return;
        for (int i = list.Count - 1; i > 0; i--)
        {
            int j = Random.Range(0, i + 1);
            (list[i], list[j]) = (list[j], list[i]);
        }
    }

    static void PlaceChapter2OrdinaryFloaters(
        PlayerController pc,
        List<(int x, int z)> cells,
        int want,
        HashSet<(int x, int z)> used)
    {
        if (pc == null || cells == null || used == null)
            return;
        var usedX = new HashSet<int>();
        var usedZ = new HashSet<int>();
        foreach (var cell in used)
        {
            usedX.Add(cell.x);
            usedZ.Add(cell.z);
        }

        BlockColorType color = PickUnifiedStartBoardColor();
        for (int i = 0; i < cells.Count && used.Count < want; i++)
        {
            int x = cells[i].x;
            int z = cells[i].z;
            if (used.Contains((x, z)) || usedX.Contains(x) || usedZ.Contains(z))
                continue;
            if (IsCenterSpawnColumn(x, z))
                continue;
            if (IsClearHpCellBlocked(x, z, null))
                continue;
            if (ColumnOccupied(pc, x, z))
                continue;
            int y = Random.Range(1, 4);
            if (FindSettledAt(pc, x, y, z) != null)
                continue;
            GameObject b = pc.PlaceSettledBlock(new Vector3(x, y, z), color);
            if (b == null)
                continue;
            used.Add((x, z));
            usedX.Add(x);
            usedZ.Add(z);
        }
    }

    static bool ColumnOccupied(PlayerController pc, int x, int z)
    {
        if (pc == null || pc.blocks == null)
            return false;
        for (int i = 0; i < pc.blocks.Count; i++)
        {
            GameObject b = pc.blocks[i];
            if (b == null)
                continue;
            Vector3 p = b.transform.position;
            if (Mathf.RoundToInt(p.x) == x && Mathf.RoundToInt(p.z) == z)
                return true;
        }
        return false;
    }

    public static void SetClearHp(GameObject block, int hits)
    {
        if (block == null) return;
        Cube cube = block.GetComponent<Cube>();
        if (cube == null)
            cube = block.AddComponent<Cube>();
        hits = Mathf.Max(2, hits);
        cube.isIndestructible = false;
        cube.clearHitsLeft = hits;
        ShowBlockVisual(block.transform);
        ForceSetSpecialBlockBodyColor(block.transform, IndestructibleBodyColor);
        BlockFaceDigit.ApplyHpDigit(block, hits);
    }

    public static void ApplyClearHpHits(IList<GameObject> hitBlocks)
    {
        if (hitBlocks == null || hitBlocks.Count == 0)
            return;
        for (int i = 0; i < hitBlocks.Count; i++)
            ApplyOneClearHpHit(hitBlocks[i]);
    }

    public static void ApplyOneClearHpHit(GameObject block)
    {
        if (block == null)
            return;
        if (EndlessSpecialBlocks.IsActiveHpBlock(block))
            EndlessSpecialBlocks.ApplyDigitHits(new[] { block });
        Cube cube = block.GetComponent<Cube>();
        if (cube == null || cube.clearHitsLeft <= 1)
            return;
        cube.clearHitsLeft--;
        if (cube.clearHitsLeft <= 1)
            ConvertClearHpToNormal(block);
        else
        {
            ForceSetSpecialBlockBodyColor(block.transform, IndestructibleBodyColor);
            BlockFaceDigit.ApplyHpDigit(block, cube.clearHitsLeft);
        }
    }

    /// <summary>扣血块吃掉这次爆炸/消除并留下；永久障碍也留下。true = 不要销毁。</summary>
    public static bool TryAbsorbClearHit(GameObject block)
    {
        if (block == null)
            return false;
        if (IsClearHpBlock(block))
        {
            ApplyOneClearHpHit(block);
            return true;
        }
        return IsIndestructible(block);
    }

    /// <summary>从销毁列表抽出扣血块并结算，避免爆炸把它们收掉。</summary>
    public static int StripAndHitClearHp(IList<GameObject> list)
    {
        if (list == null)
            return 0;
        int n = 0;
        for (int i = list.Count - 1; i >= 0; i--)
        {
            if (!IsClearHpBlock(list[i]))
                continue;
            ApplyOneClearHpHit(list[i]);
            list.RemoveAt(i);
            n++;
        }
        return n;
    }

    static void ConvertClearHpToNormal(GameObject block)
    {
        if (block == null) return;
        Cube cube = block.GetComponent<Cube>();
        if (cube != null)
            cube.clearHitsLeft = 0;
        BlockFaceDigit.Clear(block);
        ShowBlockVisual(block.transform);
        ForceSetBlockVisualColor(block.transform, GetActivePlayColor(), ForceGrayBlocks ? ThemeEmissionScale : BlockRimEmissionScale);
    }

    static void PlaceChapter2Stacks(
        PlayerController pc,
        List<(int x, int z)> cells,
        int want,
        int height,
        HashSet<(int x, int z)> used,
        bool requireSpread,
        bool asHp,
        int hpMin,
        int hpMax)
    {
        if (pc == null || cells == null || used == null || want <= 0)
            return;
        var usedX = new HashSet<int>();
        var usedZ = new HashSet<int>();
        foreach (var cell in used)
        {
            usedX.Add(cell.x);
            usedZ.Add(cell.z);
        }

        for (int i = 0; i < cells.Count && used.Count < want; i++)
        {
            int x = cells[i].x;
            int z = cells[i].z;
            if (used.Contains((x, z)))
                continue;
            if (requireSpread && (usedX.Contains(x) || usedZ.Contains(z)))
                continue;
            if (!TryPlaceChapter2Stack(pc, x, z, height, asHp, hpMin, hpMax))
                continue;
            used.Add((x, z));
            usedX.Add(x);
            usedZ.Add(z);
        }
    }

    static bool TryPlaceChapter2Stack(
        PlayerController pc,
        int x,
        int z,
        int height,
        bool asHp,
        int hpMin,
        int hpMax)
    {
        if (pc == null || height <= 0)
            return false;
        if (IsCenterSpawnColumn(x, z))
            return false;
        if (IsClearHpCellBlocked(x, z, null))
            return false;
        if (ColumnHasReservedStamp(pc, x, z))
            return false;

        for (int y = 0; y < height; y++)
        {
            if (WouldFillLine(pc, x, y, z))
                return false;
            GameObject existing = FindSettledAt(pc, x, y, z);
            if (existing == null)
                continue;
            if (asHp)
            {
                if (!IsClearHpCandidate(existing) && !IsClearHpBlock(existing))
                    return false;
            }
            else if (IsClearHpBlock(existing) || (!IsClearHpCandidate(existing) && !IsIndestructible(existing)))
                return false;
        }

        BlockColorType color = PickUnifiedStartBoardColor();
        for (int y = 0; y < height; y++)
        {
            GameObject b = FindSettledAt(pc, x, y, z);
            if (b == null)
                b = pc.PlaceSettledBlock(new Vector3(x, y, z), color);
            if (b == null)
                return false;
            if (asHp)
            {
                int hp = hpMin;
                if (hpMax > hpMin)
                    hp = Random.Range(hpMin, hpMax + 1);
                SetClearHp(b, hp);
            }
            else
                SetIndestructible(b, true);
        }
        return true;
    }

    static void CollectChapter2PresetCells(
        out List<(int x, int z)> interior,
        out List<(int x, int z)> edges,
        out List<(int x, int z)> corners)
    {
        interior = new List<(int x, int z)>();
        edges = new List<(int x, int z)>();
        corners = new List<(int x, int z)>();
        int min = Chapter2RunUpgrades.BoardMin;
        int max = Chapter2RunUpgrades.BoardMax;
        for (int x = min; x <= max; x++)
        {
            for (int z = min; z <= max; z++)
            {
                if (IsCenterSpawnColumn(x, z))
                    continue;
                bool xEdge = x == min || x == max;
                bool zEdge = z == min || z == max;
                if (xEdge && zEdge)
                    corners.Add((x, z));
                else if (xEdge || zEdge)
                    edges.Add((x, z));
                else
                    interior.Add((x, z));
            }
        }
    }

    static void ShufflePairs(List<(int x, int z)> list)
    {
        if (list == null || list.Count <= 1)
            return;
        for (int i = list.Count - 1; i > 0; i--)
        {
            int j = Random.Range(0, i + 1);
            (list[i], list[j]) = (list[j], list[i]);
        }
    }

    static bool IsCenterSpawnColumn(int x, int z) =>
        (x == 0 || x == 1) && (z == 0 || z == 1);

    static bool ColumnHasReservedStamp(PlayerController pc, int x, int z)
    {
        if (pc == null || pc.blocks == null)
            return false;
        for (int i = 0; i < pc.blocks.Count; i++)
        {
            GameObject b = pc.blocks[i];
            if (b == null)
                continue;
            Vector3 p = b.transform.position;
            if (Mathf.RoundToInt(p.x) != x || Mathf.RoundToInt(p.z) != z)
                continue;
            Cube cube = b.GetComponent<Cube>();
            if (cube != null && (cube.houseStamped || cube.goldRecycleStamped || cube.goldCoinStamped || cube.HasClearSkillStamp))
                return true;
        }
        return false;
    }

    static int CountLineX(PlayerController pc, int y, int z)
    {
        var seen = new HashSet<int>();
        if (pc == null || pc.blocks == null)
            return 0;
        for (int i = 0; i < pc.blocks.Count; i++)
        {
            GameObject b = pc.blocks[i];
            if (b == null)
                continue;
            Vector3 p = b.transform.position;
            if (Mathf.RoundToInt(p.y) != y || Mathf.RoundToInt(p.z) != z)
                continue;
            seen.Add(Mathf.RoundToInt(p.x));
        }
        return seen.Count;
    }

    static int CountLineZ(PlayerController pc, int x, int y)
    {
        var seen = new HashSet<int>();
        if (pc == null || pc.blocks == null)
            return 0;
        for (int i = 0; i < pc.blocks.Count; i++)
        {
            GameObject b = pc.blocks[i];
            if (b == null)
                continue;
            Vector3 p = b.transform.position;
            if (Mathf.RoundToInt(p.x) != x || Mathf.RoundToInt(p.y) != y)
                continue;
            seen.Add(Mathf.RoundToInt(p.z));
        }
        return seen.Count;
    }

    static bool WouldFillLine(PlayerController pc, int x, int y, int z)
    {
        int size = Chapter2RunUpgrades.PlatformSize;
        int lim = Mathf.Max(2, size - 2);
        bool has = FindSettledAt(pc, x, y, z) != null;
        int cx = CountLineX(pc, y, z);
        int cz = CountLineZ(pc, x, y);
        if (!has)
        {
            cx++;
            cz++;
        }
        return cx >= lim || cz >= lim;
    }

    static bool HasClearHpPresets(PlayerController pc)
    {
        if (pc == null || pc.blocks == null)
            return false;
        for (int i = 0; i < pc.blocks.Count; i++)
        {
            if (IsClearHpBlock(pc.blocks[i]))
                return true;
        }
        return false;
    }

    static bool HasIndestructiblePresets(PlayerController pc)
    {
        if (pc == null || pc.blocks == null)
            return false;
        for (int i = 0; i < pc.blocks.Count; i++)
        {
            if (IsIndestructible(pc.blocks[i]))
                return true;
        }
        return false;
    }

    static bool IsClearHpCandidate(GameObject b)
    {
        if (b == null) return false;
        if (IsIndestructible(b) || IsClearHpBlock(b))
            return false;
        Cube cube = b.GetComponent<Cube>();
        if (cube != null && (cube.houseStamped || cube.goldRecycleStamped || cube.goldCoinStamped || cube.HasClearSkillStamp))
            return false;
        return true;
    }

    static bool IsClearHpCellBlocked(int x, int z, HashSet<(int x, int z)> occupied)
    {
        if (HouseSupplyPad.OccupiesCell(x, z)
            || GoldRecycleFace.OccupiesCell(x, z)
            || GoldLaneRound.OccupiesCell(x, z)
            || IsOpeningOmniStampCell(x, z))
            return true;
        if (occupied != null && occupied.Contains((x, z)))
            return true;
        return false;
    }

    static GameObject FindSettledAt(PlayerController pc, int x, int y, int z)
    {
        if (pc == null || pc.blocks == null)
            return null;
        for (int i = 0; i < pc.blocks.Count; i++)
        {
            GameObject b = pc.blocks[i];
            if (b == null) continue;
            Vector3 p = b.transform.position;
            if (Mathf.RoundToInt(p.x) == x
                && Mathf.RoundToInt(p.y) == y
                && Mathf.RoundToInt(p.z) == z)
                return b;
        }
        return null;
    }

    public static List<Vector3> points = new List<Vector3>();
    private class VertexData
    {
        public Vector3 originalPos; 
        public Vector3 worldPos;
    }
    // 例子：根据坐标计算得分
    public static int CalculateScore(int refValue)
    {

        switch (refValue)
        {
            case 0:
            case 1:
                return 5;
            case 2:
            case -1:
                return 4;
            case 3:
            case -2:
                return 3;
            case 4:
            case -3:
                return 2;
            case 5:
            case -4:
                return 1;
            default:
                return 0;
        }
    }
    /// <summary>第一关专用银白（今天主题色/灰改动一律不碰第一关）。</summary>
    public static readonly Color Chapter1Level1BlockColor = new Color(0.9f, 0.9f, 0.92f);

    /// <summary>局内统一外观色（非第一关：亮灰）。</summary>
    public static readonly Color UnifiedBlockColor = new Color(0.72f, 0.73f, 0.75f);

    /// <summary>第 8 关开局灰：略偏青绿，衬金币五角星。</summary>
    public static readonly Color Level8BlockColor = new Color(0.568f, 0.678f, 0.670f);

    /// <summary>首次消除后的默认全局色（同亮灰；第一关不走此逻辑）。</summary>
    public static readonly Color PostClearGrayColor = new Color(0.72f, 0.73f, 0.75f);

    /// <summary>为 true 时新建/重上色方块一律用 ForcedPlayColor。</summary>
    public static bool ForceGrayBlocks;

    /// <summary>强制统一玩法色（多排消除主题色 / 首消灰色）。</summary>
    public static Color ForcedPlayColor = PostClearGrayColor;

    /// <summary>第一关 / 无限模式：禁用主题色 / 统一灰 / 消行变色。</summary>
    public static bool IsLevel1 =>
        ChapterUtil.IsChapter1Level1;

    public static bool PlayColorThemeEnabled => !IsLevel1 && !EndlessMode.Active;

    /// <summary>进关时按关卡复位玩法色（第 1 关银白，并关掉主题灰锁）。</summary>
    public static void ApplyPlayColorForCurrentLevel()
    {
        // 每局开局必须清掉上一局的主题锁，否则颜色不会重置
        ForceGrayBlocks = false;
        ForcedPlayColor = PostClearGrayColor;

        if (IsLevel1)
        {
            StatusContant.cubeColor = Chapter1Level1BlockColor;
            return;
        }

        if (EndlessMode.Active)
        {
            StatusContant.cubeColor = UnifiedBlockColor;
            return;
        }

        if (ChapterUtil.UsesChapter2BlockColors)
        {
            ForceGrayBlocks = true;
            ForcedPlayColor = Level8BlockColor;
            StatusContant.cubeColor = Level8BlockColor;
            return;
        }

        StatusContant.cubeColor = ColorFromBlockType(PickUnifiedStartBoardColor());
    }

    /// <summary>新开一局：清主题锁、银白/统一灰、刷场上块、停 housePanel 压力。</summary>
    public static void ResetPlayColorsForNewGame(PlayerController pc = null)
    {
        ApplyPlayColorForCurrentLevel();
        HousePanelClearPressure.StopAndRestore();
        if (pc == null)
            pc = PlayerController.Instance;
        UnifyAllPlayBlocksFromPlayer(pc);
    }

    /// <summary>多排消除可选主题色（赛博亮色，不含白）。</summary>
    public static readonly Color[] MultiClearThemePalette =
    {
        new Color(0f, 0.94f, 1f),      // 电青
        new Color(1f, 0.92f, 0.08f),   // 电黄
        new Color(1f, 0.28f, 0.42f),   // 品红
        new Color(0.62f, 0.28f, 1f),   // 紫
        new Color(0.2f, 1f, 0.45f),    // 电绿
        new Color(1f, 0.45f, 0.15f),   // 橙
    };

    static int lastMultiClearThemeIndex = -1;
    static Color lastRawMultiClearTheme = new Color(0f, 0.94f, 1f);

    public static Color GetLastRawMultiClearTheme() => lastRawMultiClearTheme;

    // 多排主题色定稿（原调参面板默认，写死在代码里）
    public const float ThemeBrightness = 0.72f;
    public const float ThemeSaturation = 1.05f;
    public const float ThemeEmissionScale = 0.38f;
    public const float ThemeParticleBoost = 1.35f;
    public const float ThemeHueShift = 0f;

    /// <summary>对调色板原色做亮度/饱和度处理。</summary>
    public static Color ProcessMultiClearThemeColor(Color raw)
    {
        Color.RGBToHSV(raw, out float h, out float s, out float v);
        h = (h + ThemeHueShift / 360f) % 1f;
        if (h < 0f) h += 1f;
        s = Mathf.Clamp01(s * ThemeSaturation);
        v = Mathf.Clamp01(v * ThemeBrightness);
        Color c = Color.HSVToRGB(h, s, v);
        c.a = 1f;
        return c;
    }

    public static Color ApplyMultiClearParticleBoost(Color theme)
    {
        float b = ThemeParticleBoost;
        return new Color(
            Mathf.Clamp01(theme.r * b),
            Mathf.Clamp01(theme.g * b),
            Mathf.Clamp01(theme.b * b),
            1f);
    }

    /// <summary>装饰/氛围可用；局内玩法方块请用 GetActivePlayColor()。</summary>
    public static readonly Color[] CyberPalette =
    {
        UnifiedBlockColor,
        new Color(0f, 0.94f, 1f),
        new Color(1f, 0.92f, 0.08f),
        new Color(1f, 0.28f, 0.42f),
        new Color(0.62f, 0.28f, 1f),
        new Color(0.72f, 0.73f, 0.75f)
    };

    public static Color GetActivePlayColor()
    {
        if (IsLevel1)
            return Chapter1Level1BlockColor;
        if (ChapterUtil.UsesChapter2BlockColors)
            return Level8BlockColor;
        if (ForceGrayBlocks)
            return ForcedPlayColor;
        // 非强制主题时：用本局进关色（随机鲜艳），避免一律刷成统一灰
        Color c = StatusContant.cubeColor;
        c.a = 1f;
        return c;
    }

    /// <summary>
    /// 场上已落地方块的外观色（排除当前下落件）；没有则回退 GetActivePlayColor。
    /// 用于保证新下落件与场上色一致。
    /// </summary>
    public static Color ResolveFieldMatchedPlayColor(PlayerController pc)
    {
        // 主题色锁定 / 第 7 关与第二章：禁止采样场上 5 连变色，下落件始终回主题灰绿
        if (ForceGrayBlocks || ChapterUtil.UsesChapter2BlockColors)
            return GetActivePlayColor();

        Color fallback = GetActivePlayColor();
        if (pc == null || pc.blocks == null || pc.blocks.Count == 0)
            return fallback;

        HashSet<GameObject> falling = null;
        if (pc.clones != null && pc.clones.Count > 0)
            falling = new HashSet<GameObject>(pc.clones);

        for (int i = 0; i < pc.blocks.Count; i++)
        {
            GameObject b = pc.blocks[i];
            if (b == null || !b.activeInHierarchy) continue;
            if (falling != null && falling.Contains(b)) continue;

            // 优先逻辑色，避免第二章 sharedMaterial / MPB 读偏
            Cube cube = b.GetComponent<Cube>();
            if (cube != null
                && cube.originalColor.a > 0.01f
                && cube.originalColor.maxColorComponent > 0.05f)
            {
                Color oc = cube.originalColor;
                if (!(oc.r > 0.92f && oc.g > 0.92f && oc.b > 0.92f))
                {
                    oc.a = 1f;
                    return oc;
                }
            }

            Color c = GetBlockVisualColor(b.transform);
            if (c.maxColorComponent < 0.06f) continue;
            // 近白通常是未刷色/闪白残留，跳过
            if (c.r > 0.92f && c.g > 0.92f && c.b > 0.92f) continue;
            c.a = 1f;
            return c;
        }
        return fallback;
    }

    /// <summary>把单块刷成当前玩法色（与场上主题/进关色一致，含自发光档）。</summary>
    public static void SyncBlockToActivePlayColor(Transform blockRoot, PlayerController pc = null)
    {
        if (blockRoot == null) return;
        // 无限模式：对齐当前方案统一色
        if (EndlessMode.UsesSchemeBlockColor)
        {
            KillBlockColorTweens(blockRoot);
            try { ShowBlockVisual(blockRoot); } catch { /* ignore */ }
            ForceSetBlockVisualColor(blockRoot, EndlessMode.CurrentBlockColor, 0f);
            return;
        }
        KillBlockColorTweens(blockRoot);
        try { ShowBlockVisual(blockRoot); } catch { /* ignore */ }
        ApplyChapter1StaticMaterial(blockRoot);

        if (IsLevel1)
        {
            ForceSetBlockVisualColor(blockRoot, Chapter1Level1BlockColor, 0f);
            return;
        }

        // 主题色锁定 / 第 7 关与第二章：只认玩法色，绝不因场上采样改写
        Color play = (ForceGrayBlocks || ChapterUtil.UsesChapter2BlockColors)
            ? GetActivePlayColor()
            : (pc != null ? ResolveFieldMatchedPlayColor(pc) : GetActivePlayColor());
        play.a = 1f;

        if (!ForceGrayBlocks && !ChapterUtil.UsesChapter2BlockColors)
            StatusContant.cubeColor = play;

        float emis = (ForceGrayBlocks || ChapterUtil.UsesChapter2BlockColors) ? ThemeEmissionScale : 0f;
        ForceSetBlockVisualColor(blockRoot, play, emis);
    }

    public static void SyncBlocksToActivePlayColor(IEnumerable<GameObject> blocks, PlayerController pc = null)
    {
        if (blocks == null) return;
        foreach (GameObject b in blocks)
        {
            if (b == null) continue;
            SyncBlockToActivePlayColor(b.transform, pc);
        }
    }

    public static Color GetColor(BlockColorType type)
    {
        if (EndlessMode.UsesSchemeBlockColor)
            return EndlessMode.CurrentBlockColor;
        return GetActivePlayColor();
    }

    /// <summary>无限模式糖果色盘（切方案时随机抽一颗作统一色）。</summary>
    public static readonly Color[] EndlessScheme2CandyPalette =
    {
        new Color(1.00f, 0.42f, 0.66f), // 草莓粉
        new Color(1.00f, 0.88f, 0.40f), // 柠檬黄
        new Color(0.37f, 0.94f, 0.78f), // 薄荷青
        new Color(0.42f, 0.71f, 1.00f), // 蓝莓
        new Color(0.75f, 0.55f, 1.00f), // 葡萄紫
        new Color(1.00f, 0.60f, 0.30f), // 橘子橙
    };

    public static Color GetEndlessScheme2Color(BlockColorType type)
    {
        if (EndlessMode.UsesSchemeBlockColor)
            return EndlessMode.CurrentBlockColor;
        Color c;
        switch (type)
        {
            case BlockColorType.Red:
                c = EndlessScheme2CandyPalette[0];
                break;
            case BlockColorType.Yellow:
                c = EndlessScheme2CandyPalette[1];
                break;
            case BlockColorType.Green:
                c = EndlessScheme2CandyPalette[2];
                break;
            case BlockColorType.Blue:
                c = EndlessScheme2CandyPalette[3];
                break;
            case BlockColorType.Purple:
                c = EndlessScheme2CandyPalette[4];
                break;
            default:
                c = EndlessScheme2CandyPalette[
                    UnityEngine.Random.Range(0, EndlessScheme2CandyPalette.Length)];
                break;
        }
        c.a = 1f;
        return c;
    }

    /// <summary>兼容旧调用：方案色已改为全局 CurrentBlockColor，Begin/End 空操作。</summary>
    public static void BeginEndlessScheme2PieceColor() { }

    public static void EndEndlessScheme2PieceColor() { }

    /// <summary>从糖果色盘随机一颗；可排除与当前相同的颜色。</summary>
    public static Color TakeEndlessScheme2PieceColor()
    {
        return TakeEndlessScheme2PieceColor(null);
    }

    public static Color TakeEndlessScheme2PieceColor(Color? exclude)
    {
        var palette = EndlessScheme2CandyPalette;
        int n = palette.Length;
        if (n <= 0) return Color.white;

        if (exclude.HasValue && n > 1)
        {
            Color ex = exclude.Value;
            int guard = 0;
            while (guard++ < 24)
            {
                Color c = palette[UnityEngine.Random.Range(0, n)];
                c.a = 1f;
                if (!ColorsNearlyEqual(c, ex))
                    return c;
            }
            // 兜底：顺序找第一颗不同色
            for (int i = 0; i < n; i++)
            {
                Color c = palette[i];
                c.a = 1f;
                if (!ColorsNearlyEqual(c, ex))
                    return c;
            }
        }

        Color pick = palette[UnityEngine.Random.Range(0, n)];
        pick.a = 1f;
        return pick;
    }

    static bool ColorsNearlyEqual(Color a, Color b)
    {
        return Mathf.Abs(a.r - b.r) < 0.02f
            && Mathf.Abs(a.g - b.g) < 0.02f
            && Mathf.Abs(a.b - b.b) < 0.02f;
    }

    /// <summary>把场上/预览/下落件全部刷成当前方案统一色。</summary>
    public static void RecolorEndlessBlocksToSchemeColor()
    {
        if (!EndlessMode.UsesSchemeBlockColor) return;
        var pc = PlayerController.Instance;
        if (pc == null) return;
        Color c = EndlessMode.CurrentBlockColor;
        RecolorListToColor(pc.blocks, c);
        RecolorListToColor(pc.clones, c);
        RecolorListToColor(pc.PreviewBlocks, c);
    }

    static void RecolorListToColor(System.Collections.Generic.IList<GameObject> list, Color c)
    {
        if (list == null) return;
        for (int i = 0; i < list.Count; i++)
        {
            GameObject b = list[i];
            if (b == null) continue;
            // 方案3/4 特色块保持黑身，不被方案统一色盖掉
            if (EndlessSpecialBlocks.IsActiveSpecialVisual(b)) continue;
            try { ShowBlockVisual(b.transform); } catch { /* ignore */ }
            ForceSetBlockVisualColor(b.transform, c, 0f);
        }
    }

    /// <summary>消除后是否刷成统一色。</summary>
    public static bool PostClearRecolorEnabled = true;

    /// <summary>开启统一色模式，并把场上已有方块全部刷色。</summary>
    public static void EnablePostClearGray(IEnumerable<GameObject> blocks)
    {
        if (!PlayColorThemeEnabled) return;
        if (!PostClearRecolorEnabled) return;
        ForceGrayBlocks = true;
        ForcedPlayColor = ChapterUtil.UsesChapter2BlockColors ? Level8BlockColor : PostClearGrayColor;
        RecolorAllTrackedBlocks(blocks);
    }

    /// <summary>刷色玩家控制器里所有相关列表（默认白色）。</summary>
    public static void EnablePostClearGrayFromPlayer(PlayerController pc)
    {
        if (!PlayColorThemeEnabled) return;
        if (ChapterUtil.UsesChapter2BlockColors) return;
        EnableForcedPlayColorFromPlayer(pc, PostClearGrayColor);
    }

    /// <summary>多排消除：全场 + 后续方块切到同一主题色。初始盘面一并变色。</summary>
    public static void EnableForcedPlayColorFromPlayer(PlayerController pc, Color color)
    {
        if (!PlayColorThemeEnabled) return;
        if (ChapterUtil.UsesChapter2BlockColors) return;
        if (!PostClearRecolorEnabled) return;
        ForceGrayBlocks = true;
        ForcedPlayColor = color;
        color.a = 1f;
        StatusContant.cubeColor = color;
        var set = new HashSet<GameObject>();
        if (pc != null)
        {
            AddRangeUnique(set, pc.blocks);
            AddRangeUnique(set, pc.clones);
            AddRangeUnique(set, pc.PreviewBlocks);
        }
        AddRangeUnique(set, PlayerController.AllBlocks);
        RecolorAllTrackedBlocks(set);
        if (pc != null)
        {
            SyncBlocksToActivePlayColor(pc.clones, pc);
            SyncBlocksToActivePlayColor(pc.PreviewBlocks, pc);
        }
    }

    /// <summary>多排消除主题色：随机一档，尽量不与上次重复。</summary>
    public static Color NextMultiClearThemeColor()
    {
        int next = Random.Range(0, MultiClearThemePalette.Length);
        if (next == lastMultiClearThemeIndex && MultiClearThemePalette.Length > 1)
            next = (next + 1 + Random.Range(0, MultiClearThemePalette.Length - 1)) % MultiClearThemePalette.Length;
        lastMultiClearThemeIndex = next;
        lastRawMultiClearTheme = MultiClearThemePalette[next];
        return ProcessMultiClearThemeColor(lastRawMultiClearTheme);
    }

    /// <summary>把玩家相关列表全部刷成当前玩法色（开局统一灰 / 主题色）。第一关跳过。</summary>
    public static void UnifyAllPlayBlocksFromPlayer(PlayerController pc)
    {
        if (!PlayColorThemeEnabled) return;
        Color play = GetActivePlayColor();
        var set = new HashSet<GameObject>();
        if (pc != null)
        {
            AddRangeUnique(set, pc.blocks);
            AddRangeUnique(set, pc.clones);
            AddRangeUnique(set, pc.PreviewBlocks);
        }
        AddRangeUnique(set, PlayerController.AllBlocks);
        float emis = ForceGrayBlocks ? ThemeEmissionScale : 0f;
        foreach (GameObject block in set)
        {
            if (block == null) continue;
            if (IsLandingGhost(block)) continue;
            KillBlockColorTweens(block.transform);
            try { ShowBlockVisual(block.transform); } catch { /* ignore */ }
            ApplyChapter1StaticMaterial(block.transform);
            ForceSetBlockVisualColor(block.transform, play, emis);
            SetBlockShadowCasting(block.transform, true);
        }
    }

    static void AddRangeUnique(HashSet<GameObject> set, IEnumerable<GameObject> src)
    {
        if (src == null || set == null) return;
        foreach (GameObject go in src)
        {
            if (go != null)
                set.Add(go);
        }
    }

    static void RecolorAllTrackedBlocks(IEnumerable<GameObject> blocks)
    {
        Color theme = ForcedPlayColor;
        if (blocks == null) return;
        foreach (GameObject block in blocks)
        {
            if (block == null) continue;
            if (IsLandingGhost(block)) continue;
            // 含未激活子节点：消除瞬间外观可能刚切过
            KillBlockColorTweens(block.transform);
            try { ShowBlockVisual(block.transform); } catch { /* ignore */ }
            ApplyChapter1StaticMaterial(block.transform);
            // 用通关同款强刷（底色+自发光），避免银白材质几乎看不出变色
            ForceSetBlockVisualColor(block.transform, theme);
            SetBlockShadowCasting(block.transform, true);
        }
    }

    static bool IsLandingGhost(GameObject go)
    {
        if (go == null) return false;
        Transform t = go.transform;
        while (t != null)
        {
            string n = t.name;
            if (n == "yingzi" || n.StartsWith("yingzi_ghost_", System.StringComparison.Ordinal))
                return true;
            t = t.parent;
        }
        return false;
    }

    /// <summary>开局盘面抽一次颜色；局内下落/消除变色仍走各自逻辑。</summary>
    public static BlockColorType PickUnifiedStartBoardColor()
    {
        BlockColorType[] types = StatusContant.colorTypes;
        float[] probs = StatusContant.levelConfig?.difficultyObject?.paramsData?.colorProbabilities;
        if (types != null && types.Length > 0 && probs != null && probs.Length == types.Length)
            return GetRandomType(types, probs);
        if (types != null && types.Length > 0)
            return types[Random.Range(0, types.Length)];
        BlockColorType[] fallback =
        {
            BlockColorType.Blue,
            BlockColorType.Green,
            BlockColorType.Yellow,
            BlockColorType.Red
        };
        return fallback[Random.Range(0, fallback.Length)];
    }

    /// <summary>色号对应的开局外观色（不用 GetActivePlayColor，避免被银白/灰锁盖掉）。</summary>
    public static Color ColorFromBlockType(BlockColorType type)
    {
        Color c;
        switch (type)
        {
            case BlockColorType.Red:
                c = MultiClearThemePalette[2];
                break;
            case BlockColorType.Yellow:
                c = MultiClearThemePalette[1];
                break;
            case BlockColorType.Green:
                c = MultiClearThemePalette[4];
                break;
            case BlockColorType.Blue:
                c = MultiClearThemePalette[0];
                break;
            case BlockColorType.Purple:
                c = MultiClearThemePalette[3];
                break;
            default:
                c = MultiClearThemePalette[Random.Range(0, MultiClearThemePalette.Length)];
                break;
        }
        c.a = 1f;
        return c;
    }

    public static BlockColorType GetRandomType(BlockColorType[] types, float[] probabilities)
    {
        if (types.Length != probabilities.Length || types.Length == 0)
        {
            Debug.LogError("类型和概率数组不匹配！");
            return BlockColorType.Red;
        }

        float total = 0f;

        // 计算总概率
        for (int i = 0; i < probabilities.Length; i++)
        {
            total += probabilities[i];
        }

        float rand = Random.value * total;

        // 按权重选择
        for (int i = 0; i < types.Length; i++)
        {
            if (rand < probabilities[i])
            {
                return types[i];
            }
            rand -= probabilities[i];
        }

        return types[0]; // 理论不会走到这里
    }
    public static BlockColorType[] ConvertTypes(string[] typeNames)
    {
        BlockColorType[] result = new BlockColorType[typeNames.Length];

        for (int i = 0; i < typeNames.Length; i++)
        {
            if (System.Enum.TryParse(typeNames[i], out BlockColorType type))
            {
                result[i] = type;
            }
            else
            {
                Debug.LogError("未知颜色类型: " + typeNames[i]);
                result[i] = BlockColorType.Red;
            }
        }

        return result;
    }
    public static int? GetCommonXorZ(List<GameObject> blocks)
    {
        if (blocks == null || blocks.Count == 0) return null;

        // 先判断是否是 z 值一致
        float firstZ = blocks[0].transform.position.z;
        bool allSameZ = blocks.TrueForAll(b => Mathf.Approximately(b.transform.position.z, firstZ));
        if (allSameZ)
            return Mathf.RoundToInt(firstZ);

        // 再判断是否是 x 值一致
        float firstX = blocks[0].transform.position.x;
        bool allSameX = blocks.TrueForAll(b => Mathf.Approximately(b.transform.position.x, firstX));
        if (allSameX)
            return Mathf.RoundToInt(firstX);

        return 0; // 不在同一行或列
    }
    // 例子：四舍五入 float 转 int
    public static int RoundToInt(float value)
    {
        return Mathf.RoundToInt(value);
    }

    // 例子：统一播放音效（如果你有 AudioManager 的话）
    public static void PlaySound(AudioClip clip, Vector3 position)
    {
        if (clip != null)
        {
            AudioSource.PlayClipAtPoint(clip, position);
        }
    }
    public static List<GameObject> GetFloatingBlocks(List<GameObject> blocks, float yMin)
    {
        List<GameObject> floatingBlocks = new List<GameObject>();
        if (blocks == null) return floatingBlocks;

        var occupied = new HashSet<long>(blocks.Count * 2);
        for (int i = 0; i < blocks.Count; i++)
        {
            GameObject b = blocks[i];
            if (b == null) continue;
            Vector3 p = b.transform.position;
            occupied.Add(CellKey(Mathf.RoundToInt(p.x), Mathf.RoundToInt(p.y), Mathf.RoundToInt(p.z)));
        }

        for (int i = 0; i < blocks.Count; i++)
        {
            GameObject block = blocks[i];
            if (block == null) continue;
            if (ShouldIgnoreGravity(block)) continue;

            Vector3 pos = block.transform.position;
            if (pos.y <= yMin)
                continue;

            int x = Mathf.RoundToInt(pos.x);
            int y = Mathf.RoundToInt(pos.y);
            int z = Mathf.RoundToInt(pos.z);
            if (!occupied.Contains(CellKey(x, y - 1, z)))
                floatingBlocks.Add(block);
        }

        return floatingBlocks;
    }

    static long CellKey(int x, int y, int z)
    {
        return ((long)(x + 1024) << 40) | ((long)(y + 1024) << 20) | (uint)(z + 1024);
    }
    public static bool isComte(Vector3 clonePosition,List<GameObject> blocks){
        foreach (GameObject block in blocks){
            Vector3 blockPosition = block.transform.position;
            if (System.Math.Round(blockPosition.x) == System.Math.Round(clonePosition.x) && blockPosition.z == clonePosition.z && System.Math.Round(clonePosition.y) == System.Math.Round(blockPosition.y)){
                return true;
            }
        }
        return false;
    }
    public static int GetRandom123(float p1, float p2, float p3)
    {
        float total = p1 + p2 + p3;
        float rand = Random.value * total;

        if (rand < p1)
            return 1;
        else if (rand < p1 + p2)
            return 2;
        else
            return 3;
    }
    public static void SmashBlocks(List<GameObject> blocks, float height = 1f)
    {
        foreach (var b in blocks)
        {
            if (b == null) continue;

            Transform t = b.transform;

            Vector3 startPos = t.position;
            Vector3 upPos = startPos + Vector3.up * height;

            Sequence seq = DOTween.Sequence();

            seq.Append(t.DOMove(upPos, 0.15f)
                .SetEase(Ease.OutQuad));   // 蓄力

            seq.Append(t.DOMove(startPos, 0.07f)
                .SetEase(Ease.InQuad));    // 猛砸
        }
    }
    public static List<List<Vector3>> cubeCombox(){
        return new List<List<Vector3>> {
            new List<Vector3> { new Vector3(0, 0, 0), new Vector3(0, 0, 0), new Vector3(0, 0, 0), new Vector3(0, 0, 0) },
            new List<Vector3> { new Vector3(0, 0, 0), new Vector3(0, 0, 0), new Vector3(0, 0, 0), new Vector3(0, 0, 0) },
            new List<Vector3> { new Vector3(0, 0, 0), new Vector3(0, 0, 0), new Vector3(0, 0, 0), new Vector3(0, 0, 0) },
            new List<Vector3> { new Vector3(0, 0, 0), new Vector3(0, 0, 0), new Vector3(0, 0, 0), new Vector3(0, 0, 0) }
        };
    }
    public static float GetHighestY(List<GameObject> cubes)
    {
        if (cubes == null || cubes.Count == 0) return float.MinValue;

        float maxY = float.MinValue;

        foreach (GameObject cube in cubes)
        {
            float y = cube.transform.position.y;
            if (y > maxY)
            {
                maxY = y;
            }
        }

        return maxY;
    }
    public static List<GameObject> GetHighestBlocks(List<GameObject> allBlocks)
    {
        List<GameObject> result = new List<GameObject>();

        // 暂存组的信息
        List<Vector2Int> seenPositions = new List<Vector2Int>();

        foreach (GameObject block in allBlocks)
        {
            Vector3 pos = block.transform.position;
            Vector2Int key = new Vector2Int(Mathf.RoundToInt(pos.x), Mathf.RoundToInt(pos.z));

            // 如果这个 (x,z) 没记录过
            if (!seenPositions.Contains(key))
            {
                // 找出所有在这个 (x,z) 的块
                GameObject highest = block;

                foreach (GameObject b in allBlocks)
                {
                    Vector3 otherPos = b.transform.position;
                    if (Mathf.RoundToInt(otherPos.x) == key.x && Mathf.RoundToInt(otherPos.z) == key.y)
                    {
                        if (otherPos.y > highest.transform.position.y)
                            highest = b;
                    }
                }

                result.Add(highest);
                seenPositions.Add(key);
            }
        }

        return result;
    }
    public  static List<Vector3> GenerateRandomUniquePositions(int count)
    {
    // 1. 生成所有可用的合法位置
        List<Vector3> allPositions = new List<Vector3>();

        for (int x = -4; x <= 5; x++)
        {
            for (int z = -4; z <= 5; z++)
            {
                for (int y = 1; y <= 8; y++)
                {
                    allPositions.Add(new Vector3(x, y, z));
                }
            }
        }

        // 2. 判断数量是否足够
        if (count > allPositions.Count)
        {
            Debug.LogError("请求的位置数量超出了可用位置总数！");
            return null;
        }

        // 3. 打乱位置列表
        ShuffleList(allPositions);

        // 4. 取前 count 个作为返回值
        return allPositions.GetRange(0, count);
    }
    public static void ShowOnlyChild(Transform parent, string childNameToShow)
    {
        if (parent == null || string.IsNullOrEmpty(childNameToShow))
            return;

        // 目标不存在时绝不能把所有子节点关掉
        if (parent.Find(childNameToShow) == null)
        {
            Transform fallback = null;
            for (int i = 0; i < AllBlockVisualNodeNames.Length; i++)
            {
                string name = AllBlockVisualNodeNames[i];
                if (name == childNameToShow)
                    continue;
                fallback = parent.Find(name);
                if (fallback != null)
                    break;
            }
            if (fallback == null)
                return;
            childNameToShow = fallback.name;
        }

        for (int i = 0; i < parent.childCount; i++)
        {
            Transform child = parent.GetChild(i);
            if (child == null) continue;
            if (child.name == FaceDigitChildName
                || child.name == GoldLaneRound.FaceRootName
                || child.name == GoldLaneRound.GlowRootName
                || child.name == DoubleDropFace.RootName
                || child.name == RangeBlastFace.RootName
                || child.name == PassiveRangeBlastFace.RootName
                || child.name == PassiveOmniClearFace.RootName
                || child.name == SkillMarkArt.FrameRootName
                || child.name == SkillMarkArt.GlowRootName
                || child.name == BlockMergeFace.RootName
                || child.name == RangeMergeFace.RootName
                || child.name == OmniClearFace.RootName
                || child.name == GlobalCollapseFace.RootName
                || child.name == ChainClearFace.RootName
                || child.name == ChainClearFace.GlowName
                || child.name == ChainClearFace.RouteFrameName
                || child.name == HouseSupplyPad.FaceRootName
                || child.name == HouseSupplyPad.GlowRootName
                || child.name == GoldRecycleFace.RootName
                || child.name == GoldRecycleFace.GlowRootName
                || child.name == GoldRecycleFace.SpinRootName
                || child.name == ViewDepthOcclusion.FaceFrameRootName)
                continue;
            child.gameObject.SetActive(child.name == childNameToShow);
        }
    }

    public static Transform GetBlockVisualRoot(Transform blockRoot)
    {
        if (blockRoot == null)
            return null;

        if (UsesCubewuC2Visual)
        {
            string subName = GetEndlessSchemeSubVisualName();
            Transform sub = FindDirectChildByName(blockRoot, subName)
                ?? FindDeepChildByName(blockRoot, subName);
            if (sub != null)
                return sub;
            for (int i = 0; i < EndlessSchemeSubVisualNames.Length; i++)
            {
                sub = FindDirectChildByName(blockRoot, EndlessSchemeSubVisualNames[i])
                    ?? FindDeepChildByName(blockRoot, EndlessSchemeSubVisualNames[i]);
                if (sub != null)
                    return sub;
            }
            return blockRoot;
        }

        string preferred = GetBlockVisualNodeName();
        Transform visual = blockRoot.Find(preferred);
        if (visual != null)
            return visual;

        // 缺目标节点时按 Cube0 → Cube1 → Cube2 → boom-temp 回退
        for (int i = 0; i < AllBlockVisualNodeNames.Length; i++)
        {
            string name = AllBlockVisualNodeNames[i];
            if (name == preferred)
                continue;
            visual = blockRoot.Find(name);
            if (visual != null)
                return visual;
        }

        return null;
    }

    public static void ShowBlockVisual(Transform blockRoot)
    {
        if (blockRoot == null)
            return;

        if (UsesCubewuC2Visual)
        {
            ShowEndlessBlockVisual(blockRoot);
            return;
        }

        Transform visual = GetBlockVisualRoot(blockRoot);
        if (visual == null)
            return;

        ShowOnlyChild(blockRoot, visual.name);
    }

    /// <summary>
    /// 无限模式：Cubewu 根下只亮 c2（方案切换只改色，不换节点）。
    /// </summary>
    static void ShowEndlessBlockVisual(Transform blockRoot)
    {
        if (blockRoot == null) return;

        string subName = GetEndlessSchemeSubVisualName();
        Transform target = FindDirectChildByName(blockRoot, subName);
        if (target == null)
        {
            for (int i = 0; i < EndlessSchemeSubVisualNames.Length; i++)
            {
                target = FindDirectChildByName(blockRoot, EndlessSchemeSubVisualNames[i]);
                if (target != null)
                {
                    subName = target.name;
                    break;
                }
            }
        }
        if (target == null)
            target = FindDeepChildByName(blockRoot, subName);

        if (target == null)
        {
            Debug.LogWarning("[GameUtils] Cubewu 下未找到 " + subName + "（c1/c2/c3）。block=" + blockRoot.name);
            return;
        }

        // 方案节点互斥；其它子节点（特效等）保持原样
        for (int i = 0; i < EndlessSchemeSubVisualNames.Length; i++)
        {
            string name = EndlessSchemeSubVisualNames[i];
            Transform child = FindDirectChildByName(blockRoot, name)
                ?? FindDeepChildByName(blockRoot, name);
            if (child == null) continue;
            child.gameObject.SetActive(child.name == subName);
        }
        target.gameObject.SetActive(true);
    }

    static Transform FindDirectChildByName(Transform parent, string childName)
    {
        if (parent == null || string.IsNullOrEmpty(childName)) return null;
        for (int i = 0; i < parent.childCount; i++)
        {
            Transform c = parent.GetChild(i);
            if (c != null && c.name == childName)
                return c;
        }
        return null;
    }

    static Transform FindDeepChildByName(Transform parent, string childName)
    {
        if (parent == null || string.IsNullOrEmpty(childName)) return null;
        for (int i = 0; i < parent.childCount; i++)
        {
            Transform c = parent.GetChild(i);
            if (c == null) continue;
            if (c.name == childName) return c;
            Transform deep = FindDeepChildByName(c, childName);
            if (deep != null) return deep;
        }
        return null;
    }

    /// <summary>无限模式切方案后：确保场上/预览/下落件亮 c2，再由上层刷统一色。</summary>
    public static void RefreshEndlessSchemeBlockVisuals()
    {
        if (!EndlessMode.Active) return;
        var pc = PlayerController.Instance;
        if (pc == null) return;

        RefreshBlockVisualList(pc.blocks);
        RefreshBlockVisualList(pc.clones);
        RefreshBlockVisualList(pc.PreviewBlocks);
    }

    static void RefreshBlockVisualList(System.Collections.Generic.IList<GameObject> list)
    {
        if (list == null) return;
        for (int i = 0; i < list.Count; i++)
        {
            GameObject b = list[i];
            if (b == null) continue;
            ShowBlockVisual(b.transform);
            foreach (Renderer renderer in GetBlockVisualRenderers(b.transform))
            {
                if (renderer != null)
                    renderer.SetPropertyBlock(null);
            }
        }
    }

    public static Transform GetBoomVisualRoot(Transform blockRoot)
    {
        if (blockRoot == null)
            return null;

        foreach (string name in BoomVisualNodeNames)
        {
            Transform boom = blockRoot.Find(name);
            if (boom != null)
                return boom;
        }

        for (int i = 0; i < blockRoot.childCount; i++)
        {
            Transform child = blockRoot.GetChild(i);
            if (child.name.StartsWith("boom", System.StringComparison.OrdinalIgnoreCase))
                return child;
        }

        return null;
    }

    public static void ShowBoomVisual(Transform blockRoot)
    {
        if (blockRoot == null)
            return;

        Transform visual = GetBlockVisualRoot(blockRoot);
        Transform boom = GetBoomVisualRoot(blockRoot);

        for (int i = 0; i < AllBlockVisualNodeNames.Length; i++)
        {
            Transform cube = blockRoot.Find(AllBlockVisualNodeNames[i]);
            if (cube != null)
                cube.gameObject.SetActive(false);
        }
        if (visual != null)
        {
            bool isNamedVisual = false;
            for (int i = 0; i < AllBlockVisualNodeNames.Length; i++)
            {
                if (visual.name == AllBlockVisualNodeNames[i])
                {
                    isNamedVisual = true;
                    break;
                }
            }
            if (!isNamedVisual)
                visual.gameObject.SetActive(false);
        }

        if (boom != null)
            boom.gameObject.SetActive(true);
        else if (visual != null)
            visual.gameObject.SetActive(true);
    }

    public static Renderer[] GetBlockVisualRenderers(Transform blockRoot)
    {
        if (blockRoot == null)
            return System.Array.Empty<Renderer>();

        Transform visual = GetBlockVisualRoot(blockRoot);
        if (visual == null)
            return System.Array.Empty<Renderer>();

        return visual.GetComponentsInChildren<Renderer>(true);
    }

    public static void SetBlockVisualColor(Transform blockRoot, Color color)
    {
        if (blockRoot == null)
            return;
        if (IsIndestructible(blockRoot) || IsClearHpBlock(blockRoot))
            return;

        // 强制主题色时不跳过：多排消除 / 统一玩法色必须可见
        if (!ForceGrayBlocks
            && (Cube0GlossyStyle.KeepPrefabMaterial || ChapterUtil.KeepsPrefabBlockMaterial))
        {
            Cube ch2 = blockRoot.GetComponent<Cube>();
            if (ch2 != null)
                ch2.setBlockColorType(GetBlockVisualColor(blockRoot));
            return;
        }

        // 主题色用强刷；普通路径仍偏哑光银白
        if (ForceGrayBlocks)
        {
            ForceSetBlockVisualColor(blockRoot, color);
            return;
        }

        foreach (Renderer renderer in GetBlockVisualRenderers(blockRoot))
        {
            if (renderer == null)
                continue;
            Material mat = renderer.material;
            ApplyMaterialColors(mat, color, Color.black);
            if (mat.HasProperty("_Metallic"))
                mat.SetFloat("_Metallic", 0.08f);
            if (mat.HasProperty("_Smoothness"))
                mat.SetFloat("_Smoothness", 0.55f);
        }

        Cube cube = blockRoot.GetComponent<Cube>();
        if (cube != null)
            cube.setBlockColorType(color);
    }

    /// <summary>通关改色用的 Renderer：优先外观节点，否则整棵方块上所有 Mesh/Skinned。</summary>
    public static List<Renderer> GetBlockRecolorRenderers(Transform blockRoot)
    {
        var list = new List<Renderer>(8);
        if (blockRoot == null) return list;

        if (s_indestructibleLookDepth == 0)
        {
            try { ShowBlockVisual(blockRoot); } catch { /* ignore */ }
        }

        Renderer[] fromVisual = GetBlockVisualRenderers(blockRoot);
        for (int i = 0; i < fromVisual.Length; i++)
        {
            if (fromVisual[i] != null && !IsFaceDecalRenderer(fromVisual[i]))
                list.Add(fromVisual[i]);
        }

        if (list.Count == 0)
        {
            var all = blockRoot.GetComponentsInChildren<Renderer>(true);
            for (int i = 0; i < all.Length; i++)
            {
                Renderer r = all[i];
                if (r == null || r is ParticleSystemRenderer || IsFaceDecalRenderer(r)) continue;
                list.Add(r);
            }
        }

        return list;
    }

    /// <summary>通关/主题色：强制改色（含自发光 + MPB），并写入 Cube.originalColor。</summary>
    public static void ForceSetBlockVisualColor(Transform blockRoot, Color color, float emissionScale = -1f)
    {
        if (blockRoot == null) return;
        // 关卡静态障碍
        if (IsIndestructible(blockRoot) || IsClearHpBlock(blockRoot)) return;
        // 无限模式特色块：主题色跳过（黑身由 ForceSetSpecialBlockBodyColor 写）
        if (EndlessSpecialBlocks.IsActiveSpecialVisual(blockRoot.gameObject)) return;

        ForceSetBlockVisualColorRaw(blockRoot, color, emissionScale);
    }

    /// <summary>无限模式特色块本体：强制刷成指定色（通常黑色），不受特色跳过逻辑影响。</summary>
    public static void ForceSetSpecialBlockBodyColor(Transform blockRoot, Color color)
    {
        if (blockRoot == null) return;
        ForceSetBlockVisualColorRaw(blockRoot, color, 0f, skipPrefabKeep: true);
    }

    static void ForceSetBlockVisualColorRaw(Transform blockRoot, Color color, float emissionScale = -1f, bool skipPrefabKeep = false)
    {
        if (blockRoot == null) return;

        // 第二章 Cube0：开局仍要刷统一玩法色（对象池会残留旧色）；
        // 连消主题色同样放行。无限模式方案色 / 障碍黑身也放行。
        if (!skipPrefabKeep && Cube0GlossyStyle.KeepPrefabMaterial && !ForceGrayBlocks
            && !ChapterUtil.IsChapter2
            && !(EndlessMode.Active && EndlessMode.UsesSchemeBlockColor))
        {
            Cube cubeKeep = blockRoot.GetComponent<Cube>();
            if (cubeKeep != null)
                cubeKeep.setBlockColorType(GetBlockVisualColor(blockRoot));
            return;
        }

        if (emissionScale < 0f)
            emissionScale = ThemeEmissionScale;

        // 第一章 / 第三章：上色前确保是「普通」材质（对象池可能还留着 Cube2 预制体材质）
        if (!skipPrefabKeep
            && !UsesCubewuC2Visual
            && !Cube0GlossyStyle.KeepPrefabMaterial
            && !ChapterUtil.KeepsPrefabBlockMaterial)
            ApplyChapter1StaticMaterial(blockRoot);

        color.a = 1f;
        Color emission = color * Mathf.Max(0f, emissionScale);

        // 第二章 Lit 样式走专用写入，避免只改 BaseColor 不够亮
        if (Chapter2BlockStyle.ShouldApply)
        {
            Chapter2BlockStyle.ApplyForcedColor(blockRoot, color);
            Cube cubeCh2 = blockRoot.GetComponent<Cube>();
            if (cubeCh2 != null)
            {
                cubeCh2.setBlockColorType(color);
                cubeCh2.prefabRestColor = color;
                cubeCh2.hasPrefabRestColor = true;
            }
            return;
        }

        var renderers = GetBlockRecolorRenderers(blockRoot);
        var mpb = new MaterialPropertyBlock();
        for (int i = 0; i < renderers.Count; i++)
        {
            Renderer renderer = renderers[i];
            if (renderer == null || IsFaceDecalRenderer(renderer)) continue;
            renderer.enabled = true;

            // 打断 GPU Instancing / sharedMaterial，确保每块独立可见色
            Material mat = renderer.material;
            if (mat != null)
                mat.enableInstancing = false;

            ApplyMaterialColors(mat, color, emission);
            if (mat != null && mat.HasProperty("_TintColor"))
                mat.SetColor("_TintColor", color);
            if (mat != null && mat.HasProperty("_EmissionColor"))
            {
                mat.EnableKeyword("_EMISSION");
                mat.globalIlluminationFlags = MaterialGlobalIlluminationFlags.RealtimeEmissive;
            }

            // Instancing 路径下再推一份 MPB，双保险
            renderer.GetPropertyBlock(mpb);
            if (mat != null && mat.HasProperty("_BaseColor"))
                mpb.SetColor("_BaseColor", color);
            if (mat != null && mat.HasProperty("_Color"))
                mpb.SetColor("_Color", color);
            mpb.SetColor("_EmissionColor", emission);
            renderer.SetPropertyBlock(mpb);
        }

        Cube cube = blockRoot.GetComponent<Cube>();
        if (cube != null)
        {
            cube.setBlockColorType(color);
            cube.prefabRestColor = color;
            cube.hasPrefabRestColor = true;
        }
        ViewDepthOcclusion.InvalidateFade(blockRoot);
    }

    /// <summary>爆炸粒子优先读通关改色后的 Cube.originalColor。</summary>
    public static Color GetBlockBurstColor(Transform blockRoot)
    {
        if (blockRoot == null) return Color.white;
        Cube cube = blockRoot.GetComponent<Cube>();
        if (cube != null && cube.originalColor.a > 0.01f && cube.originalColor.maxColorComponent > 0.02f)
            return cube.originalColor;
        return GetBlockVisualColor(blockRoot);
    }

    /// <summary>通关毛玻璃闪烁期间：同层同色（按 Y 层上色）。</summary>
    public static void TweenBlocksToVictoryColors(IList<GameObject> blocks, float duration = 1f)
    {
        if (blocks == null || blocks.Count == 0)
        {
            Debug.LogWarning("[GameUtils] TweenBlocksToVictoryColors：场上没有方块");
            return;
        }
        duration = Mathf.Max(0.05f, duration);

        Color[] palette =
        {
            new Color(0f, 0.94f, 1f),      // 电青
            new Color(1f, 0.92f, 0.08f),   // 电黄
            new Color(1f, 0.28f, 0.42f),   // 品红
            new Color(0.62f, 0.28f, 1f)    // 紫
        };

        // 层键从高到低排序，同层同色
        var layerKeys = new List<int>();
        var layerToColor = new Dictionary<int, Color>();
        for (int i = 0; i < blocks.Count; i++)
        {
            if (blocks[i] == null) continue;
            int key = GetBlockLayerKey(blocks[i].transform);
            if (!layerKeys.Contains(key))
                layerKeys.Add(key);
        }
        layerKeys.Sort(); // 低→高
        // 从下往上轮换调色板，保证同层同色
        for (int i = 0; i < layerKeys.Count; i++)
            layerToColor[layerKeys[i]] = palette[i % palette.Length];

        DOTween.Kill("VictoryRecolor");

        int tinted = 0;
        for (int i = 0; i < blocks.Count; i++)
        {
            GameObject b = blocks[i];
            if (b == null) continue;

            Transform root = b.transform;
            int key = GetBlockLayerKey(root);
            Color to = layerToColor.TryGetValue(key, out Color mapped) ? mapped : palette[0];

            Cube cube = b.GetComponent<Cube>();
            if (cube != null)
                cube.setBlockColorType(to);

            var renderers = GetBlockRecolorRenderers(root);
            if (renderers.Count == 0)
            {
                ForceSetBlockVisualColor(root, to);
                continue;
            }

            // 立刻先跳一点色，避免「完全看不出变色」
            ForceSetBlockVisualColor(root, Color.Lerp(GetBlockVisualColor(root), to, 0.35f));

            for (int r = 0; r < renderers.Count; r++)
            {
                Renderer renderer = renderers[r];
                if (renderer == null) continue;
                renderer.enabled = true;
                Material mat = renderer.material;
                string baseProp = GetBaseColorProperty(mat);
                Color fromBase = GetMaterialBaseColor(mat);
                Color fromEm = GetMaterialEmissionColor(mat);
                Color toEm = to * 0.55f;

                if (mat.HasProperty("_EmissionColor"))
                {
                    mat.EnableKeyword("_EMISSION");
                    mat.globalIlluminationFlags = MaterialGlobalIlluminationFlags.RealtimeEmissive;
                }

                float progress = 0f;
                Color captureTo = to;
                DOTween.To(() => progress, x =>
                {
                    progress = x;
                    if (mat == null) return;
                    Color c = Color.Lerp(fromBase, captureTo, x);
                    Color e = Color.Lerp(fromEm, toEm, x);
                    if (mat.HasProperty(baseProp))
                        mat.SetColor(baseProp, c);
                    mat.color = c;
                    if (mat.HasProperty("_TintColor"))
                        mat.SetColor("_TintColor", c);
                    if (mat.HasProperty("_EmissionColor"))
                        mat.SetColor("_EmissionColor", e);
                }, 1f, duration)
                    .SetEase(Ease.InOutSine)
                    .SetUpdate(true)
                    .SetId("VictoryRecolor")
                    .OnComplete(() =>
                    {
                        if (b != null)
                            ForceSetBlockVisualColor(b.transform, captureTo, 0.55f);
                    });
                tinted++;
            }
        }

        Debug.Log($"[GameUtils] 通关改色：blocks={blocks.Count} layers={layerKeys.Count} rendererTweens={tinted}");
    }

    /// <summary>按世界 Y 映射到层（与消行层逻辑一致）。</summary>
    public static int GetBlockLayerKey(Transform blockRoot, float tolerance = 0.05f)
    {
        if (blockRoot == null) return 0;
        return Mathf.RoundToInt(blockRoot.position.y / Mathf.Max(0.001f, tolerance));
    }

    public static List<GameObject> CollectFieldBlocks()
    {
        var set = new HashSet<GameObject>();
        var pc = PlayerController.Instance;
        if (pc != null)
        {
            AddRangeUnique(set, pc.blocks);
            AddRangeUnique(set, pc.clones);
            AddRangeUnique(set, pc.PreviewBlocks);
        }
        AddRangeUnique(set, PlayerController.AllBlocks);
        return new List<GameObject>(set);
    }

    public static Color GetBlockVisualColor(Transform blockRoot)
    {
        if (blockRoot == null)
            return Color.white;

        // 第二章 / 主题色：优先逻辑色，避免 sharedMaterial 与可见色不一致
        Cube cube = blockRoot.GetComponent<Cube>();
        if (cube != null
            && cube.originalColor.a > 0.01f
            && cube.originalColor.maxColorComponent > 0.02f
            && (ForceGrayBlocks || ChapterUtil.IsChapter2))
        {
            Color oc = cube.originalColor;
            oc.a = 1f;
            return oc;
        }

        Renderer[] renderers = GetBlockVisualRenderers(blockRoot);
        if (renderers.Length == 0 || renderers[0] == null)
            return Color.white;

        // 第二章读 sharedMaterial，避免 .material 实例化改到默认材质
        Material mat = ChapterUtil.KeepsPrefabBlockMaterial
            ? renderers[0].sharedMaterial
            : renderers[0].material;
        if (mat == null)
            return Color.white;
        return GetMaterialBaseColor(mat);
    }

    public static void ApplyLevelDownSpeed(float power, PlayerController player)
    {
        // 无限模式：自然下落只看大厅滑杆，不跟能量段 / 关卡表
        if (EndlessMode.Active)
        {
            EndlessMode.ApplyFallModeToStatus();
            ApplyLandingBounceFromScore(player);
            return;
        }

        var paramsData = StatusContant.levelConfig?.difficultyObject?.paramsData;
        if (paramsData?.downSpeed1 == null || paramsData.downSpeed2 == null)
            return;
        if (paramsData.downSpeed1.Length == 0 || paramsData.downSpeed2.Length == 0)
            return;

        int index = 0;
        if (power > 0.75f)
            index = 3;
        else if (power > 0.5f)
            index = 2;
        else if (power > 0.25f)
            index = 1;

        index = Mathf.Clamp(index, 0, paramsData.downSpeed1.Length - 1);
        index = Mathf.Clamp(index, 0, paramsData.downSpeed2.Length - 1);

        float fall = paramsData.downSpeed1[index] * Chapter3TimedClearMode.FallSpeedMultiplier;
        if (Level8PushWall.MatchesLevel7Platform || Level8PushWall.UsesChapter2TenBoard)
            fall = 0.005f;
        StatusContant.down1_speedTemp = fall;
        // 正在按 ↓ 快落 / Enter 加速时只改 Temp，松手/落地后再用加倍后的自然速度
        if (player == null || !player.IsFastDropAccelActive)
            StatusContant.down1_speed = fall;
        StatusContant.down2_speed = paramsData.downSpeed2[index];
        StatusContant.down2_speedTemp = paramsData.downSpeed2[index];

        // 落地回弹改由得分进度驱动，不再跟能量段绑定
        ApplyLandingBounceFromScore(player);
    }

    /// <summary>
    /// 落地回弹随本关得分进度切换：0–50%→1 无回弹，>50%→4 高块上跳。
    /// </summary>
    public static void ApplyLandingBounceFromScore(PlayerController player)
    {
        if (player == null) return;

        int goal = LevelGoalUtil.GetTargetScore();
        int score = Score2Manager.Instance != null ? Score2Manager.Instance.LogicalScore : 0;
        float ratio = goal > 0 ? (float)score / goal : 0f;

        if (ratio <= 0.5f)
            player.downType = 1;
        else
            player.downType = 4;
    }

    /// <summary>第一章 / 第三章：当前外观节点换成「普通」材质。</summary>
    public static void ApplyChapter1StaticMaterial(Transform blockRoot)
    {
        if (blockRoot == null) return;
        if (UsesCubewuC2Visual) return;
        if (Cube0GlossyStyle.KeepPrefabMaterial || ChapterUtil.KeepsPrefabBlockMaterial) return;
        if (IsIndestructible(blockRoot) || IsClearHpBlock(blockRoot)) return;

        Material chapter1Mat = PlayerController.Instance != null
            ? PlayerController.Instance.staticMaterial
            : null;
        if (chapter1Mat == null) return;

        foreach (Renderer renderer in GetBlockVisualRenderers(blockRoot))
        {
            if (renderer == null) continue;
            renderer.sharedMaterial = chapter1Mat;
            renderer.SetPropertyBlock(null);
        }
    }

    public static void SetBlockVisualMaterial(Transform blockRoot, Material material)
    {
        if (blockRoot == null)
            return;
        if (Cube0GlossyStyle.KeepPrefabMaterial || ChapterUtil.KeepsPrefabBlockMaterial)
        {
            // 预制体材质章：不换材质，但仍要能刷主题色
            if (ForceGrayBlocks && PlayColorThemeEnabled)
                ForceSetBlockVisualColor(blockRoot, ForcedPlayColor);
            return;
        }

        foreach (Renderer renderer in GetBlockVisualRenderers(blockRoot))
        {
            renderer.material = material;
            // 仅第一章默认材质「普通」锁哑光参数；技能材质保持原样
            if (!ChapterUtil.KeepsPrefabBlockMaterial
                && PlayerController.Instance != null
                && material == PlayerController.Instance.staticMaterial
                && !ForceGrayBlocks)
            {
                Material mat = renderer.material;
                if (mat.HasProperty("_Metallic"))
                    mat.SetFloat("_Metallic", 0.08f);
                if (mat.HasProperty("_Smoothness"))
                    mat.SetFloat("_Smoothness", 0.55f);
                if (mat.HasProperty("_EmissionColor"))
                {
                    mat.SetColor("_EmissionColor", Color.black);
                    mat.DisableKeyword("_EMISSION");
                }
            }
        }
        if (ForceGrayBlocks && PlayColorThemeEnabled)
            ForceSetBlockVisualColor(blockRoot, ForcedPlayColor);
        else if (PlayColorThemeEnabled
            && PlayerController.Instance != null
            && (material == PlayerController.Instance.staticMaterial
                || material == PlayerController.Instance.dynamicMaterial))
        {
            // 换材质后刷本局玩法色（进关鲜艳色 / 主题色），避免池内旧色残留
            ForceSetBlockVisualColor(blockRoot, GetActivePlayColor(), 0f);
        }
        else if (IsLevel1
            && PlayerController.Instance != null
            && material == PlayerController.Instance.staticMaterial)
        {
            ForceSetBlockVisualColor(blockRoot, Chapter1Level1BlockColor, 0f);
        }
    }

    static string GetBaseColorProperty(Material mat)
    {
        if (mat != null && mat.HasProperty("_BaseColor"))
            return "_BaseColor";
        return "_Color";
    }

    static Color GetMaterialBaseColor(Material mat)
    {
        if (mat == null)
            return Color.white;

        string baseProp = GetBaseColorProperty(mat);
        return mat.HasProperty(baseProp) ? mat.GetColor(baseProp) : mat.color;
    }

    static Color GetMaterialEmissionColor(Material mat)
    {
        if (mat != null && mat.HasProperty("_EmissionColor"))
            return mat.GetColor("_EmissionColor");
        return Color.black;
    }

    // 不再强制改 Metallic/Smoothness；主题色自发光用 ThemeEmissionScale
    public const float BlockRimEmissionScale = 0.08f;
    const float FallingRimEmissionScale = 0.04f;

    public static void ApplyBlockDepthLook(Material mat)
    {
        if (mat == null || mat.shader == null)
            return;

        string shaderName = mat.shader.name;
        if (!shaderName.Contains("Lit") && !shaderName.Contains("Universal"))
            return;

        if (mat.HasProperty("_ReceiveShadows"))
            mat.SetFloat("_ReceiveShadows", 1f);

        // 主题色模式：同步底色+自发光，避免后续 DepthLook 把发光压黑导致「没变色」
        if (ForceGrayBlocks)
        {
            ApplyMaterialColors(mat, ForcedPlayColor, ForcedPlayColor * ThemeEmissionScale);
            return;
        }

        Color baseColor = GetMaterialBaseColor(mat);
        if (mat.HasProperty("_EmissionColor"))
        {
            Color rimEmission = baseColor * BlockRimEmissionScale;
            if (GetMaterialEmissionColor(mat).maxColorComponent > rimEmission.maxColorComponent + 0.05f)
            {
                mat.SetColor("_EmissionColor", rimEmission);
                if (rimEmission.maxColorComponent > 0.001f)
                    mat.EnableKeyword("_EMISSION");
                else
                    mat.DisableKeyword("_EMISSION");
            }
            else
            {
                Color currentEmission = GetMaterialEmissionColor(mat);
                if (currentEmission.maxColorComponent < 0.35f)
                {
                    mat.SetColor("_EmissionColor", rimEmission);
                    if (rimEmission.maxColorComponent > 0.001f)
                        mat.EnableKeyword("_EMISSION");
                }
                else if (currentEmission.maxColorComponent > 0.001f)
                {
                    mat.EnableKeyword("_EMISSION");
                }
            }
        }
    }

    static void ApplyMaterialColors(Material mat, Color baseColor, Color emissionColor)
    {
        if (mat == null)
            return;

        string baseProp = GetBaseColorProperty(mat);
        if (mat.HasProperty(baseProp))
            mat.SetColor(baseProp, baseColor);
        mat.color = baseColor;

        if (mat.HasProperty("_EmissionColor"))
        {
            mat.SetColor("_EmissionColor", emissionColor);
            if (emissionColor.maxColorComponent > 0.001f)
                mat.EnableKeyword("_EMISSION");
            else
                mat.DisableKeyword("_EMISSION");
        }
    }

    static Color GetBlockRestColor(Transform blockRoot)
    {
        if (ForceGrayBlocks)
            return ForcedPlayColor;

        if (blockRoot == null)
            return Color.white;

        Cube cube = blockRoot.GetComponent<Cube>();
        if (cube != null && cube.originalColor.a > 0f)
            return cube.originalColor;

        Color fromMaterial = GetBlockVisualColor(blockRoot);
        if (cube != null)
            cube.setBlockColorType(fromMaterial);
        return fromMaterial;
    }

    public static void CaptureBlockRestColor(Transform blockRoot)
    {
        if (blockRoot == null)
            return;

        Cube cube = blockRoot.GetComponent<Cube>();
        if (cube == null)
            return;

        if (ForceGrayBlocks)
        {
            cube.setBlockColorType(ForcedPlayColor);
            return;
        }

        if (cube.originalColor.a > 0f)
            return;

        cube.setBlockColorType(GetBlockVisualColor(blockRoot));
    }

    public static void KillBlockColorTweens(Transform blockRoot)
    {
        if (blockRoot == null)
            return;

        DOTween.Kill(blockRoot, "FlashRed");
        DOTween.Kill(blockRoot, "LandingHighlight");
        DOTween.Kill(blockRoot, "ClearRowFlash");
        DOTween.Kill(blockRoot, "ClearStyleFlash");
        DOTween.Kill(blockRoot, "ClearPreviewBlink");
        DOTween.Kill(blockRoot, "SmartFillPulse");
        DOTween.Kill(blockRoot, MergeVictimGlowId);
        DOTween.Kill(blockRoot, HighStackRedBlinkId);
    }

    /// <summary>消除行立刻刷成随机主题色（粒子/碎块取色用）。第一关跳过。</summary>
    public static void PaintClearRowRandomColor(IList<GameObject> desList, Color color)
    {
        if (!PlayColorThemeEnabled) return;
        if (desList == null) return;
        color.a = 1f;
        float emis = Mathf.Max(0.2f, ThemeEmissionScale);
        for (int i = 0; i < desList.Count; i++)
        {
            GameObject b = desList[i];
            if (b == null) continue;
            KillBlockColorTweens(b.transform);
            ForceSetBlockVisualColor(b.transform, color, emis);
        }
    }

    public static void PlayFlashRed(Transform blockRoot, float duration = 0.3f)
    {
        // 碰壁不再改方块底色 / 发光（只保留音效与火花）
    }

    static void PulseBlockEmissionForWallHit(Transform blockRoot, float duration)
    {
        DOTween.Kill(blockRoot, "FlashRed");
        Color flash = new Color(1f, 0.15f, 0.12f, 1f);
        foreach (Renderer renderer in GetBlockVisualRenderers(blockRoot))
        {
            if (renderer == null) continue;
            Material mat = renderer.material;
            if (mat == null) continue;

            if (mat.HasProperty("_EmissionColor"))
            {
                Color e0 = mat.GetColor("_EmissionColor");
                mat.EnableKeyword("_EMISSION");
                mat.SetColor("_EmissionColor", flash * 2.2f);
                mat.DOColor(e0, "_EmissionColor", duration)
                    .SetEase(Ease.OutQuad)
                    .SetId("FlashRed")
                    .SetTarget(blockRoot);
            }

            string baseProp = GetBaseColorProperty(mat);
            if (!string.IsNullOrEmpty(baseProp) && mat.HasProperty(baseProp))
            {
                Color b0 = mat.GetColor(baseProp);
                Color mix = Color.Lerp(b0, flash, 0.65f);
                mat.SetColor(baseProp, mix);
                mat.DOColor(b0, baseProp, duration)
                    .SetEase(Ease.OutQuad)
                    .SetId("FlashRed")
                    .SetTarget(blockRoot);
            }
        }
    }

    /// <summary>撞墙短震动（弱于落地）。</summary>
    public static void PlayWallHitScreenShake()
    {
        if (HoldZoomCamera.IsHeld)
            return;
        Camera cam = Camera.main;
        if (cam == null)
            return;

        Transform rig = cam.transform.parent != null ? cam.transform.parent : cam.transform;
        DOTween.Kill(rig, "WallHitShake");
        rig.DOShakePosition(0.12f, 0.045f, 14, 90f, false, true)
            .SetUpdate(true)
            .SetId("WallHitShake")
            .SetTarget(rig);
        cam.transform.DOShakeRotation(0.12f, new Vector3(0.2f, 0.2f, 0f), 10, 90f, true)
            .SetUpdate(true);
    }

    public static void RestoreBlockVisualAppearance(Transform blockRoot)
    {
        if (blockRoot == null)
            return;

        KillBlockColorTweens(blockRoot);
        ClearIndestructibleState(blockRoot.gameObject);

        // 回池 / 恢复
        if (IsLevel1)
            ForceSetBlockVisualColor(blockRoot, Chapter1Level1BlockColor, 0f);
        else
        {
            Color play = GetActivePlayColor();
            ForceSetBlockVisualColor(blockRoot, play, ForceGrayBlocks ? ThemeEmissionScale : 0f);
        }
        ViewDepthOcclusion.ClearFromBlock(blockRoot);
    }

    public const float LandingHighlightDuration = 0.4f;
    public const float StampFlashDuration = 1f;
    public const float StampFlashAlbedoScale = 1.7f;
    public const float StampFlashEmissionScale = 8f;
    public const string SkillFaceDelayId = "SkillFaceDelay";
    public const string GoldStampDelayId = "GoldStampDelay";

    public static void PlayLandingHighlight(Transform blockRoot, float duration = 0.4f, float emissionScale = 1.6f, bool force = false)
    {
        if (blockRoot == null)
            return;
        // 第 3 关 Cube0 / 第二三章：普通落地闪色关掉；金币/技能贴图前仍强制闪一下
        if (!force && (Cube0GlossyStyle.KeepPrefabMaterial || ChapterUtil.KeepsPrefabBlockMaterial))
            return;

        CaptureBlockRestColor(blockRoot);
        DOTween.Kill(blockRoot, "FlashRed");
        DOTween.Kill(blockRoot, "LandingHighlight");

        Color restColor = GetBlockRestColor(blockRoot);

        Sequence seq = DOTween.Sequence();
        seq.SetId("LandingHighlight");
        seq.SetTarget(blockRoot);

        List<System.Action> restoreActions = new List<System.Action>();

        foreach (Renderer renderer in GetBlockVisualRenderers(blockRoot))
        {
            if (renderer == null || IsFaceDecalRenderer(renderer))
                continue;

            Material mat = renderer.material;
            string baseProp = GetBaseColorProperty(mat);
            Color originalBase = restColor;
            Color originalEmission = originalBase * BlockRimEmissionScale;
            // 普通落地：本色略提亮。技能贴图走 PlayClearStyleFlash，按方块原色发光。
            Color peakBase = Color.Lerp(originalBase, Color.white, 0.25f);
            Color highlightEmission = originalBase * emissionScale;

            ApplyMaterialColors(mat, originalBase, originalEmission);

            if (mat.HasProperty("_EmissionColor"))
                mat.EnableKeyword("_EMISSION");

            mat.SetColor(baseProp, peakBase);
            mat.color = peakBase;
            mat.SetColor("_EmissionColor", highlightEmission);

            seq.Join(mat.DOColor(originalBase, baseProp, duration).SetEase(Ease.OutQuad));
            if (mat.HasProperty("_EmissionColor"))
                seq.Join(mat.DOColor(originalEmission, "_EmissionColor", duration).SetEase(Ease.OutQuad));

            restoreActions.Add(() =>
            {
                Color finalBase = GetActivePlayColor();
                Cube cube = blockRoot.GetComponent<Cube>();
                if (cube != null)
                    cube.setBlockColorType(finalBase);
                float emis = ForceGrayBlocks ? ThemeEmissionScale : BlockRimEmissionScale;
                ApplyMaterialColors(mat, finalBase, finalBase * emis);
                ApplyBlockDepthLook(mat);
            });
        }

        if (restoreActions.Count == 0)
            return;

        seq.OnKill(() => RestoreLandingHighlight(restoreActions));
        seq.OnComplete(() => RestoreLandingHighlight(restoreActions));
    }

    static void RestoreLandingHighlight(List<System.Action> restoreActions)
    {
        if (restoreActions != null)
        {
            for (int i = 0; i < restoreActions.Count; i++)
                restoreActions[i]?.Invoke();
        }
        Level9LinePressure.Refresh(PlayerController.Instance);
    }

    /// <summary>瞬间贴上贴图，按方块本色拉高自发光，再 1 秒过渡回正常。</summary>
    public static void StampWithFlash(IList<GameObject> blocks, System.Action stamp)
    {
        if (blocks != null)
        {
            for (int i = 0; i < blocks.Count; i++)
            {
                GameObject b = blocks[i];
                if (b == null) continue;
                ShowBlockVisual(b.transform);
                CaptureBlockRestColor(b.transform);
            }
        }
        stamp?.Invoke();
        if (blocks == null) return;
        for (int i = 0; i < blocks.Count; i++)
        {
            GameObject b = blocks[i];
            if (b == null) continue;
            RevealFaceDecals(b.transform);
            PlayClearStyleFlash(b.transform, StampFlashDuration);
        }
    }

    /// <summary>技能/金币贴图闪：保持方块原色，大幅拉高自发光，再回到正常。</summary>
    public static void PlayClearStyleFlash(Transform blockRoot, float duration = 1f)
    {
        if (blockRoot == null) return;
        DOTween.Kill(blockRoot, "FlashRed");
        DOTween.Kill(blockRoot, "LandingHighlight");
        DOTween.Kill(blockRoot, "ClearStyleFlash");

        Color rest = GetBlockRestColor(blockRoot);
        rest.a = 1f;
        Color restEmis = rest * (ForceGrayBlocks ? ThemeEmissionScale : BlockRimEmissionScale);
        Color peak = rest * StampFlashAlbedoScale;
        peak.a = 1f;
        Color peakEmis = rest * StampFlashEmissionScale;

        Renderer[] rs = GetClearStyleRenderers(blockRoot);
        if (rs == null || rs.Length == 0)
            return;

        WriteClearStyleColors(rs, peak, peakEmis);

        Sequence seq = DOTween.Sequence().SetUpdate(true).SetId("ClearStyleFlash").SetTarget(blockRoot);
        seq.Append(DOVirtual.Float(0f, 1f, Mathf.Max(0.05f, duration), t =>
        {
            WriteClearStyleColors(rs, Color.Lerp(peak, rest, t), Color.Lerp(peakEmis, restEmis, t));
        }).SetEase(Ease.OutQuad));
        seq.OnKill(() => RestoreAfterClearStyleFlash(blockRoot, rest));
        seq.OnComplete(() => RestoreAfterClearStyleFlash(blockRoot, rest));
    }

    const string ClearPreviewBlinkId = "ClearPreviewBlink";

    /// <summary>开局将消的满行方块一闪一闪，提示玩家看哪些会消。</summary>
    public static void StartClearPreviewBlink(IList<GameObject> blocks)
    {
        StopClearPreviewBlink();
        if (blocks == null) return;
        for (int i = 0; i < blocks.Count; i++)
        {
            GameObject b = blocks[i];
            if (b == null) continue;
            CaptureBlockRestColor(b.transform);
            Color rest = GetBlockRestColor(b.transform);
            ClearHighlightColors(rest, out Color restEmis, out Color peak, out Color peakEmis);

            Renderer[] rs = GetClearStyleRenderers(b.transform);
            if (rs == null || rs.Length == 0)
                continue;

            Sequence seq = DOTween.Sequence()
                .SetUpdate(true)
                .SetId(ClearPreviewBlinkId)
                .SetTarget(b.transform)
                .SetLoops(-1, LoopType.Yoyo);
            seq.Append(DOVirtual.Float(0f, 1f, 0.36f, t =>
            {
                if (b == null) return;
                WriteClearStyleColors(rs, Color.Lerp(rest, peak, t), Color.Lerp(restEmis, peakEmis, t));
            }).SetEase(Ease.InOutSine));
            seq.OnKill(() =>
            {
                if (b != null)
                    RestoreAfterClearStyleFlash(b.transform, rest);
            });
        }
    }

    public static void StopClearPreviewBlink()
    {
        DOTween.Kill(ClearPreviewBlinkId);
    }

    static int s_skipClearBlinkRestore;

    /// <summary>消除预览同款高亮：本色拉向白、自发光约 8.5 倍。第 8 关灰色块改纯白，否则灰底看不出辉光。</summary>
    public static void ClearHighlightColors(Color rest, out Color restEmis, out Color peak, out Color peakEmis)
    {
        rest.a = 1f;
        restEmis = rest * (ForceGrayBlocks ? ThemeEmissionScale : BlockRimEmissionScale);
        if (UseWhiteClearGlow(rest))
        {
            peak = new Color(2.4f, 2.4f, 2.4f, 1f);
            peakEmis = new Color(32f, 32f, 32f, 1f);
            return;
        }
        peak = Color.Lerp(rest, Color.white, 0.96f);
        peak.a = 1f;
        peakEmis = Color.Lerp(rest, Color.white, 0.55f) * 8.5f;
    }

    static bool UseWhiteClearGlow(Color rest)
    {
        if (!ChapterUtil.UsesChapter2BlockColors)
            return false;
        Color g = Level8BlockColor;
        return Mathf.Abs(rest.r - g.r) < 0.14f
            && Mathf.Abs(rest.g - g.g) < 0.14f
            && Mathf.Abs(rest.b - g.b) < 0.14f;
    }

    public static void StartClearHighlightBlink(IList<GameObject> blocks, string tweenId)
    {
        StartClearHighlightBlink(blocks, tweenId, 0.36f);
    }

    public static void StartClearHighlightBlink(IList<GameObject> blocks, string tweenId, float period)
    {
        StartClearHighlightBlink(blocks, tweenId, period, 1f);
    }

    public static void StartClearHighlightBlink(IList<GameObject> blocks, string tweenId, float period, float intensity)
    {
        StartClearHighlightBlink(blocks, tweenId, period, intensity, 1f);
    }

    public static void StartClearHighlightBlink(IList<GameObject> blocks, string tweenId, float period, float intensity, float emissionMul)
    {
        KillClearHighlightBlink(tweenId, restore: false);
        if (blocks == null || string.IsNullOrEmpty(tweenId))
            return;
        float dur = Mathf.Max(0.08f, period);
        intensity = Mathf.Clamp01(intensity);
        emissionMul = Mathf.Max(0f, emissionMul);
        for (int i = 0; i < blocks.Count; i++)
        {
            GameObject b = blocks[i];
            if (b == null) continue;
            CaptureBlockRestColor(b.transform);
            Color rest = GetBlockRestColor(b.transform);
            ClearHighlightColors(rest, out Color restEmis, out Color fullPeak, out Color fullPeakEmis);
            fullPeak = Color.Lerp(rest, fullPeak, emissionMul);
            fullPeakEmis = Color.Lerp(restEmis, fullPeakEmis, emissionMul);
            Color peak = Color.Lerp(rest, fullPeak, intensity);
            Color peakEmis = Color.Lerp(restEmis, fullPeakEmis, intensity);
            Renderer[] rs = GetClearStyleRenderers(b.transform);
            if (rs == null || rs.Length == 0)
                continue;

            Sequence seq = DOTween.Sequence()
                .SetUpdate(true)
                .SetId(tweenId)
                .SetTarget(b.transform)
                .SetLoops(-1, LoopType.Yoyo);
            seq.Append(DOVirtual.Float(0f, 1f, dur, t =>
            {
                if (b == null) return;
                WriteClearStyleColors(rs, Color.Lerp(rest, peak, t), Color.Lerp(restEmis, peakEmis, t));
            }).SetEase(Ease.InOutSine));
            seq.OnKill(() =>
            {
                if (s_skipClearBlinkRestore > 0 || b == null) return;
                RestoreAfterClearStyleFlash(b.transform, rest);
            });
        }
    }

    /// <summary>智能填充闪烁。每帧读 SmartFillFace 的最亮比例，拖调试条立刻生效。</summary>
    public static void StartSmartFillBlink(IList<GameObject> blocks, string tweenId)
    {
        KillClearHighlightBlink(tweenId, restore: false);
        if (blocks == null || string.IsNullOrEmpty(tweenId))
            return;
        for (int i = 0; i < blocks.Count; i++)
        {
            GameObject b = blocks[i];
            if (b == null) continue;
            CaptureBlockRestColor(b.transform);
            Color rest = GetBlockRestColor(b.transform);
            rest.a = 1f;
            Color restEmis = rest * (ForceGrayBlocks ? ThemeEmissionScale : BlockRimEmissionScale);
            Renderer[] rs = GetClearStyleRenderers(b.transform);
            if (rs == null || rs.Length == 0)
                continue;

            Sequence seq = DOTween.Sequence()
                .SetUpdate(true)
                .SetId(tweenId)
                .SetTarget(b.transform)
                .SetLoops(-1, LoopType.Yoyo);
            seq.Append(DOVirtual.Float(0f, 1f, 0.36f, t =>
            {
                if (b == null) return;
                SmartFillPeak(rest, restEmis, out Color peak, out Color peakEmis);
                WriteClearStyleColors(rs, Color.Lerp(rest, peak, t), Color.Lerp(restEmis, peakEmis, t));
            }).SetEase(Ease.InOutSine));
            seq.OnKill(() =>
            {
                if (s_skipClearBlinkRestore > 0 || b == null) return;
                RestoreAfterClearStyleFlash(b.transform, rest);
            });
        }
    }

    /// <summary>飞出去时停在当前调试条的最亮档。</summary>
    public static void HoldSmartFillBlinkPeak(IList<GameObject> blocks)
    {
        if (blocks == null) return;
        for (int i = 0; i < blocks.Count; i++)
        {
            GameObject b = blocks[i];
            if (b == null) continue;
            CaptureBlockRestColor(b.transform);
            KillBlockColorTweens(b.transform);
            Color rest = GetBlockRestColor(b.transform);
            rest.a = 1f;
            Color restEmis = rest * (ForceGrayBlocks ? ThemeEmissionScale : BlockRimEmissionScale);
            SmartFillPeak(rest, restEmis, out Color peak, out Color peakEmis);
            WriteClearStyleColors(GetClearStyleRenderers(b.transform), peak, peakEmis);
        }
    }

    static void SmartFillPeak(Color rest, Color restEmis, out Color peak, out Color peakEmis)
    {
        ClearHighlightColors(rest, out _, out Color fullPeak, out Color fullPeakEmis);
        peak = fullPeak;
        peak.a = 1f;
        peakEmis = Color.Lerp(restEmis, fullPeakEmis, 0.16f);
    }

    public static void KillClearHighlightBlink(string tweenId, bool restore)
    {
        if (string.IsNullOrEmpty(tweenId)) return;
        if (!restore) s_skipClearBlinkRestore++;
        try
        {
            DOTween.Kill(tweenId);
        }
        finally
        {
            if (!restore) s_skipClearBlinkRestore--;
        }
    }

    public static void HoldClearHighlight(IList<GameObject> blocks)
    {
        HoldClearHighlight(blocks, 1f);
    }

    /// <param name="emissionMul">自发光相对消除高亮的倍率。1 为满亮。</param>
    public static void HoldClearHighlight(IList<GameObject> blocks, float emissionMul)
    {
        if (blocks == null) return;
        emissionMul = Mathf.Max(0f, emissionMul);
        for (int i = 0; i < blocks.Count; i++)
        {
            GameObject b = blocks[i];
            if (b == null) continue;
            CaptureBlockRestColor(b.transform);
            KillBlockColorTweens(b.transform);
            Color rest = GetBlockRestColor(b.transform);
            ClearHighlightColors(rest, out Color restEmis, out Color peak, out Color peakEmis);
            peak = Color.Lerp(rest, peak, emissionMul);
            peakEmis = Color.Lerp(restEmis, peakEmis, emissionMul);
            Renderer[] rs = GetClearStyleRenderers(b.transform);
            WriteClearStyleColors(rs, peak, peakEmis);
        }
    }

    /// <summary>多行消除：不拆碎块，场上原块拉到消除高亮后等回收消失。</summary>
    public static void PlayClearHighlightVanish(IList<GameObject> blocks)
    {
        if (blocks == null) return;
        for (int i = 0; i < blocks.Count; i++)
        {
            GameObject b = blocks[i];
            if (b == null || HouseSupplyPad.IsHouseClearBlock(b)) continue;
            ShowBlockVisual(b.transform);
        }
        HoldClearHighlight(blocks);
    }

    public static void RestoreClearHighlight(IList<GameObject> blocks)
    {
        if (blocks == null) return;
        for (int i = 0; i < blocks.Count; i++)
        {
            GameObject b = blocks[i];
            if (b == null) continue;
            RestoreAfterClearStyleFlash(b.transform, GetBlockRestColor(b.transform));
        }
    }

    public const string MergeVictimGlowId = "MergeVictimGlow";

    /// <summary>范围/方位合并：先把将被吸走的方块拉到辉光峰值并保持，再由吸收动画带走。</summary>
    public static void PlayMergeVictimGlow(IList<GameObject> blocks, float rise = 0.22f)
    {
        KillMergeVictimGlow();
        if (blocks == null) return;
        rise = Mathf.Max(0.05f, rise);
        for (int i = 0; i < blocks.Count; i++)
        {
            GameObject b = blocks[i];
            if (b == null) continue;
            CaptureBlockRestColor(b.transform);
            KillBlockColorTweens(b.transform);
            Color rest = GetBlockRestColor(b.transform);
            ClearHighlightColors(rest, out Color restEmis, out Color peak, out Color peakEmis);
            Renderer[] rs = GetClearStyleRenderers(b.transform);
            if (rs == null || rs.Length == 0)
                continue;

            Sequence seq = DOTween.Sequence()
                .SetUpdate(true)
                .SetId(MergeVictimGlowId)
                .SetTarget(b.transform);
            seq.Append(DOVirtual.Float(0f, 1f, rise, t =>
            {
                if (b == null) return;
                WriteClearStyleColors(rs, Color.Lerp(rest, peak, t), Color.Lerp(restEmis, peakEmis, t));
            }).SetEase(Ease.OutCubic));
            seq.OnComplete(() =>
            {
                if (b == null) return;
                WriteClearStyleColors(rs, peak, peakEmis);
            });
        }
    }

    public static void KillMergeVictimGlow()
    {
        DOTween.Kill(MergeVictimGlowId);
    }

    static Renderer[] GetClearStyleRenderers(Transform blockRoot)
    {
        if (blockRoot == null)
            return System.Array.Empty<Renderer>();
        Transform visual = GetBlockVisualRoot(blockRoot);
        return visual != null
            ? visual.GetComponentsInChildren<Renderer>(true)
            : blockRoot.GetComponentsInChildren<Renderer>(true);
    }

    static readonly MaterialPropertyBlock s_clearStyleMpb = new MaterialPropertyBlock();

    static void WriteClearStyleColors(Renderer[] rs, Color baseCol, Color emis)
    {
        if (rs == null) return;
        baseCol.a = 1f;
        MaterialPropertyBlock mpb = s_clearStyleMpb;
        for (int i = 0; i < rs.Length; i++)
        {
            Renderer r = rs[i];
            if (r == null || r is SpriteRenderer || r is ParticleSystemRenderer || IsFaceDecalRenderer(r))
                continue;
            r.enabled = true;
            Material mat = r.material;
            if (mat == null) continue;
            mat.enableInstancing = false;
            ApplyMaterialColors(mat, baseCol, emis);
            if (mat.HasProperty("_EmissionColor"))
            {
                mat.EnableKeyword("_EMISSION");
                mat.globalIlluminationFlags = MaterialGlobalIlluminationFlags.RealtimeEmissive;
            }
            r.GetPropertyBlock(mpb);
            if (mat.HasProperty("_BaseColor"))
                mpb.SetColor("_BaseColor", baseCol);
            if (mat.HasProperty("_Color"))
                mpb.SetColor("_Color", baseCol);
            mpb.SetColor("_EmissionColor", emis);
            r.SetPropertyBlock(mpb);
        }
    }

    static void RestoreAfterClearStyleFlash(Transform blockRoot, Color rest)
    {
        if (blockRoot == null) return;
        if (ForceGrayBlocks)
            rest = ForcedPlayColor;
        rest.a = 1f;
        ForceSetBlockVisualColorRaw(blockRoot, rest, ForceGrayBlocks ? ThemeEmissionScale : BlockRimEmissionScale, skipPrefabKeep: true);
        RevealFaceDecals(blockRoot);
    }

    static readonly Dictionary<string, Texture2D> s_stampTex = new Dictionary<string, Texture2D>();

    public static Texture2D LoadSkillFaceTexture(string resourcesPath)
    {
        if (string.IsNullOrEmpty(resourcesPath))
            return null;
        if (s_stampTex.TryGetValue(resourcesPath, out Texture2D cached) && cached != null)
            return cached;
        Texture2D src = Resources.Load<Texture2D>(resourcesPath);
        if (src == null)
        {
            Sprite sp = Resources.Load<Sprite>(resourcesPath);
            if (sp != null)
                src = sp.texture;
        }
        if (src == null)
            return null;
        Texture2D stamp = MakeStampTexture(src);
        s_stampTex[resourcesPath] = stamp;
        return stamp;
    }

    /// <summary>白底线稿抠白、已有透明通道则原样拷贝，避免透明像素 RGB=黑被不透明着色器画成黑块。</summary>
    static Texture2D MakeStampTexture(Texture2D src)
    {
        Color32[] px;
        try
        {
            px = src.GetPixels32();
        }
        catch
        {
            return src;
        }

        int n = px.Length;
        bool anyClear = false;
        for (int i = 0; i < n; i++)
        {
            if (px[i].a < 8)
            {
                anyClear = true;
                break;
            }
        }

        if (!anyClear)
        {
            int corner = (px[0].r + px[0].g + px[0].b) / 3;
            bool lightBg = corner > 180;
            for (int i = 0; i < n; i++)
            {
                Color32 c = px[i];
                int l = (c.r + c.g + c.b) / 3;
                if (lightBg)
                {
                    float t = Mathf.InverseLerp(200f, 40f, l);
                    byte a = (byte)Mathf.Clamp(Mathf.RoundToInt(t * 255f), 0, 255);
                    px[i] = new Color32(255, 255, 255, a);
                }
                else
                {
                    float t = Mathf.InverseLerp(20f, 80f, l);
                    byte a = (byte)Mathf.Clamp(Mathf.RoundToInt(t * 255f), 0, 255);
                    px[i] = new Color32(c.r, c.g, c.b, a);
                }
            }
        }

        var tex = new Texture2D(src.width, src.height, TextureFormat.RGBA32, false);
        tex.filterMode = FilterMode.Bilinear;
        tex.wrapMode = TextureWrapMode.Clamp;
        tex.name = src.name + "_stamp";
        tex.SetPixels32(px);
        tex.Apply(false, false);
        return tex;
    }

    /// <summary>技能/金币面贴显示权重，高于方块本体（sortingOrder 5）。</summary>
    public const int FaceDecalSortOrder = 88;

    /// <summary>技能/金币面贴：Unlit 四方形片贴在方块外侧，避免 SpriteRenderer 在 3D 里看不见。</summary>
    public static void ApplyBlockFaceDecals(Transform blockRoot, string rootName, Texture tex, float faceSize = 0.96f, float eps = 0.016f)
    {
        if (blockRoot == null || tex == null || string.IsNullOrEmpty(rootName))
            return;
        Transform root = EnsureFaceDecalRoot(blockRoot, rootName);
        GetBlockFaceLayout(blockRoot, out Vector3 center, out Vector3 ext);
        Material mat = MakeFaceDecalMat(tex, rootName);
        PlaceFaceDecal(root, "Z+", mat, faceSize, center + new Vector3(0f, 0f, ext.z + eps), Quaternion.LookRotation(Vector3.forward));
        PlaceFaceDecal(root, "Z-", mat, faceSize, center + new Vector3(0f, 0f, -ext.z - eps), Quaternion.LookRotation(Vector3.back));
        PlaceFaceDecal(root, "X+", mat, faceSize, center + new Vector3(ext.x + eps, 0f, 0f), Quaternion.LookRotation(Vector3.right));
        PlaceFaceDecal(root, "X-", mat, faceSize, center + new Vector3(-ext.x - eps, 0f, 0f), Quaternion.LookRotation(Vector3.left));
        PlaceFaceDecal(root, "Y+", mat, faceSize, center + new Vector3(0f, ext.y + eps, 0f), Quaternion.LookRotation(Vector3.up));
        root.gameObject.SetActive(true);
        if (SkillMarkArt.IsSkillIconRoot(rootName))
            SkillMarkArt.ApplyCubeKindFrame(blockRoot, SkillMarkArt.IsPassiveSkillRoot(rootName));
    }

    public static void RevealFaceDecals(Transform blockRoot)
    {
        if (blockRoot == null) return;
        Cube cube = blockRoot.GetComponent<Cube>();
        bool gold = cube != null && cube.goldCoinStamped;
        bool digit = cube != null && cube.faceDigit != -1;

        SetDirectChildActive(blockRoot, GoldLaneRound.FaceRootName, gold);
        SetDirectChildActive(blockRoot, GoldLaneRound.GlowRootName, gold);
        RevealHouseAndRecycleDecals(blockRoot);
        SetDirectChildActive(blockRoot, DoubleDropFace.RootName, cube != null && cube.doubleDropStamped);
        SetDirectChildActive(blockRoot, RangeBlastFace.RootName, cube != null && cube.rangeBlastStamped);
        SetDirectChildActive(blockRoot, PassiveRangeBlastFace.RootName, cube != null && cube.passiveRangeBlastStamped);
        SetDirectChildActive(blockRoot, PassiveOmniClearFace.RootName, cube != null && cube.passiveOmniClearStamped);
        bool activeSkillStamp = cube != null && (cube.doubleDropStamped || cube.rangeBlastStamped
            || cube.blockMergeStamped || cube.rangeMergeStamped
            || cube.omniClearStamped || cube.globalCollapseStamped || cube.chainClearStamped);
        SetDirectChildActive(blockRoot, SkillMarkArt.FrameRootName, activeSkillStamp);
        SetDirectChildActive(blockRoot, SkillMarkArt.GlowRootName, cube != null && cube.HasPassiveSkillStamp);
        SetDirectChildActive(blockRoot, BlockMergeFace.RootName, cube != null && cube.blockMergeStamped);
        SetDirectChildActive(blockRoot, RangeMergeFace.RootName, cube != null && cube.rangeMergeStamped);
        SetDirectChildActive(blockRoot, OmniClearFace.RootName, cube != null && cube.omniClearStamped);
        SetDirectChildActive(blockRoot, GlobalCollapseFace.RootName, cube != null && cube.globalCollapseStamped);
        SetDirectChildActive(blockRoot, ChainClearFace.RootName, cube != null && cube.chainClearStamped);

        if (digit)
            SetDirectChildActive(blockRoot, BlockFaceDigit.RootName, true);
        else
            BlockFaceDigit.Clear(blockRoot.gameObject);
    }

    /// <summary>只藏面贴，不清标记。0° 平视 / 传递高亮替换外形时用。</summary>
    public static void HideFaceDecals(Transform blockRoot)
    {
        if (blockRoot == null) return;
        HideDirectChild(blockRoot, GoldLaneRound.FaceRootName);
        HideDirectChild(blockRoot, GoldLaneRound.GlowRootName);
        HideDirectChild(blockRoot, DoubleDropFace.RootName);
        HideDirectChild(blockRoot, RangeBlastFace.RootName);
        HideDirectChild(blockRoot, PassiveRangeBlastFace.RootName);
        HideDirectChild(blockRoot, PassiveOmniClearFace.RootName);
        HideDirectChild(blockRoot, SkillMarkArt.FrameRootName);
        HideDirectChild(blockRoot, SkillMarkArt.GlowRootName);
        HideDirectChild(blockRoot, BlockMergeFace.RootName);
        HideDirectChild(blockRoot, RangeMergeFace.RootName);
        HideDirectChild(blockRoot, OmniClearFace.RootName);
        HideDirectChild(blockRoot, GlobalCollapseFace.RootName);
        HideDirectChild(blockRoot, ChainClearFace.RootName);
        HideDirectChild(blockRoot, BlockFaceDigit.RootName);
        PlayerController pc = PlayerController.Instance;
        if (pc != null && pc.IsFlatViewPitch())
            RevealHouseAndRecycleDecals(blockRoot);
        else
        {
            HideDirectChild(blockRoot, HouseSupplyPad.FaceRootName);
            HideDirectChild(blockRoot, HouseSupplyPad.GlowRootName);
            HideDirectChild(blockRoot, GoldRecycleFace.RootName);
            HideDirectChild(blockRoot, GoldRecycleFace.GlowRootName);
            HideDirectChild(blockRoot, GoldRecycleFace.SpinRootName);
        }
    }

    /// <summary>0° 平视也保留房子 / 回收的闪烁面贴，不换成静态框。</summary>
    public static void RevealHouseAndRecycleDecals(Transform blockRoot)
    {
        if (blockRoot == null)
            return;
        Cube cube = blockRoot.GetComponent<Cube>();
        bool house = cube != null && cube.houseStamped;
        bool recycle = cube != null && cube.goldRecycleStamped;
        EnableDecalRoot(blockRoot, HouseSupplyPad.FaceRootName, house);
        EnableDecalRoot(blockRoot, HouseSupplyPad.GlowRootName, house);
        EnableDecalRoot(blockRoot, GoldRecycleFace.RootName, recycle);
        EnableDecalRoot(blockRoot, GoldRecycleFace.GlowRootName, recycle);
        EnableDecalRoot(blockRoot, GoldRecycleFace.SpinRootName, recycle);
    }

    /// <summary>0° 平视：只取这块当前还有效的图标（金币/房子/数字/当前技能），不扫对象池里关掉的旧技能面。</summary>
    public static bool TryGetFaceStampTexture(Transform blockRoot, out Texture tex, out float faceSize)
    {
        tex = null;
        faceSize = 0.52f;
        if (blockRoot == null) return false;
        Cube cube = blockRoot.GetComponent<Cube>();
        if (cube == null) return false;

        if (cube.goldRecycleStamped || cube.houseStamped)
            return false;
        if (cube.goldCoinStamped && TryStampTex(blockRoot, GoldLaneRound.FaceRootName, out tex, out faceSize))
            return true;
        if (cube.faceDigit == -2 && TryStampTex(blockRoot, BlockFaceDigit.RootName, out tex, out faceSize))
            return true;

        if (cube.doubleDropStamped && TryStampTex(blockRoot, DoubleDropFace.RootName, out tex, out faceSize))
            return true;
        if (cube.rangeBlastStamped && TryStampTex(blockRoot, RangeBlastFace.RootName, out tex, out faceSize))
            return true;
        if (cube.blockMergeStamped && TryStampTex(blockRoot, BlockMergeFace.RootName, out tex, out faceSize))
            return true;
        if (cube.rangeMergeStamped && TryStampTex(blockRoot, RangeMergeFace.RootName, out tex, out faceSize))
            return true;
        if (cube.omniClearStamped && TryStampTex(blockRoot, OmniClearFace.RootName, out tex, out faceSize))
            return true;
        if (cube.globalCollapseStamped && TryStampTex(blockRoot, GlobalCollapseFace.RootName, out tex, out faceSize))
            return true;
        if (cube.chainClearStamped && TryStampTex(blockRoot, ChainClearFace.RootName, out tex, out faceSize))
            return true;
        if (cube.passiveRangeBlastStamped && TryStampTex(blockRoot, PassiveRangeBlastFace.RootName, out tex, out faceSize))
            return true;
        if (cube.passiveOmniClearStamped && TryStampTex(blockRoot, PassiveOmniClearFace.RootName, out tex, out faceSize))
            return true;
        return false;
    }

    static bool TryStampTex(Transform blockRoot, string rootName, out Texture tex, out float faceSize)
    {
        tex = null;
        faceSize = 0.52f;
        Transform root = FindDirectChild(blockRoot, rootName);
        if (root == null) return false;
        MeshRenderer[] rs = root.GetComponentsInChildren<MeshRenderer>(true);
        for (int r = 0; r < rs.Length; r++)
        {
            MeshRenderer mr = rs[r];
            if (mr == null) continue;
            Material mat = mr.sharedMaterial;
            Texture t = mat != null ? mat.mainTexture : null;
            if (t == null && mat != null && mat.HasProperty("_MainTex"))
                t = mat.GetTexture("_MainTex");
            if (t == null) continue;
            tex = t;
            float s = mr.transform.localScale.x;
            if (s > 0.05f && s < 2f)
                faceSize = s;
            if (faceSize < 0.52f)
                faceSize = 0.52f;
            return true;
        }
        return false;
    }

    static void SetDirectChildActive(Transform parent, string childName, bool on)
    {
        EnableDecalRoot(parent, childName, on);
    }

    static void EnableDecalRoot(Transform parent, string childName, bool on)
    {
        Transform t = FindDirectChild(parent, childName);
        if (t == null)
            return;
        t.gameObject.SetActive(on);
        if (!on)
            return;
        Renderer[] rs = t.GetComponentsInChildren<Renderer>(true);
        for (int i = 0; i < rs.Length; i++)
        {
            if (rs[i] != null)
                rs[i].forceRenderingOff = false;
        }
    }

    public static Transform FindDirectChild(Transform parent, string name)
    {
        if (parent == null || string.IsNullOrEmpty(name)) return null;
        for (int i = 0; i < parent.childCount; i++)
        {
            Transform c = parent.GetChild(i);
            if (c != null && c.name == name)
                return c;
        }
        return null;
    }

    public static void HideDirectChild(Transform parent, string name)
    {
        Transform t = FindDirectChild(parent, name);
        if (t != null)
            t.gameObject.SetActive(false);
    }

    public static bool IsHouseOrRecycleDecalRenderer(Renderer r)
    {
        Transform t = r != null ? r.transform : null;
        while (t != null)
        {
            string n = t.name;
            if (n == HouseSupplyPad.FaceRootName || n == HouseSupplyPad.GlowRootName
                || n == GoldRecycleFace.RootName || n == GoldRecycleFace.GlowRootName
                || n == GoldRecycleFace.SpinRootName)
                return true;
            t = t.parent;
        }
        return false;
    }

    public static bool IsFaceDecalRenderer(Renderer r)
    {
        Transform t = r != null ? r.transform : null;
        while (t != null)
        {
            string n = t.name;
            if (n == DoubleDropFace.RootName || n == RangeBlastFace.RootName
                || n == PassiveRangeBlastFace.RootName
                || n == PassiveOmniClearFace.RootName
                || n == SkillMarkArt.FrameRootName || n == SkillMarkArt.GlowRootName
                || n == BlockMergeFace.RootName || n == RangeMergeFace.RootName                 || n == OmniClearFace.RootName
                || n == GlobalCollapseFace.RootName
                || n == ChainClearFace.RootName
                || n == ChainClearFace.GlowName
                || n == ChainClearFace.RouteFrameName
                || n == GoldLaneRound.FaceRootName || n == GoldLaneRound.GlowRootName || n == BlockFaceDigit.RootName
                || n == HouseSupplyPad.FaceRootName || n == HouseSupplyPad.GlowRootName
                || n == GoldRecycleFace.RootName || n == GoldRecycleFace.GlowRootName
                || n == GoldRecycleFace.SpinRootName
                || n == ViewDepthOcclusion.FaceFrameRootName)
                return true;
            t = t.parent;
        }
        return false;
    }

    static Transform EnsureFaceDecalRoot(Transform blockRoot, string rootName)
    {
        Transform root = FindDirectChild(blockRoot, rootName);
        if (root != null)
        {
            root.gameObject.SetActive(true);
            return root;
        }
        var go = new GameObject(rootName);
        go.layer = blockRoot.gameObject.layer;
        go.transform.SetParent(blockRoot, false);
        go.transform.localPosition = Vector3.zero;
        go.transform.localRotation = Quaternion.identity;
        go.transform.localScale = Vector3.one;
        return go.transform;
    }

    static void PlaceFaceDecal(Transform root, string faceName, Material mat, float faceSize, Vector3 localPos, Quaternion localRot)
    {
        Transform face = FindDirectChild(root, faceName);
        MeshFilter mf;
        MeshRenderer mr;
        if (face == null)
        {
            var go = new GameObject(faceName);
            go.layer = root.gameObject.layer;
            face = go.transform;
            face.SetParent(root, false);
            mf = go.AddComponent<MeshFilter>();
            mr = go.AddComponent<MeshRenderer>();
        }
        else
        {
            face.gameObject.SetActive(true);
            mf = face.GetComponent<MeshFilter>();
            if (mf == null) mf = face.gameObject.AddComponent<MeshFilter>();
            mr = face.GetComponent<MeshRenderer>();
            if (mr == null) mr = face.gameObject.AddComponent<MeshRenderer>();
            var sr = face.GetComponent<SpriteRenderer>();
            if (sr != null)
                sr.enabled = false;
        }

        face.localPosition = localPos;
        face.localRotation = localRot;
        face.localScale = new Vector3(faceSize, faceSize, faceSize);
        mf.sharedMesh = GetFaceDecalQuad();
        mr.sharedMaterial = mat;
        mr.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
        mr.receiveShadows = false;
        mr.sortingOrder = FaceDecalSortOrder;
        mr.enabled = true;
    }

    static Mesh s_faceDecalQuad;
    static Mesh GetFaceDecalQuad()
    {
        if (s_faceDecalQuad != null)
        {
            if (s_faceDecalQuad.colors == null || s_faceDecalQuad.colors.Length != 4)
                s_faceDecalQuad.colors = new[] { Color.white, Color.white, Color.white, Color.white };
            return s_faceDecalQuad;
        }
        var mesh = new Mesh { name = "SkillFaceQuad" };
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
        mesh.colors = new[] { Color.white, Color.white, Color.white, Color.white };
        mesh.RecalculateNormals();
        mesh.RecalculateBounds();
        s_faceDecalQuad = mesh;
        return s_faceDecalQuad;
    }

    static Shader s_faceDecalShader;
    static readonly Dictionary<int, Material> s_faceDecalMats = new Dictionary<int, Material>(16);

    static Shader GetFaceDecalShader()
    {
        if (s_faceDecalShader != null) return s_faceDecalShader;
        s_faceDecalShader = PlayerShaderUtil.GetStampAlpha();
        if (s_faceDecalShader == null) s_faceDecalShader = Shader.Find("Sprites/Default");
        if (s_faceDecalShader == null) s_faceDecalShader = Shader.Find("Custom/UnlitTextureNoFog");
        if (s_faceDecalShader == null) s_faceDecalShader = Shader.Find("Universal Render Pipeline/Unlit");
        if (s_faceDecalShader == null) s_faceDecalShader = Shader.Find("Unlit/Texture");
        return s_faceDecalShader;
    }

    static Material MakeFaceDecalMat(Texture tex, string name)
    {
        int key = (tex != null ? tex.GetInstanceID() : 0);
        key = key * 397 ^ (name != null ? name.GetHashCode() : 0);
        if (s_faceDecalMats.TryGetValue(key, out Material cached) && cached != null)
        {
            cached.renderQueue = 3100;
            return cached;
        }

        Shader sh = GetFaceDecalShader();
        Material mat;
        if (sh != null)
            mat = new Material(sh) { name = name + "Decal" };
        else
            mat = PlayerShaderUtil.NewTextureMat(tex, name + "Decal");
        if (mat == null) return null;
        if (mat.HasProperty("_BaseColor")) mat.SetColor("_BaseColor", Color.white);
        if (mat.HasProperty("_Color")) mat.SetColor("_Color", Color.white);
        mat.color = Color.white;
        if (tex != null)
        {
            if (mat.HasProperty("_BaseMap")) mat.SetTexture("_BaseMap", tex);
            if (mat.HasProperty("_MainTex")) mat.SetTexture("_MainTex", tex);
            mat.mainTexture = tex;
        }
        mat.renderQueue = 3100;
        s_faceDecalMats[key] = mat;
        return mat;
    }

    public static void GetBlockFaceLayout(Transform blockRoot, out Vector3 center, out Vector3 ext)
    {
        center = Vector3.zero;
        ext = new Vector3(0.5f, 0.5f, 0.5f);
        Renderer[] rs = GetBlockVisualRenderers(blockRoot);
        bool any = false;
        Bounds localBounds = new Bounds(Vector3.zero, Vector3.one);
        for (int i = 0; i < rs.Length; i++)
        {
            Renderer r = rs[i];
            if (r == null || r is SpriteRenderer || IsFaceDecalRenderer(r)) continue;
            MeshFilter mf = r.GetComponent<MeshFilter>();
            if (mf == null || mf.sharedMesh == null) continue;
            Bounds mb = mf.sharedMesh.bounds;
            Transform tr = r.transform;
            Vector3 e = mb.extents;
            Vector3[] corners =
            {
                mb.center + new Vector3( e.x,  e.y,  e.z),
                mb.center + new Vector3( e.x,  e.y, -e.z),
                mb.center + new Vector3( e.x, -e.y,  e.z),
                mb.center + new Vector3( e.x, -e.y, -e.z),
                mb.center + new Vector3(-e.x,  e.y,  e.z),
                mb.center + new Vector3(-e.x,  e.y, -e.z),
                mb.center + new Vector3(-e.x, -e.y,  e.z),
                mb.center + new Vector3(-e.x, -e.y, -e.z),
            };
            for (int c = 0; c < corners.Length; c++)
            {
                Vector3 local = blockRoot.InverseTransformPoint(tr.TransformPoint(corners[c]));
                if (!any)
                {
                    localBounds = new Bounds(local, Vector3.zero);
                    any = true;
                }
                else
                    localBounds.Encapsulate(local);
            }
        }
        if (!any) return;
        center = localBounds.center;
        ext = localBounds.extents;
        if (ext.x < 0.05f) ext.x = 0.5f;
        if (ext.y < 0.05f) ext.y = 0.5f;
        if (ext.z < 0.05f) ext.z = 0.5f;
    }

    public static void PlayLandingScreenShake()
    {
        if (HoldZoomCamera.IsHeld)
            return;
        Camera cam = Camera.main;
        if (cam == null)
            return;

        Transform rig = cam.transform.parent != null ? cam.transform.parent : cam.transform;
        DOTween.Kill("LandingScreenShake");
        rig.DOShakePosition(0.2f, 0.075f, 12, 90f, false, true)
            .SetUpdate(true)
            .SetId("LandingScreenShake");
        cam.transform.DOShakeRotation(0.2f, new Vector3(0.375f, 0.375f, 0f), 10, 90f, true)
            .SetUpdate(true)
            .SetId("LandingScreenShake");
    }

    public static void ShowBlockClearScore(int scoreGained, int scorePerBlock = 1, int combo = 1, int lineCount = 1)
    {
        ComboPraiseText.ShowForClear(combo, lineCount);
    }

    public static void InitializeBlockVisual(GameObject block, BlockColorType colorType, bool castShadows = true)
    {
        if (block == null)
            return;

        Cube attr = block.GetComponent<Cube>();
        if (attr == null)
            attr = block.AddComponent<Cube>();
        attr.ColorType = colorType;
        attr.ClearStampFlags();

        ShowBlockVisual(block.transform);
        ViewDepthOcclusion.ClearFromBlock(block.transform);

        try
        {
        if (UsesCubewuC2Visual)
        {
            Renderer[] endlessRs = GetBlockVisualRenderers(block.transform);
            foreach (Renderer renderer in endlessRs)
            {
                if (renderer == null) continue;
                renderer.SetPropertyBlock(null);
                renderer.sortingOrder = 5;
                renderer.shadowCastingMode = castShadows ? ShadowCastingMode.On : ShadowCastingMode.Off;
                renderer.receiveShadows = true;
            }

            Color candy = EndlessMode.Active && EndlessMode.UsesSchemeBlockColor
                ? EndlessMode.CurrentBlockColor
                : GetActivePlayColor();
            ForceSetBlockVisualColor(block.transform, candy, 0f);
            attr.setBlockColorType(candy);
            EndlessFaceOverlay.ClearFromBlock(block);
            BlockFaceDigit.Clear(block);
            GoldLaneRound.ClearFromBlock(block);
            DoubleDropFace.ClearFromBlock(block);
            RangeBlastFace.ClearFromBlock(block);
            PassiveRangeBlastFace.ClearFromBlock(block);
            PassiveOmniClearFace.ClearFromBlock(block);
            SkillMarkArt.ClearFromBlock(block);
            BlockMergeFace.ClearFromBlock(block);
            RangeMergeFace.ClearFromBlock(block);
            OmniClearFace.ClearFromBlock(block);
            GlobalCollapseFace.ClearFromBlock(block);
            ChainClearFace.ClearFromBlock(block);
            HouseSupplyPad.ClearFromBlock(block);
            GoldRecycleFace.ClearFromBlock(block);
            return;
        }

        EndlessFaceOverlay.ClearFromBlock(block);
        BlockFaceDigit.Clear(block);
        GoldLaneRound.ClearFromBlock(block);
        DoubleDropFace.ClearFromBlock(block);
        RangeBlastFace.ClearFromBlock(block);
        PassiveRangeBlastFace.ClearFromBlock(block);
        PassiveOmniClearFace.ClearFromBlock(block);
        SkillMarkArt.ClearFromBlock(block);
        BlockMergeFace.ClearFromBlock(block);
        RangeMergeFace.ClearFromBlock(block);
        OmniClearFace.ClearFromBlock(block);
        GlobalCollapseFace.ClearFromBlock(block);
        ChainClearFace.ClearFromBlock(block);
        HouseSupplyPad.ClearFromBlock(block);
        GoldRecycleFace.ClearFromBlock(block);

        // 主题色锁定 / 第 7 关与第二章：直接用玩法色，避免采到满 5 连续变色
        Color playColor = (ForceGrayBlocks || ChapterUtil.UsesChapter2BlockColors)
            ? GetActivePlayColor()
            : (PlayerController.Instance != null
                ? ResolveFieldMatchedPlayColor(PlayerController.Instance)
                : GetActivePlayColor());
        if (!IsLevel1 && !ForceGrayBlocks && !ChapterUtil.UsesChapter2BlockColors)
            StatusContant.cubeColor = playColor;
        float playEmis = (ForceGrayBlocks || ChapterUtil.UsesChapter2BlockColors) ? -1f : 0f;

        // 第二章：Cube0 外观，开局刷统一玩法色，避免对象池旧色
        if (Cube0GlossyStyle.KeepPrefabMaterial)
        {
            Cube0GlossyStyle.ApplyDefaultVisualOnly(block, colorType, castShadows);
            if (ForceGrayBlocks || ChapterUtil.IsChapter2)
                ForceSetBlockVisualColor(block.transform, playColor, playEmis);
            return;
        }

        // 第二章 Lit 样式（已停用，保留分支以防旧调用）
        if (Chapter2BlockStyle.TryApplyToBlock(block, colorType, castShadows))
        {
            ForceSetBlockVisualColor(block.transform, playColor, playEmis);
            return;
        }

        // 第二章：保留预制体材质，仍刷统一玩法色
        if (ChapterUtil.KeepsPrefabBlockMaterial)
        {
            Renderer[] rs = GetBlockVisualRenderers(block.transform);
            foreach (Renderer renderer in rs)
            {
                if (renderer == null) continue;
                renderer.sortingOrder = 5;
                renderer.shadowCastingMode = castShadows ? ShadowCastingMode.On : ShadowCastingMode.Off;
                renderer.receiveShadows = true;
            }
            ForceSetBlockVisualColor(block.transform, playColor, playEmis);
            return;
        }

        // 第一章 / 第三章：用 staticMaterial（普通）
        ApplyChapter1StaticMaterial(block.transform);

        // 第一关：清掉对象池残留（第二关 MPB/主题灰），强制银白 + 普通材质
        if (IsLevel1)
        {
            Color silver = Chapter1Level1BlockColor;
            foreach (Renderer renderer in GetBlockVisualRenderers(block.transform))
            {
                if (renderer == null) continue;
                // 关键：L2 ForceSet 留下的 MPB 会盖掉材质色
                renderer.SetPropertyBlock(null);
                renderer.sortingOrder = 5;
                renderer.shadowCastingMode = castShadows ? ShadowCastingMode.On : ShadowCastingMode.Off;
                renderer.receiveShadows = castShadows;
            }
            ForceSetBlockVisualColor(block.transform, silver, 0f);
            // ForceSet 会再写 MPB；第一关再压一次自发光为黑，避免主题发光残留观感
            foreach (Renderer renderer in GetBlockVisualRenderers(block.transform))
            {
                if (renderer == null) continue;
                Material mat = renderer.material;
                ApplyMaterialColors(mat, silver, Color.black);
                if (mat.HasProperty("_Metallic"))
                    mat.SetFloat("_Metallic", 0.08f);
                if (mat.HasProperty("_Smoothness"))
                    mat.SetFloat("_Smoothness", 0.55f);
                if (mat.HasProperty("_ReceiveShadows"))
                    mat.SetFloat("_ReceiveShadows", 1f);
                var mpb = new MaterialPropertyBlock();
                renderer.GetPropertyBlock(mpb);
                if (mat.HasProperty("_BaseColor")) mpb.SetColor("_BaseColor", silver);
                if (mat.HasProperty("_Color")) mpb.SetColor("_Color", silver);
                mpb.SetColor("_EmissionColor", Color.black);
                renderer.SetPropertyBlock(mpb);
            }
            attr.setBlockColorType(silver);
            return;
        }

        // 始终强刷统一玩法色，避免 sharedMaterial / 对象池残留导致初始色不齐
        ForceSetBlockVisualColor(block.transform, playColor, playEmis);
        attr.setBlockColorType(playColor);

        foreach (Renderer renderer in GetBlockVisualRenderers(block.transform))
        {
            if (renderer == null) continue;
            renderer.sortingOrder = 5;
        }
        SetBlockShadowCasting(block.transform, castShadows);
        }
        finally
        {
            Level8PushWall.OnBlockVisualReady(block);
        }
    }

    public static void SetBlockShadowCasting(Transform blockRoot, bool castShadows)
    {
        ShadowCastingMode shadowMode = castShadows ? ShadowCastingMode.On : ShadowCastingMode.Off;
        LightProbeUsage probes = castShadows ? LightProbeUsage.BlendProbes : LightProbeUsage.Off;
        float recvMat = castShadows ? 1f : 0f;
        foreach (Renderer renderer in GetBlockVisualRenderers(blockRoot))
        {
            if (renderer == null) continue;
            renderer.shadowCastingMode = shadowMode;
            renderer.receiveShadows = castShadows;
            renderer.lightProbeUsage = probes;
            renderer.reflectionProbeUsage = castShadows
                ? ReflectionProbeUsage.BlendProbes
                : ReflectionProbeUsage.Off;
            Material mat = renderer.material;
            if (mat != null && mat.HasProperty("_ReceiveShadows"))
                mat.SetFloat("_ReceiveShadows", recvMat);
        }
    }

    /// <summary>第二章：保留 Cube0 默认材质，不再运行时压暗/改色。</summary>
    public static void ApplyPrefabStackDepth(Transform blockRoot, HashSet<Vector3Int> occupied = null)
    {
    }

    public static HashSet<Vector3Int> BuildOccupiedSetFromTrackedBlocks()
    {
        var set = new HashSet<Vector3Int>();
        AddOccupiedFromList(set, PlayerController.AllBlocks);
        if (PlayerController.Instance != null)
        {
            AddOccupiedFromList(set, PlayerController.Instance.blocks);
            AddOccupiedFromList(set, PlayerController.Instance.clones);
        }
        return set;
    }

    static void AddOccupiedFromList(HashSet<Vector3Int> set, IEnumerable<GameObject> list)
    {
        if (set == null || list == null) return;
        foreach (GameObject go in list)
        {
            if (go == null) continue;
            set.Add(Vector3Int.RoundToInt(go.transform.position));
        }
    }

    public const string HighStackRedBlinkId = "HighStackRedBlink";
    public const int HighStackRedBlinkMinY = 8;
    const float HighStackRedBlinkSec = 0.42f;
    const float HighStackRedBlinkGlow = 3.4f;
    static readonly Color HighStackBlinkRed = new Color(1.28f, 0.08f, 0.05f, 1f);

    /// <summary>第二章：已落块世界 Y ≥ 8（高于 8 层）用红色辉光闪烁。</summary>
    public static bool UsesHighStackRedBlink => ChapterUtil.IsRoguelikeEncounter;

    public static bool ShouldHighStackRedBlink(int y)
    {
        return UsesHighStackRedBlink && y >= HighStackRedBlinkMinY;
    }

    /// <summary>在当前底色上叠红色自发光呼吸。低于 8 层的块由调用方 Kill 后保持静色。</summary>
    public static void ApplyHighStackRedBlink(GameObject block, Color rest, float restEmis)
    {
        if (block == null || !UsesHighStackRedBlink)
            return;
        Transform t = block.transform;
        rest.a = 1f;
        Color peak = Color.Lerp(rest, HighStackBlinkRed, 0.72f);
        peak.a = 1f;
        float peakEmis = HighStackRedBlinkGlow;

        Sequence seq = DOTween.Sequence()
            .SetId(HighStackRedBlinkId)
            .SetTarget(t)
            .SetLoops(-1, LoopType.Yoyo)
            .SetEase(Ease.InOutSine);
        seq.Append(DOVirtual.Float(0f, 1f, HighStackRedBlinkSec, u =>
        {
            if (t == null)
                return;
            ForceSetBlockVisualColor(
                t,
                Color.Lerp(rest, peak, u),
                Mathf.Lerp(restEmis, peakEmis, u));
        }));
    }

    /// <summary>
    /// 已落块高度 7–10：从当前色趋近黑色。下落中的新块不要走这里。
    /// </summary>
    public static void HeightLayerTint(ref Color color, ref float emission, int y)
    {
        if (ShouldHighStackRedBlink(y))
            return;
        if (y < 7)
            return;
        float u = Mathf.InverseLerp(7f, 10f, Mathf.Clamp(y, 7, 10));
        float t = Mathf.Lerp(0.28f, 0.88f, u);
        color = Color.Lerp(color, Color.black, t);
        color.a = 1f;
        emission = Mathf.Lerp(emission, 0f, t);
    }

    public static Color HeightLayerTint(Color color, int y)
    {
        float emission = 0f;
        HeightLayerTint(ref color, ref emission, y);
        return color;
    }

    /// <summary>落地/消行后刷新场上预制体方块的堆叠层次。</summary>
    public static void RefreshPrefabStackDepth(IEnumerable<GameObject> blocks)
    {
        if (blocks == null)
            return;

        if (Chapter2BlockStyle.ShouldApply)
        {
            foreach (GameObject go in blocks)
            {
                if (go == null) continue;
                Chapter2BlockStyle.RefreshStackDepth(go.transform);
            }
            return;
        }

        if (ChapterUtil.UsesChapter2BlockColors)
            return;

        PlayerController pc = PlayerController.Instance;
        Color rest = GetActivePlayColor();
        float restEmis = ForceGrayBlocks ? ThemeEmissionScale : 0f;
        foreach (GameObject go in blocks)
        {
            if (go == null) continue;
            if (pc != null)
            {
                if (pc.clones != null && pc.clones.Contains(go))
                {
                    ForceSetBlockVisualColor(go.transform, rest, restEmis);
                    continue;
                }
                if (pc.PreviewBlocks != null && pc.PreviewBlocks.Contains(go))
                    continue;
            }
            if (IsIndestructible(go) || IsClearHpBlock(go))
                continue;
            int y = Mathf.RoundToInt(go.transform.position.y);
            Color c = rest;
            float glow = restEmis;
            HeightLayerTint(ref c, ref glow, y);
            ForceSetBlockVisualColor(go.transform, c, glow);
        }
    }

    public static void chengeMaterial(List<GameObject> blocks,Material material){
        foreach (GameObject block in blocks)
        {
            SetBlockVisualMaterial(block.transform, material);
        }    
    }
    public static bool CheckSameYOverLimit(List<GameObject> desList, int limit = 15, float tolerance = 0.05f)
    {
        Dictionary<int, int> layerCount = new Dictionary<int, int>();

        foreach (GameObject b in desList)
        {
            if (b == null) continue;

            float y = b.transform.position.y;

            // 用四舍五入把 y 映射到层（避免浮点误差）
            int layer = Mathf.RoundToInt(y / tolerance);

            if (!layerCount.ContainsKey(layer))
                layerCount[layer] = 0;

            layerCount[layer]++;

            if (layerCount[layer] > limit)
                return true; // 已经超了
        }

        return false;
    }
    public static void chengeColor(List<GameObject> blocks,Color[] colors){
        foreach (GameObject block in blocks)
        {
            Vector3 currentPosition = block.transform.position;
            var y = (int)System.Math.Round(currentPosition.y);
            if(y<colors.Count()){
                SetBlockVisualColor(block.transform, colors[y]);
            }
        }    
    }
    public static void chengeColor2(List<GameObject> blocks,Color color){
        foreach (GameObject block in blocks)
        {
            SetBlockVisualColor(block.transform, color);
        }    
    }
    public static void chengeColor3(List<GameObject> blocks,int index){
        foreach (GameObject block in blocks)
        {
            Transform anform = block.transform.Find("an");
            if (index==1)
            {
                if (anform != null)
                {
                    GameUtils.ShowOnlyChild(block.transform, "an");
                }
            }
            else
            {
                GameUtils.ShowBlockVisual(block.transform);
            }
        }    
    }
    public static Color[] GenerateLayerColors(Color baseColor, int layers = 10)
    {
        Color[] colors = new Color[layers];

        for (int i = 0; i < layers; i++)
        {
            float t;
            if (i < 7) 
            {
                // 0~7 层渐变到白色
                t = (float)i / 7f;  
            }
            else
            {
                // 8,9 层强制纯白
                t = 1f;
            }

            colors[i] = Color.Lerp(baseColor, UnifiedBlockColor, t);
        }

        return colors;
    }
    public static Color GetRandomBrightColor()
    {
        Color[] colors = new Color[] 
        {
            new Color(1f, 0, 0),                        // 红色
            new Color(0f, 130/255f, 1f),                // 蓝色
            new Color(1f, 1f, 0f),                      // 黄色
            new Color(1f, 0f, 1f),                      // 品红
            new Color(0f, 1f, 1f)                       // 青色
        };

        int randomIndex = UnityEngine.Random.Range(0, colors.Length);
        return colors[randomIndex];
    }
    public static void SetUIProgressVisible(bool visible)
    {
        GameObject[] uiObjects = GameObject.FindGameObjectsWithTag("uiProgess");

        foreach (GameObject obj in uiObjects)
        {
            obj.SetActive(visible);
        }
    }
    public static List<GameObject> GetLowestBlocks(List<GameObject> clones)
    {
        List<GameObject> result = new List<GameObject>();

        if (clones == null || clones.Count == 0)
            return result;

        // 先找出最小的 y 值
        float minY = clones[0].transform.position.y;
        foreach (var block in clones)
        {
            float y = block.transform.position.y;
            if (y < minY)
            {
                minY = y;
            }
        }

        // 再找出所有 y 等于 minY 的方块
        foreach (var block in clones)
        {
            if (Mathf.Approximately(block.transform.position.y, minY))
            {
                result.Add(block);
            }
        }

        return result;
    }
    // 通用洗牌算法
    static void ShuffleList<T>(List<T> list)
    {
        for (int i = list.Count - 1; i > 0; i--)
        {
            int j = Random.Range(0, i + 1);
            (list[i], list[j]) = (list[j], list[i]);
        }
    }
    public static IEnumerator SlowMotion(float slowFactor, float duration)
    {
        Time.timeScale = slowFactor;      // 设置慢动作速度，比如0.3f是30%速度
        Time.fixedDeltaTime = 0.02f * slowFactor;  // 同步调整物理更新步长

        yield return new WaitForSecondsRealtime(duration);  // 等待真实时间，不受timeScale影响

        Time.timeScale = 1f;              // 恢复正常速度
        Time.fixedDeltaTime = 0.02f;      // 恢复默认物理步长
    }
    public static KeyCode GetKeyForAction(string actionName)
    {
        string keyStr = PlayerPrefs.GetString("KeyBind_" + actionName, "");

        if (string.IsNullOrEmpty(keyStr))
            return GetDefaultKeyForAction(actionName);

        switch (keyStr)
        {
            case "↑": return KeyCode.UpArrow;
            case "↓": return KeyCode.DownArrow;
            case "←": return KeyCode.LeftArrow;
            case "→": return KeyCode.RightArrow;
            case "␣": return KeyCode.Space;
            case "Enter": return KeyCode.Return;
            case "Ctrl": return KeyCode.LeftControl;
            case "RCtrl": return KeyCode.RightControl;
            default:
                if (System.Enum.TryParse(keyStr, out KeyCode parsedKey) && parsedKey != KeyCode.None)
                    return parsedKey;
                return GetDefaultKeyForAction(actionName);
        }
    }

    /// <summary>按键设置面板上的字符：已改绑用存档符号，否则用默认（左右旋转默认 ← →）。</summary>
    public static string GetKeyDisplaySymbol(string actionName)
    {
        string saved = PlayerPrefs.GetString("KeyBind_" + actionName, "");
        if (!string.IsNullOrEmpty(saved))
            return saved;
        KeyCode key = GetDefaultKeyForAction(actionName);
        return key != KeyCode.None ? TextBlinkTMP.ToSymbol(key) : actionName;
    }

    /// <summary>与 TextBlinkTMP / KeyBindButton 默认一致，避免未写入 PlayerPrefs 时读到 None。</summary>
    public static KeyCode GetDefaultKeyForAction(string actionName)
    {
        switch (actionName)
        {
            case "moveleft": return KeyCode.A;
            case "moveright": return KeyCode.D;
            case "moveforward": return KeyCode.W;
            case "movebackward": return KeyCode.S;
            case "roteleft": return KeyCode.LeftArrow;
            case "roteright": return KeyCode.RightArrow;
            case "lookdown": return KeyCode.DownArrow;
            case "lookup": return KeyCode.UpArrow;
            case "fastdrop": return KeyCode.Space;
            case "fastdrop_enter": return KeyCode.Return;
            case "shapeswitch": return KeyCode.Q;
            case "shapeswitchback": return KeyCode.E;
            case "holdzoom": return KeyCode.LeftControl;
            default: return KeyCode.None;
        }
    }
    public static List<Vector3> GetRandomPoints(List<GameObject> blocks, int n,int maxHeight)
    {
        List<Vector3> points = new List<Vector3>();

        // 把所有已有方块的位置放入 HashSet 用于快速查重
        HashSet<Vector3> used = new HashSet<Vector3>();
        foreach (GameObject block in blocks)
        {
            used.Add(block.transform.position);
        }

        int attempts = 0;
        int maxAttempts = n * 10;

        while (points.Count < n && attempts < maxAttempts)
        {
            int x = Random.Range(-4, 6);
            int z = Random.Range(-4, 6);
            int y = Random.Range(0, maxHeight);

            Vector3 pos = new Vector3(x, y, z);

            if (!used.Contains(pos))
            {
                points.Add(pos);
                used.Add(pos); // 标记这个位置已经使用了
            }

            attempts++;
        }

        if (points.Count < n)
        {
            Debug.LogWarning("未能生成足够多不重复的点，请扩大范围或减少数量");
        }

        return points;
    }
    public static List<Vector3> SpawnCubesAtWalls(List<Vector3> occupiedBlocks, int count)
    {
        List<Vector3> newBlocks = new List<Vector3>();
        HashSet<Vector3> occupiedSet = new HashSet<Vector3>(occupiedBlocks);

        // 墙体边界范围
        int minX = -4, maxX = 5;
        int minZ = -4, maxZ = 5;

        // 可生成的位置集合（四周）
        List<Vector3> wallPositions = new List<Vector3>();

        for (int x = minX; x <= maxX; x++)
        {
            wallPositions.Add(new Vector3(x, 0, minZ)); // 下边
            wallPositions.Add(new Vector3(x, 0, maxZ)); // 上边
        }
        for (int z = minZ; z <= maxZ; z++)
        {
            wallPositions.Add(new Vector3(minX, 0, z)); // 左边
            wallPositions.Add(new Vector3(maxX, 0, z)); // 右边
        }

        // 打乱可选位置
        Shuffle(wallPositions);

        // 从可选位置里随机取 count 个，避免重复
        foreach (var pos in wallPositions)
        {
            if (newBlocks.Count >= count)
                break;

            if (!occupiedSet.Contains(pos))
            {
                newBlocks.Add(pos);
                occupiedSet.Add(pos); // 防止重复
            }
        }

        return newBlocks;
    }

    // Fisher-Yates 洗牌
    private static void Shuffle<T>(List<T> list)
    {
        System.Random rng = new System.Random();
        int n = list.Count;
        while (n > 1)
        {
            n--;
            int k = rng.Next(n + 1);
            T value = list[k];
            list[k] = list[n];
            list[n] = value;
        }
    }
    
    public static void  AbsorbCubes(List<GameObject> cubes,System.Action<bool> onAllComplete)
    {
        StatusContant.GAMESTATUS = 2;
        Vector3 pos = Vector3.zero;
        float firstBatchDuration = 0.1f;  // 最近 3 个顶点时间
        float secondBatchDuration = 0.5f; // 剩余顶点时间

        int totalCount = cubes.Count;
        int finishedCount = 0;

        foreach (GameObject cubeObj in cubes)
        {
            if (cubeObj == null)
            {
                totalCount--;
                continue;
            }

            Transform cube = GameUtils.GetBlockVisualRoot(cubeObj.transform);
            if (cube == null)
            {
                totalCount--;
                continue;
            }

            MeshFilter mf = cube.GetComponent<MeshFilter>();
            if (mf == null)
            {
                totalCount--;
                continue;
            }

            Mesh mesh = mf.mesh;
            Vector3[] originalVerts = mesh.vertices; // 保存原始顶点
            VertexData[] vertexData = new VertexData[originalVerts.Length];

            for (int i = 0; i < originalVerts.Length; i++)
            {
                Vector3 worldPos = cube.TransformPoint(originalVerts[i]);
                vertexData[i] = new VertexData
                {
                    originalPos = originalVerts[i],
                    worldPos = worldPos
                };
            }

            // 找最近的 3 个顶点
            var nearest = vertexData
                .Select((v, idx) => new { v, idx })
                .OrderBy(x => Vector3.Distance(x.v.worldPos, pos))
                .Take(3)
                .Select(x => x.idx)
                .ToList();

            // 最近 3 个点动画
            DOTween.To(() => 0f, t =>
            {
                Vector3[] verts = mesh.vertices;
                foreach (int i in nearest)
                {
                    Vector3 newWorld = Vector3.Lerp(vertexData[i].worldPos, pos, t);
                    verts[i] = cube.InverseTransformPoint(newWorld);
                }
                mesh.vertices = verts;
                mesh.RecalculateNormals();
            }, 1f, firstBatchDuration);

            // 其他点动画
            DOTween.To(() => 0f, t =>
            {
                Vector3[] verts = mesh.vertices;
                for (int i = 0; i < vertexData.Length; i++)
                {
                    if (nearest.Contains(i)) continue;
                    Vector3 newWorld = Vector3.Lerp(vertexData[i].worldPos, pos, t);
                    verts[i] = cube.InverseTransformPoint(newWorld);
                }
                mesh.vertices = verts;
                mesh.RecalculateNormals();
            }, 1f, secondBatchDuration).OnComplete(() =>
            {
                // 动画完成：恢复原始顶点 + 隐藏方块
                mesh.vertices = originalVerts;
                mesh.RecalculateNormals();
                // cubeObj.SetActive(false);

                finishedCount++;
                if (finishedCount >= totalCount)
                {
                    onAllComplete?.Invoke(true);
                }
            });
        }

        // 如果一开始就没有 cube，直接调用回调
        if (totalCount == 0)
        {
            onAllComplete?.Invoke(true);
        }
    }
    public static List<Vector3> GenerateRandomBlocks(List<Vector3> existingPositions, int count, float maxHeight)
    {
        List<Vector3> newBlocks = new List<Vector3>();
        HashSet<Vector3> occupied = new HashSet<Vector3>(existingPositions);

        int attempts = 0;
        while (newBlocks.Count < count && attempts < count * 20) // 防止死循环
        {
            attempts++;

            // 在范围内随机生成 (假设和你前面一样是 x[-4,5], z[-4,5])
            float x = Random.Range(-4, 6);  // 注意 Range 上限要+1 才能取到整数 5
            float z = Random.Range(-4, 6);
            float y = Random.Range(0f, maxHeight); // 高度随机

            Vector3 pos = new Vector3(Mathf.Round(x), Mathf.Round(y), Mathf.Round(z));

            if (!occupied.Contains(pos))
            {
                newBlocks.Add(pos);
                occupied.Add(pos); // 防止重复
            }
        }

        return newBlocks;
    }
    public static List<Vector3> GenerateBlocks(
        List<Vector3> existingBlocks, 
        int count, 
        int maxHeight, 
        int? fixedX = null, 
        int? fixedZ = null
    )
    {
        List<Vector3> newBlocks = new List<Vector3>();
        HashSet<Vector3> occupied = new HashSet<Vector3>(existingBlocks);

        System.Random rand = new System.Random();

        while (newBlocks.Count < count)
        {
            int x, z;

            // 如果有固定X
            if (fixedX.HasValue)
            {
                x = fixedX.Value;
                z = rand.Next(-4, 6); // 范围 -4 到 5
            }
            // 如果有固定Z
            else if (fixedZ.HasValue)
            {
                z = fixedZ.Value;
                x = rand.Next(-4, 6);
            }
            // 都没有固定
            else
            {
                x = rand.Next(-4, 6);
                z = rand.Next(-4, 6);
            }

            int y = rand.Next(0, maxHeight + 1);

            Vector3 pos = new Vector3(x, y, z);

            if (!occupied.Contains(pos))
            {
                newBlocks.Add(pos);
                occupied.Add(pos); // 标记为占用
            }
        }

        return newBlocks;
    }
    public static List<BlockSpawnData> GenerateBlocks(
        BlockColorType[] colorTypes,
        int height,
        int nums,
        int minGroupSize,
        int maxGroupSize
    )
    {
        List<BlockSpawnData> result =
            new List<BlockSpawnData>();

        HashSet<Vector3Int> used =
            new HashSet<Vector3Int>();

        Vector3Int[] dirs =
        {
            Vector3Int.right,
            Vector3Int.left,
            Vector3Int.up,
            Vector3Int.down,
            new Vector3Int(0,0,1),
            new Vector3Int(0,0,-1)
        };

        int remain = nums;

        int safeAll = 0;

        while (remain > 0 && safeAll < 1000)
        {
            safeAll++;

            // 组大小 2~4
            int groupSize = Random.Range(minGroupSize, maxGroupSize);

            if (groupSize > remain)
                groupSize = remain;

            // 这一组颜色
            BlockColorType groupColor =
                colorTypes[
                    Random.Range(0, colorTypes.Length)
                ];

            // 起点
            Vector3Int start = new Vector3Int(
                Random.Range(-4, 6),
                Random.Range(0, height),
                Random.Range(-4, 6)
            );

            // 边界检测
            if (start.x < -4 ||
                start.x > 5 ||
                start.z < -4 ||
                start.z > 5)
                continue;

            // 已存在
            if (used.Contains(start))
                continue;

            List<Vector3Int> group =
                new List<Vector3Int>();

            group.Add(start);

            used.Add(start);

            int safe = 0;

            // 生长这一组
            while (group.Count < groupSize &&
                safe < 100)
            {
                safe++;

                Vector3Int basePos =
                    group[
                        Random.Range(0, group.Count)
                    ];

                Vector3Int dir =
                    dirs[
                        Random.Range(0, dirs.Length)
                    ];

                Vector3Int newPos =
                    basePos + dir;

                // 高度限制
                if (newPos.y < 0 ||
                    newPos.y >= height)
                    continue;

                // 边界限制
                if (newPos.x < -4 ||
                    newPos.x > 5 ||
                    newPos.z < -4 ||
                    newPos.z > 5)
                    continue;

                // 已存在
                if (used.Contains(newPos))
                    continue;

                group.Add(newPos);

                used.Add(newPos);
            }

            // 保存结果
            foreach (var p in group)
            {
                BlockSpawnData data =
                    new BlockSpawnData();

                data.pos = p;

                data.color = groupColor;

                result.Add(data);
            }

            remain -= group.Count;
        }

        return result;
    }

    /// <summary>第二章肉鸽：普通块不走盘面 JSON，开局由 StampChapter2OrdinaryFloaters 铺。</summary>
    public static List<BlockSpawnData> GenerateChapter2SectionBoard(int nodeId, BlockColorType color)
    {
        return new List<BlockSpawnData>();
    }

    /// <summary>
    /// 第二章第一节：30 块，22 / 6 / 2 分层，最高 3 层，无悬空，行/列不满 10。
    /// </summary>
    public static List<BlockSpawnData> GenerateChapter2Section1Blocks()
    {
        return GenerateChapter2Section1Blocks(PickUnifiedStartBoardColor());
    }

    public static List<BlockSpawnData> GenerateChapter2Section1Blocks(BlockColorType color)
    {
        var result = new List<BlockSpawnData>();
        var used = new HashSet<Vector3Int>();
        var ground = new List<Vector2Int>(22);
        var mid = new List<Vector2Int>(6);

        void Add(int x, int y, int z)
        {
            var p = new Vector3Int(x, y, z);
            if (!used.Add(p))
                return;
            result.Add(new BlockSpawnData { pos = p, color = color });
        }

        int CountX(int y, int z)
        {
            int n = 0;
            for (int x = -4; x <= 5; x++)
            {
                if (used.Contains(new Vector3Int(x, y, z)))
                    n++;
            }
            return n;
        }

        int CountZ(int x, int y)
        {
            int n = 0;
            for (int z = -4; z <= 5; z++)
            {
                if (used.Contains(new Vector3Int(x, y, z)))
                    n++;
            }
            return n;
        }

        var pool = new List<Vector2Int>(100);
        for (int x = -4; x <= 5; x++)
        {
            for (int z = -4; z <= 5; z++)
                pool.Add(new Vector2Int(x, z));
        }

        while (ground.Count < 22 && pool.Count > 0)
        {
            int i = Random.Range(0, pool.Count);
            Vector2Int c = pool[i];
            pool.RemoveAt(i);
            if (CountX(0, c.y) >= 9 || CountZ(c.x, 0) >= 9)
                continue;
            Add(c.x, 0, c.y);
            ground.Add(c);
        }

        var midPool = new List<Vector2Int>(ground);
        while (mid.Count < 6 && midPool.Count > 0)
        {
            int i = Random.Range(0, midPool.Count);
            Vector2Int c = midPool[i];
            midPool.RemoveAt(i);
            Add(c.x, 1, c.y);
            mid.Add(c);
        }

        var topPool = new List<Vector2Int>(mid);
        int tops = 0;
        while (tops < 2 && topPool.Count > 0)
        {
            int i = Random.Range(0, topPool.Count);
            Vector2Int c = topPool[i];
            topPool.RemoveAt(i);
            Add(c.x, 2, c.y);
            tops++;
        }

        return result;
    }

    /// <summary>
    /// 第二章第二节：近满横排（差 1/2）、组间空一行；约 56 块，最高 3、多数 2 层。无悬空、行/列不满 10。
    /// </summary>
    public static List<BlockSpawnData> GenerateChapter2Section2Blocks()
    {
        return GenerateChapter2Section2Blocks(PickUnifiedStartBoardColor());
    }

    public static List<BlockSpawnData> GenerateChapter2Section2Blocks(BlockColorType color)
    {
        var xRows = new[]
        {
            (z: -4, x0: -4, x1: 4),
            (z: -3, x0: -4, x1: 3),
            (z: 0, x0: -3, x1: 5),
            (z: 1, x0: -4, x1: 4),
        };
        var zCols = new[]
        {
            (x: -4, z0: -2, z1: -2),
            (x: 0, z0: -2, z1: -2),
            (x: 3, z0: -2, z1: -2),
            (x: -2, z0: 2, z1: 2),
            (x: 2, z0: 2, z1: 2),
            (x: 5, z0: 2, z1: 2),
            (x: 2, z0: 3, z1: 4),
        };
        return GenerateChapter2LayeredBoard(color, 42, 10, 4, xRows, zCols);
    }

    /// <summary>
    /// 第二章第三节：横竖都有近满线，堆到 3 层更多；约 70 块。无悬空、行/列不满 10。
    /// </summary>
    public static List<BlockSpawnData> GenerateChapter2Section3Blocks()
    {
        return GenerateChapter2Section3Blocks(PickUnifiedStartBoardColor());
    }

    public static List<BlockSpawnData> GenerateChapter2Section3Blocks(BlockColorType color)
    {
        var xRows = new[]
        {
            (z: -4, x0: -4, x1: 4),
            (z: -3, x0: -4, x1: 4),
            (z: 0, x0: -4, x1: 3),
            (z: 1, x0: -3, x1: 5),
            (z: 3, x0: -4, x1: 4),
            (z: 5, x0: -4, x1: 3),
        };
        var zCols = new[]
        {
            (x: -4, z0: -2, z1: -1),
            (x: -4, z0: 2, z1: 2),
            (x: -4, z0: 4, z1: 4),
            (x: 5, z0: -2, z1: -1),
            (x: 5, z0: 2, z1: 2),
            (x: 5, z0: 4, z1: 4),
            (x: 1, z0: -2, z1: -2),
            (x: 2, z0: 2, z1: 2),
            (x: -1, z0: 4, z1: 4),
        };
        return GenerateChapter2LayeredBoard(color, 52, 14, 8, xRows, zCols);
    }

    static List<BlockSpawnData> GenerateChapter2LayeredBoard(
        BlockColorType color,
        int groundTarget,
        int midTarget,
        int topTarget,
        (int z, int x0, int x1)[] xRows,
        (int x, int z0, int z1)[] zCols)
    {
        var result = new List<BlockSpawnData>();
        var used = new HashSet<Vector3Int>();
        var ground = new List<Vector2Int>(groundTarget);
        var mid = new List<Vector2Int>(midTarget);

        void Add(int x, int y, int z)
        {
            var p = new Vector3Int(x, y, z);
            if (!used.Add(p))
                return;
            result.Add(new BlockSpawnData { pos = p, color = color });
            if (y == 0)
                ground.Add(new Vector2Int(x, z));
            else if (y == 1)
                mid.Add(new Vector2Int(x, z));
        }

        int CountX(int y, int z)
        {
            int n = 0;
            for (int x = -4; x <= 5; x++)
            {
                if (used.Contains(new Vector3Int(x, y, z)))
                    n++;
            }
            return n;
        }

        int CountZ(int x, int y)
        {
            int n = 0;
            for (int z = -4; z <= 5; z++)
            {
                if (used.Contains(new Vector3Int(x, y, z)))
                    n++;
            }
            return n;
        }

        bool TryAdd(int x, int y, int z)
        {
            if (x < -4 || x > 5 || z < -4 || z > 5)
                return false;
            if (used.Contains(new Vector3Int(x, y, z)))
                return false;
            if (CountX(y, z) >= 9 || CountZ(x, y) >= 9)
                return false;
            Add(x, y, z);
            return true;
        }

        if (xRows != null)
        {
            for (int i = 0; i < xRows.Length; i++)
            {
                var row = xRows[i];
                for (int x = row.x0; x <= row.x1; x++)
                    TryAdd(x, 0, row.z);
            }
        }

        if (zCols != null)
        {
            for (int i = 0; i < zCols.Length; i++)
            {
                var col = zCols[i];
                for (int z = col.z0; z <= col.z1; z++)
                    TryAdd(col.x, 0, z);
            }
        }

        var pool = new List<Vector2Int>(100);
        for (int x = -4; x <= 5; x++)
        {
            for (int z = -4; z <= 5; z++)
            {
                if (!used.Contains(new Vector3Int(x, 0, z)))
                    pool.Add(new Vector2Int(x, z));
            }
        }

        while (ground.Count < groundTarget && pool.Count > 0)
        {
            int i = Random.Range(0, pool.Count);
            Vector2Int c = pool[i];
            pool.RemoveAt(i);
            TryAdd(c.x, 0, c.y);
        }

        var midPool = new List<Vector2Int>(ground);
        while (mid.Count < midTarget && midPool.Count > 0)
        {
            int i = Random.Range(0, midPool.Count);
            Vector2Int c = midPool[i];
            midPool.RemoveAt(i);
            TryAdd(c.x, 1, c.y);
        }

        var topPool = new List<Vector2Int>(mid);
        int tops = 0;
        while (tops < topTarget && topPool.Count > 0)
        {
            int i = Random.Range(0, topPool.Count);
            Vector2Int c = topPool[i];
            topPool.RemoveAt(i);
            if (TryAdd(c.x, 2, c.y))
                tops++;
        }

        return result;
    }

    /// <summary>
    /// 第 2 关开局：约 50 块、只铺一层。近满横排分成三组、组间空 1 格，每条差 1 格。
    /// </summary>
    public static List<BlockSpawnData> GenerateLevel2ClusterBlocks()
    {
        return GenerateLevel2ClusterBlocks(PickUnifiedStartBoardColor());
    }

    public static List<BlockSpawnData> GenerateLevel2ClusterBlocks(BlockColorType color)
    {
        var result = new List<BlockSpawnData>();
        var used = new HashSet<Vector3Int>();

        void Add(int x, int y, int z)
        {
            var p = new Vector3Int(x, y, z);
            if (!used.Add(p))
                return;
            result.Add(new BlockSpawnData
            {
                pos = p,
                color = color
            });
        }

        void AddXRow(int y, int z, int x0, int x1)
        {
            for (int x = x0; x <= x1; x++)
                Add(x, y, z);
        }

        AddXRow(0, -4, -4, 4);
        AddXRow(0, -3, -4, 4);
        AddXRow(0, -1, -4, 4);
        AddXRow(0, 0, -4, 4);
        AddXRow(0, 2, -4, 4);
        AddXRow(0, 3, -4, 4);

        return result;
    }

    /// <summary>
    /// 第 4 关开局：四角小堆散开，最高 3 层且有支撑；中间空着，行/列都不满 10。
    /// </summary>
    public static List<BlockSpawnData> GenerateLevel4StartBlocks()
    {
        return GenerateLevel4StartBlocks(PickUnifiedStartBoardColor());
    }

    public static List<BlockSpawnData> GenerateLevel4StartBlocks(BlockColorType color)
    {
        var result = new List<BlockSpawnData>(32);
        var used = new HashSet<Vector3Int>();

        void Add(int x, int y, int z)
        {
            if (x < -4 || x > 5 || z < -4 || z > 5 || y < 0 || y > 2)
                return;
            if (HouseSupplyPad.OccupiesCell(x, z))
                return;
            var p = new Vector3Int(x, y, z);
            if (!used.Add(p))
                return;
            result.Add(new BlockSpawnData { pos = p, color = color });
        }

        void Corner(int cx, int cz, int sx, int sz)
        {
            Add(cx, 0, cz);
            Add(cx + sx, 0, cz);
            Add(cx, 0, cz + sz);
            Add(cx + sx, 0, cz + sz);
            Add(cx + sx * 2, 0, cz);
            Add(cx, 0, cz + sz * 2);
            Add(cx, 1, cz);
            Add(cx + sx, 1, cz);
            Add(cx, 1, cz + sz);
            Add(cx, 2, cz);
        }

        Corner(-4, -4, 1, 1);
        Corner(5, -4, -1, 1);
        Corner(-4, 5, 1, -1);
        Corner(5, 5, -1, -1);
        return result;
    }

    /// <summary>
    /// 第 3 关开局：高度 1 / 2 贴地柱随机散开，互不挨着，行/列都不满 10。无墙。
    /// </summary>
    public static List<BlockSpawnData> GenerateLevel3PackedStartBlocks()
    {
        return GenerateLevel3PackedStartBlocks(PickUnifiedStartBoardColor());
    }

    /// <summary>
    /// 第 3 关开局：高度 1 和 2 混排、贴地有支撑，柱子随机分散且不相邻。
    /// </summary>
    public static List<BlockSpawnData> GenerateLevel3PackedStartBlocks(BlockColorType color)
    {
        var result = new List<BlockSpawnData>();
        var used = new HashSet<Vector3Int>();
        var stacks = new List<Vector2Int>();

        void Add(int x, int y, int z)
        {
            var p = new Vector3Int(x, y, z);
            if (!used.Add(p))
                return;
            result.Add(new BlockSpawnData
            {
                pos = p,
                color = color
            });
        }

        void Stack(int x, int z, int height)
        {
            Add(x, 0, z);
            if (height >= 2)
                Add(x, 1, z);
            stacks.Add(new Vector2Int(x, z));
        }

        var candidates = new List<Vector2Int>(100);
        for (int x = -4; x <= 5; x++)
        {
            for (int z = -4; z <= 5; z++)
                candidates.Add(new Vector2Int(x, z));
        }
        for (int i = candidates.Count - 1; i > 0; i--)
        {
            int j = Random.Range(0, i + 1);
            Vector2Int tmp = candidates[i];
            candidates[i] = candidates[j];
            candidates[j] = tmp;
        }

        int target = Random.Range(16, 23);
        const int minSep = 2;
        int tallLeft = target / 2;
        int shortLeft = target - tallLeft;
        for (int i = 0; i < candidates.Count && stacks.Count < target; i++)
        {
            Vector2Int c = candidates[i];
            bool far = true;
            for (int s = 0; s < stacks.Count; s++)
            {
                int dx = Mathf.Abs(stacks[s].x - c.x);
                int dz = Mathf.Abs(stacks[s].y - c.y);
                if (Mathf.Max(dx, dz) < minSep)
                {
                    far = false;
                    break;
                }
            }
            if (!far)
                continue;
            int height = 1;
            if (tallLeft > 0 && (shortLeft <= 0 || Random.value < 0.5f))
            {
                height = 2;
                tallLeft--;
            }
            else
                shortLeft--;
            Stack(c.x, c.y, height);
        }

        return result;
    }

    /// <summary>
    /// 第 4 关开局：三团贴地厚堆，最高两层，二层都有支撑；行/列都不满 10。
    /// </summary>
    public static List<BlockSpawnData> GenerateLevel3ClusterBlocks()
    {
        return GenerateLevel3ClusterBlocks(PickUnifiedStartBoardColor());
    }

    public static List<BlockSpawnData> GenerateLevel3ClusterBlocks(BlockColorType color)
    {
        var result = new List<BlockSpawnData>();
        var used = new HashSet<Vector3Int>();

        void Add(int x, int y, int z)
        {
            var p = new Vector3Int(x, y, z);
            if (!used.Add(p))
                return;
            result.Add(new BlockSpawnData
            {
                pos = p,
                color = color
            });
        }

        // 左 5×5 贴地 + 3×3 二层
        for (int x = -4; x <= 0; x++)
        {
            for (int z = -4; z <= 0; z++)
                Add(x, 0, z);
        }
        for (int x = -3; x <= -1; x++)
        {
            for (int z = -3; z <= -1; z++)
                Add(x, 1, z);
        }

        // 右 4×5 贴地 + 2×3 二层（中间空一列，横排差 1）
        for (int x = 2; x <= 5; x++)
        {
            for (int z = -3; z <= 1; z++)
                Add(x, 0, z);
        }
        for (int x = 3; x <= 4; x++)
        {
            for (int z = -2; z <= 0; z++)
                Add(x, 1, z);
        }

        // 后 5×3 贴地 + 3×2 二层
        for (int x = -1; x <= 3; x++)
        {
            for (int z = 3; z <= 5; z++)
                Add(x, 0, z);
        }
        for (int x = 0; x <= 2; x++)
        {
            for (int z = 4; z <= 5; z++)
                Add(x, 1, z);
        }

        return result;
    }

    /// <summary>
    /// 第 5 关开局：中间三排已满可消，四周加厚贴地台，两侧仍有悬空块，用来演示崩塌。
    /// </summary>
    public static List<BlockSpawnData> GenerateLevel5CollapseDemoBlocks()
    {
        return GenerateLevel5CollapseDemoBlocks(PickUnifiedStartBoardColor());
    }

    public static List<BlockSpawnData> GenerateLevel5CollapseDemoBlocks(BlockColorType color)
    {
        var result = new List<BlockSpawnData>();
        var used = new HashSet<Vector3Int>();
        const int min = -4;
        const int max = 5;

        void Add(int x, int y, int z)
        {
            var p = new Vector3Int(x, y, z);
            if (!used.Add(p))
                return;
            result.Add(new BlockSpawnData { pos = p, color = color });
        }

        // 中间三排满行（沿 X）：一次消除三排触发崩塌
        for (int z = -1; z <= 1; z++)
        {
            for (int x = min; x <= max; x++)
                Add(x, 0, z);
        }

        // 前边 z=-4：8 贴地 + 4 二层（不满行）
        for (int x = min; x <= 3; x++)
            Add(x, 0, min);
        for (int x = min; x <= min + 3; x++)
            Add(x, 1, min);

        // 前邻 z=-2：8 贴地 + 4 二层（z=-3 留空给悬空）
        for (int x = min; x <= 3; x++)
            Add(x, 0, -2);
        for (int x = -3; x <= 0; x++)
            Add(x, 1, -2);

        // 后邻 z=2：8 贴地 + 4 二层（z=3 留空给悬空）
        for (int x = -2; x <= max; x++)
            Add(x, 0, 2);
        for (int x = 0; x <= 3; x++)
            Add(x, 1, 2);

        // 后边 z=5：8 贴地 + 3 二层
        for (int x = -2; x <= max; x++)
            Add(x, 0, max);
        for (int x = 3; x <= max; x++)
            Add(x, 1, max);

        // 悬空：z=-3 下方空
        for (int x = -3; x <= 2; x++)
            Add(x, 2, -3);
        for (int x = -2; x <= 1; x++)
            Add(x, 3, -3);

        // 悬空：z=3 下方空
        for (int x = -1; x <= 4; x++)
            Add(x, 2, 3);
        for (int x = 0; x <= 3; x++)
            Add(x, 3, 3);
        Add(2, 4, 3);

        return result;
    }

    /// <summary>
    /// 第四关开局：贴地几条横排，排与排隔开。每排留一段缺口，一块就能补上消除。
    /// </summary>
    public static List<BlockSpawnData> GenerateLevel4GroundBlocks(BlockColorType color)
    {
        var result = new List<BlockSpawnData>();
        const int min = -4;
        const int max = 5;
        int width = max - min + 1;
        var rows = new List<int>();
        for (int z = min; z <= max; z++)
            rows.Add(z);
        for (int i = rows.Count - 1; i > 0; i--)
        {
            int j = Random.Range(0, i + 1);
            int tmp = rows[i];
            rows[i] = rows[j];
            rows[j] = tmp;
        }

        var picked = new List<int>();
        for (int i = 0; i < rows.Count && picked.Count < 4; i++)
        {
            int z = rows[i];
            bool close = false;
            for (int k = 0; k < picked.Count; k++)
            {
                if (Mathf.Abs(picked[k] - z) < 3)
                {
                    close = true;
                    break;
                }
            }
            if (!close)
                picked.Add(z);
        }

        BlockColorType[] palette =
        {
            BlockColorType.Blue,
            BlockColorType.Green,
            BlockColorType.Red,
            BlockColorType.Yellow
        };
        for (int r = 0; r < picked.Count; r++)
        {
            int gap = Random.value < 0.5f ? 2 : 4;
            int gapStart = Random.Range(0, width - gap + 1);
            for (int i = 0; i < width; i++)
            {
                if (i >= gapStart && i < gapStart + gap)
                    continue;
                result.Add(new BlockSpawnData
                {
                    pos = new Vector3Int(min + i, 0, picked[r]),
                    color = Random.value < 0.55f ? color : palette[Random.Range(0, palette.Length)]
                });
            }
        }
        return result;
    }

    /// <summary>
    /// 第 6 关开局：60 块，其中 55 贴地有支撑，5 块悬空。
    /// </summary>
    public static List<BlockSpawnData> GenerateLevel6StartBlocks()
    {
        return GenerateLevel6StartBlocks(PickUnifiedStartBoardColor());
    }

    public static List<BlockSpawnData> GenerateLevel6StartBlocks(BlockColorType color)
    {
        var result = new List<BlockSpawnData>();
        var used = new HashSet<Vector3Int>();

        void Add(int x, int y, int z)
        {
            var p = new Vector3Int(x, y, z);
            if (!used.Add(p))
                return;
            result.Add(new BlockSpawnData { pos = p, color = color });
        }

        // 贴地 40：8×5，凑不满一行
        for (int z = -4; z <= 0; z++)
        {
            for (int x = -4; x <= 3; x++)
                Add(x, 0, z);
        }

        // 第二层 15：压在贴地块上
        for (int z = -3; z <= -1; z++)
        {
            for (int x = -3; x <= 1; x++)
                Add(x, 1, z);
        }

        // 悬空 5：右后角，脚下空
        Add(4, 2, 3);
        Add(5, 2, 3);
        Add(4, 2, 4);
        Add(5, 2, 4);
        Add(4, 3, 4);

        return result;
    }

    /// <summary>
    /// 第 7 关开局方位消除块：四角 + 四散点，共 8 格（贴地、不叠高）。
    /// </summary>
    public static readonly Vector2Int[] Level7OmniStampCells =
    {
        new Vector2Int(-4, -4),
        new Vector2Int(-4, 5),
        new Vector2Int(5, -4),
        new Vector2Int(5, 5),
        new Vector2Int(-2, 1),
        new Vector2Int(1, -2),
        new Vector2Int(3, 2),
        new Vector2Int(0, 4)
    };

    /// <summary>
    /// 第 8 关开局被动方位消除：平台四角 + 墙内散点，共 8 格（贴地、不叠高）。
    /// </summary>
    public static readonly Vector2Int[] Level8OmniStampCells =
    {
        new Vector2Int(-7, -7),
        new Vector2Int(-7, 7),
        new Vector2Int(7, -7),
        new Vector2Int(7, 7),
        new Vector2Int(-4, 0),
        new Vector2Int(0, -6),
        new Vector2Int(5, 5),
        new Vector2Int(-2, 4)
    };

    /// <summary>
    /// 第 8 关开局预设爆炸：3 间隔连锁网，切比雪夫 ≤3 能互相引爆，覆盖整盘。
    /// </summary>
    public static readonly Vector2Int[] Level8RangeBlastStampCells =
    {
        new Vector2Int(-3, -3),
        new Vector2Int(-3, 0),
        new Vector2Int(-3, 3),
        new Vector2Int(0, -3),
        new Vector2Int(0, 0),
        new Vector2Int(0, 3),
        new Vector2Int(3, -3),
        new Vector2Int(3, 0),
        new Vector2Int(3, 3),
        new Vector2Int(-6, -6),
        new Vector2Int(-6, 6),
        new Vector2Int(6, -6),
        new Vector2Int(6, 6)
    };

    public static bool IsLevel7OmniStampCell(int x, int z)
    {
        return IsOpeningOmniStampCell(x, z);
    }

    public static bool IsOpeningOmniStampCell(int x, int z)
    {
        Vector2Int[] cells = OpeningOmniStampCells();
        if (cells == null)
            return false;
        for (int i = 0; i < cells.Length; i++)
        {
            Vector2Int c = cells[i];
            if (c.x == x && c.y == z)
                return true;
        }
        return false;
    }

    public static Vector2Int[] OpeningOmniStampCells()
    {
        if (ChapterUtil.IsChapter1Level7)
            return Level7OmniStampCells;
        if (ChapterUtil.IsChapter1Level9)
            return Level8OmniStampCells;
        return null;
    }

    public static bool IsOpeningRangeBlastStampCell(int x, int z)
    {
        Vector2Int[] cells = OpeningRangeBlastStampCells();
        if (cells == null)
            return false;
        for (int i = 0; i < cells.Length; i++)
        {
            Vector2Int c = cells[i];
            if (c.x == x && c.y == z)
                return true;
        }
        return false;
    }

    public static Vector2Int[] OpeningRangeBlastStampCells()
    {
        if (ChapterUtil.IsChapter1Level8)
            return Level8RangeBlastStampCells;
        return null;
    }

    /// <summary>
    /// 第 7 关开局：30 块，最高 3 层（y=0/1/2），全部有支撑。
    /// 8 个方位消除格固定贴地，其余随机。
    /// </summary>
    public static List<BlockSpawnData> GenerateLevel7StartBlocks()
    {
        return GenerateLevel7StartBlocks(PickUnifiedStartBoardColor());
    }

    public static List<BlockSpawnData> GenerateLevel7StartBlocks(BlockColorType color)
    {
        var result = new List<BlockSpawnData>();
        var used = new HashSet<Vector3Int>();
        var stackable = new List<Vector2Int>(12);
        var mid = new List<Vector2Int>(8);

        void Add(int x, int y, int z)
        {
            var p = new Vector3Int(x, y, z);
            if (!used.Add(p))
                return;
            result.Add(new BlockSpawnData { pos = p, color = color });
        }

        var reserved = new HashSet<Vector2Int>();
        for (int i = 0; i < Level7OmniStampCells.Length; i++)
        {
            Vector2Int c = Level7OmniStampCells[i];
            Add(c.x, 0, c.y);
            reserved.Add(c);
        }

        var xz = new List<Vector2Int>(100);
        for (int x = -4; x <= 5; x++)
        {
            for (int z = -4; z <= 5; z++)
            {
                var c = new Vector2Int(x, z);
                if (reserved.Contains(c))
                    continue;
                xz.Add(c);
            }
        }
        for (int i = xz.Count - 1; i > 0; i--)
        {
            int j = Random.Range(0, i + 1);
            Vector2Int t = xz[i];
            xz[i] = xz[j];
            xz[j] = t;
        }

        int gi = 0;
        int needGround = 18 - reserved.Count;
        while (stackable.Count < needGround && gi < xz.Count)
        {
            Vector2Int c = xz[gi++];
            Add(c.x, 0, c.y);
            stackable.Add(c);
        }

        for (int i = stackable.Count - 1; i > 0; i--)
        {
            int j = Random.Range(0, i + 1);
            Vector2Int t = stackable[i];
            stackable[i] = stackable[j];
            stackable[j] = t;
        }
        for (int i = 0; i < 8 && i < stackable.Count; i++)
        {
            Vector2Int c = stackable[i];
            Add(c.x, 1, c.y);
            mid.Add(c);
        }

        for (int i = mid.Count - 1; i > 0; i--)
        {
            int j = Random.Range(0, i + 1);
            Vector2Int t = mid[i];
            mid[i] = mid[j];
            mid[j] = t;
        }
        for (int i = 0; i < 4 && i < mid.Count; i++)
        {
            Vector2Int c = mid[i];
            Add(c.x, 2, c.y);
        }

        return result;
    }

    // 更多工具方法你可以继续往里加
}
