// 역할: 지역 기억 규칙(ZoneMemoryRules) 테스트: 걸어 본 칸, 가 본 지역 바로 가기, 모르는 지역 숨기기, 돌아가면 다시 생기기.
// 어디에 쓰나: EditMode 테스트(Unity 없이 dotnet에서도 돈다).
using BrambleSong.Logic;
using NUnit.Framework;

namespace BrambleSong.Tests
{
    public class ZoneMemoryRulesTests
    {
        private static SaveData NewSave()
        {
            var s = new SaveData();
            HabitatUnlockRules.OpenAllForTest(s);
            return s;
        }

        [Test]
        public void ExploreMarksAnEllipseAroundThePlayer()
        {
            var m = new ZoneMemory();
            Assert.IsTrue(ZoneMemoryRules.Explore(m, 20, 10));
            Assert.IsTrue(ZoneMemoryRules.IsExplored(m, 20, 10));
            Assert.IsTrue(ZoneMemoryRules.IsExplored(m, 20 + ZoneMemoryRules.ExploreRadiusX, 10));
            Assert.IsTrue(ZoneMemoryRules.IsExplored(m, 20, 10 + ZoneMemoryRules.ExploreRadiusY));
            Assert.IsFalse(ZoneMemoryRules.IsExplored(m, 20 + ZoneMemoryRules.ExploreRadiusX, 10 + ZoneMemoryRules.ExploreRadiusY), "타원 밖 모서리는 아직");
            Assert.IsFalse(ZoneMemoryRules.IsExplored(m, 40, 10));
            Assert.IsFalse(ZoneMemoryRules.Explore(m, 20, 10), "같은 자리는 새로 밝힌 칸이 없다");
            Assert.AreEqual(ZoneMemoryRules.Words, m.Explored.Count);
        }

        [Test]
        public void ExploreAtTheMapEdgeDoesNotThrow()
        {
            var m = new ZoneMemory();
            ZoneMemoryRules.Explore(m, 0, 0);
            ZoneMemoryRules.Explore(m, ZoneMemoryRules.Width - 1, ZoneMemoryRules.Height - 1);
            Assert.IsTrue(ZoneMemoryRules.IsExplored(m, ZoneMemoryRules.Width - 1, ZoneMemoryRules.Height - 1));
            Assert.IsFalse(ZoneMemoryRules.IsExplored(m, -1, 0));
        }

        [Test]
        public void OnlyVisitedZonesAndFirstZoneCanBeFastTravelled()
        {
            var s = NewSave();
            Assert.IsTrue(ZoneMemoryRules.CanFastTravel(s, HabitatId.Glade, 0), "1구역은 늘 바로 간다");
            Assert.IsFalse(ZoneMemoryRules.CanFastTravel(s, HabitatId.Glade, 1));
            ZoneMemoryRules.MarkVisited(s, HabitatId.Glade, 1);
            Assert.IsTrue(ZoneMemoryRules.CanFastTravel(s, HabitatId.Glade, 1));
        }

        [Test]
        public void LockedHabitatCannotBeFastTravelled()
        {
            var s = new SaveData { HabitatUnlock = 1 };
            ZoneMemoryRules.MarkVisited(s, HabitatId.Cave, 1);
            Assert.IsFalse(ZoneMemoryRules.CanFastTravel(s, HabitatId.Cave, 1));
        }

        [Test]
        public void DeeperZoneStaysUnknownUntilItsPathIsSeen()
        {
            var s = NewSave();
            Assert.IsTrue(ZoneMemoryRules.IsKnown(s, HabitatId.Glade, 0));
            Assert.IsFalse(ZoneMemoryRules.IsKnown(s, HabitatId.Glade, 2), "가 보기 전에는 이름도 막힌 까닭도 모른다");
            // 2구역에 가서 3구역으로 가는 길 끝을 걸어서 본다
            ZoneMemoryRules.MarkVisited(s, HabitatId.Glade, 1);
            Assert.IsFalse(ZoneMemoryRules.IsKnown(s, HabitatId.Glade, 2), "2구역에 들어가기만 해서는 모른다");
            var spec = HabitatCatalog.Zone(HabitatId.Glade, 1);
            ZoneExit toThird = null;
            foreach (var e in spec.Exits) if (e.Kind == ZoneExitKind.Next && e.ToZone == 2) toThird = e;
            Assert.IsNotNull(toThird);
            ZoneMemoryRules.Explore(ZoneMemoryRules.Find(s, HabitatId.Glade, 1, false), toThird.At.X, toThird.At.Y - 2);
            Assert.IsTrue(ZoneMemoryRules.IsKnown(s, HabitatId.Glade, 2));
        }

