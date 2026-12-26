// 역할: 달래기(리듬 미니게임) 한 번의 규칙: 준비 박, 배경 음악에 맞춘 악보, 판정(완벽·좋음·놓침), 콤보와 어울림, 편안함, 기분 바뀜.
// 붙이는 곳: 없음 (엔진 없는 규칙 코드). 화면 쪽은 매 프레임 Tick(지금)을, 키를 누르면 Play(음, 지금)를 부른다.
// "지금"은 소리 시계(AudioSettings.dspTime)에서 소리 지연 보정을 뺀 값을 넘긴다. Time.time은 소리와 어긋난다.
// 실패하면 IsFailed가 켜지고 그 뒤로는 아무것도 하지 않는다. 부르는 쪽은 결과를 보고 바로 빠져나온다 (작업 규칙 2번).
using System;
using System.Collections.Generic;

namespace BrambleSong.Logic
{
    public enum Judgement
    {
        Ignored = 0,   // 준비 박이거나 이미 끝남
        Perfect = 1,
        Good = 2,
        Miss = 3,      // 박자가 너무 빠르거나 늦음, 또는 지나감
        WrongNote = 4, // 박자는 맞았지만 다른 음
        Stray = 5,     // 근처에 음표가 없는데 누름
        Interrupt = 6, // (몸짓 방식) 괴물이 부르는 마디에 끼어들어 붊
        Free = 7,      // (몸짓 방식) 대답 마디의 빈 박에 더한 가락. 기분 취향으로 판단한다(LastTastes)
        HoldBroken = 8, // (몸짓 방식) 길게 누르는 몸짓을 끝나기 전에 뗌
        HoldDone = 9,   // (몸짓 방식) 길게 누르는 몸짓을 끝까지 이어 붊
    }

    public struct PlayOutcome
    {
        public Judgement Judgement;
        /// <summary>누른 시각 - 음표 시각(초). 음수면 빠름, 양수면 느림.</summary>
        public double Offset;
        public bool Completed;
        public bool Failed;
        /// <summary>(몸짓 방식) 이번 누름으로 생긴 취향 반응 수. 내용은 CalmSession.LastTastes.</summary>
        public int TasteCount;
        /// <summary>(몸짓 방식) 숨은 좋아하는 가락을 불었다.</summary>
        public bool Motif;
    }

    public struct TickReport
    {
        public int Misses;
        public bool Failed;
        /// <summary>이번 Tick에서 새 바퀴로 넘어가며 기분이 바뀌었다.</summary>
        public bool MoodChanged;
        /// <summary>(몸짓 방식) 주고받기 한 번이 끝났다. PhraseClean이면 모두 맞혔다.</summary>
        public bool PhraseEnded;
        public bool PhraseClean;
        /// <summary>(몸짓 방식) 길게 누르는 몸짓을 끝까지 이어 불었다(Tick에서 끝 시각이 지남).</summary>
        public bool HoldDone;
        /// <summary>
        /// 편안함이 다 찼다(성공). 대답 마디를 다 맞힌 덤·홀드 끝처럼 키를 누르지 않은 순간(Tick)에도 다 찰 수 있다.
        /// 부르는 쪽은 Play 결과뿐 아니라 이것도 보고 성공 처리를 한다(안 보면 곡만 계속 돌고 몸짓이 멈춘다: 시험 소감).
        /// </summary>
        public bool Completed;
    }

    /// <summary>악보에 놓인 음표 하나(절대 시각).</summary>
    public sealed class NoteEvent
    {
        public double Time;
        public int Note;
        /// <summary>달래기 전체에서 몇 번째 음표인지(0부터). 처음 몇 개는 연습이다.</summary>
        public int Index;
        public bool Judged;
        public Judgement Result;
        /// <summary>(몸짓 방식) 몇 번째 주고받기의 대답인지. 줄 방식은 -1.</summary>
        public int Cycle = -1;
        /// <summary>(몸짓 방식) 마디 안에서 몇 박째(0~3.5).</summary>
        public double Beat;
        /// <summary>(몸짓 방식) 길게 누르는 몸짓이면 누르고 있어야 하는 박 수(0이면 짧게 누름).</summary>
        public double HoldBeats;
        /// <summary>(몸짓 방식) 길게 누르기를 시작한 뒤 떼도 되는 시각(판정 시계). 누른 시각 + HoldBeats 박.</summary>
        public double HoldEndAt;
        /// <summary>길게 누르기를 끝까지 이었다.</summary>
        public bool HoldDone;
        /// <summary>길게 누르기를 일찍 뗐다(마디를 다 맞힌 것으로 치지 않는다).</summary>
        public bool HoldBroken;
        public bool IsHold { get { return HoldBeats > 0; } }
    }

    /// <summary>배경 음악 한 바퀴. 화면 쪽은 StartTime에 맞춰 이 빠르기의 음악을 예약 재생한다.</summary>
    public sealed class LoopEvent
    {
        public double StartTime;
        public MoodChart Chart;
    }

    public sealed class CalmSession
    {
        public const double PerfectWindow = 0.06;
        public const double GoodWindow = 0.13;
        /// <summary>이 거리 안에 음표가 없으면 "헛누름".</summary>
        public const double StrayWindow = 0.25;
        /// <summary>(몸짓 방식) 대답 첫 박 앞 이 박 수 안에 누르면 세기 마디라도 "너무 빨라요"를 알린다(벌점 없음).</summary>
        public const double EarlyAnswerHintBeats = 0.5;
        public const int WarmupNotes = 2;
        public const int HarmonyCombo = 8;
        public const double GoodRatio = 0.7;
        public const double HarmonyBonus = 1.5;
        /// <summary>몇 초 앞까지 악보를 미리 만들어 둘지(화면에 흘러오는 거리).</summary>
        public const double LookAhead = 4.0;

