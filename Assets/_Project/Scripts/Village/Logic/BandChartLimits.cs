// 역할: 공연 악보(치는 노트 목록)가 엔진이 버틸 수 있고 사람이 칠 수 있는 한계 안에 있게 다듬는 마지막 관문.
// 붙이는 곳: 없음 (엔진 없는 규칙 코드). BandConcertChart.Build가 악보를 다 만든 뒤 꼭 한 번 부른다.
// 왜: 나중에 플레이어가 곡을 만들면(곡 만들기, 보류 중) 아주 괴랄한 악보가 들어올 수 있다. 그때 노트가 수만 개거나,
//     한 순간에 8개가 겹치거나, 같은 길에 노트가 붙어 있으면 판정·그리기·소리 예약이 밀려 렉이 걸리거나 박이 어긋난다.
//     그래서 악보가 어디서 왔든(만든 곡이든 직접 쓴 곡이든) 이 함수를 지나야 공연이 시작된다.
//     빠진 노트는 버리지 않는다: 치는 노트에서만 빠지고, 그 음은 반주(무대 라비·갈래)가 그대로 울린다.
// 지금 게임에 든 곡은 이 한계에 한참 못 미친다(테스트 BandHeavyChartTests가 "지금 곡은 하나도 안 바뀐다"를 지킨다).
using System.Collections.Generic;

namespace BrambleSong.Logic
{
    public static class BandChartLimits
    {
        /// <summary>한 곡의 치는 노트 수 상한. 10분 곡을 쉬지 않고 초당 8개씩 쳐도 들어가는 양.</summary>
        public const int MaxNotes = 5000;

        /// <summary>
        /// 어떤 1초 안에도 이보다 많은 노트를 두지 않는다. 리듬 게임 고수가 잠깐 버티는 빽빽함(초당 20~30)보다 조금 넉넉하다.
        /// 이 값과 낙하 시간(BandCountIn.ApproachSeconds)이 화면에 한 번에 보이는 노트 수 상한을 정한다.
        /// </summary>
        public const int MaxNotesPerSecond = 32;

        /// <summary>한 순간(같은 칸)에 함께 칠 노트 수 상한(두 손 네 손가락). 난이도가 더 낮게 정했으면 그 값을 따른다.</summary>
        public const int MaxSimultaneous = 4;

        /// <summary>같은 길 노트 사이 가장 짧은 간격(초). 이보다 붙으면 한 손가락으로 칠 수 없고 판정 구간이 거의 겹친다.</summary>
        public const double MinSameLaneGap = 0.05;

        /// <summary>홀드 길이 상한(칸). 8칸 = 한 마디.</summary>
        public const double MaxHoldSteps = 8;

        /// <summary>
        /// 화면이 한 번에 그리는 노트 상한. MaxNotesPerSecond × 낙하 시간보다 넉넉하게 두어 평소에는 닿지 않고,
        /// 혹시 한계를 넘은 악보가 들어와도 그리기 비용이 끝없이 늘지 않게 막는다(BandConcertHud).
        /// </summary>
        public const int MaxDrawnNotes = 160;

