// 역할: 떠돌이 상인 좌판 화면 배치 테스트 — 여러 화면 비율에서 칸이 겹치거나 화면 밖으로 나가지 않는지.
using BrambleSong.Logic;
using NUnit.Framework;

namespace BrambleSong.Tests
{
    public class PeddlerStallLayoutTests
    {
        private static readonly int[][] Screens = { new[] { 960, 540 }, new[] { 960, 600 }, new[] { 1260, 540 }, new[] { 1290, 540 }, new[] { 960, 720 }, new[] { 1920, 540 } };

        [Test]
        public void FitsEveryScreen()
        {
            foreach (var sc in Screens)
            {
                var l = PeddlerStallLayout.For(sc[0], sc[1]);
                var all = new UiRect(0, 0, sc[0], sc[1]);
                var back = new UiRect(sc[0] - 190, sc[1] - 30, 170, 28); // "Esc 나가기" 자리
                string where = sc[0] + "x" + sc[1];
                Apart(new[] { l.Hits[0], l.Hits[1], l.Hits[2], l.Note, l.Coins, l.Frame, back }, all, where);
                Apart(new[] { l.Hanging, l.Coins, l.Frame, back }, all, where + " 없는 날");
                Apart(new[] { l.Name, l.Picture, l.PictureSide, l.Line1, l.Line2, l.Price, l.Go, l.Hint }, l.Frame, where + " 액자");
                Apart(new[] { l.Name, l.AwayPicture, l.AwayHead, l.AwayBundle, l.AwayBundleText, l.AwayEgg, l.AwayEggText }, l.Frame, where + " 없는 날 액자");
                Apart(new[] { l.HangHead, l.HangBig, l.HangDay }, l.Hanging, where + " 쪽지");
            }
        }

        [Test]
        public void GoodsStandOnTheCounter()
        {
            var l = PeddlerStallLayout.For(960, 540);
            Assert.That(l.FootY, Is.InRange(l.Counter.Y, l.Counter.Y + 26), "물건 발치가 판매대 윗면에 닿는다");
            for (int i = 0; i < PeddlerStallLayout.Goods; i++)
            {
                Assert.That(l.FootX[i], Is.InRange(l.LeftPost.Right, l.RightPost.X));
                Assert.IsTrue(Inside(l.Prices[i], l.Hits[i]), "값표를 눌러도 골라진다 " + i);
            }
        }

        private static bool Inside(UiRect a, UiRect b) { return a.X >= b.X && a.Y >= b.Y && a.Right <= b.Right && a.Bottom <= b.Bottom; }

        private static void Apart(UiRect[] cells, UiRect inside, string where)
        {
            for (int i = 0; i < cells.Length; i++)
            {
                Assert.IsTrue(Inside(cells[i], inside), where + " 칸 " + i + "이 밖으로 나감");
                for (int k = i + 1; k < cells.Length; k++) Assert.IsFalse(cells[i].Overlaps(cells[k]), where + " 칸 " + i + "과 " + k + "가 겹침");
            }
        }
    }
}
