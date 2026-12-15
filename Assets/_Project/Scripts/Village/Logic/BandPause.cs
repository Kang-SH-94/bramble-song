// 역할: 공연을 멈출지 정하는 규칙(일시정지 이유를 보고).
// 붙이는 곳: 없음 (엔진 없는 규칙 코드). BandConcert가 매 프레임 부른다(할당 없음).
// 왜: 공연은 박에 맞춰 예약한 소리를 중간부터 이을 수 없어 일시정지되면 멈춘다. 그런데 공연 테스트는 타이틀 위 메뉴 화면에서
//     돌아서, 늘 "타이틀·메뉴" 이유로 일시정지 상태다. 모든 일시정지에 멈추면 시작하자마자 "연습을 멈췄어요"가 떴다(사용자 테스트).
//     그래서 공연을 띄운 화면이 스스로 건 이유(allowed)는 빼고 본다. 창 포커스 잃음은 언제나 멈춘다.

namespace BrambleSong.Logic
{
    public static class BandPause
    {
        public static bool ShouldStop(PauseReason active, PauseReason allowed)
        {
            if ((active & PauseReason.FocusLost) != 0) return true;
            return (active & ~allowed) != PauseReason.None;
        }
    }
}
