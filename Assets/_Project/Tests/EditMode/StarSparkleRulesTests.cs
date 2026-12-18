// 역할: 별라비 큰 반짝임 규칙(StarSparkleRules)이 시안대로 도는지 지킨다: 늘 보이고, 한꺼번에 번쩍이지 않고, 몸 둘레에 머문다.
// 붙이는 곳: 없음 (EditMode 테스트).
using BrambleSong.Logic;
using NUnit.Framework;

namespace BrambleSong.Tests
{
    public class StarSparkleRulesTests
    {
        [Test]
        public void StarsStayAroundTheBodyAndAlwaysShow()
        {
            for (double t = 0; t < 8; t += 0.05)
                for (int i = 0; i < StarSparkleRules.Count; i++)
                {
                    double x, y;
                    StarSparkleRules.Offset(i, t, out x, out y);
                    Assert.LessOrEqual(System.Math.Abs(x), 0.8, "몸 너비 밖 멀리 나가지 않아요");
                    Assert.LessOrEqual(System.Math.Abs(y - 0.1), 0.6);
                    double tw = StarSparkleRules.Twinkle(i, t);
                    Assert.GreaterOrEqual(StarSparkleRules.AlphaOf(tw), 0.45f, "가장 어두워도 보여요(밤에도 별라비인 걸 안다)");
                    int size = StarSparkleRules.SizeOf(tw);
                    Assert.That(size, Is.InRange(0, StarSparkleRules.Sizes - 1));
                }
        }

        [Test]
        public void StarsNeverFlashAllAtOnce()
        {
            // 작업 규칙 10번(번쩍임 금지): 어느 순간에도 모든 별이 가장 큰 그림이 되지는 않는다.
            for (double t = 0; t < 8; t += 0.02)
            {
                int big = 0;
                for (int i = 0; i < StarSparkleRules.Count; i++)
                    if (StarSparkleRules.SizeOf(StarSparkleRules.Twinkle(i, t)) == StarSparkleRules.Sizes - 1) big++;
                Assert.Less(big, StarSparkleRules.Count, "t=" + t);
            }
        }
    }
}
