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
    public const string PulseTweenId = "ChainClearPulse";
    public const string HighlightTweenId = "ChainClearHighlight";
    public const int MaxSteps = 30;
    const int MaxSearchNodes = 8000;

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
    /// 以 4 个根节点为起点搜所有合法路线，锁定最长一条（同长比总高度，再随机）。
    /// 不含相邻时返回空列表。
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

        int searchNodes = 0;
        foreach (GameObject root in rootSet)
        {
            if (root == null) continue;
            var path = new List<GameObject> { root };
            var visited = new HashSet<GameObject>(rootSet);
            Search(root, path, visited, occ, ref bestLen, ref bestHeight, best, ref searchNodes);
            if (bestLen >= MaxSteps || searchNodes >= MaxSearchNodes)
                break;
        }

        if (bestLen <= 1 || best.Count == 0)
            return new List<GameObject>();
        return best[Random.Range(0, best.Count)];
    }

    public static void ShowRouteHighlight(IList<GameObject> route)
    {
        if (route == null)
            return;
        for (int i = 0; i < route.Count; i++)
            AttachGlow(route[i]);
    }

    public static void HideRouteHighlight(IList<GameObject> list)
    {
        if (list == null)
            return;
        for (int i = 0; i < list.Count; i++)
            HideGlow(list[i]);
    }

    public static void HideGlow(GameObject block)
    {
        if (block == null)
            return;
        Transform glow = FindGlow(block.transform);
        if (glow != null)
            Object.Destroy(glow.gameObject);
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

    static Transform FindGlow(Transform blockRoot)
    {
        if (blockRoot == null)
            return null;
        Transform direct = GameUtils.FindDirectChild(blockRoot, GlowName);
        if (direct != null)
            return direct;
        Transform visual = GameUtils.GetBlockVisualRoot(blockRoot);
        if (visual != null)
            return GameUtils.FindDirectChild(visual, GlowName);
        return null;
    }

    static void AttachGlow(GameObject block)
    {
        if (block == null)
            return;
        HideGlow(block);
        Transform visual = GameUtils.GetBlockVisualRoot(block.transform);
        Material mat = GlowMat();
        if (mat == null)
            return;

        var root = new GameObject(GlowName);
        root.layer = block.layer;
        root.transform.SetParent(block.transform, false);
        if (visual != null)
        {
            root.transform.localPosition = visual.localPosition;
            root.transform.localRotation = visual.localRotation;
            root.transform.localScale = visual.localScale;
        }
        else
        {
            root.transform.localPosition = Vector3.zero;
            root.transform.localRotation = Quaternion.identity;
            root.transform.localScale = Vector3.one;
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
            if (visual != null && body.transform != visual)
            {
                go.transform.localPosition = visual.InverseTransformPoint(body.transform.position);
                go.transform.localRotation = Quaternion.Inverse(visual.rotation) * body.transform.rotation;
                Vector3 vs = visual.lossyScale;
                Vector3 bs = body.transform.lossyScale;
                go.transform.localScale = new Vector3(
                    vs.x > 0.0001f ? bs.x / vs.x : 1f,
                    vs.y > 0.0001f ? bs.y / vs.y : 1f,
                    vs.z > 0.0001f ? bs.z / vs.z : 1f);
            }
            else
            {
                go.transform.localPosition = Vector3.zero;
                go.transform.localRotation = Quaternion.identity;
                go.transform.localScale = Vector3.one;
            }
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

        if (visual != null)
            visual.gameObject.SetActive(false);
        GameUtils.HideFaceDecals(block.transform);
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
            if (n == GlowName || n == RootName || n == BlockFaceDigit.RootName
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
        if (s_glowMat != null)
        {
            s_glowMat.SetColor("_Color", new Color(2.2f, 2.2f, 2.2f, 1f));
            return s_glowMat;
        }
        Shader sh = PlayerShaderUtil.GetHdrAdditive();
        if (sh == null)
            return null;
        s_glowMat = new Material(sh) { name = "ChainClearGlowMat" };
        s_glowMat.SetTexture("_MainTex", Texture2D.whiteTexture);
        s_glowMat.mainTexture = Texture2D.whiteTexture;
        s_glowMat.SetColor("_Color", new Color(2.2f, 2.2f, 2.2f, 1f));
        s_glowMat.renderQueue = 3000;
        return s_glowMat;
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

    static void Search(
        GameObject current,
        List<GameObject> path,
        HashSet<GameObject> visited,
        Dictionary<(int x, int y, int z), GameObject> occ,
        ref int bestLen,
        ref int bestHeight,
        List<List<GameObject>> best,
        ref int searchNodes)
    {
        if (bestLen >= MaxSteps)
            return;
        searchNodes++;
        if (searchNodes >= MaxSearchNodes)
        {
            Consider(path, ref bestLen, ref bestHeight, best);
            return;
        }
        if (path.Count >= MaxSteps)
        {
            Consider(path, ref bestLen, ref bestHeight, best);
            return;
        }

        int cap = MaxSteps - path.Count;
        int extra = CountReachable(current, visited, occ, cap);
        if (path.Count + extra < bestLen)
            return;

        var cell = CellOf(current);
        bool extended = false;
        for (int i = 0; i < Dirs.Length; i++)
        {
            Vector3Int d = Dirs[i];
            var next = (cell.x + d.x, cell.y + d.y, cell.z + d.z);
            if (!occ.TryGetValue(next, out GameObject nb) || nb == null)
                continue;
            if (visited.Contains(nb) || GameUtils.IsIndestructible(nb))
                continue;
            extended = true;
            path.Add(nb);
            visited.Add(nb);
            Search(nb, path, visited, occ, ref bestLen, ref bestHeight, best, ref searchNodes);
            visited.Remove(nb);
            path.RemoveAt(path.Count - 1);
            if (bestLen >= MaxSteps || searchNodes >= MaxSearchNodes)
                return;
        }

        if (!extended)
            Consider(path, ref bestLen, ref bestHeight, best);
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
        Dictionary<(int x, int y, int z), GameObject> occ,
        int cap)
    {
        if (current == null || cap <= 0)
            return 0;
        var start = CellOf(current);
        var seen = new HashSet<(int x, int y, int z)> { start };
        var q = new Queue<(int x, int y, int z)>();
        q.Enqueue(start);
        int n = 0;
        while (q.Count > 0 && n < cap)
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
                if (n >= cap)
                    return n;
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
