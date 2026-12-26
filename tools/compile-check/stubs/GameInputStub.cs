// 역할: compile-check용 빈 껍데기. 진짜 Input System과 GameInput(Input/GameInput.cs) 대신 끼워서 이름과 형태만 맞춘다.
// GameInput에 공개 항목이 늘면 여기에도 같은 이름으로 더한다.
using System;
using System.Collections.Generic;

namespace UnityEngine.InputSystem
{
    public class InputAction
    {
        public bool IsPressed() { return false; }
        public bool WasPressedThisFrame() { return false; }
        public bool WasReleasedThisFrame() { return false; }
        public T ReadValue<T>() where T : struct { return default(T); }
        public void Enable() { }
        public void Disable() { }
        public string name;
    }
    public class InputActionMap { public void Enable() { } public void Disable() { } public bool enabled; }
    public class InputActionAsset { }
}

namespace BrambleSong.Controls
{
    using UnityEngine.InputSystem;

    public sealed class RebindSlot
    {
        public readonly InputAction Action;
        public readonly int BindingIndex;
        public readonly string LabelKey;
        public RebindSlot(InputAction action, int bindingIndex, string labelKey) { Action = action; BindingIndex = bindingIndex; LabelKey = labelKey; }
        public string EffectivePath { get { return ""; } }
    }

    public enum RebindEnd { Done = 0, Swapped = 1, Blocked = 2, Arrow = 3 }

    public static class GameInput
    {
        public static InputActionAsset Asset;
        public static InputActionMap Gameplay, Ui;
        public static InputAction Move, Sneak, SwitchInstrument, Interact, Cheer, CallSong, Instrument, Map, Party, Dex, Journal, Music, GoHome, Ranch, Stage, Cabin, Pause, Navigate, Confirm, Cancel, TabPrev, TabNext;
        public static InputAction[] Play;
        public static InputAction[] Rhythm;
        public const int RhythmKeyTotal = 8;
        public static readonly List<RebindSlot> RebindSlots = new List<RebindSlot>();
        public static event Action BindingsChanged;
        public static string PlayKeysLabel;
        public static string RhythmKeysLabel;
        public static bool IsRebinding;
        public static string KeyLabel(InputAction a) { return ""; }
        public static string MoveUpLabel, MoveDownLabel;
        public static void ReadUpDown(out int pressed, out int held) { pressed = held = 0; }
        public static bool MoveStarted { get { return false; } }
        public static void StartRebind(RebindSlot slot, Action<RebindEnd, string, RebindSlot> onDone) { }
        public static void ResetAllBindings() { BindingsChanged?.Invoke(); }
    }
}
