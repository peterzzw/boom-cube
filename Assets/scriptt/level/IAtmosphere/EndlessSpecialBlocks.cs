using System.Collections.Generic;
using DG.Tweening;
using UnityEngine;

/// <summary>
/// 无限模式按方案记忆的特色方块：
/// 方案3：最多 2 个锁行/列不可消（不下落）；
/// 方案4：最多 3 个数字 2–5（每次卷入消除 -1，减到 1 即变回普通块）。
/// 切到特色方案时：①先恢复本方案仍在场上的旧特色块；②再无条件新增一批（3→2个，4→3个，不论当前已有多少）。
/// </summary>
public static class EndlessSpecialBlocks
{
    public const int Scheme3Quota = 2;
    public const int Scheme4Quota = 3;

    static readonly HashSet<int> scheme3Ids = new HashSet<int>();
    static readonly Dictionary<int, int> scheme4Digits = new Dictionary<int, int>();
    static readonly Dictionary<int, GameObject> idMap = new Dictionary<int, GameObject>();

    static readonly Color SpecialBodyColor = Color.black;
    const string DelayedFillTweenId = "EndlessSpecialFillQuota";

    public static void ClearAll()
    {
        DOTween.Kill(DelayedFillTweenId);
        RestoreFieldToNormalAppearance();
        scheme3Ids.Clear();
        scheme4Digits.Clear();
        idMap.Clear();
    }

    public static bool IsActiveSpecialVisual(GameObject block)
    {
        return IsActiveScheme3Obstacle(block) || IsActiveHpBlock(block);
    }

    /// <summary>
    /// 切方案：
    /// 1) 全场特色外观先变回普通（各方案记忆保留）；
    /// 2) 若切入 3/4：先恢复本方案仍在场上的旧特色块，再无条件新增一批。
    /// </summary>
    public static void OnSchemeApplied(int schemeId)
    {
        DOTween.Kill(DelayedFillTweenId);

        if (!EndlessMode.Active)
        {
            ClearAll();
            return;
        }

        PruneDeadRefs();

        // 全场先当普通看（记忆表不动）
        RestoreFieldToNormalAppearance();
        if (EndlessMode.UsesSchemeBlockColor)
            GameUtils.RecolorEndlessBlocksToSchemeColor();

        if (schemeId != 3 && schemeId != 4)
            return;

        // —— 第一步：恢复本方案之前的特色块 ——
        int restored = RestoreSchemeMembers(schemeId);

        // —— 第二步：无条件新增（不管当前够不够名额，都再抽一批）——
        int batch = schemeId == 3 ? Scheme3Quota : Scheme4Quota;
        int added = AddNewBlocks(schemeId, batch);
        ScheduleDelayedFill(schemeId, batch - added);

        Debug.Log("[EndlessSpecialBlocks] 切入方案" + schemeId
                  + " 恢复=" + restored
                  + " 新增=" + added + "/" + batch
                  + " living3=" + CountLivingScheme3()
                  + " living4=" + CountLivingScheme4());
    }

    public static void EnsureQuotaForCurrentScheme()
    {
        // 落地后只补「切入时没抽够」的延迟新增，不在每次落地无条件再抽一批
    }

    public static void Unregister(GameObject block)
    {
        if (block == null) return;
        int id = block.GetInstanceID();
        scheme3Ids.Remove(id);
        scheme4Digits.Remove(id);
        idMap.Remove(id);
    }

    public static bool LocksClearLines(GameObject block) => IsActiveScheme3Obstacle(block);

    public static bool IsActiveScheme3Obstacle(GameObject block)
    {
        if (!EndlessMode.Active || EndlessMode.FallScheme != 3) return false;
        if (block == null) return false;
        return scheme3Ids.Contains(block.GetInstanceID());
    }

    public static bool IsActiveHpBlock(GameObject block)
    {
        if (!EndlessMode.Active || EndlessMode.FallScheme != 4) return false;
        if (block == null) return false;
        return scheme4Digits.TryGetValue(block.GetInstanceID(), out int d) && d > 1;
    }

