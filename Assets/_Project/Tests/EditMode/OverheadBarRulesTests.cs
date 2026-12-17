// 역할: 머리 위 막대 높이(OverheadBarRules) 테스트. 어디에 쓰나: EditMode 테스트(Unity 없이 dotnet에서도 돈다).
using BrambleSong.Logic;
using NUnit.Framework;

namespace BrambleSong.Tests
{
    public class OverheadBarRulesTests
    {
        [Test]
        public void TallRabiBarSitsAboveHead()
        {
            // 폭풍매처럼 키가 2.4칸인 라비: 예전 고정 높이 1.6칸이면 막대가 머리를 덮었다.
            float feet = 5f, top = feet + 2.4f;
            Assert.GreaterOrEqual(OverheadBarRules.BarBottom(top, feet), top);
        }

        [Test]
        public void SmallRabiBarKeepsMinimumHeight()
        {
            Assert.AreEqual(6f, OverheadBarRules.BarBottom(5.3f, 5f), 1e-4);
        }
    }
}
