// 역할: 공연 결과 창 시간표 테스트(순서, 점수가 끝 값을 넘지 않음, 소식 줄이 많으면 더 늦게 끝남).
using BrambleSong.Logic;
using NUnit.Framework;

namespace BrambleSong.Tests
{
    public class BandResultRulesTests
    {
        [Test]
        public void PartsAppearInOrder()
        {
            Assert.Greater(BandResultRules.SeatAtOf(0), BandResultRules.OpenSeconds);
            Assert.Greater(BandResultRules.RankAt, BandResultRules.SeatAtOf(4));
            Assert.Greater(BandResultRules.CardAt(0), BandResultRules.RankAt);
            Assert.Greater(BandResultRules.NoteAt(0), BandResultRules.CardAt(BandResultRules.CardCount - 1));
            Assert.Greater(BandResultRules.DoneAt(6), BandResultRules.DoneAt(1));
        }

        [Test]
        public void ScoreCountsUpToTarget()
        {
            Assert.AreEqual(0, BandResultRules.ScoreValue(98765, BandResultRules.ScoreAt));
            int prev = 0;
            for (double t = BandResultRules.ScoreAt; t < BandResultRules.ScoreAt + 2; t += 0.05)
            {
                int v = BandResultRules.ScoreValue(98765, t);
                Assert.GreaterOrEqual(v, prev);
                Assert.LessOrEqual(v, 98765);
                prev = v;
            }
            Assert.AreEqual(98765, prev);
        }

        [Test]
        public void StampShrinksToOne()
        {
            Assert.AreEqual(0, BandResultRules.StampScale(BandResultRules.RankAt - 0.01));
            Assert.AreEqual(2.2, BandResultRules.StampScale(BandResultRules.RankAt), 1e-9);
            Assert.AreEqual(1.0, BandResultRules.StampScale(BandResultRules.RankAt + 3), 1e-9);
        }
    }
}
