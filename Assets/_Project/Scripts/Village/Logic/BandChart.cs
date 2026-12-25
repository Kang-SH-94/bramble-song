// 역할: 공연 악보 만들기. 편곡된 악단 음(BandArranger) 가운데 플레이어가 칠 음을 골라 노트 길(4·6·8키)에 놓는다.
// 붙이는 곳: 없음 (엔진 없는 규칙 코드). 공연 화면(BandConcert)이 이 악보로 판정(BandPlaySession)과 그림을 돌린다.
// 왜 편곡에서 뽑나: "편곡 도전" — 무대에 세운 라비가 곧 악보다. 리듬 라비가 많으면 마디마다 칠 음이 늘어 빽빽해지고,
//     주선율이 둘이면 화음 노트가 생긴다. 같은 곡이라도 편성을 바꿔 "가장 어려운 조합"을 찾는 놀이가 된다.
// 난이도: 쉬움(4키, 1·3박만 = 마디에 둘), 보통(4키, 4분음표·홀드), 어려움(6키, 8분음표·동시 누르기 2), 마스터(8키, 16분음표·동시 3).
// 쉬움은 처음 해 보는 사람도 칠 수 있게 낮췄다(쉬움도 어렵다는 테스트 소감).
// 키 수는 난이도와 따로다(KeyPick): 난이도는 노트 양·빽빽함만 정하고, 길 수는 플레이어가 고른 4·6·8키를 쓴다(처음은 4키, 고르면 기억).
//     4키만 하고 싶은 사람도 노트 양은 마스터까지 올릴 수 있게(사용자 요청). "난이도대로"는 둘이 묶인 것처럼 보여서 없앴다.
//     위 난이도 옆의 키 수는 테스트와 예전 악보 비교에만 쓰는 기본값이다.
// 노트 길 번호는 화면 왼쪽부터(0 = 맨 왼쪽). 키와의 연결은 화면 쪽 ColumnsFor 표가 맡는다.
using System.Collections.Generic;

namespace BrambleSong.Logic
{
    /// <summary>공연 난이도. 기록 저장에 숫자로 들어가므로 끝에만 추가한다.</summary>
    public enum BandDifficulty { Easy = 0, Normal = 1, Hard = 2, Master = 3 }

    public struct BandChartNote
    {
        /// <summary>곡 시작부터 칸(8분음표).</summary>
        public double Step;
        /// <summary>노트 길(화면 왼쪽부터 0).</summary>
        public int Lane;
        /// <summary>홀드 길이(칸). 0이면 한 번 누르기.</summary>
        public double HoldSteps;
        /// <summary>이 노트가 맡은 편곡 음 번호(BandArranger 목록). 맞히면 그 음이 울리고, 놓치면 그 음이 빈다.</summary>
        public int Source;
        public BandPart Part;
        public int Seat;
    }

    public static class BandChart
    {
        public const int DifficultyCount = 4;

        /// <summary>난이도의 기본 키 수(키 수를 넘기지 않은 악보, 곧 테스트에만 쓴다). 플레이어의 공연은 PickedKeys.</summary>
        public static int KeyCount(BandDifficulty d)
        {
            return d == BandDifficulty.Master ? 8 : d == BandDifficulty.Hard ? 6 : 4;
        }

        /// <summary>키 수 고르기 칸 순서(SaveData.BandKeyPick 값).</summary>
        public static readonly int[] KeyPicks = { 4, 6, 8 };

        /// <summary>저장한 키 수를 실제 키 수로. 고른 적이 없거나(0, 예전 "난이도대로") 모르는 값이면 4키. 난이도는 보지 않는다.</summary>
        public static int PickedKeys(int pick)
        {
            return System.Array.IndexOf(KeyPicks, pick) >= 0 ? pick : KeyPicks[0];
        }

        /// <summary>고른 키 수(pick)를 실제 길 수로 바꾼다. 0이나 모르는 값이면 난이도 기본 키 수.</summary>
        public static int KeyCount(BandDifficulty d, int pick)
        {
            return pick == 4 || pick == 6 || pick == 8 ? pick : KeyCount(d);
        }

        /// <summary>한 칸에 동시에 칠 수 있는 노트 수(난이도 기본 키 수일 때).</summary>
        public static int MaxChord(BandDifficulty d)
        {
            return d == BandDifficulty.Master ? 3 : d == BandDifficulty.Hard ? 2 : 1;
        }

