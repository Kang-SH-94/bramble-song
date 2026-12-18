// 역할: 루미 빛 알갱이 규칙(LumiMoteRules) 검사. 알갱이가 몸에서 생겨 위로 떠오르고, 한꺼번에 깜빡이지 않는지 본다.
using BrambleSong.Logic;
using NUnit.Framework;

namespace BrambleSong.Tests
{
    public class LumiMoteRulesTests
    {
        [Test]
        public void MotesStartInsideTheBodyAndRise()
        {
            for (int i = 0; i < LumiMoteRules.Count; i++)
            {
                // 알갱이 i가 막 생긴 시각을 찾는다(나이 0 근처).
                double start = (1.0 - (double)i / LumiMoteRules.Count) * LumiMoteRules.LifeSeconds + 0.001;
                double x0, y0, x1, y1;
                LumiMoteRules.Offset(i, start, out x0, out y0);
                LumiMoteRules.Offset(i, start + LumiMoteRules.LifeSeconds * 0.8, out x1, out y1);
                Assert.That(x0, Is.InRange(-0.45, 0.45), "몸 너비 안에서 생긴다");
                Assert.That(y0, Is.InRange(0.19, 0.81), "몸 높이 안에서 생긴다");
                Assert.That(y1, Is.GreaterThan(y0), "사는 동안 위로 떠오른다");
            }
        }

        [Test]
        public void MotesFadeInAndOutSmoothly()
        {
            Assert.That(LumiMoteRules.AlphaOf(0), Is.EqualTo(0f));
            Assert.That(LumiMoteRules.AlphaOf(1), Is.EqualTo(0f));
            Assert.That(LumiMoteRules.AlphaOf(0.5), Is.EqualTo((float)LumiMoteRules.PeakAlpha).Within(1e-5));
            Assert.That(LumiMoteRules.AlphaOf(0.05), Is.LessThan(0.2f), "갑자기 밝게 켜지지 않는다");
        }

        [Test]
        public void MotesNeverAllBlinkTogether()
        {
            // 어느 순간에도 밝게 보이는 알갱이가 몇 개는 있다(한꺼번에 꺼졌다 켜지는 번쩍임 없음).
            for (double t = 0; t < 10; t += 0.05)
            {
                int bright = 0;
                for (int i = 0; i < LumiMoteRules.Count; i++)
                {
                    long cycle;
                    if (LumiMoteRules.AlphaOf(LumiMoteRules.Age(i, t, out cycle)) > 0.3f) bright++;
                }
                Assert.That(bright, Is.InRange(3, LumiMoteRules.Count - 1), "t=" + t);
            }
        }

        [Test]
        public void NewLifeMovesToANewSpotAndColor()
        {
            int moved = 0, recolored = 0;
            for (int i = 0; i < LumiMoteRules.Count; i++)
            {
                double x0, y0, x1, y1;
                LumiMoteRules.Offset(i, 0.0, out x0, out y0);
                LumiMoteRules.Offset(i, LumiMoteRules.LifeSeconds, out x1, out y1);
                if (System.Math.Abs(x1 - x0) > 0.01) moved++;
                if (LumiMoteRules.ColorOf(i, 0.0) != LumiMoteRules.ColorOf(i, LumiMoteRules.LifeSeconds)) recolored++;
                Assert.That(LumiMoteRules.ColorOf(i, 0.0), Is.InRange(0, LumiMoteRules.Colors - 1));
            }
            Assert.That(moved, Is.GreaterThan(LumiMoteRules.Count / 2), "새로 생길 때마다 다른 자리");
            Assert.That(recolored, Is.EqualTo(LumiMoteRules.Count), "새로 생길 때마다 색이 돈다");
        }
    }
}
