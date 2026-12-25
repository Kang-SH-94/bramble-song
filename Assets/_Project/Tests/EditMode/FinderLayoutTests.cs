// 역할: 찾기 창 배치(FinderLayout) 자동 테스트. 여러 화면 비율에서 칸이 겹치거나 창 밖으로 나가지 않는지, 고른 칸이 늘 보이는지 본다.
using System.Collections.Generic;
using BrambleSong.Logic;
using NUnit.Framework;

namespace BrambleSong.Tests
{
    public class FinderLayoutTests
    {
        // 논리 화면: 16:9, 16:10, 21:9, 4:3에 가까운 창
        private static readonly int[][] Screens = { new[] { 960, 540 }, new[] { 960, 600 }, new[] { 1260, 540 }, new[] { 1290, 540 }, new[] { 960, 720 }, new[] { 864, 540 } };

        [Test]
        public void NothingOverlapsOrLeavesPanel([Values(0, 1, 2, 3, 4, 5)] int screen, [Values(0, 74)] int topH, [Values(true, false)] bool foot, [Values(286, 316)] int sideW)
        {
            int w = Screens[screen][0], h = Screens[screen][1];
            var o = FinderLayout.For(w, h, 4, 100, topH, foot, sideW);
            var screenRect = new UiRect(FinderLayout.FrameOut, FinderLayout.FrameOut, w - 2 * FinderLayout.FrameOut, h - 2 * FinderLayout.FrameOut);
            Assert.IsTrue(o.Panel.Inside(screenRect));
            Assert.IsTrue(o.SidePanel.Inside(screenRect));
            Assert.IsFalse(o.Panel.Overlaps(o.SidePanel));
            Assert.IsTrue(o.Side.Inside(o.SidePanel));
            Assert.Less(o.Panel.Bottom, MenuLayout.BottomBar(w, h).Y - FinderLayout.FrameOut, "액자가 아래 키 안내 띠를 덮는다");
            var parts = new List<UiRect> { o.Search, o.Order, o.Tabs, o.Grid, o.Scroll };
            if (topH > 0) parts.Add(o.Top);
            if (foot) parts.Add(o.Foot);
            for (int i = 0; i < parts.Count; i++)
            {
                Assert.IsTrue(parts[i].Inside(o.Panel), "창 밖: " + parts[i]);
                for (int k = i + 1; k < parts.Count; k++) Assert.IsFalse(parts[i].Overlaps(parts[k]), parts[i] + " / " + parts[k]);
            }
            Assert.GreaterOrEqual(o.Rows, 2);
            for (int s = 0; s < o.Rows * o.Columns; s++) Assert.IsTrue(o.Card(s).Inside(o.Grid), "카드가 목록 밖: " + o.Card(s));
        }

        [Test]
        public void SelectedCardIsAlwaysVisible()
        {
            var o = FinderLayout.For(960, 540, 4, 100, 0, true);
            const int count = 103;
            int top = 0, sel = 0;
            var rng = new System.Random(3);
            for (int n = 0; n < 2000; n++)
            {
                int d = rng.Next(4);
                sel = FinderLayout.Move(sel, d == 0 ? 1 : d == 1 ? -1 : 0, d == 2 ? 1 : d == 3 ? -1 : 0, o.Columns, count);
                Assert.That(sel, Is.InRange(0, count - 1));
                top = o.TopRowFor(top, sel, count);
                Assert.That(sel / o.Columns - top, Is.InRange(0, o.Rows - 1));
            }
            Assert.AreEqual(-1, FinderLayout.Move(5, 1, 0, 4, 0));
        }
    }
}