        /// <summary>
        /// 키 수를 따로 골랐을 때 동시 노트 수. 한 손에 둘을 넘기지 않게 길 수의 절반까지만(4키 마스터 = 2).
        /// 왜: 4키에서 동시 셋이면 한 손이 세 길 중 둘을 같이 눌러야 해 손가락이 꼬인다.
        /// </summary>
        public static int MaxChord(BandDifficulty d, int keys)
        {
            int c = MaxChord(d);
            int half = keys / 2;
            return c < half ? c : half < 1 ? 1 : half;
        }

        /// <summary>노트를 놓을 수 있는 가장 짧은 간격(칸). 쉬움은 2분음표(1·3박), 보통은 4분음표, 어려움은 8분음표, 마스터는 16분음표.</summary>
        public static double Grid(BandDifficulty d)
        {
            switch (d)
            {
                case BandDifficulty.Easy: return 4;
                case BandDifficulty.Normal: return 2;
                case BandDifficulty.Hard: return 1;
                default: return 0.5;
            }
        }

        public static bool AllowsHolds(BandDifficulty d)
        {
            return d != BandDifficulty.Easy;
        }

        /// <summary>
        /// 마디마다 칠 노트 수 한도. 리듬 라비가 많을수록 늘어난다(편곡 도전).
        /// </summary>
        public static int BarBudget(BandDifficulty d, int rhythmMembers)
        {
            int baseN, perRhythm, cap;
            switch (d)
            {
                // 난이도마다 밀도가 확실히 달라지게 벌려 둔다(쉬움 = 두 박에 하나, 보통 ≈ 한 박에 하나, 마스터 ≈ 한 박에 셋).
                case BandDifficulty.Easy: baseN = 2; perRhythm = 0; cap = 2; break;
                case BandDifficulty.Normal: baseN = 4; perRhythm = 0; cap = 4; break;
                case BandDifficulty.Hard: baseN = 8; perRhythm = 1; cap = 10; break;
                default: baseN = 12; perRhythm = 2; cap = 16; break;
            }
            int n = baseN + perRhythm * rhythmMembers;
            return n > cap ? cap : n;
        }

        /// <summary>파트마다 고를 때 먼저 볼 정도. 주선율이 곡의 얼굴이라 가장 먼저, 화음은 가장 나중.</summary>
        private static int PartPriority(BandPart p)
        {
            switch (p)
            {
                case BandPart.Melody: return 50;
                case BandPart.Rhythm: return 40;
                case BandPart.Bass: return 30;
                case BandPart.Sparkle: return 20;
                default: return 10;
            }
        }

        /// <summary>파트마다 화면에서 놓일 자리(0 왼쪽 ~ 1 오른쪽). 리듬은 왼손 쪽, 주선율은 오른손 쪽.</summary>
        private static double PartCenter(BandPart p)
        {
            switch (p)
            {
                case BandPart.Rhythm: return 0.1;
                case BandPart.Bass: return 0.3;
                case BandPart.Harmony: return 0.5;
                case BandPart.Melody: return 0.75;
                default: return 0.95;
            }
        }

        // 다시 쓰는 그릇(공연을 시작할 때 한 번 불린다. 매 프레임 아님).
        private struct Candidate
        {
            public int Source;
            public double Step;
            public int Score;
        }

        /// <summary>
        /// 악보를 만든다. arranged는 BandArranger.Arrange가 준 칸 순서 목록, members는 무대에 선 라비(리듬 수를 센다).
        /// result는 칸 순서, 같은 칸이면 길 순서로 정렬해 돌려준다.
        /// </summary>
        public static void Build(BandSong song, IList<BandNote> arranged, IList<MonsterInstance> members, BandDifficulty d, List<BandChartNote> result)
        {
            Build(song, arranged, members, d, KeyCount(d), result);
        }

