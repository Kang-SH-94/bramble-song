// 역할: 공연 리듬 판정. 노트를 누른 시각을 받아 완벽·좋아요·놓침을 매기고, 콤보·점수(100만 점)·랭크(C~SSS)를 낸다.
// 붙이는 곳: 없음 (엔진 없는 규칙 코드). 공연 화면(BandConcert)이 매 프레임 Tick과 Press/Release를 부른다.
// 판정 폭은 공연만의 값이다(PerfectWindow·GoodWindow). 테이밍(CalmSession)보다 좁다: 넓으면 아무 때나 눌러도 다 맞았다.
// 홀드: 머리를 맞힌 뒤 끝(끝 1/4박 전부터)까지 누르고 있으면 꼬리도 맞힘. 일찍 떼면 꼬리 놓침(콤보 끊김).
// 칠 노트가 없는 길을 누르면(헛누름) 놓침으로 알리고 콤보를 끊고 점수를 깎는다: 벌점이 없으면 모든 키를 막 눌러도 다 성공했다.
//   옆 길을 잘못 눌러 놓친 것은 놓침 하나로 합친다. 쉬움은 판정 폭이 더 넉넉하다(EasyPerfectWindow·EasyGoodWindow).
//   봐주는 때: 노트가 화면에 없을 때(시작 전·간주), 맞힌 직후 한 번 더 닿은 키, 놓친 노트·끊긴 홀드를 늦게 누른 키(이미 놓침으로 셌다).
// 잘못 누른 키가 노트를 일찍(완벽 폭보다 앞에서) 먹었으면, 제때 다시 누른 키를 무시하지 않고 그 노트의 누름으로 받아 준다(점수·콤보는 처음 판정 그대로).
using System.Collections.Generic;

namespace BrambleSong.Logic
{
    /// <summary>공연 판정 결과. 화면 글자·색에 쓴다.</summary>
    public enum BandJudge { None = 0, Perfect = 1, Good = 2, Miss = 3, HoldDone = 4, HoldBroken = 5 }

    /// <summary>랭크. 기록 저장에 숫자로 들어가므로 끝에만 추가한다.</summary>
    public enum BandRank { C = 0, B = 1, A = 2, S = 3, SS = 4, SSS = 5 }

    public sealed class BandPlaySession
    {
        public const int MaxScore = 1000000;
        /// <summary>점수 가운데 정확도 몫. 나머지는 최대 콤보 몫.</summary>
        public const int AccuracyShare = 900000;
        public const double GoodWeight = 0.6;
        /// <summary>완벽·좋아요로 치는 폭(초, 앞뒤 각각). 예전엔 테이밍과 같은 0.06·0.13이었다.</summary>
        public const double PerfectWindow = 0.055, GoodWindow = 0.10;
        /// <summary>쉬움만 쓰는 넉넉한 폭(12-27 사용자). 가상으로 쳐 보니 처음 하는 사람(±55ms)이 쉬움에서도 늘 C였다. 막 누르기는 이 폭에서도 C다(BandMashTests).</summary>
        public const double EasyPerfectWindow = 0.075, EasyGoodWindow = 0.13;
        /// <summary>헛누름 한 번에 깎는 양(판정 한 칸 = 1). 노트마다 네 키를 한꺼번에 누르면 셋이 헛누름이라 점수가 남지 않는다.</summary>
        public const double EmptyPressCost = 0.5;
        /// <summary>앞으로 이 시간(초) 안에 칠 노트가 없으면 헛누름으로 치지 않는다(시작 전·간주). 보통 속도에서 노트가 화면에 보이는 시간과 같다. 노트 속도를 바꿔도 점수 규칙이 같게 고정한다.</summary>
        public const double EmptyLookAhead = BandCountIn.ApproachSeconds;
        /// <summary>맞힌 뒤 이 시간(초) 안에 같은 키가 한 번 더 닿은 것은 봐준다(손이 튕긴 것).</summary>
        public const double BounceSeconds = 0.15;
        /// <summary>놓침으로 정해진 뒤 이 시간(초) 안에 늦게 누른 한 번은 봐준다. 한 번의 실수를 두 번 세지 않게.</summary>
        public const double LateSeconds = 0.1;
        /// <summary>판정 폭보다 이만큼(초) 더 일찍 누른 것까지는 그 노트를 노린 것으로 본다. 그 노트를 결국 놓치면 놓침 하나로 합친다.</summary>
        public const double EarlySeconds = 0.1;

