using UnityEngine.InputSystem;
using UnityEngine.InputSystem.LowLevel;

public static class InputSimulator
{
    public static void PressKey(Key key)
    {
        var keyboard = Keyboard.current;

        InputSystem.QueueStateEvent(
            keyboard,
            new KeyboardState(key)
        );
    }

    public static void ReleaseAll()
    {
        var keyboard = Keyboard.current;

        InputSystem.QueueStateEvent(
            keyboard,
            new KeyboardState()
        );
    }
}