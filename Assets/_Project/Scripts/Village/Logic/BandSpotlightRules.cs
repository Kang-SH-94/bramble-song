// 역할: 공연 중 "지금 차례인 라비"(왼쪽 큰 그림 창에 크게 보일 라비)를 고르는 규칙.
// 붙이는 곳: 없음 (엔진 없는 규칙 코드). BandStageWindows가 매 프레임 자리별 마지막 소리 시각을 넘겨 부른다. EditMode 테스트 BandSpotlightTests.
// 왜: 무대 라비가 왼쪽 위 작은 칸에만 있어 안 보였다(12-17 사용자). 승인된 시안: 오른쪽 무대 창(악단 전부) + 왼쪽 차례 큰 그림.
//     자리마다 최근에 몇 번 울렸는지를 "기세"로 모으고(시간이 지나면 반씩 줄어든다) 가장 큰 자리를 차례로 본다.
//     리듬은 박마다 울려서 그대로 세면 늘 리듬만 나오므로 파트마다 무게를 다르게 둔다(주선율이 가장 무겁다).
//     그림이 자주 바뀌면 눈이 피로하므로 한 번 바뀐 뒤 MinHoldSeconds 동안은 그대로 두고, 새 자리가 꽤 앞설 때만 바꾼다.
// 성능: 배열은 처음에 한 번 만들고, 매 프레임 계산만 한다(새 메모리 할당 없음, 작업 규칙 1번).
using System;

namespace BrambleSong.Logic
{
    public sealed class BandSpotlight
    {
        /// <summary>기세가 반으로 줄어드는 시간(초).</summary>
        public const double HalfLifeSeconds = 1.2;
        /// <summary>차례가 바뀐 뒤 다시 바뀌지 않는 최소 시간(초).</summary>
        public const double MinHoldSeconds = 2.0;
        /// <summary>새 자리의 기세가 지금 자리보다 이만큼 배 이상일 때만 바꾼다(엎치락뒤치락 막기).</summary>
        public const double SwitchRatio = 1.25;

        private readonly double[] energy = new double[BandRules.MaxSeats];
        private readonly double[] seen = new double[BandRules.MaxSeats];
        private double lastNow;
        private bool started;

        /// <summary>지금 차례인 자리(없으면 -1).</summary>
        public int Current { get; private set; }
        /// <summary>차례가 마지막으로 바뀐 곡 시각(초).</summary>
        public double ChangedAt { get; private set; }

        public BandSpotlight() { Reset(-1); }

        /// <summary>새 공연. first = 처음 보일 자리(보통 주선율 자리).</summary>
        public void Reset(int first)
        {
            Array.Clear(energy, 0, energy.Length);
            for (int i = 0; i < seen.Length; i++) seen[i] = double.NaN;
            Current = first;
            ChangedAt = double.NegativeInfinity;
            started = false;
        }

        /// <summary>파트 무게: 리듬은 박마다 울리니 가볍게, 주선율은 무겁게.</summary>
        public static double WeightOf(BandPart part)
        {
            switch (part)
            {
                case BandPart.Rhythm: return 0.5;
                case BandPart.Bass: return 0.8;
                case BandPart.Harmony: return 1.0;
                case BandPart.Sparkle: return 1.1;
                default: return 1.6; // Melody
            }
        }

        /// <summary>처음 보일 자리: 주선율이 있으면 그 자리, 없으면 0.</summary>
        public static int FirstSeat(BandPart[] parts, int count)
        {
            if (count <= 0) return -1;
            for (int i = 0; i < count; i++) if (parts[i] == BandPart.Melody) return i;
            return 0;
        }

        /// <summary>
        /// 매 프레임 부른다. now = 곡 시각(초), lastSound[i] = i 자리가 마지막으로 소리 낸 곡 시각(BandConcert.SeatLastSound),
        /// parts[i] = 그 자리 파트, count = 자리 수. 바뀐 차례(Current)를 돌려준다.
        /// </summary>
        public int Update(double now, double[] lastSound, BandPart[] parts, int count)
        {
            if (count <= 0) { Current = -1; return Current; }
            if (count > energy.Length) count = energy.Length;
            if (Current < 0 || Current >= count) { Current = FirstSeat(parts, count); ChangedAt = now; }
            double dt = started ? now - lastNow : 0;
            started = true;
            lastNow = now;
            double decay = dt > 0 ? Math.Pow(0.5, dt / HalfLifeSeconds) : 1.0;
            int best = Current;
            for (int i = 0; i < count; i++)
            {
                energy[i] *= decay;
                double t = lastSound[i];
                // 새 소리: 시각이 바뀌었고 이미 울린 것(곡 시작 전 -100 같은 빈 값은 세지 않는다)
                if (t != seen[i] && t > -50 && t <= now + 0.05)
                {
                    if (!double.IsNaN(seen[i])) energy[i] += WeightOf(parts[i]);
                    seen[i] = t;
                }
                else if (double.IsNaN(seen[i])) seen[i] = t;
                if (energy[i] > energy[best]) best = i;
            }
            if (best != Current && now - ChangedAt >= MinHoldSeconds && energy[best] >= energy[Current] * SwitchRatio)
            {
                Current = best;
                ChangedAt = now;
            }
            return Current;
        }
    }
}
