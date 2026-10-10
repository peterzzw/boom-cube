using System.Collections.Generic;
using UnityEngine;
using System.Linq;
public class AttractMove
{
    public GameObject block;
    public Vector3 targetPos;
}
public class TetrisChecker
{
    static int MinX = -4;
    static int MaxX = 5;
    static int MinZ = -4;
    static int MaxZ = 5;
    static float step = 1f;

    const int ClearRunLen = 10;

    static HashSet<int> QualifyingRunCoords(HashSet<int> occupied)
    {
        var hit = new HashSet<int>();
        if (occupied == null || occupied.Count < ClearRunLen)
            return hit;
        var list = new List<int>(occupied);
        list.Sort();
        int start = 0;
        for (int i = 1; i <= list.Count; i++)
        {
            if (i < list.Count && list[i] == list[i - 1] + 1)
                continue;
            int len = i - start;
            if (len >= ClearRunLen)
            {
                for (int k = start; k < i; k++)
                    hit.Add(list[k]);
            }
            start = i;
        }
        return hit;
    }

    static Dictionary<(int x, int y), HashSet<int>> xyOccupancy;
    static Dictionary<(int z, int y), HashSet<int>> zyOccupancy;
    static Dictionary<(int x, int y), HashSet<int>> xyQualifying;
    static Dictionary<(int z, int y), HashSet<int>> zyQualifying;

    static void BuildOccupancy(List<GameObject> blocks)
    {
        xyOccupancy = new Dictionary<(int x, int y), HashSet<int>>();
        zyOccupancy = new Dictionary<(int z, int y), HashSet<int>>();
        xyQualifying = new Dictionary<(int x, int y), HashSet<int>>();
        zyQualifying = new Dictionary<(int z, int y), HashSet<int>>();
        if (blocks == null)
            return;
        for (int i = 0; i < blocks.Count; i++)
        {
            GameObject block = blocks[i];
            if (block == null)
                continue;
            Vector3 p = block.transform.position;
            int x = Mathf.RoundToInt(p.x);
            int y = Mathf.RoundToInt(p.y);
            int z = Mathf.RoundToInt(p.z);
            if (Level8PushWall.Active && !Level8PushWall.IsInsideClearField(x, z))
                continue;
            var keyXY = (x, y);
            if (!xyOccupancy.TryGetValue(keyXY, out HashSet<int> zs))
            {
                zs = new HashSet<int>();
                xyOccupancy[keyXY] = zs;
            }
            zs.Add(z);
            var keyZY = (z, y);
            if (!zyOccupancy.TryGetValue(keyZY, out HashSet<int> xs))
            {
                xs = new HashSet<int>();
                zyOccupancy[keyZY] = xs;
            }
            xs.Add(x);
        }
        foreach (var kv in xyOccupancy)
            xyQualifying[kv.Key] = QualifyingRunCoords(kv.Value);
        foreach (var kv in zyOccupancy)
            zyQualifying[kv.Key] = QualifyingRunCoords(kv.Value);
    }

    static bool InQualifyingClear(int x, int y, int z)
    {
        if (xyQualifying != null
            && xyQualifying.TryGetValue((x, y), out HashSet<int> zs)
            && zs.Contains(z))
            return true;
        if (zyQualifying != null
            && zyQualifying.TryGetValue((z, y), out HashSet<int> xs)
            && xs.Contains(x))
            return true;
        return false;
    }

    public static (List<(int x, int y)>, List<(int z, int y)>) CheckTetrisLayers(List<GameObject> blocks)
    {
        BuildOccupancy(blocks);
        List<(int x, int y)> listXy = new List<(int x, int y)>();
        List<(int z, int y)> listZy = new List<(int z, int y)>();
        foreach (var kv in xyQualifying)
        {
            if (kv.Value.Count > 0)
                listXy.Add(kv.Key);
        }
        foreach (var kv in zyQualifying)
        {
            if (kv.Value.Count > 0)
                listZy.Add(kv.Key);
        }
        return (listXy, listZy);
    }

