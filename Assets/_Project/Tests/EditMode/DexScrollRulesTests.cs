// 역할: 도감 자세히 칸 글 굴리기 테스트. 긴 글은 칸 안에서 끝까지 굴려 볼 수 있고, 짧은 글은 굴리지 않는다.
using BrambleSong.Logic;
using NUnit.Framework;

namespace BrambleSong.Tests
{
    public class DexScrollRulesTests
    {
        [Test]
        public void LongTextCanScrollToItsEnd()
        {
            // 칸(100)보다 긴 글(260)은 160만큼 굴려야 마지막 줄이 보인다(예전엔 칸 밖으로 뚫고 나갔다).
            float max = DexScrollRules.MaxOffset(260, 100);
            Assert.AreEqual(160, max, 1e-4);
            float y = 0;
            for (int i = 0; i < 20; i++) y = DexScrollRules.Step(y, 1, 18, max);
            Assert.AreEqual(max, y, 1e-4); // 끝에서 멈춘다
            for (int i = 0; i < 20; i++) y = DexScrollRules.Step(y, -1, 18, max);
            Assert.AreEqual(0, y, 1e-4);   // 맨 위에서 멈춘다
        }

        [Test]
        public void ShortTextDoesNotScroll()
        {
            Assert.AreEqual(0, DexScrollRules.MaxOffset(80, 100), 1e-4);
            Assert.AreEqual(0, DexScrollRules.Step(0, 1, 18, 0), 1e-4);
        }
    }
}
