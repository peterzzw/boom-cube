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

    /// <summary>第 7 / 8 关开局：给散点贴地块盖被动方位消除。</summary>
    public static void StampOpening(IList<GameObject> blocks)
    {
        if (blocks == null)
            return;
        if (StatusContant.levelIndex != 7)
            return;
        var hits = new List<GameObject>();
        for (int i = 0; i < blocks.Count; i++)
        {
            GameObject b = blocks[i];
            if (b == null) continue;
            Vector3 p = b.transform.position;
            if (Mathf.RoundToInt(p.y) != 0) continue;
            if (!GameUtils.IsOpeningOmniStampCell(Mathf.RoundToInt(p.x), Mathf.RoundToInt(p.z)))
                continue;
            hits.Add(b);
        }
        if (hits.Count == 0)
            return;
        ApplyToBlocks(hits);
    }

    public static void StampLevel7Opening(IList<GameObject> blocks)
    {
        StampOpening(blocks);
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

public static class PassiveSkillUtil
{
    public static bool AnyArmed =>
        PassiveRangeBlastFace.Armed
        || PassiveOmniClearFace.Armed;

    public static void DisarmAll()
    {
        PassiveRangeBlastFace.Disarm();
        PassiveOmniClearFace.Disarm();
    }

    public static void ClearFromBlocks(IList<GameObject> blocks)
    {
        PassiveRangeBlastFace.ClearFromBlocks(blocks);
        PassiveOmniClearFace.ClearFromBlocks(blocks);
    }

    public static void ClearFromBlock(GameObject block)
    {
        PassiveRangeBlastFace.ClearFromBlock(block);
        PassiveOmniClearFace.ClearFromBlock(block);
    }

    public static void StopPulseAndReset(IList<GameObject> blocks)
    {
        PassiveRangeBlastFace.StopPulseAndReset(blocks);
        PassiveOmniClearFace.StopPulseAndReset(blocks);
    }

    /// <summary>第六关：地面散开预设 5 个被动技能，范围消除和方位消除交替。</summary>
    public static void StampLevel6Opening(IList<GameObject> blocks)
    {
        if (EndlessMode.Active || StatusContant.levelIndex != ChapterUtil.OpenBoard7CopyLevelId)
            return;
        if (blocks == null)
            return;

        var stacked = new HashSet<(int x, int z)>();
        for (int i = 0; i < blocks.Count; i++)
        {
            GameObject b = blocks[i];
            if (b == null) continue;
            Vector3 p = b.transform.position;
            if (Mathf.RoundToInt(p.y) <= 0) continue;
            stacked.Add((Mathf.RoundToInt(p.x), Mathf.RoundToInt(p.z)));
        }

        var pool = new List<GameObject>();
        var seen = new HashSet<(int x, int z)>();
        for (int i = 0; i < blocks.Count; i++)
        {
            GameObject b = blocks[i];
            if (b == null) continue;
            Vector3 p = b.transform.position;
            if (Mathf.RoundToInt(p.y) != 0) continue;
            int x = Mathf.RoundToInt(p.x);
            int z = Mathf.RoundToInt(p.z);
            if (!seen.Add((x, z))) continue;
            if (stacked.Contains((x, z))) continue;
            Cube cube = b.GetComponent<Cube>();
            if (cube != null && (cube.HasPassiveSkillStamp || cube.goldCoinStamped || cube.houseStamped || cube.goldRecycleStamped))
                continue;
            pool.Add(b);
        }

        for (int i = pool.Count - 1; i > 0; i--)
        {
            int j = Random.Range(0, i + 1);
            GameObject t = pool[i];
            pool[i] = pool[j];
            pool[j] = t;
        }

        var picks = new List<GameObject>(5);
        for (int minDist = 4; minDist >= 2 && picks.Count < 5; minDist--)
        {
            for (int i = 0; i < pool.Count && picks.Count < 5; i++)
            {
                GameObject b = pool[i];
                if (b == null || picks.Contains(b)) continue;
                Vector3 p = b.transform.position;
                int x = Mathf.RoundToInt(p.x);
                int z = Mathf.RoundToInt(p.z);
                bool far = true;
                for (int k = 0; k < picks.Count; k++)
                {
                    Vector3 q = picks[k].transform.position;
                    int dx = Mathf.Abs(x - Mathf.RoundToInt(q.x));
                    int dz = Mathf.Abs(z - Mathf.RoundToInt(q.z));
                    if (Mathf.Max(dx, dz) < minDist)
                    {
                        far = false;
                        break;
                    }
                }
                if (far)
                    picks.Add(b);
            }
        }

        for (int i = 0; i < picks.Count; i++)
        {
            if (i % 2 == 0)
                PassiveRangeBlastFace.ApplyToBlocks(new[] { picks[i] });
            else
                PassiveOmniClearFace.ApplyToBlocks(new[] { picks[i] });
        }
    }
}