        private readonly List<BandChartNote> notes;
        private readonly double stepSeconds;
        private readonly double perfect, good;
        private readonly double holdGrace;
        // 노트마다 상태: 0 아직, 1 맞힘(홀드면 누르는 중), 2 끝(맞힘·놓침 모두)
        private readonly byte[] state;
        private readonly double[] missedAt; // 놓침으로 정해진 때(놓치지 않았으면 NaN). 화면이 놓친 노트만 지나가게 그린다
        private readonly double[] holdDoneAt; // 길마다 마지막으로 끝까지 누른 홀드가 끝나는 때(없으면 아주 먼 과거)
        private readonly int[] holdingNote; // 길마다 지금 누르고 있는 홀드 노트 번호(-1 없음)
        private readonly int[] earlyNote;   // 길마다 마지막에 일찍 맞은 노트 번호(-1 없음). 제때 다시 누르면 받아 준다
        private readonly int[] looseHold;   // 길마다 일찍 잡았다 놓은 홀드 번호(-1 없음). 판정 폭이 지나도록 다시 안 누르면 꼬리 놓침
        private readonly bool[] perfectHead; // 노트마다 머리를 완벽으로 맞혔는지(누르던 긴 노트를 되돌릴 때 어느 수에서 뺄지)
        private readonly double[] freeUntil; // 길마다 이때까지 헛누름 한 번을 봐준다(쓰면 지운다)
        private readonly int[] tooEarly;     // 길마다 너무 일찍 눌러 헛누름으로 센 노트 번호(-1 없음)
        private readonly double[] emptyAt;   // 길마다 마지막 헛누름 시각(없거나 이미 놓침과 합쳤으면 아주 먼 과거)
        private int firstOpen; // 판정이 남은 첫 노트(앞쪽은 건너뛰어 매 프레임 훑는 양을 줄인다)

        public int Perfect { get; private set; }
        public int Good { get; private set; }
        public int Miss { get; private set; }
        public int HoldDone { get; private set; }
        public int HoldBroken { get; private set; }
        /// <summary>헛누름: 칠 노트가 없는 길을 누른 수.</summary>
        public int EmptyPress { get; private set; }
        /// <summary>화면에 "놓침"으로 보일 수: 놓친 노트 + 끊긴 홀드 + 헛누름.</summary>
        public int Fails { get { return Miss + HoldBroken + EmptyPress; } }
        /// <summary>맞힌 노트 수에서 헛누름만큼 뺀 값. 맞힌 수로 성공을 정하는 공연(폭풍 공연)이 쓴다.</summary>
        public int NetHits { get { return System.Math.Max(0, Perfect + Good - (int)System.Math.Ceiling(EmptyPress * EmptyPressCost)); } }
        public int Combo { get; private set; }
        public int MaxCombo { get; private set; }
        public int Units { get; private set; }
        public int Judged { get; private set; }

        /// <summary>마지막 판정과 그 길·시각(화면 효과용).</summary>
        public BandJudge LastJudge { get; private set; }
        public int LastLane { get; private set; }
        public double LastJudgeTime { get; private set; }
        /// <summary>맞힌 노트(편곡 음을 울려야 할 것). 화면이 꺼내 소리를 내고 비운다.</summary>
        public readonly List<int> HitSources = new List<int>();
        /// <summary>일찍 뗀 홀드 노트(긴 음을 줄여야 할 것).</summary>
        public readonly List<int> BrokenHolds = new List<int>();
        /// <summary>이번 Tick에 놓친 노트의 편곡 번호(Source). 부르는 쪽이 읽고 비운다(완성곡 공연은 그 파트 갈래를 줄인다).</summary>
        public readonly List<int> MissedSources = new List<int>();
        /// <summary>놓치면 끝(챌린지) 중에 놓쳐서 공연이 끝났는지.</summary>
        public bool Failed { get; private set; }
        public bool SuddenDeath { get; set; }

