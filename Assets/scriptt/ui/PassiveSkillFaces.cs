using System.Collections.Generic;
using DG.Tweening;
using UnityEngine;

static class PassiveSkillStampUtil
{
    public static void Apply(
        IList<GameObject> blocks,
        string rootName,
        string texResource,
        System.Action<Cube> stamp,
        int badgeIndex = -1)
    {
        if (blocks == null) return;
        Texture2D tex = GameUtils.LoadSkillFaceTexture(texResource);
        if (tex == null && badgeIndex >= 0)
        {
            Sprite sp = SkillMarkArt.GetBadgeSprite(badgeIndex);
            tex = sp != null ? sp.texture : null;
        }
        if (tex == null)
        {
            Debug.LogWarning("[PassiveSkill] 找不到贴图 Resources/" + texResource);
            return;
        }
        for (int i = 0; i < blocks.Count; i++)
        {
            GameObject b = blocks[i];
            if (b == null) continue;
            GameUtils.ApplyBlockFaceDecals(b.transform, rootName, tex, SkillMarkArt.CubeIconSize, 0.018f);
            Cube cube = b.GetComponent<Cube>();
            if (cube != null)
                stamp(cube);
            SkillMarkArt.ApplyCubeKindFrame(b.transform, true);
        }
    }

    public static void HideRoot(GameObject block, string rootName)
    {
        if (block == null) return;
        Transform root = GameUtils.FindDirectChild(block.transform, rootName);
        if (root != null)
            root.gameObject.SetActive(false);
    }

    public static void ResetScale(IList<GameObject> blocks)
    {
        if (blocks == null) return;
        for (int i = 0; i < blocks.Count; i++)
        {
            if (blocks[i] != null)
                blocks[i].transform.localScale = Vector3.one;
        }
    }
}

/// <summary>被动方位消除：落地不消，被消除后整组一起清同排同列同纵。</summary>
public static class PassiveOmniClearFace
{
    public const int SkillIndex = 8;
    public const string RootName = "PassiveOmniClearFace";
    const string TexResource = "UI/skill_omni_clear";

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
        PassiveSkillStampUtil.ResetScale(blocks);
    }

    public static void ApplyToBlocks(IList<GameObject> blocks)
    {
        PassiveSkillStampUtil.Apply(blocks, RootName, TexResource, c => c.passiveOmniClearStamped = true);
    }

    public static bool IsStamped(GameObject block)
    {
        if (block == null) return false;
        Cube cube = block.GetComponent<Cube>();
        return cube != null && cube.passiveOmniClearStamped;
    }

    public static void ConsumeStamp(GameObject block)
    {
        if (block == null) return;
        Cube cube = block.GetComponent<Cube>();
        if (cube != null)
            cube.passiveOmniClearStamped = false;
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
        ConsumeStamp(block);
        PassiveSkillStampUtil.HideRoot(block, RootName);
    }
}

/// <summary>被动方位合并：落地不合，被消除后整组一起同排同列同纵吸过来。</summary>
public static class PassiveBlockMergeFace
{
    public const int SkillIndex = 9;
    public const string RootName = "PassiveBlockMergeFace";
    const string TexResource = "UI/skill_block_merge";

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
        PassiveSkillStampUtil.ResetScale(blocks);
    }

    public static void ApplyToBlocks(IList<GameObject> blocks)
    {
        PassiveSkillStampUtil.Apply(blocks, RootName, TexResource, c => c.passiveBlockMergeStamped = true);
    }

    public static bool IsStamped(GameObject block)
    {
        if (block == null) return false;
        Cube cube = block.GetComponent<Cube>();
        return cube != null && cube.passiveBlockMergeStamped;
    }

    public static void ConsumeStamp(GameObject block)
    {
        if (block == null) return;
        Cube cube = block.GetComponent<Cube>();
        if (cube != null)
            cube.passiveBlockMergeStamped = false;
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
        ConsumeStamp(block);
        PassiveSkillStampUtil.HideRoot(block, RootName);
    }
}

