// 역할: 서식지 해금 규칙 테스트 (튜토리얼 판은 빈터만, 배우는 순서대로 열림, 옛 저장·건너뛰기는 모두 열림, 악기 조건).
using System.Collections.Generic;
using BrambleSong.Logic;
using NUnit.Framework;

namespace BrambleSong.Tests
{
    public class HabitatUnlockRulesTests
    {
        private static SaveData NewSave(HabitatUnlockMode mode) { return new SaveData { HabitatUnlock = (int)mode, ShepherdVersion = 1 }; }

        private static void ReachLevel(SaveData save, int level) { save.ShepherdExp = ShepherdLevelRules.TotalFor(level); }

        [Test]
        public void ScreenEntryFallsBackToGladeWhenLocked()
        {
            // 들어가는 길이 잠금 검사를 빠뜨려도 서식지 화면 입구에서 막는다(해금 조건 우회 갈래)
            var save = NewSave(HabitatUnlockMode.Tutorial);
            Assert.AreEqual(HabitatId.Glade, HabitatUnlockRules.SafeEntry(save, HabitatId.Cave));
            Assert.AreEqual(HabitatId.Glade, HabitatUnlockRules.SafeEntry(save, HabitatId.Spring));
            HabitatUnlockRules.OpenAllForTest(save);
            Assert.AreEqual(HabitatId.Cave, HabitatUnlockRules.SafeEntry(save, HabitatId.Cave));
        }

        [Test]
        public void TutorialSaveOpensOnlyGlade()
        {
            var save = NewSave(HabitatUnlockMode.Tutorial);
            Assert.IsTrue(HabitatUnlockRules.IsOpen(save, HabitatId.Glade));
            Assert.IsFalse(HabitatUnlockRules.IsOpen(save, HabitatId.Spring));
            Assert.IsFalse(HabitatUnlockRules.IsOpen(save, HabitatId.Swamp));
            Assert.IsFalse(HabitatUnlockRules.IsOpen(save, HabitatId.Cave));
            Assert.IsFalse(HabitatUnlockRules.Refresh(save, null));
        }

        [Test]
        public void SkippedSaveOpensGladeAndSpringOnly()
        {
            // 튜토리얼을 건너뛰어도(2회차) 늪·동굴은 레벨로 연다(사용자 결정).
            var save = NewSave(HabitatUnlockMode.Skipped);
            Assert.IsTrue(HabitatUnlockRules.IsOpen(save, HabitatId.Glade));
            Assert.IsTrue(HabitatUnlockRules.IsOpen(save, HabitatId.Spring));
            Assert.IsFalse(HabitatUnlockRules.IsOpen(save, HabitatId.Swamp));
            ReachLevel(save, ShepherdLevelRules.LevelFor(LevelUnlock.Swamp));
            save.OwnedInstruments.Add(Instrument.Drum);
            Assert.IsTrue(HabitatUnlockRules.Refresh(save, null), "건너뛰기 판은 레벨 + 악기만으로 늪이 열린다(악보 곡 조건 없음)");
            Assert.IsTrue(HabitatUnlockRules.IsOpen(save, HabitatId.Swamp));
        }

        [Test]
        public void OldSaveHasEverythingOpen()
        {
            // 레벨 판 전 옛 저장(HabitatUnlock 칸 없음 = 0)은 이미 가 본 곳을 막지 않는다.
            var save = new SaveData();
            foreach (HabitatId h in System.Enum.GetValues(typeof(HabitatId)))
                Assert.IsTrue(HabitatUnlockRules.IsOpen(save, h));
        }

        [Test]
        public void TutorialOpensInLearningOrder()
        {
            var save = NewSave(HabitatUnlockMode.Tutorial);
            var opened = new List<HabitatId>();
            save.HeardSongs.Add((int)SongId.Wind);
            save.CompanionIds.Add(1);
            save.OwnedInstruments.Add(Instrument.Harp);
            Assert.IsFalse(HabitatUnlockRules.Refresh(save, opened), "목동 레벨이 모자라면 샘가는 열리지 않는다");
            ReachLevel(save, ShepherdLevelRules.LevelFor(LevelUnlock.Spring));
            Assert.IsTrue(HabitatUnlockRules.Refresh(save, opened));
            CollectionAssert.AreEqual(new[] { HabitatId.Spring }, opened);

            opened.Clear();
            ReachLevel(save, ShepherdLevelRules.LevelFor(LevelUnlock.Swamp));
            save.OwnedInstruments.Add(Instrument.Drum);
            Assert.IsFalse(HabitatUnlockRules.Refresh(save, opened), "튜토리얼 판은 악보 곡 1개가 있어야 늪이 열린다");
            save.KnownSongs.Add((int)SongId.Wind);
            Assert.IsTrue(HabitatUnlockRules.Refresh(save, opened));
            CollectionAssert.AreEqual(new[] { HabitatId.Swamp }, opened);
            Assert.IsFalse(HabitatUnlockRules.IsOpen(save, HabitatId.Cave));
        }

