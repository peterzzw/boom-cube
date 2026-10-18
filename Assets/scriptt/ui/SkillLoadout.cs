using System;
using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// 本局进关前选择的技能槽。第 1–4 关不带技能；第 5、6 关及推墙之后 5 槽；侧堆关不设上限；推墙关体验最多 10 个。
/// 可以不满；完全不选时会提示确认。进关后 Remaining 为尚未使用的技能；Tab 使用会从 Remaining 里扣掉。
/// </summary>
public static class SkillLoadout
{
    public const int MaxPicksCap = 5;
    public const int TrialMaxPicks = 10;

    static readonly List<int> picks = new List<int>(MaxPicksCap);
    static readonly List<int> remaining = new List<int>(MaxPicksCap);
    static bool skipNextPrompt;
    static bool keepPicksOnNextStart;

    public static event Action OnRemainingChanged;

    public static bool HasUnlimitedSlots(int levelId)
    {
        if (ChapterUtil.IsRoguelikeEncounter)
            return false;
        return levelId == ChapterUtil.SidePileLevelId;
    }

    public static bool UnlimitedSlots => HasUnlimitedSlots(StatusContant.levelIndex);

    public static int GetMaxPicksForLevel(int levelId)
    {
        if (ChapterUtil.IsRoguelikeEncounter)
            return Chapter2RunUpgrades.SkillSlots;
        if (levelId <= ChapterUtil.OpenBoard6LevelId)
            return 0;
        if (levelId == ChapterUtil.PushWallLevelId)
            return TrialMaxPicks;
        return MaxPicksCap;
    }

    public static int MaxPicks => GetMaxPicksForLevel(StatusContant.levelIndex);

    public static int SlotCap
    {
        get
        {
            if (ChapterUtil.IsRoguelikeEncounter)
                return Chapter2RunUpgrades.SkillSlots;
            if (UnlimitedSlots)
                return int.MaxValue / 4;
            return Mathf.Max(MaxPicksCap, MaxPicks);
        }
    }

    public struct StackedSkill
    {
        public int skill;
        public int count;
        public int removable;
    }

    /// <summary>选技能页右侧槽数：相同技能合成一格；超过 5 格可滑。有上限时补空槽到 MaxPicks 件。</summary>
    public static int VisibleSlotCount
    {
        get
        {
            if (MaxPicks <= 0)
                return 0;
            int unique = UniqueCount(picks);
            if (UnlimitedSlots)
                return Mathf.Max(1, unique);
            return unique + Mathf.Max(0, MaxPicks - Count);
        }
    }

    public static int UniqueCount(IReadOnlyList<int> src)
    {
        if (src == null || src.Count == 0)
            return 0;
        int n = 0;
        for (int i = 0; i < src.Count; i++)
        {
            bool seen = false;
            for (int j = 0; j < i; j++)
            {
                if (src[j] == src[i])
                {
                    seen = true;
                    break;
                }
            }
            if (!seen)
                n++;
        }
        return n;
    }

    public static int CountOf(IReadOnlyList<int> src, int skill)
    {
        if (src == null) return 0;
        int n = 0;
        for (int i = 0; i < src.Count; i++)
        {
            if (src[i] == skill)
                n++;
        }
        return n;
    }

    public static void FillStacked(IReadOnlyList<int> src, int lockedCount, List<StackedSkill> dest)
    {
        dest.Clear();
        if (src == null) return;
        for (int i = 0; i < src.Count; i++)
        {
            int skill = src[i];
            bool locked = i < lockedCount;
            int found = -1;
            for (int k = 0; k < dest.Count; k++)
            {
                if (dest[k].skill == skill)
                {
                    found = k;
                    break;
                }
            }
            if (found >= 0)
            {
                StackedSkill s = dest[found];
                s.count++;
                if (!locked)
                    s.removable++;
                dest[found] = s;
            }
            else
            {
                dest.Add(new StackedSkill
                {
                    skill = skill,
                    count = 1,
                    removable = locked ? 0 : 1
                });
            }
        }
    }

    public static bool TryRemoveOneOf(int skill)
    {
        for (int i = picks.Count - 1; i >= 0; i--)
        {
            if (picks[i] != skill)
                continue;
            if (IsSupplySlotLocked(i))
                continue;
            return RemoveAt(i);
        }
        return false;
    }

    public static bool TryConsumeOneRemaining(int skill)
    {
        for (int i = remaining.Count - 1; i >= 0; i--)
        {
            if (remaining[i] != skill)
                continue;
            return TryConsumeRemainingAt(i);
        }
        return false;
    }

    public static IReadOnlyList<int> Picks => picks;

    public static IReadOnlyList<int> Remaining => remaining;

    public static int Count => picks.Count;

    public static int RemainingCount => remaining.Count;

    public static bool IsFull => !UnlimitedSlots && picks.Count >= MaxPicks;

    public static bool IsRemainingFull =>
        !UnlimitedSlots && remaining.Count >= SlotCap;

    public static bool IsSupplyEdit { get; private set; }

    public static int SupplyLockedCount { get; private set; }

    public static bool IsSupplySlotLocked(int slot)
    {
        return IsSupplyEdit && slot >= 0 && slot < SupplyLockedCount;
    }

    public static int GetSupplyAddedCost()
    {
        int n = 0;
        for (int i = SupplyLockedCount; i < picks.Count; i++)
            n += SkillCatalog.GetUseCost(picks[i]);
        return n;
    }

