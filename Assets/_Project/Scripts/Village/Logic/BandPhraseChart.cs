// 역할: 완성곡(악보가 있는 곡)의 치는 노트를 고른다. 가락의 음을 먼저 싣고, 가락이 쉬는 자리만 악기로 채운다.
// 붙이는 곳: 없음 (엔진 없는 규칙 코드). BandConcertChart.Build가 완성곡이면 부른다(노래 시각표 Guide가 있는 곡은 BandGuideChart).
// 왜: 예전(BandChart)은 마디마다 노트 수를 똑같이 정해서, 빠른 곡은 1초에 아홉 개까지 쏟아지고 느린 곡은 같은 난이도인데도 절반이었다.
//     또 칸이 맞는 북·베이스가 가락보다 먼저 뽑혀 노래와 손이 따로 놀았다("노래는 빠른데 노트가 적거나 이질감이 든다" 소감).
// 방법: 1초에 칠 노트 수를 난이도와 곡 빠르기로 정한다. 낮은 난이도에서 고른 노트는 높은 난이도에도 그대로 있고, 그 사이를 채워 어려워진다.
using System;
using System.Collections.Generic;

namespace BrambleSong.Logic
{
    public static class BandPhraseChart
    {
        /// <summary>빠르기 120인 곡에서 1초에 칠 노트 수(쉬움·보통·어려움·마스터). 난이도마다 1.5~2배씩 는다.</summary>
        private static readonly double[] NotesPerSecond = { 0.9, 1.75, 3.2, 4.7 };

        /// <summary>노트 사이 가장 짧은 간격(초).</summary>
        private static readonly double[] MinGapSeconds = { 0.55, 0.28, 0.155, 0.105 };

        /// <summary>노트를 놓을 수 있는 칸(8분음표 = 1). 쉬움은 박 머리만, 보통은 8분, 그 위는 16분까지.</summary>
        private static readonly double[] Grid = { 2, 1, 0.5, 0.5 };

        /// <summary>이만큼 끄는 가락은 홀드로 누르고, 그동안 다른 악기 노트를 넣지 않는다(초).</summary>
        public const double MinHoldSeconds = 0.7;

        /// <summary>홀드는 두 박까지(칸), 빠른 곡은 두 박이 너무 짧아 이만큼까지(초). 더 끄는 음은 남은 동안 악기를 친다.</summary>
        private const double MaxHoldSteps = 4, MaxHoldSeconds = 1.1;

        /// <summary>홀드를 떼고 다음 노트를 칠 틈(초).</summary>
        private const double ReleaseSeconds = 0.2;

        /// <summary>리듬 라비 한 마리마다 늘어나는 노트 비율(어려움부터). "리듬 라비가 많으면 빽빽해진다"는 편곡 도전을 지킨다.</summary>
        private const double RhythmMemberBonus = 0.06;

        /// <summary>1초에 칠 노트 수. 빠른 곡일수록 많지만 빠르기 그대로 늘리지는 않는다(두 배 빠르면 1.4배).</summary>
        public static double TargetPerSecond(BandDifficulty d, double feltBpm)
        {
            return NotesPerSecond[(int)d] * Math.Sqrt(feltBpm / 120);
        }

        /// <summary>귀에 들리는 빠르기. 반 박 느낌 곡은 절반으로 센다.</summary>
        public static double FeltBpm(BandSong song)
        {
            double bpm = 60 / (song.StepSeconds * BandSongBook.StepsPerBeat);
            return song.HalfTime ? bpm / 2 : bpm;
        }

        public static void Build(BandSong song, IList<BandNote> notes, IList<MonsterInstance> members, BandDifficulty d, int keys, List<BandChartNote> result)
        {
            result.Clear();
            int rhythm = 0;
            foreach (var m in members)
                if (BandRules.VoiceOf(MonsterCatalog.Get(m.SpeciesId)).Part == BandPart.Rhythm) rhythm++;

            var underHold = new HashSet<int>();
            var main = OnePerStep(notes, song.StepSeconds, underHold);
            var weight = new double[main.Count];
            for (int i = 0; i < main.Count; i++) weight[i] = Weight(notes, main, i);
            var chosen = Choose(song, notes, main, underHold, weight, rhythm, d);
            Place(song, notes, chosen, d, keys, result);
        }

        private static double HoldSteps(BandNote n, double stepSeconds)
        {
            return Math.Min(n.Length, Math.Max(MaxHoldSteps, MaxHoldSeconds / stepSeconds));
        }

