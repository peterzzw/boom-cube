using System.Collections.Generic;
using DG.Tweening;
using UnityEngine;

/// <summary>
/// 范围合并：下落件贴范围磁铁图；落地后把 3 格范围内的方块吸过来重合。
/// </summary>
public static class RangeMergeFace
{
    public const string RootName = "RangeMergeFace";
    public const int Radius = 3;
    const string TexResource = "UI/skill_range_merge";
    const string PulseTweenId = "RangeMergePulse";

    /// <summary>本件已发动范围合并，落地后吸合 3 格内方块。</summary>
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
        BlockMergeMagnetSfx.Stop();
    }

    public static void StopPulseAndReset(IList<GameObject> blocks)
    {
        BlockMergeMagnetSfx.Stop();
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
            Debug.LogWarning("[RangeMergeFace] 找不到贴图 Resources/" + TexResource);
            return;
        }
        for (int i = 0; i < blocks.Count; i++)
        {
            if (blocks[i] == null) continue;
            GameUtils.ApplyBlockFaceDecals(blocks[i].transform, RootName, tex);
            Cube cube = blocks[i].GetComponent<Cube>();
            if (cube != null)
                cube.rangeMergeStamped = true;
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
            cube.rangeMergeStamped = false;
        DOTween.Kill(block.transform);
        block.transform.localScale = Vector3.one;
        Transform root = GameUtils.FindDirectChild(block.transform, RootName);
        if (root != null)
            root.gameObject.SetActive(false);
    }
}
