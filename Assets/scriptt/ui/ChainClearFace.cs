using System.Collections.Generic;
using DG.Tweening;
using UnityEngine;
using UnityEngine.Rendering;

/// <summary>
/// 传递消除：落地后先搜锁定最长六面相邻路线，整路高亮，再按序逐个消除。
/// </summary>
public static class ChainClearFace
{
    public const string RootName = "ChainClearFace";
    public const string GlowName = "ChainClearGlow";
    public const string RouteFrameName = "ChainClearRouteFrame";
    public const string PulseTweenId = "ChainClearPulse";
    public const string HighlightTweenId = "ChainClearHighlight";

    static readonly Vector3Int[] Dirs =
    {
        Vector3Int.right, Vector3Int.left, Vector3Int.up, Vector3Int.down,
        new Vector3Int(0, 0, 1), new Vector3Int(0, 0, -1)
    };

    static Texture2D s_tex;
    static Material s_glowMat;

    public static bool Armed { get; private set; }

    public static void Arm(IList<GameObject> blocks)
    {
        Armed = true;
        GameUtils.StampWithFlash(blocks, () =>
        {
            if (!Armed) return;
            ApplyToBlocks(blocks);
        });
    }

    public static void Disarm()
    {
        Armed = false;
        DOTween.Kill(GameUtils.SkillFaceDelayId);
    }

    public static void StopPulseAndReset(IList<GameObject> blocks)
    {
        DOTween.Kill(PulseTweenId);
        GameUtils.KillClearHighlightBlink(HighlightTweenId, restore: true);
        if (blocks == null) return;
        for (int i = 0; i < blocks.Count; i++)
        {
            if (blocks[i] != null)
                blocks[i].transform.localScale = Vector3.one;
        }
    }

    public static void ApplyToBlocks(IList<GameObject> blocks)
    {
        if (blocks == null) return;
        Texture2D tex = EnsureTex();
        if (tex == null) return;
        for (int i = 0; i < blocks.Count; i++)
        {
            if (blocks[i] == null) continue;
            GameUtils.ApplyBlockFaceDecals(blocks[i].transform, RootName, tex);
            Cube cube = blocks[i].GetComponent<Cube>();
            if (cube != null)
                cube.chainClearStamped = true;
        }
    }

    public static void ClearFromBlocks(IList<GameObject> blocks)
    {
        if (blocks == null) return;
        for (int i = 0; i < blocks.Count; i++)
            ClearFromBlock(blocks[i]);
    }

    public static void ClearFromBlock(GameObject block)
    {
        if (block == null) return;
        Cube cube = block.GetComponent<Cube>();
        if (cube != null)
            cube.chainClearStamped = false;
        DOTween.Kill(block.transform);
        block.transform.localScale = Vector3.one;
        HideGlow(block);
        Transform root = GameUtils.FindDirectChild(block.transform, RootName);
        if (root != null)
            root.gameObject.SetActive(false);
    }

    /// <summary>
    /// 以下落件为起点走六面相邻最长路线（同长比总高度，再随机）。
    /// 不含相邻时返回空列表。不穷举所有路径，避免递归卡死。
    /// </summary>
    public static List<GameObject> FindLockedRoute(IList<GameObject> roots, IList<GameObject> board)
    {
        var best = new List<List<GameObject>>();
        int bestLen = 0;
        int bestHeight = int.MinValue;
        if (roots == null || roots.Count == 0)
            return new List<GameObject>();

        var occ = new Dictionary<(int x, int y, int z), GameObject>();
        AddOccupants(board, occ);
        AddOccupants(roots, occ);

        var rootSet = new HashSet<GameObject>();
        for (int i = 0; i < roots.Count; i++)
        {
            if (roots[i] != null)
                rootSet.Add(roots[i]);
        }
        if (rootSet.Count == 0)
            return new List<GameObject>();

        const int tries = 8;
        foreach (GameObject root in rootSet)
        {
            if (root == null) continue;
            for (int t = 0; t < tries; t++)
            {
                int[] order = ShuffledDirOrder();
                List<GameObject> path = WalkGreedy(root, rootSet, occ, order, t % 2 == 0);
                Consider(path, ref bestLen, ref bestHeight, best);
            }
        }

        if (bestLen <= 1 || best.Count == 0)
            return new List<GameObject>();
        return best[Random.Range(0, best.Count)];
    }

