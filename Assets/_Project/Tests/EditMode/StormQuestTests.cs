// 역할: 폭풍매 퀘스트 규칙(StormQuestRules)·폭풍 빛(StormSkyRules)·폭풍 공연 악보를 검사한다.
// 붙이는 곳: 없음 (EditMode 테스트).
using System.Collections.Generic;
using BrambleSong.Logic;
using NUnit.Framework;

namespace BrambleSong.Tests
{
    public class StormQuestTests
    {
        private static SaveData Ready()
        {
            var save = new SaveData { Day = 10, ShepherdExp = ShepherdLevelRules.TotalFor(StormQuestRules.MinLevel) };
            save.SetLevel(BuildingId.Workshop, 1);
            HabitatUnlockRules.OpenAllForTest(save);
            return save;
        }

        private static SaveData WithBell()
        {
            var save = Ready();
            StormQuestRules.MarkSosoLine(save, "neighbor.soso.storm.rumor");
            foreach (var h in StormQuestRules.Habitats) StormQuestRules.PickFeather(save, h);
            save.AddMaterial(CraftMaterial.Wood, StormQuestRules.BellWood);
            save.AddMaterial(CraftMaterial.Stone, StormQuestRules.BellStone);
            Assert.IsTrue(StormQuestRules.CraftBell(save));
            return save;
        }

        [Test]
        public void QuestStartsOnlyAtLevelWithAWorkshop()
        {
            var save = Ready();
            Assert.AreEqual(StormStage.Rumor, StormQuestRules.Stage(save));
            save.ShepherdExp = ShepherdLevelRules.TotalFor(StormQuestRules.MinLevel) - 1;
            Assert.AreEqual(StormStage.Locked, StormQuestRules.Stage(save));
            save = Ready();
            save.SetLevel(BuildingId.Workshop, 0);
            Assert.AreEqual(StormStage.Locked, StormQuestRules.Stage(save));
        }

        [Test]
        public void SosoTellsTheRumorFirstAndOnlyOnce()
        {
            var save = Ready();
            string key = null;
            for (int talk = 0; talk < 8 && key == null; talk++)
            {
                var line = NeighborRules.Line(save, NeighborId.Soso, talk);
                if (line.Key == "neighbor.soso.storm.rumor") key = line.Key;
                else if (line.StoryPart >= 0) NeighborRules.MarkStoryHeard(save, NeighborId.Soso, line);
            }
            Assert.IsNotNull(key, "소소가 소문을 말하지 않아요");
            Assert.IsTrue(StormQuestRules.MarkSosoLine(save, key));
            Assert.IsFalse(StormQuestRules.MarkSosoLine(save, key));
            Assert.AreEqual(StormStage.Feathers, StormQuestRules.Stage(save));
        }

        [Test]
        public void OneFeatherPerHabitatThenBell()
        {
            var save = Ready();
            Assert.IsFalse(StormQuestRules.PickFeather(save, HabitatId.Glade), "소문을 듣기 전에는 깃털이 없어요");
            save.StormRumorHeard = true;
            Assert.IsFalse(StormQuestRules.PickFeather(save, HabitatId.Cave), "동굴에는 깃털이 없어요");
            foreach (var h in StormQuestRules.Habitats)
            {
                Assert.IsFalse(StormQuestRules.CanCraftBell(save));
                Assert.IsTrue(StormQuestRules.PickFeather(save, h));
                Assert.IsFalse(StormQuestRules.PickFeather(save, h), "같은 곳에서 두 번 주웠어요");
            }
            Assert.IsFalse(StormQuestRules.CraftBell(save), "재료 없이 방울을 만들었어요");
            Assert.AreEqual(StormStage.Bell, StormQuestRules.Stage(save));
        }

        [Test]
        public void StormComesOnTheBellDayAndEveryOtherDay()
        {
            var save = WithBell();
            Assert.AreEqual(0, save.MaterialCount(CraftMaterial.Wood));
            for (int d = 0; d < 12; d++)
            {
                save.Day = 10 + d;
                var at = StormQuestRules.StormToday(save);
                Assert.AreEqual(d % StormQuestRules.StormEveryDays == 0, at.HasValue, d + "일 뒤");
                Assert.AreEqual(at, StormQuestRules.StormToday(save), "같은 날인데 폭풍 자리가 달라요");
                if (at.HasValue) CollectionAssert.Contains(StormQuestRules.Habitats, at.Value);
                else Assert.AreEqual(1, StormQuestRules.DaysToStorm(save));
            }
        }

