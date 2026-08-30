using System;
using System.Collections.Generic;

/// <summary>
/// 本局进关前选择的技能槽。所有关卡均为 5 槽。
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
        return MaxPicksCap;
    }

    public static int MaxPicks => GetMaxPicksForLevel(StatusContant.levelIndex);

    public static IReadOnlyList<int> Picks => picks;

    public static IReadOnlyList<int> Remaining => remaining;

    public static int Count => picks.Count;

    public static int RemainingCount => remaining.Count;

    public static bool IsFull => picks.Count >= MaxPicks;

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

    /// <summary>进关时把已选技能拷到本局剩余槽；无限模式不带技能。</summary>
    public static void CommitForPlay()
    {
        remaining.Clear();
        if (!EndlessMode.Active)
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
        return true;
    }

    public static bool RemoveAt(int slot)
    {
        if (slot < 0 || slot >= picks.Count) return false;
        picks.RemoveAt(slot);
        return true;
    }

    public static bool TryConsumeRemainingAt(int remainingIndex)
    {
        if (remainingIndex < 0 || remainingIndex >= remaining.Count) return false;
        remaining.RemoveAt(remainingIndex);
        OnRemainingChanged?.Invoke();
        return true;
    }

    public static bool ShouldPrompt()
    {
        if (skipNextPrompt) return false;
        if (EndlessMode.Active) return false;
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
