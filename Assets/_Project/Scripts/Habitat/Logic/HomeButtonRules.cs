// 역할: 서식지 화면 오른쪽 아래 "마을로 가기" 버튼의 너비와 자리(엔진 없는 계산).
// 붙이는 곳: 없음. HomeButton과 HabitatScreen.DrawKeys가 부른다. 검사: HomeButtonRulesTests.
// 왜: 왼쪽 키 안내 줄이 언어·바꾼 키 이름·응원 칸에 따라 길어진다. 버튼 너비를 고정하면 긴 줄과 겹치거나 글이 잘린다.
namespace BrambleSong.Logic
{
    public static class HomeButtonRules
    {
        /// <summary>기능 스위치: 끄면 걷는 화면에는 버튼과 마을 키가 없고 지도에서만 간다 (작업 규칙 9번).</summary>
        public const bool Enabled = true;

        // 아래 길이는 모두 배율 1일 때의 칸 수다. 그릴 때 화면 배율을 곱한다.
        public const float Height = 24f;
        public const float IconSize = 16f;
        public const float BadgeSize = 16f;
        /// <summary>집 그림과 글, 글과 키 표 사이.</summary>
        public const float IconGap = 4f, BadgeGap = 7f;
        /// <summary>버튼 그림 양 끝의 못 장식을 글이 덮지 않게 비우는 너비.</summary>
        public const float EndPad = 23f;
        /// <summary>화면 오른쪽 끝, 왼쪽 키 안내와 벌리는 너비.</summary>
        public const float Margin = 8f;

        /// <summary>키 이름이 길면("Backspace") 둥근 표가 옆으로 늘어난다. 한 글자면 동그라미.</summary>
        public static float BadgeWidth(float keyTextWidth, float scale)
        {
            float w = keyTextWidth + 6f * scale;
            return w > BadgeSize * scale ? w : BadgeSize * scale;
        }

        /// <summary>집 그림 + 글 + 키 표의 너비. 글 너비가 0이면 글 없이 집 그림과 키 표만.</summary>
        public static float ContentWidth(float labelWidth, float badgeWidth, float scale)
        {
            float label = labelWidth > 0f ? IconGap * scale + labelWidth : 0f;
            return IconSize * scale + label + BadgeGap * scale + badgeWidth;
        }

        public static float Width(float labelWidth, float badgeWidth, float scale)
        {
            return ContentWidth(labelWidth, badgeWidth, scale) + 2f * EndPad * scale;
        }

        /// <summary>키 안내가 끝난 자리(hintsRight)부터 화면 끝까지에 글까지 든 버튼이 들어가는지. 아니면 글을 빼고 그린다.</summary>
        public static bool LabelFits(float hintsRight, float areaRight, float fullWidth, float scale)
        {
            return areaRight - Margin * scale - fullWidth >= hintsRight;
        }
    }
}