        [Test]
        public void StormNeverPicksALockedHabitat()
        {
            var save = new SaveData { ShepherdExp = 0 };
            StormQuestRules.ReadyForTest(save);
            for (int d = 0; d < 40; d++)
            {
                save.Day = save.StormFirstDay + d * StormQuestRules.StormEveryDays;
                var at = StormQuestRules.StormToday(save);
                if (at.HasValue) Assert.IsTrue(HabitatUnlockRules.IsOpen(save, at.Value), at + "는 잠겨 있어요");
            }
        }

        [Test]
        public void FailingKeepsEverythingAndStormReturns()
        {
            var save = WithBell();
            StormQuestRules.MarkTried(save);
            Assert.IsNull(StormQuestRules.StormToday(save), "끝까지 공연한 날에는 폭풍이 다시 오지 않아요");
            Assert.AreEqual(StormQuestRules.StormEveryDays, StormQuestRules.DaysToStorm(save));
            Assert.AreEqual(StormStage.Storm, StormQuestRules.Stage(save));
            Assert.IsFalse(save.FoundSpecialCombos.Contains(StormQuestRules.SongComboId));
            save.Day += StormQuestRules.StormEveryDays;
            Assert.IsTrue(StormQuestRules.StormToday(save).HasValue);
        }

        [Test]
        public void SuccessOpensTheSongAndStormsStillCome()
        {
            var save = WithBell();
            Assert.IsFalse(BandSongUnlocks.IsOpenByCombos(save, StormQuestRules.Song));
            StormQuestRules.MarkTried(save);
            Assert.IsTrue(StormQuestRules.Succeed(save, Language.Korean));
            Assert.IsTrue(BandSongUnlocks.IsOpenByCombos(save, StormQuestRules.Song), "성공했는데 폭풍 추격이 안 열렸어요");
            Assert.IsFalse(StormQuestRules.OpenSongs(save, Language.Korean), "새로 열린 게 없는데 또 알렸어요");
            Assert.AreEqual(StormStage.Done, StormQuestRules.Stage(save));
            Assert.AreEqual(StormQuestRules.StormEveryDaysAfter, StormQuestRules.DaysToStorm(save));
            save.Day += StormQuestRules.StormEveryDaysAfter;
            Assert.IsTrue(StormQuestRules.StormToday(save).HasValue, "테이밍한 뒤에는 폭풍매를 다시 만날 수 없어요");
        }

        [Test]
        public void StormChaseOpensOnlyByQuestAndOldSavesKeepIt()
        {
            var save = Ready();
            var pair = new List<MonsterInstance> { new MonsterInstance { SpeciesId = "hawk" }, new MonsterInstance { SpeciesId = "panther" } };
            BandSongUnlocks.Record(save, pair, BandSongUnlocks.Special, new List<BandSpecialCombo>());
            Assert.IsFalse(BandSongBook.IsUnlocked(save, StormQuestRules.Song), "퀘스트 없이 무대 짝만으로 열렸어요");
            save.FoundSpecialCombos.Add(4); // 예전에 특별 궁합으로 연 저장
            Assert.IsTrue(BandSongBook.IsUnlocked(save, StormQuestRules.Song), "예전에 연 곡이 잠겼어요");
        }

        [Test]
        public void HawkIsMetOnlyThroughTheQuest()
        {
            foreach (var h in HabitatCatalog.All.Values) CollectionAssert.DoesNotContain(h.FierceIds, StormQuestRules.Species);
        }

        [Test]
        public void ConcertPlaysTheGameLanguageVersion()
        {
            var have = new List<BandSongVersion>
            {
                new BandSongVersion(BandSongId.StormChase, BandSongId.StormChaseKorean, Language.Korean),
                new BandSongVersion(BandSongId.StormChase, BandSongId.StormChaseEnglish, Language.English),
            };
            var save = WithBell();
            Assert.AreEqual(BandSongId.StormChaseEnglish, StormQuestRules.ConcertSong(save, Language.English, have));
            Assert.AreEqual(BandSongId.StormChaseKorean, StormQuestRules.ConcertSong(save, Language.Japanese, have), "없는 언어면 첫 버전");
            Assert.AreEqual(BandSongId.StormChase, StormQuestRules.ConcertSong(save, Language.Korean, new List<BandSongVersion>()), "파일이 없으면 연주곡");
            Assert.AreEqual(0, save.BandSongVersions == null ? 0 : save.BandSongVersions.Count, "공연 곡을 고르며 저장을 바꿨어요");
        }

