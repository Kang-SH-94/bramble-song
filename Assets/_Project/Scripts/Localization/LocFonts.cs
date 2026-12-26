// 역할: 지금 언어에 맞는 본문 글꼴(고운돋움·M PLUS Rounded·Noto Sans SC)을 골라 준다. 한국어·영어는 ko, 일본어는 ja, 중국어는 zh 글꼴.
// 붙이는 곳: 없음 (정적 도구). 글꼴 파일은 Localization/Resources/Fonts 에 있고 tools/fonts/build_fonts.py가 만든다.
// 언어마다 글꼴을 따로 두는 이유: 같은 한자라도 나라마다 모양이 달라서(한·중·일 자형), 그 언어 모양으로 보여야 자연스럽다.
using BrambleSong.Logic;
using UnityEngine;
using UnityEngine.UIElements;
using Unity.Scripting.LifecycleManagement;

namespace BrambleSong.Localization
{
    public static class LocFonts
    {
        /// <summary>본문 한 줄의 글자 크기(논리 픽셀). 모든 칸이 이 크기에 맞춰져 있다.</summary>
        public const int PixelGrid = 12;

        [NoAutoStaticsCleanup] // 빠른 Play(도메인 다시 읽기 끔): 이 클래스의 ResetStatics가 Play마다 직접 되돌린다
        private static readonly Font[] cache = new Font[3];
        [NoAutoStaticsCleanup] // 빠른 Play(도메인 다시 읽기 끔): 이 클래스의 ResetStatics가 Play마다 직접 되돌린다
        private static readonly Font[] roundCache = new Font[3];
        [NoAutoStaticsCleanup] // 빠른 Play(도메인 다시 읽기 끔): 이 클래스의 ResetStatics가 Play마다 직접 되돌린다
        private static readonly Font[] titleCache = new Font[3];

        [NoAutoStaticsCleanup] // 빠른 Play(도메인 다시 읽기 끔): 이 클래스의 ResetStatics가 Play마다 직접 되돌린다
        private static RoundFontTable roundTable;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void ResetStatics()
        {
            for (int i = 0; i < cache.Length; i++) cache[i] = null;
            for (int i = 0; i < roundCache.Length; i++) roundCache[i] = null;
            for (int i = 0; i < titleCache.Length; i++) titleCache[i] = null;
            roundTable = null;
        }

        private static int SlotFor(Language language)
        {
            switch (language)
            {
                case Language.Japanese: return 1;
                case Language.ChineseSimplified: return 2;
                default: return 0; // 한국어, 영어 (ko 글꼴에 영문이 들어 있다)
            }
        }

        private static readonly string[] fileNames = { "Fonts/BodyFont-ko", "Fonts/BodyFont-ja", "Fonts/BodyFont-zh" };

        /// <summary>그 언어의 글꼴. 처음 부를 때 한 번 불러오고 다시 쓴다.</summary>
        public static Font For(Language language)
        {
            int slot = SlotFor(language);
            if (cache[slot] == null)
            {
                cache[slot] = Resources.Load<Font>(fileNames[slot]);
                if (cache[slot] == null) Debug.LogError("글꼴을 찾지 못함: Resources/" + fileNames[slot]);
            }
            return cache[slot];
        }

        public static Font Current { get { return For(Loc.Current); } }

        private static readonly string[] roundFileNames = { "Fonts/RoundFont-ko", "Fonts/RoundFont-ja", "Fonts/RoundFont-zh" };

        /// <summary>
        /// 둥근 글꼴(타이틀 로고와 같은 Jua·M PLUS Rounded·ZCOOL KuaiLe). 결과 창 제목·숫자·라비 이름처럼 큰 글에만 쓴다.
        /// 쓰는 글자만 남긴 글꼴이라(tools/fonts/build_round_fonts.py) 다른 글에는 쓰지 않는다. 없으면 null(부르는 쪽이 픽셀 글꼴로).
        /// </summary>
        public static Font RoundFor(Language language)
        {
            int slot = SlotFor(language);
            if (roundCache[slot] == null) roundCache[slot] = Resources.Load<Font>(roundFileNames[slot]);
            return roundCache[slot];
        }

        public static Font RoundCurrent { get { return RoundFor(Loc.Current); } }

        /// <summary>지금 언어의 둥근 글꼴로 그 글을 한 글자도 빠짐없이 그릴 수 있는지. 글자 표로 본다(까닭은 RoundFontTable).</summary>
        public static bool CanRound(string text)
        {
            if (roundTable == null)
            {
                var file = Resources.Load<TextAsset>("Fonts/RoundFontChars");
                if (file == null) Debug.LogError("둥근 글꼴 글자 표를 찾지 못함: Resources/Fonts/RoundFontChars");
                roundTable = RoundFontTable.Parse(file != null ? file.text : null);
            }
            return RoundCurrent != null && roundTable.Covers(SlotFor(Loc.Current), text);
        }

        private static readonly string[] titleFileNames = { "Fonts/TitleFont-ko", "Fonts/TitleFont-ja", "Fonts/TitleFont-zh" };

        /// <summary>메인 화면 메뉴 글꼴(로고와 같은 명조). 메뉴 글자만 남긴 글꼴이라(tools/fonts/build_title_fonts.py) 다른 글에는 쓰지 않는다. 없으면 본문 글꼴.</summary>
        public static Font TitleCurrent
        {
            get
            {
                int slot = SlotFor(Loc.Current);
                if (titleCache[slot] == null) titleCache[slot] = Resources.Load<Font>(titleFileNames[slot]);
                return titleCache[slot] != null ? titleCache[slot] : Current;
            }
        }

        /// <summary>UI Toolkit 화면에 쓰는 글꼴 지정값.</summary>
        public static StyleFontDefinition DefinitionFor(Language language)
        {
            return new StyleFontDefinition(FontDefinition.FromFont(For(language)));
        }

        /// <summary>논리 크기 단계(1 = 12, 2 = 24 ...)에 화면 배율을 곱한 글자 크기. 소수 배율도 받는다.</summary>
        public static int SizeFor(float scale)
        {
            return Mathf.Max(8, Mathf.RoundToInt(PixelGrid * scale));
        }
    }
}