        /// <summary>이 공연의 좋아요 폭(초). 난이도마다 다르니 화면은 상수 대신 이것을 읽는다.</summary>
        public double GoodSeconds { get { return good; } }

        public BandPlaySession(List<BandChartNote> notes, double stepSeconds) : this(notes, stepSeconds, BandDifficulty.Normal) { }

        public BandPlaySession(List<BandChartNote> notes, double stepSeconds, BandDifficulty difficulty)
        {
            this.notes = notes;
            this.stepSeconds = stepSeconds;
            perfect = difficulty == BandDifficulty.Easy ? EasyPerfectWindow : PerfectWindow;
            good = difficulty == BandDifficulty.Easy ? EasyGoodWindow : GoodWindow;
            holdGrace = stepSeconds * BandSongBook.StepsPerBeat * 0.25; // 1/4박
            state = new byte[notes.Count];
            perfectHead = new bool[notes.Count];
            missedAt = new double[notes.Count];
            for (int i = 0; i < missedAt.Length; i++) missedAt[i] = double.NaN;
            holdDoneAt = new double[8];
            for (int i = 0; i < holdDoneAt.Length; i++) holdDoneAt[i] = double.MinValue;
            holdingNote = new int[8];
            earlyNote = new int[8];
            looseHold = new int[8];
            freeUntil = new double[8];
            tooEarly = new int[8];
            emptyAt = new double[8];
            for (int i = 0; i < emptyAt.Length; i++) emptyAt[i] = double.MinValue;
            for (int i = 0; i < holdingNote.Length; i++) { holdingNote[i] = -1; earlyNote[i] = -1; looseHold[i] = -1; freeUntil[i] = double.MinValue; tooEarly[i] = -1; }
            Units = BandChart.JudgeUnits(notes);
            LastLane = -1;
            // 한 프레임에 쌓일 수 있는 양만큼 미리 잡아 둔다(공연 중 목록이 커지며 메모리를 새로 쓰지 않게).
            HitSources.Capacity = 64;
            BrokenHolds.Capacity = 16;
            MissedSources.Capacity = 64;
        }

        public IList<BandChartNote> Notes { get { return notes; } }

        public double TimeOf(BandChartNote n) { return n.Step * stepSeconds; }
        public double EndTimeOf(BandChartNote n) { return (n.Step + n.HoldSteps) * stepSeconds; }

        /// <summary>이 노트가 아직 판정 전인지(화면이 그릴지 정할 때).</summary>
        public bool IsPending(int i) { return state[i] == 0; }
        /// <summary>놓친 노트가 놓침으로 정해진 때. 맞혔거나 아직이면 NaN.</summary>
        public double MissedAt(int i) { return missedAt[i]; }
        /// <summary>
        /// 그 길에서 마지막으로 끝까지 누른 홀드가 끝나는 때(초). 키를 조금 일찍 뗐든 계속 누르고 있었든 노트 끝 시각이라, 화면 효과와 끝 소리가 같은 박에 난다.
        /// 일찍 떼면 아직 오지 않은 때일 수 있다. 아직 없으면 아주 먼 과거.
        /// </summary>
        public double HoldDoneAt(int lane) { return holdDoneAt[lane]; }
        /// <summary>그 길에서 지금 누르고 있는 홀드 노트 번호(-1 없음).</summary>
        public int HoldingNote(int lane) { return holdingNote[lane]; }
        /// <summary>이 길에서 홀드를 누르고 있는지(자동 연주 불빛용).</summary>
        public bool IsHoldingLane(int lane) { return lane >= 0 && lane < holdingNote.Length && holdingNote[lane] >= 0; }
        /// <summary>홀드를 누르고 있는 중인지.</summary>
        public bool IsHolding(int i) { return state[i] == 1; }

        public bool Finished { get { return Failed || Judged >= Units; } }