    public struct FullLineClearEval
    {
        public List<GameObject> destroyBlocks;
        public List<GameObject> digitHitBlocks;
        public int lineCount;
        public int xyLineCount;
        public int zyLineCount;
        public List<int> lineHeightBases;
    }

    public static List<GameObject> GetFullLineBlocks(List<GameObject> blocks)
    {
        return EvaluateFullLineClear(blocks).destroyBlocks;
    }

    /// <summary>
    /// 可消除的满行：排除被方案3特色块 / 第 3 关不可消除块锁住的整行/整列；
    /// 方案4数字块不进销毁列表，记入 digitHitBlocks。
    /// </summary>
    public static FullLineClearEval EvaluateFullLineClear(List<GameObject> blocks)
    {
        var eval = new FullLineClearEval
        {
            destroyBlocks = new List<GameObject>(),
            digitHitBlocks = new List<GameObject>(),
            lineHeightBases = new List<int>(),
            lineCount = 0,
            xyLineCount = 0,
            zyLineCount = 0,
        };
        if (blocks == null) return eval;

        var result = CheckTetrisLayers(blocks);
        List<(int x, int y)> listXy = result.Item1;
        List<(int z, int y)> listZy = result.Item2;
        FilterLockedLines(blocks, listXy, listZy);

        eval.xyLineCount = listXy.Count;
        eval.zyLineCount = listZy.Count;
        eval.lineCount = listXy.Count + listZy.Count;
        for (int i = 0; i < listXy.Count; i++)
            eval.lineHeightBases.Add(HeightBaseFromY(listXy[i].y));
        for (int i = 0; i < listZy.Count; i++)
            eval.lineHeightBases.Add(HeightBaseFromY(listZy[i].y));

        if (eval.lineCount == 0) return eval;

        HashSet<GameObject> desSet = new HashSet<GameObject>();
        HashSet<GameObject> digitSet = new HashSet<GameObject>();

        foreach (GameObject block in blocks)
        {
            if (block == null) continue;

            Vector3 blockPosition = block.transform.position;
            int bx = Mathf.RoundToInt(blockPosition.x);
            int by = Mathf.RoundToInt(blockPosition.y);
            int bz = Mathf.RoundToInt(blockPosition.z);

            if (Level8PushWall.Active && !Level8PushWall.IsInsideClearField(bx, bz))
                continue;

            bool onClearLine = false;
            foreach (var row in listXy)
            {
                if (row.y == by && row.x == bx)
                {
                    onClearLine = true;
                    break;
                }
            }
            if (!onClearLine)
            {
                foreach (var col in listZy)
                {
                    if (col.y == by && col.z == bz)
                    {
                        onClearLine = true;
                        break;
                    }
                }
            }
            if (!onClearLine) continue;
            if (!InQualifyingClear(bx, by, bz)) continue;

            // 占格凑满，但本身不进消除列表（关卡静态障碍 / 方案3）
            if (GameUtils.IsIndestructible(block)) continue;
            if (EndlessSpecialBlocks.IsActiveScheme3Obstacle(block)) continue;

            if (EndlessSpecialBlocks.IsActiveHpBlock(block))
            {
                digitSet.Add(block);
                continue;
            }

            desSet.Add(block);
        }

        eval.destroyBlocks = desSet.ToList();
        eval.digitHitBlocks = digitSet.ToList();
        return eval;
    }

    static void FilterLockedLines(
        List<GameObject> blocks,
        List<(int x, int y)> listXy,
        List<(int z, int y)> listZy)
    {
        if (blocks == null) return;

        for (int i = listXy.Count - 1; i >= 0; i--)
        {
            var row = listXy[i];
            if (IsXyLineLocked(blocks, row.x, row.y))
                listXy.RemoveAt(i);
        }
        for (int i = listZy.Count - 1; i >= 0; i--)
        {
            var col = listZy[i];
            if (IsZyLineLocked(blocks, col.z, col.y))
                listZy.RemoveAt(i);
        }
    }

