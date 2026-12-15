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
    }
}