        /// <summary>
        /// 기능 스위치: 달래는 도중 바퀴가 넘어갈 때 기분(곡·빠르기)이 바뀌게 할지.
        /// 꺼 둔 이유: 곡 중간에 빠르기가 확 바뀌면(가시여우 104→74 BPM) 박자를 놓치기 쉽고,
        /// 느린 곡으로 넘어간 뒤에는 음이 성겨서 곡처럼 들리지 않는다는 시험 소감이 있었다.
        /// 켜면 예전처럼 두 번째 바퀴부터 30%(드문 괴물 50%) 확률로 바뀐다.
        /// </summary>
        public static readonly bool MoodShiftsDuringCalm = false;

        private readonly MonsterSpec spec;
        private readonly IRandom random;
        private readonly AlertModifiers modifiers;
        private readonly double extraWindow;
        private readonly int need;
        private readonly List<NoteEvent> notes = new List<NoteEvent>();
        private readonly List<LoopEvent> loops = new List<LoopEvent>();
        private double scheduledUntil;
        private Mood scheduleMood;
        private int nextIndex;
        private int loopIndexAtNow;
        private readonly int leadBeats;
        private readonly CalmBoosts boosts;
        private readonly int harmonyCombo;

        // ---- 몸짓 방식(CalmStyle.GestureAnswer) ----
        private readonly List<GestureCue> cues = new List<GestureCue>();
        private readonly double[] callPositions = new double[8];
        private readonly PhraseKind[] callKinds = new PhraseKind[8];
        private readonly double[] callHolds = new double[8];
        /// <summary>지금 길게 누르고 있는 몸짓(없으면 null).</summary>
        private NoteEvent holding;
        private readonly TasteCue[] lastTastes = new TasteCue[3];
        private readonly List<TasteCue> learnedTastes = new List<TasteCue>();
        private readonly PhraseKind[] motif = new PhraseKind[3];
        private readonly int[] recentKinds = { -1, -1, -1 };
        private readonly double[] recentTimes = new double[3];
        private int lastTasteCount;
        private double gestureSpb;
        private double cyclesUntil;
        private int cycleCount;
        private int closedCycles;
        private Mood gestureMood;
        /// <summary>앞 부름의 엇박 틀 번호(같은 틀이 잇달아 나오지 않게). 아직 없으면 -1.</summary>
        private int lastPattern = -1;

        public AlertGauge Alert { get; private set; }
        public double StartTime { get; private set; }
        /// <summary>준비 박이 시작된 시각.</summary>
        public double CountInStart { get; private set; }
        /// <summary>이 시각부터 노트를 보여 준다(준비 숫자가 끝난 때). 그 전에는 길에 노트를 그리지 않는다.</summary>
        public double NotesShowFrom { get; private set; }
        /// <summary>노트가 길 맨 위에서 판정선까지 오는 시간(초). 화면은 길 높이를 이 시간으로 나눠 떨어지는 빠르기를 정한다.</summary>
        public double ApproachSeconds { get; private set; }
        public double Calm { get; private set; }
        /// <summary>
        /// 밖에서 거는 편안함 배율(흔적 우두머리 보스전: 가시 갑옷 0.5, 방어를 깨면 2). 0 이하면 1로 본다.
        /// 왜 따로: 동료 능력 배율(CalmBoosts)은 시작 때 정해지지만, 보스 방어는 달래는 도중에 깨진다.
        /// </summary>
        public double ExtraGainScale { get; set; }
        public int Combo { get; private set; }
        public int BestCombo { get; private set; }
        public int PerfectCount { get; private set; }
        public int GoodCount { get; private set; }
        public int MissCount { get; private set; }
        public bool IsCompleted { get; private set; }
        /// <summary>(몸짓 방식) 편안함이 다 찼고, 지금 주고받기가 끝나면 달래기가 끝난다. 그동안 경계는 오르지 않는다.</summary>
        public bool CompletePending { get; private set; }
        public bool IsFailed { get; private set; }
        public bool IsHarmony { get { return Combo >= harmonyCombo; } }

        public CalmStyle Style { get; private set; }
        /// <summary>(몸짓 방식) 난이도 단계 규칙. 줄 방식은 null.</summary>
        public GestureTierRules Tier { get; private set; }
        /// <summary>플레이어 악기의 키 수(4·6·8). 몸짓 방식에서 누를 수 있는 가락 토막 수.</summary>
        public int KeyCount { get; private set; }
        /// <summary>(몸짓 방식) 괴물이 부른 몸짓들(지나간 것은 잠시 남았다 지워진다).</summary>
        public IReadOnlyList<GestureCue> Cues { get { return cues; } }
        /// <summary>(몸짓 방식) 마지막 누름의 취향 반응(앞에서 PlayOutcome.TasteCount개).</summary>
        public IReadOnlyList<TasteCue> LastTastes { get { return lastTastes; } }
        /// <summary>(몸짓 방식) 이번 달래기에서 알아낸 취향(처음 나온 순서).</summary>
        public IReadOnlyList<TasteCue> LearnedTastes { get { return learnedTastes; } }
        /// <summary>(몸짓 방식) 숨은 좋아하는 가락. 불어서 찾으면 MotifFound가 켜진다.</summary>
        public IReadOnlyList<PhraseKind> Motif { get { return motif; } }
        public bool MotifFound { get; private set; }
        /// <summary>(몸짓 방식) 도감으로 이미 아는 좋아하는 가락이면 화면에 보여 준다.</summary>
        public bool MotifKnown { get; set; }

