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
    
        // 사용자(12-17): "해상도마다 비율은 다 맞춰야 해, 글씨가 깨지거나 겹치거나 넘지 않게".
        [TestCase(1280, 720)] [TestCase(1366, 768)] [TestCase(1920, 1080)] [TestCase(2560, 1440)] [TestCase(3840, 2160)]
        [TestCase(1920, 1200)] [TestCase(2560, 1600)] [TestCase(2560, 1080)] [TestCase(3440, 1440)] [TestCase(1600, 1200)]
        public void UiScaleMatchesWorldViewScale(int w, int h)
        {
            // 글·칸 배율 = 세계 그림판 배율: 어느 해상도에서도 HUD·메뉴가 세계 그림과 같은 비율로 보인다
            // (예전엔 1440p에서 세계 2.67배, 글·칸 2배라 UI만 작아졌다).
            bool smooth;
            float world = ViewFit.Scale(w, h, ViewFit.DesignWidth, ViewFit.DesignHeight, out smooth);
            Assert.AreEqual(world, ViewFit.UiScale(w, h), 0.0001f);
            // 설계 화면(960×540)이 늘 화면 안에 들어간다(칸이 화면 밖으로 안 나감).
            Assert.LessOrEqual(ViewFit.DesignWidth * ViewFit.UiScale(w, h), w + 0.01f);
            Assert.LessOrEqual(ViewFit.DesignHeight * ViewFit.UiScale(w, h), h + 0.01f);
        }

        [TestCase(1280, 720, 1)] [TestCase(1920, 1080, 2)] [TestCase(2560, 1440, 2)] [TestCase(3840, 2160, 4)]
        [TestCase(1600, 1200, 1)] [TestCase(3440, 1440, 2)] [TestCase(800, 450, 1)]
        public void FontScaleIsWholeAndNeverBiggerThanBoxes(int w, int h, int expected)
        {
            // 픽셀 글꼴은 정수배에서만 또렷하다. 칸 배율보다 크면 글이 칸을 넘친다(4:3에서 글 2배·칸 1.67배였을 일).
            int k = ViewFit.FontScale(w, h);
            Assert.AreEqual(expected, k);
            Assert.LessOrEqual(k, System.Math.Max(1f, ViewFit.UiScale(w, h)) + 0.001f);
        }

        [Test]
        public void SnapKeepsNeighboursTouching()
        {
            // 소수 배율에서 칸을 정수 픽셀에 맞춰도 이웃한 두 칸 사이에 틈·겹침이 없다.
            float s = 2.6667f;
            float x1 = 10 * s, y1 = 0, w1 = 7 * s, h1 = 5 * s;
            float x2 = 17 * s, y2 = 0, w2 = 7 * s, h2 = 5 * s;
            ViewFit.Snap(ref x1, ref y1, ref w1, ref h1);
            ViewFit.Snap(ref x2, ref y2, ref w2, ref h2);
            Assert.AreEqual(x1 + w1, x2);
            Assert.AreEqual(System.Math.Round(x1), x1);
        }
}
}
