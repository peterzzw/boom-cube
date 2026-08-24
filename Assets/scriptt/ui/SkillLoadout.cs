using System.Collections.Generic;

/// <summary>本局进关前选择的技能槽。第 10 关 2 槽，第 11 关起 3 槽；必须选满才能出发。</summary>
public static class SkillLoadout
{
    public const int MaxPicksCap = 3;
    public const int MinLevelForPick = 10;

    static readonly List<int> picks = new List<int>(MaxPicksCap);
    static bool skipNextPrompt;

    public static int MaxPicks
    {
        get
        {
            if (StatusContant.levelIndex <= 10) return 2;
            return 3;
        }
    }

    public static IReadOnlyList<int> Picks => picks;

    public static int Count => picks.Count;

    public static bool IsFull => picks.Count >= MaxPicks;

    public static void Clear()
    {
        picks.Clear();
    }

    public static void BeginSession()
    {
        Clear();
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

    public static bool ShouldPrompt()
    {
        if (skipNextPrompt) return false;
        if (EndlessMode.Active) return false;
        return StatusContant.levelIndex >= MinLevelForPick;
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
