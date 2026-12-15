// 역할: 세계 그림판(960×540)을 창에 맞추는 배율 규칙(ViewFit)을 검사한다.
using BrambleSong.Logic;
using NUnit.Framework;

namespace BrambleSong.Tests
{
    public class ViewFitTests
    {
        [Test]
        public void ExactMultipleUsesSharpWholeScale()
        {
            bool smooth;
            Assert.AreEqual(2f, ViewFit.Scale(1920, 1080, 960, 540, out smooth)); // 1080p
            Assert.IsFalse(smooth);
            Assert.AreEqual(4f, ViewFit.Scale(3840, 2160, 960, 540, out smooth)); // 4K
            Assert.IsFalse(smooth);
        }

        [Test]
        public void OtherSizesFillSmoothly()
        {
            bool smooth;
            float s = ViewFit.Scale(2560, 1440, 960, 540, out smooth); // 1440p: 2.67배
            Assert.IsTrue(smooth);
            Assert.AreEqual(2560f / 960f, s, 1e-4);
        }

        [Test]
        public void WideScreenKeepsAspectByHeight()
        {
            bool smooth;
            // 21:9(2560×1080): 높이로 맞춰 2배, 양옆이 빈다.
            Assert.AreEqual(2f, ViewFit.Scale(2560, 1080, 960, 540, out smooth));
            Assert.IsFalse(smooth);
            // 16:10(1920×1200): 가로로 맞춰 2배, 위아래가 빈다.
            Assert.AreEqual(2f, ViewFit.Scale(1920, 1200, 960, 540, out smooth));
        }

        [Test]
        public void SmallWindowShrinksBelowOne()
        {
            bool smooth;
            float s = ViewFit.Scale(800, 450, 960, 540, out smooth);
            Assert.IsTrue(smooth);
            Assert.Less(s, 1f);
        }
    
        [Test]
        public void DoubleResArtFitsSameSizeAsSingle()
        {
            // 칸 48: 1배(16칸)는 3배, 2배(32칸, art 2)는 1.5배로 둘 다 48픽셀.
            Assert.AreEqual(48f, 16 * ViewFit.ArtFit(16, 16, 1, 48, 48));
            Assert.AreEqual(48f, 32 * ViewFit.ArtFit(32, 32, 2, 48, 48));
            // 위 여유(뛰기 4픽셀)와 최대 배율도 설계 픽셀 기준
            Assert.AreEqual(2f / 2f, ViewFit.ArtFit(32, 32, 2, 100, 40, 4));
            Assert.AreEqual(2f / 2f, ViewFit.ArtFit(32, 32, 2, 160, 160, 0, 2));
        }
    }
}
