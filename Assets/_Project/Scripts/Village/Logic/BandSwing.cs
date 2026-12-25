// 역할: 재즈처럼 박을 고르지 않게 나누는 곡(스윙)의 노트 시각을 실제 소리 자리로 옮긴다.
// 붙이는 곳: 없음 (엔진 없는 규칙 코드). 공연 악보(BandConcertChart)와 자리 불빛(StagePanel 미리 듣기, RanchJam)이 부른다.
// 왜: 악보와 난이도 고르기(BandChart)는 박을 반씩 나눈 고른 칸으로 셈한다. 스윙 곡은 뒷박이 박의 2/3 자리에 울려서
//     고른 칸 그대로 치게 하면 뒷박마다 0.12초쯤 일찍 누르게 된다. 셈은 고른 칸으로 하고 맨 끝에 시각만 옮긴다.
// 옮기는 법: 한 박 = 2칸. 앞 칸은 박의 swing만큼, 뒤 칸은 나머지만큼 차지하게 늘이고 줄인다. 박 머리는 그대로다.
//     swing 2/3이면 칸 0.5 → 박의 1/3, 칸 1 → 박의 2/3(셋으로 나눈 자리와 같다).
using System;
using System.Collections.Generic;

namespace BrambleSong.Logic
{
    public static class BandSwing
    {
        /// <summary>고르게 나누는 보통 곡의 값.</summary>
        public const double Straight = 0.5;

        /// <summary>고른 칸 위치를 스윙 위치로 바꾼다. 순서는 바뀌지 않는다.</summary>
        public static double Map(double step, double swing)
        {
            double beat = Math.Floor(step / 2) * 2, inBeat = step - beat;
            return beat + (inBeat < 1 ? inBeat * 2 * swing : 2 * swing + (inBeat - 1) * (2 - 2 * swing));
        }

        /// <summary>8분 자리는 그대로 두고 16분 뒷칸만 옮긴다(벨벳 셔플처럼 16분이 살짝 끌리는 펑크). 한 칸의 앞 반은 swing만큼, 뒤 반은 나머지만큼 차지한다.</summary>
        public static double MapSixteenth(double step, double swing)
        {
            double head = Math.Floor(step), inside = step - head;
            return head + (inside < 0.5 ? inside * 2 * swing : swing + (inside - 0.5) * (2 - 2 * swing));
        }

        private static bool IsStraight(BandScore score)
        {
            return score == null || (score.Swing == Straight && score.SixteenthSwing == Straight && score.Tempo == null);
        }

        /// <summary>
        /// 악보의 칸이 실제로 울리는 자리(칸). 스윙을 먼저 옮기고, 빠르기가 흔들리는 곡이면 마디 시각 표로 한 번 더 옮긴다.
        /// 노트뿐 아니라 연습 구간의 처음·끝처럼 악보 칸으로 정한 자리도 모두 이 함수를 지나야 노트와 어긋나지 않는다.
        /// </summary>
        public static double Map(double step, BandScore score)
        {
            if (IsStraight(score)) return step;
            double at = score.SixteenthSwing != Straight ? MapSixteenth(step, score.SixteenthSwing) : Map(step, score.Swing);
            return score.Tempo != null ? score.Tempo.Map(at) : at;
        }

        /// <summary>치는 노트. 홀드는 머리와 끝을 따로 옮긴다.</summary>
        public static void Apply(BandScore score, List<BandChartNote> chart)
        {
            if (IsStraight(score)) return;
            for (int i = 0; i < chart.Count; i++)
            {
                var n = chart[i];
                double at = Map(n.Step, score);
                if (n.HoldSteps > 0) n.HoldSteps = Map(n.Step + n.HoldSteps, score) - at;
                n.Step = at;
                chart[i] = n;
            }
        }

        /// <summary>자리 불빛에 쓰는 음 목록.</summary>
        public static void Apply(BandScore score, List<BandNote> notes)
        {
            if (IsStraight(score)) return;
            for (int i = 0; i < notes.Count; i++)
            {
                var n = notes[i];
                double at = Map(n.Step, score);
                n.Length = Map(n.Step + n.Length, score) - at;
                n.Step = at;
                notes[i] = n;
            }
        }
    }
}
