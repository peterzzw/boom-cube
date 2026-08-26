using System;
using System.Collections.Generic;

/// <summary>
/// 本局进关前选择的技能槽。1–5 关 0 个，6–10 关 1 个，11–15 关 2 个，16 关起 3 个；必须选满才能出发。
/// 进关后 Remaining 为尚未使用的技能；Tab 使用会从 Remaining 里扣掉。
/// </summary>
public static class SkillLoadout
{
    public const int MaxPicksCap = 3;

    static readonly List<int> picks = new List<int>(MaxPicksCap);
    static readonly List<int> remaining = new List<int>(MaxPicksCap);
    static bool skipNextPrompt;

    public static event Action OnRemainingChanged;

    public static int GetMaxPicksForLevel(int levelId)
    {
        if (levelId <= 5) return 0;
        if (levelId <= 10) return 1;
        if (levelId <= 15) return 2;
        return 3;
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
