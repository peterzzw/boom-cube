// SPDX-License-Identifier: MIT
// Copyright (c) 2026 boom-cube contributors
using System;
using UnityEngine;
using UnityEngine.Rendering;

/// <summary>
/// 第二章方块：只用 URP Lit（自定义 SoftCube 多次导致方块消失，禁止再用）。
/// 参数对齐 glossy-shapes 的金属度/光滑度/主色。
/// </summary>
[Serializable]
public class Chapter2BlockStyleData
{
    public int version = 1;
    public string baseColor = "#EBEBF0";
    public float metallic = 0.12f;
    public float smoothness = 0.48f;
    public float depth = 1.25f;
    public float ao = 0.85f;
    public float edge = 0.72f;
    public float grad = 0.7f;
    public float centerBoost = 0.55f;
    public bool rounded = false;
    public float round = 0.12f;
    public string savedAt;
}

public static class Chapter2BlockStyle
{
    const string StyleResourcePath = "Chapter2/block_style";

    static Chapter2BlockStyleData style;
    static Material sharedTemplate;
    static Texture2D faceAoTex;
    static bool loadAttempted;

    public static bool ShouldApply => ChapterUtil.IsChapter2;

    public static Color GetActiveBaseColor()
    {
        EnsureLoaded();
        return ParseColor(style != null ? style.baseColor : "#EBEBF0");
    }

    public static void Reload()
    {
        loadAttempted = false;
        style = null;
        if (sharedTemplate != null)
        {
            if (Application.isPlaying)
                UnityEngine.Object.Destroy(sharedTemplate);
            else
                UnityEngine.Object.DestroyImmediate(sharedTemplate);
            sharedTemplate = null;
        }
        if (faceAoTex != null)
        {
            if (Application.isPlaying)
                UnityEngine.Object.Destroy(faceAoTex);
            else
                UnityEngine.Object.DestroyImmediate(faceAoTex);
            faceAoTex = null;
        }
        EnsureLoaded();
    }

    public static bool TryApplyToBlock(GameObject block, BlockColorType colorType, bool castShadows)
    {
        if (!ShouldApply || block == null)
            return false;
        EnsureLoaded();
        if (sharedTemplate == null || sharedTemplate.shader == null)
            return false;
        ApplyToBlock(block, colorType, castShadows);
        return true;
    }

    public static void ApplyToBlock(GameObject block, BlockColorType colorType, bool castShadows)
    {
        if (block == null || !ShouldApply)
            return;

        EnsureLoaded();
        if (sharedTemplate == null)
            return;

        GameUtils.ShowBlockVisual(block.transform);

        Color tint = GameUtils.GetActivePlayColor();
        tint.a = 1f;

        Renderer[] renderers = GameUtils.GetBlockVisualRenderers(block.transform);
        if (renderers == null || renderers.Length == 0)
            renderers = block.GetComponentsInChildren<Renderer>(true);
        if (renderers == null || renderers.Length == 0)
        {
            Debug.LogWarning("[Chapter2BlockStyle] 无 Renderer，无法上材质");
            return;
        }

        foreach (Renderer renderer in renderers)
        {
            if (renderer == null) continue;
            if (renderer is ParticleSystemRenderer) continue;
            // 清掉对象池 / 第一章残留 MPB，否则下落块偶发显示旧色
            renderer.SetPropertyBlock(null);
            Material mat = new Material(sharedTemplate);
            ApplyLitLook(mat, tint);
            renderer.sharedMaterial = mat;
            renderer.enabled = true;
            renderer.shadowCastingMode = castShadows ? ShadowCastingMode.On : ShadowCastingMode.Off;
            renderer.receiveShadows = true;
            renderer.sortingOrder = 5;
        }

        Cube cube = block.GetComponent<Cube>();
        if (cube == null)
            cube = block.AddComponent<Cube>();
        cube.ColorType = colorType;
        cube.setBlockColorType(tint);
        cube.prefabRestColor = tint;
        cube.prefabRestEmission = tint * 0.25f;
        cube.hasPrefabRestColor = true;
    }

    public static void ApplyColor(Transform blockRoot, Color tint)
    {
        ApplyForcedColor(blockRoot, GameUtils.ForceGrayBlocks ? GameUtils.ForcedPlayColor : tint);
    }

    /// <summary>强制刷第二章 Lit 主色+自发光（多排主题色用）。</summary>
    public static void ApplyForcedColor(Transform blockRoot, Color tint)
    {
        if (blockRoot == null || !ShouldApply) return;
        EnsureLoaded();
        Color use = tint;
        use.a = 1f;
        Renderer[] renderers = GameUtils.GetBlockVisualRenderers(blockRoot);
        if (renderers == null || renderers.Length == 0)
            renderers = blockRoot.GetComponentsInChildren<Renderer>(true);
        if (renderers == null) return;

        foreach (Renderer renderer in renderers)
        {
            if (renderer == null) continue;
            if (renderer is ParticleSystemRenderer) continue;
            renderer.SetPropertyBlock(null);
            ApplyLitLook(renderer.material, use);
        }

        Cube cube = blockRoot.GetComponent<Cube>();
        if (cube != null)
            cube.setBlockColorType(use);
    }

    public static void RefreshStackDepth(Transform blockRoot) { }

