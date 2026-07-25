// SPDX-License-Identifier: MIT
// Copyright (c) 2026 boom-cube contributors
using UnityEngine;
using UnityEngine.Rendering;

/// <summary>
/// 仅第 2 章：灰白像素噪点方块（参考 voxel / 像素迷彩）。第 1 章不走这里。
/// 使用 URP Lit + 运行时 Point 过滤贴图，避免自定义 Shader 不可见。
/// </summary>
public static class Chapter2PixelBlockStyle
{
    const int TexSize = 32;
    const float Tiling = 1f;

    static readonly Color32[] Palette =
    {
        new Color32(18, 18, 20, 255),
        new Color32(48, 48, 52, 255),
        new Color32(90, 90, 96, 255),
        new Color32(150, 150, 156, 255),
        new Color32(210, 210, 214, 255),
        new Color32(245, 245, 248, 255),
    };

    static Shader cachedShader;
    static Material sharedTemplate;
    static Texture2D pixelNoiseTex;

    public static bool ShouldApply => false;

    public static void ApplyToBlock(GameObject block, BlockColorType colorType, bool castShadows)
    {
        if (block == null || !ShouldApply)
            return;

        // 参考图为灰白像素块；颜色类型暂不影响贴图，保证可见且统一风格
        ApplyColor(block.transform, Color.white, castShadows);

        Cube cube = block.GetComponent<Cube>();
        if (cube != null)
        {
            cube.ColorType = colorType;
            cube.setBlockColorType(Color.white);
        }
    }

    public static void ApplyColor(Transform blockRoot, Color tint, bool castShadows)
    {
        if (blockRoot == null || !ShouldApply)
            return;

        EnsureTemplate();
        if (sharedTemplate == null)
        {
            Debug.LogError("[Chapter2PixelBlockStyle] 无法创建像素材质，回退跳过");
            return;
        }

        foreach (Renderer renderer in GameUtils.GetBlockVisualRenderers(blockRoot))
        {
            if (renderer == null)
                continue;

            Material mat = new Material(sharedTemplate);
            ApplyTexture(mat);
            if (mat.HasProperty("_BaseColor"))
                mat.SetColor("_BaseColor", Color.white);
            if (mat.HasProperty("_Color"))
                mat.SetColor("_Color", Color.white);
            mat.color = Color.white;

            renderer.material = mat;
            renderer.shadowCastingMode = castShadows ? ShadowCastingMode.On : ShadowCastingMode.Off;
            renderer.receiveShadows = true;
            renderer.sortingOrder = 5;
        }

        Cube cube = blockRoot.GetComponent<Cube>();
        if (cube != null)
            cube.setBlockColorType(Color.white);
    }

    static void ApplyTexture(Material mat)
    {
        if (pixelNoiseTex == null)
            return;

        if (mat.HasProperty("_BaseMap"))
        {
            mat.SetTexture("_BaseMap", pixelNoiseTex);
            mat.SetTextureScale("_BaseMap", new Vector2(Tiling, Tiling));
        }
        if (mat.HasProperty("_MainTex"))
        {
            mat.SetTexture("_MainTex", pixelNoiseTex);
            mat.SetTextureScale("_MainTex", new Vector2(Tiling, Tiling));
        }
    }

    static void EnsureTemplate()
    {
        if (sharedTemplate != null && pixelNoiseTex != null)
            return;

        EnsureNoiseTexture();

        if (cachedShader == null)
            cachedShader = Shader.Find("Universal Render Pipeline/Lit");
        if (cachedShader == null)
            cachedShader = Shader.Find("Universal Render Pipeline/Simple Lit");
        if (cachedShader == null)
            cachedShader = Shader.Find("Sprites/Default");
        if (cachedShader == null)
        {
            Debug.LogError("[Chapter2PixelBlockStyle] 找不到可用 Shader");
            return;
        }

        sharedTemplate = new Material(cachedShader);
        sharedTemplate.name = "Chapter2_PixelBlock_Lit";
        ApplyTexture(sharedTemplate);

        if (sharedTemplate.HasProperty("_BaseColor"))
            sharedTemplate.SetColor("_BaseColor", Color.white);
        if (sharedTemplate.HasProperty("_Metallic"))
            sharedTemplate.SetFloat("_Metallic", 0f);
        if (sharedTemplate.HasProperty("_Smoothness"))
            sharedTemplate.SetFloat("_Smoothness", 0.05f);
        if (sharedTemplate.HasProperty("_Glossiness"))
            sharedTemplate.SetFloat("_Glossiness", 0.05f);
        if (sharedTemplate.HasProperty("_EmissionColor"))
        {
            sharedTemplate.SetColor("_EmissionColor", Color.black);
            sharedTemplate.DisableKeyword("_EMISSION");
        }
    }

    /// <summary>生成参考图风格的灰白像素迷彩贴图（Point 过滤，无模糊）。</summary>
    static void EnsureNoiseTexture()
    {
        if (pixelNoiseTex != null)
            return;

        // 优先用 Resources 参考图
        Texture2D loaded = Resources.Load<Texture2D>("Chapter2/pixel_cube_ref");
        if (loaded != null)
        {
            pixelNoiseTex = MakePointFilteredCopy(loaded, 64);
            return;
        }

        pixelNoiseTex = new Texture2D(TexSize, TexSize, TextureFormat.RGBA32, false);
        pixelNoiseTex.name = "Chapter2_PixelNoise";
        pixelNoiseTex.filterMode = FilterMode.Point;
        pixelNoiseTex.wrapMode = TextureWrapMode.Repeat;
        pixelNoiseTex.anisoLevel = 1;

        // 固定种子，每局一致
        var rng = new System.Random(20260726);
        var pixels = new Color32[TexSize * TexSize];
        for (int y = 0; y < TexSize; y++)
        {
            for (int x = 0; x < TexSize; x++)
            {
                // 2x2 像素簇，更像体素块
                int cx = x / 2;
                int cy = y / 2;
                int idx = (cx * 17 + cy * 31 + rng.Next(0, 3)) % Palette.Length;
                // 少量额外噪声
                if (rng.NextDouble() < 0.12)
                    idx = rng.Next(0, Palette.Length);
                pixels[y * TexSize + x] = Palette[idx];
            }
        }

        pixelNoiseTex.SetPixels32(pixels);
        pixelNoiseTex.Apply(false, true);
    }

    static Texture2D MakePointFilteredCopy(Texture2D src, int size)
    {
        // 读不到可读贴图时，用 RenderTexture 缩放到方块贴图
        var rt = RenderTexture.GetTemporary(size, size, 0, RenderTextureFormat.ARGB32);
        rt.filterMode = FilterMode.Point;
        Graphics.Blit(src, rt);

        var prev = RenderTexture.active;
        RenderTexture.active = rt;
        var tex = new Texture2D(size, size, TextureFormat.RGBA32, false);
        tex.name = "Chapter2_PixelRef";
        tex.filterMode = FilterMode.Point;
        tex.wrapMode = TextureWrapMode.Repeat;
        tex.anisoLevel = 1;
        tex.ReadPixels(new Rect(0, 0, size, size), 0, 0);
        tex.Apply(false, true);
        RenderTexture.active = prev;
        RenderTexture.ReleaseTemporary(rt);
        return tex;
    }
}
