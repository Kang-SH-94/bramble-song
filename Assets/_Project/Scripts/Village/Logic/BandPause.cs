// 역할: 공연을 멈출지 정하는 규칙(일시정지 이유를 보고).
// 붙이는 곳: 없음 (엔진 없는 규칙 코드). BandConcert가 매 프레임 부른다(할당 없음).
// 왜: 일시정지되면 공연도 함께 멈춰야 한다(풀리면 BandResume이 박을 다시 세고 잇는다). 그런데 공연 테스트는 타이틀 위 메뉴 화면에서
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

        /// <summary>
        /// 이 까닭으로 멈출 때 공연 메뉴를 띄울지. 포커스를 잃은 것뿐이면 띄운다(돌아와서 바로 이어지면 손이 준비되지 않는다).
        /// 도움말 카드나 다른 메뉴가 이미 떠 있으면 그 위에 겹쳐 띄우지 않는다.
        /// </summary>
        public static bool OpensMenu(PauseReason active, PauseReason allowed)
        {
            return (active & ~allowed & ~PauseReason.FocusLost) == PauseReason.None;
        }
    }
}
