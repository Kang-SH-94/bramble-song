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
                Assert.GreaterOrEqual(sp.Species.Length, 1); // 폭풍 추격은 폭풍매 혼자 연다
                foreach (var species in sp.Species)
                    Assert.IsTrue(MonsterCatalog.All.ContainsKey(species), sp.NameKey + ": 없는 라비 " + species);
            }
            Assert.AreEqual(8, BandSongUnlocks.Special.Length);
            // 한 종은 특별 궁합 하나에만: 도감·이웃이 "이 라비의 짝"을 하나로 말할 수 있게.
            var seen = new HashSet<string>();
            foreach (var sp in BandSongUnlocks.Special)
                foreach (var species in sp.Species) Assert.IsTrue(seen.Add(species), species + "가 특별 궁합 둘에 든다");
        }

        [Test]
        public void AllScoreSongsButFestivalStartLocked()
        {
            var s = new SaveData();
            foreach (var id in BandSongBook.Order)
                if (BandScoreBook.Get(id) != null && id != BandSongId.Festival && id != BandSongId.Village) // 마을 노래는 완성곡이 되기 전부터 처음에 열려 있던 곡
                    Assert.IsFalse(BandSongBook.IsUnlocked(s, id), id + "는 처음엔 잠겨 있다");
        }

        [Test]
        public void DaonCluePrefersPairsYouCanTryNow()
        {
            var s = new SaveData { Day = 0 };
            string owned, missing;
            Assert.IsNull(BandSongUnlocks.ClueForRanch(s, out owned, out missing), "목장이 비면 귀띔 없음");
            s.Ranch.Add(new MonsterInstance { Id = 1, SpeciesId = "wolf" });
            var one = BandSongUnlocks.ClueForRanch(s, out owned, out missing);
            Assert.AreEqual(BandSongId.CaveOath, one.Song);
            Assert.AreEqual("wolf", owned);
            Assert.AreEqual("bear", missing, "한 종만 있으면 모자란 짝을 알려 준다");
            s.Ranch.Add(new MonsterInstance { Id = 2, SpeciesId = "deer" });
            s.Ranch.Add(new MonsterInstance { Id = 3, SpeciesId = "moth" });
            var both = BandSongUnlocks.ClueForRanch(s, out owned, out missing);
            Assert.AreEqual(BandSongId.FireflyPath, both.Song, "둘 다 있는 짝을 먼저");
            Assert.IsNull(missing);
            s.FoundSpecialCombos.Add(both.Id);
            Assert.AreEqual(BandSongId.CaveOath, BandSongUnlocks.ClueForRanch(s, out owned, out missing).Song, "이룬 것은 빼고");
            Assert.AreEqual("wolf", BandSongUnlocks.PartnerOf(BandSongUnlocks.SpecialWith("bear"), "bear"));
        }

        [Test]
        public void HawkAloneOpensStormChase()
        {
            var s = new SaveData { Day = 0 };
            Assert.IsFalse(BandSongBook.IsUnlocked(s, BandSongId.StormChase));
            var found = new List<BandSpecialCombo>();
            BandSongUnlocks.Record(s, new List<MonsterInstance> { new MonsterInstance { SpeciesId = "panther" } }, BandSongUnlocks.Special, found);
            Assert.AreEqual(0, found.Count, "그림자표범만으로는 열리지 않는다");
            BandSongUnlocks.Record(s, new List<MonsterInstance> { new MonsterInstance { SpeciesId = "hawk" } }, BandSongUnlocks.Special, found);
            Assert.AreEqual(1, found.Count);
            Assert.IsTrue(BandSongBook.IsUnlocked(s, BandSongId.StormChase));
            Assert.IsNull(BandSongUnlocks.SpecialWith("panther"), "그림자표범 도감에 짝 줄이 남지 않는다");
            Assert.IsNull(BandSongUnlocks.PartnerOf(BandSongUnlocks.SpecialWith("hawk"), "hawk"), "폭풍매는 짝이 없다");
        }

        [Test]
        public void OldSaveKeepsStormChaseOpen()
        {
            // 폭풍매+그림자표범으로 이미 연 저장에는 4가 적혀 있다. 여는 조건이 바뀌어도 같은 번호라 계속 열려 있어야 한다.
            var s = new SaveData();
            s.FoundSpecialCombos.Add(4);
            Assert.IsTrue(BandSongBook.IsUnlocked(s, BandSongId.StormChase));
        }

        [Test]
        public void SoloSpecialClueComesBeforeHalfPairs()
        {
            // 혼자 여는 것은 바로 해 볼 수 있는 목표라, 날이 바뀌어도 짝이 모자란 것보다 먼저 귀띔한다.
            string owned, missing;
            for (int day = 0; day < BandSongUnlocks.Special.Length; day++)
            {
                var s = new SaveData { Day = day };
                s.Ranch.Add(new MonsterInstance { Id = 1, SpeciesId = "wolf" });
                s.Ranch.Add(new MonsterInstance { Id = 2, SpeciesId = "hawk" });
                Assert.AreEqual(BandSongId.StormChase, BandSongUnlocks.ClueForRanch(s, out owned, out missing).Song, day + "일");
                Assert.AreEqual("hawk", owned);
                Assert.IsNull(missing);
                var line = NeighborRules.Line(s, NeighborId.Daon, 0);
                Assert.AreEqual("neighbor.daon.special_solo", line.Key);
                Assert.IsNull(line.Monster2, "빈 짝 이름이 글에 끼지 않는다");
            }
        }

        [Test]
        public void TestMenuSaveCanPlayEverySong()
        {
            // 버그: 공연 테스트 메뉴에서 궁합으로 잠긴 곡을 고르면 "공연 시작"이 아무 반응이 없었다(CanPlay = SongLocked).
            var s = new SaveData();
            s.SetLevel(BuildingId.Stage, BuildingRules.MaxLevel);
            s.Ranch.Add(new MonsterInstance { Id = 1, SpeciesId = "mouse" });
            s.BandSeats.Add(1);
            BandSongUnlocks.OpenAllForTest(s);
            foreach (var id in BandSongBook.Order)
            {
                var song = BandSongBook.Get(id);
                if (song.NeedsSong.HasValue) s.KnownSongs.Add((int)song.NeedsSong.Value); // 테스트 메뉴가 하는 대로
                Assert.AreEqual(ConcertResult.Played, BandRules.CanPlay(s, id), id.ToString());
            }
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
