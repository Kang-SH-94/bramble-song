// 역할: "소리 지연 보정" 값을 읽고 바꾸는 한 곳. 옵션 화면과 테스트 화면(공연·노래)이 같은 저장 값을 같은 방식으로 바꾼다.
// 붙이는 곳: 없음 (OptionsScreen, BandTestScreen, SongTestScreen이 부른다).
using BrambleSong.Localization;
using BrambleSong.Logic;
using BrambleSong.Settings;

namespace BrambleSong.UI
{
    public static class AudioOffsetPick
    {
        public static bool IsZero { get { return GameSettings.Data.AudioOffsetMs == 0; } }

        /// <summary>화면에 적는 값("+10 ms"). 새 글자를 만드니 값이 바뀔 때만 부른다.</summary>
        public static string ValueText() { return Loc.Format("options.audio_offset.value", Signed(GameSettings.Data.AudioOffsetMs)); }

        public static string Signed(int ms) { return ms > 0 ? "+" + ms : ms.ToString(); }

        /// <summary>한 칸(5ms) 옮긴다. 끝값에 닿았으면 그대로 두고 false.</summary>
        public static bool Step(int direction)
        {
            return Set(SettingsRules.StepClamped(GameSettings.Data.AudioOffsetMs, SettingsRules.AudioOffsetStep, SettingsRules.AudioOffsetMin, SettingsRules.AudioOffsetMax, direction));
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
