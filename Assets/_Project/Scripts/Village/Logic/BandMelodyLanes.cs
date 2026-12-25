// 역할: 노래를 따라 치는 노트의 길을 가락의 오르내림에 맞춰 고른다. 음이 오르면 오른쪽, 내리면 왼쪽, 같은 음은 같은 길.
// 붙이는 곳: 없음 (엔진 없는 규칙 코드). BandGuideChart(BandScore.FollowsMelody인 곡)와 BandPhraseChart(그 밖의 완성곡)가 부른다.
// 왜: 음 높이만 보고 노트를 하나씩 놓으면 길이 넷뿐이라 한두 음 움직임이 같은 길로 뭉개져, 가락과 손이 따로 놀았다("새벽별" 사용자 소감).
//     앞뒤를 함께 보고 가장 덜 어긋나는 길 차례를 고른다(노트마다 "길 × 이어 친 횟수"의 가장 싼 벌점만 남기며 나아간 뒤 되짚는다).
using System;
using System.Collections.Generic;

namespace BrambleSong.Logic
{
    public static class BandMelodyLanes
    {
        /// <summary>이보다 오래 쉬면 새 소절로 보고 앞 음과 높낮이를 견주지 않는다(초).</summary>
        public const double PhraseRestSeconds = 1.5;

        /// <summary>같은 음이라도 같은 길은 이만큼만 이어 친다. 더 이으면 한 손가락이 지친다.</summary>
        private const int MaxRun = 3;

        /// <summary>자리를 정할 때 음 높이를 견주는 앞뒤 노트 수.</summary>
        private const int PitchWindow = 8;

        /// <summary>소절 안 음 폭이 이보다 좁으면 이만큼으로 본다(반음). 한 음 차이가 양 끝 길로 벌어지지 않게.</summary>
        private const int MinPitchRange = 5;

        // 벌점. 클수록 피한다.
        private const double Forbidden = 1000, WrongWay = 7, Flattened = 4, SamePitchMoved = 1.5, FarFromPitch = 0.6, StepTooWide = 0.5, LeapTooSmall = 0.4, OffMelodyLane = 50;

        /// <summary>picked의 노트마다 놓을 길(0 = 맨 왼쪽).</summary>
        public static int[] Choose(IList<BandNote> arranged, List<int> picked, int keys, double stepSeconds)
        {
            // 가락끼리 먼저 정하고 악기 노트를 그 사이에 끼운다. 한 번에 정하면 가락 사이에 낀 북 하나 때문에 앞뒤 음의 오르내림이 끊긴다.
            var melody = new List<int>();
            foreach (int i in picked) if (arranged[i].Part == BandPart.Melody) melody.Add(i);
            if (melody.Count == picked.Count) return Solve(arranged, picked, keys, stepSeconds, null);
            var melodyLanes = Solve(arranged, melody, keys, stepSeconds, null);
            var fixedLanes = new int[picked.Count];
            for (int k = 0, m = 0; k < picked.Count; k++)
                fixedLanes[k] = arranged[picked[k]].Part == BandPart.Melody ? melodyLanes[m++] : -1;
            return Solve(arranged, picked, keys, stepSeconds, fixedLanes);
        }

        /// <summary>벌점이 가장 적은 길 차례. fixedLanes가 있으면 0 이상인 노트는 그 길에 둔다.</summary>
        private static int[] Solve(IList<BandNote> arranged, List<int> picked, int keys, double stepSeconds, int[] fixedLanes)
        {
            int count = picked.Count, states = keys * MaxRun; // 상태 = 길 × 이어 친 횟수(0부터)
            var lanes = new int[count];
            if (count == 0) return lanes;
            var from = new int[count, states];
            var cost = new double[states];
            var next = new double[states];
            for (int s = 0; s < states; s++) cost[s] = s % MaxRun == 0 ? PlaceCost(arranged, picked, 0, s / MaxRun, keys) + (fixedLanes != null && fixedLanes[0] >= 0 && fixedLanes[0] != s / MaxRun ? OffMelodyLane : 0) : double.MaxValue;
            for (int k = 1; k < count; k++)
            {
                for (int s = 0; s < states; s++) next[s] = double.MaxValue;
                for (int s = 0; s < states; s++)
                {
                    if (cost[s] == double.MaxValue) continue;
                    int prevLane = s / MaxRun, run = s % MaxRun;
                    for (int lane = 0; lane < keys; lane++)
                    {
                        if (lane == prevLane && run + 1 >= MaxRun) continue;
                        int to = lane * MaxRun + (lane == prevLane ? run + 1 : 0);
                        double c = cost[s] + PlaceCost(arranged, picked, k, lane, keys)
                            + (fixedLanes != null && fixedLanes[k] >= 0 && fixedLanes[k] != lane ? OffMelodyLane : 0)
                            + MoveCost(arranged[picked[k - 1]], arranged[picked[k]], prevLane, lane, stepSeconds);
                        if (c < next[to]) { next[to] = c; from[k, to] = s; }
                    }
                }
                var swap = cost; cost = next; next = swap;
            }
            int best = 0;
            for (int s = 1; s < states; s++) if (cost[s] < cost[best]) best = s;
            for (int k = count - 1; k >= 0; k--)
            {
                lanes[k] = best / MaxRun;
                best = from[k, best];
            }
            return lanes;
        }

        /// <summary>앞뒤 음의 높낮이로 본 제자리에서 얼마나 떨어졌는지.</summary>
        private static double PlaceCost(IList<BandNote> arranged, List<int> picked, int k, int lane, int keys)
        {
            var part = arranged[picked[k]].Part;
            if (part == BandPart.Rhythm) return lane * 0.2; // 북은 음이 없다. 왼쪽을 조금 좋아한다
            int midi = arranged[picked[k]].Midi, low = midi, high = midi;
            for (int j = Math.Max(0, k - PitchWindow); j <= Math.Min(picked.Count - 1, k + PitchWindow); j++)
            {
                if (arranged[picked[j]].Part != part) continue;
                low = Math.Min(low, arranged[picked[j]].Midi);
                high = Math.Max(high, arranged[picked[j]].Midi);
            }
            double range = Math.Max(MinPitchRange, high - low), middle = (low + high) / 2.0;
            double want = ((midi - middle) / range + 0.5) * (keys - 1);
            return Math.Abs(lane - want) * FarFromPitch;
        }

        /// <summary>앞 노트에서 이 노트로 갈 때, 음이 움직인 쪽과 손이 움직인 쪽이 얼마나 다른지.</summary>
        private static double MoveCost(BandNote before, BandNote now, int prevLane, int lane, double stepSeconds)
        {
            double wait = (now.Step - before.Step) * stepSeconds;
            // 같은 길을 너무 빠르게 이으면 한 손가락이 못 따라간다(BandChart.MinSameLaneSeconds).
            double c = lane == prevLane && wait < BandChart.MinSameLaneSeconds ? Forbidden : 0;
            if (before.Part != now.Part || now.Part == BandPart.Rhythm || wait > PhraseRestSeconds) return c;
            int pitch = now.Midi - before.Midi, move = lane - prevLane;
            if (pitch == 0) return c + Math.Abs(move) * SamePitchMoved;
            if (move == 0) return c + Flattened;
            if (pitch > 0 != move > 0) return c + WrongWay;
            int leap = Math.Abs(pitch), wide = Math.Abs(move);
            if (leap <= 2) return c + (wide - 1) * StepTooWide;
            return c + (leap >= 5 && wide == 1 ? LeapTooSmall : 0);
        }
    }
}
