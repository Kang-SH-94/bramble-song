// 역할: 몸짓 달래기에서 내 대답 음이 짧고, 몸짓마다 높이가 다르고, 듣기 편한 범위 안인지 검사한다.
// 붙이는 곳: 없음 (EditMode 테스트). 버그: 내 대답이 긴 가락 토막이라 다음 박까지 이어져 박이 안 맞게 들렸다(시험 소감).
using BrambleSong.Logic;
using NUnit.Framework;

#pragma warning disable 618 // 옛 AnswerMidi(Obsolete)를 한 버전 남겨 두는 동안 그 규칙도 계속 검사한다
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

        [Test]
        public void GesturePitchOrderMatchesCryOrder()
        {
            // 버그: 몸짓별 반음을 더한 뒤 범위로 접어 몸짓마다 옥타브가 따로 옮겨졌다(기준 75에서 높은 몸짓이 더 낮게 났다).
            for (int baseMidi = 40; baseMidi <= 90; baseMidi++)
            {
                for (int a = 0; a < 8; a++)
                    for (int b = 0; b < 8; b++)
                    {
                        int da = GestureCry.SemitonesFor((PhraseKind)a), db = GestureCry.SemitonesFor((PhraseKind)b);
                        if (da < db) Assert.Less(GestureCry.AnswerMidi(baseMidi, (PhraseKind)a), GestureCry.AnswerMidi(baseMidi, (PhraseKind)b), "기준 " + baseMidi);
                    }
            }
        }
    }
}
