// 역할: compile-check용 빈 껍데기. 진짜 Input System과 GameInput 대신 끼워서 이름과 형태만 맞춘다.
namespace UnityEngine.InputSystem.Controls
{
    public class ButtonControl { public bool isPressed; public bool wasPressedThisFrame; public bool wasReleasedThisFrame; }
    public class KeyControl : ButtonControl { }
    public class AnyKeyControl : ButtonControl { }
}
namespace UnityEngine.InputSystem
{
    using UnityEngine.InputSystem.Controls;
    public class Keyboard
    {
        public static Keyboard current;
        public AnyKeyControl anyKey;
        public KeyControl aKey, bKey, cKey, dKey, eKey, fKey, gKey, hKey, iKey, jKey, kKey, lKey, mKey, nKey, oKey, pKey, qKey, rKey, sKey, tKey, uKey, vKey, wKey, xKey, yKey, zKey;
        public KeyControl digit0Key, digit1Key, digit2Key, digit3Key, digit4Key, digit5Key, digit6Key, digit7Key, digit8Key, digit9Key;
        public KeyControl leftArrowKey, rightArrowKey, upArrowKey, downArrowKey, spaceKey, enterKey, escapeKey, tabKey, leftShiftKey, rightShiftKey, backspaceKey, numpadEnterKey;
        public KeyControl f1Key, f2Key, f3Key, f4Key, f5Key, f6Key, f7Key, f8Key, f9Key, f10Key, f11Key, f12Key;
        public KeyControl this[Key k] { get { return null; } }
    }
    public enum Key { None, Space, Enter }
    public class Mouse { public static Mouse current; public ButtonControl leftButton, rightButton; }
    public class Gamepad { public static Gamepad current; }
}
