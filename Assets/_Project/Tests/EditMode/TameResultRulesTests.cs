// 역할: "길들였어요!" 테이밍 결과 창 시간표 테스트(라비 → 능력치 → 등급 → 연주 카드 → 받은 것 순서, 도장 크기).
using BrambleSong.Logic;
using NUnit.Framework;

namespace BrambleSong.Tests
{
    public class TameResultRulesTests
    {
        [Test]
        public void PartsAppearInOrder()
        {
            Assert.Greater(TameResultRules.LabiAt, TameResultRules.OpenSeconds);
            Assert.Greater(TameResultRules.StatAtOf(0), TameResultRules.LabiAt);
            Assert.Greater(TameResultRules.RankAt, TameResultRules.StatAtOf(2));
            Assert.Greater(TameResultRules.RowAtOf(0), TameResultRules.RankAt);
            Assert.Greater(TameResultRules.CardAt(0), TameResultRules.RowAtOf(3));
            Assert.Greater(TameResultRules.CardAt(1), TameResultRules.CardAt(0));
        }

        [Test]
        public void DoneWaitsForLastCardAndRows()
        {
            Assert.GreaterOrEqual(TameResultRules.DoneAt(0), TameResultRules.RowAtOf(3) + TameResultRules.PopSeconds);
            Assert.GreaterOrEqual(TameResultRules.DoneAt(4), TameResultRules.CardAt(3) + TameResultRules.PopSeconds);
            Assert.Greater(TameResultRules.DoneAt(4), TameResultRules.DoneAt(2));
        }

        [Test]
        public void StampShrinksToOneAndStays()
        {
            Assert.AreEqual(0, TameResultRules.StampScale(TameResultRules.RankAt - 0.01));
            Assert.Greater(TameResultRules.StampScale(TameResultRules.RankAt), 2.0);
            Assert.AreEqual(1.0, TameResultRules.StampScale(TameResultRules.RankAt + 5), 1e-9);
            double prev = 99;
            for (double t = TameResultRules.RankAt; t < TameResultRules.RankAt + 1; t += 0.02)
            {
                double k = TameResultRules.StampScale(t);
                Assert.LessOrEqual(k, prev + 1e-9); // 줄기만 한다(다시 커지지 않음)
                Assert.GreaterOrEqual(k, 1.0);
                prev = k;
            }
        }

        [Test]
        public void CardTextStaysInsideWoodFrame()
        {
            // 글 칸이 테(5칸) 위에 걸리면 끝 글자가 잘려 보인다: 테 + 2칸 이상 비킨다.
            Assert.GreaterOrEqual(TameResultRules.CardTextInset, TameResultRules.FrameThickness + 2);
        }
    }
}