        /// <summary>판정이 남은 첫 노트 번호. 이보다 앞 노트는 모두 끝났다(그리기·자동 연주가 여기서부터 훑는다).</summary>
        public int FirstOpen { get { return firstOpen; } }

        /// <summary>이 노트의 판정이 모두 끝났는지(맞힘·놓침).</summary>
        public bool IsDone(int i) { return state[i] == 2; }

        /// <summary>아직 칠 것이 남은 첫 노트의 시각(초). 남은 노트가 없으면 무한대.</summary>
        public double NextOpenTime { get { return firstOpen < notes.Count ? TimeOf(notes[firstOpen]) : double.PositiveInfinity; } }

        /// <summary>
        /// 공연을 멈췄다가 이을 때: 누르고 있던 긴 노트를 "아직 안 친 노트"로 되돌리고, 화면 효과가 읽는 마지막 판정들을 비운다.
        /// 왜: 멈추면 손을 떼게 된다. 그대로 두면 이어 하자마자 끊김으로 세고, 끝까지 누른 것으로 치면 안 친 것이 점수가 된다.
        ///     이미 끝난 판정(맞힘·놓침)과 최대 콤보는 그대로 둔다.
        /// </summary>
        public void RewindHolds()
        {
            for (int i = firstOpen; i < notes.Count; i++)
            {
                if (state[i] != 1) continue;
                state[i] = 0;
                Judged--;
                if (perfectHead[i]) Perfect--; else Good--;
                if (Combo > 0) Combo--;
                if (notes[i].Lane < freeUntil.Length) freeUntil[notes[i].Lane] = double.MinValue; // 머리를 맞힌 뒤 봐주던 한 번도 되돌린다
            }
            for (int lane = 0; lane < holdingNote.Length; lane++)
            {
                holdingNote[lane] = earlyNote[lane] = looseHold[lane] = tooEarly[lane] = -1;
                holdDoneAt[lane] = double.MinValue;
                emptyAt[lane] = double.MinValue; // 곡 시각이 뒤로 가므로 지난 헛누름을 뒤의 놓침과 합치지 않는다
            }
            while (firstOpen < notes.Count && state[firstOpen] == 2) firstOpen++;
            LastJudge = BandJudge.None;
            LastLane = -1;
            LastJudgeTime = -100;
        }

        /// <summary>
        /// 길 lane에서 now와 가장 가까운 노트 시각(이미 판정된 노트 포함). lane이 −1이면 모든 길. 없으면 NaN. 누를 때만 부른다(기록용).
        /// 노트가 칸 순서라 now 자리를 반 나누어 찾고(노트 수천 개여도 몇 번 만에), 그 앞뒤로만 넓혀 본다.
        /// 예전엔 처음부터 훑어 곡 뒤쪽에서 누를 때마다 노트 수만큼 돌았다.
        /// </summary>
        public double NearestNoteTime(int lane, double now)
        {
            int count = notes.Count;
            if (count == 0) return double.NaN;
            // now 이상인 첫 노트(lo)를 찾는다.
            int lo = 0, hi = count;
            while (lo < hi)
            {
                int mid = (lo + hi) >> 1;
                if (TimeOf(notes[mid]) < now) lo = mid + 1; else hi = mid;
            }
            double best = double.NaN, bestDiff = double.MaxValue;
            // 뒤쪽: 처음 만난 그 길 노트가 가장 가깝다.
            for (int i = lo; i < count; i++)
            {
                if (lane >= 0 && notes[i].Lane != lane) continue;
                double t = TimeOf(notes[i]);
                double diff = t - now;
                if (diff < bestDiff) { bestDiff = diff; best = t; }
                break;
            }
            // 앞쪽: 처음 만난 그 길 노트가 가장 가깝다(이미 더 가까운 뒤쪽 노트보다 멀어지면 멈춘다).
            for (int i = lo - 1; i >= 0; i--)
            {
                double t = TimeOf(notes[i]);
                double diff = now - t;
                if (diff > bestDiff) break;
                if (lane >= 0 && notes[i].Lane != lane) continue;
                if (diff <= bestDiff) { bestDiff = diff; best = t; }
                break;
            }
            return best;
        }

