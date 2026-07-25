using UnityEngine.InputSystem;
using UnityEngine;

public static class KeyUtils
{
    public static Key ToKey(KeyCode code)
    {
        if (code == KeyCode.None)
            return Key.None;

        // 大部分 KeyCode 与 Key 枚举名一致
        if (System.Enum.TryParse(code.ToString(), out Key key))
            return key;

        // 常见不一致映射
        switch (code)
        {
            case KeyCode.Return: return Key.Enter;
            case KeyCode.KeypadEnter: return Key.NumpadEnter;
            default: return Key.None;
        }
    }
}
