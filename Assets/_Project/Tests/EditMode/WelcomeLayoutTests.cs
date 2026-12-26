// 역할: 마중 자리 초대 창의 칸이 모든 화면 비율에서 화면 안에 있고 서로 겹치지 않는지, 드는 부품 칸이 모자라지 않는지 본다.
// 붙이는 곳: 없음(EditMode 테스트).
using System;
using BrambleSong.Logic;
using NUnit.Framework;

namespace BrambleSong.Tests
{
    public class WelcomeLayoutTests
    {
        // 16:9, 16:10, 21:9, 4:3에 가까운 창의 논리 크기
        private static readonly int[][] sizes = { new[] { 960, 540 }, new[] { 960, 600 }, new[] { 1290, 540 }, new[] { 960, 720 }, new[] { 1024, 576 } };

        [Test]
        public void EverythingStaysInTheFrameAndApart()
        {
            foreach (var z in sizes)
            {
                var l = WelcomeLayout.For(z[0], z[1]);
                string at = z[0] + "x" + z[1] + " ";
                Assert.IsTrue(l.Frame.X >= 0 && l.Frame.Y >= 0 && l.Frame.Right <= z[0] && l.Frame.Bottom <= z[1] - 30, at + "창이 화면이나 키 안내에 걸림");
                var left = new System.Collections.Generic.List<UiRect>(l.Card) { l.Title, l.Slots, l.Close, l.Sub, l.Prev, l.Next, l.PageText, l.Side };
                foreach (var r in left) Inside(l.Frame, r, at);
                Apart(at + "창", left.ToArray());
                var side = new System.Collections.Generic.List<UiRect>(l.Cost) { l.Picture, l.Name, l.Grade, l.Where, l.When, l.CostHead, l.Lumi, l.LumiNote, l.Message, l.Go };
                foreach (var r in side) Inside(l.Side, r, at);
                Apart(at + "고른 라비", side.ToArray());
            }
        }

        [Test]
        public void EveryCostFitsTheCells()
        {
            foreach (var s in MonsterCatalog.All.Values)
            {
                int n = 0;
                foreach (RanchPart p in Enum.GetValues(typeof(RanchPart))) if (WelcomeRules.Need(s, p, true) > 0) n++;
                Assert.LessOrEqual(n, WelcomeLayout.CostCells, s.Id);
            }
        }

        private static void Inside(UiRect box, UiRect r, string what)
        {
            Assert.IsTrue(r.X >= box.X && r.Y >= box.Y && r.Right <= box.Right && r.Bottom <= box.Bottom, what + r.X + "," + r.Y + " 칸이 판 밖으로 나감");
        }

        private static void Apart(string what, UiRect[] all)
        {
            for (int i = 0; i < all.Length; i++)
                for (int k = i + 1; k < all.Length; k++)
                    Assert.IsFalse(all[i].Overlaps(all[k]), what + ": " + i + "번과 " + k + "번 칸이 겹침");
        }
    }
}
