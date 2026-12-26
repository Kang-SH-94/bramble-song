// 역할: 악기 공방 화면 배치·상태 테스트 — 여러 화면 비율에서 칸이 겹치거나 화면 밖으로 나가지 않는지, 재료가 몇 개든 칸 안에 들어가는지, 악기 상태가 규칙과 맞는지.
using System.Collections.Generic;
using BrambleSong.Logic;
using NUnit.Framework;

namespace BrambleSong.Tests
{
    public class WorkshopLayoutTests
    {
        private static readonly int[][] Screens = { new[] { 960, 540 }, new[] { 960, 600 }, new[] { 1260, 540 }, new[] { 1290, 540 }, new[] { 960, 720 }, new[] { 1920, 540 } };

        [Test]
        public void FitsEveryScreenWithAndWithoutTheBell()
        {
            foreach (var sc in Screens)
                foreach (bool bell in new[] { false, true })
                {
                    string where = sc[0] + "x" + sc[1] + (bell ? " 방울" : "");
                    var l = WorkshopLayout.For(sc[0], sc[1], bell);
                    // 벽 테는 7칸, 액자 그림은 10칸 밖으로 나간다. 오른쪽 아래는 "Esc 나가기" 자리
                    var board = Grow(l.Board, 7);
                    var back = new UiRect(sc[0] - 20 - 150, sc[1] - 30, 150, 28);
                    Apart(new List<UiRect> { board, Grow(l.Frame, 10), l.Coins, l.Songs, l.Grow, back }, new UiRect(0, 0, sc[0], sc[1]), where);

                    int slots = bell ? WorkshopLayout.Slots : WorkshopLayout.Instruments;
                    var hits = new List<UiRect>();
                    for (int i = 0; i < slots; i++)
                    {
                        hits.Add(l.Hits[i]);
                        Assert.IsTrue(l.Names[i].Inside(l.Hits[i]) && l.Tags[i].Inside(l.Hits[i]), where + " 이름표가 누르는 자리 밖: " + i);
                        Assert.IsTrue(l.Pictures[i].Inside(l.Board), where + " 그림이 벽 밖: " + i);
                        Assert.IsFalse(l.Names[i].Overlaps(l.Pictures[i]), where + " 이름이 그림에 걸림: " + i);
                    }
                    Apart(hits, l.Board, where);
                }
        }

        [Test]
        public void PickedInstrumentPageHasNoOverlap()
        {
            var l = WorkshopLayout.For(960, 540, true);
            var owned = new List<UiRect> { l.Name, l.Picture, l.Range, l.SoundHead, l.Costs, l.Go, l.Hint };
            owned.AddRange(l.Medals);
            owned.AddRange(l.MedalTexts);
            Apart(owned, l.Frame, "가진 악기");
            Apart(new List<UiRect> { l.Name, l.BigPicture, l.Desc, l.Costs, l.Go, l.Hint }, l.Frame, "새 악기");
        }

        [Test]
        public void AnyNumberOfCostsFitsInTheRow()
        {
            var l = WorkshopLayout.For(960, 540, false);
            for (int n = 1; n <= WorkshopLayout.MaxCosts; n++)
            {
                var cells = new List<UiRect>();
                for (int i = 0; i < n; i++) cells.Add(l.Cost(i, n));
                Apart(cells, l.Costs, "재료 " + n + "개");
                Assert.GreaterOrEqual(cells[0].W, 36, "칸이 너무 좁아 수가 안 읽힌다: " + n);
            }
        }

        [Test]
        public void EveryCraftableInstrumentHasAPlaceOnTheWall()
        {
            Assert.AreEqual(WorkshopLayout.Instruments, WorkshopSlotRules.Order.Length);
            Assert.AreEqual(1 + VillageRules.CraftableInstruments.Length, WorkshopSlotRules.Order.Length, "악기를 더하면 벽 자리와 그림도 정한다");
            foreach (var i in VillageRules.CraftableInstruments) CollectionAssert.Contains(WorkshopSlotRules.Order, i);
        }

        [Test]
        public void StateFollowsWorkshopLevelAndMaterials()
        {
            var save = new SaveData();
            save.SetLevel(BuildingId.Workshop, 1);
            Assert.AreEqual(WorkshopSlotState.LockedCraft, WorkshopSlotRules.StateOf(save, Instrument.Drum));
            Assert.AreEqual(WorkshopSlotState.ShortCraft, WorkshopSlotRules.StateOf(save, Instrument.Harp));
            save.Coins = 999;
            for (int i = 0; i < CraftMaterials.Count; i++) save.AddMaterial((CraftMaterial)i, 99);
            Assert.AreEqual(WorkshopSlotState.CanCraft, WorkshopSlotRules.StateOf(save, Instrument.Harp));
            Assert.AreEqual(UpgradeResult.Done, BuildingRules.CraftInstrument(save, Instrument.Harp));
            // 만든 뒤에는 "만들 수 있어요"라고 하지 않는다
            Assert.IsTrue(WorkshopSlotRules.Owned(WorkshopSlotRules.StateOf(save, Instrument.Harp)));
            save.SetInstrumentGrade(Instrument.Harp, BuildingRules.MaxInstrumentGrade);
            Assert.AreEqual(WorkshopSlotState.Done, WorkshopSlotRules.StateOf(save, Instrument.Harp));
        }

        [Test]
        public void OpensOnWhatCanBeMadeNow()
        {
            var s = new[] { WorkshopSlotState.CanRefine, WorkshopSlotState.ShortCraft, WorkshopSlotState.CanCraft };
            Assert.AreEqual(2, WorkshopSlotRules.FirstPick(s, 3));
            s[2] = WorkshopSlotState.LockedCraft;
            Assert.AreEqual(0, WorkshopSlotRules.FirstPick(s, 3));
        }

        private static UiRect Grow(UiRect r, int by) { return new UiRect(r.X - by, r.Y - by, r.W + 2 * by, r.H + 2 * by); }

        private static void Apart(List<UiRect> rects, UiRect frame, string where)
        {
            for (int i = 0; i < rects.Count; i++)
            {
                Assert.IsTrue(rects[i].Inside(frame), where + " 칸 밖: " + i + " " + rects[i]);
                for (int k = i + 1; k < rects.Count; k++) Assert.IsFalse(rects[i].Overlaps(rects[k]), where + " 겹침: " + i + ", " + k);
            }
        }
    }
}