        /// <summary>(몸짓 방식) 도감에서 꺼낸 취향을 "알아낸 취향"에 미리 넣는다.</summary>
        public void RememberTaste(TasteCue cue)
        {
            if (cue == TasteCue.None || learnedTastes.Contains(cue)) return;
            learnedTastes.Add(cue);
        }
        /// <summary>(몸짓 방식) 화면 효과용 시각들(판정 시계). 아직 없으면 -99.</summary>
        public double LastPhraseCleanAt { get; private set; } = -99;
        public double LastMotifAt { get; private set; } = -99;
        public double LastFreeAt { get; private set; } = -99;
        public int LastFreeTasteCount { get { return lastTasteCount; } }
        public double SecondsPerBeat { get { return gestureSpb; } }

        /// <summary>지금 화면에 보일 음표들(지나간 것은 잠시 남았다 지워진다).</summary>
        public IReadOnlyList<NoteEvent> Notes { get { return notes; } }

        /// <summary>예약된 배경 음악 바퀴들.</summary>
        public IReadOnlyList<LoopEvent> Loops { get { return loops; } }

        public double PerfectLimit { get { return PerfectWindow + extraWindow; } }
        public double GoodLimit { get { return GoodWindow + extraWindow; } }

        /// <param name="now">지금(초, 소리 시계).</param>
        /// <param name="day">며칠째인지. 첫 이틀은 필요한 음이 2개 적다.</param>
        /// <param name="extraWindow">판정 여유(초). 바람참새 동료 +0.04, 악기 공방 3레벨 +0.04.</param>
        public CalmSession(MonsterSpec spec, double now, int day, double extraWindow, AlertModifiers modifiers, IRandom random)
            : this(spec, now, day, extraWindow, modifiers, random, spec.StartMood)
        {
        }

        /// <summary>시작 기분을 정해서 연다. 노래 테스트(시험용 화면)가 괴물마다 모든 기분의 곡을 들어 볼 때 쓴다.</summary>
        public CalmSession(MonsterSpec spec, double now, int day, double extraWindow, AlertModifiers modifiers, IRandom random, Mood startMood)
            : this(spec, now, day, extraWindow, modifiers, random, startMood, CalmStyle.Lanes, default(CalmBoosts))
        {
        }

        /// <summary>방식(줄·몸짓)과 능력 도움(CalmBoosts)을 정해서 연다. 서식지는 이것을 쓴다.</summary>
        public CalmSession(MonsterSpec spec, double now, int day, double extraWindow, AlertModifiers modifiers, IRandom random, CalmStyle style, CalmBoosts boosts)
            : this(spec, now, day, extraWindow, modifiers, random, spec.StartMood, style, boosts)
        {
        }

        public CalmSession(MonsterSpec spec, double now, int day, double extraWindow, AlertModifiers modifiers, IRandom random, Mood startMood, CalmStyle style, CalmBoosts boosts)
        {
            this.spec = spec;
            KeyCount = boosts.KeyCount <= 0 ? 4 : Math.Max(4, Math.Min(GestureRules.KindTotal, boosts.KeyCount));
            Style = style;
            this.boosts = boosts;
            harmonyCombo = Math.Max(3, HarmonyCombo - Math.Max(0, boosts.HarmonyComboCut));
            this.random = random;
            this.modifiers = modifiers;
            this.extraWindow = Math.Max(0, extraWindow);
            Alert = new AlertGauge();
            scheduleMood = startMood;
            var first = ChartFor(scheduleMood);
            gestureMood = startMood;
            gestureSpb = first.SecondsPerBeat;
            if (style == CalmStyle.GestureAnswer)
            {
                // 라비 등급(★1~5)이 난이도를 정한다. 등급은 곡 난이도와 같게 맞춰 두었다(테스트로 확인).
                int grade = spec.Grade > 0 ? spec.Grade : (first.Song != null ? first.Song.Difficulty : 2);
                Tier = GestureRules.ForGrade(grade, first.Bpm);
                TamingStarRules.Apply(Tier);
                // 라비가 부르는 몸짓은 플레이어 악기 키로 누를 수 있는 것까지만.
                Tier.KindCount = Math.Min(Tier.KindCount, KeyCount);
                this.extraWindow = Math.Max(0, extraWindow) + (Tier.Window - GoodWindow);
                GestureRules.FavoriteMotif(spec.Id, startMood, motif);
                need = GestureNeedFor(spec, Tier, first.SecondsPerBeat, day);
            }
            else need = NeedFor(spec, first, day);
            Calm = Math.Max(0, Math.Min(99, boosts.StartCalm));
            // 준비 박(숫자 4·3·2·1) 동안에는 노트가 보이지 않게 한다(시험 소감: 숫자를 세는데 노트가 벌써 내려옴).
            // 그래서 숫자가 끝난 뒤 "다가오는 박"(LeadBeats) 동안 첫 노트가 길 맨 위에서 판정선까지 내려온다.
            // 이 동안에도 박자 소리는 이어서 친다.
            // 몸짓 방식(반주 없음)은 내려오는 노트가 없으니 기다리지 않는다: "1" 바로 다음 박에 라비가 부른다. 예전엔 숫자가 끝나고 2~4박이 비어
            // 언제 시작하는지 알 수 없었고, 그 박 수가 셋이면 마디 첫 박 북도 어긋났다.
            leadBeats = GestureRules.UsesChordIntro(style) ? LeadBeatsFor(first.SecondsPerBeat) : 0;
            CountInStart = now;
            NotesShowFrom = now + MoodMelodies.CountInBeats * first.SecondsPerBeat;
            ApproachSeconds = leadBeats * first.SecondsPerBeat;
            StartTime = NotesShowFrom + ApproachSeconds;
            // 준비 박도 같은 빠르기로 깔아 준다(박자를 귀로 먼저 익히게).
            loops.Add(new LoopEvent { StartTime = now, Chart = CountInChart(first, MoodMelodies.CountInBeats + leadBeats) });
            scheduledUntil = StartTime;
            cyclesUntil = StartTime;
            // 첫 바퀴는 바로 만들어 둔다(준비 박 동안 화면에 흘러들어오게).
            Schedule(StartTime);
        }