        /// <summary>길(lane)을 now(곡 시작부터 초, 박 보정 반영)에 눌렀다. 헛누름이면 Miss, 봐주는 빈 누름이면 None.</summary>
        public BandJudge Press(int lane, double now)
        {
            if (Failed) return BandJudge.None;
            // 판정 폭 안에서 아직 안 친 노트 가운데 가장 앞의 것을 맞힌다(리듬 게임에서 흔한 방식).
            // 예전엔 가장 가까운 노트를 골랐다. 같은 길을 빠르게 이어 칠 때(150BPM 8분 = 0.2초 간격) 조금 늦게 누르면
            // 다음 노트가 더 가까워 그쪽이 먼저 맞고, 지금 노트는 놓침이 되고, 다음에 누른 키는 칠 노트가 없어 무시됐다
            // (12-22 사용자 "같은 노트를 연속으로 치는 부분에서 인식 문제", BandRepeatNoteTests).
            int best = -1;
            double bestDiff = 0;
            for (int i = firstOpen; i < notes.Count; i++)
            {
                if (state[i] != 0 || notes[i].Lane != lane) continue;
                double t = TimeOf(notes[i]);
                if (t - now > good + 1e-9) break; // 칸 순서라 뒤는 더 늦다
                double diff = System.Math.Abs(t - now);
                if (diff > good + 1e-9) continue; // 이미 지나간 노트(곧 Tick이 놓침으로 센다)
                bestDiff = diff;
                best = i;
                break;
            }
            if (best < 0) return PressAgain(lane, now);
            var j = bestDiff <= perfect ? BandJudge.Perfect : BandJudge.Good;
            if (j == BandJudge.Perfect) Perfect++; else Good++;
            Count(j, lane, now);
            perfectHead[best] = j == BandJudge.Perfect;
            HitSources.Add(notes[best].Source);
            if (lane < earlyNote.Length) earlyNote[lane] = TimeOf(notes[best]) - now > perfect ? best : -1;
            if (lane < freeUntil.Length) { freeUntil[lane] = now + BounceSeconds; tooEarly[lane] = -1; }
            if (notes[best].HoldSteps > 0)
            {
                state[best] = 1;
                if (lane < holdingNote.Length) holdingNote[lane] = best;
            }
            else state[best] = 2;
            return j;
        }

        /// <summary>
        /// 칠 노트가 없는 길을 눌렀다. 바로 앞의 잘못 누른 키가 이 길의 노트를 일찍 먹은 것이면, 이번 누름을 그 노트의 것으로 받아 준다.
        /// 왜: 놓친 노트를 급히 다시 누르거나 옆 길을 잘못 누르면 다음 노트가 일찍 맞아 버려, 정작 제때 누른 키가 무시됐다
        /// (12-25 사용자 "틀리고 나서 잠깐 동안 제대로 안 쳐질 때가 있다"). 마구 누르기로 점수가 오르지 않게 판정은 처음 것(좋아요)을 그대로 두고 다시 세지 않는다.
        /// </summary>
        private BandJudge PressAgain(int lane, double now)
        {
            if (lane < 0 || lane >= earlyNote.Length) return BandJudge.None;
            int i = earlyNote[lane];
            if (i < 0 || System.Math.Abs(TimeOf(notes[i]) - now) > good + 1e-9) return PressEmpty(lane, now);
            if (looseHold[lane] == i)
            {
                looseHold[lane] = -1;
                holdingNote[lane] = i; // 놓았던 홀드를 이어서 누른다
            }
            LastJudge = BandJudge.Good;
            LastLane = lane;
            LastJudgeTime = now;
            return BandJudge.Good;
        }

