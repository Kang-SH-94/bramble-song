// 역할: "노래를 따라가는 악보"(BandScore.Guide)로 치는 노트를 만든다. 고른 칸이 아니라 노래를 부르는 순간에 노트를 놓는다.
// 붙이는 곳: 없음 (엔진 없는 규칙 코드). BandScoreBook.ToNotes가 음을 싣고, BandChart.Build가 이 음이 있으면 여기로 넘긴다.
// 왜: "부치지 못한 편지"처럼 박을 밀고 당기며 부르는 노래는 고른 칸(BandChart)에서 고르면 엇박·변주에서 노래와 어긋나고,
//     조용한 앞부분에도 칸을 채워 노트가 너무 많았다(사용자 소감). 난이도는 음마다 적어 둔 단계로만 나눈다.
using System;
using System.Collections.Generic;
using System.Globalization;
using BrambleSong.Logic.Sound;

namespace BrambleSong.Logic
{
    /// <summary>노래를 따라 치는 음 하나.</summary>
    public struct BandGuideNote
    {
        /// <summary>녹음에서 울리는 시각(초).</summary>
        public double Seconds;
        public double LengthSeconds;
        public int Midi;
        /// <summary>이 음이 나오는 가장 낮은 난이도(BandDifficulty 번호).</summary>
        public int Level;
        public BandPart Part;
    }

    public static class BandGuideChart
    {
        /// <summary>이보다 길게 끄는 글자만 홀드로 삼는다(초).</summary>
        public const double MinHoldSeconds = 0.9;

        /// <summary>가락을 따라가는 곡(BandScore.FollowsMelody)에서는 이만큼만 끌어도 홀드로 삼는다(초).</summary>
        public const double MelodyMinHoldSeconds = 0.6;

        /// <summary>홀드를 떼고 다음 노트를 칠 틈(초).</summary>
        private const double ReleaseSeconds = 0.2;

        /// <summary>길을 정할 때 음 높이를 견주는 앞뒤 노트 수. 짧은 가락 안에서 높낮이가 보이게.</summary>
        private const int PitchWindow = 6;

        /// <summary>같은 길을 이만큼 이어 치면 옆 길로 옮긴다.</summary>
        private const int MaxSameLaneRun = 3;

        /// <summary>악보 표를 읽는다. 한 음 = "[p|d]초=음/길이*단계"(BandScoreUnsentLetter.cs 참고).</summary>
        public static List<BandGuideNote> Read(string[] rows)
        {
            var list = new List<BandGuideNote>();
            foreach (var row in rows)
                foreach (var word in row.Split(' '))
                {
                    var part = word[0] == 'p' ? BandPart.Harmony : word[0] == 'd' ? BandPart.Rhythm : BandPart.Melody;
                    int from = part == BandPart.Melody ? 0 : 1;
                    int eq = word.IndexOf('='), slash = word.IndexOf('/'), star = word.IndexOf('*');
                    list.Add(new BandGuideNote
                    {
                        Seconds = double.Parse(word.Substring(from, eq - from), CultureInfo.InvariantCulture),
                        Midi = SoundMath.NoteNameToMidi(word.Substring(eq + 1, slash - eq - 1)),
                        LengthSeconds = double.Parse(word.Substring(slash + 1, star - slash - 1), CultureInfo.InvariantCulture),
                        Level = word[star + 1] - '0',
                        Part = part,
                    });
                }
            return list;
        }

        public static bool Has(IList<BandNote> arranged)
        {
            for (int i = 0; i < arranged.Count; i++) if (arranged[i].Guide > 0) return true;
            return false;
        }

        /// <summary>난이도 d의 노트를 고르고 길에 놓는다. 시각(칸)은 바꾸지 않는다.</summary>
        public static void Build(BandSong song, IList<BandNote> arranged, BandDifficulty d, int keys, List<BandChartNote> result)
        {
            var picked = new List<int>();
            for (int i = 0; i < arranged.Count; i++)
                if (arranged[i].Guide > 0 && arranged[i].Guide - 1 <= (int)d) picked.Add(i);

            var score = BandScoreBook.Get(song.Id);
            bool follows = score != null && score.FollowsMelody;
            double minHold = (follows ? MelodyMinHoldSeconds : MinHoldSeconds) / song.StepSeconds;
            int[] melodyLanes = follows ? BandMelodyLanes.Choose(arranged, picked, keys, song.StepSeconds) : null;

            var busyUntil = new double[keys];
            var last = new double[keys];
            for (int i = 0; i < keys; i++) { busyUntil[i] = -1; last[i] = double.MinValue; }
            double gap = BandChart.MinSameLaneSeconds / song.StepSeconds;
            int runLane = -1, run = 0;
            for (int k = 0; k < picked.Count; k++)
            {
                var n = arranged[picked[k]];
                int want = follows ? melodyLanes[k] : n.Part == BandPart.Rhythm ? 0 : LaneFor(arranged, picked, k, keys);
                if (!follows && want == runLane && run >= MaxSameLaneRun) want += want + 1 < keys ? 1 : -1;
                int lane = BandChart.FreeLane(want, keys, n.Step, busyUntil, last, gap);
                if (lane < 0) continue;

                // 홀드는 길게 끄는 글자이면서 그동안 다른 노트가 없을 때만. 누른 채 다른 칸을 치게 하지 않는다.
                double hold = 0;
                if (BandChart.AllowsHolds(d) && n.Part == BandPart.Melody && n.Length >= minHold)
                {
                    hold = Math.Min(n.Length, BandChartLimits.MaxHoldSteps);
                    if (k + 1 < picked.Count) hold = Math.Min(hold, arranged[picked[k + 1]].Step - n.Step - ReleaseSeconds / song.StepSeconds);
                    if (hold < minHold * 0.7) hold = 0;
                }
                busyUntil[lane] = n.Step + (hold > 0 ? hold : 0.01);
                last[lane] = n.Step;
                run = lane == runLane ? run + 1 : 1;
                runLane = lane;
                result.Add(new BandChartNote { Step = n.Step, Lane = lane, HoldSteps = hold, Source = picked[k], Part = n.Part, Seat = n.Seat });
            }
        }

        /// <summary>앞뒤 노트의 가장 낮은 음 = 맨 왼쪽, 가장 높은 음 = 맨 오른쪽. 음이 모두 같으면 가운데.</summary>
        private static int LaneFor(IList<BandNote> arranged, List<int> picked, int k, int keys)
        {
            int low = int.MaxValue, high = int.MinValue;
            for (int j = Math.Max(0, k - PitchWindow); j <= Math.Min(picked.Count - 1, k + PitchWindow); j++)
            {
                var n = arranged[picked[j]];
                if (n.Part != arranged[picked[k]].Part) continue;
                low = Math.Min(low, n.Midi);
                high = Math.Max(high, n.Midi);
            }
            if (high <= low) return keys / 2;
            return (int)Math.Round((arranged[picked[k]].Midi - low) * (keys - 1) / (double)(high - low));
        }
    }
}
