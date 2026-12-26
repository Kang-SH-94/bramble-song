// 역할: 긴 노트를 누르고 있는 동안 북을 여리게 굴리는 때와 크기를 정한다.
// 붙이는 곳: 없음 (엔진 없는 규칙 코드). BandConcert가 매 프레임 길마다 Next를 부른다. 테스트 BandHitVoiceTests.
// 왜: 긴 노트는 처음 "탁" 뒤로 아무 소리가 없어 허전했다. 그런데 촘촘히 굴리거나 끝에서 한 번 더 치면 어색하다는 소감이라,
//     반 박마다 점점 여리게 굴리고 끝소리는 내지 않는다. 느린 노래는 처음 한 번만 친다(BandHoldStyle.Once).
//     한꺼번에 예약하지 않고 조금씩만 앞서 예약해서, 손을 일찍 떼면 다음 소리부터 바로 나지 않는다.
using System;

namespace BrambleSong.Logic
{
    public sealed class BandHoldRoll
    {
        /// <summary>몇 초 앞의 소리까지 미리 예약할지. 프레임이 잠깐 밀려도 박이 안 흔들릴 만큼만 짧게.</summary>
        public const double LookAheadSeconds = 0.06;
        private const double MinSlowGapSeconds = 0.24; // 빠른 노래에서도 이보다 촘촘히 굴리지 않는다
        private const int DenseRollsPerBeat = 4;
        private const double LateLimitSeconds = 0.03; // 이보다 늦은 굴림은 박을 흐리므로 건너뛴다

        private readonly int[] note = new int[8];      // 길마다 굴리는 중인 노트 번호(-1 없음)
        private readonly int[] nextRoll = new int[8];  // 다음에 낼 굴림 번호(1부터)

        public BandHoldRoll() { Reset(); }

        /// <summary>새 판을 시작할 때 부른다.</summary>
        public void Reset()
        {
            for (int i = 0; i < note.Length; i++) { note[i] = -1; nextRoll[i] = 0; }
        }

        /// <summary>긴 노트 하나를 몇 칸으로 나눌지. 칸 사이마다 한 번 굴리므로 실제로 치는 횟수는 이보다 하나 적다.</summary>
        public static int Parts(BandHoldStyle style, double holdSteps, double stepSeconds)
        {
            if (style == BandHoldStyle.Once) return 1;
            double beats = holdSteps / BandSongBook.StepsPerBeat;
            if (style == BandHoldStyle.Dense) return Math.Max(2, (int)Math.Round(beats * DenseRollsPerBeat));
            double gap = stepSeconds * BandSongBook.StepsPerBeat / 2;
            while (gap < MinSlowGapSeconds) gap *= 2;
            return Math.Max(1, (int)Math.Round(holdSteps * stepSeconds / gap));
        }

        /// <summary>
        /// 길 lane에서 지금 예약할 굴림이 있으면 그 노트 번호·시각(곡 시작부터 초)·크기를 준다. 더 없으면 false. true면 다시 불러 남은 것을 꺼낸다.
        /// </summary>
        /// <param name="now">지금 소리 시각(곡 시작부터 초)</param>
        public bool Next(BandPlaySession session, BandHoldStyle style, int lane, double now, out int noteIndex, out double at, out float volume)
        {
            noteIndex = -1; at = 0; volume = 0;
            int holding = session.HoldingNote(lane);
            if (holding != note[lane]) { note[lane] = holding; nextRoll[lane] = 1; }
            if (holding < 0) return false;
            var n = session.Notes[holding];
            double start = session.TimeOf(n), end = session.EndTimeOf(n);
            int parts = Parts(style, n.HoldSteps, end > start ? (end - start) / n.HoldSteps : 1);
            while (nextRoll[lane] < parts)
            {
                int k = nextRoll[lane];
                double t = start + (end - start) * k / parts;
                if (t > now + LookAheadSeconds) return false;
                nextRoll[lane] = k + 1;
                if (t < now - LateLimitSeconds) continue;
                noteIndex = holding; at = t;
                float along = (float)k / parts;
                volume = style == BandHoldStyle.Dense ? 0.3f + 0.2f * along : 0.32f - 0.2f * along;
                return true;
            }
            return false;
        }
    }
}