    public static void ShowRouteHighlight(IList<GameObject> route, bool blink = true)
    {
        if (route == null)
            return;
        if (blink)
            GameUtils.StartClearHighlightBlink(route, HighlightTweenId, 0.45f, 0.08f);
        for (int i = 0; i < route.Count; i++)
            AttachGlowShell(route[i]);
        PulseGlowMat();
    }

    public static void HideRouteHighlight(IList<GameObject> list)
    {
        GameUtils.KillClearHighlightBlink(HighlightTweenId, restore: true);
        DOTween.Kill(PulseTweenId);
        if (list == null)
            return;
        for (int i = 0; i < list.Count; i++)
            HideGlow(list[i]);
    }

    public static void HideGlow(GameObject block)
    {
        if (block == null)
            return;
        DOTween.Kill(block.transform);
        DestroyNamed(block.transform, RouteFrameName);
        DestroyNamed(block.transform, GlowName);
        Transform visual = GameUtils.GetBlockVisualRoot(block.transform);
        if (visual != null)
            visual.gameObject.SetActive(true);
        GameUtils.ShowBlockVisual(block.transform);
        PlayerController pc = PlayerController.Instance;
        if (pc != null && pc.IsFlatViewPitch())
            GameUtils.HideFaceDecals(block.transform);
        else
            GameUtils.RevealFaceDecals(block.transform);
        block.transform.localScale = Vector3.one;
    }

    static void DestroyNamed(Transform blockRoot, string name)
    {
        if (blockRoot == null)
            return;
        Transform t = GameUtils.FindDirectChild(blockRoot, name);
        if (t == null)
        {
            Transform visual = GameUtils.GetBlockVisualRoot(blockRoot);
            if (visual != null)
                t = GameUtils.FindDirectChild(visual, name);
        }
        if (t != null)
            Object.Destroy(t.gameObject);
    }

    static void AttachGlowShell(GameObject block)
    {
        if (block == null)
            return;
        DestroyNamed(block.transform, RouteFrameName);
        DestroyNamed(block.transform, GlowName);
        Material mat = GlowMat();
        if (mat == null)
            return;
        Transform visual = GameUtils.GetBlockVisualRoot(block.transform);
        var root = new GameObject(GlowName);
        root.layer = block.layer;
        root.transform.SetParent(block.transform, false);
        if (visual != null)
        {
            root.transform.localPosition = visual.localPosition;
            root.transform.localRotation = visual.localRotation;
            root.transform.localScale = visual.localScale * 1.008f;
        }
        else
        {
            root.transform.localPosition = Vector3.zero;
            root.transform.localRotation = Quaternion.identity;
            root.transform.localScale = Vector3.one * 1.008f;
        }

        MeshFilter body = null;
        if (visual != null)
            body = visual.GetComponent<MeshFilter>();
        if ((body == null || body.sharedMesh == null) && visual != null)
        {
            MeshFilter[] src = visual.GetComponentsInChildren<MeshFilter>(true);
            for (int i = 0; i < src.Length; i++)
            {
                MeshFilter mf = src[i];
                if (mf == null || mf.sharedMesh == null)
                    continue;
                if (IsStampTransform(mf.transform))
                    continue;
                body = mf;
                break;
            }
        }
        if (body != null)
        {
            var go = new GameObject("GlowMesh");
            go.layer = block.layer;
            go.transform.SetParent(root.transform, false);
            go.transform.localPosition = Vector3.zero;
            go.transform.localRotation = Quaternion.identity;
            go.transform.localScale = Vector3.one;
            go.AddComponent<MeshFilter>().sharedMesh = body.sharedMesh;
            SetupGlowRenderer(go.AddComponent<MeshRenderer>(), mat);
        }
        else
        {
            var cube = GameObject.CreatePrimitive(PrimitiveType.Cube);
            Object.Destroy(cube.GetComponent<Collider>());
            cube.name = "GlowMesh";
            cube.layer = block.layer;
            cube.transform.SetParent(root.transform, false);
            cube.transform.localPosition = Vector3.zero;
            cube.transform.localRotation = Quaternion.identity;
            cube.transform.localScale = Vector3.one;
            SetupGlowRenderer(cube.GetComponent<MeshRenderer>(), mat);
        }
    }

