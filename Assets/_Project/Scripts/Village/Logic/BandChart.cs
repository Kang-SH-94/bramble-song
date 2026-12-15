// 역할: 공연 악보 만들기. 편곡된 악단 음(BandArranger) 가운데 플레이어가 칠 음을 골라 노트 길(4·6·8키)에 놓는다.
// 붙이는 곳: 없음 (엔진 없는 규칙 코드). 공연 화면(BandConcert)이 이 악보로 판정(BandPlaySession)과 그림을 돌린다.
// 왜 편곡에서 뽑나: "편곡 도전" — 무대에 세운 라비가 곧 악보다. 리듬 라비가 많으면 마디마다 칠 음이 늘어 빽빽해지고,
//     주선율이 둘이면 화음 노트가 생긴다. 같은 곡이라도 편성을 바꿔 "가장 어려운 조합"을 찾는 놀이가 된다.
// 난이도: 쉬움(4키, 1·3박만 = 마디에 둘), 보통(4키, 4분음표·홀드), 어려움(6키, 8분음표·동시 누르기 2), 마스터(8키, 16분음표·동시 3).
// 쉬움은 처음 해 보는 사람도 칠 수 있게 낮췄다(쉬움도 어렵다는 테스트 소감).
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

        public static int KeyCount(BandDifficulty d)
        {
            return d == BandDifficulty.Master ? 8 : d == BandDifficulty.Hard ? 6 : 4;
        }

        /// <summary>한 칸에 동시에 칠 수 있는 노트 수.</summary>
        public static int MaxChord(BandDifficulty d)
        {
            return d == BandDifficulty.Master ? 3 : d == BandDifficulty.Hard ? 2 : 1;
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
            result.Clear();
            int rhythm = 0;
            foreach (var m in members)
                if (BandRules.VoiceOf(MonsterCatalog.Get(m.SpeciesId)).Part == BandPart.Rhythm) rhythm++;
            int keys = KeyCount(d);
            double grid = Grid(d);
            int budget = BarBudget(d, rhythm);
            int maxChord = MaxChord(d);
            int bars = song.Bars + 1; // 끝맺음 마디 포함
            var picked = new List<Candidate>();
            var perStepCount = new Dictionary<double, int>();
            var partAtStep = new HashSet<long>();
            for (int bar = 0; bar < bars; bar++)
            {
                double from = bar * BandSongBook.StepsPerBar, to = from + BandSongBook.StepsPerBar;
                var cands = new List<Candidate>();
                for (int i = 0; i < arranged.Count; i++)
                {
                    var n = arranged[i];
                    if (n.Step < from || n.Step >= to) continue;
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
                int lane = FreeLane(want, keys, c.Step, laneBusyUntil);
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
                lastLane[p] = lane;
                lastPitch[p] = n.Midi;
                result.Add(new BandChartNote { Step = c.Step, Lane = lane, HoldSteps = hold, Source = c.Source, Part = n.Part, Seat = n.Seat });
            }
            TrimHolds(result, grid);
            KeepHoldsPlayable(result, keys);
        }

        /// <summary>홀드로 삼을 가장 짧은 음 길이(칸). 1박 반 미만은 한 번 누르기로 친다.</summary>
        public const double MinHoldSteps = 3;

        /// <summary>
        /// 사람 손으로 칠 수 있게: 홀드를 누르는 동안 같은 손(키 판 같은 반쪽)으로 칠 노트가 없게 한다.
        /// 보통·어려움은 그런 홀드를 한 번 누르기로 바꾸고(홀드가 줄어든다), 마스터는 홀드를 살리고 겹친 같은 손 노트를 뺀다
        /// (빠진 음은 반주가 낸다). 반대 손 한 번 누르기는 마스터에서만 허락한다.
        /// 왜: 한 손가락으로 누른 채 같은 손으로 다른 칸을 치는 배치가 많아 손가락이 꼬였다(테스트 소감).
        /// </summary>
        private static void KeepHoldsPlayable(List<BandChartNote> notes, int keys)
        {
            bool master = keys >= 8;
            var drop = new bool[notes.Count];
            for (int i = 0; i < notes.Count; i++)
            {
                var h = notes[i];
                if (h.HoldSteps <= 0 || drop[i]) continue;
                double end = h.Step + h.HoldSteps;
                bool leftHand = h.Lane < keys / 2;
                for (int j = 0; j < notes.Count; j++)
                {
                    if (j == i || drop[j]) continue;
                    var o = notes[j];
                    if (o.Step < h.Step - 1e-6 || o.Step >= end - 1e-6) continue;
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

        private static bool OnGrid(double step, double grid)
        {
            double k = step / grid;
            return System.Math.Abs(k - System.Math.Round(k)) < 1e-6;
        }

        private static int FreeLane(int want, int keys, double step, double[] busyUntil)
        {
            for (int off = 0; off < keys; off++)
            {
                int a = want + off, b = want - off;
                if (a < keys && busyUntil[a] < step - 1e-6) return a;
                if (off > 0 && b >= 0 && busyUntil[b] < step - 1e-6) return b;
            }
            return -1;
        }

        /// <summary>같은 길의 다음 노트보다 한 칸(grid) 앞에서 홀드가 끝나게 자른다. 너무 짧아지면 한 번 누르기로.</summary>
        private static void TrimHolds(List<BandChartNote> notes, double grid)
        {
            for (int i = 0; i < notes.Count; i++)
            {
                var n = notes[i];
                if (n.HoldSteps <= 0) continue;
                for (int j = i + 1; j < notes.Count; j++)
                {
                    if (notes[j].Lane != n.Lane) continue;
                    double room = notes[j].Step - n.Step - grid;
                    if (room < n.HoldSteps) n.HoldSteps = room >= 1.5 ? room : 0;
                    break;
                }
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
