// 역할: 둥근 도장(공연·테이밍 결과의 등급) 한가운데에 글자를 놓으려고 글을 내릴 양을 정한다. 엔진 없는 계산만 둔다.
// 붙이는 곳: 없음 (ResultFx.StampLetter가 부른다).
// 왜: Unity의 가운데 맞춤은 글꼴의 줄 높이를 칸 가운데에 둔다. 영문 대문자는 줄 한가운데에 있지 않아서
//     그대로 그리면 도장 안에서 치우친다(등급이 위에 있다는 지적, 1440p에서 11픽셀 위).

namespace BrambleSong.Logic
{
    public static class RankStampRules
    {
        // 글꼴마다 (대문자 가운데 높이 - 줄 가운데 높이) / 글자 크기. 둥근 글꼴을 바꾸면 tools/fonts/check_fonts.py가 다시 재서 어긋나면 알린다.
        private const float LetterKo = 0.054f, LetterJa = -0.0125f, LetterZh = -0.0195f;
        // 중간에 그만둔 공연의 "-"는 대문자와 높이가 달라 따로 둔다.
        private const float DashKo = 0.1025f, DashJa = -0.0875f, DashZh = -0.1205f;

        /// <summary>글자 크기 1에 대해 글을 아래로 내릴 양(음수면 위로). 영어는 한국어 글꼴로 그린다(LocFonts와 같은 규칙).</summary>
        public static float DownPerSize(Language language, bool dash)
        {
            switch (language)
            {
                case Language.Japanese: return dash ? DashJa : LetterJa;
                case Language.ChineseSimplified: return dash ? DashZh : LetterZh;
                default: return dash ? DashKo : LetterKo;
            }
        }

        /// <summary>등급 글자 크기: SS·SSS도 도장 안에 들어가게 줄인다.</summary>
        public static int SizeFor(int letters) { return letters >= 3 ? 22 : letters == 2 ? 30 : 40; }
    }
}
