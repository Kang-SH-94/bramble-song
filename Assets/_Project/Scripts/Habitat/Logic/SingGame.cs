// 역할: 오늘의 노래 부르기 놀이 두 가지의 판정. 음높이 따라가기(SingPitchGame)와 숨 이어 부르기(SingBreathGame).
// 붙이는 곳: 없음(엔진 없는 규칙 코드). TodaySongScreen이 누름과 박을 넘기고, 그림과 목소리 크기를 여기서 읽는다.
// 왜 이렇게 하나: 공연·테이밍은 박을 치는 놀이라, 노래는 "목소리를 움직이는" 느낌으로 다르게 만들었다.
//     어려움 단계가 없으니 빠르기는 시범과 놀이가 늘 같고, 틀려도 소리가 끊기지 않아 못 불러도 노래가 된다.
using System;
using System.Collections.Generic;

namespace BrambleSong.Logic
{
    /// <summary>길을 색칠한 자리 하나(박).</summary>
    public struct SingSpan { public double From, To; }

    /// <summary>두 놀이가 함께 쓰는 점수와 목소리 상태.</summary>
    public abstract class SingGame
    {
        public readonly SingSong Song;
        protected double good, all;
        /// <summary>이어서 잘 부른 정도(0~1). 1에 가까우면 화음이 커지고 꽃잎이 많아진다.</summary>
        public float Streak { get; protected set; }
        /// <summary>색칠한 자리들(그림용).</summary>
        public readonly List<SingSpan> Filled = new List<SingSpan>(16);

        /// <summary>노래 가락을 들려줄지.</summary>
        public bool MelodyOn { get; protected set; }
        /// <summary>길을 벗어나 가락 대신 둘째 목소리로 부르는 중인지(아니면 둘째 목소리는 3도 아래 화음).</summary>
        public bool OffMelody { get; protected set; }
        /// <summary>벗어난 목소리가 가락에서 음계로 몇 칸 떨어졌는지. 움직이는 동안 음이 계단처럼 바뀌지 않게 소수로 이어진다.</summary>
        public double OffSteps { get; protected set; }

        protected SingGame(SingSong song) { Song = song; }

        public double Score { get { return all <= 0 ? 0 : good / all; } }
        public bool Great { get { return Score >= TodaySongRules.GreatScore; } }
        public bool Done(double beat) { return beat >= Song.Beats; }
        protected bool Running(double beat) { return beat >= 0 && beat < Song.Beats; }

        /// <summary>창이 포커스를 잃었을 때 눌린 키를 모두 푼다(뗌이 오지 않아 눌린 채 남는다).</summary>
        public abstract void ReleaseAll();

        protected void Paint(double beat, bool newSpan)
        {
            int last = Filled.Count - 1;
            if (!newSpan && last >= 0 && beat >= Filled[last].To)
            {
                var s = Filled[last];
                s.To = beat;
                Filled[last] = s;
            }
            else Filled.Add(new SingSpan { From = Math.Max(0, beat - 0.05), To = Math.Max(0, beat) });
        }
    }

    public sealed class SingPitchGame : SingGame
    {
        public const int LaneCount = 5;
        /// <summary>한 자리의 길이(박). 두 박이라 손이 바쁘지 않다.</summary>
        public const double SegmentBeats = 2;
        /// <summary>자리가 바뀌는 곳의 비스듬한 부분 절반(박).</summary>
        public const double SlopeHalf = 0.55;
        private const double Tolerance = 0.72;       // 길에서 이만큼(칸) 안이면 맞은 것
        private const double GraceBeats = 0.5;       // 자리가 바뀐 뒤 이만큼은 점수에 넣지 않는다(옮기는 중)
        private const double OffAfterSeconds = 0.15; // 이만큼 벗어나 있어야 다른 음으로 부른다(잠깐 스친 것은 봐준다)
        // 한 번에 한 칸씩 움직이면 끊겨서 맞추기 어렵다(사용자 지적 12-26). 누르는 동안 이어서 움직인다.
        private const double MoveSpeed = 2.2;        // 1초에 움직이는 칸. 비스듬한 길(약 1.6칸)보다 조금 빨라 늦게 눌러도 따라잡는다
        private const double MoveEase = 0.05;        // 움직이기 시작하고 멈추는 데 걸리는 시간(초)
        private const double ToneFollow = 14;        // 벗어난 음이 목소리 높이를 따라가는 빠르기
        private const double BackToMelody = 0.2;     // 음이 이만큼(음계 칸) 가까워지면 다시 가락을 부른다
        private const double AutoLeadSeconds = 0.28; // 시범이 길 가운데를 지나도록 먼저 누르는 시간
        private const double AutoStart = 0.3;        // 시범이 키를 누르기 시작하는 차이(칸)

