// 역할: 시간이 흐르는 구역 이동의 "한 번 더 누르기" 확인 규칙(엔진 없는 계산).
// 붙이는 곳: 없음. HabitatController.ConfirmTravel이 부른다. 검사: ExitConfirmRulesTests.
// 왜: 출구 곁 덤불을 살피려던 E가 구역 이동이 되어 시간대를 잃었다(12-20 친구 테스트, 되돌릴 수 없는 일은 따로 확인).
namespace BrambleSong.Logic
{
    public static class ExitConfirmRules
    {
        /// <summary>기능 스위치: 끄면 예전처럼 E 한 번에 옮긴다 (작업 규칙 9번).</summary>
        public const bool Enabled = true;

        /// <summary>첫 E 뒤 두 번째 E를 받아 주는 시간(초). 너무 길면 한참 뒤 실수 E도 받아 버린다.</summary>
        public const float WindowSeconds = 3f;

        /// <summary>같은 길에서 정한 시간 안에 다시 눌렀으면 true(옮긴다). 첫 누름은 false(안내만).</summary>
        public static bool IsConfirmed(bool sameExit, float armedAt, float now)
        {
            return sameExit && now - armedAt >= 0f && now - armedAt <= WindowSeconds;
        }
    }
}