    static void ApplyLitLook(Material mat, Color baseColor)
    {
        if (mat == null || style == null) return;
        baseColor.a = 1f;

        Texture2D ao = GetFaceAoTexture();
        if (mat.HasProperty("_BaseMap") && ao != null)
            mat.SetTexture("_BaseMap", ao);
        if (mat.HasProperty("_MainTex") && ao != null)
            mat.SetTexture("_MainTex", ao);

        if (mat.HasProperty("_BaseColor"))
            mat.SetColor("_BaseColor", baseColor);
        if (mat.HasProperty("_Color"))
            mat.SetColor("_Color", baseColor);
        mat.color = baseColor;

        float metallic = Mathf.Clamp01(style.metallic);
        float smooth = Mathf.Clamp01(Mathf.Max(style.smoothness, 0.4f));
        if (mat.HasProperty("_Metallic"))
            mat.SetFloat("_Metallic", metallic);
        if (mat.HasProperty("_Smoothness"))
            mat.SetFloat("_Smoothness", smooth);

        // 黑底可见：自发光
        if (mat.HasProperty("_EmissionColor"))
        {
            mat.EnableKeyword("_EMISSION");
            float emis = GameUtils.ForceGrayBlocks
                ? GameUtils.ThemeEmissionScale
                : 0.28f;
            mat.SetColor("_EmissionColor", baseColor * emis);
            mat.globalIlluminationFlags = MaterialGlobalIlluminationFlags.RealtimeEmissive;
        }

        if (mat.HasProperty("_Surface"))
            mat.SetFloat("_Surface", 0f);
        if (mat.HasProperty("_ZWrite"))
            mat.SetFloat("_ZWrite", 1f);

        mat.SetOverrideTag("RenderType", "Opaque");
        mat.renderQueue = (int)RenderQueue.Geometry;
        mat.DisableKeyword("_SURFACE_TYPE_TRANSPARENT");
        mat.DisableKeyword("_ALPHATEST_ON");
        mat.DisableKeyword("_ALPHABLEND_ON");
    }

    /// <summary>面内：中间白、四周暗（给 Lit 当 BaseMap；UV 正常时可见层次）。</summary>
    static Texture2D GetFaceAoTexture()
    {
        if (faceAoTex != null)
            return faceAoTex;

        const int s = 64;
        faceAoTex = new Texture2D(s, s, TextureFormat.RGBA32, false, true)
        {
            name = "Chapter2_FaceAO",
            wrapMode = TextureWrapMode.Clamp,
            filterMode = FilterMode.Bilinear
        };

        float ao = style != null ? Mathf.Clamp01(style.ao) : 0.85f;
        float boost = style != null ? Mathf.Clamp01(style.centerBoost) : 0.55f;

        for (int y = 0; y < s; y++)
        {
            for (int x = 0; x < s; x++)
            {
                float u = (x + 0.5f) / s * 2f - 1f;
                float v = (y + 0.5f) / s * 2f - 1f;
                float toEdge = Mathf.Max(Mathf.Abs(u), Mathf.Abs(v));
                float center = 1f - Mathf.SmoothStep(0f, 0.78f, toEdge);
                float edgeDark = Mathf.SmoothStep(0.4f, 1f, toEdge) * ao;
                float c = Mathf.Lerp(0.42f, 1f, center * (0.45f + boost));
                c *= 1f - edgeDark * 0.55f;
                c = Mathf.Clamp01(c);
                faceAoTex.SetPixel(x, y, new Color(c, c, c, 1f));
            }
        }
        faceAoTex.Apply(false, true);
        return faceAoTex;
    }

    static void EnsureLoaded()
    {
        if (loadAttempted && style != null && sharedTemplate != null && sharedTemplate.shader != null)
            return;
        loadAttempted = true;

        style = new Chapter2BlockStyleData();
        TextAsset ta = Resources.Load<TextAsset>(StyleResourcePath);
        if (ta != null && !string.IsNullOrWhiteSpace(ta.text))
        {
            try
            {
                var parsed = JsonUtility.FromJson<Chapter2BlockStyleData>(ta.text);
                if (parsed != null)
                    style = parsed;
            }
            catch (Exception e)
            {
                Debug.LogWarning("[Chapter2BlockStyle] JSON: " + e.Message);
            }
        }

        if (style.metallic <= 0.001f) style.metallic = 0.12f;
        if (style.smoothness <= 0.001f) style.smoothness = 0.48f;
        if (style.ao <= 0.001f) style.ao = 0.85f;
        if (style.centerBoost <= 0.001f) style.centerBoost = 0.55f;

        Shader lit = Shader.Find("Universal Render Pipeline/Lit");
        if (lit == null)
            lit = Shader.Find("Universal Render Pipeline/Simple Lit");
        if (lit == null)
            lit = Shader.Find("Sprites/Default");
        if (lit == null)
        {
            Debug.LogError("[Chapter2BlockStyle] 找不到 Lit");
            return;
        }

        sharedTemplate = new Material(lit);
        sharedTemplate.name = "Chapter2_Lit_Visible";
        ApplyLitLook(sharedTemplate, ParseColor(style.baseColor));
        Debug.Log("[Chapter2BlockStyle] URP Lit only (SoftCube disabled) color=" + style.baseColor);
    }

    static Color ParseColor(string hex)
    {
        if (string.IsNullOrEmpty(hex))
            return new Color(0.92f, 0.92f, 0.94f, 1f);
        if (!hex.StartsWith("#"))
            hex = "#" + hex;
        if (ColorUtility.TryParseHtmlString(hex, out Color c))
        {
            c.a = 1f;
            return c;
        }
        return new Color(0.92f, 0.92f, 0.94f, 1f);
    }
}
