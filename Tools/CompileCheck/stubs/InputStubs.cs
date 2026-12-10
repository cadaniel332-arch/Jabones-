// Stubs mínimos SOLO para Tools/CompileCheck. No forman parte del proyecto Unity.
namespace UnityEngine.InputSystem.Controls
{
    public class ButtonControl { public bool isPressed => false; public bool wasPressedThisFrame => false; }
    public class KeyControl : ButtonControl { }
    public class Vector2Control { public Vector2 ReadValue() => default; }
}
namespace UnityEngine.InputSystem
{
    using UnityEngine.InputSystem.Controls;
    public class Keyboard
    {
        public static Keyboard current => null;
        public KeyControl aKey, dKey, sKey, wKey, leftArrowKey, rightArrowKey, upArrowKey, downArrowKey, leftShiftKey, spaceKey, cKey, leftCtrlKey, eKey, vKey, mKey, escapeKey;
    }
    public class Mouse { public static Mouse current => null; public ButtonControl rightButton; public Vector2Control delta, scroll; }
    public class Gamepad
    {
        public static Gamepad current => null;
        public Vector2Control leftStick, rightStick;
        public ButtonControl leftStickButton, rightStickButton, buttonSouth, buttonEast, buttonWest, selectButton, startButton;
    }
}
namespace UnityEngine.InputSystem.UI
{
    public class InputSystemUIInputModule : UnityEngine.EventSystems.BaseInputModule { public void AssignDefaultActions() { } }
}
