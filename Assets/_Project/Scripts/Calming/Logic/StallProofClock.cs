// 역할: 소리 장치 시계(dspTime)가 멈춰도 달래기 판정 시계가 계속 흐르게 하는 시계.
// 붙이는 곳: 없음 (엔진 없는 규칙 코드). Unity 쪽 CalmClock이 매 프레임 Sample을 부른다.
// 왜 필요한가: 에디터에서 소리 장치가 바뀌거나(이어폰 꽂기 등) 소리 섞는 스레드가 멈추면 dspTime이 한 값에 멈춘다.
// 그러면 준비 숫자도 노트도 안 나오고 키를 눌러도 아무 일이 없어 게임이 멈춘 것처럼 보인다(노래 테스트에서 실제로 남).
// 평소에는 dspTime을 그대로 쓰고(소리와 판정이 맞아야 하므로), 멈춘 동안에만 실제 시간만큼 앞으로 민다.
namespace BrambleSong.Logic
{
    public sealed class StallProofClock
    {
        /// <summary>dspTime이 이만큼(초) 실제 시간 동안 안 바뀌면 멈춘 것으로 본다.
        /// 평소 dspTime은 소리 버퍼 단위(약 0.02~0.05초)로 계단처럼 오르므로 그보다 넉넉히 길게 잡는다.</summary>
        public const double StallSeconds = 0.25;

        private bool started;
        private double lastDsp;
        private double lastDspChangeReal;
        private double lastReal;
        private double lastResult;

        /// <summary>dsp 시각에 더해 주는 값(멈춘 동안 쌓인 시간). 소리를 예약할 때는 이만큼 빼서 dsp 시각으로 바꾼다.</summary>
        public double Offset { get; private set; }

        /// <summary>지금 판정 시각. dsp = 소리 장치 시계, real = 실제 흐른 시간(초, 멈추지 않는 시계).</summary>
        public double Sample(double dsp, double real)
        {
            if (!started)
            {
                started = true;
                lastDsp = dsp;
                lastDspChangeReal = real;
                lastReal = real;
                lastResult = dsp;
                return dsp;
            }
            if (dsp != lastDsp)
            {
                lastDsp = dsp;
                lastDspChangeReal = real;
            }
            else if (real - lastDspChangeReal > StallSeconds)
            {
                // 멈춘 동안 흐른 실제 시간만큼 앞으로 민다.
                Offset += real - System.Math.Max(lastReal, lastDspChangeReal + StallSeconds);
            }
            lastReal = real;
            double t = dsp + Offset;
            // 거꾸로 가지 않게 한다(판정·노트 위치가 뒤로 튀면 안 된다).
            if (t < lastResult) t = lastResult;
            lastResult = t;
            return t;
        }

        /// <summary>판정 시각을 소리 장치 시각으로 바꾼다(소리 예약용).</summary>
        public double ToDsp(double t)
        {
            return t - Offset;
        }
    }
}