        /// <summary>칸마다 대표 음 하나(가락 먼저). 가락을 길게 끄는 동안의 악기 음은 underHold에 적는다: 마스터만 반대 손으로 친다.</summary>
        private static List<int> OnePerStep(IList<BandNote> notes, double stepSeconds, HashSet<int> underHold)
        {
            var main = new List<int>();
            double heldFrom = -1, heldUntil = -1;
            int lastHoldBar = -1;
            for (int i = 0; i < notes.Count; )
            {
                int best = -1, next = i;
                while (next < notes.Count && notes[next].Step - notes[i].Step < 1e-6)
                {
                    var n = notes[next];
                    if (n.Seat >= 0 && !n.IsCue && n.Velocity >= 0.3f && (best < 0 || PartWeight(n.Part) > PartWeight(notes[best].Part))) best = next;
                    next++;
                }
                i = next;
                if (best < 0) continue;
                var b = notes[best];
                if (b.Part != BandPart.Melody && b.Step > heldFrom && b.Step < heldUntil - 1e-6) underHold.Add(best);
                int bar = (int)(b.Step / BandSongBook.StepsPerBar);
                if (b.Part == BandPart.Melody && b.Length * stepSeconds >= MinHoldSeconds && bar != lastHoldBar)
                {
                    heldFrom = b.Step;
                    heldUntil = b.Step + HoldSteps(b, stepSeconds);
                    lastHoldBar = bar;
                }
                main.Add(best);
            }
            return main;
        }

        private static double PartWeight(BandPart p)
        {
            switch (p)
            {
                case BandPart.Melody: return 6;
                case BandPart.Sparkle: return 2.6; // 사이를 잇는 악기 가락
                case BandPart.Rhythm: return 2.2;
                case BandPart.Bass: return 1.8;
                default: return 1.4;
            }
        }

        /// <summary>먼저 칠 정도. 음이 움직이는 자리, 꼭대기와 골짜기, 길게 끄는 음, 박 머리를 높게 친다.</summary>
        private static double Weight(IList<BandNote> notes, List<int> main, int i)
        {
            var n = notes[main[i]];
            double w = PartWeight(n.Part) + n.Velocity;
            double inBar = n.Step % BandSongBook.StepsPerBar;
            if (inBar < 1e-6) w += 1.6;
            else if (inBar % 4 < 1e-6) w += 1.2;
            else if (inBar % 2 < 1e-6) w += 0.8;
            else if (inBar % 1 < 1e-6) w += 0.3;
            if (n.Part == BandPart.Rhythm) return w;
            w += Math.Min(n.Length, 4) * 0.4;
            int before = i > 0 && notes[main[i - 1]].Part == n.Part ? n.Midi - notes[main[i - 1]].Midi : 0;
            int after = i + 1 < main.Count && notes[main[i + 1]].Part == n.Part ? notes[main[i + 1]].Midi - n.Midi : 0;
            if (before != 0) w += Math.Abs(before) >= 2 ? 1.2 : 0.8;
            if (before * after < 0) w += 0.8;
            return w;
        }

        /// <summary>쉬움부터 d까지 차례로 채운다. 마디마다 정한 만큼, 무게가 큰 음부터, 앞뒤 노트와 간격이 되는 것만.</summary>
        private static List<int> Choose(BandSong song, IList<BandNote> notes, List<int> main, HashSet<int> underHold, double[] weight, int rhythm, BandDifficulty d)
        {
            double barSeconds = BandSongBook.StepsPerBar * song.StepSeconds;
            var taken = new bool[main.Count];
            var order = new List<int>();
            for (int level = 0; level <= (int)d; level++)
            {
                double perBar = TargetPerSecond((BandDifficulty)level, FeltBpm(song)) * barSeconds;
                if (level >= (int)BandDifficulty.Hard) perBar *= 1 + RhythmMemberBonus * Math.Max(0, rhythm - 1);
                double gap = MinGapSeconds[level] / song.StepSeconds - 1e-6;
                double owed = 0; // 마디 몫의 소수점을 다음 마디로 넘긴다. 반올림하면 곡 전체 양이 몫과 어긋난다
                for (int from = 0; from < main.Count; )
                {
                    int bar = (int)(notes[main[from]].Step / BandSongBook.StepsPerBar), to = from;
                    while (to < main.Count && (int)(notes[main[to]].Step / BandSongBook.StepsPerBar) == bar) to++;
                    owed += perBar;
                    order.Clear();
                    for (int i = from; i < to; i++)
                        if (taken[i]) owed--;
                        else if (OnGrid(notes[main[i]].Step, Grid[level]) && (level == (int)BandDifficulty.Master || !underHold.Contains(main[i]))) order.Add(i);
                    order.Sort((a, b) => weight[a] != weight[b] ? weight[b].CompareTo(weight[a]) : a.CompareTo(b));
                    foreach (int i in order)
                    {
                        if (owed < 0.5) break;
                        if (!HasRoom(notes, main, taken, i, gap)) continue;
                        taken[i] = true;
                        owed--;
                    }
                    owed = Math.Max(-1, Math.Min(1, owed)); // 조용해서 못 채운 몫을 뒤로 몰아주지 않는다
                    from = to;
                }
            }
            var chosen = new List<int>();
            for (int i = 0; i < main.Count; i++) if (taken[i]) chosen.Add(main[i]);
            return chosen;
        }

        private static bool OnGrid(double step, double grid)
        {
            double k = step / grid;
            return Math.Abs(k - Math.Round(k)) < 1e-6;
        }

