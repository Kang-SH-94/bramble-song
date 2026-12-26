// 역할: 궁합 발견 = 새 곡 열림 규칙 테스트(BandSongUnlocks).
// 왜: 사용자 결정 — 처음부터 칠 곡 넷(마을 축제·첫 무대·나무 피리 메들리·마을 노래)이 있고, 기본 궁합을 처음 찾으면 그 분위기 곡, 특별 궁합(정해진 라비)을 이루면 테마곡이 열린다.
using System.Collections.Generic;
using BrambleSong.Logic;
using NUnit.Framework;

namespace BrambleSong.Tests
{
    public class BandSongUnlocksTests
    {
        [Test]
        public void ComboSongsAreLockedAtStart()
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
            Assert.AreEqual(8, BandSongUnlocks.Special.Length); // 악기 메들리 둘은 악기를 얻으면 열려 짝을 뺐다(12-26 사용자). 그 전: 8 - 폭풍매 짝(12-22, 폭풍 추격은 퀘스트로 열림) + 나무 피리 메들리 + 새벽별 + 나무 하프 메들리(12-25)
            foreach (var medley in BandInstrumentSongs.All)
            {
                Assert.IsTrue(ids.Add(medley.OpenId), "악기 메들리 번호 " + medley.OpenId + " 겹침");
                Assert.IsTrue(songs.Add(medley.Song), medley.Song + ": 여는 길이 둘");
                Assert.IsNull(BandSongUnlocks.ComboFor(medley.Song), medley.Song + ": 기본 궁합도 이 곡을 연다");
            }
            Assert.IsFalse(ids.Contains(StormQuestRules.SongComboId), "퀘스트가 이어 쓰는 번호를 특별 궁합이 다시 썼다");
            // 한 종은 특별 궁합 하나에만: 도감·이웃이 "이 라비의 짝"을 하나로 말할 수 있게.
            var seen = new HashSet<string>();
            foreach (var sp in BandSongUnlocks.Special)
                foreach (var species in sp.Species) Assert.IsTrue(seen.Add(species), species + "가 특별 궁합 둘에 든다");
        }

        /// <summary>처음에 칠 곡이 너무 적다는 소감: 새 게임도, 하던 저장(곡 표가 비었거나 옛 번호 11이 남음)도 이 곡들은 바로 칠 수 있다.</summary>
        [Test]
        public void StartingSongsAreOpenInNewAndOldSaves()
        {
            var starting = new[] { BandSongId.Festival, BandSongId.FirstStage, BandSongId.FluteMedley, BandSongId.Village };
            var old = new SaveData { FoundSpecialCombos = null, FoundCombos = null };
            var older = new SaveData();
            older.FoundSpecialCombos.Add(11);
            foreach (var s in new[] { new SaveData(), old, older })
                foreach (var id in BandSongBook.Order)
                    if (BandScoreBook.Get(id) != null)
                        Assert.AreEqual(System.Array.IndexOf(starting, id) >= 0, BandSongBook.IsUnlocked(s, id), id.ToString());
        }

        /// <summary>악기 메들리는 그 악기를 얻는 순간 열리고 NEW가 붙는다. 이미 하프를 가진 저장과 예전 특별 궁합(13)으로 연 저장도 열려 있다.</summary>
        [Test]
        public void GettingAnInstrumentOpensItsMedley()
        {
            var s = new SaveData();
            NewSongRules.Prepare(s);
            Assert.IsFalse(BandSongBook.IsUnlocked(s, BandSongId.HarpMedley));
            Assert.AreEqual(BandSongId.HarpMedley, BandInstrumentSongs.SongOpenedBy(s, Instrument.Harp));
            Assert.IsNull(BandInstrumentSongs.SongOpenedBy(s, Instrument.Drum), "메들리가 없는 악기");
            Assert.IsNull(BandInstrumentSongs.SongOpenedBy(s, Instrument.Flute), "이미 열린 곡은 다시 알리지 않는다");
            s.OwnedInstruments.Add(Instrument.Harp);
            Assert.IsTrue(BandSongBook.IsUnlocked(s, BandSongId.HarpMedley));
            Assert.IsTrue(NewSongRules.IsNew(s, BandSongId.HarpMedley));

            var old = new SaveData();
            old.FoundSpecialCombos.Add(13);
            Assert.IsTrue(BandSongBook.IsUnlocked(old, BandSongId.HarpMedley));
            Assert.IsNull(BandInstrumentSongs.SongOpenedBy(old, Instrument.Harp));
        }

        /// <summary>여는 곡이 없는 보너스에 "새 곡이 열려요"를 붙이지 않는다.</summary>
        [Test]
        public void SongMatchDoesNotPromiseANewSong()
        {
            Assert.IsFalse(StageGuideRules.OpensNewSong(new SaveData(), BandCombo.SongMatch));
            Assert.IsTrue(StageGuideRules.OpensNewSong(new SaveData(), BandCombo.Duet));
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