    /// <summary>关内补给：用当前剩余槽打开选技能页，已有槽不能删。</summary>
    public static void BeginSupplyEdit()
    {
        picks.Clear();
        for (int i = 0; i < remaining.Count; i++)
            picks.Add(remaining[i]);
        SupplyLockedCount = remaining.Count;
        IsSupplyEdit = true;
    }

    public static void CancelSupplyEdit()
    {
        IsSupplyEdit = false;
        SupplyLockedCount = 0;
        picks.Clear();
        for (int i = 0; i < remaining.Count; i++)
            picks.Add(remaining[i]);
    }

    public static void CommitSupplyEdit()
    {
        remaining.Clear();
        for (int i = 0; i < picks.Count; i++)
            remaining.Add(picks[i]);
        IsSupplyEdit = false;
        SupplyLockedCount = 0;
        OnRemainingChanged?.Invoke();
    }

    public static int GetSelectedCost()
    {
        int n = 0;
        for (int i = 0; i < picks.Count; i++)
            n += SkillCatalog.GetUseCost(picks[i]);
        return n;
    }

    public static int GetRemainingGoldValue()
    {
        int n = 0;
        for (int i = 0; i < remaining.Count; i++)
            n += SkillCatalog.GetUseCost(remaining[i]);
        return n;
    }

    /// <summary>通关兑现：剩余技能折成金币后清空，HUD 归零。</summary>
    public static void CashOutRemaining()
    {
        if (remaining.Count == 0) return;
        remaining.Clear();
        OnRemainingChanged?.Invoke();
    }

    public static void Clear()
    {
        keepPicksOnNextStart = false;
        picks.Clear();
        remaining.Clear();
        OnRemainingChanged?.Invoke();
    }

    /// <summary>失败重开：保留已购技能，跳过技能店，剩余槽按已选补回。</summary>
    public static void KeepPicksOnNextStart()
    {
        keepPicksOnNextStart = picks.Count > 0;
        remaining.Clear();
        for (int i = 0; i < picks.Count; i++)
            remaining.Add(picks[i]);
        OnRemainingChanged?.Invoke();
    }

    public static void BeginSession()
    {
        Clear();
    }

        /// <summary>进关时把已选技能拷到本局剩余槽；无限模式不带技能。第二章后续小节沿用剩余技能。</summary>
        public static void CommitForPlay()
        {
            keepPicksOnNextStart = false;
            if (RoguelikeMap.ActiveEncounter && !RoguelikeMap.IsFirstEncounter)
            {
                OnRemainingChanged?.Invoke();
                return;
            }
            remaining.Clear();
            if (!EndlessMode.Active && MaxPicks > 0)
            {
                for (int i = 0; i < picks.Count; i++)
                {
                    if (!SkillCatalog.IsRetired(picks[i]))
                        remaining.Add(picks[i]);
                }
            }
            OnRemainingChanged?.Invoke();
        }

    public static bool TryAdd(int skillIndex)
    {
        if (skillIndex < 0 || skillIndex >= SkillCatalog.Count) return false;
        if (!SkillCatalog.IsOwned(skillIndex)) return false;
        if (IsFull) return false;
        picks.Add(skillIndex);
        AnalyticsManager.Instance?.NotifySkillEquip(skillIndex, picks.Count);
        return true;
    }

    public static bool RemoveAt(int slot)
    {
        if (slot < 0 || slot >= picks.Count) return false;
        if (IsSupplySlotLocked(slot)) return false;
        int skillIndex = picks[slot];
        picks.RemoveAt(slot);
        AnalyticsManager.Instance?.NotifySkillRemove(skillIndex, slot + 1);
        return true;
    }

    public static bool TryConsumeRemainingAt(int remainingIndex)
    {
        if (remainingIndex < 0 || remainingIndex >= remaining.Count) return false;
        remaining.RemoveAt(remainingIndex);
        OnRemainingChanged?.Invoke();
        return true;
    }

    /// <summary>正在用的技能交回选择栏，不占新的购买。</summary>
    public static void ReturnConsumed(int skillIndex)
    {
        if (skillIndex < 0 || skillIndex >= SkillCatalog.Count)
            return;
        remaining.Add(skillIndex);
        OnRemainingChanged?.Invoke();
    }

    /// <summary>关内补给：把技能加进本局剩余槽。</summary>
    public static bool TryAddRemaining(int skillIndex)
    {
        if (skillIndex < 0 || skillIndex >= SkillCatalog.Count) return false;
        if (!SkillCatalog.IsOwned(skillIndex)) return false;
        if (!UnlimitedSlots && remaining.Count >= SlotCap) return false;
        remaining.Add(skillIndex);
        AnalyticsManager.Instance?.NotifySkillEquip(skillIndex, remaining.Count);
        OnRemainingChanged?.Invoke();
        return true;
    }

        public static bool ShouldPrompt()
        {
            if (skipNextPrompt) return false;
            if (EndlessMode.Active) return false;
            if (keepPicksOnNextStart && picks.Count > 0) return false;
            if (RoguelikeMap.ActiveEncounter && !RoguelikeMap.IsFirstEncounter)
                return false;
            return MaxPicks > 0;
        }

    public static void MarkPromptConsumed()
    {
        skipNextPrompt = true;
    }

    public static void ConsumeSkip()
    {
        skipNextPrompt = false;
    }

    public static void ResetPrompt()
    {
        skipNextPrompt = false;
        Clear();
    }
}
