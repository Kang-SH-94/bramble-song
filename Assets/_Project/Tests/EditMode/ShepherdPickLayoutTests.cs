// 역할: 목동 고르기 창 자리 계산(ShepherdPickLayout) 검사 — 해상도마다 제목·액자·이름표가 화면 안에 있고 서로·키 안내 띠와 겹치지 않는지.
using System.IO;
using BrambleSong.Logic;
using NUnit.Framework;

namespace BrambleSong.Tests
{
    public class ShepherdPickLayoutTests
    {
        // 논리 픽셀: 16:9, 16:10, 21:9, 4:3, 작은 창
        [TestCase(960, 540)]
        [TestCase(960, 600)]
        [TestCase(1290, 540)]
        [TestCase(960, 720)]
        [TestCase(853, 480)]
        public void EverythingFitsWithoutOverlap(int w, int h)
        {
            var l = ShepherdPickLayout.For(w, h);
            var bar = MenuLayout.BottomBar(w, h);
            Assert.GreaterOrEqual(l.Title.Y, 0);
            Assert.GreaterOrEqual(l.Note.Y, l.Title.Bottom);
            for (int i = 0; i < ShepherdPickLayout.Count; i++)
            {
                var c = l.Card(i);
                Assert.Greater(c.W, ShepherdPickLayout.PlateW, "이름표가 액자보다 넓다");
                Assert.GreaterOrEqual(c.X - ShepherdPickLayout.FrameRoom, 0);
                Assert.LessOrEqual(c.X + c.W + ShepherdPickLayout.FrameRoom, w);
                Assert.GreaterOrEqual(c.Y - ShepherdPickLayout.FrameRoom, l.Note.Bottom, "액자 윗 테가 안내 글을 덮는다");
                Assert.LessOrEqual(l.Plate(i).Bottom, bar.Y, "이름표가 키 안내 띠를 덮는다");
            }
            Assert.Greater(l.Right.X - (l.Left.X + l.Left.W), ShepherdPickLayout.FrameRoom * 2, "액자 테끼리 겹친다");
        }

        [TestCase(16f, 9f)]
        [TestCase(21f, 9f)]
        [TestCase(0.68f, 1f)]
        public void CoverKeepsPictureShape(float w, float h)
        {
            float u, v, uw, vh;
            ShepherdPickLayout.Cover(1280, 720, w, h, 0.5f, out u, out v, out uw, out vh);
            Assert.IsTrue(u >= 0f && v >= 0f && u + uw <= 1.001f && v + vh <= 1.001f);
            Assert.AreEqual(w / h, uw * 1280 / (vh * 720), 0.01f, "그림이 늘어난다");
        }

        [TestCase("shepherd_m")]
        [TestCase("shepherd_f")]
        public void ShepherdPictureExists(string name)
        {
            var dir = new DirectoryInfo(TestContext.CurrentContext.TestDirectory);
            while (dir != null && !Directory.Exists(Path.Combine(dir.FullName, "Assets/_Project"))) dir = dir.Parent;
            Assert.IsNotNull(dir);
            Assert.IsTrue(File.Exists(Path.Combine(dir.FullName, "Assets/_Project/Art/Shepherd/Resources/ShepherdArt/" + name + ".bytes")), name);
        }
    }
}
