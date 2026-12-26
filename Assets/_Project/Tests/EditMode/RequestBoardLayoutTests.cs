// 역할: 의뢰 게시판·수집 기록 화면 배치 테스트 — 여러 화면 비율에서 칸이 겹치거나 화면 밖으로 나가지 않는지, 메달 테가 한 만큼만 차는지.
using BrambleSong.Logic;
using NUnit.Framework;

namespace BrambleSong.Tests
{
    public class RequestBoardLayoutTests
    {
        private static readonly int[][] Screens = { new[] { 960, 540 }, new[] { 960, 600 }, new[] { 1260, 540 }, new[] { 1290, 540 }, new[] { 960, 720 }, new[] { 1920, 540 } };

        [Test]
        public void BoardFitsEveryScreen()
        {
            foreach (var sc in Screens)
            {
                var l = RequestBoardLayout.For(sc[0], sc[1]);
                var all = new UiRect(0, 0, sc[0], sc[1]);
                var back = new UiRect(sc[0] - 190, sc[1] - 30, 170, 28); // "Esc 나가기" 자리
                string where = sc[0] + "x" + sc[1];
                Apart(new[] { l.Board, l.Friends, l.Records, l.Coins, l.Frame, back }, all, where);
                Apart(l.Note, l.Board, where + " 쪽지");
                Apart(new[] { l.Empty }, l.Board, where + " 빈 게시판");
                for (int n = 1; n <= RequestBoardLayout.MaxRewards; n++)
                {
                    var gifts = new UiRect[n];
                    for (int i = 0; i < n; i++) gifts[i] = l.Reward(i, n, false);
                    Apart(Join(new[] { l.Name, l.Person, l.Item, l.Count, l.Goal, l.RewardHead, l.Go, l.Swap }, gifts), l.Frame, where + " 액자, 보상 " + n);
                    for (int i = 0; i < n; i++) gifts[i] = l.Reward(i, n, true);
                    Apart(Join(new[] { l.Name, l.ThanksPerson, l.ThanksText, l.Hearts, l.HeartText, l.ThanksHead }, gifts), l.Frame, where + " 인사, 보상 " + n);
                }
                Apart(new[] { l.Goal, l.SwapNote, l.Go, l.Swap }, l.Frame, where + " 바꾸기 확인");
            }
        }

        [Test]
        public void ShelfHoldsEveryMilestone()
        {
            int count = MilestoneRules.All.Length;
            foreach (var sc in Screens)
            {
                var l = MilestoneShelfLayout.For(sc[0], sc[1], count);
                var all = new UiRect(0, 0, sc[0], sc[1]);
                var back = new UiRect(sc[0] - 190, sc[1] - 30, 170, 28);
                string where = sc[0] + "x" + sc[1];
                Apart(new[] { l.Board, l.BackToBoard, l.ClaimAll, l.Coins, l.Threads, l.Frame, back }, all, where);
                Apart(l.Hits, l.Board, where + " 메달");
                for (int i = 0; i < count; i++) Apart(new[] { l.Medals[i], l.Texts[i] }, l.Hits[i], where + " 메달 " + i);
                Apart(new[] { l.Picture, l.Name, l.Bar, l.RewardHead, l.Reward(0, 3), l.Reward(1, 3), l.Reward(2, 3), l.Go }, l.Frame, where + " 액자");
            }
        }

        [TestCase(0, 10, 0)]
        [TestCase(1, 100, 1)] // 조금이라도 했으면 보인다
        [TestCase(5, 10, 12)]
        [TestCase(99, 100, 23)] // 다 하기 전에는 꽉 차 보이지 않는다
        [TestCase(10, 10, 24)]
        [TestCase(12, 10, 24)]
        public void RingShowsHowMuchIsDone(int have, int target, int steps)
        {
            Assert.AreEqual(steps, MilestoneShelfLayout.RingFill(have, target));
        }

        private static UiRect[] Join(UiRect[] a, UiRect[] b)
        {
            var o = new UiRect[a.Length + b.Length];
            a.CopyTo(o, 0);
            b.CopyTo(o, a.Length);
            return o;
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
