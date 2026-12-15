// 역할: 몸짓 달래기에서 내 대답 음이 짧고, 몸짓마다 높이가 다르고, 듣기 편한 범위 안인지 검사한다.
// 붙이는 곳: 없음 (EditMode 테스트). 버그: 내 대답이 긴 가락 토막이라 다음 박까지 이어져 박이 안 맞게 들렸다(시험 소감).
using BrambleSong.Logic;
using NUnit.Framework;

namespace BrambleSong.Tests
{
    public class GestureAnswerToneTests
    {
        [Test]
        public void AnswerIsShorterThanHalfBeatAtFastestSong()
        {
            Assume.That(GestureCry.AnswerSingleNote);
            const double fastestHalfBeat = 60.0 / 128 / 2;
            Assert.LessOrEqual(GestureCry.AnswerSeconds, fastestHalfBeat + 1e-6, "대답 음이 반 박보다 길면 다음 박까지 이어진다");
        }

        [Test]
        public void EachGestureHasOwnPitchInRange()
        {
            for (int baseMidi = 40; baseMidi <= 80; baseMidi += 7)
            {
                for (int k = 0; k < 8; k++)
                {
                    int m = GestureCry.AnswerMidi(baseMidi, (PhraseKind)k);
                    Assert.That(m, Is.InRange(GestureCry.AnswerMidiLow, GestureCry.AnswerMidiHigh), "기준 " + baseMidi + " 몸짓 " + k);
                }
                Assert.AreNotEqual(GestureCry.AnswerMidi(baseMidi, (PhraseKind)0), GestureCry.AnswerMidi(baseMidi, (PhraseKind)1));
            }
        }
    }
}
