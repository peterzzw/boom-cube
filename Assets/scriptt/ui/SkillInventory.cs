using UnityEngine;

/// <summary>首页技能列表的已购买库存；同一技能可买多次，用数量叠放。</summary>
public static class SkillInventory
{
    const string PrefKey = "BoomCube.SkillBought.";
    public const int MaxStack = 99;

    public static int GetCount(int index)
    {
        if (index < 0 || index >= SkillCatalog.Count)
            return 0;
        return Mathf.Max(0, PlayerPrefs.GetInt(PrefKey + index, 0));
    }

    public static int TotalCount()
    {
        int n = 0;
        for (int i = 0; i < SkillCatalog.Count; i++)
            n += GetCount(i);
        return n;
    }

    public static bool TryBuy(int index)
    {
        if (!SkillCatalog.IsOwned(index))
            return false;
        int n = GetCount(index);
        if (n >= MaxStack)
            return false;
        PlayerPrefs.SetInt(PrefKey + index, n + 1);
        PlayerPrefs.Save();
        return true;
    }

    public static void ClearAll()
    {
        for (int i = 0; i < SkillCatalog.Count; i++)
            PlayerPrefs.DeleteKey(PrefKey + i);
        PlayerPrefs.Save();
    }
}
