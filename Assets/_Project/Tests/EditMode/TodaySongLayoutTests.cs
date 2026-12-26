// 역할: 오늘의 노래 화면(고르기, 부르기, 결과)의 칸이 모든 화면 비율에서 화면 안에 있고 서로 겹치지 않는지 본다.
// 붙이는 곳: 없음(EditMode 테스트).
using BrambleSong.Logic;
using NUnit.Framework;

namespace BrambleSong.Tests
{
    public class TodaySongLayoutTests
    {
        // 16:9, 16:10, 21:9, 4:3에 가까운 창의 논리 크기
        private static readonly int[][] sizes = { new[] { 960, 540 }, new[] { 960, 600 }, new[] { 1290, 540 }, new[] { 960, 720 }, new[] { 1024, 576 } };

        [Test]
        public void EverythingStaysOnScreenAndApart()
        {
            foreach (var z in sizes)
            {
                var l = TodaySongLayout.For(z[0], z[1]);
                string at = z[0] + "x" + z[1] + " ";
                foreach (var r in new[] { l.Frame, l.Score, l.Keys, l.Name, l.Quit, l.How, l.Try, l.Shepherd, l.End, l.Result })
                    Assert.IsTrue(r.X >= 0 && r.Y >= 0 && r.Right <= z[0] && r.Bottom <= z[1], at + "화면 밖: " + r.X + "," + r.Y + " " + r.W + "x" + r.H);

                foreach (var r in l.Card) Inside(l.Frame, r, at + "카드");
                Inside(l.Frame, l.Go, at + "부르기");
                Inside(l.Frame, l.Orgel, at + "오르골");
                Inside(l.Frame, l.OrgelNote, at + "오르골 설명");
                Inside(l.Frame, l.Close, at + "닫기");
                Inside(l.Score, l.Art, at + "그림");
                Inside(l.Art, l.Play, at + "노는 자리");
                Inside(l.End, l.EndAgain, at + "시범 다시");
                Inside(l.End, l.EndTry, at + "직접 불러 보기");
                Inside(l.Result, l.ResultCard, at + "결과 카드");
                Inside(l.Result, l.ResultBack, at + "돌아가기");

                Apart(at + "고르기", l.Title, l.Sub, l.Card[0], l.Card[1], l.Card[2], l.Card[3], l.Go, l.Orgel, l.OrgelNote, l.Close);
                Apart(at + "부르기", l.Score, l.Keys, l.Name, l.Quit, l.How, l.Try, l.Shepherd);
                Apart(at + "결과", l.ResultTitle, l.ResultCard, l.ResultDay, l.ResultCoins, l.ResultSame, l.ResultBack);
            }
        }

        private static void Inside(UiRect box, UiRect r, string what)
        {
            Assert.IsTrue(r.X >= box.X && r.Y >= box.Y && r.Right <= box.Right && r.Bottom <= box.Bottom, what + " 칸이 판 밖으로 나감");
        }

        private static void Apart(string what, params UiRect[] all)
        {
            for (int i = 0; i < all.Length; i++)
                for (int k = i + 1; k < all.Length; k++)
                    Assert.IsFalse(all[i].X < all[k].Right && all[k].X < all[i].Right && all[i].Y < all[k].Bottom && all[k].Y < all[i].Bottom, what + ": " + i + "번과 " + k + "번 칸이 겹침");
        }
    }
}
