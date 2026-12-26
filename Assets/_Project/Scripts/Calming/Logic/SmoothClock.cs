// 역할: 소리 버퍼 단위로 계단처럼 오르는 소리 시계(dspTime)를 매 프레임 고르게 흐르는 시계로 바꾼다.
// 붙이는 곳: 없음 (엔진 없는 규칙 코드). CalmSound.JudgeNow가 StallProofClock 값을 넘긴다.
// 왜: dspTime은 버퍼(이 게임은 256칸 = 5.3ms)마다 한 번씩만 바뀐다. 60프레임에서는 티가 안 나지만,
//     165프레임에서는 일곱 장에 한 장쯤 노트가 두 배로 움직이고, 240부터는 다섯 장에 한 장이 멈춰 있었다.
//     실제 시간은 고르게 흐르므로 실제 시간을 따라가되, 소리 시계와의 차이는 천천히 평균을 내어 맞춘다.
//     평균에 맞추므로 전보다 빨라지거나 늦어지지 않는다(이미 맞춰 둔 소리 지연 보정이 그대로 맞는다).
namespace BrambleSong.Logic
{
    public sealed class SmoothClock
    {
        /// <summary>소리 시계와의 차이를 따라가는 데 걸리는 시간(초). 버퍼 계단은 지우고 두 시계가 천천히 벌어지는 것은 따라간다.</summary>
        public const double FollowSeconds = 0.5;
        /// <summary>이보다 크게 벌어지면 계단이 아니라 시계가 건너뛴 것(멈춤에서 돌아옴, 소리 장치 바뀜)이라 바로 맞춘다.
        /// 흔한 큰 버퍼(1024칸 = 21ms, 두 번 몰아 섞으면 43ms)보다 넉넉히 크다.</summary>
        public const double JumpSeconds = 0.06;

        private bool started;
        private double offset; // 소리 시계 - 실제 시간
        private double lastReal;
        private double lastResult;

        /// <summary>stepped = 계단처럼 오르는 소리 시계, real = 실제 흐른 시간(둘 다 초). 한 프레임에 여러 번 불러도 된다.</summary>
        public double Sample(double stepped, double real)
        {
            double gap = stepped - real - offset;
            if (!started || gap > JumpSeconds || gap < -JumpSeconds)
            {
                offset = stepped - real;
                if (!started) lastResult = stepped;
                started = true;
            }
            else
            {
                double dt = real - lastReal;
                if (dt > 0) offset += gap * (1 - System.Math.Exp(-dt / FollowSeconds));
            }
            lastReal = real;
            double t = real + offset;
            // 거꾸로 가지 않게 한다(판정·노트 위치가 뒤로 튀면 안 된다).
            if (t < lastResult) t = lastResult;
            lastResult = t;
            return t;
        }
    }
}