        /// <summary>
        /// 헛누름: 놓침으로 알리고 콤보를 끊는다. 판정 수(Judged)에는 넣지 않는다(노트마다 한 번씩 세는 수라 곡이 일찍 끝난 것이 된다).
        /// 왜: 벌점이 없으니 모든 키를 막 눌러도 다 성공했다(12-26 사용자). 제대로 치는 사람의 실수는 두 번 세지 않게 봐주는 때를 둔다.
        /// </summary>
        private BandJudge PressEmpty(int lane, double now)
        {
            if (!NoteAhead(now)) return BandJudge.None;
            if (now <= freeUntil[lane])
            {
                freeUntil[lane] = double.MinValue; // 한 번만 봐준다. 계속 두드리면 헛누름이다
                return BandJudge.None;
            }
            EmptyPress++;
            emptyAt[lane] = now;
            Combo = 0;
            LastJudge = BandJudge.Miss;
            LastLane = lane;
            LastJudgeTime = now;
            tooEarly[lane] = NextWithin(lane, now, good + EarlySeconds);
            if (SuddenDeath) Failed = true;
            return BandJudge.Miss;
        }

        /// <summary>
        /// 놓친 노트의 판정 폭 안에서 옆 길을 잘못 눌렀으면 그 헛누름 하나를 놓침과 합친다. 길을 헷갈린 한 번의 실수를 두 번 세지 않게.
        /// 막 누르기는 노트를 맞히고 남는 키가 헛누름이라(놓침이 없음) 봐주지 않는다.
        /// </summary>
        private void MergeWrongLane(double noteTime)
        {
            for (int lane = 0; lane < emptyAt.Length; lane++)
            {
                if (System.Math.Abs(emptyAt[lane] - noteTime) > good) continue;
                emptyAt[lane] = double.MinValue;
                EmptyPress--;
                // 이 헛누름이 그 길의 다음 노트를 너무 일찍 누른 것으로도 적혀 있으면 지운다(하나를 두 번 빼지 않게).
                tooEarly[lane] = -1;
                return;
            }
        }

        /// <summary>누르는 중인 홀드가 있거나 곧(EmptyLookAhead) 칠 노트가 있는지. 노트가 안 보이는 때의 누름은 세지 않는다.</summary>
        private bool NoteAhead(double now)
        {
            for (int i = firstOpen; i < notes.Count; i++)
                if (state[i] != 2) return state[i] == 1 || TimeOf(notes[i]) - now <= EmptyLookAhead;
            return false;
        }

        /// <summary>이 길에서 seconds 안에 오는 아직 안 친 노트 번호. 없으면 -1.</summary>
        private int NextWithin(int lane, double now, double seconds)
        {
            for (int i = firstOpen; i < notes.Count && TimeOf(notes[i]) - now <= seconds; i++)
                if (state[i] == 0 && notes[i].Lane == lane) return i;
            return -1;
        }

        /// <summary>길을 뗐다. 누르던 홀드가 끝 1/4박 전보다 일찍 떼어졌으면 꼬리 놓침.</summary>
        public BandJudge Release(int lane, double now)
        {
            if (lane < 0 || lane >= holdingNote.Length) return BandJudge.None;
            int i = holdingNote[lane];
            if (i < 0) return BandJudge.None;
            holdingNote[lane] = -1;
            if (state[i] != 1) return BandJudge.None;
            if (earlyNote[lane] == i && now <= TimeOf(notes[i]) + good)
            {
                looseHold[lane] = i; // 아직 다시 누를 틈이 있다. 안 누르면 Tick이 꼬리 놓침으로 센다
                return BandJudge.None;
            }
            state[i] = 2;
            if (now >= EndTimeOf(notes[i]) - holdGrace)
            {
                HoldDone++;
                holdDoneAt[lane] = EndTimeOf(notes[i]);
                Count(BandJudge.HoldDone, lane, now);
                return BandJudge.HoldDone;
            }
            BreakHold(i, lane, now);
            return BandJudge.HoldBroken;
        }

        private void BreakHold(int i, int lane, double now)
        {
            state[i] = 2;
            HoldBroken++;
            BrokenHolds.Add(notes[i].Source);
            freeUntil[lane] = EndTimeOf(notes[i]); // 끊긴 긴 노트를 다시 잡으려는 누름은 봐준다
            Count(BandJudge.HoldBroken, lane, now);
        }