    static void SetupGlowRenderer(MeshRenderer mr, Material mat)
    {
        if (mr == null)
            return;
        mr.sharedMaterial = mat;
        mr.shadowCastingMode = ShadowCastingMode.Off;
        mr.receiveShadows = false;
        mr.lightProbeUsage = LightProbeUsage.Off;
        mr.reflectionProbeUsage = ReflectionProbeUsage.Off;
        mr.allowOcclusionWhenDynamic = false;
        mr.sortingOrder = 40;
    }

    static bool IsStampTransform(Transform t)
    {
        while (t != null)
        {
            string n = t.name;
            if (n == GlowName || n == RootName || n == RouteFrameName || n == BlockFaceDigit.RootName
                || n == SkillMarkArt.FrameRootName || n == SkillMarkArt.GlowRootName
                || n == GoldLaneRound.FaceRootName || n == GoldLaneRound.GlowRootName
                || n == HouseSupplyPad.FaceRootName || n == HouseSupplyPad.GlowRootName)
                return true;
            t = t.parent;
        }
        return false;
    }

    static Material GlowMat()
    {
        if (s_glowMat == null)
        {
            Shader sh = PlayerShaderUtil.GetHdrAdditive();
            if (sh == null)
                return null;
            s_glowMat = new Material(sh) { name = "ChainClearGlowMat" };
            s_glowMat.SetTexture("_MainTex", Texture2D.whiteTexture);
            s_glowMat.mainTexture = Texture2D.whiteTexture;
            s_glowMat.renderQueue = 3000;
        }
        SetGlowLum(0.08f);
        return s_glowMat;
    }

    static void PulseGlowMat()
    {
        DOTween.Kill(PulseTweenId);
        if (s_glowMat == null)
            return;
        DOTween.To(() => 0.03f, SetGlowLum, 0.08f, 0.45f)
            .SetEase(Ease.InOutSine)
            .SetLoops(-1, LoopType.Yoyo)
            .SetUpdate(true)
            .SetId(PulseTweenId);
    }

    static void SetGlowLum(float u)
    {
        if (s_glowMat == null)
            return;
        Color c = new Color(0.05f * u, 0.12f * u, 0.16f * u, 1f);
        if (s_glowMat.HasProperty("_Color"))
            s_glowMat.SetColor("_Color", c);
        s_glowMat.color = c;
    }

    static void AddOccupants(IList<GameObject> list, Dictionary<(int x, int y, int z), GameObject> occ)
    {
        if (list == null) return;
        for (int i = 0; i < list.Count; i++)
        {
            GameObject b = list[i];
            if (b == null) continue;
            occ[CellOf(b)] = b;
        }
    }

    static int[] ShuffledDirOrder()
    {
        int[] order = { 0, 1, 2, 3, 4, 5 };
        for (int i = order.Length - 1; i > 0; i--)
        {
            int j = Random.Range(0, i + 1);
            int tmp = order[i];
            order[i] = order[j];
            order[j] = tmp;
        }
        return order;
    }

    static List<GameObject> WalkGreedy(
        GameObject start,
        HashSet<GameObject> rootSet,
        Dictionary<(int x, int y, int z), GameObject> occ,
        int[] dirOrder,
        bool preferRemain)
    {
        var path = new List<GameObject> { start };
        var visited = new HashSet<GameObject>(rootSet);
        GameObject cur = start;
        while (true)
        {
            GameObject pick = null;
            int bestScore = int.MinValue;
            for (int i = 0; i < dirOrder.Length; i++)
            {
                Vector3Int d = Dirs[dirOrder[i]];
                var cell = CellOf(cur);
                var next = (cell.x + d.x, cell.y + d.y, cell.z + d.z);
                if (!occ.TryGetValue(next, out GameObject nb) || nb == null)
                    continue;
                if (visited.Contains(nb) || GameUtils.IsIndestructible(nb))
                    continue;
                visited.Add(nb);
                int remain = CountReachable(nb, visited, occ);
                int unusedAdj = CountUnusedAdj(nb, visited, occ);
                visited.Remove(nb);
                int score = preferRemain ? remain * 16 - unusedAdj : -unusedAdj * 16 + remain;
                if (pick == null || score > bestScore)
                {
                    bestScore = score;
                    pick = nb;
                }
            }
            if (pick == null)
                break;
            path.Add(pick);
            visited.Add(pick);
            cur = pick;
        }
        return path;
    }

