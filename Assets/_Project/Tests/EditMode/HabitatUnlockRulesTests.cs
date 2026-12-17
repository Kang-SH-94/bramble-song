// 역할: 서식지 해금 규칙 테스트 (튜토리얼 판은 빈터만, 배우는 순서대로 열림, 옛 저장·건너뛰기는 모두 열림, 악기 조건).
using System.Collections.Generic;
using BrambleSong.Logic;
using NUnit.Framework;

namespace BrambleSong.Tests
{
    public class HabitatUnlockRulesTests
    {
        private static SaveData NewTutorialSave() { return new SaveData { HabitatLocks = true }; }

        private static void Befriend(SaveData save, int n)
        {
            int i = 0;
            foreach (var id in MonsterCatalog.All.Keys)
            {
                if (i++ >= n) break;
                save.Dex.Add(new DexEntry { SpeciesId = id, Caught = true });
            }
        }

        [Test]
        public void TutorialSaveOpensOnlyGlade()
        {
            var save = NewTutorialSave();
            Assert.IsTrue(HabitatUnlockRules.IsOpen(save, HabitatId.Glade));
            Assert.IsFalse(HabitatUnlockRules.IsOpen(save, HabitatId.Spring));
            Assert.IsFalse(HabitatUnlockRules.IsOpen(save, HabitatId.Swamp));
            Assert.IsFalse(HabitatUnlockRules.IsOpen(save, HabitatId.Cave));
            Assert.IsFalse(HabitatUnlockRules.Refresh(save, null));
        }

        [Test]
        public void OldOrSkippedSaveHasEverythingOpen()
        {
            // 옛 저장(HabitatLocks 칸 없음 = false)과 튜토리얼 건너뛰기는 잠금 없이 네 곳 모두 열린다.
            var save = new SaveData();
            foreach (HabitatId h in System.Enum.GetValues(typeof(HabitatId)))
                Assert.IsTrue(HabitatUnlockRules.IsOpen(save, h));
        }

        [Test]
        public void OpensInLearningOrder()
        {
            var save = NewTutorialSave();
            var opened = new List<HabitatId>();
            save.HeardSongs.Add((int)SongId.Wind);
            save.CompanionIds.Add(1);
            Assert.IsFalse(HabitatUnlockRules.Refresh(save, opened), "하프가 없으면 샘가는 열리지 않는다");
            save.OwnedInstruments.Add(Instrument.Harp);
            Assert.IsTrue(HabitatUnlockRules.Refresh(save, opened));
            CollectionAssert.AreEqual(new[] { HabitatId.Spring }, opened);

            // 늪 조건을 다 채워도 늪만 열리고, 동굴은 동굴 조건을 채워야 열린다.
            opened.Clear();
            Befriend(save, HabitatUnlockRules.SwampFriends);
            save.KnownSongs.Add((int)SongId.Wind);
            save.OwnedInstruments.Add(Instrument.Drum);
            Assert.IsTrue(HabitatUnlockRules.Refresh(save, opened));
            CollectionAssert.AreEqual(new[] { HabitatId.Swamp }, opened);
            Assert.IsFalse(HabitatUnlockRules.IsOpen(save, HabitatId.Cave));
        }

        [Test]
        public void LaterHabitatWaitsForEarlierOne()
        {
            // 동굴 조건을 먼저 다 채워도 샘가가 잠겨 있으면 동굴은 열리지 않는다(지도 순서 유지).
            var save = NewTutorialSave();
            Befriend(save, HabitatUnlockRules.CaveFriends);
            save.KnownSongs.Add((int)SongId.Wind);
            save.KnownSongs.Add((int)SongId.Echo);
            save.OwnedInstruments.Add(Instrument.Drum);
            HabitatUnlockRules.Refresh(save, null);
            Assert.IsFalse(HabitatUnlockRules.IsOpen(save, HabitatId.Cave));
        }

        [Test]
        public void OpenedHabitatStaysOpen()
        {
            var save = NewTutorialSave();
            save.HeardSongs.Add((int)SongId.Wind);
            save.CompanionIds.Add(1);
            save.OwnedInstruments.Add(Instrument.Harp);
            HabitatUnlockRules.Refresh(save, null);
            save.CompanionIds.Clear(); // 동료를 모두 쉬게 해도 닫히지 않는다
            Assert.IsTrue(HabitatUnlockRules.IsOpen(save, HabitatId.Spring));
        }

        [Test]
        public void OpenAllForTestOpensEverything()
        {
            var save = NewTutorialSave();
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
        public void KeyInstrumentCanBeBuiltFromOpenHabitats()
        {
            // 열린 서식지 재료만으로 그 악기를 만들 수 있어야 막히지 않는다: 하프는 빈터, 북은 빈터+샘가 재료.
            var open = new List<CraftMaterial>();
            var order = new[] { HabitatId.Glade, HabitatId.Spring, HabitatId.Swamp, HabitatId.Cave };
            for (int i = 1; i < order.Length; i++)
            {
                open.AddRange(BuildingRules.MaterialsOf(order[i - 1]));
                var cost = BuildingRules.InstrumentCost(HabitatUnlockRules.KeyInstrument(order[i]));
                foreach (var m in cost.Materials)
                    Assert.Contains(m.Kind, open, order[i] + " 악기 재료 " + m.Kind);
            }
        }
    }
}
