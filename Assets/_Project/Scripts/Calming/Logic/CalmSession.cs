// 역할: 달래기 미니게임 한 번의 규칙(준비 시간, 연습 박자, 박자 판정, 가락, 편안함, 기분 바뀜).
// 붙이는 곳: 없음 (엔진 없는 규칙 코드). 화면 쪽은 매 프레임 Tick(지금 시간)을 부르고, 키를 누르면 Play를 부른다.
// 실패하면 IsFailed가 켜지고 그 뒤로는 아무것도 하지 않는다. 부르는 쪽은 결과를 보고 바로 빠져나온다 (작업 규칙 2번).
using System;

namespace BrambleSong.Logic
{
    public enum PlayResult
    {
        Ignored = 0,      // 준비 시간이거나 이미 끝남
        WrongTiming = 1,  // 박자가 안 맞음
        WrongNote = 2,    // 다른 음
        Good = 3,         // 맞음
        Completed = 4,    // 맞았고 편안함이 다 찼다
        MoodChanged = 5,  // 맞았고 가락 한 바퀴가 끝나 기분이 바뀌었다
    }

    public enum TickResult { None = 0, BeatPassed = 1, BeatMissed = 2, Failed = 3 }

    public sealed class CalmSession
    {
        public const double CountdownSeconds = 3;
        public const int WarmupBeats = 2;
        public const double NormalWindow = 0.2;
        public const double WideWindow = 0.28; // 바람참새·반딧불사슴 동료(Slow 능력)

        private readonly MonsterSpec spec;
        private readonly IRandom random;
        private readonly AlertModifiers modifiers;
        private readonly double window;
        private readonly int need;
        private bool restartMelody;

        public AlertGauge Alert { get; private set; }
        public Mood Mood { get; private set; }
        public int[] Melody { get; private set; }
        public int Position { get; private set; }
        public double NextBeatTime { get; private set; }
        public double StartTime { get; private set; }
        public int WarmupLeft { get; private set; }
        public bool HitThisBeat { get; private set; }
        /// <summary>편안함 0~100.</summary>
        public double Calm { get; private set; }
        public bool IsCompleted { get; private set; }
        public bool IsFailed { get; private set; }
        /// <summary>이번 박자에 쳐야 할 음. 기분이 막 바뀐 박자에는 이미 친 뒤라 화면에서만 쓴다.</summary>
        public int ExpectedNote { get { return Melody[Position % Melody.Length]; } }

        /// <param name="now">지금 시간(초).</param>
        /// <param name="day">며칠째인지. 첫 이틀은 필요한 음이 2개 적다(처음 하는 사람용).</param>
        /// <param name="wideWindow">Slow 능력 동료가 있으면 true.</param>
        public CalmSession(MonsterSpec spec, double now, int day, bool wideWindow, AlertModifiers modifiers, IRandom random)
        {
            this.spec = spec;
            this.random = random;
            this.modifiers = modifiers;
            window = wideWindow ? WideWindow : NormalWindow;
            need = Math.Max(4, spec.CalmNeed - (day <= 2 ? 2 : 0));
            Alert = new AlertGauge();
            Mood = spec.StartMood;
            Melody = MoodMelodies.MelodyFor(spec.Id, Mood);
            StartTime = now + CountdownSeconds;
            NextBeatTime = StartTime + MoodMelodies.BeatSeconds(Mood);
            WarmupLeft = WarmupBeats;
        }

        public bool IsCountingDown(double now)
        {
            return now < StartTime;
        }

        public bool IsWarmup { get { return WarmupLeft > 0; } }

        /// <summary>매 프레임 부른다. 박자 판정 시간이 지나면 다음 박자로 넘어간다.</summary>
        public TickResult Tick(double now)
        {
            if (IsFailed || IsCompleted || now < StartTime) return TickResult.None;
            if (now <= NextBeatTime + window) return TickResult.None;

            bool missed = !HitThisBeat && WarmupLeft <= 0;
            NextBeatTime += NextBeatLength();
            HitThisBeat = false;
            Position = restartMelody ? 0 : (Position + 1) % Melody.Length;
            restartMelody = false;
            if (WarmupLeft > 0) WarmupLeft--;
            if (!missed) return TickResult.BeatPassed;
            if (Alert.Add(AlertPenalty.MissedBeat, modifiers))
            {
                IsFailed = true;
                return TickResult.Failed;
            }
            return TickResult.BeatMissed;
        }

        /// <param name="note">0 도, 1 레, 2 미, 3 솔.</param>
        public PlayResult Play(int note, double now)
        {
            if (IsFailed || IsCompleted || now < StartTime) return PlayResult.Ignored;

            if (Math.Abs(now - NextBeatTime) > window || HitThisBeat)
            {
                AddAlert(IsWarmup ? 0 : AlertPenalty.WrongTiming);
                return PlayResult.WrongTiming;
            }

            HitThisBeat = true;
            if (note != ExpectedNote)
            {
                AddAlert(IsWarmup ? 0 : AlertPenalty.WrongNote);
                return PlayResult.WrongNote;
            }

            Calm = Math.Min(100, Calm + 100.0 / need);
            if (Calm >= 100)
            {
                IsCompleted = true;
                return PlayResult.Completed;
            }

            // 가락 한 바퀴의 마지막 음에서 기분이 바뀔 수 있다(드문 괴물이 더 잘 바뀐다). 사나운 괴물은 바뀌지 않는다.
            if (!spec.IsFierce && Position == Melody.Length - 1 && random.NextDouble() < (spec.IsRare ? 0.5 : 0.3))
            {
                Mood = Mood == Mood.Anxious ? Mood.Curious : Mood.Anxious;
                Melody = MoodMelodies.MelodyFor(spec.Id, Mood);
                // 다음 박자부터 새 가락의 처음 음으로 시작한다. Position을 -1로 두면 화면 쪽이 읽다가 오류가 나므로 표시만 해 둔다.
                restartMelody = true;
                return PlayResult.MoodChanged;
            }
            return PlayResult.Good;
        }

        /// <summary>달래는 중 너무 멀어졌을 때 등, 밖에서 경계를 올린다.</summary>
        public void AddAlertFromOutside(double amount)
        {
            AddAlert(amount);
        }

        private void AddAlert(double amount)
        {
            if (amount <= 0) return;
            if (Alert.Add(amount, modifiers)) IsFailed = true;
        }

        private double NextBeatLength()
        {
            double len = MoodMelodies.BeatSeconds(Mood);
            if (Mood == Mood.Angry) len *= 0.8 + random.NextDouble() * 0.4;
            return len;
        }
    }
}
