using System;
using System.Collections.Generic;

/// <summary>
/// 本局进关前选择的技能槽。第 5 关起 5 槽；第 1–4 关不带技能。
/// 可以不满；完全不选时会提示确认。进关后 Remaining 为尚未使用的技能；Tab 使用会从 Remaining 里扣掉。
/// </summary>
public static class SkillLoadout
{
    public const int MaxPicksCap = 5;

    static readonly List<int> picks = new List<int>(MaxPicksCap);
    static readonly List<int> remaining = new List<int>(MaxPicksCap);
    static bool skipNextPrompt;

    public static event Action OnRemainingChanged;

    public static int GetMaxPicksForLevel(int levelId)
    {
        if (levelId <= 4)
            return 0;
        return MaxPicksCap;
    }

    public static int MaxPicks => GetMaxPicksForLevel(StatusContant.levelIndex);

    public static IReadOnlyList<int> Picks => picks;

    public static IReadOnlyList<int> Remaining => remaining;

    public static int Count => picks.Count;

    public static int RemainingCount => remaining.Count;

    public static bool IsFull => picks.Count >= MaxPicks;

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
        picks.Clear();
        remaining.Clear();
        OnRemainingChanged?.Invoke();
    }

    public static void BeginSession()
    {
        Clear();
    }

        /// <summary>进关时把已选技能拷到本局剩余槽；无限模式不带技能。第二章后续小节沿用剩余技能。</summary>
        public static void CommitForPlay()
        {
            if (RoguelikeMap.ActiveEncounter && !RoguelikeMap.IsFirstEncounter)
            {
                OnRemainingChanged?.Invoke();
                return;
            }
            remaining.Clear();
            if (!EndlessMode.Active && MaxPicks > 0)
            {
                for (int i = 0; i < picks.Count; i++)
                    remaining.Add(picks[i]);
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

    /// <summary>关内补给：把技能加进本局剩余槽（最多 5）。</summary>
    public static bool TryAddRemaining(int skillIndex)
    {
        if (skillIndex < 0 || skillIndex >= SkillCatalog.Count) return false;
        if (!SkillCatalog.IsOwned(skillIndex)) return false;
        if (remaining.Count >= MaxPicksCap) return false;
        remaining.Add(skillIndex);
        AnalyticsManager.Instance?.NotifySkillEquip(skillIndex, remaining.Count);
        OnRemainingChanged?.Invoke();
        return true;
    }

        public static bool ShouldPrompt()
        {
            if (skipNextPrompt) return false;
            if (EndlessMode.Active) return false;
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