        /// <summary>다 맞혔을 때 편안함이 다 차는 음표 수.</summary>
        public int Need { get { return need; } }

        /// <summary>
        /// 편안함이 다 차는 음표 수. 리듬이 이 게임의 중심이라, 완벽하게 쳐도 곡을 어느 정도 듣게
        /// 괴물마다 목표 시간(약한 괴물 12초 ~ 드문 괴물 27초)에 그 악보의 음표 밀도를 곱해 정한다.
        /// 너무 빽빽한 곡은 CalmNeed의 3배에서 멈추고, 첫 이틀은 25% 적다.
        /// </summary>
        public static int NeedFor(MonsterSpec spec, MoodChart chart, int day)
        {
            double density = chart.LoopSeconds > 0 ? chart.Notes.Length / chart.LoopSeconds : 1;
            double target = 12 + 3 * Math.Max(0, spec.CalmNeed - 5);
            double n = Math.Round(density * target);
            n = Math.Max(spec.CalmNeed, Math.Min(spec.CalmNeed * 3, n));
            if (day <= 2) n = Math.Round(n * 0.75);
            return Math.Max(4, (int)n);
        }

        /// <summary>지금 연주 중인 기분(화면 표시용).</summary>
        public Mood CurrentMood
        {
            get { return loops.Count > loopIndexAtNow ? loops[loopIndexAtNow].Chart.Mood : spec.StartMood; }
        }

        public MoodChart CurrentChart
        {
            get { return loops[Math.Min(loopIndexAtNow, loops.Count - 1)].Chart; }
        }

        public bool IsCountingDown(double now)
        {
            return now < StartTime;
        }

        /// <summary>준비 박이 몇 박 남았는지(4, 3, 2, 1). 끝났으면 0.</summary>
        public int CountInLeft(double now)
        {
            if (now >= NotesShowFrom || now < CountInStart) return 0;
            return (int)Math.Ceiling((NotesShowFrom - now) / loops[0].Chart.SecondsPerBeat);
        }

        /// <summary>노트가 다가오는 시간을 맞출 박 수: 약 1.6초 이상이 되는 가장 작은 박 수(2~4박).
        /// 4박을 넘기지 않는 이유: 시작이 너무 늦어지지 않게.</summary>
        public static int LeadBeatsFor(double secondsPerBeat)
        {
            int beats = (int)Math.Ceiling(MinApproachSeconds / secondsPerBeat);
            return Math.Max(2, Math.Min(4, beats));
        }

        /// <summary>노트가 다가오는 최소 시간(초). 이보다 짧으면 읽을 틈이 없다.</summary>
        public const double MinApproachSeconds = 1.6;

        public TickReport Tick(double now)
        {
            var r = TickCore(now);
            r.Completed = IsCompleted && !IsFailed && !r.Failed;
            return r;
        }

        private TickReport TickCore(double now)
        {
            var r = new TickReport();
            if (IsFailed || IsCompleted) return r;
            Schedule(now);

            // 바퀴가 넘어갔는지(기분 바뀜 알림)
            while (loopIndexAtNow + 1 < loops.Count && now >= loops[loopIndexAtNow + 1].StartTime)
            {
                var before = loops[loopIndexAtNow].Chart.Mood;
                loopIndexAtNow++;
                if (loopIndexAtNow > 1 && loops[loopIndexAtNow].Chart.Mood != before) r.MoodChanged = true;
            }

            foreach (var n in notes)
            {
                // 쉬움(자리 안 따짐)은 마디 끝까지 기다렸다가 놓침으로 친다. 같은 가락을 다른 박에 불어도 맞힐 수 있게.
                double missAt = Tier != null && !Tier.Exact && n.Cycle >= 0 ? CycleStart(n.Cycle + 1) - 0.02 : n.Time + GoodLimit;
                if (n.Judged || now <= missAt) continue;
                n.Judged = true;
                n.Result = Judgement.Miss;
                r.Misses++;
                BreakCombo();
                MissCount++;
                if (!IsWarmup(n) && AddAlert(Tier != null ? Tier.MissPenalty : AlertPenalty.MissedBeat))
                {
                    r.Failed = true;
                    return r;
                }
            }
            if (holding != null && now >= holding.HoldEndAt)
            {
                FinishHold(now);
                r.HoldDone = true;
            }
            if (Style == CalmStyle.GestureAnswer) CloseCycles(now, ref r);
            if (IsCompleted) return r;
            // 지나간 음표·몸짓을 지운다. 람다(RemoveAll)는 매 프레임 메모리를 새로 써서 뒤에서부터 지운다(작업 규칙 1번).
            // 몸짓 방식은 주고받기가 닫힐 때까지(CloseCycles가 맞힘을 셀 때까지) 남겨 둔다.
            for (int i = notes.Count - 1; i >= 0; i--)
            {
                var n = notes[i];
                if (n.Judged && now > n.Time + 0.6 && n.Cycle < closedCycles) notes.RemoveAt(i);
            }
            double cueLife = GestureRules.CycleBeats * gestureSpb;
            for (int i = cues.Count - 1; i >= 0; i--)
            {
                if (now > cues[i].Time + cueLife) cues.RemoveAt(i);
            }
            return r;
        }