        [Test]
        public void InstrumentIsRequired()
        {
            var save = NewSave(HabitatUnlockMode.Tutorial);
            save.HeardSongs.Add((int)SongId.Wind);
            save.CompanionIds.Add(1);
            ReachLevel(save, 9);
            Assert.IsFalse(HabitatUnlockRules.Refresh(save, null), "하프가 없으면 샘가는 열리지 않는다");
        }

        [Test]
        public void LaterHabitatWaitsForEarlierOne()
        {
            var save = NewSave(HabitatUnlockMode.Tutorial);
            ReachLevel(save, 9);
            save.KnownSongs.Add((int)SongId.Wind);
            save.KnownSongs.Add((int)SongId.Echo);
            save.OwnedInstruments.Add(Instrument.Drum);
            HabitatUnlockRules.Refresh(save, null);
            Assert.IsFalse(HabitatUnlockRules.IsOpen(save, HabitatId.Cave), "샘가가 잠겨 있으면 동굴도 열리지 않는다");
        }

        [Test]
        public void OpenedHabitatStaysOpen()
        {
            var save = NewSave(HabitatUnlockMode.Tutorial);
            save.HeardSongs.Add((int)SongId.Wind);
            save.CompanionIds.Add(1);
            save.OwnedInstruments.Add(Instrument.Harp);
            ReachLevel(save, 3);
            HabitatUnlockRules.Refresh(save, null);
            save.CompanionIds.Clear(); // 동료를 모두 쉬게 해도 닫히지 않는다
            Assert.IsTrue(HabitatUnlockRules.IsOpen(save, HabitatId.Spring));
        }

        [Test]
        public void OpenAllForTestOpensEverything()
        {
            var save = NewSave(HabitatUnlockMode.Tutorial);
            HabitatUnlockRules.OpenAllForTest(save);
            foreach (HabitatId h in System.Enum.GetValues(typeof(HabitatId)))
                Assert.IsTrue(HabitatUnlockRules.IsOpen(save, h));
        }

        [Test]
        public void KeyInstrumentIsLikedByManyLocalLabi()
        {
            // 서식지 악기는 그곳 라비 여럿(3종 이상)이 좋아하는 악기여야 한다. 종을 늘리거나 바꾸면 여기서 다시 확인한다.
            foreach (var h in new[] { HabitatId.Spring, HabitatId.Swamp, HabitatId.Cave })
            {
                var key = HabitatUnlockRules.KeyInstrument(h);
                int likers = 0;
                foreach (var spec in MonsterCatalog.All.Values)
                    if (System.Array.IndexOf(spec.Habitats, h) >= 0 && spec.LikedInstrument == key) likers++;
                Assert.GreaterOrEqual(likers, 3, h + " 악기 " + key);
            }
        }

        [Test]
        public void SpringPathIsCheap()
        {
            // 가상 플레이테스트(12-21): 공방 2(60) + 하프(35) = 95멜이라 하루 벌이가 적은 사람은 Lv3 뒤에도 샘가가 4~12일 막혔다.
            int coins = BuildingRules.CostToReach(BuildingId.Workshop, BuildingRules.WorkshopLevelFor(Instrument.Harp)).Coins
                        + BuildingRules.InstrumentCost(Instrument.Harp).Coins;
            Assert.LessOrEqual(coins, BuildingRules.SpringPathCoinsMax, "샘가 가는 길 멜 합");
        }

        [Test]
        public void KeyInstrumentIsReadyBeforeHabitat()
        {
            // 그 서식지 악기는 서식지가 열리는 레벨 전에 만들 수 있고, 앞 서식지 재료로 만들 수 있어야 막히지 않는다.
            var open = new List<CraftMaterial>();
            var order = new[] { HabitatId.Glade, HabitatId.Spring, HabitatId.Swamp, HabitatId.Cave };
            var level = new[] { LevelUnlock.Glade, LevelUnlock.Spring, LevelUnlock.Swamp, LevelUnlock.Cave };
            for (int i = 1; i < order.Length; i++)
            {
                open.AddRange(BuildingRules.MaterialsOf(order[i - 1]));
                var inst = HabitatUnlockRules.KeyInstrument(order[i]);
                // 12-17: 악기는 공방 단계로 연다. 그 공방 단계까지 올리는 재료도 앞 서식지에서 나와야 한다.
                for (int w = 1; w <= BuildingRules.WorkshopLevelFor(inst); w++)
                    foreach (var m in BuildingRules.CostToReach(BuildingId.Workshop, w).Materials)
                        Assert.Contains(m.Kind, open, order[i] + " 공방 " + w + "레벨 재료 " + m.Kind);
                foreach (var m in BuildingRules.InstrumentCost(inst).Materials)
                    Assert.Contains(m.Kind, open, order[i] + " 악기 재료 " + m.Kind);
            }
        }
    }
}