        [Test]
        public void ConcertChartIsFourKeysAndPlayable()
        {
            var hawk = new List<MonsterInstance> { new MonsterInstance { Id = -1, SpeciesId = StormQuestRules.Species, Level = 1 } };
            var song = BandSongBook.Get(StormQuestRules.Song);
            var notes = new List<BandNote>();
            var chart = new List<BandChartNote>();
            BandConcertChart.Build(song, hawk, StormQuestRules.ConcertDifficulty, StormQuestRules.ConcertKeys, 0, song.StepSeconds, 0, -1, -1, notes, chart);
            Assert.Greater(chart.Count, 60, "폭풍매 혼자 서면 칠 노트가 너무 적어요");
            foreach (var n in chart) Assert.Less(n.Lane, StormQuestRules.ConcertKeys);
            Assert.Less(StormQuestRules.HitsNeeded(chart.Count), chart.Count);
        }

        [Test]
        public void LandingCellIsReachableAndNearThePlayer()
        {
            foreach (var h in StormQuestRules.Habitats)
                for (int zone = 0; zone < StarGroveRules.FirstZone; zone++)
                {
                    var spec = HabitatCatalog.Zone(h, zone);
                    var layout = HabitatLayout.Generate(spec);
                    double px = spec.Entrance.X + 0.5, py = spec.Entrance.Y + 1.5;
                    // 입구 바로 앞은 출구 둘레라 비켜 간다. 조금만 걸어 들어가면 자리가 있어야 한다.
                    GridPoint? cell = null;
                    for (int step = 0; step < 8 && !cell.HasValue; step++)
                        if (!layout.IsBlocked((int)px, (int)py + step))
                            cell = StormQuestRules.LandingCell(spec, layout, spec.Nodes, px, py + step, 2.5, 5, new SeededRandom(3));
                    Assert.IsTrue(cell.HasValue, h + " " + zone + "구역에 내려앉을 자리가 없어요");
                    Assert.IsFalse(layout.IsBlocked(cell.Value.X, cell.Value.Y));
                }
        }

        [Test]
        public void QuestStatusFollowsTheStages()
        {
            var list = new List<QuestStatus>();
            var save = Ready();
            QuestLogRules.List(save, list);
            Assert.IsEmpty(list, "소문을 듣기 전에 퀘스트가 보여요");
            save.StormRumorHeard = true;
            StormQuestRules.PickFeather(save, HabitatId.Glade);
            QuestLogRules.List(save, list);
            Assert.AreEqual(1, list[0].Count);
            Assert.AreEqual(StormQuestRules.FeathersNeeded, list[0].Need);
            Assert.AreEqual(HabitatId.Spring, list[0].Habitat);
            save = WithBell();
            QuestLogRules.List(save, list);
            Assert.AreEqual("quest.storm.todo.concert", list[0].TodoKey);
            save.Day++;
            QuestLogRules.List(save, list);
            Assert.AreEqual("quest.storm.todo.wait", list[0].TodoKey);
            StormQuestRules.Succeed(save, Language.Korean);
            QuestLogRules.List(save, list);
            Assert.IsTrue(list[0].Done);
        }

        [Test]
        public void LightningIsSoftSlowAndNeverDarkensTheNight()
        {
            Assert.LessOrEqual(StormSkyRules.LightningStrength, 0.3f, "번개 빛은 약하게(사용자 결정)");
            Assert.GreaterOrEqual(StormSkyRules.MinGapSeconds, 4, "번개가 연달아 깜빡이면 안 돼요");
            double prev = 0;
            for (double t = 0; t < 2; t += 1 / 60.0)
            {
                double p = StormSkyRules.Pulse(t);
                Assert.That(p, Is.InRange(0, 1));
                Assert.LessOrEqual(System.Math.Abs(p - prev), 0.13, "번개 빛이 한 프레임에 튀어요: " + t);
                prev = p;
            }
            float r = 0.38f, g = 0.4f, b = 0.5f;
            StormSkyRules.Apply(ref r, ref g, ref b, 1, 0);
            Assert.AreEqual(0.38f, r, 0.001f);
            Assert.AreEqual(0.4f, g, 0.001f);
            r = g = b = 1;
            StormSkyRules.Apply(ref r, ref g, ref b, 1, 0);
            Assert.AreEqual(StormSkyRules.DarkR, r, 0.001f);
        }
    }
}
