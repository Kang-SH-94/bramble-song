// 역할: "◀ 값 ▶"처럼 화살표가 든 메뉴 줄을 마우스로 눌렀을 때 어느 화살표를 눌렀는지 정하는 규칙.
// 붙이는 곳: 없음 (엔진 없는 규칙 코드). MenuDraw.ArrowClick이 글 너비를 재서 부른다. EditMode 테스트 ArrowClickRulesTests.
// 왜: 공연 테스트 곡 고르기에서 ◀를 눌러도 다음 곡으로 넘어갔다(줄 어디를 눌러도 +1). 화살표 자리를 재서 방향을 나눈다.
namespace BrambleSong.Logic
{
    public static class ArrowClickRules
    {
        /// <summary>화살표 글자 둘레로 더 받아 주는 너비(논리 픽셀). 화살표 글자가 작아 딱 맞게 누르기 어렵다.</summary>
        public const float Slop = 10f;

        /// <summary>
        /// 누른 x가 ◀ 근처면 -1, ▶ 근처면 +1, 둘 다 아니면 0(그 줄의 원래 동작).
        /// leftX·rightX는 각 화살표 글자의 가운데 x. 화살표가 없으면 float.NaN을 넘긴다.
        /// 화살표 밖(이름·값 글자)을 누르면 0이라, 값을 눌러 고르는 동작(곡 시작 등)은 그대로 남는다.
        /// </summary>
        public static int Direction(float clickX, float leftX, float rightX, float arrowWidth)
        {
            float reach = arrowWidth * 0.5f + Slop;
            if (!float.IsNaN(leftX) && clickX >= leftX - reach && clickX <= leftX + reach) return -1;
            if (!float.IsNaN(rightX) && clickX >= rightX - reach && clickX <= rightX + reach) return +1;
            return 0;
        }
    }
}
