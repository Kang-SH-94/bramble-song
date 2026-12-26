// 역할: 오두막·상점 화면 배치 테스트 — 여러 화면 비율에서 칸이 겹치거나 화면 밖으로 나가지 않는지, 자기 단추가 달 안에 있는지, 물건이 선반 위에 놓이는지.
using System.Collections.Generic;
using BrambleSong.Logic;
using NUnit.Framework;

namespace BrambleSong.Tests
{
    public class CabinLayoutTests
    {
        private static readonly int[][] Screens = { new[] { 960, 540 }, new[] { 960, 600 }, new[] { 1260, 540 }, new[] { 1290, 540 }, new[] { 960, 720 }, new[] { 1920, 540 } };

        [Test]
        public void RoomFitsEveryScreen()
        {
            foreach (var sc in Screens)
            {
                string where = sc[0] + "x" + sc[1];
                var l = CabinRoomLayout.For(sc[0], sc[1]);
                var stand = new UiRect(l.StandX - 91, l.StandFoot - l.StandH, 182, l.StandH); // 일러스트 420×1016의 너비
                // 오른쪽 아래 "Esc 나가기" 자리(가장 긴 언어도 이 안)
                var back = new UiRect(sc[0] - 20 - 150, sc[1] - 30, 150, 28);
                Apart(new List<UiRect> { stand, l.Day, l.Left, l.Sleep, l.Note, l.Rest, l.Paper, l.Wardrobe, l.Shop, l.Dex, back }, new UiRect(0, 0, sc[0], sc[1]), where);
                // 확인 쪽지는 자기 단추와 시간 칸 사이에 뜬다(자기 확인 쪽지와는 한꺼번에 뜨지 않는다)
                Apart(new List<UiRect> { stand, l.Sleep, l.RestNote, l.Rest, l.Paper }, new UiRect(0, 0, sc[0], sc[1]), where);
                var row = new List<UiRect>(l.RestSlots) { l.RestHead, l.RestNow };
                Apart(row, l.Rest, where);
            }
        }

        [Test]
        public void SleepButtonStaysInsideTheMoon()
        {
            foreach (var sc in Screens)
            {
                var l = CabinRoomLayout.For(sc[0], sc[1]);
                foreach (var r in new[] { l.Day, l.Left, l.Sleep })
                    foreach (int x in new[] { r.X, r.Right })
                        foreach (int y in new[] { r.Y, r.Bottom })
                        {
                            float dx = x - l.MoonX, dy = y - l.MoonY;
                            Assert.LessOrEqual(dx * dx + dy * dy, l.MoonR * l.MoonR, sc[0] + "x" + sc[1]);
                        }
            }
        }

        [Test]
        public void MoonPictureCoversTheScreen()
        {
            foreach (var sc in Screens)
                Assert.IsTrue(new UiRect(0, 0, sc[0], sc[1]).Inside(CabinRoomLayout.For(sc[0], sc[1]).Back), sc[0] + "x" + sc[1]);
        }

        [Test]
        public void CabinPanelCountsShopItemsFromTheLayout()
        {
            // CabinPanel은 Unity 코드라 여기서 돌릴 수 없어 글로 본다: 물건 수를 따로 적으면 물건을 더할 때 오두막이 오류로 비어 버린다(노래 오르골 버그).
            var dir = new System.IO.DirectoryInfo(TestContext.CurrentContext.TestDirectory);
            string path = null;
            for (; dir != null && path == null; dir = dir.Parent)
            {
                var p = System.IO.Path.Combine(dir.FullName, "Assets", "_Project", "Scripts", "Village", "Panels", "CabinPanel.cs");
                if (System.IO.File.Exists(p)) path = p;
            }
            Assert.IsNotNull(path, "CabinPanel.cs를 찾지 못했다");
            StringAssert.Contains("const int ItemCount = CabinShopLayout.ItemCount;", System.IO.File.ReadAllText(path));
        }

        [Test]
        public void ShopFitsEveryScreen()
        {
            foreach (var sc in Screens)
            {
                string where = sc[0] + "x" + sc[1];
                var l = CabinShopLayout.For(sc[0], sc[1]);
                var screen = new UiRect(0, 0, sc[0], sc[1]);
                // 액자 그림은 칸 밖으로 10칸 나간다
                var frame = new UiRect(l.Frame.X - 10, l.Frame.Y - 10, l.Frame.W + 20, l.Frame.H + 20);
                Apart(new List<UiRect> { frame, l.Coins, l.Boards[0], l.Boards[1], l.Boards[2] }, screen, where);
                Apart(new List<UiRect> { l.Name, l.Picture, l.Pips, l.Desc, l.Reason, l.Buy }, l.Frame, where);
                var shelf = new List<UiRect>(l.Items) { l.InstrumentNote, l.SlotHead };
                shelf.AddRange(l.Heads);
                Apart(shelf, l.Cabinet, where);
                Apart(new List<UiRect>(l.Hits), l.Cabinet, where);
            }
        }

        [Test]
        public void EveryItemStandsOnAShelfWithItsTagOnTheBoard()
        {
            Assert.AreEqual(GearShopRules.Order.Length, CabinShopLayout.ItemCount, "물건을 더하면 진열대 자리도 정한다");
            var l = CabinShopLayout.For(960, 540);
            for (int i = 0; i < CabinShopLayout.ItemCount; i++)
            {
                bool on = false;
                foreach (var b in l.Boards) on |= l.Items[i].Bottom == b.Y && l.Tags[i].Inside(b);
                Assert.IsTrue(on, "공중에 뜬 물건: " + GearShopRules.Order[i]);
            }
        }

        private static void Apart(List<UiRect> rects, UiRect frame, string where)
        {
            for (int i = 0; i < rects.Count; i++)
            {
                Assert.IsTrue(rects[i].Inside(frame), where + " 칸 밖: " + i);
                for (int k = i + 1; k < rects.Count; k++) Assert.IsFalse(rects[i].Overlaps(rects[k]), where + " 겹침: " + i + ", " + k);
            }
        }
    }
}
