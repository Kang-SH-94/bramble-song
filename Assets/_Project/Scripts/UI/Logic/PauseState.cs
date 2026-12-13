// 역할: 게임을 멈추는 이유들을 모아 "지금 멈춰 있는지"를 정한다. 이유가 하나라도 남아 있으면 멈춰 있다.
// 붙이는 곳: 없음 (엔진 없는 규칙 코드). Unity 쪽 PauseService가 시간 멈추기·입력 끄기를 맡는다.
// 왜 이유를 따로 세나: 일시정지 메뉴를 연 채 창 포커스를 잃었다가 돌아와 "아무 키"를 누르면 메뉴는 그대로 열려 있어야 한다.
//   참/거짓 하나로 두면 한쪽이 풀 때 다른 쪽 일시정지까지 같이 풀린다.
namespace BrambleSong.Logic
{
    /// <summary>멈춘 이유. 비트로 합쳐 쓴다. 숫자를 바꾸지 않고 끝에만 더한다.</summary>
    [System.Flags]
    public enum PauseReason
    {
        None = 0,
        Menu = 1,       // Esc 일시정지 메뉴, 옵션 화면
        FocusLost = 2,  // 다른 창을 눌렀다 (작업 규칙 2번)
        Title = 4,      // 타이틀 화면
        Tutorial = 8,   // 튜토리얼 설명 창
    }

    public sealed class PauseState
    {
        public PauseReason Reasons { get; private set; }

        public bool IsPaused { get { return Reasons != PauseReason.None; } }

        /// <summary>이유를 더하거나 뺀다. 상태가 바뀌었으면 true.</summary>
        public bool Set(PauseReason reason, bool on)
        {
            var before = Reasons;
            Reasons = on ? (Reasons | reason) : (Reasons & ~reason);
            return before != Reasons;
        }

        public bool Has(PauseReason reason)
        {
            return (Reasons & reason) != 0;
        }

        public void Clear()
        {
            Reasons = PauseReason.None;
        }
    }
}
