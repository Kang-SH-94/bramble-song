// 역할: UI 그림 부품 표(UiPartTable)가 실제 그림과 맞는지 지킨다.
//       경계가 0이면 테두리가 판 전체로 늘어나 흐린 띠가 되고, 경계가 그림보다 크면 모서리가 뒤집혀 그려진다(작업 규칙 2번: 9-slice 표).
// 붙이는 곳: 없음 (EditMode 테스트).
using System;
using System.IO;
using BrambleSong.Logic;
using NUnit.Framework;

namespace BrambleSong.Tests
{
    public class UiPartTableTests
    {
        private static string Folder()
        {
            var dir = new DirectoryInfo(TestContext.CurrentContext.TestDirectory);
            while (dir != null && !Directory.Exists(Path.Combine(dir.FullName, "Assets", "_Project"))) dir = dir.Parent;
            string root = dir != null ? dir.FullName : Directory.GetCurrentDirectory();
            return Path.Combine(root, "Assets", "_Project", "Art", "UI", "Resources", "UiParts");
        }

        private static int ReadInt(byte[] b, int at) { return (b[at] << 24) | (b[at + 1] << 16) | (b[at + 2] << 8) | b[at + 3]; }

        [Test]
        public void TableHasOneRowPerPart()
        {
            Assert.AreEqual(Enum.GetValues(typeof(UiPart)).Length, UiPartTable.Count);
        }

        [Test]
        public void EveryPartHasAnImageThatFitsItsCut()
        {
            foreach (UiPart part in Enum.GetValues(typeof(UiPart)))
            {
                var info = UiPartTable.Get(part);
                string path = Path.Combine(Folder(), info.File + ".bytes");
                Assert.IsTrue(File.Exists(path), part + " 그림이 없다: " + path);
                var png = File.ReadAllBytes(path);
                int w = ReadInt(png, 16), h = ReadInt(png, 20); // PNG 머리말(IHDR)의 너비·높이
                Assert.LessOrEqual(Math.Max(w, h), 2048, part + " 그림이 너무 크다");
                if (part >= UiPart.Crest) { Assert.IsTrue(info.Cut.IsZero, part + "은 늘리지 않는 그림이다"); continue; }
                Assert.Greater(info.Cut.Top, 0); Assert.Greater(info.Cut.Bottom, 0);
                Assert.Greater(info.Cut.Left, 0); Assert.Greater(info.Cut.Right, 0);
                Assert.Less(info.Cut.Left + info.Cut.Right, w, part + " 가운데 늘릴 자리가 없다");
                Assert.Less(info.Cut.Top + info.Cut.Bottom, h, part + " 가운데 늘릴 자리가 없다");
                Assert.IsFalse(info.Draw.IsZero, part + " 그리는 두께가 없다");
            }
        }

        [Test]
        public void SmallBoxShrinksCornersInsteadOfOverlapping()
        {
            var e = new UiEdges(16, 31, 16, 31);
            Assert.AreEqual(1f, UiPartTable.Shrink(e, 200, 60), 0.001f);
            float k = UiPartTable.Shrink(e, 100, 16);
            Assert.LessOrEqual(k * 32, 16.001f);
            Assert.LessOrEqual(UiPartTable.Shrink(e, 20, 60) * 62, 20.001f);
        }

        [Test]
        public void FrameNeverLeavesTheScreen()
        {
            Assert.AreEqual(17f, UiPartTable.FrameOutset(100, 100, 500, 400, 960, 540, 17f));
            Assert.AreEqual(8f, UiPartTable.FrameOutset(100, 100, 500, 532, 960, 540, 17f));
            Assert.AreEqual(0f, UiPartTable.FrameOutset(-5, 100, 500, 400, 960, 540, 17f));
        }
    }
}
