// 역할: 궁합 발견 = 새 곡 열림 규칙 테스트(BandSongUnlocks).
// 왜: 사용자 결정 — 처음 열린 완성곡은 마을 축제뿐, 기본 궁합을 처음 찾으면 그 분위기 곡, 특별 궁합(정해진 라비)을 이루면 테마곡이 열린다.
using System.Collections.Generic;
using BrambleSong.Logic;
using NUnit.Framework;

namespace BrambleSong.Tests
{
    public class BandSongUnlocksTests
    {
        [Test]
        public void OnlyFestivalIsOpenAtStart()
        {
            var s = new SaveData();
            Assert.IsTrue(BandSongBook.IsUnlocked(s, BandSongId.Festival));
            Assert.IsFalse(BandSongBook.IsUnlocked(s, BandSongId.MoonLullaby));
            Assert.IsFalse(BandSongBook.IsUnlocked(s, BandSongId.ForestRun));
            Assert.IsFalse(BandSongBook.IsUnlocked(s, BandSongId.RainyTeahouse));
        }

        [Test]
        public void EveryLockedScoreSongHasItsOwnCombo()
        {
            // 한 궁합이 곡 둘을 열면 곡 하나는 영영 따로 못 연다. 열리는 곡마다 궁합이 달라야 한다.
            var used = new HashSet<BandCombo>();
            foreach (var id in BandSongBook.Order)
            {
                var c = BandSongUnlocks.ComboFor(id);
                if (!c.HasValue) continue;
                Assert.IsTrue(used.Add(c.Value), id + ": 궁합 " + c.Value + "이 겹친다");
                Assert.IsNotNull(BandScoreBook.Get(id), id + ": 궁합으로 여는 곡은 완성곡이어야 한다");
            }
        }

        [Test]
        public void FindingNightChorusInAConcertOpensMoonLullaby()
        {
            var s = new SaveData { Day = 3 };
            s.SetLevel(BuildingId.Stage, BuildingRules.MaxLevel);
            // 밤에 나오는 라비 셋을 찾아 세운다(NightChorus).
            int id = 1;
            foreach (var spec in MonsterCatalog.All.Values)
            {
                if (System.Array.IndexOf(spec.Times, TimeSlot.Night) < 0) continue;
                s.Ranch.Add(new MonsterInstance { Id = id, SpeciesId = spec.Id, Hp = 8, Attack = 1, Speed = 4 });
                BandRules.Toggle(s, id);
                if (++id > 3) break;
            }
            Assert.IsFalse(BandSongBook.IsUnlocked(s, BandSongId.MoonLullaby));
            int coins, ups;
            var combos = new List<BandCombo>();
            var news = new List<BandCombo>();
            Assert.AreEqual(ConcertResult.Played, BandRules.Perform(s, BandSongId.Festival, new SeededRandom(1), new List<MonsterInstance>(), combos, news, out coins, out ups));
            CollectionAssert.Contains(news, BandCombo.NightChorus);
            Assert.IsTrue(BandSongBook.IsUnlocked(s, BandSongId.MoonLullaby));
        }

        [Test]
        public void SpecialComboNeedsEverySpeciesOnStage()
        {
            var table = new[] { new BandSpecialCombo { Id = 0, Species = new[] { "fox", "owl" }, Song = BandSongId.RainyTeahouse } };
            var s = new SaveData();
            s.FoundCombos.Add((int)BandCombo.Duet);
            Assert.IsFalse(BandSongUnlocks.IsOpenByCombos(s, BandSongId.RainyTeahouse, table), "기본 궁합만으로는 안 열림");

            var found = new List<BandSpecialCombo>();
            BandSongUnlocks.Record(s, new List<MonsterInstance> { new MonsterInstance { SpeciesId = "fox" } }, table, found);
            Assert.AreEqual(0, found.Count, "한 종만 서면 안 된다");

            var both = new List<MonsterInstance> { new MonsterInstance { SpeciesId = "owl" }, null, new MonsterInstance { SpeciesId = "fox" } };
            BandSongUnlocks.Record(s, both, table, found);
            Assert.AreEqual(1, found.Count);
            Assert.IsTrue(BandSongUnlocks.IsOpenByCombos(s, BandSongId.RainyTeahouse, table));
            BandSongUnlocks.Record(s, both, table, found);
            Assert.AreEqual(0, found.Count, "두 번째는 새로 찾은 게 아니다");
        }

        [Test]
        public void SpecialTableIsSound()
        {
            // 특별 궁합 표: Id(저장에 들어감)는 겹치지 않고, 라비는 모두 있는 종이며, 곡마다 여는 길이 하나뿐이다.
            var ids = new HashSet<int>();
            var songs = new HashSet<BandSongId>();
            foreach (var sp in BandSongUnlocks.Special)
            {
                Assert.IsTrue(ids.Add(sp.Id), "특별 궁합 Id " + sp.Id + " 겹침");
                Assert.IsTrue(songs.Add(sp.Song), sp.Song + ": 특별 궁합 둘이 같은 곡");
                Assert.IsNull(BandSongUnlocks.ComboFor(sp.Song), sp.Song + ": 기본 궁합과 특별 궁합이 같은 곡을 연다");
                Assert.IsNotNull(BandScoreBook.Get(sp.Song), sp.Song + ": 완성곡이어야 한다");
                Assert.GreaterOrEqual(sp.Species.Length, 2);
                foreach (var species in sp.Species)
                    Assert.IsTrue(MonsterCatalog.All.ContainsKey(species), sp.NameKey + ": 없는 라비 " + species);
            }
            Assert.AreEqual(5, BandSongUnlocks.Special.Length);
        }

        [Test]
        public void AllScoreSongsButFestivalStartLocked()
        {
            var s = new SaveData();
            foreach (var id in BandSongBook.Order)
                if (BandScoreBook.Get(id) != null && id != BandSongId.Festival)
                    Assert.IsFalse(BandSongBook.IsUnlocked(s, id), id + "는 처음엔 잠겨 있다");
        }

        [Test]
        public void OldSaveGetsEmptySpecialList()
        {
            var old = new SaveData { FoundSpecialCombos = null };
            old.BuildingLevels = new List<int> { 1, 0, 0, 1, 0, 0 };
            SaveMigrator.Migrate(old);
            Assert.IsNotNull(old.FoundSpecialCombos);
        }
    }
}