    static bool LocksClearLine(GameObject block)
    {
        return GameUtils.IsIndestructible(block) || EndlessSpecialBlocks.LocksClearLines(block);
    }

    static bool IsXyLineLocked(List<GameObject> blocks, int x, int y)
    {
        for (int i = 0; i < blocks.Count; i++)
        {
            GameObject b = blocks[i];
            if (!LocksClearLine(b)) continue;
            Vector3 p = b.transform.position;
            int px = Mathf.RoundToInt(p.x);
            int py = Mathf.RoundToInt(p.y);
            int pz = Mathf.RoundToInt(p.z);
            if (Level8PushWall.Active && !Level8PushWall.IsInsideClearField(px, pz))
                continue;
            if (px == x && py == y
                && xyQualifying != null
                && xyQualifying.TryGetValue((x, y), out HashSet<int> qz)
                && qz.Contains(pz))
                return true;
        }
        return false;
    }

    static bool IsZyLineLocked(List<GameObject> blocks, int z, int y)
    {
        for (int i = 0; i < blocks.Count; i++)
        {
            GameObject b = blocks[i];
            if (!LocksClearLine(b)) continue;
            Vector3 p = b.transform.position;
            int px = Mathf.RoundToInt(p.x);
            int py = Mathf.RoundToInt(p.y);
            int pz = Mathf.RoundToInt(p.z);
            if (Level8PushWall.Active && !Level8PushWall.IsInsideClearField(px, pz))
                continue;
            if (pz == z && py == y
                && zyQualifying != null
                && zyQualifying.TryGetValue((z, y), out HashSet<int> qx)
                && qx.Contains(px))
                return true;
        }
        return false;
    }

    /// <summary>当前盘面可消除满行（XY 行 + ZY 列）条数。</summary>
    public static int CountFullLines(List<GameObject> blocks)
    {
        return EvaluateFullLineClear(blocks).lineCount;
    }

    /// <summary>
    /// 每条可消除满行的高度基数（1–10），一条满行一个值；多排时逐项 ×20 再相加。
    /// </summary>
    public static List<int> GetFullLineHeightBases(List<GameObject> blocks)
    {
        return EvaluateFullLineClear(blocks).lineHeightBases;
    }

    /// <summary>满行高度基数之和（兼容旧调用）。</summary>
    public static int SumFullLineHeightBases(List<GameObject> blocks)
    {
        var list = GetFullLineHeightBases(blocks);
        int sum = 0;
        for (int i = 0; i < list.Count; i++)
            sum += list[i];
        return sum;
    }

    /// <summary>消除块高度基数：按块所在 Y 取 1–10；同层只计一次（兜底，优先用满行列表）。</summary>
    public static int SumUniqueBlockHeightBases(List<GameObject> cleared)
    {
        if (cleared == null || cleared.Count == 0) return 0;
        var seen = new HashSet<int>();
        int sum = 0;
        for (int i = 0; i < cleared.Count; i++)
        {
            GameObject b = cleared[i];
            if (b == null) continue;
            int y = Mathf.RoundToInt(b.transform.position.y);
            if (!seen.Add(y)) continue;
            sum += HeightBaseFromY(y);
        }
        return sum;
    }

    /// <summary>场上高度层 → 计分基数 1–10。</summary>
    public static int HeightBaseFromY(int y)
    {
        return Mathf.Clamp(y, 1, 10);
    }