        /// <summary>
        /// 악보를 한계 안으로 다듬는다. notes는 그 자리에서 고친다(메모리를 새로 쓰는 것은 공연 시작 때 한 번).
        /// keys = 길 수, maxChord = 그 난이도가 허락한 동시 노트 수, stepSec = 칸 길이(초). 뺀 노트 수를 돌려준다.
        /// 순서: 잘못된 값 빼기 → 칸·길 순서로 정렬 → 같은 칸 같은 길 겹침·같은 길 너무 붙은 노트 빼기 → 동시 노트 상한
        ///       → 홀드가 같은 길 다음 노트를 덮지 않게 자르기 → 1초 빽빽함 상한 → 전체 수 상한.
        /// </summary>
        public static int Sanitize(List<BandChartNote> notes, int keys, int maxChord, double stepSec)
        {
            int before = notes.Count;
            if (stepSec <= 0 || keys <= 0) { notes.Clear(); return before; }
            int chordCap = maxChord < 1 ? 1 : maxChord > MaxSimultaneous ? MaxSimultaneous : maxChord;
            if (chordCap > keys) chordCap = keys;

            // 1) 잘못된 값(길 밖, 음수·NaN 칸)은 뺀다. 홀드 길이는 0~MaxHoldSteps로.
            int w = 0;
            for (int i = 0; i < notes.Count; i++)
            {
                var n = notes[i];
                if (n.Lane < 0 || n.Lane >= keys) continue;
                if (double.IsNaN(n.Step) || double.IsInfinity(n.Step) || n.Step < 0) continue;
                if (double.IsNaN(n.HoldSteps) || n.HoldSteps < 0) n.HoldSteps = 0;
                if (n.HoldSteps > MaxHoldSteps) n.HoldSteps = MaxHoldSteps;
                notes[w++] = n;
            }
            notes.RemoveRange(w, notes.Count - w);

            // 2) 칸 순서(판정 BandPlaySession·그리기가 이 순서를 믿고 일찍 멈춘다).
            //    이미 칸 순서면(지금 곡은 늘 그렇다) 건드리지 않는다. 같은 칸 안의 순서(거울 도전 등)를 바꿀 이유가 없어서다.
            if (!IsSorted(notes)) notes.Sort(CompareStepLane);

            // 3) 같은 길: 앞 노트(홀드면 그 끝)와 MinSameLaneGap보다 붙으면 뒤 노트를 뺀다. 같은 칸 같은 길 두 노트도 여기서 빠진다.
            var laneLastTime = new double[keys];
            for (int i = 0; i < keys; i++) laneLastTime[i] = double.NegativeInfinity;
            w = 0;
            for (int i = 0; i < notes.Count; i++)
            {
                var n = notes[i];
                double t = n.Step * stepSec;
                if (t - laneLastTime[n.Lane] < MinSameLaneGap - 1e-9) continue;
                laneLastTime[n.Lane] = t;
                notes[w++] = n;
            }
            notes.RemoveRange(w, notes.Count - w);

            // 4) 한 칸에 chordCap개까지. 넘는 노트는 길 순서 뒤쪽부터 뺀다.
            w = 0;
            int runStart = 0;
            for (int i = 0; i < notes.Count; i++)
            {
                if (i > 0 && notes[i].Step != notes[i - 1].Step) runStart = i;
                if (i - runStart >= chordCap) continue;
                notes[w++] = notes[i];
            }
            notes.RemoveRange(w, notes.Count - w);

            // 5) 홀드가 같은 길 다음 노트에 닿으면 그 앞(MinSameLaneGap)에서 끝나게 자른다. 너무 짧아지면 한 번 누르기로.
            var nextInLane = new int[keys];
            for (int i = 0; i < keys; i++) nextInLane[i] = -1;
            for (int i = notes.Count - 1; i >= 0; i--)
            {
                var n = notes[i];
                int next = nextInLane[n.Lane];
                nextInLane[n.Lane] = i;
                if (n.HoldSteps <= 0 || next < 0) continue;
                double room = notes[next].Step - n.Step - MinSameLaneGap / stepSec;
                if (n.HoldSteps > room)
                {
                    n.HoldSteps = room >= 1 ? room : 0;
                    notes[i] = n;
                }
            }

            // 6) 어떤 1초 안에도 MaxNotesPerSecond개까지(미끄러지는 창: 앞 끝 번호만 옮긴다).
            //    남긴 노트만 세야 하므로 남긴 목록(앞쪽 w칸) 위에서 창을 민다.
            w = 0;
            int windowStart = 0;
            for (int i = 0; i < notes.Count; i++)
            {
                double t = notes[i].Step * stepSec;
                while (windowStart < w && t - notes[windowStart].Step * stepSec >= 1.0) windowStart++;
                if (w - windowStart >= MaxNotesPerSecond) continue;
                notes[w++] = notes[i];
            }
            notes.RemoveRange(w, notes.Count - w);

            // 7) 전체 수 상한: 뒤쪽을 자른다(곡 끝부분은 반주가 낸다).
            if (notes.Count > MaxNotes) notes.RemoveRange(MaxNotes, notes.Count - MaxNotes);
            return before - notes.Count;
        }

        /// <summary>칸 순서인지(같은 칸 안의 길 순서는 보지 않는다).</summary>
        public static bool IsSorted(List<BandChartNote> notes)
        {
            for (int i = 1; i < notes.Count; i++)
                if (notes[i - 1].Step > notes[i].Step) return false;
            return true;
        }

        private static int CompareStepLane(BandChartNote a, BandChartNote b)
        {
            if (a.Step != b.Step) return a.Step.CompareTo(b.Step);
            if (a.Lane != b.Lane) return a.Lane.CompareTo(b.Lane);
            return a.Source.CompareTo(b.Source);
        }
    }
}
