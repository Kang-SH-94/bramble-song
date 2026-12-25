// 역할: 목동 머리 위 연주 기록(토막 칸·결과 줄)을 언제 보일지 정하는 규칙(엔진 없음).
// 어디에 쓰나: HabitatScreen.DrawPlayFeedback. 테스트 PlayFeedbackRulesTests.
namespace BrambleSong.Logic
{
    public static class PlayFeedbackRules
    {
        /// <summary>
        /// 기능 스위치: 켜면 악기를 넣는 순간 머리 위 기록을 바로 지운다.
        /// 4초 동안 흐려지며 남으면 뒤에 뜨는 안내 말풍선("[E] 덤불 살피기" 등)과 겹쳤다(사용자 지적).
        /// </summary>
        public static readonly bool HideWhenLowered = true;

        /// <summary>머리 위 연주 기록을 그릴지. 악기를 든 동안만(스위치를 끄면 예전처럼 넣은 뒤에도 흐려지며 남는다).</summary>
        public static bool Visible(bool instrumentRaised)
        {
            return instrumentRaised || !HideWhenLowered;
        }

        /// <summary>
        /// 위 가운데에 붙는 칸(노래하는 돌 가락 칸)의 위 끝. 튜토리얼 안내 상자가 떠 있으면 그 아래로 비킨다
        /// (Shift 살금살금 안내가 돌 가락 칸을 덮은 버그). hintBottom이 0 이하면 안내가 없는 것.
        /// </summary>
        public static float TopGuideY(float wantedTop, float hintBottom, float gap)
        {
            return hintBottom > 0 && hintBottom + gap > wantedTop ? hintBottom + gap : wantedTop;
        }

        /// <summary>
        /// 위 가운데 칸이 왼쪽 위에서 이어지는 칸(목동 레벨 칸)에 가로로 걸리면 그 아래로 비킨다. 21:9처럼 옆으로 넓어 안 걸리면 그대로 둔다.
        /// 16:9에서 따라 부르기 칸이 레벨 칸의 막대를 덮던 버그. chipBottom이 0 이하면 레벨 칸이 없는 것.
        /// </summary>
        public static float BelowTopLeftChip(float top, float boxLeft, float chipRight, float chipBottom, float gap)
        {
            return chipBottom > 0 && boxLeft < chipRight + gap && top < chipBottom + gap ? chipBottom + gap : top;
        }
    }
}
