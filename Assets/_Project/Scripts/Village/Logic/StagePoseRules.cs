// 역할: 공연창 라비가 "노래" 자세와 "쉬는" 자세를 오가는 때, 박에 맞춰 뛰는 높이, 놓친 노트가 지나가는 모습의 규칙.
// 붙이는 곳: 없음 (엔진 없는 규칙 코드). BandSceneHud가 부른다. 테스트 RhythmScreenTests.
// 왜: 음마다 자세를 바꾸면 노트가 빠르게 이어질 때 그림이 쉴 새 없이 바뀌어 끊겨 보인다(공연 소감).
using System;

namespace BrambleSong.Logic
{
    /// <summary>라비 한 마리의 자세. 소리가 이어지는 동안은 한 자세로 노래하고, 정말 쉴 때만 천천히 바뀐다.</summary>
    public struct StagePose
    {
        /// <summary>마지막 소리 뒤 이만큼 조용해야 노래를 멈춘 것으로 본다(초).</summary>
        public const double RestSeconds = 1.2;
        /// <summary>한 번 바꾼 자세를 지키는 가장 짧은 시간(초).</summary>
        public const double HoldSeconds = 2.0;
        /// <summary>두 자세가 서로 스며드는 시간(초).</summary>
        public const double BlendSeconds = 0.35;

        private double changedAt;
        private bool started;

        public bool Singing { get; private set; }

        /// <summary>silence = 마지막으로 소리 낸 뒤 지난 초(아직 없으면 큰 수), excited = 하모니 타임처럼 계속 노래할 때.</summary>
        public void Update(double silence, bool excited, double now)
        {
            bool want = excited || (silence >= 0 && silence < RestSeconds);
            if (!started)
            {
                started = true;
                Singing = want;
                changedAt = now - HoldSeconds; // 첫 소리에는 바로 노래를 시작할 수 있게
                return;
            }
            if (want == Singing || now - changedAt < HoldSeconds) return;
            Singing = want;
            changedAt = now;
        }

        /// <summary>새 자세가 스며든 정도(0 = 앞 자세, 1 = 지금 자세). 처음과 끝이 부드럽다.</summary>
        public float Blend(double now)
        {
            double k = Math.Max(0, Math.Min(1, (now - changedAt) / BlendSeconds));
            return (float)(k * k * (3 - 2 * k));
        }
    }

    public static class StageMotionRules
    {
        /// <summary>한 번 뛰었다 내려오는 데 걸리는 가장 짧은 시간(초). 빠른 곡은 두 박에 한 번 뛴다.</summary>
        public const double MinHopSeconds = 0.55;

        /// <summary>몇 박에 한 번 뛰는지(1, 2, 4).</summary>
        public static int BeatsPerHop(double beatSeconds)
        {
            int beats = 1;
            while (beats < 4 && beatSeconds * beats < MinHopSeconds) beats *= 2;
            return beats;
        }

        /// <summary>뛴 높이(0~1). 박 자리에서 땅에 닿고, 올라가고 내려올 때 모두 멈칫하지 않는다.</summary>
        public static float Hop(double beat, double beatSeconds)
        {
            return (float)((1 - Math.Cos(beat / BeatsPerHop(beatSeconds) * Math.PI * 2)) / 2);
        }
    }

    /// <summary>
    /// 판정선에 닿은 뒤의 노트. 아직 칠 수 있는 동안에는 판정선에 머물고, 놓침으로 정해진 뒤에만 흐려지며 아래로 지나간다.
    /// 왜: 조금 늦게 쳐서 "좋아요"를 받은 노트까지 판정선을 지나쳐 보여 놓친 것과 헷갈렸다(공연 소감).
    /// </summary>
    public static class LateNoteRules
    {
        public const double PassSeconds = 0.4;

        /// <summary>아직 칠 수 있는 노트의 진행: 판정선(1)을 넘지 않는다.</summary>
        public static float Pending(float progress) { return Math.Min(1f, progress); }

        /// <summary>놓친 노트의 진행과 진하기. missedAge = 놓침으로 정해진 뒤 지난 초. 다 지나갔으면 false.</summary>
        public static bool Passing(double missedAge, double approachSeconds, out float progress, out float alpha)
        {
            progress = 1f + (float)(Math.Max(0, missedAge) / approachSeconds);
            alpha = (float)(1 - missedAge / PassSeconds);
            return missedAge >= 0 && missedAge < PassSeconds;
        }
    }
}