    public static void ApplyDigitHits(IList<GameObject> hitBlocks)
    {
        if (hitBlocks == null || hitBlocks.Count == 0) return;
        if (!EndlessMode.Active || EndlessMode.FallScheme != 4) return;

        for (int i = 0; i < hitBlocks.Count; i++)
        {
            GameObject b = hitBlocks[i];
            if (b == null) continue;
            int id = b.GetInstanceID();
            if (!scheme4Digits.TryGetValue(id, out int digit) || digit <= 1) continue;

            digit--;
            if (digit <= 1)
            {
                scheme4Digits.Remove(id);
                idMap.Remove(id);
                RestoreBlockToNormalPlayColor(b);
            }
            else
            {
                scheme4Digits[id] = digit;
                idMap[id] = b;
                ApplyScheme4Look(b, digit);
            }
        }
    }

    static void ScheduleDelayedFill(int schemeId, int remain)
    {
        if (remain <= 0) return;

        // 用盒子避免闭包打到同一轮余量
        int[] remainBox = { remain };
        float[] delays = { 0.2f, 0.7f, 1.4f };
        for (int i = 0; i < delays.Length; i++)
        {
            float delay = delays[i];
            DOVirtual.DelayedCall(delay, () =>
            {
                if (!EndlessMode.Active || EndlessMode.FallScheme != schemeId) return;
                if (remainBox[0] <= 0) return;
                int got = AddNewBlocks(schemeId, remainBox[0]);
                remainBox[0] -= got;
            }).SetId(DelayedFillTweenId).SetUpdate(true);
        }
    }

    static void RestoreFieldToNormalAppearance()
    {
        var pc = PlayerController.Instance;
        if (pc?.blocks == null) return;

        for (int i = 0; i < pc.blocks.Count; i++)
        {
            GameObject b = pc.blocks[i];
            if (b == null) continue;
            if (IsFallingOrPreview(pc, b)) continue;
            ClearBlockSpecialLook(b);
        }
    }

    /// <summary>第一步：恢复本方案记忆中仍在场上的特色块。返回恢复数量。</summary>
    static int RestoreSchemeMembers(int schemeId)
    {
        int restored = 0;

        if (schemeId == 3)
        {
            var ids = new List<int>(scheme3Ids);
            for (int i = 0; i < ids.Count; i++)
            {
                if (!TryGetLivingFieldBlock(ids[i], out GameObject b)) continue;
                idMap[ids[i]] = b;
                ApplyScheme3Look(b);
                restored++;
            }
        }
        else if (schemeId == 4)
        {
            var keys = new List<int>(scheme4Digits.Keys);
            for (int i = 0; i < keys.Count; i++)
            {
                int id = keys[i];
                if (!scheme4Digits.TryGetValue(id, out int digit) || digit <= 1)
                {
                    scheme4Digits.Remove(id);
                    idMap.Remove(id);
                    continue;
                }
                if (!TryGetLivingFieldBlock(id, out GameObject b)) continue;
                idMap[id] = b;
                ApplyScheme4Look(b, digit);
                restored++;
            }
        }

        return restored;
    }

    /// <summary>无条件新增：固定再抽 count 个新特色块（不看当前已有多少）。返回实际抽到的数量。</summary>
    static int AddNewBlocks(int schemeId, int count)
    {
        if (schemeId != 3 && schemeId != 4 || count <= 0) return 0;
        PruneDeadRefs();

        var candidates = CollectSettledCandidates(schemeId);
        if (candidates.Count == 0) return 0;

        int added = 0;
        for (int n = 0; n < count && candidates.Count > 0; n++)
        {
            int idx = Random.Range(0, candidates.Count);
            GameObject b = candidates[idx];
            candidates.RemoveAt(idx);
            if (schemeId == 3)
                RegisterScheme3(b);
            else
                RegisterScheme4(b, Random.Range(2, 6));
            added++;
        }
        return added;
    }

    static void RegisterScheme3(GameObject b)
    {
        if (b == null) return;
        int id = b.GetInstanceID();
        scheme3Ids.Add(id);
        idMap[id] = b;
        ApplyScheme3Look(b);
    }

    static void RegisterScheme4(GameObject b, int digit)
    {
        if (b == null) return;
        digit = Mathf.Clamp(digit, 2, 5);
        int id = b.GetInstanceID();
        scheme4Digits[id] = digit;
        idMap[id] = b;
        ApplyScheme4Look(b, digit);
    }

    static void ClearBlockSpecialLook(GameObject b)
    {
        if (b == null) return;
        if (GameUtils.IsIndestructible(b))
            GameUtils.ClearIndestructibleState(b);
        Cube cube = b.GetComponent<Cube>();
        if (cube != null)
            cube.isIndestructible = false;
        BlockFaceDigit.Clear(b);
        GameUtils.ShowBlockVisual(b.transform);
    }

