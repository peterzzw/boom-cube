using System.Collections.Generic;
using DG.Tweening;
using UnityEngine;
using UnityEngine.Rendering;

/// <summary>
/// 范围爆炸：按几何三圈铺半透明框 500ms，再交给按圈引爆。
/// </summary>
public static class RangeBlastRangeFx
{
    public const float PreviewSec = 0.5f;
    public const string TweenId = "RangeBlastPreview";

    const float Cell = 1f;
    const float XzOffset = -0.5f;

    static readonly Color Tint = new Color(1f, 0.55f, 0.22f, 0.42f);

    static GameObject s_root;
    static Material s_mat;

    public static void Cancel()
    {
        DOTween.Kill(TweenId);
        DestroyRoot();
    }

    public static void Show(Dictionary<(int x, int y, int z), int> cellDist, System.Action onHidden)
    {
        Show(cellDist, onHidden, Tint);
    }

    public static void Show(
        Dictionary<(int x, int y, int z), int> cellDist,
        System.Action onHidden,
        Color tint)
    {
        Cancel();
        if (cellDist == null || cellDist.Count == 0)
        {
            onHidden?.Invoke();
            return;
        }

        s_root = new GameObject("RangeBlastPreview");
        UnityEngine.Object.DontDestroyOnLoad(s_root);
        int placed = 0;
        foreach (var kv in cellDist)
        {
            var c = kv.Key;
            if (c.y < 0) continue;
            if (!Level8PushWall.IsInsideBlastField(c.x, c.z)) continue;
            PlaceCell(s_root.transform, c.x, c.y, c.z, tint);
            placed++;
        }
        if (placed == 0)
        {
            DestroyRoot();
            onHidden?.Invoke();
            return;
        }

        OmniClearSfx.PlayPreview();
        DOVirtual.DelayedCall(PreviewSec, () =>
        {
            DestroyRoot();
            onHidden?.Invoke();
        }).SetUpdate(true).SetId(TweenId);
    }

    static void PlaceCell(Transform parent, int x, int y, int z, Color tint)
    {
        var go = GameObject.CreatePrimitive(PrimitiveType.Cube);
        go.name = "RangeCell";
        go.transform.SetParent(parent, false);
        go.transform.position = new Vector3(x + XzOffset, y, z + XzOffset);
        go.transform.localScale = new Vector3(Cell, Cell, Cell);
        UnityEngine.Object.Destroy(go.GetComponent<Collider>());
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
            s_mat.name = "RangeBlastRangeMat";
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
        UnityEngine.Object.Destroy(s_root);
        s_root = null;
    }
}