        public readonly int[] Lanes;
        /// <summary>목소리 높이(칸, 0 = 맨 아래). 칸 사이에도 멈춘다.</summary>
        public double Y { get; private set; }
        public bool OnPath { get; private set; }
        /// <summary>지금 움직이는 쪽(1 위, -1 아래, 0 없음). 시범에서는 키 그림을 눌러 보이는 데 쓴다.</summary>
        public int Held { get; private set; }

        private bool upDown, downDown;
        private double speed, away;

        public SingPitchGame(SingSong song) : base(song)
        {
            Lanes = BuildLanes(song);
            Y = Lanes[0];
        }

        /// <summary>자리마다 가락의 평균 높이를 다섯 칸으로 나누고, 이웃 자리와는 한 칸까지만 다르게 한다(두 칸 옮기기는 너무 어렵다).</summary>
        public static int[] BuildLanes(SingSong song)
        {
            int n = (int)Math.Round(song.Beats / SegmentBeats);
            var avg = new double[n];
            double lo = double.MaxValue, hi = double.MinValue;
            for (int i = 0; i < n; i++)
            {
                double sum = 0, weight = 0, from = i * SegmentBeats, to = from + SegmentBeats;
                foreach (var note in song.Notes)
                {
                    double o = Math.Min(note.End, to) - Math.Max(note.At, from);
                    if (o <= 0) continue;
                    sum += note.Midi * o;
                    weight += o;
                }
                avg[i] = sum / weight;
                lo = Math.Min(lo, avg[i]);
                hi = Math.Max(hi, avg[i]);
            }
            var lanes = new int[n];
            for (int i = 0; i < n; i++)
            {
                int want = hi > lo ? (int)Math.Floor((LaneCount - 1) * (avg[i] - lo) / (hi - lo) + 0.5) : LaneCount / 2;
                lanes[i] = i == 0 ? want : Math.Max(lanes[i - 1] - 1, Math.Min(lanes[i - 1] + 1, want));
            }
            return lanes;
        }

        private int SegmentAt(double beat) { return Math.Max(0, Math.Min(Lanes.Length - 1, (int)Math.Floor(beat / SegmentBeats))); }

        /// <summary>그 박에서 길의 높이(칸). 자리 사이는 비스듬히 이어진다.</summary>
        public double HeightAt(double beat)
        {
            int k = Math.Max(0, Math.Min(Lanes.Length - 1, (int)Math.Floor(beat / SegmentBeats + 0.5)));
            double from = beat - k * SegmentBeats;
            if (k > 0 && Math.Abs(from) < SlopeHalf)
                return Lanes[k - 1] + (Lanes[k] - Lanes[k - 1]) * (from + SlopeHalf) / (2 * SlopeHalf);
            return Lanes[SegmentAt(beat)];
        }

        public void Press(int direction)
        {
            if (direction > 0) upDown = true; else downDown = true;
            Held = direction; // 둘 다 누르면 나중에 누른 쪽
        }

        public void Release(int direction)
        {
            if (direction > 0) upDown = false; else downDown = false;
            Held = upDown ? (downDown ? Held : 1) : downDown ? -1 : 0; // 남은 키가 있으면 그쪽으로 이어 움직인다
        }

        public override void ReleaseAll() { upDown = downDown = false; Held = 0; }

        /// <summary>시범: 바뀔 자리를 조금 먼저 보고 누르기 시작해, 닿으면 뗀다.</summary>
        private void HoldLikeAPlayer(double beat)
        {
            double gap = Lanes[SegmentAt(beat + AutoLeadSeconds / Song.SecondsPerBeat)] - Y;
            if (Held != 0) { if (gap * Held <= Math.Abs(speed) * MoveEase) Held = 0; }
            else if (Math.Abs(gap) > AutoStart) Held = Math.Sign(gap);
        }

        /// <summary>한 프레임. auto면 시범(스스로 길을 따라간다).</summary>
        public void Update(double beat, double dt, bool auto)
        {
            if (auto) HoldLikeAPlayer(beat);
            speed += (Held * MoveSpeed - speed) * (1 - Math.Exp(-dt / MoveEase));
            Y = Math.Max(0, Math.Min(LaneCount - 1, Y + speed * dt));

            bool running = Running(beat);
            double off = Y - HeightAt(Math.Max(0, Math.Min(Song.Beats - 0.01, beat)));
            bool near = Math.Abs(off) < Tolerance;
            bool was = OnPath;
            OnPath = running && near;
            if (running && beat - SegmentAt(beat) * SegmentBeats > GraceBeats)
            {
                all += dt;
                if (OnPath) good += dt;
            }
            Streak = OnPath ? Math.Min(1f, Streak + (float)dt / 1.2f) : Math.Max(0f, Streak - (float)dt * 2f);
            away = near ? 0 : away + dt;
            MelodyOn = beat > -0.5 && beat < Song.Beats;
            Slide(running, near, off, dt);
            if (OnPath) Paint(beat, !was);
        }

