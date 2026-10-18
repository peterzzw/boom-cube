// SPDX-License-Identifier: MIT
using UnityEngine;
using UnityEngine.InputSystem;

/// <summary>
/// Steam 标准手柄（Xbox / PS / Switch Pro 都走这套布局）。
/// 只补充键盘和鼠标已经有的操作，不改原来的按键链路。
/// </summary>
public static class PadInput
{
    const float Dead = 0.55f;
    const float LookDead = 0.28f;

    static int lastCount = -1;
    static int lastAxis;

    public static bool Connected => Gamepad.all.Count > 0;

    /// <summary>插上或拔掉时返回 true，并记住当前数量。</summary>
    public static bool ConsumeChanged()
    {
        EnsureTick();
        int n = Gamepad.all.Count;
        bool changed = lastCount >= 0 && n != lastCount;
        lastCount = n;
        if (!Connected)
            lastAxis = 0;
        return changed;
    }

    static Gamepad Pad =>
        Gamepad.current != null ? Gamepad.current
        : Gamepad.all.Count > 0 ? Gamepad.all[0]
        : null;

    public static bool MoveHeld(string action)
    {
        EnsureTick();
        return AxisOf(ReadMove()) == AxisId(action);
    }

    public static bool MoveDown(string action)
    {
        EnsureTick();
        int now = AxisOf(ReadMove());
        int want = AxisId(action);
        return now == want && lastAxis != want && want != 0;
    }

    /// <summary>每帧结束时记一下摇杆方向，供按下沿判断。</summary>
    public static void EndFrame()
    {
        lastAxis = AxisOf(ReadMove());
    }

    public static bool ShapePressed
    {
        get
        {
            Gamepad pad = Pad;
            return pad != null && pad.rightShoulder.wasPressedThisFrame;
        }
    }

    public static bool DropPressed
    {
        get
        {
            Gamepad pad = Pad;
            return pad != null && pad.buttonSouth.wasPressedThisFrame;
        }
    }

    public static bool SkillPressed
    {
        get
        {
            Gamepad pad = Pad;
            return pad != null && pad.buttonNorth.wasPressedThisFrame;
        }
    }

    public static bool ConfirmPressed => DropPressed;

    public static bool LookActive
    {
        get
        {
            Vector2 s = Look;
            return s.sqrMagnitude >= LookDead * LookDead;
        }
    }

    public static Vector2 Look
    {
        get
        {
            Gamepad pad = Pad;
            if (pad == null)
                return Vector2.zero;
            Vector2 s = pad.rightStick.ReadValue();
            if (s.sqrMagnitude < LookDead * LookDead)
                return Vector2.zero;
            return s;
        }
    }

    public static string MoveGlyph(string action)
    {
        switch (action)
        {
            case "moveforward": return "↑";
            case "moveleft": return "←";
            case "movebackward": return "↓";
            case "moveright": return "→";
            default: return "";
        }
    }

    /// <summary>设置页和键位条上的说明。没有手柄时是键盘和鼠标。</summary>
    public static string Legend(string action)
    {
        bool pad = Connected;
        switch (action)
        {
            case "move":
                return pad ? "左摇杆 / 十字键" : "W A S D";
            case "look":
                return pad ? "右摇杆" : "按住左键拖动";
            case "shape":
                return pad ? "RB" : "鼠标右键";
            case "drop":
                return pad ? "A" : "鼠标左键";
            case "skill":
                return pad ? "Y" : "Tab";
            default:
                return "";
        }
    }

    public static string Symbol(string action)
    {
        if (!Connected)
            return GameUtils.GetKeyDisplaySymbol(action);
        switch (action)
        {
            case "moveforward": return "↑";
            case "movebackward": return "↓";
            case "moveleft": return "←";
            case "moveright": return "→";
            case "shapeswitch":
            case "shapeswitchback":
                return "RB";
            case "fastdrop":
                return "A";
            case "lookup":
            case "lookdown":
                return "右摇杆";
            default:
                return "";
        }
    }

    public static bool HidesKeyRow(string action)
    {
        if (!Connected)
            return false;
        return action == "fastdrop_enter"
            || action == "shapeswitchback"
            || action == "roteleft"
            || action == "roteright"
            || action == "holdzoom";
    }

    static bool ticked;

    static void EnsureTick()
    {
        if (ticked)
            return;
        ticked = true;
        var go = new GameObject(nameof(PadInput));
        Object.DontDestroyOnLoad(go);
        go.hideFlags = HideFlags.HideAndDontSave;
        go.AddComponent<PadInputTick>();
    }

    static Vector2 ReadMove()
    {
        Gamepad pad = Pad;
        if (pad == null)
            return Vector2.zero;
        Vector2 stick = pad.leftStick.ReadValue();
        Vector2 dpad = pad.dpad.ReadValue();
        return dpad.sqrMagnitude > stick.sqrMagnitude ? dpad : stick;
    }

    static int AxisOf(Vector2 v)
    {
        if (v.sqrMagnitude < Dead * Dead)
            return 0;
        if (Mathf.Abs(v.x) > Mathf.Abs(v.y))
            return v.x > 0f ? 4 : 3;
        return v.y > 0f ? 1 : 2;
    }

    static int AxisId(string action)
    {
        switch (action)
        {
            case "moveforward": return 1;
            case "movebackward": return 2;
            case "moveleft": return 3;
            case "moveright": return 4;
            default: return 0;
        }
    }
}

class PadInputTick : MonoBehaviour
{
    void LateUpdate()
    {
        PadInput.EndFrame();
    }
}