        /// <param name="note">0 도, 1 레, 2 미, 3 솔.</param>
        public PlayOutcome Play(int note, double now)
        {
            var o = new PlayOutcome { Judgement = Judgement.Ignored };
            if (IsFailed || IsCompleted || now < StartTime - GoodLimit) return o;
            if (Style == CalmStyle.GestureAnswer) return PlayGesture(note, now);

            NoteEvent target = null;
            double best = double.MaxValue;
            foreach (var n in notes)
            {
                if (n.Judged) continue;
                double d = Math.Abs(now - n.Time);
                if (d < best)
                {
                    best = d;
                    target = n;
                }
            }

            if (target == null || best > StrayWindow)
            {
                o.Judgement = Judgement.Stray;
                o.Failed = AddAlert(AlertPenalty.Stray);
                return o;
            }

            o.Offset = now - target.Time;
            target.Judged = true;
            bool warm = IsWarmup(target);

            if (best > GoodLimit)
            {
                target.Result = o.Judgement = Judgement.Miss;
                MissCount++;
                BreakCombo();
                o.Failed = !warm && AddAlert(AlertPenalty.WrongTiming);
                return o;
            }
            if (note != target.Note)
            {
                target.Result = o.Judgement = Judgement.WrongNote;
                MissCount++;
                BreakCombo();
                o.Failed = !warm && AddAlert(AlertPenalty.WrongNote);
                return o;
            }

            bool perfect = best <= PerfectLimit;
            target.Result = o.Judgement = perfect ? Judgement.Perfect : Judgement.Good;
            if (perfect) PerfectCount++;
            else GoodCount++;
            Combo++;
            if (Combo > BestCombo) BestCombo = Combo;
            double gain = NoteGain() * (perfect ? 1.0 : GoodRatio);
            Calm = Math.Min(100, Calm + gain);
            // 어울림 중에는 괴물이 같이 노래해서 경계가 조금씩 풀린다.
            if (IsHarmony) Alert.Decay(2);
            if (Calm >= 100)
            {
                IsCompleted = true;
                o.Completed = true;
            }
            return o;
        }

        /// <summary>달래는 중 괴물에게서 너무 멀어졌을 때 등, 밖에서 경계를 올린다. 실패하면 true.</summary>
        public bool AddAlertFromOutside(double amount)
        {
            return RaiseAlert(amount);
        }

        /// <summary>남은 "실수 봐주기" 수(상점 악보 받침, GearShopRules.Forgives). 연주 실수로 경계가 오를 때 하나씩 쓴다.</summary>
        public int ForgivesLeft { get; set; }
        /// <summary>이번 테이밍에서 봐준 실수 수. 화면이 늘어난 것을 보고 알린다.</summary>
        public int ForgivenCount { get; private set; }

        private bool IsWarmup(NoteEvent n)
        {
            return n.Index < WarmupNotes;
        }

        private void BreakCombo()
        {
            Combo = 0;
        }

        /// <summary>연주 실수로 오르는 경계. 봐주기가 남았으면 한 번 쓰고 오르지 않는다(발소리·멀어짐은 RaiseAlert로 바로).</summary>
        private bool AddAlert(double amount)
        {
            if (amount > 0 && !IsFailed && !CompletePending && ForgivesLeft > 0)
            {
                ForgivesLeft--;
                ForgivenCount++;
                return false;
            }
            return RaiseAlert(amount);
        }

        private bool RaiseAlert(double amount)
        {
            // 편안함이 다 차서 마디 끝을 기다리는 동안은 경계가 오르지 않는다(다 찬 뒤 마지막 박 실수로 실패하지 않게).
            if (amount <= 0 || IsFailed || CompletePending) return IsFailed;
            if (Alert.Add(amount, modifiers)) IsFailed = true;
            return IsFailed;
        }

        /// <summary>지금부터 LookAhead초 앞까지 악보 바퀴를 이어 붙인다.</summary>
        private void Schedule(double now)
        {
            while (scheduledUntil < now + LookAhead)
            {
                // 스위치(MoodShiftsDuringCalm)가 켜져 있으면 두 번째 바퀴부터 기분이 바뀔 수 있다(드문 괴물이 더 잘 바뀐다). 사나운 괴물은 늘 화나 있다.
                bool firstLoop = loops.Count == 1;
                if (MoodShiftsDuringCalm && !firstLoop && !spec.IsFierce && random.NextDouble() < (spec.IsRare ? 0.5 : 0.3))
                    scheduleMood = scheduleMood == Mood.Anxious ? Mood.Curious : Mood.Anxious;
                var chart = ChartFor(scheduleMood);
                double start = scheduledUntil;
                loops.Add(new LoopEvent { StartTime = start, Chart = chart });
                if (Style == CalmStyle.Lanes)
                {
                    foreach (var cn in chart.Notes)
                        notes.Add(new NoteEvent { Time = start + cn.Beat * chart.SecondsPerBeat, Note = cn.Note, Index = nextIndex++ });
                }
                scheduledUntil = start + chart.LoopSeconds;
            }
            if (Style == CalmStyle.GestureAnswer) ScheduleCycles(now);
        }

        // ================= 몸짓 방식(CalmStyle.GestureAnswer) =================

        /// <summary>
        /// 몸짓 방식에서 편안함이 다 차는 "맞힌 몸짓" 수. 줄 방식처럼 괴물마다 목표 시간(12~27초)을 두되,
        /// 반은 괴물이 부르는 마디라 대답 수는 주고받기 수 × 평균 몸짓 수로 센다. 첫 이틀은 25% 적다.
        /// </summary>
        public static int GestureNeedFor(MonsterSpec spec, GestureTierRules tier, double secondsPerBeat, int day)
        {
            double target = 12 + 3 * Math.Max(0, spec.CalmNeed - 5);
            double cycleSeconds = GestureRules.CycleBeats * Math.Max(0.2, secondsPerBeat);
            double avg = (tier.MinGestures + tier.MaxGestures) * 0.5;
            double n = Math.Round(target / cycleSeconds * avg);
            if (day <= 2) n = Math.Round(n * 0.75);
            // 너무 금방 끝나면 곡을 듣기도 전에 끝난다. 적어도 몸짓 5개는 대답하게 한다.
            return Math.Max(5, (int)n);
        }

