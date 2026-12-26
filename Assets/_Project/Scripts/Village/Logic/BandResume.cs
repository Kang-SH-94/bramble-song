// 역할: 멈춘 공연을 이을 때 어느 박에서 다시 시작할지 정하는 규칙.
// 붙이는 곳: 없음 (엔진 없는 규칙 코드). BandConcert.Resume이 부른다. EditMode 테스트 BandResumeTests.
// 왜: 멈춘 자리에서 바로 이으면 노트가 길 중간에 서 있다가 갑자기 움직여 칠 수 없다. 4박을 세는 동안에는 노트가 보이면 안 되므로(BandCountInNotesTests와 같은 규칙),
//     다음에 칠 노트가 내려오기 시작하기 전의 박으로 돌아가 노래를 조금 다시 들려준다. 이미 친 노트는 다시 나오지 않는다.
using System;

namespace BrambleSong.Logic
{
    public static class BandResume
    {
        /// <summary>
        /// pausedAt = 멈춘 곡 시각, nextNote = 다음에 칠 노트의 시각(없으면 무한대), approachSeconds = 지금 고른 노트 속도로 내려오는 시간.
        /// 노트 속도를 느리게 바꾸고 곡 첫머리에서 이으면 첫 박보다 앞에서 시작할 수 있다(그동안 노래 없이 노트만 내려온다).
        /// </summary>
        public static BandPracticeStart StartFor(BandSong song, BandScore score, double pausedAt, double nextNote, double approachSeconds)
        {
            var first = BandPractice.StartAt(song, score, double.MinValue);
            double latest = Math.Min(Math.Max(pausedAt, first.Seconds), nextNote - approachSeconds);
            if (latest >= first.Seconds) return BandPractice.StartAt(song, score, latest);
            double beats = Math.Ceiling((first.Seconds - latest) / first.BeatSeconds - 1e-9);
            first.Seconds -= beats * first.BeatSeconds;
            return first; // SoundFrom은 0: 노래는 제자리(곡 시각 0)에서 시작한다
        }
    }
}