/// <summary>被动范围合并：落地不合，被消除后整组一起将 3 格内吸过来。</summary>
public static class PassiveRangeMergeFace
{
    public const int SkillIndex = 10;
    public const string RootName = "PassiveRangeMergeFace";
    const string TexResource = "UI/skill_block_merge";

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
        PassiveSkillStampUtil.ResetScale(blocks);
    }

    public static void ApplyToBlocks(IList<GameObject> blocks)
    {
        PassiveSkillStampUtil.Apply(blocks, RootName, TexResource, c => c.passiveRangeMergeStamped = true);
    }

    public static bool IsStamped(GameObject block)
    {
        if (block == null) return false;
        Cube cube = block.GetComponent<Cube>();
        return cube != null && cube.passiveRangeMergeStamped;
    }

    public static void ConsumeStamp(GameObject block)
    {
        if (block == null) return;
        Cube cube = block.GetComponent<Cube>();
        if (cube != null)
            cube.passiveRangeMergeStamped = false;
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
        ConsumeStamp(block);
        PassiveSkillStampUtil.HideRoot(block, RootName);
    }
}

/// <summary>被动智能填充：落地不飞，被消除后整组一起飞向能凑满整行整列的空位。</summary>
public static class PassiveSmartFillFace
{
    public const int SkillIndex = 11;
    public const string RootName = "PassiveSmartFillFace";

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
        PassiveSkillStampUtil.ResetScale(blocks);
    }

    public static void ApplyToBlocks(IList<GameObject> blocks)
    {
        PassiveSkillStampUtil.Apply(blocks, RootName, "", c => c.passiveSmartFillStamped = true, SkillIndex);
    }

    public static bool IsStamped(GameObject block)
    {
        if (block == null) return false;
        Cube cube = block.GetComponent<Cube>();
        return cube != null && cube.passiveSmartFillStamped;
    }

    public static void ConsumeStamp(GameObject block)
    {
        if (block == null) return;
        Cube cube = block.GetComponent<Cube>();
        if (cube != null)
            cube.passiveSmartFillStamped = false;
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
        ConsumeStamp(block);
        PassiveSkillStampUtil.HideRoot(block, RootName);
    }
}

public static class PassiveSkillUtil
{
    public static bool AnyArmed =>
        PassiveRangeBlastFace.Armed
        || PassiveOmniClearFace.Armed
        || PassiveBlockMergeFace.Armed
        || PassiveRangeMergeFace.Armed
        || PassiveSmartFillFace.Armed;

    public static void DisarmAll()
    {
        PassiveRangeBlastFace.Disarm();
        PassiveOmniClearFace.Disarm();
        PassiveBlockMergeFace.Disarm();
        PassiveRangeMergeFace.Disarm();
        PassiveSmartFillFace.Disarm();
    }

    public static void ClearFromBlocks(IList<GameObject> blocks)
    {
        PassiveRangeBlastFace.ClearFromBlocks(blocks);
        PassiveOmniClearFace.ClearFromBlocks(blocks);
        PassiveBlockMergeFace.ClearFromBlocks(blocks);
        PassiveRangeMergeFace.ClearFromBlocks(blocks);
        PassiveSmartFillFace.ClearFromBlocks(blocks);
    }

    public static void ClearFromBlock(GameObject block)
    {
        PassiveRangeBlastFace.ClearFromBlock(block);
        PassiveOmniClearFace.ClearFromBlock(block);
        PassiveBlockMergeFace.ClearFromBlock(block);
        PassiveRangeMergeFace.ClearFromBlock(block);
        PassiveSmartFillFace.ClearFromBlock(block);
    }

    public static void StopPulseAndReset(IList<GameObject> blocks)
    {
        PassiveRangeBlastFace.StopPulseAndReset(blocks);
        PassiveOmniClearFace.StopPulseAndReset(blocks);
        PassiveBlockMergeFace.StopPulseAndReset(blocks);
        PassiveRangeMergeFace.StopPulseAndReset(blocks);
        PassiveSmartFillFace.StopPulseAndReset(blocks);
    }
}
