// 역할: 공연 테스트 창 배치(BandTestLayout) 자동 테스트. 여러 화면 비율에서 칸이 액자 밖으로 나가거나 서로 겹치지 않는지 본다.
using System.Collections.Generic;
using BrambleSong.Logic;
using NUnit.Framework;

namespace BrambleSong.Tests
{
    public class BandTestLayoutTests
    {
        // 논리 화면: 16:9, 16:10, 21:9, 4:3에 가까운 창, 좁은 창
        private static readonly int[][] Screens = { new[] { 960, 540 }, new[] { 960, 600 }, new[] { 1260, 540 }, new[] { 1290, 540 }, new[] { 960, 720 }, new[] { 864, 540 } };

        [Test]
        public void NothingOverlapsOrLeavesItsFrame([Values(0, 1, 2, 3, 4, 5)] int screen)
        {
            int w = Screens[screen][0], h = Screens[screen][1];
            var o = BandTestLayout.For(w, h, 1 + BandModifiers.All.Length);
            var left = new List<UiRect> { o.SongHead, o.Art, o.Name, o.Tags, o.Change, o.RecentHead, o.RecentPick };
            left.AddRange(o.Recent);
            left.AddRange(o.Length);
            Check(left, o.Left);
            Assert.GreaterOrEqual(o.Art.H, 100, "곡 그림이 너무 납작하다");
            var right = new List<UiRect> { o.DifficultyHead, o.KeysHead, o.SpeedHead, o.HelpHead, o.Speed, o.OffsetHead, o.Offset, o.OffsetZero, o.OffsetTune, o.Start };
            if (BandTestLayout.MarkStyle > 0) right.Add(o.LevelBar);
            right.AddRange(o.Difficulty);
            right.AddRange(o.Keys);
            right.AddRange(o.Switches);
            Check(right, o.Right);
            var middle = new UiRect(o.Left.Right + FinderLayout.FrameOut, 0, o.Right.X - o.Left.Right - 2 * FinderLayout.FrameOut, MenuLayout.BottomBar(w, h).Y - 4);
            var center = new List<UiRect> { o.Lineup, o.Combo };
            center.AddRange(o.Seat);
            Check(center, middle);
            for (int i = 0; i < o.Seat.Length; i++)
            {
                Assert.IsTrue(o.Labi[i].Inside(o.Seat[i]));
                Assert.IsTrue(o.Plate[i].Inside(o.Seat[i]));
                Assert.IsFalse(o.Labi[i].Overlaps(o.Plate[i]), "이름표가 라비 발을 가린다");
            }
        }

        /// <summary>마을 무대 창: 자리 수가 달라도 탭·안내·받을 것까지 서로 겹치지 않는다. 안내 자리는 쪽지 셋(왜 하는지·합주 보너스·라비 세우기)이 다 들어갈 높이다.</summary>
        [Test]
        public void StageWindowPartsFit([Values(0, 1, 2, 3, 4, 5)] int screen, [Values(3, 4, 5)] int seats)
        {
            int w = Screens[screen][0], h = Screens[screen][1];
            var o = BandTestLayout.For(w, h, BandModifiers.All.Length, true, seats);
            var left = new List<UiRect> { o.SongHead, o.Art, o.Name, o.Tags, o.Change, o.Preview, o.RecentHead, o.RecentPick };
            left.AddRange(o.Recent);
            left.AddRange(o.Length);
            Check(left, o.Left);
            var right = new List<UiRect> { o.DifficultyHead, o.KeysHead, o.SpeedHead, o.HelpHead, o.Speed, o.RewardHead, o.Start };
            if (BandTestLayout.MarkStyle > 0) right.Add(o.LevelBar);
            right.AddRange(o.Difficulty);
            right.AddRange(o.Keys);
            right.AddRange(o.Switches);
            right.AddRange(o.Reward);
            Check(right, o.Right);
            var center = new List<UiRect> { o.Tabs, o.Guide };
            for (int i = 0; i < seats; i++) center.Add(o.Seat[i]);
            Check(center, new UiRect(o.Left.Right + FinderLayout.FrameOut, 0, o.Right.X - o.Left.Right - 2 * FinderLayout.FrameOut, MenuLayout.BottomBar(w, h).Y - 4));
            Assert.GreaterOrEqual(o.Guide.H, 150, "안내 쪽지가 라비 머리를 덮는다");
        }

        /// <summary>연습 탭은 굴리지 않고 한눈에 들어와야 한다(높이 340). 액자는 탭 줄과 아래 키 안내 사이에 있다.</summary>
        [Test]
        public void StagePageFrameHoldsPracticeTab([Values(0, 1, 2, 3, 4, 5)] int screen)
        {
            int w = Screens[screen][0], h = Screens[screen][1];
            var frame = BandTestLayout.PageFrame(w, h);
            Assert.GreaterOrEqual(frame.Y - FinderLayout.FrameOut, BandTestLayout.TabsY + BandTestLayout.TabsH);
            Assert.LessOrEqual(frame.Bottom + FinderLayout.FrameOut, MenuLayout.BottomBar(w, h).Y);
            Assert.GreaterOrEqual(frame.X, 0);
            Assert.GreaterOrEqual(BandTestLayout.PageInner(frame).H, 330);
        }

        private static void Check(List<UiRect> parts, UiRect frame)
        {
            for (int i = 0; i < parts.Count; i++)
            {
                Assert.IsTrue(parts[i].Inside(frame), "밖으로 나감: " + parts[i]);
                for (int k = i + 1; k < parts.Count; k++) Assert.IsFalse(parts[i].Overlaps(parts[k]), parts[i] + " / " + parts[k]);
            }
        }
    }
}
