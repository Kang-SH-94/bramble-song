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
    }

    public struct PlayOutcome
    {
        public Judgement Judgement;
        /// <summary>누른 시각 - 음표 시각(초). 음수면 빠름, 양수면 느림.</summary>
        public double Offset;
        public bool Completed;
        public bool Failed;
    }

    public struct TickReport
    {
        public int Misses;
        public bool Failed;
        /// <summary>이번 Tick에서 새 바퀴로 넘어가며 기분이 바뀌었다.</summary>
        public bool MoodChanged;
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

        public AlertGauge Alert { get; private set; }
        public double StartTime { get; private set; }
        /// <summary>준비 박이 시작된 시각.</summary>
        public double CountInStart { get; private set; }
        /// <summary>이 시각부터 노트를 보여 준다(준비 숫자가 끝난 때). 그 전에는 길에 노트를 그리지 않는다.</summary>
        public double NotesShowFrom { get; private set; }
        /// <summary>노트가 길 맨 위에서 판정선까지 오는 시간(초). 화면은 길 높이를 이 시간으로 나눠 떨어지는 빠르기를 정한다.</summary>
        public double ApproachSeconds { get; private set; }
        public double Calm { get; private set; }
        public int Combo { get; private set; }
        public int BestCombo { get; private set; }
        public int PerfectCount { get; private set; }
        public int GoodCount { get; private set; }
        public int MissCount { get; private set; }
        public bool IsCompleted { get; private set; }
        public bool IsFailed { get; private set; }
        public bool IsHarmony { get { return Combo >= HarmonyCombo; } }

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
        {
            this.spec = spec;
            this.random = random;
            this.modifiers = modifiers;
            this.extraWindow = Math.Max(0, extraWindow);
            Alert = new AlertGauge();
            scheduleMood = startMood;
            var first = MoodMelodies.ForSpecies(spec.Id, scheduleMood);
            need = NeedFor(spec, first, day);
            // 준비 박(숫자 4·3·2·1) 동안에는 노트가 보이지 않게 한다(시험 소감: 숫자를 세는데 노트가 벌써 내려옴).
            // 그래서 숫자가 끝난 뒤 "다가오는 박"(LeadBeats) 동안 첫 노트가 길 맨 위에서 판정선까지 내려온다.
            // 이 동안에도 박자 소리는 이어서 친다.
            leadBeats = LeadBeatsFor(first.SecondsPerBeat);
            CountInStart = now;
            NotesShowFrom = now + MoodMelodies.CountInBeats * first.SecondsPerBeat;
            ApproachSeconds = leadBeats * first.SecondsPerBeat;
            StartTime = NotesShowFrom + ApproachSeconds;
            // 준비 박도 같은 빠르기로 깔아 준다(박자를 귀로 먼저 익히게).
            loops.Add(new LoopEvent { StartTime = now, Chart = CountInChart(first, MoodMelodies.CountInBeats + leadBeats) });
            scheduledUntil = StartTime;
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
        /// 4박을 넘기지 않는 이유: 준비 박 소리(4박 + 이 박)가 소리 예약 자리 8개 안에 들어가야 한다(AudioService.ScheduledVoices).</summary>
        public static int LeadBeatsFor(double secondsPerBeat)
        {
            int beats = (int)Math.Ceiling(MinApproachSeconds / secondsPerBeat);
            return Math.Max(2, Math.Min(4, beats));
        }

        /// <summary>노트가 다가오는 최소 시간(초). 이보다 짧으면 읽을 틈이 없다.</summary>
        public const double MinApproachSeconds = 1.6;

        public TickReport Tick(double now)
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
                if (n.Judged || now <= n.Time + GoodLimit) continue;
                n.Judged = true;
                n.Result = Judgement.Miss;
                r.Misses++;
                BreakCombo();
                MissCount++;
                if (!IsWarmup(n) && AddAlert(AlertPenalty.MissedBeat))
                {
                    r.Failed = true;
                    return r;
                }
            }
            notes.RemoveAll(n => n.Judged && now > n.Time + 0.6);
            return r;
        }

        /// <param name="note">0 도, 1 레, 2 미, 3 솔.</param>
        public PlayOutcome Play(int note, double now)
        {
            var o = new PlayOutcome { Judgement = Judgement.Ignored };
            if (IsFailed || IsCompleted || now < StartTime - GoodLimit) return o;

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
            double gain = 100.0 / need * (perfect ? 1.0 : GoodRatio) * (IsHarmony ? HarmonyBonus : 1.0);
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
            return AddAlert(amount);
        }

        private bool IsWarmup(NoteEvent n)
        {
            return n.Index < WarmupNotes;
        }

        private void BreakCombo()
        {
            Combo = 0;
        }

        private bool AddAlert(double amount)
        {
            if (amount <= 0 || IsFailed) return IsFailed;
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
                var chart = MoodMelodies.ForSpecies(spec.Id, scheduleMood);
                double start = scheduledUntil;
                loops.Add(new LoopEvent { StartTime = start, Chart = chart });
                foreach (var cn in chart.Notes)
                    notes.Add(new NoteEvent { Time = start + cn.Beat * chart.SecondsPerBeat, Note = cn.Note, Index = nextIndex++ });
                scheduledUntil = start + chart.LoopSeconds;
            }
        }

        private static MoodChart CountInChart(MoodChart like, int beats)
        {
            return new MoodChart { Mood = like.Mood, Bpm = like.Bpm, LoopBeats = beats, Notes = new ChartNote[0], IsCountIn = true, Song = like.Song };
        }
    }
}