        /// <summary>매 프레임: 지나간 노트는 놓침, 끝까지 누른 홀드는 저절로 맞힘.</summary>
        public void Tick(double now)
        {
            if (Failed) return;
            for (int lane = 0; lane < looseHold.Length; lane++)
            {
                int i = looseHold[lane];
                if (i < 0 || now <= TimeOf(notes[i]) + good) continue;
                looseHold[lane] = -1;
                BreakHold(i, lane, now);
            }
            for (int i = firstOpen; i < notes.Count; i++)
            {
                var n = notes[i];
                double t = TimeOf(n);
                if (t - now > good) break;
                if (state[i] == 0 && now - t > good)
                {
                    state[i] = 2;
                    missedAt[i] = now;
                    Miss++;
                    Count(BandJudge.Miss, n.Lane, now);
                    if (n.Lane < freeUntil.Length)
                    {
                        freeUntil[n.Lane] = n.HoldSteps > 0 ? EndTimeOf(n) : now + LateSeconds;
                        // 너무 일찍 눌러서 놓친 노트: 앞의 헛누름과 이 놓침은 한 번의 실수라 하나로 합친다.
                        if (tooEarly[n.Lane] == i) { EmptyPress--; tooEarly[n.Lane] = -1; emptyAt[n.Lane] = double.MinValue; }
                        else MergeWrongLane(t);
                    }
                    MissedSources.Add(n.Source);
                    // 홀드 머리를 놓치면 꼬리도 놓침(두 번 센다: 분모가 두 칸이므로)
                    if (n.HoldSteps > 0) { Miss++; Count(BandJudge.Miss, n.Lane, now); }
                }
                else if (state[i] == 1 && now >= EndTimeOf(n))
                {
                    state[i] = 2;
                    if (n.Lane < holdingNote.Length && holdingNote[n.Lane] == i) holdingNote[n.Lane] = -1;
                    HoldDone++;
                    if (n.Lane < holdDoneAt.Length) holdDoneAt[n.Lane] = EndTimeOf(n);
                    Count(BandJudge.HoldDone, n.Lane, now);
                }
            }
            while (firstOpen < notes.Count && state[firstOpen] == 2) firstOpen++;
        }

        private void Count(BandJudge j, int lane, double now)
        {
            Judged++;
            LastJudge = j;
            LastLane = lane;
            LastJudgeTime = now;
            if (j == BandJudge.Miss || j == BandJudge.HoldBroken)
            {
                Combo = 0;
                if (SuddenDeath) Failed = true;
            }
            else
            {
                Combo++;
                if (Combo > MaxCombo) MaxCombo = Combo;
            }
        }

        /// <summary>정확도 0~1: (완벽 + 0.6×좋아요 + 홀드 끝 − 0.5×헛누름)/판정 수.</summary>
        public double Accuracy
        {
            get { return Units <= 0 ? 0 : System.Math.Max(0, Perfect + GoodWeight * Good + HoldDone - EmptyPressCost * EmptyPress) / Units; }
        }

        public int Score
        {
            get
            {
                if (Units <= 0) return 0;
                double s = AccuracyShare * Accuracy + (MaxScore - AccuracyShare) * (double)MaxCombo / Units;
                return (int)System.Math.Round(System.Math.Min(MaxScore, s));
            }
        }

        public bool FullCombo { get { return !Failed && Judged >= Units && Fails == 0; } }
        public bool AllPerfect { get { return FullCombo && Good == 0; } }

        public BandRank Rank { get { return Failed ? BandRank.C : RankFor(Score); } }

        public static BandRank RankFor(int score)
        {
            if (score >= 990000) return BandRank.SSS;
            if (score >= 970000) return BandRank.SS;
            if (score >= 930000) return BandRank.S;
            if (score >= 850000) return BandRank.A;
            if (score >= 750000) return BandRank.B;
            return BandRank.C;
        }

        public static string RankText(BandRank r)
        {
            return RankTexts[(int)r];
        }

        private static readonly string[] RankTexts = { "C", "B", "A", "S", "SS", "SSS" };
    }
}