        /// <summary>키 수(keys = 4·6·8)를 따로 정해 악보를 만든다. 노트 양·간격·홀드는 난이도 d를 따른다.</summary>
        public static void Build(BandSong song, IList<BandNote> arranged, IList<MonsterInstance> members, BandDifficulty d, int keys, List<BandChartNote> result)
        {
            result.Clear();
            if (keys < 1) keys = KeyCount(d);
            if (BandGuideChart.Has(arranged))
            {
                BandGuideChart.Build(song, arranged, d, keys, result);
                return;
            }
            int rhythm = 0;
            foreach (var m in members)
                if (BandRules.VoiceOf(MonsterCatalog.Get(m.SpeciesId)).Part == BandPart.Rhythm) rhythm++;
            double grid = Grid(d);
            int budget = BarBudget(d, rhythm);
            int maxChord = MaxChord(d, keys);
            int bars = song.Bars + 1; // 끝맺음 마디 포함
            var picked = new List<Candidate>();
            var perStepCount = new Dictionary<double, int>();
            var partAtStep = new HashSet<long>();
            // 마디마다 편곡 음 번호를 미리 나눠 둔다(번호 순서 그대로). 예전엔 마디마다 편곡 전체를 훑어
            // 마디 수 × 음 수만큼 돌았다: 플레이어가 만든 긴 곡(수백 마디·음 수만 개)에서 공연 시작이 몇 초씩 멈출 수 있었다.
            int[] barStart, barItems;
            SplitByBar(arranged, bars, out barStart, out barItems);
            var cands = new List<Candidate>();
            for (int bar = 0; bar < bars; bar++)
            {
                double from = bar * BandSongBook.StepsPerBar;
                cands.Clear();
                for (int k = barStart[bar]; k < barStart[bar + 1]; k++)
                {
                    int i = barItems[k];
                    var n = arranged[i];
                    if (n.Seat < 0 || n.IsCue) continue; // 무대 반주(BandHouseBand)는 치는 음이 아니다
                    if (!OnGrid(n.Step, grid)) continue;
                    // 셰이커 같은 아주 작은 소리는 쉬움·보통에서 치지 않는다(놓쳐도 티가 안 나서 억울하다).
                    if (n.Velocity < 0.3f && d < BandDifficulty.Hard) continue;
                    int score = PartPriority(n.Part) + (int)(n.Velocity * 10);
                    double inBar = n.Step - from;
                    if (inBar == 0) score += 15;           // 마디 첫 박
                    else if (inBar % 2 == 0) score += 8;  // 정박
                    cands.Add(new Candidate { Source = i, Step = n.Step, Score = score });
                }
                // 높은 점수부터, 같으면 앞 칸부터(정해진 순서라 같은 편성이면 늘 같은 악보).
                cands.Sort((a, b) => a.Score != b.Score ? b.Score.CompareTo(a.Score) : a.Step != b.Step ? a.Step.CompareTo(b.Step) : a.Source.CompareTo(b.Source));
                int taken = 0;
                foreach (var c in cands)
                {
                    if (taken >= budget) break;
                    var n = arranged[c.Source];
                    long partKey = (long)(c.Step * 4) * 16 + (int)n.Part; // 한 칸에 같은 파트는 하나만(화음 세 음은 노트 하나)
                    if (partAtStep.Contains(partKey)) continue;
                    int already;
                    perStepCount.TryGetValue(c.Step, out already);
                    if (already >= maxChord) continue;
                    // 너무 촘촘해지지 않게: 4키 난이도는 바로 앞 칸(grid 안)에 이미 노트가 있으면 건너뛴다.
                    if (maxChord == 1 && already > 0) continue;
                    perStepCount[c.Step] = already + 1;
                    partAtStep.Add(partKey);
                    picked.Add(c);
                    taken++;
                }
            }
            picked.Sort((a, b) => a.Step != b.Step ? a.Step.CompareTo(b.Step) : PartCenter(arranged[a.Source].Part).CompareTo(PartCenter(arranged[b.Source].Part)));

            // 길 놓기: 파트 자리 근처에서, 같은 칸 노트·아직 눌린 홀드와 겹치지 않는 가장 가까운 길.
            var laneBusyUntil = new double[keys];
            for (int i = 0; i < keys; i++) laneBusyUntil[i] = -1;
            var laneLast = new double[keys]; // 길마다 마지막 노트 자리(빠른 노트가 한 길에 몰리지 않게)
            for (int i = 0; i < keys; i++) laneLast[i] = double.MinValue;
            double sameLaneGap = MinSameLaneSeconds / song.StepSeconds;
            int lastHoldBar = -1;
            var lastPitch = new int[BandRules.PartCount];
            var lastLane = new int[BandRules.PartCount];
            for (int i = 0; i < lastLane.Length; i++) lastLane[i] = -1;
            foreach (var c in picked)
            {
                var n = arranged[c.Source];
                int want = (int)System.Math.Round(PartCenter(n.Part) * (keys - 1));
                int p = (int)n.Part;
                // 같은 파트가 이어지면 음이 오르면 오른쪽, 내리면 왼쪽 길로(손이 가락을 따라가게).
                if (lastLane[p] >= 0)
                {
                    int dir = n.Midi > lastPitch[p] ? 1 : n.Midi < lastPitch[p] ? -1 : 0;
                    int span = keys >= 6 ? 2 : 1;
                    int next = lastLane[p] + dir;
                    if (next >= want - span && next <= want + span) want = next;
                }
                if (want < 0) want = 0;
                if (want >= keys) want = keys - 1;
                int lane = FreeLane(want, keys, c.Step, laneBusyUntil, laneLast, sameLaneGap);
                if (lane < 0) continue; // 빈 길이 없으면 이 노트는 빼고 반주가 낸다
                double hold = 0;
                // 홀드는 드물게: 주선율·베이스의 1박 반 이상 긴 음만, 마디에 하나까지(롱노트가 너무 많아 손가락으로 누르기 힘들다는 소감).
                int barIndex = (int)(c.Step / BandSongBook.StepsPerBar);
                if (AllowsHolds(d) && (n.Part == BandPart.Melody || n.Part == BandPart.Bass) && n.Length >= MinHoldSteps && barIndex != lastHoldBar)
                {
                    hold = System.Math.Min(n.Length, 4); // 홀드는 2박까지(달래기 홀드와 같은 한도)
                    lastHoldBar = barIndex;
                }
                // 홀드 끝이 같은 길 다음 노트를 넘지 않게 나중에 잘라 낸다.
                laneBusyUntil[lane] = c.Step + (hold > 0 ? hold : 0.01);
                laneLast[lane] = c.Step;
                lastLane[p] = lane;
                lastPitch[p] = n.Midi;
                result.Add(new BandChartNote { Step = c.Step, Lane = lane, HoldSteps = hold, Source = c.Source, Part = n.Part, Seat = n.Seat });
            }
            TrimHolds(result, grid);
            KeepHoldsPlayable(result, keys, d == BandDifficulty.Master);
        }