  public static List<List<GameObject>> FindMatches(List<GameObject> blocks)
{
    List<List<GameObject>> result = new List<List<GameObject>>();

    // 👉 建表：坐标 → block
    Dictionary<Vector3Int, GameObject> grid = new Dictionary<Vector3Int, GameObject>();
    Dictionary<Vector3Int, Cube> cubeMap = new Dictionary<Vector3Int, Cube>();

    foreach (var obj in blocks)
    {
        if (obj == null) continue;

        var cube = obj.GetComponent<Cube>();
        if (cube == null) continue;

        Vector3 p = obj.transform.position;

        Vector3Int pos = new Vector3Int(
            Mathf.RoundToInt(p.x),
            Mathf.RoundToInt(p.y),
            Mathf.RoundToInt(p.z)
        );

        grid[pos] = obj;
        cubeMap[pos] = cube;
    }

    // 👉 6方向（上下左右前后）
    Vector3Int[] dirs = new Vector3Int[]
    {
        Vector3Int.right,
        Vector3Int.left,
        Vector3Int.up,
        Vector3Int.down,
        new Vector3Int(0,0,1),
        new Vector3Int(0,0,-1)
    };

    HashSet<Vector3Int> visited = new HashSet<Vector3Int>();

    // 👉 遍历所有点
    foreach (var kv in grid)
    {
        Vector3Int start = kv.Key;

        if (visited.Contains(start))
            continue;

        Cube startCube = cubeMap[start];

        // 👉 BFS队列
        Queue<Vector3Int> queue = new Queue<Vector3Int>();
        List<Vector3Int> group = new List<Vector3Int>();

        queue.Enqueue(start);
        visited.Add(start);

        while (queue.Count > 0)
        {
            var current = queue.Dequeue();
            group.Add(current);

            foreach (var dir in dirs)
            {
                Vector3Int next = current + dir;

                if (visited.Contains(next))
                    continue;

                if (!cubeMap.ContainsKey(next))
                    continue;

                // 👉 同色才扩展
                if (cubeMap[next].ColorType != startCube.ColorType)
                    continue;

                visited.Add(next);
                queue.Enqueue(next);
            }
        }

        // 👉 满足 ≥3 才算一组
        if (group.Count >= 5)
        {
            List<GameObject> objGroup = new List<GameObject>();

            foreach (var pos in group)
            {
                objGroup.Add(grid[pos]);
            }

            result.Add(objGroup);
        }
    }

    return result;
}
public static List<List<GameObject>> FindMatchesCombe(List<GameObject> blocks)
{
    List<List<GameObject>> result = new List<List<GameObject>>();

    // 👉 建表：坐标 → block
    Dictionary<Vector3Int, GameObject> grid = new Dictionary<Vector3Int, GameObject>();
    Dictionary<Vector3Int, Cube> cubeMap = new Dictionary<Vector3Int, Cube>();

    foreach (var obj in blocks)
    {
        if (obj == null) continue;

        var cube = obj.GetComponent<Cube>();
        if (cube == null) continue;

        Vector3 p = obj.transform.position;

        Vector3Int pos = new Vector3Int(
            Mathf.RoundToInt(p.x),
            Mathf.RoundToInt(p.y),
            Mathf.RoundToInt(p.z)
        );

        grid[pos] = obj;
        cubeMap[pos] = cube;
    }

    // 👉 6方向（上下左右前后）
    Vector3Int[] dirs = new Vector3Int[]
    {
        Vector3Int.right,
        Vector3Int.left,
        Vector3Int.up,
        Vector3Int.down,
        new Vector3Int(0,0,1),
        new Vector3Int(0,0,-1)
    };

    HashSet<Vector3Int> visited = new HashSet<Vector3Int>();

    // 👉 遍历所有点
    foreach (var kv in grid)
    {
        Vector3Int start = kv.Key;

        if (visited.Contains(start))
            continue;

        Cube startCube = cubeMap[start];

        // 👉 BFS队列
        Queue<Vector3Int> queue = new Queue<Vector3Int>();
        List<Vector3Int> group = new List<Vector3Int>();

        queue.Enqueue(start);
        visited.Add(start);

        while (queue.Count > 0)
        {
            var current = queue.Dequeue();
            group.Add(current);

            foreach (var dir in dirs)
            {
                Vector3Int next = current + dir;

                if (visited.Contains(next))
                    continue;

                if (!cubeMap.ContainsKey(next))
                    continue;

                // 👉 同色才扩展
                if (cubeMap[next].ColorType != startCube.ColorType)
                    continue;

                visited.Add(next);
                queue.Enqueue(next);
            }
        }

        // 👉 满足 ≥3 才算一组
        if (group.Count >= 3)
        {
            List<GameObject> objGroup = new List<GameObject>();

            foreach (var pos in group)
            {
                objGroup.Add(grid[pos]);
            }

            result.Add(objGroup);
        }
    }

    return result;
}
static bool IsSamePosition(Vector3 a, Vector3 b)
{
    return Mathf.RoundToInt(a.x) == Mathf.RoundToInt(b.x) &&
           Mathf.RoundToInt(a.y) == Mathf.RoundToInt(b.y) &&
           Mathf.RoundToInt(a.z) == Mathf.RoundToInt(b.z);
}
public static List<AttractMove> GetAttractMoves(List<GameObject> blocks)
    {
        List<AttractMove> result = new List<AttractMove>();

        if (blocks == null || blocks.Count < 2)
            return result;

        // =========================
        // 1️⃣ 转 Cube + Y层过滤（关键补丁）
        // =========================
        var cubes = blocks
            .Select(b => b.GetComponent<Cube>())
            .Where(c =>
                c != null &&
                Mathf.RoundToInt(c.transform.position.y) == 0 // ⭐只处理同一层
            )
            .ToList();

        // =========================
        // 2️⃣ 按颜色分组
        // =========================
        var colorGroups = cubes.GroupBy(c => c.ColorType);

        foreach (var colorGroup in colorGroups)
        {
            var sameColor = colorGroup.ToList();

            if (sameColor.Count < 2)
                continue;

            // =========================
            // 3️⃣ X轴分组 → Z最大吸
            // =========================
            var xLines = sameColor.GroupBy(c => Mathf.RoundToInt(c.transform.position.x));

            foreach (var line in xLines)
            {
                var list = line.ToList();
                if (list.Count < 2) continue;

                var sorted = list
                    .OrderByDescending(c => c.transform.position.z)
                    .ToList();

                var target = sorted[0];
                Vector3 basePos = target.transform.position;

                for (int i = 1; i < sorted.Count; i++)
                {
                    var c = sorted[i];

                    if (IsBlocked(c.gameObject, target.gameObject, blocks))
                        continue;

                    Vector3 targetPos = basePos - new Vector3(0, 0, step * i);

                    targetPos = ClampToBoard(targetPos);
                    if (IsSamePosition(c.transform.position, targetPos))
                    continue;
                    result.Add(new AttractMove
                    {
                        block = c.gameObject,
                        targetPos = targetPos
                    });
                }
            }

            // =========================
            // 4️⃣ Z轴分组 → X最大吸
            // =========================
            var zLines = sameColor.GroupBy(c => Mathf.RoundToInt(c.transform.position.z));

            foreach (var line in zLines)
            {
                var list = line.ToList();
                if (list.Count < 2) continue;

                var sorted = list
                    .OrderByDescending(c => c.transform.position.x)
                    .ToList();

                var target = sorted[0];
                Vector3 basePos = target.transform.position;

                for (int i = 1; i < sorted.Count; i++)
                {
                    var c = sorted[i];

                    if (IsBlocked(c.gameObject, target.gameObject, blocks))
                        continue;

                    Vector3 targetPos = basePos - new Vector3(step * i, 0, 0);

                    targetPos = ClampToBoard(targetPos);
                    if (IsSamePosition(c.transform.position, targetPos))
                    continue;
                    result.Add(new AttractMove
                    {
                        block = c.gameObject,
                        targetPos = targetPos
                    });
                }
            }
        }

        return result;
    }

