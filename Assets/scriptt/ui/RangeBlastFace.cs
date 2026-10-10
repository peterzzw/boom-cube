using System.Collections.Generic;
using DG.Tweening;
using UnityEngine;
using UnityEngine.Rendering;

/// <summary>
/// 范围爆炸：下落件贴炸弹图；落地后由内向外按圈消除。
/// </summary>
public static class RangeBlastFace
{
    public const string RootName = "RangeBlastFace";
    const string TexResource = "UI/skill_range_blast";
    const float FaceSize = 0.92f;
    const float Eps = 0.03f;
    const string PulseTweenId = "RangeBlastPulse";

    static Sprite s_sprite;

    /// <summary>本件已发动范围爆炸，落地后先消组合再扩圈。</summary>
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
        RangeBlastArmedSfx.Stop();
    }

    public static void StopPulseAndReset(IList<GameObject> blocks)
    {
        RangeBlastArmedSfx.Stop();
        DOTween.Kill(PulseTweenId);
        if (blocks != null)
        {
            for (int i = 0; i < blocks.Count; i++)
            {
                if (blocks[i] != null)
                    blocks[i].transform.localScale = Vector3.one;
            }
        }
    }

    public static void ApplyToBlocks(IList<GameObject> blocks)
    {
        if (blocks == null) return;
        Texture2D tex = GameUtils.LoadSkillFaceTexture(TexResource);
        if (tex == null)
        {
            Debug.LogWarning("[RangeBlastFace] 找不到贴图 Resources/" + TexResource);
            return;
        }
        for (int i = 0; i < blocks.Count; i++)
        {
            if (blocks[i] == null) continue;
            GameUtils.ApplyBlockFaceDecals(blocks[i].transform, RootName, tex);
            Cube cube = blocks[i].GetComponent<Cube>();
            if (cube != null)
                cube.rangeBlastStamped = true;
        }
    }

    public static void ClearFromBlocks(IList<GameObject> blocks)
    {
        if (blocks == null) return;
        for (int i = 0; i < blocks.Count; i++)
            ClearFromBlock(blocks[i]);
    }

    public static bool IsStamped(GameObject block)
    {
        if (block == null) return false;
        Cube cube = block.GetComponent<Cube>();
        return cube != null && cube.rangeBlastStamped;
    }

    public static void ConsumeStamp(GameObject block)
    {
        ClearFromBlock(block);
    }

    public static void ClearFromBlock(GameObject block)
    {
        if (block == null) return;
        Cube cube = block.GetComponent<Cube>();
        if (cube != null)
            cube.rangeBlastStamped = false;
        DOTween.Kill(block.transform);
        block.transform.localScale = Vector3.one;
        Transform root = GameUtils.FindDirectChild(block.transform, RootName);
        if (root != null)
            root.gameObject.SetActive(false);
    }

    static void ApplyToBlock(GameObject block, Sprite sprite)
    {
        if (block == null || sprite == null) return;
        Transform root = EnsureRoot(block.transform);
        GetFaceLayout(block.transform, out Vector3 center, out Vector3 ext);
        PlaceFace(root, "Z+", sprite, center + new Vector3(0f, 0f, ext.z + Eps), Quaternion.LookRotation(Vector3.forward));
        PlaceFace(root, "Z-", sprite, center + new Vector3(0f, 0f, -ext.z - Eps), Quaternion.LookRotation(Vector3.back));
        PlaceFace(root, "X+", sprite, center + new Vector3(ext.x + Eps, 0f, 0f), Quaternion.LookRotation(Vector3.right));
        PlaceFace(root, "X-", sprite, center + new Vector3(-ext.x - Eps, 0f, 0f), Quaternion.LookRotation(Vector3.left));
        PlaceFace(root, "Y+", sprite, center + new Vector3(0f, ext.y + Eps, 0f), Quaternion.LookRotation(Vector3.up));
    }

    static Transform EnsureRoot(Transform blockRoot)
    {
        Transform root = GameUtils.FindDirectChild(blockRoot, RootName);
        if (root != null)
        {
            root.gameObject.SetActive(true);
            return root;
        }
        var go = new GameObject(RootName);
        go.layer = blockRoot.gameObject.layer;
        go.transform.SetParent(blockRoot, false);
        go.transform.localPosition = Vector3.zero;
        go.transform.localRotation = Quaternion.identity;
        go.transform.localScale = Vector3.one;
        return go.transform;
    }

    static void PlaceFace(Transform root, string faceName, Sprite sprite, Vector3 localPos, Quaternion localRot)
    {
        Transform face = GameUtils.FindDirectChild(root, faceName);
        SpriteRenderer sr;
        if (face == null)
        {
            var go = new GameObject(faceName);
            go.layer = root.gameObject.layer;
            face = go.transform;
            face.SetParent(root, false);
            sr = go.AddComponent<SpriteRenderer>();
        }
        else
        {
            sr = face.GetComponent<SpriteRenderer>();
            if (sr == null)
                sr = face.gameObject.AddComponent<SpriteRenderer>();
            face.gameObject.SetActive(true);
        }

        face.localPosition = localPos;
        face.localRotation = localRot;
        float w = sprite.rect.width / Mathf.Max(1f, sprite.pixelsPerUnit);
        if (w < 0.01f) w = 1f;
        float s = FaceSize / w;
        face.localScale = new Vector3(s, s, s);
        sr.sprite = sprite;
        sr.color = Color.white;
        sr.sortingOrder = GameUtils.FaceDecalSortOrder;
        sr.shadowCastingMode = ShadowCastingMode.Off;
        sr.receiveShadows = false;
    }

    static Sprite ResolveSprite()
    {
        if (s_sprite != null)
            return s_sprite;
        var src = Resources.Load<Texture2D>(TexResource);
        if (src == null)
        {
            Debug.LogWarning("[RangeBlastFace] 找不到贴图 Resources/" + TexResource);
            return null;
        }
        s_sprite = Sprite.Create(src, new Rect(0f, 0f, src.width, src.height), new Vector2(0.5f, 0.5f), 100f);
        s_sprite.name = "skill_range_blast";
        return s_sprite;
    }

    static void GetFaceLayout(Transform blockRoot, out Vector3 center, out Vector3 ext)
    {
        center = Vector3.zero;
        ext = new Vector3(0.5f, 0.5f, 0.5f);
        Renderer[] rs = GameUtils.GetBlockVisualRenderers(blockRoot);
        bool any = false;
        Bounds localBounds = new Bounds(Vector3.zero, Vector3.one);
        for (int i = 0; i < rs.Length; i++)
        {
            Renderer r = rs[i];
            if (r == null || r is SpriteRenderer) continue;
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
                {
                    localBounds.Encapsulate(local);
                }
            }
        }

        if (!any) return;
        center = localBounds.center;
        ext = localBounds.extents;
        if (ext.x < 0.05f) ext.x = 0.5f;
        if (ext.y < 0.05f) ext.y = 0.5f;
        if (ext.z < 0.05f) ext.z = 0.5f;
    }
}
