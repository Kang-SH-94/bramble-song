// 역할: 공연(완성곡) 판정 시계를 실제로 울리는 음악 위치에 맞추는 규칙.
// 붙이는 곳: 없음 (엔진 없는 규칙 코드). BandConcert가 매 프레임 갈래 소리 위치와 박 시계를 넘긴다.
// 왜: 음악(갈래 다섯)은 공연 처음에 한 번 예약하고 끝까지 혼자 흐른다. 시작이 조금 늦거나 시계가 조금씩 벌어지면
//     노트·판정이 음악과 어긋나 "눈으로 보고 눌러야 맞는다"(12-16 공연 소감). 음악을 기준으로 삼아 박 시계를 끌어 맞춘다.
//     소리 위치 값은 소리 버퍼 단위로 계단처럼 오르므로 한 프레임 값으로 바로 옮기지 않고 평균을 낸 뒤 옮긴다.
namespace BrambleSong.Logic
{
    public sealed class BandMusicSync
    {
        /// <summary>이 값(초)보다 작게 어긋나면 그대로 둔다(버퍼 계단 흔들림).</summary>
        public const double Deadband = 0.008;
        /// <summary>평균을 낼 때 새 값의 몫(0~1). 작을수록 천천히, 고르게.</summary>
        public const double Smoothing = 0.15;
        /// <summary>시작 직후 이 시간(초) 동안은 재지 않는다(갈래가 막 시작해 위치가 아직 0 근처).</summary>
        public const double WarmUp = 0.3;
        /// <summary>이보다 크게 어긋나면 잘못 잰 값(일시 멈춤·끝난 갈래)이라 버린다.</summary>
        public const double MaxDrift = 0.5;

        private double average;
        private int samples;

        public void Reset()
        {
            average = 0;
            samples = 0;
        }

        /// <summary>
        /// 한 번 잰다. songSeconds = 박 시계가 말하는 곡 위치, musicSeconds = 음악이 실제로 있는 곡 위치(갈래 위치 ÷ 빠르기).
        /// 돌려주는 값만큼 박 시계 시작점(startClock)을 빼면(음수면 더하면) 박 시계가 음악을 따라간다. 옮길 것이 없으면 0.
        /// </summary>
        public double Measure(double songSeconds, double musicSeconds)
        {
            if (songSeconds < WarmUp) return 0;
            double drift = musicSeconds - songSeconds; // 양수: 음악이 앞서 있다
            if (drift > MaxDrift || drift < -MaxDrift) return 0;
            average = samples == 0 ? drift : average + (drift - average) * Smoothing;
            samples++;
            if (samples < 8) return 0; // 몇 번 재어 평균이 선 뒤에 옮긴다
            if (average < Deadband && average > -Deadband) return 0;
            double move = average;
            average = 0; // 옮긴 만큼은 맞춰졌으니 다시 잰다
            samples = 0;
            return move;
        }
    }
}
