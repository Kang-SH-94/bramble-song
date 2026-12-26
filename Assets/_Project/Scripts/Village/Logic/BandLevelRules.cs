// 역할: 공연 악보의 객관적인 난이도를 1~10단계로 매긴다. 실제로 치게 될 노트를 재서 "1초에 치는 양"으로 바꾸고, 그 양을 단계 표에 견준다.
// 붙이는 곳: 없음 (엔진 없는 규칙 코드). 곡 고르기 창·무대 창·공연 테스트가 BandLevels를 거쳐 부른다. EditMode 테스트 BandLevelTests.
// 왜: 쉬움·보통·어려움·마스터는 곡 안에서만 견주는 말이라, 같은 "어려움"도 느린 곡과 빠른 곡이 1초 2개와 4.5개로 크게 다르다.
// 무엇을 재나: 1초 노트 수(곡 전체)와 가장 몰리는 10초가 거의 전부다. 사용자의 공연 기록 11판(노트 6,000개)에서
//     누름의 흔들림과 놓침은 1초 노트 수를 따라 뚜렷이 늘었고, 동시 누르기·박자 바뀜은 그만큼의 차이가 없었다. 그래서 나머지는 작은 덤으로만 센다.
// 곡 빠르기(BPM)는 따로 더하지 않는다: 빠른 곡은 1초 노트 수가 그만큼 늘어 이미 들어 있다. 따로 더하면 두 번 센다.
// 노트 속도(내려오는 빠르기)와 도전은 사람이 고르는 값이라 넣지 않는다.
using System;
using System.Collections.Generic;

namespace BrambleSong.Logic
{
    public static class BandLevelRules
    {
        public const int Min = 1, Max = 10;

        /// <summary>단계 경계. 치는 양이 Steps[i] 이상이면 i + 2단계. 한 단계마다 약 1.25배씩 는다.</summary>
        private static readonly double[] Steps = { 1.1, 1.5, 2.0, 2.6, 3.3, 4.2, 5.2, 6.4, 8.0 };

        /// <summary>곡 전체와 가장 몰리는 구간을 섞는 비율. 한 곳만 몰려도 거기서 놓치므로 절반 가까이 본다.</summary>
        private const double PeakShare = 0.4;
        /// <summary>몰리는 구간의 길이(초). 더 짧게 재면 노트 두세 개가 붙은 자리만으로 단계가 튄다.</summary>
        public const double PeakSeconds = 10;

        // 노트 하나에 얹는 덤(노트 1개 = 1).
        private const double SameLane = 0.25, HoldOver = 0.25, RhythmChange = 0.1;
        /// <summary>같은 길을 이보다 빨리 다시 치면 한 손가락 연타로 센다(초).</summary>
        private const double SameLaneSeconds = 0.35;
        /// <summary>앞뒤 간격이 이 배율 넘게 달라지면 박자가 바뀐 것으로 센다. 이보다 드문드문한 노트는 바뀌어도 어렵지 않다(초).</summary>
        private const double ChangeRatio = 1.25, ChangeWithinSeconds = 0.8;
        /// <summary>이 안에 있는 노트는 함께 누르는 것으로 본다(초).</summary>
        private const double Together = 0.02;

        /// <summary>오래 치면 지친다: 곡 길이가 두 배가 될 때마다 3%, 많아야 4%.</summary>
        private const double LengthStep = 0.03, LengthLimit = 0.04, LengthBase = 90;
        /// <summary>
        /// 키가 두 개 늘 때마다 15%. 쓰는 손가락이 늘어 같은 노트라도 어느 자리인지 읽기 어렵다(키 개수도 난이도라는 사용자 의견).
        /// 단계 하나의 폭이 25% 안팎이라 6키는 반 단계 남짓, 8키는 한 단계 넘게 오른다.
        /// </summary>
        private const double KeyStep = 0.15;

        /// <summary>치는 양을 1~10단계로.</summary>
        public static int LevelOf(double load)
        {
            int level = Min;
            for (int i = 0; i < Steps.Length; i++) if (load >= Steps[i]) level = i + 2;
            return level;
        }

        /// <summary>악보를 재서 "1초에 치는 양"을 돌려준다. chart는 칸 순서여야 한다(BandConcertChart가 만든 그대로).</summary>
        public static double LoadOf(IList<BandChartNote> chart, int keys, double stepSeconds)
        {
            int count = chart.Count;
            if (count < 2) return 0;
            var last = new double[keys];
            for (int i = 0; i < keys; i++) last[i] = double.MinValue;
            var weight = new double[count];
            double total = 0, window = 0, peak = 0, holdEnd = double.MinValue;
            double before = double.MinValue, gapBefore = 0; // 바로 앞 순간과, 그 순간까지의 간격
            for (int i = 0, from = 0; i < count; i++)
            {
                var n = chart[i];
                double at = n.Step * stepSeconds, w = 1;
                if (at - last[n.Lane] < SameLaneSeconds) w += SameLane;
                last[n.Lane] = at;
                if (at < holdEnd - Together) w += HoldOver;
                if (n.HoldSteps > 0) holdEnd = Math.Max(holdEnd, at + n.HoldSteps * stepSeconds);
                double gap = at - before;
                if (gap > Together)
                {
                    if (gapBefore > 0 && gap < ChangeWithinSeconds && gapBefore < ChangeWithinSeconds
                        && Math.Max(gap, gapBefore) > ChangeRatio * Math.Min(gap, gapBefore)) w += RhythmChange;
                    gapBefore = before > double.MinValue ? gap : 0;
                    before = at;
                }
                weight[i] = w;
                total += w;
                window += w;
                while (at - chart[from].Step * stepSeconds >= PeakSeconds) window -= weight[from++];
                peak = Math.Max(peak, window);
            }
            double seconds = Math.Max(PeakSeconds, (chart[count - 1].Step - chart[0].Step) * stepSeconds);
            double load = (1 - PeakShare) * total / seconds + PeakShare * peak / PeakSeconds;
            double length = LengthStep * Math.Log(seconds / LengthBase, 2);
            return load * (1 + Math.Max(-LengthLimit, Math.Min(LengthLimit, length))) * (1 + KeyStep * (keys - 4) / 2);
        }
    }
}
