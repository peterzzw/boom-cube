using System.Collections.Generic;
using DG.Tweening;
using UnityEngine;
using UnityEngine.Rendering;

/// <summary>
/// 多方位消除：先铺整排/整列/整纵半透明框 500ms，再交给正常消除。
/// </summary>
public static class OmniClearLineFx
{
    public const float PreviewSec = 0.5f;
    public const string TweenId = "OmniClearPreview";

    const float Thick = 0.92f;
    const float XzOffset = -0.5f;
    const int YMin = 0;
    const int YFallbackMax = 10;

    static readonly Color Tint = new Color(0.4f, 0.95f, 1f, 0.5f);

    static GameObject s_root;
    static Material s_mat;

    public static void Cancel()
    {
        DOTween.Kill(TweenId);
        DestroyRoot();
    }

    public static int CountLines(
        HashSet<(int x, int y, int z)> origins,
        HashSet<(int x, int y, int z)> victimCells)
    {
        return CollectLines(origins, victimCells).Count;
    }

    public static void Show(
        HashSet<(int x, int y, int z)> origins,
        HashSet<(int x, int y, int z)> victimCells,
        System.Action onHidden)
    {
        Show(origins, victimCells, onHidden, Tint);
    }

    public static void Show(
        HashSet<(int x, int y, int z)> origins,
        HashSet<(int x, int y, int z)> victimCells,
        System.Action onHidden,
        Color tint)
    {
        Cancel();
        List<Line> lines = CollectLines(origins, victimCells);
        if (lines.Count == 0)
        {
            onHidden?.Invoke();
            return;
        }

        s_root = new GameObject("OmniClearLinePreview");
        Object.DontDestroyOnLoad(s_root);
        int yMax = ResolveYMax(origins, victimCells);
        for (int i = 0; i < lines.Count; i++)
            PlaceLine(s_root.transform, lines[i], yMax, tint);
        OmniClearSfx.PlayPreview();

        DOVirtual.DelayedCall(PreviewSec, () =>
        {
            DestroyRoot();
            onHidden?.Invoke();
        }).SetUpdate(true).SetId(TweenId);
    }

    struct Line
    {
        public int kind; // 0=X排 1=Z纵 2=Y列
        public int a;
        public int b;
    }

    static List<Line> CollectLines(
        HashSet<(int x, int y, int z)> origins,
        HashSet<(int x, int y, int z)> victimCells)
    {
        var list = new List<Line>();
        var seen = new HashSet<(int, int, int)>();
        if (origins == null) return list;
        foreach (var o in origins)
        {
            TryAdd(list, seen, victimCells, 0, o.y, o.z);
            TryAdd(list, seen, victimCells, 1, o.x, o.y);
            TryAdd(list, seen, victimCells, 2, o.x, o.z);
        }
        return list;
    }

    static void TryAdd(
        List<Line> list,
        HashSet<(int, int, int)> seen,
        HashSet<(int x, int y, int z)> victims,
        int kind, int a, int b)
    {
        if (!seen.Add((kind, a, b))) return;
        if (!LineHasVictim(kind, a, b, victims)) return;
        list.Add(new Line { kind = kind, a = a, b = b });
    }

    static bool LineHasVictim(int kind, int a, int b, HashSet<(int x, int y, int z)> victims)
    {
        if (victims == null || victims.Count == 0) return false;
        foreach (var v in victims)
        {
            if (kind == 0 && v.y == a && v.z == b) return true;
            if (kind == 1 && v.x == a && v.y == b) return true;
            if (kind == 2 && v.x == a && v.z == b) return true;
        }
        return false;
    }

    static int ResolveYMax(
        HashSet<(int x, int y, int z)> origins,
        HashSet<(int x, int y, int z)> victims)
    {
        int max = YFallbackMax;
        if (origins != null)
        {
            foreach (var o in origins)
                if (o.y > max) max = o.y;
        }
        if (victims != null)
        {
            foreach (var v in victims)
                if (v.y > max) max = v.y;
        }
        return max;
    }

    static void PlaceLine(Transform parent, Line line, int yMax, Color tint)
    {
        Level8PushWall.GetMoveBounds(out int minX, out int maxX, out int minZ, out int maxZ);
        float spanX = maxX - minX + 1f;
        float spanZ = maxZ - minZ + 1f;
        float midX = (minX + maxX) * 0.5f + XzOffset;
        float midZ = (minZ + maxZ) * 0.5f + XzOffset;
        float yCol = (YMin + yMax) * 0.5f;
        float spanY = yMax - YMin + 1f;

        Vector3 pos;
        Vector3 scale;
        if (line.kind == 0)
        {
            pos = new Vector3(midX, line.a, line.b + XzOffset);
            scale = new Vector3(spanX, Thick, Thick);
        }
        else if (line.kind == 1)
        {
            pos = new Vector3(line.a + XzOffset, line.b, midZ);
            scale = new Vector3(Thick, Thick, spanZ);
        }
        else
        {
            pos = new Vector3(line.a + XzOffset, yCol, line.b + XzOffset);
            scale = new Vector3(Thick, spanY, Thick);
        }

        GameObject go = GameObject.CreatePrimitive(PrimitiveType.Cube);
        go.name = "OmniLine";
        go.transform.SetParent(parent, false);
        go.transform.position = pos;
        go.transform.localScale = scale;
        Object.Destroy(go.GetComponent<Collider>());
        var mr = go.GetComponent<MeshRenderer>();
        mr.sharedMaterial = ResolveMat(tint);
        mr.shadowCastingMode = ShadowCastingMode.Off;
        mr.receiveShadows = false;
    }

    static Material ResolveMat(Color tint)
    {
        if (s_mat == null)
        {
            Shader sh = Shader.Find("Custom/UnlitTransparentDoubleSided");
            if (sh == null) sh = Shader.Find("Sprites/Default");
            if (sh == null) sh = Shader.Find("Universal Render Pipeline/Unlit");
            if (sh == null) sh = Shader.Find("Unlit/Color");
            s_mat = new Material(sh != null ? sh : Shader.Find("Sprites/Default"));
            s_mat.name = "OmniClearLineMat";
            if (s_mat.HasProperty("_Surface"))
                s_mat.SetFloat("_Surface", 1f);
            if (s_mat.HasProperty("_SrcBlend"))
                s_mat.SetFloat("_SrcBlend", (float)BlendMode.SrcAlpha);
            if (s_mat.HasProperty("_DstBlend"))
                s_mat.SetFloat("_DstBlend", (float)BlendMode.OneMinusSrcAlpha);
            if (s_mat.HasProperty("_ZWrite"))
                s_mat.SetFloat("_ZWrite", 0f);
            s_mat.renderQueue = 3000;
        }
        if (s_mat.HasProperty("_Color"))
            s_mat.SetColor("_Color", tint);
        if (s_mat.HasProperty("_BaseColor"))
            s_mat.SetColor("_BaseColor", tint);
        s_mat.color = tint;
        return s_mat;
    }

    static void DestroyRoot()
    {
        if (s_root == null) return;
        Object.Destroy(s_root);
        s_root = null;
    }
}
