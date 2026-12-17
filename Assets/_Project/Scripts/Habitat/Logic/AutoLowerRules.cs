// 역할: 서식지에서 분 토막에 아무것도 답하지 않으면 악기를 저절로 넣을지 정하는 규칙(엔진 없음).
// 어디에 쓰나: HabitatController.OnPhrase가 토막마다 부른다. 테스트 AutoLowerRulesTests.
namespace BrambleSong.Logic
{
    public static class AutoLowerRules
    {
        /// <summary>기능 스위치: 끄면 예전처럼 악기를 든 채 "답할 것이 없어요" 줄만 띄운다.</summary>
        public static readonly bool Enabled = true;

        /// <summary>
        /// 토막을 불었는데 얻을 것이 없으면(사용자 요청) 악기를 넣는다. 단, 다음 경우는 넣지 않는다:
        /// 동료와 합주 중, 노래하는 돌·무리 같은 사건이 토막을 받음, 결과 줄이 하나라도 나옴(무언가 답함),
        /// 아는 곡을 맞춰 가는 중(첫 토막에 넣으면 곡을 끝까지 못 분다), 숨은 라비 덤불 앞.
        /// </summary>
        public static bool ShouldLower(bool duet, bool eventHandled, bool anyResult, bool songInProgress, bool hiddenTargetNear)
        {
            if (!Enabled) return false;
            return !duet && !eventHandled && !anyResult && !songInProgress && !hiddenTargetNear;
        }

        /// <summary>토막 소리가 다 끝난 뒤 넣는다(소리가 중간에 끊기지 않게). 토막 길이에 더하는 여유(초).</summary>
        public const double LowerAfterPhrasePadding = 0.2;

        /// <summary>
        /// 노래하는 돌처럼 한 번 끝나는 놀이를 마친 뒤 악기를 넣기까지 더 기다리는 시간(초). 마지막 토막 소리 + 이만큼.
        /// "성공!" 줄을 읽을 틈을 준다. 예전엔 성공해도 악기를 든 채 남아 직접 넣어야 했다(사용자 지적).
        /// </summary>
        public const double LowerAfterEventDone = 1.6;
    }
}