        /// <summary>맞힌 음 하나가 채우는 편안함(%).</summary>
        private double NoteGain()
        {
            double mult = boosts.GainMultiplier > 0 ? boosts.GainMultiplier : 1.0;
            return 100.0 / need * (IsHarmony ? HarmonyBonus : 1.0) * mult * (ExtraGainScale > 0 ? ExtraGainScale : 1.0);
        }

        /// <summary>몇 번째 주고받기의 시작 시각.</summary>
        public double CycleStart(int cycle)
        {
            return StartTime + cycle * GestureRules.CycleBeats * gestureSpb;
        }

        /// <summary>
        /// 부름과 대답 사이 세기 마디라면 남은 박 수(4·3·2·1), 아니면 0. 화면의 큰 숫자와 세기 소리가 쓴다.
        /// </summary>
        public int AnswerCountLeft(double now)
        {
            if (Style != CalmStyle.GestureAnswer || GestureRules.GapBeats <= 0 || now < StartTime) return 0;
            int cycle;
            double beat = CycleBeat(now, out cycle);
            if (beat < GestureRules.CallBeats || beat >= GestureRules.AnswerStart) return 0;
            return GestureRules.AnswerStart - (int)Math.Floor(beat);
        }

        /// <summary>몇 번째 주고받기의 세기 마디가 시작하는 시각.</summary>
        public double CountInStartOf(int cycle)
        {
            return CycleStart(cycle) + GestureRules.CallBeats * gestureSpb;
        }

        /// <summary>지금이 몇 번째 주고받기의 몇 박째인지(준비 중이면 음수 박).</summary>
        public double CycleBeat(double now, out int cycle)
        {
            double beats = (now - StartTime) / gestureSpb;
            cycle = (int)Math.Floor(beats / GestureRules.CycleBeats);
            return beats - cycle * GestureRules.CycleBeats;
        }

        private void ScheduleCycles(double now)
        {
            double cycleSeconds = GestureRules.CycleBeats * gestureSpb;
            while (cyclesUntil < now + LookAhead)
            {
                int cycle = cycleCount++;
                double start = cyclesUntil;
                int n = TamingStarRules.BuildCall(Tier, gestureMood, Calm / 100.0, random, callPositions, callKinds, ref lastPattern);
                GestureRules.AssignHolds(Tier, callPositions, n, random, callHolds);
                for (int i = 0; i < n; i++)
                {
                    double beat = callPositions[i];
                    cues.Add(new GestureCue { Time = start + beat * gestureSpb, Kind = callKinds[i], Beat = beat, Cycle = cycle, HoldBeats = callHolds[i] });
                    notes.Add(new NoteEvent
                    {
                        Time = start + (GestureRules.AnswerStart + beat) * gestureSpb,
                        Note = (int)callKinds[i],
                        Index = nextIndex++,
                        Cycle = cycle,
                        Beat = beat,
                        HoldBeats = callHolds[i],
                    });
                }
                cyclesUntil = start + cycleSeconds;
            }
        }

        /// <summary>대답 마디가 끝난 주고받기를 닫는다. 모두 맞혔으면 더 채운다.</summary>
        private void CloseCycles(double now, ref TickReport r)
        {
            while (closedCycles < cycleCount && now > CycleStart(closedCycles + 1) - 0.01)
            {
                int cycle = closedCycles++;
                if (CompletePending)
                {
                    // 편안함이 다 찬 주고받기가 끝났다: 여기서 달래기를 끝낸다(남은 마디는 열지 않는다).
                    CompletePending = false;
                    IsCompleted = true; // 끝 소리는 화면이 성공 처리에서 낸다(마디 맞힘 소리와 겹치지 않게 PhraseEnded는 안 올린다)
                    return;
                }
                bool any = false, clean = true;
                foreach (var n in notes)
                {
                    if (n.Cycle != cycle) continue;
                    any = true;
                    if ((n.Result != Judgement.Perfect && n.Result != Judgement.Good) || n.HoldBroken) clean = false;
                }
                if (!any) continue;
                r.PhraseEnded = true;
                r.PhraseClean = clean;
                if (clean)
                {
                    AddCalm(NoteGain() * GestureRules.PhraseBonus);
                    LastPhraseCleanAt = now;
                }
            }
        }

        private void AddCalm(double amount)
        {
            Calm = Math.Min(100, Calm + Math.Max(0, amount));
            if (Calm < 100) return;
            // 몸짓 방식은 지금 주고받기(대답 마디)가 끝날 때 끝낸다(CloseCycles). 왜: 다 차는 순간 끝내니 연주 중간에 갑자기 끊겼다(시험 소감).
            if (Style == CalmStyle.GestureAnswer && GestureRules.FinishAtCycleEnd) CompletePending = true;
            else IsCompleted = true;
        }

