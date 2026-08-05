// SPDX-License-Identifier: MIT
using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// 长按加速下落时，给当前下落件挂 TrailRenderer 拖尾；松手/落地清除。
/// 拖尾颜色跟方块一致、不透明并略提亮；挂在方块视觉中心。
/// </summary>
public static class FallingBlockAccelTrail
{
    const string TrailChildName = "AccelTrail";
    const float Time = 0.28f;
    const float StartWidth = 0.55f;
    const float EndWidth = 0.05f;
    const float MinVertexDistance = 0.08f;
    /// <summary>相对方块色的亮度倍率。</summary>
    const float BrightnessBoost = 1.45f;
    /// <summary>略混白，让拖尾更亮。</summary>
    const float WhiteMix = 0.18f;

    static Material sharedMat;
    static readonly List<TrailRenderer> active = new List<TrailRenderer>(8);

    public static void Attach(IList<GameObject> clones)
    {
        Clear();
        if (clones == null || clones.Count == 0)
            return;

        EnsureMaterial();
        for (int i = 0; i < clones.Count; i++)
        {
            GameObject clone = clones[i];
            if (clone == null) continue;

            TrailRenderer tr = EnsureTrail(clone);
            Color c = GameUtils.GetBlockVisualColor(clone.transform);
            float maxRgb = Mathf.Max(c.r, Mathf.Max(c.g, c.b));
            if (maxRgb < 0.08f)
                c = GameUtils.GetActivePlayColor();

            c = Color.Lerp(c, Color.white, WhiteMix);
            c.r = Mathf.Min(c.r * BrightnessBoost, 2.5f);
            c.g = Mathf.Min(c.g * BrightnessBoost, 2.5f);
            c.b = Mathf.Min(c.b * BrightnessBoost, 2.5f);
            c.a = 1f;

            tr.startColor = c;
            // 尾端只收窄/收短，颜色保持不透明亮色再自然消掉
            tr.endColor = new Color(c.r, c.g, c.b, 1f);
            tr.Clear();
            tr.emitting = true;
            active.Add(tr);
        }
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
        // Additive：拖尾更亮、更有发光感
        if (sharedMat.HasProperty("_Blend"))
            sharedMat.SetFloat("_Blend", 1f);
        if (sharedMat.HasProperty("_SrcBlend"))
            sharedMat.SetFloat("_SrcBlend", (float)UnityEngine.Rendering.BlendMode.SrcAlpha);
        if (sharedMat.HasProperty("_DstBlend"))
            sharedMat.SetFloat("_DstBlend", (float)UnityEngine.Rendering.BlendMode.One);
        if (sharedMat.HasProperty("_ZWrite"))
            sharedMat.SetFloat("_ZWrite", 0f);
        sharedMat.renderQueue = 3000;
    }
}
