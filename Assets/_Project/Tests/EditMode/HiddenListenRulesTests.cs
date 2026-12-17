// 역할: 숨은 라비가 토막 하나에 바로 나오지 않고, 끊지 않고 여러 토막을 들어야 나오는지 검사한다.
// 붙이는 곳: 없음 (EditMode 테스트). 버그: 좋아하는 악기로 아무 키 한 번에 바로 나와 어색했다(서식지 시험 소감).
using BrambleSong.Logic;
using NUnit.Framework;

namespace BrambleSong.Tests
{
    public class HiddenListenRulesTests
    {
        [Test]
        public void NeedsAtLeastThreePhrases()
        {
            Assume.That(HiddenListenRules.Enabled);
            for (int grade = 1; grade <= 5; grade++) Assert.GreaterOrEqual(HiddenListenRules.RequiredPhrases(grade), 3, "★" + grade);
            Assert.Greater(HiddenListenRules.RequiredPhrases(5), HiddenListenRules.RequiredPhrases(1), "높은 등급은 더 길게 들어야 한다");
        }

        [Test]
        public void ConnectedPhrasesCount()
        {
            var s = new PhraseStreak();
            Assert.AreEqual(1, s.Hear(10, 2));
            Assert.AreEqual(2, s.Hear(12.2, 2));
            Assert.AreEqual(3, s.Hear(14.5, 2));
        }

        [Test]
        public void LongPauseStartsOver()
        {
            var s = new PhraseStreak();
            s.Hear(10, 2);
            s.Hear(12, 2);
            Assert.AreEqual(1, s.Hear(12 + 2 + HiddenListenRules.MaxPauseSeconds + 0.1, 2), "쉬는 틈이 길면 처음부터");
        }

        [Test]
        public void BeatStreakChainsWithinGrace()
        {
            // 토막은 2박. 앞 토막이 끝난 박 + 2박 안에 다음 토막이 시작되면 이어진다(박 기준, 화면 박 점과 같이 센다).
            var s = new PhraseStreak();
            Assert.AreEqual(1, s.HearAtBeat(4));
            Assert.AreEqual(2, s.HearAtBeat(6), "미리 눌러 바로 이어짐");
            Assert.AreEqual(3, s.HearAtBeat(8 + HiddenListenRules.GraceBeats), "한 칸 쉬어도 이어짐");
        }

        [Test]
        public void BeatStreakBreaksAfterDeadline()
        {
            var s = new PhraseStreak();
            s.HearAtBeat(4);
            Assert.IsFalse(s.Expired(7.9));
            Assert.IsTrue(s.Expired(6 + HiddenListenRules.GraceBeats + 0.1));
            Assert.AreEqual(1, s.HearAtBeat(6 + HiddenListenRules.GraceBeats + 0.5), "마감이 지나면 처음부터");
        }

        [Test]
        public void PhaseShowsSoundingThenWindow()
        {
            var s = new PhraseStreak();
            Assert.AreEqual(HiddenListenRules.StreakPhase.None, s.PhaseAt(0));
            s.HearAtBeat(4);
            Assert.AreEqual(HiddenListenRules.StreakPhase.Sounding, s.PhaseAt(5));
            Assert.AreEqual(HiddenListenRules.StreakPhase.Window, s.PhaseAt(6.5));
            Assert.AreEqual(1.0, s.WindowLeft01(6), 1e-9);
            Assert.AreEqual(0.5, s.WindowLeft01(7), 1e-9);
            Assert.AreEqual(HiddenListenRules.StreakPhase.None, s.PhaseAt(8.5));
        }
    }
}