        private PlayOutcome PlayGesture(int note, double now)
        {
            var o = new PlayOutcome { Judgement = Judgement.Ignored };
            var kind = (PhraseKind)Math.Max(0, Math.Min(KeyCount - 1, note));
            int cycle;
            double beat = CycleBeat(now, out cycle);
            // 대답 마디(세기 마디 뒤 4박). 판정 폭만큼 앞에서 누른 것도 대답으로 본다.
            bool inAnswer = beat >= GestureRules.AnswerStart - GoodLimit / gestureSpb;
            // 세기 마디(4·3·2·1) 중에 누른 것은 벌점 없이 소리만 낸다(대답을 미리 연습해 보는 손을 막지 않게).
            bool inCountIn = beat >= GestureRules.CallBeats;

            NoteEvent target = null;
            double best = double.MaxValue;
            foreach (var n in notes)
            {
                if (n.Judged) continue;
                double d = Math.Abs(now - n.Time);
                if (d < best)
                {
                    best = d;
                    target = n;
                }
            }
            // 빠른 곡에서는 반 박(140 BPM이면 0.21초) 이웃의 판정 폭이 서로 겹친다. 누른 키와 같은 몸짓이 폭 안에 있으면 더 가까운
            // 다른 몸짓보다 먼저 고른다. 안 그러면 조금 늦게 누른 맞는 키가 다음 몸짓을 "틀림"으로 먹는다.
            if (target != null && target.Note != note)
            {
                double bestSame = GoodLimit;
                foreach (var n in notes)
                {
                    if (n.Judged || n.Note != note) continue;
                    double d = Math.Abs(now - n.Time);
                    if (d > bestSame) continue;
                    bestSame = best = d;
                    target = n;
                }
            }
            bool near = target != null && best <= GoodLimit;

            if (near && target.Note == note)
            {
                Hit(target, best <= PerfectLimit, now, ref o);
                Remember(kind, now);
                CheckMotif(ref o, now);
                return o;
            }
            if (near && target.Note != note)
            {
                // 이웃 몸짓 키를 조금 늦게·일찍 누른 것: 바로 앞(막 놓친) 또는 바로 뒤 몸짓이 이 키면, 지금 몸짓을 "틀림"으로 먹지 않고
                // 늦음·빠름으로만 알린다. 왜: 한 박 늦으면 그 키가 반 박 뒤 몸짓 판정 폭에 들어가 뒤 몸짓까지 잃어,
                // 한 번 틀리면 뒤를 복구할 수 없었다(시험 소감). 앞 몸짓은 이미 놓침 벌점을 받았으므로 더 벌하지 않는다.
                NoteEvent neighbor = NeighborWithKey(note, now, target);
                if (neighbor != null)
                {
                    o.Judgement = Judgement.Stray;
                    o.Offset = now - neighbor.Time;
                    if (neighbor.Time > now && !neighbor.Judged) o.Failed = AddAlert(Tier.OffBeatPenalty);
                    Remember(kind, now);
                    return o;
                }
            }
            if (near && Tier.Exact)
            {
                o.Offset = now - target.Time;
                target.Judged = true;
                target.Result = o.Judgement = Judgement.WrongNote;
                MissCount++;
                BreakCombo();
                o.Failed = !IsWarmup(target) && AddAlert(Tier.WrongPenalty);
                Remember(kind, now);
                return o;
            }

            bool onGrid = Math.Abs(beat * 2 - Math.Round(beat * 2)) * 0.5 * gestureSpb <= Math.Max(0.09, GoodLimit * 0.7);
            if (!inAnswer)
            {
                // 괴물이 부르는 중에 끼어들었다. 쉬움은 벌점 없이 소리만 난다.
                // 세기 마디는 판정 없이 지나간다(가락 소리만 난다).
                if (inCountIn)
                {
                    // 대답 첫 박 바로 앞(반 박 안)에 누른 것은 대답을 하려다 일찍 누른 것이다. 벌점 없이 "너무 빨라요"만 알린다.
                    // 왜: 예전엔 아무 표시 없이 버려져, 소리는 나는데 몸짓이 안 들어가 성공이 안 났다(솜털쥐 로그: 네 번 모두 0.15~0.25초 일찍).
                    double toAnswer = (beat - GestureRules.AnswerStart) * gestureSpb;
                    if (toAnswer >= -EarlyAnswerHintBeats * gestureSpb)
                    {
                        o.Judgement = Judgement.Stray;
                        o.Offset = toAnswer;
                    }
                    return o;
                }
                o.Judgement = Judgement.Interrupt;
                o.Failed = AddAlert(Tier.InterruptPenalty);
                return o;
            }
            if (!Tier.Exact && onGrid)
            {
                // 쉬움: 이 마디의 같은 몸짓이면 자리가 달라도 맞힌 것으로 본다.
                foreach (var n in notes)
                {
                    if (n.Judged || n.Cycle != cycle || n.Note != note) continue;
                    Hit(n, false, now, ref o);
                    Remember(kind, now);
                    CheckMotif(ref o, now);
                    return o;
                }
            }
            if (!onGrid)
            {
                o.Judgement = Judgement.Stray;
                // 가장 가까운 반 박보다 얼마나 빠르고 늦었는지(화면이 "너무 빨라요/늦어요"로 알려 다음 박을 고칠 수 있게).
                o.Offset = (beat - Math.Round(beat * 2) * 0.5) * gestureSpb;
                o.Failed = AddAlert(Tier.OffBeatPenalty);
                return o;
            }

            // 빈 박에 더한 가락: 기분 취향으로 판단한다(3번 방식의 즉흥 연주).
            double gap = recentKinds[0] >= 0 ? (now - recentTimes[0]) / gestureSpb : 99;
            lastTasteCount = GestureRules.Taste(gestureMood, kind, recentKinds[0], recentKinds[1], gap, lastTastes);
            int likes = 0, dislikes = 0;
            for (int i = 0; i < lastTasteCount; i++)
            {
                if (GestureRules.IsLike(lastTastes[i])) likes++;
                else dislikes++;
                if (!learnedTastes.Contains(lastTastes[i])) learnedTastes.Add(lastTastes[i]);
            }
            o.Judgement = Judgement.Free;
            o.TasteCount = lastTasteCount;
            LastFreeAt = now;
            Remember(kind, now);
            // 속성이 좋아하는 가락(ElementRules, 기능 스위치가 켜졌을 때만)은 좋아함 반 개만큼 더 찬다.
            double elementLike = ElementRules.Enabled && spec != null ? ElementRules.FavoriteBonus(spec.Element, kind) : 0;
            double gain = dislikes > 0 ? 0 : NoteGain() * (GestureRules.FreeGain + GestureRules.FreeLikeGain * (likes + elementLike));
            AddCalm(gain);
            if (dislikes > 0 && AddAlert(Tier.DislikePenalty * dislikes))
            {
                o.Failed = true;
                return o;
            }
            CheckMotif(ref o, now);
            o.Completed = IsCompleted;
            return o;
        }