    static int CountUnusedAdj(
        GameObject current,
        HashSet<GameObject> visited,
        Dictionary<(int x, int y, int z), GameObject> occ)
    {
        if (current == null)
            return 0;
        var cell = CellOf(current);
        int n = 0;
        for (int i = 0; i < Dirs.Length; i++)
        {
            Vector3Int d = Dirs[i];
            var next = (cell.x + d.x, cell.y + d.y, cell.z + d.z);
            if (!occ.TryGetValue(next, out GameObject b) || b == null)
                continue;
            if (visited.Contains(b) || GameUtils.IsIndestructible(b))
                continue;
            n++;
        }
        return n;
    }

    static void Consider(
        List<GameObject> path,
        ref int bestLen,
        ref int bestHeight,
        List<List<GameObject>> best)
    {
        if (path == null || path.Count <= 1)
            return;
        int len = path.Count;
        int height = SumHeight(path);
        if (len > bestLen || (len == bestLen && height > bestHeight))
        {
            bestLen = len;
            bestHeight = height;
            best.Clear();
            best.Add(new List<GameObject>(path));
            return;
        }
        if (len == bestLen && height == bestHeight)
            best.Add(new List<GameObject>(path));
    }

    static int CountReachable(
        GameObject current,
        HashSet<GameObject> visited,
        Dictionary<(int x, int y, int z), GameObject> occ)
    {
        if (current == null)
            return 0;
        var start = CellOf(current);
        var seen = new HashSet<(int x, int y, int z)> { start };
        var q = new Queue<(int x, int y, int z)>();
        q.Enqueue(start);
        int n = 0;
        while (q.Count > 0)
        {
            var c = q.Dequeue();
            for (int i = 0; i < Dirs.Length; i++)
            {
                Vector3Int d = Dirs[i];
                var next = (c.x + d.x, c.y + d.y, c.z + d.z);
                if (!seen.Add(next))
                    continue;
                if (!occ.TryGetValue(next, out GameObject b) || b == null)
                    continue;
                if (visited.Contains(b) || GameUtils.IsIndestructible(b))
                    continue;
                n++;
                q.Enqueue(next);
            }
        }
        return n;
    }

    static int SumHeight(List<GameObject> path)
    {
        int h = 0;
        for (int i = 0; i < path.Count; i++)
        {
            GameObject b = path[i];
            if (b == null) continue;
            h += Mathf.RoundToInt(b.transform.position.y);
        }
        return h;
    }

    static (int x, int y, int z) CellOf(GameObject b)
    {
        Vector3 p = b.transform.position;
        return (Mathf.RoundToInt(p.x), Mathf.RoundToInt(p.y), Mathf.RoundToInt(p.z));
    }

    static Texture2D EnsureTex()
    {
        if (s_tex != null)
            return s_tex;
        const int n = 64;
        var tex = new Texture2D(n, n, TextureFormat.RGBA32, false)
        {
            name = "ChainClearFaceTex",
            filterMode = FilterMode.Bilinear,
            wrapMode = TextureWrapMode.Clamp
        };
        var px = new Color32[n * n];
        for (int i = 0; i < px.Length; i++)
            px[i] = new Color32(0, 0, 0, 0);
        FillSquare(px, n, 8, 36, 18);
        FillSquare(px, n, 24, 36, 18);
        FillSquare(px, n, 24, 20, 18);
        FillSquare(px, n, 40, 20, 18);
        tex.SetPixels32(px);
        tex.Apply(false, false);
        s_tex = tex;
        return s_tex;
    }

    static void FillSquare(Color32[] px, int n, int x, int y, int size)
    {
        var ink = new Color32(255, 255, 255, 255);
        for (int j = 0; j < size; j++)
        {
            for (int i = 0; i < size; i++)
            {
                int xx = x + i;
                int yy = y + j;
                if (xx < 0 || yy < 0 || xx >= n || yy >= n) continue;
                px[yy * n + xx] = ink;
            }
        }
    }
}