    // =========================
    // 🔥 边界控制（新增核心）
    // =========================
    static Vector3 ClampToBoard(Vector3 pos)
    {
        pos.x = Mathf.Clamp(Mathf.Round(pos.x), MinX, MaxX);
        pos.y = Mathf.Round(pos.y);
        pos.z = Mathf.Clamp(Mathf.Round(pos.z), MinZ, MaxZ);
        return pos;
    }

    // =========================
    // 阻挡检测（保留原逻辑）
    // =========================
    public static bool IsBlocked(GameObject a, GameObject b, List<GameObject> all)
    {
        Vector3 aPos = a.transform.position;
        Vector3 bPos = b.transform.position;

        Vector3 dir = bPos - aPos;
        Vector3 dirXZ = new Vector3(dir.x, 0, dir.z);

        float distance = dirXZ.magnitude;
        if (distance < 0.01f)
            return false;

        Vector3 direction = dirXZ.normalized;

        Cube aCube = a.GetComponent<Cube>();

        foreach (var c in all)
        {
            if (c == a || c == b)
                continue;

            Cube cCube = c.GetComponent<Cube>();
            if (cCube == null)
                continue;

            Vector3 toC = c.transform.position - aPos;
            Vector3 toCXZ = new Vector3(toC.x, 0, toC.z);

            float proj = Vector3.Dot(toCXZ, direction);

            if (proj <= 0 || proj >= distance)
                continue;

            Vector3 closest = direction * proj;
            float offset = (toCXZ - closest).magnitude;

            if (offset < 0.5f)
            {
                if (cCube.ColorType != aCube.ColorType)
                    return true;
            }
        }

        return false;
    }
    public static List<GameObject> FindMatchesToList(List<GameObject> blocks,int boomNum)
{
    List<GameObject> result = new List<GameObject>();

    // 👉 建表：坐标 → block
    Dictionary<Vector3Int, GameObject> grid = new Dictionary<Vector3Int, GameObject>();
    Dictionary<Vector3Int, Cube> cubeMap = new Dictionary<Vector3Int, Cube>();

    foreach (var obj in blocks)
    {
        if (obj == null) continue;

        var cube = obj.GetComponent<Cube>();
        if (cube == null) continue;

        Vector3 p = obj.transform.position;

        Vector3Int pos = new Vector3Int(
            Mathf.RoundToInt(p.x),
            Mathf.RoundToInt(p.y),
            Mathf.RoundToInt(p.z)
        );

        grid[pos] = obj;
        cubeMap[pos] = cube;
    }

    // 👉 6方向（上下左右前后）
    Vector3Int[] dirs = new Vector3Int[]
    {
        Vector3Int.right,
        Vector3Int.left,
        Vector3Int.up,
        Vector3Int.down,
        new Vector3Int(0,0,1),
        new Vector3Int(0,0,-1)
    };

    HashSet<Vector3Int> visited = new HashSet<Vector3Int>();

    // 👉 遍历所有点
    foreach (var kv in grid)
    {
        Vector3Int start = kv.Key;

        if (visited.Contains(start))
            continue;

        Cube startCube = cubeMap[start];

        // 👉 BFS队列
        Queue<Vector3Int> queue = new Queue<Vector3Int>();
        List<Vector3Int> group = new List<Vector3Int>();

        queue.Enqueue(start);
        visited.Add(start);

        while (queue.Count > 0)
        {
            var current = queue.Dequeue();
            group.Add(current);

            foreach (var dir in dirs)
            {
                Vector3Int next = current + dir;

                if (visited.Contains(next))
                    continue;

                if (!cubeMap.ContainsKey(next))
                    continue;

                // 👉 同色才扩展
                if (cubeMap[next].ColorType != startCube.ColorType)
                    continue;

                visited.Add(next);
                queue.Enqueue(next);
            }
        }

        // 👉 满足 ≥3 才算一组
        if (group.Count >= boomNum)
        {
            foreach (var pos in group)
            {
                 result.Add(grid[pos]);
            }

           
        }
    }

    return result;
}
}
