using UnityEngine.InputSystem;
using UnityEngine;

public static class KeyUtils
{
    public static Key ToKey(KeyCode code)
    {
        // 大部分 KeyCode 和 Key 枚举名字一样
        return (Key)System.Enum.Parse(typeof(Key), code.ToString());
    }
}