    static void RestoreBlockToNormalPlayColor(GameObject b)
    {
        ClearBlockSpecialLook(b);
        if (b == null) return;
        if (EndlessMode.UsesSchemeBlockColor)
            GameUtils.ForceSetBlockVisualColor(b.transform, EndlessMode.CurrentBlockColor, 0f);
    }

    static void ApplyScheme3Look(GameObject b)
    {
        Cube cube = b.GetComponent<Cube>();
        if (cube == null)
            cube = b.AddComponent<Cube>();
        cube.isIndestructible = false;

        GameUtils.ApplyEndlessStyleIndestructibleLook(b);
    }

    static void ApplyScheme4Look(GameObject b, int digit)
    {
        Cube cube = b.GetComponent<Cube>();
        if (cube != null)
            cube.isIndestructible = false;
        GameUtils.ClearIndestructibleState(b);
        GameUtils.ShowBlockVisual(b.transform);
        GameUtils.ForceSetSpecialBlockBodyColor(b.transform, SpecialBodyColor);
        BlockFaceDigit.ApplyHpDigit(b, digit);
    }

    static bool IsFallingOrPreview(PlayerController pc, GameObject b)
    {
        if (pc == null || b == null) return true;
        if (pc.clones != null && pc.clones.Contains(b)) return true;
        if (pc.PreviewBlocks != null && pc.PreviewBlocks.Contains(b)) return true;
        return false;
    }

    static List<GameObject> CollectSettledCandidates(int schemeId)
    {
        var list = new List<GameObject>();
        var pc = PlayerController.Instance;
        if (pc?.blocks == null) return list;

        for (int i = 0; i < pc.blocks.Count; i++)
        {
            GameObject b = pc.blocks[i];
            if (b == null || !b.activeInHierarchy) continue;
            if (IsFallingOrPreview(pc, b)) continue;

            int id = b.GetInstanceID();
            // 避开本方案已是特色的（恢复出来的那些）
            if (schemeId == 3 && scheme3Ids.Contains(id)) continue;
            if (schemeId == 4 && scheme4Digits.ContainsKey(id)) continue;

            list.Add(b);
        }
        return list;
    }

    static int CountLivingScheme3()
    {
        int n = 0;
        foreach (int id in scheme3Ids)
        {
            if (TryGetLivingFieldBlock(id, out _))
                n++;
        }
        return n;
    }

    static int CountLivingScheme4()
    {
        int n = 0;
        foreach (var kv in scheme4Digits)
        {
            if (kv.Value <= 1) continue;
            if (TryGetLivingFieldBlock(kv.Key, out _))
                n++;
        }
        return n;
    }

    static bool TryGetLivingFieldBlock(int id, out GameObject block)
    {
        block = null;
        var pc = PlayerController.Instance;
        if (pc?.blocks == null) return false;

        if (idMap.TryGetValue(id, out GameObject mapped) && mapped != null
            && mapped.activeInHierarchy
            && pc.blocks.Contains(mapped)
            && !IsFallingOrPreview(pc, mapped))
        {
            block = mapped;
            return true;
        }

        for (int i = 0; i < pc.blocks.Count; i++)
        {
            GameObject b = pc.blocks[i];
            if (b == null || b.GetInstanceID() != id) continue;
            if (!b.activeInHierarchy) continue;
            if (IsFallingOrPreview(pc, b)) continue;
            idMap[id] = b;
            block = b;
            return true;
        }
        return false;
    }

    static void PruneDeadRefs()
    {
        var dead3 = new List<int>();
        foreach (int id in scheme3Ids)
        {
            if (!TryGetLivingFieldBlock(id, out _))
                dead3.Add(id);
        }
        for (int i = 0; i < dead3.Count; i++)
        {
            scheme3Ids.Remove(dead3[i]);
            idMap.Remove(dead3[i]);
        }

        var dead4 = new List<int>();
        foreach (var kv in scheme4Digits)
        {
            if (kv.Value <= 1 || !TryGetLivingFieldBlock(kv.Key, out _))
                dead4.Add(kv.Key);
        }
        for (int i = 0; i < dead4.Count; i++)
        {
            scheme4Digits.Remove(dead4[i]);
            idMap.Remove(dead4[i]);
        }
    }
}