        /// <summary>
        /// 길을 벗어나면 가락에서 목소리 높이만큼 미끄러져 나가고, 멈추면 어울리는 음에 내려앉는다.
        /// 돌아올 때도 가락까지 미끄러져 온 뒤에 가락으로 이어, 음이 뚝 바뀌는 순간이 없다.
        /// </summary>
        private void Slide(bool running, bool near, double off, double dt)
        {
            if (!running) { OffMelody = false; OffSteps = 0; return; }
            if (!OffMelody)
            {
                if (away <= OffAfterSeconds) return;
                OffMelody = true;
                OffSteps = 0;
            }
            double steps = 2 * off, want = near ? 0 : Held != 0 ? steps : Math.Round(steps);
            OffSteps += (want - OffSteps) * (1 - Math.Exp(-dt * ToneFollow));
            if (!near || Math.Abs(OffSteps) >= BackToMelody) return;
            OffMelody = false;
            OffSteps = 0;
        }

        /// <summary>길이 지금 목소리보다 위에 있는지(도움말 "조금 더 위로").</summary>
        public bool PathAbove(double beat) { return HeightAt(Math.Max(0, beat)) > Y; }
    }

    /// <summary>숨 놀이에서 지금 할 일. 화면 글과 하나씩 짝이다.</summary>
    public enum BreathCue { GetReady = 0, PressNow = 1, KeepGoing = 2, ReleaseSoon = 3, ReleaseNow = 4, Breathe = 5 }

    public sealed class SingBreathGame : SingGame
    {
        private const double GoodPhrase = 0.88, OkPhrase = 0.55;
        private const double SoonSeconds = 0.4, PressSoonSeconds = 0.12, FirstSoonSeconds = 0.35;

        public bool Holding { get; private set; }
        /// <summary>소절마다 결과: 0 아직, 1 다음엔 길게, 2 좋아요, 3 고운 숨.</summary>
        public readonly int[] PhraseGrade;
        private readonly double[] phraseGood, phraseAll;
        private bool wasPainting;

        public SingBreathGame(SingSong song) : base(song)
        {
            PhraseGrade = new int[song.Breaths.Length];
            phraseGood = new double[song.Breaths.Length];
            phraseAll = new double[song.Breaths.Length];
        }

        public void SetHold(bool on) { Holding = on; }
        public override void ReleaseAll() { Holding = false; }

        /// <summary>그 박이 들어 있는 소절 번호. 숨 쉬는 자리면 -1.</summary>
        public int PhraseAt(double beat)
        {
            for (int i = 0; i < Song.Breaths.Length; i++)
                if (beat >= Song.Breaths[i].At && beat < Song.Breaths[i].End) return i;
            return -1;
        }

        public void Update(double beat, double dt, bool auto)
        {
            int k = PhraseAt(beat);
            if (auto) Holding = k >= 0 && beat < Song.Breaths[k].End - 0.05;
            bool painting = Holding && beat >= -0.4 && beat < Song.Beats;
            if (painting) Paint(beat, !wasPainting);
            wasPainting = painting;
            if (Running(beat))
            {
                bool ok = Holding == k >= 0;
                all += dt;
                if (ok) good += dt;
                if (k >= 0)
                {
                    phraseAll[k] += dt;
                    if (ok) phraseGood[k] += dt;
                }
                Streak = ok && Holding ? Math.Min(1f, Streak + (float)dt / 1.2f) : Math.Max(0f, Streak - (float)dt * 3f);
            }
            for (int i = 0; i < PhraseGrade.Length; i++)
            {
                if (PhraseGrade[i] != 0 || beat <= Song.Breaths[i].End + 0.2) continue;
                double r = phraseAll[i] <= 0 ? 0 : phraseGood[i] / phraseAll[i];
                PhraseGrade[i] = r > GoodPhrase ? 3 : r > OkPhrase ? 2 : 1;
            }
            MelodyOn = Holding && beat > -1 && beat < Song.Beats;
        }

        public BreathCue CueAt(double beat)
        {
            double spb = Song.SecondsPerBeat, wait = double.MaxValue;
            foreach (var b in Song.Breaths) if (b.At > beat) { wait = (b.At - beat) * spb; break; }
            if (beat < 0) return wait < FirstSoonSeconds ? BreathCue.PressNow : BreathCue.GetReady;
            int k = PhraseAt(beat);
            if (k >= 0)
            {
                if (!Holding) return BreathCue.PressNow;
                return (Song.Breaths[k].End - beat) * spb < SoonSeconds ? BreathCue.ReleaseSoon : BreathCue.KeepGoing;
            }
            if (Holding) return BreathCue.ReleaseNow;
            return wait < PressSoonSeconds ? BreathCue.PressNow : BreathCue.Breathe;
        }
    }
}
