// 역할: compile-check용 빈 껍데기. 진짜 Input System과 GameInput 대신 끼워서 이름과 형태만 맞춘다.
namespace UnityEngine.InputSystem
{
    public class InputAction { public bool IsPressed(){return false;} public bool WasPressedThisFrame(){return false;} public T ReadValue<T>() where T: struct {return default(T);} }
    public class InputActionMap { public void Enable(){} public void Disable(){} }
}
namespace BrambleSong.Controls
{
    using UnityEngine.InputSystem;
    public static class GameInput
    {
        public static InputActionMap Gameplay, Ui;
        public static InputAction Move, Sneak, SwitchInstrument, Interact, Cheer, Pause, Navigate, Confirm, Cancel;
        public static InputAction[] Play;
        public static string PlayKeysLabel;
        public static string KeyLabel(InputAction a){return "";}
    }
}
