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

        /// <summary>일시정지 중에도 소리 시계를 흐르게 붙잡은 화면 수(리듬 테스트 화면, 소리 지연 보정).</summary>
        public int AudioClockHolds { get; private set; }

        /// <summary>
        /// AudioListener.pause를 켤지. 멈췄어도 소리 시계를 붙잡은 화면이 있으면 끈다.
        /// 왜: Unity는 AudioListener.pause 동안 dspTime을 멈춘다. 멈춘 시계에 예약한 박 소리는 제 시각을 못 지키고
        /// 예약 순간(0.25~0.5초 앞) 울려, 노래 테스트에서 소리가 화면·판정보다 0.2초 먼저 들렸다(달래기 로그 12-17).
        /// </summary>
        public bool ListenerPaused { get { return IsPaused && AudioClockHolds == 0; } }

        /// <summary>소리 시계를 붙잡는다(on) / 놓는다(off). 여는 쪽과 닫는 쪽이 짝을 맞춰 부른다. 0 밑으로는 안 내려간다.</summary>
        public void HoldAudioClock(bool on)
        {
            AudioClockHolds = System.Math.Max(0, AudioClockHolds + (on ? 1 : -1));
        }

        public void Clear()
        {
            Reasons = PauseReason.None;
            AudioClockHolds = 0;
        }
    }
}
