// 역할: 게임이 켜질 때 핵심 놀이 화면(OnGUI의 Hud)에 번역표와 글꼴을 꽂고, 언어가 바뀌면 글꼴도 바꾼다.
// 붙이는 곳: 없음. Play를 누르면 스스로 돈다 (RuntimeInitializeOnLoadMethod).
using UnityEngine;

namespace BrambleSong.Localization
{
    public static class LocHookup
    {
        // 씬이 뜨기 전에 꽂아야 첫 화면부터 번역·글꼴이 맞는다.
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
        private static void Install()
        {
            Hud.Localizer = Loc.Get;
            Hud.CustomFont = LocFonts.Current;
            // Loc.ResetStatics가 Play마다 알림 목록을 비우므로 여기서 다시 등록한다 (BeforeSceneLoad는 SubsystemRegistration 뒤에 돈다).
            Loc.LanguageChanged += OnLanguageChanged;
        }

        private static void OnLanguageChanged()
        {
            Hud.CustomFont = LocFonts.Current;
        }
    }
}
