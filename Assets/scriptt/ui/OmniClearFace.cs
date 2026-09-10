using System.Collections.Generic;
using DG.Tweening;
using UnityEngine;

/// <summary>
/// 多方位消除：下落件贴六向箭头；落地后消除同排、同列、同纵（去重）。
/// </summary>
public static class OmniClearFace
{
    public const string RootName = "OmniClearFace";
    const string TexResource = "UI/skill_omni_clear";
    const string PulseTweenId = "OmniClearPulse";

    /// <summary>本件已发动多方位消除，落地后清同排同列同纵。</summary>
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
            Debug.LogWarning("[OmniClearFace] 找不到贴图 Resources/" + TexResource);
            return;
        }
        for (int i = 0; i < blocks.Count; i++)
        {
            if (blocks[i] == null) continue;
            GameUtils.ApplyBlockFaceDecals(blocks[i].transform, RootName, tex);
            Cube cube = blocks[i].GetComponent<Cube>();
            if (cube != null)
                cube.omniClearStamped = true;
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
            cube.omniClearStamped = false;
        DOTween.Kill(block.transform);
        block.transform.localScale = Vector3.one;
        Transform root = GameUtils.FindDirectChild(block.transform, RootName);
        if (root != null)
            root.gameObject.SetActive(false);
    }
}
