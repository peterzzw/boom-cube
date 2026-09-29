using System.Collections.Generic;
using DG.Tweening;
using UnityEngine;

/// <summary>
/// 被动范围消除：下落件贴炸弹图；落地不炸，被消掉后整组一起由内向外炸三圈。
/// </summary>
public static class PassiveRangeBlastFace
{
    public const int SkillIndex = 7;
    public const string RootName = "PassiveRangeBlastFace";
    const string TexResource = "UI/skill_range_blast";

    /// <summary>本件已贴被动炸弹，落地后当普通块留下。</summary>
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
            Debug.LogWarning("[PassiveRangeBlastFace] 找不到贴图 Resources/" + TexResource);
            return;
        }
        for (int i = 0; i < blocks.Count; i++)
        {
            GameObject b = blocks[i];
            if (b == null) continue;
            GameUtils.ApplyBlockFaceDecals(b.transform, RootName, tex, SkillMarkArt.CubeIconSize, 0.018f);
            Cube cube = b.GetComponent<Cube>();
            if (cube != null)
                cube.passiveRangeBlastStamped = true;
            SkillMarkArt.ApplyCubeKindFrame(b.transform, true);
        }
    }

    public static bool IsStamped(GameObject block)
    {
        if (block == null) return false;
        Cube cube = block.GetComponent<Cube>();
        return cube != null && cube.passiveRangeBlastStamped;
    }

    public static void ConsumeStamp(GameObject block)
    {
        if (block == null) return;
        Cube cube = block.GetComponent<Cube>();
        if (cube != null)
            cube.passiveRangeBlastStamped = false;
        SkillMarkArt.ClearFromBlock(block);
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
        ConsumeStamp(block);
        Transform root = GameUtils.FindDirectChild(block.transform, RootName);
        if (root != null)
            root.gameObject.SetActive(false);
    }
}
