// 역할: 게임 어디서나 번역표 글자를 키로 꺼내 쓰는 창구. 예: label.text = Loc.Get("menu.options");
// 붙이는 곳: 없음 (정적 클래스). 번역표는 Localization/Resources/Strings.txt 하나이고, 처음 부를 때 한 번만 읽는다.
// 언어가 바뀌면 LanguageChanged가 울리고, 화면 글자를 가진 UI는 이 알림을 받아 글자를 다시 넣는다.
using System;
using BrambleSong.Logic;
using UnityEngine;
using Unity.Scripting.LifecycleManagement;

namespace BrambleSong.Localization
{
    public static class Loc
    {
        private const string TableResourcePath = "Strings";

        [NoAutoStaticsCleanup] // 빠른 Play(도메인 다시 읽기 끔): 이 클래스의 ResetStatics가 Play마다 직접 되돌린다
        private static LocalizationTable table;
        [NoAutoStaticsCleanup] // 빠른 Play(도메인 다시 읽기 끔): 이 클래스의 ResetStatics가 Play마다 직접 되돌린다
        private static Language current = Language.Korean;
        [NoAutoStaticsCleanup] // 빠른 Play(도메인 다시 읽기 끔): 이 클래스의 ResetStatics가 Play마다 직접 되돌린다
        private static bool languageChosen;

        /// <summary>언어가 바뀐 뒤 울린다. 받는 곳: 메뉴·옵션·HUD 화면(글자를 다시 넣는다), LocFonts(글꼴 바꾸기).</summary>
        [NoAutoStaticsCleanup] // 빠른 Play(도메인 다시 읽기 끔): 이 클래스의 ResetStatics가 Play마다 직접 되돌린다
        public static event Action LanguageChanged;

        public static Language Current
        {
            get
            {
                if (!languageChosen) { current = DetectSystemLanguage(); languageChosen = true; }
                return current;
            }
        }

        // 도메인 다시 불러오기를 끈 에디터 설정(Enter Play Mode Options)에서도 지난 Play의 값이 남지 않게 비운다.
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void ResetStatics()
        {
            table = null;
            languageChosen = false;
            LanguageChanged = null;
        }

        public static LocalizationTable Table
        {
            get
            {
                if (table == null) Load();
                return table;
            }
        }

        private static void Load()
        {
            var asset = Resources.Load<TextAsset>(TableResourcePath);
            table = LocalizationTable.Parse(asset != null ? asset.text : string.Empty);
            if (asset == null) Debug.LogError("번역표를 찾지 못함: Resources/" + TableResourcePath);
#if UNITY_EDITOR
            // 자동 검사가 막지만, 에디터에서 표를 고친 직후에도 바로 알 수 있게 문제를 알린다.
            foreach (string error in table.Errors) Debug.LogError("번역표: " + error);
#endif
            if (asset != null) Resources.UnloadAsset(asset); // 글은 표에 옮겨 담았으니 원본 글 자산은 내린다 (메모리 절약)
        }

        public static void SetLanguage(Language language)
        {
            bool changed = !languageChosen || current != language;
            current = language;
            languageChosen = true;
            if (changed && LanguageChanged != null) LanguageChanged();
        }

        /// <summary>키의 글자. 한 번 받은 글자를 UI에 넣어 두고, 매 프레임 부르지 않는다.</summary>
        public static string Get(string key)
        {
            return Table.Get(key, Current);
        }

        /// <summary>{0} 자리에 값을 넣은 글자. 새 문자열을 만드므로 값이 바뀔 때만 부른다.</summary>
        public static string Format(string key, params object[] args)
        {
            return KoreanParticles.Resolve(Table.Format(key, Current, args));
        }

        /// <summary>다른 언어의 글자 (언어 고르기 목록에서 각 언어 이름을 그 언어로 보여 줄 때).</summary>
        public static string GetIn(string key, Language language)
        {
            return Table.Get(key, language);
        }

        /// <summary>처음 켰을 때 컴퓨터 언어를 따른다. 지원하지 않는 언어면 영어.</summary>
        public static Language DetectSystemLanguage()
        {
            switch (Application.systemLanguage)
            {
                case SystemLanguage.Korean: return Language.Korean;
                case SystemLanguage.Japanese: return Language.Japanese;
                case SystemLanguage.Chinese:
                case SystemLanguage.ChineseSimplified:
                case SystemLanguage.ChineseTraditional: return Language.ChineseSimplified;
                default: return Language.English;
            }
        }
    }
}
