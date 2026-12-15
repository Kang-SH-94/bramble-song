// 역할: 몸짓 달래기 박 칸이 박 순간에 바뀌는지 검사한다.
// 붙이는 곳: 없음 (EditMode 테스트). 버그: 칸이 반 박 앞에서 밝아져 화면과 가이드 박 소리가 엇갈려 보였다(시험 소감).
using BrambleSong.Logic;
using NUnit.Framework;

namespace BrambleSong.Tests
{
    public class BeatGlowRulesTests
    {
        [Test]
        public void SlotDoesNotLightBeforeItsBeat()
        {
            for (int slot = 0; slot < 4; slot++)
            {
                Assert.IsFalse(BeatGlowRules.IsCurrent(slot - 0.25, slot), "박 " + slot + " 칸이 박 전에 켜졌다");
                Assert.AreEqual(BeatGlowRules.BaseGlow, BeatGlowRules.Glow(slot - 0.25, slot), 1e-6);
            }
        }

        [Test]
        public void SlotFlashesExactlyOnItsBeat()
        {
            for (int slot = 0; slot < 4; slot++)
            {
                Assert.IsTrue(BeatGlowRules.IsCurrent(slot, slot));
                Assert.AreEqual(BeatGlowRules.FlashGlow, BeatGlowRules.Glow(slot, slot), 1e-6, "박 순간에 가장 밝아야 한다");
                Assert.Less(BeatGlowRules.Glow(slot + 0.5, slot), BeatGlowRules.Glow(slot + 0.1, slot), "박이 지나면 흐려진다");
                Assert.IsFalse(BeatGlowRules.IsCurrent(slot + 1, slot), "다음 박에는 다음 칸이 켜진다");
            }
        }

        [Test]
        public void NegativeMeansNoSlot()
        {
            for (int slot = 0; slot < 4; slot++) Assert.AreEqual(BeatGlowRules.BaseGlow, BeatGlowRules.Glow(-9, slot), 1e-6);
        }
    }
}