        /// <summary>
        /// target 말고, 이 키(note)를 쓰는 바로 옆 몸짓(막 놓친 앞 몸짓 또는 곧 올 뒤 몸짓)을 찾는다. GestureRules.NeighborGrace초 안만.
        /// </summary>
        private NoteEvent NeighborWithKey(int note, double now, NoteEvent target)
        {
            NoteEvent best = null;
            double bestD = double.MaxValue;
            foreach (var n in notes)
            {
                if (n == target || n.Note != note) continue;
                bool passedMiss = n.Judged && n.Result == Judgement.Miss && n.Time < now;
                bool upcoming = !n.Judged && n.Time > now;
                if (!passedMiss && !upcoming) continue;
                double d = Math.Abs(now - n.Time);
                if (d <= GestureRules.NeighborGrace && d < bestD)
                {
                    bestD = d;
                    best = n;
                }
            }
            return best;
        }

        private void Hit(NoteEvent target, bool perfect, double now, ref PlayOutcome o)
        {
            o.Offset = now - target.Time;
            target.Judged = true;
            target.Result = o.Judgement = perfect ? Judgement.Perfect : Judgement.Good;
            if (perfect) PerfectCount++;
            else GoodCount++;
            Combo++;
            if (Combo > BestCombo) BestCombo = Combo;
            AddCalm(NoteGain() * (perfect ? 1.0 : GoodRatio));
            if (IsHarmony) Alert.Decay(2);
            if (target.IsHold)
            {
                // 길게 누르기: 누른 때부터 HoldBeats 박 동안 이어 불어야 한다(쉬움은 다른 박에 눌러도 그때부터 센다).
                if (holding != null) FinishHold(now);
                holding = target;
                target.HoldEndAt = now + target.HoldBeats * gestureSpb;
                LastHoldStartAt = now;
            }
            o.Completed = IsCompleted;
        }

        /// <summary>지금 길게 누르고 있는 몸짓(화면이 이어지는 막대를 그린다). 없으면 null.</summary>
        public NoteEvent Holding { get { return holding; } }
        public double LastHoldStartAt { get; private set; } = -99;
        public double LastHoldDoneAt { get; private set; } = -99;
        public double LastHoldBrokenAt { get; private set; } = -99;

        private void FinishHold(double now)
        {
            if (holding == null) return;
            holding.HoldDone = true;
            holding = null;
            LastHoldDoneAt = now;
            AddCalm(NoteGain() * GestureRules.HoldBonus);
        }

        /// <summary>
        /// 키를 뗐다. 길게 누르는 몸짓을 하던 키면 끝까지 이었는지 본다.
        /// 끝 조금 전(HoldReleaseGrace 박)까지 이었으면 다 이은 것으로 치고, 더 일찍 떼면 끊긴 것(경계 조금, 콤보 끊김, 쉬움은 벌 없음).
        /// </summary>
        public PlayOutcome Release(int note, double now)
        {
            var o = new PlayOutcome { Judgement = Judgement.Ignored };
            if (holding == null || holding.Note != note || IsFailed || IsCompleted) return o;
            if (now >= holding.HoldEndAt - GestureRules.HoldReleaseGrace * gestureSpb)
            {
                FinishHold(now);
                o.Judgement = Judgement.HoldDone;
                o.Completed = IsCompleted;
                return o;
            }
            holding.HoldBroken = true;
            holding = null;
            LastHoldBrokenAt = now;
            o.Judgement = Judgement.HoldBroken;
            if (Tier != null && Tier.Exact)
            {
                BreakCombo();
                o.Failed = AddAlert(Tier.MissPenalty * 0.5);
            }
            return o;
        }

        private void Remember(PhraseKind kind, double now)
        {
            recentKinds[2] = recentKinds[1];
            recentKinds[1] = recentKinds[0];
            recentKinds[0] = (int)kind;
            recentTimes[2] = recentTimes[1];
            recentTimes[1] = recentTimes[0];
            recentTimes[0] = now;
        }

        /// <summary>최근 세 가락이 숨은 좋아하는 가락이면 크게 채운다. 한 번 찾은 뒤에도 다시 불면 또 채운다.</summary>
        private void CheckMotif(ref PlayOutcome o, double now)
        {
            if (IsCompleted) return;
            if (recentKinds[2] != (int)motif[0] || recentKinds[1] != (int)motif[1] || recentKinds[0] != (int)motif[2]) return;
            if ((recentTimes[0] - recentTimes[2]) / gestureSpb > GestureRules.MotifBeats) return;
            MotifFound = true;
            o.Motif = true;
            LastMotifAt = now;
            Alert.Decay(GestureRules.MotifAlertRelief);
            AddCalm(GestureRules.MotifCalm);
            // 같은 세 가락이 겹쳐서 바로 또 잡히지 않게 기억을 비운다.
            recentKinds[0] = recentKinds[1] = recentKinds[2] = -1;
            o.Completed = IsCompleted;
        }

        /// <summary>
        /// 이 라비의 악보. 몸짓 방식은 빠르기만 별마다 정한 값(TamingStarRules)으로 바꾼 것을 쓴다. 테마 곡 자체는 그대로다.
        /// </summary>
        private MoodChart ChartFor(Mood mood)
        {
            var chart = MoodMelodies.ForSpecies(spec.Id, mood);
            if (Style == CalmStyle.GestureAnswer)
                chart.Bpm = TamingStarRules.BpmFor(spec.Grade > 0 ? spec.Grade : (chart.Song != null ? chart.Song.Difficulty : 2), chart.Bpm);
            return chart;
        }

        private static MoodChart CountInChart(MoodChart like, int beats)
        {
            return new MoodChart { Mood = like.Mood, Bpm = like.Bpm, LoopBeats = beats, Notes = new ChartNote[0], IsCountIn = true, Song = like.Song };
        }
    }
}
