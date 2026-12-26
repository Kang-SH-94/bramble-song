// 역할: "마을로 가기" 버튼 자리 규칙(HomeButtonRules) 검사 — 키 안내와 겹치지 않고, 긴 키 이름도 표 안에 들어간다.
using BrambleSong.Logic;
using NUnit.Framework;

namespace BrambleSong.Tests
{
    public class HomeButtonRulesTests
    {
        [Test]
        public void LabelIsDroppedInsteadOfCoveringTheKeyHints()
        {
            foreach (float s in new[] { 1f, 2f, 2.667f })
            {
                float right = 960 * s, full = HomeButtonRules.Width(70 * s, HomeButtonRules.BadgeWidth(8 * s, s), s);
                float left = right - HomeButtonRules.Margin * s - full;
                Assert.IsTrue(HomeButtonRules.LabelFits(left - 1f, right, full, s), "자리가 있으면 글까지, 배율 " + s);
                Assert.IsFalse(HomeButtonRules.LabelFits(left + 1f, right, full, s), "모자라면 글을 뺀다, 배율 " + s);
            }
        }

        [Test]
        public void LongKeyNamesWidenTheBadge()
        {
            Assert.AreEqual(HomeButtonRules.BadgeSize, HomeButtonRules.BadgeWidth(8f, 1f), 0.001f, "한 글자는 동그라미");
            Assert.Greater(HomeButtonRules.BadgeWidth(60f, 1f), 60f, "긴 이름도 표 안에");
        }
    }
}
