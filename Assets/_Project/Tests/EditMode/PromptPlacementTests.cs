// 역할: 상호작용 말풍선이 화면 가장자리에서 잘리지 않는지 테스트. 어디에 쓰나: EditMode 테스트(Unity 없이 dotnet에서도 돈다).
using BrambleSong.Logic;
using NUnit.Framework;

namespace BrambleSong.Tests
{
    public class PromptPlacementTests
    {
        // 영역 0~960 × 0~500, 말풍선 120×26
        private static PromptSpot At(float cx, float above, float below)
        {
            return PromptPlacement.Place(cx, above, below, 120, 26, 4, 4, 956, 496);
        }

        [Test]
        public void TopEdgeMovesBelowPlayer()
        {
            // 화면 위쪽 출구 앞에서 "E ○○로 가기"가 화면 밖으로 잘리던 버그
            var p = At(480, -10, 60);
            Assert.IsTrue(p.Below);
            Assert.AreEqual(60f, p.Y);
        }

        [Test]
        public void NormalStaysAbove()
        {
            var p = At(480, 200, 280);
            Assert.IsFalse(p.Below);
            Assert.AreEqual(200f, p.Y);
            Assert.AreEqual(420f, p.X);
        }

        [Test]
        public void SidesAndBottomArePushedInside()
        {
            Assert.AreEqual(4f, At(10, 200, 280).X, "왼쪽 끝");
            Assert.AreEqual(956f - 120f, At(950, 200, 280).X, "오른쪽 끝");
            Assert.AreEqual(496f - 26f, At(480, 490, 560).Y, "아래 끝");
        }
    }
}
