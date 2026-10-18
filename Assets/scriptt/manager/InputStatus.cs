using System.Collections.Generic;

public static class InputStatus
{
    // 按键状态表
    public static Dictionary<string, bool> keyMap = new Dictionary<string, bool>()
    {
        { "moveforward", true },
        { "movebackward", true },
        { "moveleft", true },
        { "moveright", true },
        { "shapeswitch", true },
        { "shapeswitchback", true },
        { "roteleft", true },
        { "roteright", true },
        { "lookdown", true },
        { "lookup", true },
        { "fastdrop", true },
        { "holdzoom", true }
    };

    // 更新某个键状态
    public static void SetKey(string key, bool state)
    {
        if (keyMap.ContainsKey(key))
            keyMap[key] = state;
    }

    // 获取某个键状态
    public static bool GetKey(string key)
    {
        return keyMap.ContainsKey(key) && keyMap[key];
    }

    // 重置为 false
    public static void Reset()
    {
        var keys = new List<string>(keyMap.Keys);
        foreach (var k in keys)
            keyMap[k] = false;
    }

    // ✅ 全部设为 true
    public static void SetAll(bool flag)
    {
        var keys = new List<string>(keyMap.Keys);
        foreach (var k in keys)
            keyMap[k] = flag;
        if (flag)
        {
            ApplyChapter1Level2Mask();
            ApplyLevel3WasdOnly();
            if (ChapterUtil.IsChapter1Level3 && !Level3RotateUnlock.Unlocked)
            {
                SetKey("roteleft", false);
                SetKey("roteright", false);
            }
        }
    }

    /// <summary>第 3 关起只保留 WASD 移动，其它按键功能关掉。第 5 关及之后同样。</summary>
    public static void ApplyLevel3WasdOnly()
    {
        if (!ChapterUtil.UsesLevel5PointerPlay)
            return;
        SetKey("shapeswitch", false);
        SetKey("shapeswitchback", false);
        SetKey("roteleft", false);
        SetKey("roteright", false);
        SetKey("lookdown", false);
        SetKey("lookup", false);
        SetKey("fastdrop", false);
        SetKey("holdzoom", false);
    }

    /// <summary>第 2 关只保留左右移动、变形、下落。</summary>
    public static void ApplyChapter1Level2Mask()
    {
        if (!ChapterUtil.IsChapter1Level2)
            return;
        if (!Level2StageReveal.ForwardBackUnlocked)
        {
            SetKey("moveforward", false);
            SetKey("movebackward", false);
        }
        SetKey("roteleft", false);
        SetKey("roteright", false);
        if (!Level2StageReveal.LookUnlocked)
        {
            SetKey("lookdown", false);
            SetKey("lookup", false);
        }
    }
}
