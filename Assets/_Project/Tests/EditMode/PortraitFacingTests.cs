// 역할: 큰 라비 그림이 보는 쪽(PortraitFacing) 규칙을 검사한다: 시작 방향, 가끔 돌아서기, 돌 때 부드럽게.
using BrambleSong.Logic;
using NUnit.Framework;

namespace BrambleSong.Tests
{
    public class PortraitFacingTests
    {
        [Test]
        public void StartsOnGivenSide()
        {
            Assert.AreEqual(1f, PortraitFacing.ScaleX(0, 123, false));
            Assert.AreEqual(-1f, PortraitFacing.ScaleX(0, 123, true));
        }

        [Test]
        public void SeedsGiveBothSides()
        {
            // 늘 같은 쪽만 보면 안 된다(사용자 소감): 여러 seed 중 양쪽이 다 나온다.
            int left = 0;
            for (int i = 0; i < 200; i++) if (PortraitFacing.StartsLeft(PortraitMotion.SeedOf("rabi" + i))) left++;
            Assert.That(left, Is.InRange(60, 140));
        }

        [Test]
        public void TurnsAroundNowAndThenButNotTooOften()
        {
            foreach (int seed in new[] { 1, 77, -5, PortraitMotion.SeedOf("fox") })
            {
                int turns = 0;
                float prev = PortraitFacing.ScaleX(0, seed, false);
                for (double t = 0.02; t < 60; t += 0.02)
                {
                    float v = PortraitFacing.ScaleX(t, seed, false);
                    Assert.That(v, Is.InRange(-1f, 1f));
                    Assert.That(System.Math.Abs(v - prev), Is.LessThan(0.25f), "돌 때 툭 뒤집히지 않고 좁아졌다 펴진다");
                    if ((prev > 0) != (v > 0)) turns++;
                    prev = v;
                }
                // 1분에 약 6번(7~12초마다). 너무 잦으면 어지럽다.
                Assert.That(turns, Is.InRange(4, 9), "seed " + seed);
            }
        }

        [Test]
        public void SameInputSameFacing()
        {
            Assert.AreEqual(PortraitFacing.ScaleX(13.37, 42, true), PortraitFacing.ScaleX(13.37, 42, true));
        }
    }
}
