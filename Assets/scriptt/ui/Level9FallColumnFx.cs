// SPDX-License-Identifier: MIT
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;

/// <summary>
/// 侧堆关和第三关：下落方块正下方到地面的半透明方柱，外观对齐方位消除的竖向提示。
/// </summary>
public static class Level9FallColumnFx
{
    const float Thick = 0.92f;
    const float GroundBottom = -0.5f;
    /// <summary>水平对齐格子外观中心；竖直向上抬半格。</summary>
    const float XzOffset = -0.5f;
    const float YOffset = 0.5f;

    static readonly Color Tint = new Color(0.4f, 0.95f, 1f, 0.1f);

    static GameObject s_root;
    static Material s_mat;
    static readonly List<GameObject> s_pool = new List<GameObject>();
    static readonly Dictionary<long, float> s_lowest = new Dictionary<long, float>();
    static readonly Dictionary<long, Vector2> s_xz = new Dictionary<long, Vector2>();

    public static void Sync(PlayerController pc)
    {
        if (!ShouldShow(pc))
        {
            Hide();
            return;
        }

        s_lowest.Clear();
        s_xz.Clear();
        List<GameObject> clones = pc.clones;
        for (int i = 0; i < clones.Count; i++)
        {
            GameObject cube = clones[i];
            if (cube == null || !cube.activeInHierarchy) continue;
            Vector3 p = cube.transform.position;
            int x = Mathf.RoundToInt(p.x);
            int z = Mathf.RoundToInt(p.z);
            long key = ((long)x << 32) | (uint)z;
            if (!s_lowest.TryGetValue(key, out float y) || p.y < y)
            {
                s_lowest[key] = p.y;
                s_xz[key] = new Vector2(p.x, p.z);
            }
        }

        EnsureRoot();
        int used = 0;
        foreach (var kv in s_lowest)
        {
            float top = kv.Value - 0.5f;
            float height = top - GroundBottom;
            if (height < 0.04f) continue;
            Vector2 xz = s_xz[kv.Key];
            GameObject col = Rent(used++);
            col.SetActive(true);
            col.transform.position = new Vector3(
                xz.x + XzOffset,
                (GroundBottom + top) * 0.5f + YOffset,
                xz.y + XzOffset);
            col.transform.localScale = new Vector3(Thick, height, Thick);
        }

        for (int i = used; i < s_pool.Count; i++)
        {
            if (s_pool[i] != null)
                s_pool[i].SetActive(false);
        }
    }

    public static void Hide()
    {
        for (int i = 0; i < s_pool.Count; i++)
        {
            if (s_pool[i] != null)
                s_pool[i].SetActive(false);
        }
    }

    static bool ShouldShow(PlayerController pc)
    {
        if (!ChapterUtil.UsesLevel9Ghost) return false;
        if (pc == null || pc.clones == null || pc.clones.Count == 0) return false;
        if (StatusContant.FLAG != 1 || StatusContant.UPDATEFLAG != 1) return false;
        if (StatusContant.GAMESTATUS != 1) return false;
        return true;
    }

    static void EnsureRoot()
    {
        if (s_root != null) return;
        s_root = new GameObject("Level9FallColumns");
        Object.DontDestroyOnLoad(s_root);
    }

    static GameObject Rent(int index)
    {
        EnsureRoot();
        while (s_pool.Count <= index)
        {
            GameObject go = GameObject.CreatePrimitive(PrimitiveType.Cube);
            go.name = "Level9FallColumn";
            go.transform.SetParent(s_root.transform, false);
            Object.Destroy(go.GetComponent<Collider>());
            MeshRenderer mr = go.GetComponent<MeshRenderer>();
            mr.sharedMaterial = ResolveMat();
            mr.shadowCastingMode = ShadowCastingMode.Off;
            mr.receiveShadows = false;
            s_pool.Add(go);
        }
        return s_pool[index];
    }

    static Material ResolveMat()
    {
        if (s_mat != null) return s_mat;
        Shader sh = Shader.Find("Custom/UnlitTransparentDoubleSided");
        if (sh == null) sh = Shader.Find("Sprites/Default");
        if (sh == null) sh = Shader.Find("Universal Render Pipeline/Unlit");
        if (sh == null) sh = Shader.Find("Unlit/Color");
        s_mat = new Material(sh != null ? sh : Shader.Find("Sprites/Default"));
        s_mat.name = "Level9FallColumnMat";
        if (s_mat.HasProperty("_Surface"))
            s_mat.SetFloat("_Surface", 1f);
        if (s_mat.HasProperty("_SrcBlend"))
            s_mat.SetFloat("_SrcBlend", (float)BlendMode.SrcAlpha);
        if (s_mat.HasProperty("_DstBlend"))
            s_mat.SetFloat("_DstBlend", (float)BlendMode.OneMinusSrcAlpha);
        if (s_mat.HasProperty("_ZWrite"))
            s_mat.SetFloat("_ZWrite", 0f);
        s_mat.renderQueue = 3000;
        if (s_mat.HasProperty("_Color"))
            s_mat.SetColor("_Color", Tint);
        if (s_mat.HasProperty("_BaseColor"))
            s_mat.SetColor("_BaseColor", Tint);
        s_mat.color = Tint;
        return s_mat;
    }
}