        private static bool HasRoom(IList<BandNote> notes, List<int> main, bool[] taken, int i, double gap)
        {
            double at = notes[main[i]].Step;
            for (int j = i - 1; j >= 0 && at - notes[main[j]].Step < gap; j--) if (taken[j]) return false;
            for (int j = i + 1; j < main.Count && notes[main[j]].Step - at < gap; j++) if (taken[j]) return false;
            return true;
        }

        /// <summary>길 놓기: 음이 오르면 오른쪽, 내리면 왼쪽(BandMelodyLanes). 마디 첫 박에는 악기 음을 하나 겹친다(어려움부터).</summary>
        private static void Place(BandSong song, IList<BandNote> notes, List<int> chosen, BandDifficulty d, int keys, List<BandChartNote> result)
        {
            var lanes = BandMelodyLanes.Choose(notes, chosen, keys, song.StepSeconds);
            var busyUntil = new double[keys];
            var last = new double[keys];
            for (int i = 0; i < keys; i++) { busyUntil[i] = -1; last[i] = double.MinValue; }
            double gap = BandChart.MinSameLaneSeconds / song.StepSeconds, minHold = MinHoldSeconds / song.StepSeconds;
            int lastHoldBar = -1, holdLane = -1;
            double holdEnd = -1;
            double release = ReleaseSeconds / song.StepSeconds;
            for (int k = 0; k < chosen.Count; k++)
            {
                var n = notes[chosen[k]];
                bool holding = n.Step < holdEnd + release - 1e-6;
                int want = lanes[k];
                if (holding && want < keys / 2 == holdLane < keys / 2) want = keys - 1 - want; // 누르고 있는 손 말고 반대 손으로
                int lane = BandChart.FreeLane(want, keys, n.Step, busyUntil, last, gap);
                if (lane < 0 || (holding && lane < keys / 2 == holdLane < keys / 2)) continue;
                int bar = (int)(n.Step / BandSongBook.StepsPerBar);
                double hold = 0;
                // 롱노트는 마디에 하나까지(롱노트가 너무 많아 누르기 힘들다는 소감).
                if (BandChart.AllowsHolds(d) && n.Part == BandPart.Melody && n.Length >= minHold && bar != lastHoldBar)
                {
                    hold = HoldSteps(n, song.StepSeconds);
                    // 다음 노트를 칠 틈을 두고 끝낸다. 마스터는 다음 가락까지 누르고, 그 사이 악기는 반대 손으로 친다.
                    int next = k + 1;
                    while (d == BandDifficulty.Master && next < chosen.Count && notes[chosen[next]].Part != BandPart.Melody) next++;
                    if (next < chosen.Count) hold = Math.Min(hold, notes[chosen[next]].Step - n.Step - release);
                    if (hold < minHold * 0.7) hold = 0;
                    else { lastHoldBar = bar; holdLane = lane; holdEnd = n.Step + hold; }
                }
                busyUntil[lane] = n.Step + (hold > 0 ? hold : 0.01);
                last[lane] = n.Step;
                result.Add(new BandChartNote { Step = n.Step, Lane = lane, HoldSteps = hold, Source = chosen[k], Part = n.Part, Seat = n.Seat });
                double inBar = n.Step % BandSongBook.StepsPerBar;
                bool accent = inBar < 1e-6 || (d == BandDifficulty.Master && Math.Abs(inBar - 4) < 1e-6);
                if (d < BandDifficulty.Hard || !accent || hold > 0 || holding) continue;
                int partner = Partner(notes, chosen[k]);
                if (partner < 0) continue;
                // 겹친 노트는 반대 손에 놓는다. 한 손으로 두 칸을 같이 누르지 않게.
                int other = BandChart.FreeLane(keys - 1 - lane, keys, n.Step, busyUntil, last, gap);
                if (other < 0 || other < keys / 2 == lane < keys / 2 || n.Step - last[other] < gap) continue;
                busyUntil[other] = n.Step + 0.01;
                last[other] = n.Step;
                var p = notes[partner];
                var extra = new BandChartNote { Step = p.Step, Lane = other, Source = partner, Part = p.Part, Seat = p.Seat };
                if (other < lane) result.Insert(result.Count - 1, extra);
                else result.Add(extra);
            }
        }

        /// <summary>같은 칸에서 함께 울리는 북이나 베이스. 없으면 −1.</summary>
        private static int Partner(IList<BandNote> notes, int at)
        {
            int first = at;
            while (first > 0 && notes[at].Step - notes[first - 1].Step < 1e-6) first--;
            for (int i = first; i < notes.Count && notes[i].Step - notes[at].Step < 1e-6; i++)
                if (i != at && notes[i].Seat >= 0 && notes[i].Velocity >= 0.3f && notes[i].Part != notes[at].Part
                    && (notes[i].Part == BandPart.Rhythm || notes[i].Part == BandPart.Bass)) return i;
            return -1;
        }
    }
}
