using System.Collections.Generic;
using DG.Tweening;
using UnityEngine;

/// <summary>
/// 全局崩塌：下落件贴砝码图；落地后整场震 hop，再按三排崩塌一样把悬空块塌实。
/// </summary>
public static class GlobalCollapseFace
{
    public const string RootName = "GlobalCollapseFace";
    const string TexResource = "UI/skill_global_collapse";
    const string PulseTweenId = "GlobalCollapsePulse";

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
        Texture2D tex = GameUtils.LoadSkillFaceTexture(TexResource);
        if (tex == null)
        {
            Debug.LogWarning("[GlobalCollapseFace] 找不到贴图 Resources/" + TexResource);
            return;
        }
        for (int i = 0; i < blocks.Count; i++)
        {
            if (blocks[i] == null) continue;
            GameUtils.ApplyBlockFaceDecals(blocks[i].transform, RootName, tex, 0.96f, 0.016f);
            Cube cube = blocks[i].GetComponent<Cube>();
            if (cube != null)
                cube.globalCollapseStamped = true;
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
            cube.globalCollapseStamped = false;
        DOTween.Kill(block.transform);
        block.transform.localScale = Vector3.one;
        Transform root = GameUtils.FindDirectChild(block.transform, RootName);
        if (root != null)
            root.gameObject.SetActive(false);
    }
}