        /// <summary>홀드로 삼을 가장 짧은 음 길이(칸). 1박 반 미만은 한 번 누르기로 친다.</summary>
        public const double MinHoldSteps = 3;

        /// <summary>
        /// 사람 손으로 칠 수 있게: 홀드를 누르는 동안 같은 손(키 판 같은 반쪽)으로 칠 노트가 없게 한다.
        /// 보통·어려움은 그런 홀드를 한 번 누르기로 바꾸고(홀드가 줄어든다), 마스터는 홀드를 살리고 겹친 같은 손 노트를 뺀다
        /// (빠진 음은 반주가 낸다). 반대 손 한 번 누르기는 마스터에서만 허락한다.
        /// 왜: 한 손가락으로 누른 채 같은 손으로 다른 칸을 치는 배치가 많아 손가락이 꼬였다(테스트 소감).
        /// </summary>
        private static void KeepHoldsPlayable(List<BandChartNote> notes, int keys, bool master)
        {
            // master는 난이도로 정한다(예전엔 8키 = 마스터였다). 키 수를 따로 골라도 홀드 규칙은 난이도를 따른다.
            var drop = new bool[notes.Count];
            for (int i = 0; i < notes.Count; i++)
            {
                var h = notes[i];
                if (h.HoldSteps <= 0 || drop[i]) continue;
                double end = h.Step + h.HoldSteps;
                bool leftHand = h.Lane < keys / 2;
                // 노트는 칸 순서라 홀드 구간 [머리, 끝) 안의 노트만 본다(예전엔 홀드마다 악보 전체를 훑었다).
                int lo = i;
                while (lo > 0 && notes[lo - 1].Step >= h.Step - 1e-6) lo--;
                for (int j = lo; j < notes.Count; j++)
                {
                    var o = notes[j];
                    if (o.Step >= end - 1e-6) break;
                    if (j == i || drop[j]) continue;
                    bool otherHand = (o.Lane < keys / 2) != leftHand;
                    if (master && otherHand && o.HoldSteps <= 0) continue;
                    if (master) { drop[j] = true; continue; }
                    h.HoldSteps = 0;
                    break;
                }
                notes[i] = h;
            }
            int w = 0;
            for (int i = 0; i < notes.Count; i++) if (!drop[i]) notes[w++] = notes[i];
            notes.RemoveRange(w, notes.Count - w);
        }