        [Test]
        public void EnteringAZoneRespawnsOnlyThatZone()
        {
            var s = NewSave();
            s.GatheredDay = s.Day;
            // 1구역 덤불 3, 2구역 덤불 2, 2구역 막힌 자리 0, 2구역 재료 자리 1, 옛 저장에 남은 2구역·1구역 확성기 자리
            int g = (int)HabitatId.Glade * 100;
            s.GatheredSpots.AddRange(new[] {
                g + 3, g + ZoneRules.SpotStride + 2, g + GateRules.SpotIndexBase + ZoneRules.GateStride,
                g + ZoneGatherRules.NodeIndex(1, 1), g + (ZoneGatherRules.OldSongSpotIndexBase + 1), g + (ZoneGatherRules.OldSongSpotIndexBase + 0),
                (int)HabitatId.Spring * 100 + ZoneRules.SpotStride + 2 });
            ZoneMemoryRules.ResetZoneGathered(s, HabitatId.Glade, 1);
            CollectionAssert.AreEquivalent(new[] { g + 3, g + (ZoneGatherRules.OldSongSpotIndexBase + 0), (int)HabitatId.Spring * 100 + ZoneRules.SpotStride + 2 }, s.GatheredSpots);
        }

        [Test]
        public void SpotIndexZonesMatchTheGatherLayout()
        {
            for (int z = 0; z < ZoneRules.ZonesPerHabitat; z++)
            {
                Assert.AreEqual(z, ZoneMemoryRules.ZoneOfSpotIndex(z * ZoneRules.SpotStride + ZoneRules.SpotsPerZone - 1));
                Assert.AreEqual(z, ZoneMemoryRules.ZoneOfSpotIndex(GateRules.SpotIndexBase + z * ZoneRules.GateStride + ZoneRules.GatesPerZone - 1));
                Assert.AreEqual(z, ZoneMemoryRules.ZoneOfSpotIndex(ZoneGatherRules.NodeIndex(z, ZoneGatherRules.NodesPerZone - 1)));
                Assert.AreEqual(z, ZoneMemoryRules.ZoneOfSpotIndex((ZoneGatherRules.OldSongSpotIndexBase + z)));
            }
        }

        [Test]
        public void MetLabiAreCountedPerZone()
        {
            var s = NewSave();
            var pool = ZoneMemoryRules.SpeciesOf(HabitatId.Glade, 0);
            Assert.Greater(pool.Count, 0);
            foreach (var sp in pool) Assert.IsFalse(sp.IsFierce);
            Assert.IsTrue(ZoneMemoryRules.RecordMet(s, HabitatId.Glade, 0, pool[0].Id));
            Assert.IsFalse(ZoneMemoryRules.RecordMet(s, HabitatId.Glade, 0, pool[0].Id));
            Assert.AreEqual(1, ZoneMemoryRules.MetCount(s, HabitatId.Glade, 0));
            Assert.AreEqual(0, ZoneMemoryRules.MetCount(s, HabitatId.Glade, 1));
        }

        [Test]
        public void RareLabiOnlyListedFromSecondZone()
        {
            foreach (var sp in ZoneMemoryRules.SpeciesOf(HabitatId.Glade, 0)) Assert.IsFalse(sp.IsRare || sp.IsLegend);
            Assert.GreaterOrEqual(ZoneMemoryRules.SpeciesOf(HabitatId.Glade, 1).Count, ZoneMemoryRules.SpeciesOf(HabitatId.Glade, 0).Count);
        }

        [Test]
        public void OldSaveGetsEmptyZoneMemories()
        {
            var s = new SaveData { ZoneMemories = null };
            SaveMigrator.Migrate(s);
            Assert.IsNotNull(s.ZoneMemories);
        }
    }
}
