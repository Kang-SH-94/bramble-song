// 역할: 화면 밖 목표 표시 자리·방향(EdgeArrowRules) 테스트.
// 붙이는 곳: EditMode 테스트(Unity 없이 자동 검사에서 돈다).
using BrambleSong.Logic;
using NUnit.Framework;

namespace BrambleSong.Tests
{
    public class EdgeArrowTests
    {
        [Test]
        public void InsideTargetStaysPut()
        {
            float x, y;
            Assert.IsTrue(EdgeArrowRules.Place(50, 60, 0, 0, 100, 100, out x, out y));
            Assert.AreEqual(50f, x);
            Assert.AreEqual(60f, y);
        }

        [Test]
        public void OffscreenRightIsPulledToRightEdge()
        {
            // 둥지 덤불이 화면 오른쪽 밖이면 오른쪽 가장자리에서 가리켜야 한다(말풍선이 사라져 어딘지 못 본 지적).
            float x, y;
            Assert.IsFalse(EdgeArrowRules.Place(400, 50, 0, 0, 100, 100, out x, out y));
            Assert.AreEqual(100f, x, 0.01f);
            Assert.AreEqual(50f, y, 0.01f);
            Assert.AreEqual(EdgeDir.Right, EdgeArrowRules.Direction(400 - 50, 0));
        }

        [Test]
        public void OffscreenCornerStaysInsideRect()
        {
            float x, y;
            EdgeArrowRules.Place(-300, 500, 0, 0, 100, 100, out x, out y);
            Assert.That(x, Is.InRange(0f, 100f));
            Assert.That(y, Is.InRange(0f, 100f));
            Assert.AreEqual(EdgeDir.Left, EdgeArrowRules.Direction(-450, 350));
            Assert.AreEqual(EdgeDir.Up, EdgeArrowRules.Direction(10, -80));
        }
    }
}