        /// <summary>
        /// 편곡 음 번호를 마디별로 나눈다(번호 순서 유지). 마디 bar의 음은 items[start[bar]..start[bar+1]).
        /// 마디 범위 밖(앞·뒤) 음은 넣지 않는다. 두 번 훑는 셈 나누기라 음 수에 비례한다.
        /// </summary>
        private static void SplitByBar(IList<BandNote> arranged, int bars, out int[] start, out int[] items)
        {
            start = new int[bars + 1];
            var barOf = new int[arranged.Count];
            int total = 0;
            for (int i = 0; i < arranged.Count; i++)
            {
                int b = BarOf(arranged[i].Step, bars);
                barOf[i] = b;
                if (b < 0) continue;
                start[b + 1]++;
                total++;
            }
            for (int b = 0; b < bars; b++) start[b + 1] += start[b];
            items = new int[total];
            var fill = new int[bars];
            for (int i = 0; i < arranged.Count; i++)
            {
                int b = barOf[i];
                if (b < 0) continue;
                items[start[b] + fill[b]++] = i;
            }
        }

        /// <summary>칸 step이 든 마디(예전 조건 from ≤ step &lt; to와 같게 맞춘다). 범위 밖이면 −1.</summary>
        private static int BarOf(double step, int bars)
        {
            double per = BandSongBook.StepsPerBar;
            if (double.IsNaN(step) || step < 0 || step >= bars * per) return -1;
            int b = (int)(step / per);
            // 나눗셈 오차가 있어도 마디 경계 비교(from ≤ step < to)와 같게 바로잡는다.
            if (b > 0 && step < b * per) b--;
            if (step >= (b + 1) * per) b++;
            return b < bars ? b : -1;
        }

        private static bool OnGrid(double step, double grid)
        {
            double k = step / grid;
            return System.Math.Abs(k - System.Math.Round(k)) < 1e-6;
        }

        /// <summary>
        /// 같은 길에 이어 놓을 수 있는 가장 짧은 간격(초). 이보다 빠르면 옆 길과 번갈아 놓는다.
        /// 왜: 음이 같으면 늘 같은 길에 놓아서 한 길에 0.1~0.2초 간격으로 15개까지 이어졌다. 한 손가락으로는 따라갈 수 없어
        ///     누름이 밀리고 "눌러도 안 먹힌다"로 느껴졌다(같은 노트 연속 소감 두 번째, BandRepeatNoteTests).
        /// </summary>
        public const double MinSameLaneSeconds = 0.3;

        /// <summary>
        /// want에서 가장 가까운, 비어 있고 방금 치지 않은 길. 모두 방금 쳤으면 친 지 가장 오래된 빈 길. 빈 길이 없으면 −1.
        /// </summary>
        public static int FreeLane(int want, int keys, double step, double[] busyUntil, double[] lastStep, double sameLaneGap)
        {
            int oldest = -1;
            for (int off = 0; off < keys; off++)
                for (int side = 0; side < (off == 0 ? 1 : 2); side++)
                {
                    int lane = side == 0 ? want + off : want - off;
                    if (lane < 0 || lane >= keys || busyUntil[lane] >= step - 1e-6) continue;
                    if (step - lastStep[lane] >= sameLaneGap - 1e-6) return lane;
                    if (oldest < 0 || lastStep[lane] < lastStep[oldest]) oldest = lane;
                }
            return oldest;
        }

        /// <summary>같은 길의 다음 노트보다 한 칸(grid) 앞에서 홀드가 끝나게 자른다. 너무 짧아지면 한 번 누르기로.</summary>
        private static void TrimHolds(List<BandChartNote> notes, double grid)
        {
            // 같은 길 다음 노트를 뒤에서부터 한 번에 적어 둔다(예전엔 홀드마다 뒤쪽을 훑었다).
            int maxLane = 0;
            for (int i = 0; i < notes.Count; i++) if (notes[i].Lane > maxLane) maxLane = notes[i].Lane;
            var nextInLane = new int[maxLane + 1];
            for (int i = 0; i < nextInLane.Length; i++) nextInLane[i] = -1;
            for (int i = notes.Count - 1; i >= 0; i--)
            {
                var n = notes[i];
                int j = n.Lane >= 0 ? nextInLane[n.Lane] : -1;
                if (n.Lane >= 0) nextInLane[n.Lane] = i;
                if (n.HoldSteps <= 0 || j < 0) continue;
                double room = notes[j].Step - n.Step - grid;
                if (room < n.HoldSteps) n.HoldSteps = room >= 1.5 ? room : 0;
                notes[i] = n;
            }
        }

        /// <summary>악보의 노트 수(홀드는 머리와 꼬리 두 번 센다). 점수 계산 분모.</summary>
        public static int JudgeUnits(IList<BandChartNote> notes)
        {
            int u = 0;
            for (int i = 0; i < notes.Count; i++) u += notes[i].HoldSteps > 0 ? 2 : 1;
            return u;
        }
    }
}
