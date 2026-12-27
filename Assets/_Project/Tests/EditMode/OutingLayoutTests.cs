// 역할: 나들이 채비 창의 칸이 모든 화면 비율에서 화면 안에 있고 서로 겹치지 않는지, 줄 수가 챙길 것 수와 맞는지 본다.
// 붙이는 곳: 없음(EditMode 테스트).
using BrambleSong.Logic;
using NUnit.Framework;

namespace BrambleSong.Tests
{
    public class OutingLayoutTests
    {
        // 16:9, 16:10, 21:9, 4:3에 가까운 창의 논리 크기
        private static readonly int[][] sizes = { new[] { 960, 540 }, new[] { 960, 600 }, new[] { 1290, 540 }, new[] { 960, 720 }, new[] { 1024, 576 } };

        [Test]
        public void EverythingStaysInTheFrameAndApart()
        {
            foreach (var z in sizes)
            {
                var l = OutingLayout.For(z[0], z[1]);
                string at = z[0] + "x" + z[1] + " ";
                Assert.IsTrue(l.Frame.X >= 0 && l.Frame.Y >= 0 && l.Frame.Right <= z[0] && l.Frame.Bottom <= z[1] - 30, at + "창이 화면이나 키 안내에 걸림");
                var all = new System.Collections.Generic.List<UiRect>(l.Row) { l.Title, l.Count, l.Close, l.Sub, l.Message };
                foreach (var r in all) Inside(l.Frame, r, at);
                Apart(at + "창", all.ToArray());
                foreach (var r in l.Row)
                {
                    var cells = new[] { OutingLayout.Picture(r), OutingLayout.Name(r), OutingLayout.Effect(r), OutingLayout.Cost(r), OutingLayout.Make(r), OutingLayout.Take(r) };
                    foreach (var c in cells) Inside(r, c, at);
                    Apart(at + "한 줄", cells);
                }
            }
        }

        [Test]
        public void EveryItemHasARow() { Assert.AreEqual(OutingRules.All.Length, OutingLayout.Rows); }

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
