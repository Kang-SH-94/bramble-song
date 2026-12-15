// 역할: 서식지 연주 가이드 리듬(박 자리·음 높이·음량)과 덤불이 토막에 한 번만 답하는 규칙 테스트.
using BrambleSong.Logic;
using NUnit.Framework;

namespace BrambleSong.Tests
{
    public class BeatGuideTests
    {
        [Test]
        public void BarStartsLowAndLouderOthersHighAndQuiet()
        {
            Assert.AreEqual(PhraseBook.DrumLow, BeatGuideRules.MidiFor(0));
            Assert.AreEqual(PhraseBook.DrumHigh, BeatGuideRules.MidiFor(1));
            Assert.AreEqual(PhraseBook.DrumLow, BeatGuideRules.MidiFor(BeatGuideRules.BeatsPerBar));
            Assert.Greater(BeatGuideRules.VolumeFor(0), BeatGuideRules.VolumeFor(2));
            // 귀가 피로하지 않게: 길잡이 북은 토막(0.9)보다 훨씬 작다.
            for (long b = 0; b < 8; b++) Assert.Less(BeatGuideRules.VolumeFor(b), 0.3f);
        }

        [Test]
        public void BeatInBarWrapsEvenBeforeStart()
        {
            Assert.AreEqual(3, BeatGuideRules.BeatInBar(7));
            Assert.AreEqual(3, BeatGuideRules.BeatInBar(-1));
            Assert.AreEqual(0.25, BeatGuideRules.Phase(5.25), 1e-9);
        }

        [Test]
        public void BushAnswersPhraseOnlyUntilItGaveItsThings()
        {
            Assert.IsTrue(EncounterRules.BushAnswersPhrase(false, false), "처음 살피는 덤불");
            Assert.IsTrue(EncounterRules.BushAnswersPhrase(true, false), "오늘 재료가 남은 덤불");
            Assert.IsFalse(EncounterRules.BushAnswersPhrase(true, true), "다 준 덤불(흔적 덤불 포함)은 토막마다 되풀이하지 않는다");
        }

        [Test]
        public void ClearingPlayLogHidesOldRecord()
        {
            var log = new PlayFeedbackLog();
            log.AddPhrase(PhraseKind.Fall, 0);
            log.AddResult(PlayVerdict.Success, "x", 0);
            log.Clear();
            Assert.AreEqual(0, log.PhraseCount);
            Assert.AreEqual(0, log.ResultCount);
        }
    }
}
