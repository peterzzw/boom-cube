using UnityEngine;

/// <summary>首页技能列表：20 个技能格；亮底为已获得，暗底为未获得。</summary>
public static class SkillCatalog
{
    public const int Count = 20;
    const string PrefKey = "BoomCube.SkillOwned.";

    static readonly string[] DefaultNames =
    {
        "二次掉落", "范围爆炸", "方块合并", "时停领域",
        "连锁增幅", "多消爆发", "幽灵预览", "列塌陷",
        "行扫描", "色彩同步", "能量过载", "雾林视野",
        "曲线牵引", "银白外壳", "回弹落地", "加速坠落",
        "形态切换", "锁定旋转", "清空脉冲", "终章核心"
    };

    static readonly string[] DefaultDescs =
    {
        "加速砸下，瞬间落地", "落地由内向外炸开三圈", "同排同列吸过来重合消除", "短暂冻结下落",
        "连消得分更高", "一次消多排更强", "显示落点虚影", "消除后整列下落",
        "更容易凑满一行", "同色更易连锁", "短时提升消除力", "看清深层堆叠",
        "轻微吸附对齐", "方块更耐碰撞", "落地后轻微弹起", "下落速度加快",
        "切换方块朝向", "固定当前旋转", "清掉一层障碍", "终局爆发技能"
    };

    public static string GetName(int index)
    {
        if (index < 0 || index >= Count) return "";
        string key = "SkillList_Name_" + index.ToString("00");
        string t = LocalizationManager.GetText(key);
        if (string.IsNullOrEmpty(t) || t == key) return DefaultNames[index];
        return t;
    }

    public static string GetDesc(int index)
    {
        if (index < 0 || index >= Count) return "";
        string key = "SkillList_Desc_" + index.ToString("00");
        string t = LocalizationManager.GetText(key);
        if (string.IsNullOrEmpty(t) || t == key) return DefaultDescs[index];
        return t;
    }

    /// <summary>进关携带费用：技能 1 / 2 / 3 / 10 为 10 / 20 / 40 / 30，其余免费。</summary>
    public static int GetUseCost(int index)
    {
        if (index == 0) return 10;
        if (index == 1) return 20;
        if (index == 2) return 40;
        if (index == 9) return 30;
        return 0;
    }

    public static bool IsOwned(int index)
    {
        if (index < 0 || index >= Count) return false;
        int v = PlayerPrefs.GetInt(PrefKey + index, -1);
        if (v == 1) return true;
        if (v == 0) return false;
        if (index == 0) return DemoGate.IsLevelCleared(3);
        if (index == 1 || index == 2) return true;
        return DemoGate.IsLevelCleared(index + 1);
    }

    public static void SetOwned(int index, bool owned)
    {
        if (index < 0 || index >= Count) return;
        PlayerPrefs.SetInt(PrefKey + index, owned ? 1 : 0);
        PlayerPrefs.Save();
    }

    public static void UnlockDoubleDrop()
    {
        SetOwned(0, true);
    }

    public static void ClearDoubleDropUnlock()
    {
        PlayerPrefs.DeleteKey(PrefKey + 0);
        PlayerPrefs.Save();
    }
}
