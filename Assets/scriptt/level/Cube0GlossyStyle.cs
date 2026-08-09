// SPDX-License-Identifier: MIT
// Copyright (c) 2026 boom-cube contributors
using UnityEngine;
using UnityEngine.Rendering;

/// <summary>
/// 第一章第 3 关 / 第三章：只用 Cube0 网格，材质保持预制体默认（不再运行时覆写）。
/// </summary>
public static class Cube0GlossyStyle
{
    /// <summary>已停用：不再套 Lit/AO，避免改坏默认材质。</summary>
    public static bool ShouldApply => false;

    /// <summary>第 3 关与第三章：保留 Cube0 自身材质，不换「普通」。</summary>
    public static bool KeepPrefabMaterial =>
        StatusContant.levelIndex == 3 || ChapterUtil.IsChapter3;

    public static bool TryApplyToBlock(GameObject block, BlockColorType colorType, bool castShadows)
    {
        return false;
    }

    /// <summary>仅激活 Cube0 并设阴影，不改材质。</summary>
    public static void ApplyDefaultVisualOnly(GameObject block, BlockColorType colorType, bool castShadows)
    {
        if (block == null || !KeepPrefabMaterial)
            return;

        GameUtils.ShowBlockVisual(block.transform);

        Renderer[] renderers = GameUtils.GetBlockVisualRenderers(block.transform);
        if (renderers == null || renderers.Length == 0)
            renderers = block.GetComponentsInChildren<Renderer>(true);

        Color keep = Color.white;
        if (renderers != null && renderers.Length > 0 && renderers[0] != null && renderers[0].sharedMaterial != null)
            keep = renderers[0].sharedMaterial.HasProperty("_BaseColor")
                ? renderers[0].sharedMaterial.GetColor("_BaseColor")
                : renderers[0].sharedMaterial.color;

        foreach (Renderer renderer in renderers)
        {
            if (renderer == null) continue;
            renderer.enabled = true;
            renderer.shadowCastingMode = castShadows ? ShadowCastingMode.On : ShadowCastingMode.Off;
            renderer.receiveShadows = true;
            renderer.sortingOrder = 5;
        }

        Cube cube = block.GetComponent<Cube>();
        if (cube == null)
            cube = block.AddComponent<Cube>();
        cube.ColorType = colorType;
        cube.setBlockColorType(keep);
        cube.prefabRestColor = keep;
        cube.hasPrefabRestColor = true;
    }
}
