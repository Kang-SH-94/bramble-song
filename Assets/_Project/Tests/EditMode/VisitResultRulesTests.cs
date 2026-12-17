// 역할: "다녀왔어요" 결과 창 시간표 테스트(카드 순서, 숫자 올라가기가 끝 값을 넘지 않음).
using BrambleSong.Logic;
using NUnit.Framework;

namespace BrambleSong.Tests
{
    public class VisitResultRulesTests
    {
        [Test]
        public void CardsAppearInOrderAfterLabi()
        {
            Assert.Greater(VisitResultRules.CardAt(0, true), VisitResultRules.LabiAt);
            Assert.Greater(VisitResultRules.CardAt(1, true), VisitResultRules.CardAt(0, true));
            Assert.Less(VisitResultRules.CardAt(0, false), VisitResultRules.CardAt(0, true));
        }

        [Test]
        public void CountStartsAtZeroAndEndsAtTarget()
        {
            double at = VisitResultRules.CardAt(2, true);
            Assert.AreEqual(0, VisitResultRules.CountValue(18, at, at));
            Assert.AreEqual(18, VisitResultRules.CountValue(18, VisitResultRules.DoneAt(3, true) + 0.01, at));
            for (double t = at; t < at + 2; t += 0.05)
            {
                int v = VisitResultRules.CountValue(18, t, at);
                Assert.That(v, Is.InRange(0, 18));
            }
        }

        [Test]
        public void CountNeverGoesDown()
        {
            int last = 0;
            for (double t = 0; t < 3; t += 0.02)
            {
                int v = VisitResultRules.CountValue(250, t, 0.5);
                Assert.GreaterOrEqual(v, last);
                last = v;
            }
        }

        [Test]
        public void DoneAfterLastCount()
        {
            Assert.GreaterOrEqual(VisitResultRules.DoneAt(5, true), VisitResultRules.CardAt(4, true) + VisitResultRules.PopSeconds + VisitResultRules.CountSeconds - 1e-9);
            Assert.AreEqual(VisitResultRules.OpenSeconds, VisitResultRules.DoneAt(0, false), 1e-9);
        }
    }
}
