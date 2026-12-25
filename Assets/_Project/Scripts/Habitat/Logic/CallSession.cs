// 역할: 부르기 한 판의 진행. 부는 동안 다가오고, 뚝 멈추면 손을 떼야 하고, 계속 불면 놀라 처음 자리로 돌아간다.
// 붙이는 곳: 없음 (엔진 없는 규칙 코드). HabitatCall이 매 프레임 Step을 부르고 돌려받은 알림으로 소리·그림을 낸다.
using System;

namespace BrambleSong.Logic
{
    /// <summary>이번 프레임에 일어난 일.</summary>
    public enum CallCue { None = 0, Moved = 1, Stopped = 2, Relaxed = 3, Startled = 4, Arrived = 5, /* 너무 오래 끌어 지루해서 돌아감(성질 급한 라비) */ Bored = 6 }

    public sealed class CallSession
    {
        private readonly CallTemper temper;
        private readonly double rest, speed, grace, patience;
        private readonly bool[] seenMove;
        private readonly IRandom random;
        private double progress, until, heldInLook, blownFor, moveLeft, moveTotal, waited;
        private bool mustRelease;

        /// <summary>지금 있는 자리(0 = 처음 숨은 곳, CallRules.Moves = 목동 곁).</summary>
        public int Stop { get; private set; }
        /// <summary>뚝 멈춰 살피는 중(손을 떼야 하는 때).</summary>
        public bool Looking { get; private set; }
        /// <summary>놀람 0~100.</summary>
        public double Alarm { get; private set; }
        /// <summary>놀라 돌아간 뒤 아직 손을 떼지 않았는지(떼야 다시 듣는다).</summary>
        public bool MustRelease { get { return mustRelease; } }
        public bool Arrived { get; private set; }
        public bool Moving { get { return moveLeft > 0; } }
        /// <summary>놀라서 돌아가는 중이면 떠난 자리 번호, 아니면 0.</summary>
        public int FledFrom { get; private set; }
        public double Move01 { get { return moveTotal <= 0 ? 1 : 1 - moveLeft / moveTotal; } }
        public double MoveSeconds { get { return moveTotal; } }
        /// <summary>한 번이라도 다가왔는지(덤불 위 악기 그림을 거둘 때).</summary>
        public bool Started { get { return progress > 0; } }
        /// <summary>지금 부는 소리에 다가오는 중인지(풀이 크게 흔들린다).</summary>
        public bool Coming { get; private set; }

        /// <summary>지루한 정도 0~1. 성질 급한 라비가 아니면 늘 0.</summary>
        public double Bored01 { get { return patience <= 0 ? 0 : Math.Min(1, waited / patience); } }

        /// <param name="trouble">이 가락으로는 풀리지 않는 성격(CallTraitRules.Trouble).</param>
        /// <param name="learning">아직 한 마리도 길들이지 못했는지(손을 뗄 시간을 넉넉히).</param>
        /// <param name="seenMove">옮겨 오는 구간마다 라비 몸이 보이는지(조금 천천히 지나간다).</param>
        public CallSession(CallTemper temper, CallSong song, double soundSpeed, bool echoBell, bool[] seenMove, IRandom random, CallTrait trouble = CallTrait.None, bool learning = false)
        {
            this.temper = temper;
            this.seenMove = seenMove;
            this.random = random;
            bool effects = CallRules.SongEffectsEnabled && song != null;
            speed = temper.Speed * soundSpeed * (effects ? song.Speed : 1);
            rest = (effects ? song.Rest : 1) * (echoBell ? CallRules.EchoBellRest : 1);
            grace = effects ? song.Grace : CallRules.GraceSeconds;
            if (trouble == CallTrait.Sharp) grace = CallTraitRules.SharpGrace;
            else if (trouble == CallTrait.Timid) rest *= CallTraitRules.TimidRest;
            else if (trouble == CallTrait.Hasty) patience = temper.Patience;
            if (learning) grace = Math.Max(grace, CallRules.LearningGraceSeconds);
        }

        /// <summary>blowing = 부름 키를 누르고 있고, 이 라비가 듣는 소리인지.</summary>
        public CallCue Step(double dt, bool blowing)
        {
            Coming = false;
            if (Arrived) return CallCue.None;
            // 놀라 달아난 뒤에는 한 번 손을 떼야 다시 듣는다.
            if (!blowing) mustRelease = false;
            if (mustRelease) blowing = false;
            blownFor = blowing ? blownFor + dt : 0;
            // 떼고 기다리는 동안에도 흐른다: 급한 라비는 오래 끄는 것 자체를 싫어한다.
            if (patience > 0 && progress > 0 && (waited += dt) >= patience) return GoBack(CallCue.Bored);
            if (moveLeft > 0)
            {
                moveLeft -= dt;
                if (moveLeft <= 0) { moveLeft = 0; FledFrom = 0; }
                return CallCue.None;
            }
            return Looking ? StepLook(dt, blowing) : StepCalm(dt, blowing);
        }

        private CallCue StepCalm(double dt, bool blowing)
        {
            if (!blowing)
            {
                Alarm = Math.Max(0, Alarm - CallRules.AlarmCalmPerSecond * dt);
                return CallCue.None;
            }
            // 편안한 시간은 부는 동안에만 줄어든다: 떼었다 불어도 이득도 손해도 없다.
            if (until <= 0) until = Range(temper.RestMin, temper.RestMax) * rest;
            until -= dt;
            if (blownFor > CallRules.WarmUpSeconds)
            {
                Coming = true;
                progress = Math.Min(1, progress + speed * dt);
                if (progress >= 1)
                {
                    Arrived = true;
                    return CallCue.Arrived;
                }
                int k = Math.Min(CallRules.Moves, (int)(progress * (CallRules.Moves + 1)));
                if (k != Stop)
                {
                    bool seen = seenMove != null && Stop < seenMove.Length && seenMove[Stop];
                    Stop = k;
                    moveLeft = moveTotal = seen ? CallRules.SeenMoveSeconds : CallRules.MoveSeconds;
                    return CallCue.Moved;
                }
            }
            if (until > 0 || progress <= 0) return CallCue.None;
            Looking = true;
            Coming = false;
            until = Range(temper.LookMin, temper.LookMax);
            heldInLook = 0;
            return CallCue.Stopped;
        }

        private CallCue StepLook(double dt, bool blowing)
        {
            if (blowing)
            {
                // 놀람 막대는 느낌표가 뜬 순간부터 찬다. 떼었다 다시 눌러도 이번 멈춤 동안 분 시간은 이어서 센다.
                heldInLook += dt;
                Alarm = Math.Min(CallRules.AlarmMax, CallRules.AlarmMax * heldInLook / grace);
                until = Math.Max(until, 0.5);
                if (heldInLook < grace) return CallCue.None;
                return GoBack(CallCue.Startled);
            }
            until -= dt;
            if (until > 0) return CallCue.None;
            Looking = false;
            until = 0;
            return CallCue.Relaxed;
        }

        private CallCue GoBack(CallCue why)
        {
            FledFrom = Stop;
            Stop = 0;
            progress = 0;
            waited = 0;
            Alarm = 0;
            until = 0;
            Looking = false;
            Coming = false;
            mustRelease = true;
            moveLeft = moveTotal = CallRules.FleeSeconds;
            return why;
        }

        private double Range(double a, double b) { return a + random.NextDouble() * (b - a); }
    }
}
