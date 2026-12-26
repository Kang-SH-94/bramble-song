// 역할: "소리 지연 보정" 값을 읽고 바꾸는 한 곳. 옵션 화면과 테스트 화면(공연·노래)이 같은 저장 값을 같은 방식으로 바꾼다.
// 붙이는 곳: 없음 (OptionsScreen, BandTestScreen, SongTestScreen이 부른다).
using BrambleSong.Localization;
using BrambleSong.Logic;
using BrambleSong.Settings;
using Unity.Scripting.LifecycleManagement;
using UnityEngine;
using UnityEngine.InputSystem;

namespace BrambleSong.UI
{
    public static class AudioOffsetPick
    {
        public static bool IsZero { get { return GameSettings.Data.AudioOffsetMs == 0; } }

        /// <summary>화면에 적는 값("+10 ms"). 새 글자를 만드니 값이 바뀔 때만 부른다.</summary>
        public static string ValueText() { return Loc.Format("options.audio_offset.value", Signed(GameSettings.Data.AudioOffsetMs)); }

        public static string Signed(int ms) { return ms > 0 ? "+" + ms : ms.ToString(); }

        private const double RepeatDelay = 0.35, RepeatEvery = 0.09; // 키를 꾹 눌렀을 때(MenuScreen)와 같은 빠르기

        [NoAutoStaticsCleanup] // 빠른 Play(도메인 다시 읽기 끔): 이 클래스의 ResetStatics가 Play마다 직접 되돌린다
        private static HoldStepRules hold = new HoldStepRules();
        [NoAutoStaticsCleanup]
        private static int mouseDirection; // 마우스로 누르고 있는 화살표 쪽. 0 = 안 누름
        [NoAutoStaticsCleanup]
        private static double nextRepeatAt;

        // 빠른 Play(도메인 다시 읽기 끔)라 정적 값이 지난 Play에서 남는다. Play마다 맨 먼저(씬보다 앞) 비운다.
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void ResetStatics()
        {
            hold = new HoldStepRules();
            mouseDirection = 0;
            nextRepeatAt = 0;
        }

        /// <summary>한 칸(1ms) 옮긴다. 꾹 누르고 있으면 크게 옮긴다(HoldStepRules). 끝값에 닿았으면 그대로 두고 false.</summary>
        public static bool Step(int direction)
        {
            double now = Time.realtimeSinceStartupAsDouble;
            if (MouseHeld) { mouseDirection = direction; nextRepeatAt = now + RepeatDelay; }
            return Move(now, direction);
        }

        /// <summary>마우스로 화살표를 누르고 있는 동안 이어서 옮긴다. 이 값을 바꾸는 화면이 Tick마다 부른다(메뉴는 마우스를 누른 순간만 알려 준다).</summary>
        public static void TickMouseHold()
        {
            if (mouseDirection == 0) return;
            if (!MouseHeld) { mouseDirection = 0; return; }
            double now = Time.realtimeSinceStartupAsDouble;
            if (now < nextRepeatAt) return;
            nextRepeatAt = now + RepeatEvery;
            Move(now, mouseDirection);
        }

        private static bool MouseHeld { get { var m = Mouse.current; return m != null && m.leftButton.isPressed; } }

        private static bool Move(double now, int direction)
        {
            int size = SettingsRules.AudioOffsetStep * hold.NextSize(now, direction);
            return Set(SettingsRules.StepClamped(GameSettings.Data.AudioOffsetMs, size, SettingsRules.AudioOffsetMin, SettingsRules.AudioOffsetMax, direction));
        }

        public static bool Zero() { return Set(0); }

        private static bool Set(int ms)
        {
            if (ms == GameSettings.Data.AudioOffsetMs) return false;
            GameSettings.Data.AudioOffsetMs = ms;
            GameSettings.Commit();
            return true;
        }
    }
}
