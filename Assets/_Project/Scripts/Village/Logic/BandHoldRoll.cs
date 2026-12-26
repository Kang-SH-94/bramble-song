// 역할: 긴 노트를 누르고 있는 동안 타격음을 잘게 굴리는 때와 크기를 정한다. 끝까지 누르면 노트가 끝나는 박에 마무리 소리를 낸다.
// 붙이는 곳: 없음 (엔진 없는 규칙 코드). BandConcert가 매 프레임 길마다 Next를 부른다. 테스트 BandHoldRollTests.
// 왜: 긴 노트는 처음 "탁" 뒤로 아무 소리가 없어 허전했다. 4분의 1박마다 작게 시작해 점점 크게 굴린다.
//     한꺼번에 예약하지 않고 조금씩만 앞서 예약해서, 손을 일찍 떼면 다음 소리부터 바로 나지 않는다.
using System;

namespace BrambleSong.Logic
{
    public sealed class BandHoldRoll
    {
        /// <summary>몇 초 앞의 소리까지 미리 예약할지. 프레임이 잠깐 밀려도 박이 안 흔들릴 만큼만 짧게.</summary>
        public const double LookAheadSeconds = 0.06;
        /// <summary>마무리 소리 크기(친 순간의 소리를 1로).</summary>
        public const float EndVolume = 1.15f;
        private const float StartVolume = 0.3f;
        private const float GrowVolume = 0.3f; // 끝으로 갈수록 이만큼 더 커진다
        private const int RollsPerBeat = 4;
        private const double LateLimitSeconds = 0.03; // 이보다 늦은 굴림은 박을 흐리므로 건너뛴다

        private readonly int[] note = new int[8];      // 길마다 굴리는 중인 노트 번호(-1 없음)
        private readonly int[] nextRoll = new int[8];  // 다음에 낼 굴림 번호(1부터, Rolls면 마무리)

        public BandHoldRoll() { Reset(); }

        /// <summary>새 판을 시작할 때 부른다.</summary>
        public void Reset()
        {
            for (int i = 0; i < note.Length; i++) { note[i] = -1; nextRoll[i] = 0; }
        }

        /// <summary>긴 노트 하나를 몇 번에 나눠 굴릴지(마무리 포함).</summary>
        public static int Rolls(double holdSteps)
        {
            return Math.Max(2, (int)Math.Round(holdSteps / BandSongBook.StepsPerBeat * RollsPerBeat));
        }

        /// <summary>
        /// 길 lane에서 지금 예약할 굴림이 있으면 그 노트 번호·시각(곡 시작부터 초)·크기를 준다. 더 없으면 false. true면 다시 불러 남은 것을 꺼낸다.
        /// </summary>
        /// <param name="now">지금 소리 시각(곡 시작부터 초)</param>
        public bool Next(BandPlaySession session, int lane, double now, out int noteIndex, out double at, out float volume)
        {
            noteIndex = -1; at = 0; volume = 0;
            int holding = session.HoldingNote(lane);
            if (holding >= 0 && holding != note[lane]) { note[lane] = holding; nextRoll[lane] = 1; }
            int i = note[lane];
            if (i < 0) return false;
            var n = session.Notes[i];
            double start = session.TimeOf(n), end = session.EndTimeOf(n);
            int rolls = Rolls(n.HoldSteps);
            if (holding != i)
            {
                // 손을 뗐다: 끝까지 누른 것으로 쳐 줬으면 마무리만 남기고, 아니면 여기서 끊는다.
                note[lane] = -1;
                if (nextRoll[lane] > rolls || Math.Abs(session.HoldDoneAt(lane) - end) > 1e-6) return false;
                nextRoll[lane] = rolls + 1;
                noteIndex = i; at = end; volume = EndVolume;
                return true;
            }
            while (nextRoll[lane] <= rolls)
            {
                int k = nextRoll[lane];
                double t = start + (end - start) * k / rolls;
                if (t > now + LookAheadSeconds) return false;
                nextRoll[lane] = k + 1;
                if (k < rolls && t < now - LateLimitSeconds) continue;
                noteIndex = i; at = t;
                volume = k == rolls ? EndVolume : StartVolume + GrowVolume * k / rolls;
                return true;
            }
            return false;
        }
    }
}
