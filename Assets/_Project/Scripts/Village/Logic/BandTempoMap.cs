// 역할: 빠르기가 조금씩 흔들리는 녹음 곡(느린 노래)의 "마디마다 시작하는 시각" 표. 고른 칸을 실제 노래의 시각으로 옮긴다.
// 붙이는 곳: 없음 (엔진 없는 규칙 코드). BandScore.Tempo에 넣어 두면 BandSwing이 노트를, BandConcert가 박 표시를 옮길 때 쓴다.
// 왜: "부치지 못한 편지"는 사람이 부르듯 마디마다 1.7~2.2초로 길이가 다르다. 한 빠르기로 악보를 맞추면 노트가 노래와 어긋나고,
//     소리를 늘여 맞추면 노래가 상한다(노래의 빠르기는 바꾸지 않는다는 결정). 그래서 소리는 그대로 두고 노트가 노래를 따라간다.
// 셈: 공연 코드는 모두 "칸 × 고른 칸 길이 = 초"로 계산한다. 그래서 여기서도 초를 고른 칸 수로 돌려준다(다른 코드를 바꾸지 않아도 된다).
using System;

namespace BrambleSong.Logic
{
    public sealed class BandTempoMap
    {
        // barSeconds[i] = i번째 마디의 첫 박이 울리는 시각(초). 마지막 값은 마지막 마디가 끝나는 시각이라 마디 수보다 하나 많다.
        private readonly double[] barSeconds;

        public BandTempoMap(double[] barSeconds)
        {
            this.barSeconds = barSeconds;
            StepSeconds = (barSeconds[barSeconds.Length - 1] - barSeconds[0]) / (Bars * BandSongBook.StepsPerBar);
        }

        public int Bars { get { return barSeconds.Length - 1; } }

        /// <summary>곡 전체를 평균 낸 한 칸(8분음표) 길이(초).</summary>
        public double StepSeconds { get; private set; }

        /// <summary>곡 표에 적을 평균 빠르기.</summary>
        public double AverageBpm { get { return 60.0 / (StepSeconds * BandSongBook.StepsPerBeat); } }

        /// <summary>악보의 칸이 실제로 울리는 시각(초). 마디 안은 고르게 나누고, 곡 밖은 끝 마디의 빠르기로 잇는다.</summary>
        public double SecondsAt(double step)
        {
            double bar = step / BandSongBook.StepsPerBar;
            int i = Math.Max(0, Math.Min(Bars - 1, (int)Math.Floor(bar)));
            return barSeconds[i] + (bar - i) * (barSeconds[i + 1] - barSeconds[i]);
        }

        /// <summary>악보의 칸 → 공연 코드가 쓰는 칸(초 ÷ 평균 칸 길이). 순서는 바뀌지 않는다.</summary>
        public double Map(double step)
        {
            return SecondsAt(step) / StepSeconds;
        }

        /// <summary>곡 시각(초)이 몇 번째 박인지(소수 = 박 안의 자리). 박마다 숨 쉬는 표시가 노래와 함께 바뀌게 한다. 매 프레임 불러도 새 메모리를 쓰지 않는다.</summary>
        public double BeatAt(double seconds)
        {
            int low = 0, high = Bars - 1;
            while (low < high)
            {
                int mid = (low + high + 1) / 2;
                if (barSeconds[mid] <= seconds) low = mid;
                else high = mid - 1;
            }
            double bar = low + (seconds - barSeconds[low]) / (barSeconds[low + 1] - barSeconds[low]);
            return bar * BandSongBook.StepsPerBar / BandSongBook.StepsPerBeat;
        }
    }
}
