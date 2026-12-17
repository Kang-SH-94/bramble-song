// 역할: 메뉴 줄 화살표 클릭 방향 규칙(ArrowClickRules) 테스트.
// 왜: 공연 테스트 곡 고르기에서 ◀를 눌러도 다음 곡으로 넘어간 버그를 다시 막는다.
using BrambleSong.Logic;
using NUnit.Framework;

namespace BrambleSong.Tests
{
    public class ArrowClickRulesTests
    {
        [Test]
        public void LeftArrowGoesBackRightArrowGoesForward()
        {
            // "곡   ◀ 덤불의 노래 ▶": ◀ 가운데 100, ▶ 가운데 180, 화살표 너비 8
            Assert.AreEqual(-1, ArrowClickRules.Direction(100, 100, 180, 8), "◀를 누르면 앞 곡");
            Assert.AreEqual(-1, ArrowClickRules.Direction(92, 100, 180, 8), "◀ 바로 옆도 앞 곡");
            Assert.AreEqual(+1, ArrowClickRules.Direction(180, 100, 180, 8), "▶를 누르면 다음 곡");
            Assert.AreEqual(+1, ArrowClickRules.Direction(190, 100, 180, 8), "▶ 바로 옆도 다음 곡");
            Assert.AreEqual(0, ArrowClickRules.Direction(40, 100, 180, 8), "이름 글자는 원래 동작");
            Assert.AreEqual(0, ArrowClickRules.Direction(140, 100, 180, 8), "값 글자는 원래 동작");
        }

        [Test]
        public void NoArrowsMeansPlainClick()
        {
            Assert.AreEqual(0, ArrowClickRules.Direction(100, float.NaN, float.NaN, 8));
        }
    }
}
