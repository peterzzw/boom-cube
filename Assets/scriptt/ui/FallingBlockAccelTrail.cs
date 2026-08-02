// SPDX-License-Identifier: MIT
using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// 长按加速下落时，给当前下落件挂 TrailRenderer 拖尾；松手/落地清除。
/// 拖尾挂在方块视觉中心（Renderer.bounds），避免偏到根节点角落。
/// </summary>
public static class FallingBlockAccelTrail
{
    const string TrailChildName = "AccelTrail";
    const float Time = 0.28f;
    const float StartWidth = 0.55f;
    const float EndWidth = 0.05f;
    const float MinVertexDistance = 0.08f;

    static Material sharedMat;
    static readonly List<TrailRenderer> active = new List<TrailRenderer>(8);

    public static void Attach(IList<GameObject> clones)
    {
        Clear();
        if (clones == null || clones.Count == 0)
            return;

        EnsureMaterial();
        // 每次按下加速换一套赛博色（整组同色，便于辨认）
        Color trailColor = NextTrailColor();
        for (int i = 0; i < clones.Count; i++)
        {
            GameObject clone = clones[i];
            if (clone == null) continue;

            TrailRenderer tr = EnsureTrail(clone);
            Color c = trailColor;
            c.a = 1f;
            tr.startColor = c;
            tr.endColor = new Color(c.r, c.g, c.b, 0f);
            tr.Clear();
            tr.emitting = true;
            active.Add(tr);
        }
    }

    static int trailColorIndex;

    static readonly Color[] TrailPalette =
    {
        new Color(0.15f, 0.95f, 1f),     // 青
        new Color(0.35f, 1f, 0.45f),     // 绿
        new Color(1f, 0.35f, 0.85f),     // 品红
        new Color(1f, 0.85f, 0.2f),      // 黄
        new Color(0.55f, 0.45f, 1f),     // 紫
        new Color(1f, 0.45f, 0.25f),     // 橙
        new Color(0.4f, 0.85f, 1f),      // 冰蓝
        new Color(0.72f, 0.73f, 0.75f),  // 灰（不用白）
    };

    static Color NextTrailColor()
    {
        // 随机，并避免与上一次完全相同
        int next = Random.Range(0, TrailPalette.Length);
        if (next == trailColorIndex && TrailPalette.Length > 1)
            next = (next + 1 + Random.Range(0, TrailPalette.Length - 1)) % TrailPalette.Length;
        trailColorIndex = next;
        return TrailPalette[trailColorIndex];
    }

    public static void Clear()
    {
        for (int i = 0; i < active.Count; i++)
        {
            TrailRenderer tr = active[i];
            if (tr == null) continue;
            tr.emitting = false;
            // 让拖尾自然淡出再销毁，避免松手瞬间整条消失
            if (tr.gameObject != null && tr.gameObject.name == TrailChildName)
            {
                tr.transform.SetParent(null, true);
                Object.Destroy(tr.gameObject, Time + 0.05f);
            }
            else
                Object.Destroy(tr, Time + 0.05f);
        }
        active.Clear();
    }

    static TrailRenderer EnsureTrail(GameObject clone)
    {
        Transform existing = clone.transform.Find(TrailChildName);
        GameObject go;
        if (existing != null)
            go = existing.gameObject;
        else
        {
            go = new GameObject(TrailChildName);
            go.transform.SetParent(clone.transform, false);
        }

        go.transform.localPosition = GetVisualCenterLocal(clone.transform);
        go.transform.localRotation = Quaternion.identity;
        go.transform.localScale = Vector3.one;

        TrailRenderer tr = go.GetComponent<TrailRenderer>();
        if (tr == null)
            tr = go.AddComponent<TrailRenderer>();

        tr.sharedMaterial = sharedMat;
        tr.time = Time;
        tr.startWidth = StartWidth;
        tr.endWidth = EndWidth;
        tr.minVertexDistance = MinVertexDistance;
        tr.numCornerVertices = 2;
        tr.numCapVertices = 2;
        tr.alignment = LineAlignment.View;
        tr.textureMode = LineTextureMode.Stretch;
        tr.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
        tr.receiveShadows = false;
        tr.motionVectorGenerationMode = MotionVectorGenerationMode.Camera;
        return tr;
    }

    /// <summary>方块可视网格的包围盒中心 → 根节点本地坐标。</summary>
    static Vector3 GetVisualCenterLocal(Transform blockRoot)
    {
        if (blockRoot == null)
            return Vector3.zero;

        Transform visual = GameUtils.GetBlockVisualRoot(blockRoot);
        Renderer rend = null;
        if (visual != null)
            rend = visual.GetComponentInChildren<Renderer>(true);
        if (rend == null)
            rend = blockRoot.GetComponentInChildren<Renderer>(true);

        if (rend != null)
            return blockRoot.InverseTransformPoint(rend.bounds.center);

        if (visual != null)
            return blockRoot.InverseTransformPoint(visual.position);

        return Vector3.zero;
    }

    static void EnsureMaterial()
    {
        if (sharedMat != null) return;

        Shader sh = Shader.Find("Universal Render Pipeline/Particles/Unlit");
        if (sh == null) sh = Shader.Find("Particles/Standard Unlit");
        if (sh == null) sh = Shader.Find("Sprites/Default");
        if (sh == null) sh = Shader.Find("Unlit/Color");

        sharedMat = new Material(sh != null ? sh : Shader.Find("Hidden/Internal-Colored"));
        sharedMat.name = "FallingBlockAccelTrailMat";
        if (sharedMat.HasProperty("_BaseColor"))
            sharedMat.SetColor("_BaseColor", Color.white);
        if (sharedMat.HasProperty("_Color"))
            sharedMat.SetColor("_Color", Color.white);
        if (sharedMat.HasProperty("_Surface"))
            sharedMat.SetFloat("_Surface", 1f); // Transparent
        sharedMat.renderQueue = 3000;
    }
}
