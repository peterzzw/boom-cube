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
    }
}
