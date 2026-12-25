// 역할: 새 지역 넷 구역 땅(RegionZoneRules)이 걸어서 모두 닿는지, 상징 건물이 길을 막지 않는지, 같은 씨앗이면 같은지 검사한다.
// 붙이는 곳: 없음 (EditMode 테스트).
using System.Collections.Generic;
using BrambleSong.Logic;
using NUnit.Framework;

namespace BrambleSong.Tests
{
    public class RegionZoneTests
    {
        private static IEnumerable<RegionZone> All()
        {
            for (int r = 0; r < RegionZoneRules.Count; r++)
                for (int z = 0; z < ZoneRules.ZonesPerHabitat; z++)
                    yield return RegionZoneRules.Build((NewRegion)r, z);
        }

        private static string Name(RegionZone rz)
        {
            return rz.Region + " " + rz.Zone + "구역";
        }

        /// <summary>건물 칸(2×2)과 밀물 때 물때 길을 막은 지도로 다시 걸어 본다.</summary>
        private static ZoneMap Blocked(RegionZone rz, bool highTide)
        {
            var m = new ZoneMap { Shape = rz.Map.Shape };
            for (int x = 0; x < ZoneMap.W; x++)
                for (int y = 0; y < ZoneMap.H; y++)
                    m.Cells[x, y] = rz.Map.Cells[x, y];
            foreach (var l in rz.Landmarks)
                foreach (var c in RegionZoneRules.LandmarkCells(l)) m.Cells[c.X, c.Y] = ZoneTerrain.Wall;
            if (highTide) foreach (var c in rz.TideCells) m.Cells[c.X, c.Y] = ZoneTerrain.Water;
            return m;
        }

        [Test]
        public void EveryExitIsReachableEvenWithLandmarksAndHighTide()
        {
            foreach (var rz in All())
            {
                var m = Blocked(rz, true);
                var start = rz.Exits[0].At;
                var seen = ZoneRules.Reach(m, new GridPoint(start.X, 1));
                Assert.IsTrue(seen[start.X, 1], Name(rz) + " 들어오는 길이 막혔어요");
                foreach (var e in rz.Exits)
                {
                    int x = e.At.X, y = e.Side == 1 ? ZoneMap.H - 2 : e.At.Y == 0 ? 1 : e.At.Y;
                    Assert.IsTrue(seen[x, y], Name(rz) + " " + e.Kind + " 출구에 못 가요");
                }
            }
        }

        [Test]
        public void NoOpenGroundIsCutOffByLandmarksOrTide()
        {
            // 건물·밀물 때문에 걸을 수 있던 땅이 섬처럼 끊기면 그 안의 덤불·재료를 못 줍는다(작업 규칙 10번 "모든 길은 지나갈 수 있어야").
            foreach (var rz in All())
            {
                var m = Blocked(rz, true);
                var seen = ZoneRules.Reach(m, new GridPoint(rz.Exits[0].At.X, 1));
                int cut = 0;
                for (int x = 0; x < ZoneMap.W; x++)
                    for (int y = 0; y < ZoneMap.H; y++)
                        if (m.Walkable(x, y) && !seen[x, y]) cut++;
                // 물때 길 자체가 물목 가운데에서 양쪽 둑과 떨어져 남는 칸은 밀물 때 못 가도 괜찮다(그 칸엔 아무것도 두지 않는다).
                Assert.LessOrEqual(cut, 0, Name(rz) + " 끊긴 땅 " + cut + "칸");
            }
        }

        [Test]
        public void ZonesHaveRoomForBushesAndGates()
        {
            foreach (var rz in All())
            {
                var avoid = new List<GridPoint>();
                foreach (var l in rz.Landmarks)
                    foreach (var c in RegionZoneRules.LandmarkCells(l)) avoid.Add(c);
                var spots = ZoneRules.PickSpotsLoosening(rz.Map, rz.Exits, avoid, ZoneRules.SpotsPerZone + ZoneRules.GatesPerZone, 6);
                Assert.AreEqual(ZoneRules.SpotsPerZone + ZoneRules.GatesPerZone, spots.Count, Name(rz) + " 덤불 자리가 모자라요");
            }
        }

        [Test]
        public void SameSeedSameMap()
        {
            var a = RegionZoneRules.Build(NewRegion.Coast, 1);
            var b = RegionZoneRules.Build(NewRegion.Coast, 1);
            for (int x = 0; x < ZoneMap.W; x++)
                for (int y = 0; y < ZoneMap.H; y++)
                    Assert.AreEqual(a.Map.Cells[x, y], b.Map.Cells[x, y]);
            Assert.AreEqual(a.Landmarks.Count, b.Landmarks.Count);
        }

        [Test]
        public void LandmarksMatchDesign()
        {
            foreach (var rz in All())
            {
                int n = 0;
                foreach (var l in rz.Landmarks)
                {
                    n++;
                    foreach (var c in RegionZoneRules.LandmarkCells(l))
                        Assert.AreEqual(ZoneTerrain.Open, rz.Map.At(c.X, c.Y), Name(rz) + " 건물이 길·물 위에 섰어요");
                }
                // 확정 시안(12-23)의 노을 해안 2구역(파도 절벽)은 상징 건물 대신 절벽 돌계단·모래 굴이 볼거리라 건물이 없다.
                if (!(RegionZoneRules.UseFixedLayouts && rz.Region == NewRegion.Coast && rz.Zone == 1))
                    Assert.Greater(n, 0, Name(rz) + " 상징 건물이 없어요");
            }
            Assert.IsTrue(RegionZoneRules.Build(NewRegion.Coast, 2).Landmarks.Exists(l => l.Kind == RegionLandmark.Lighthouse), "등대 곶에 등대");
            Assert.IsTrue(RegionZoneRules.Build(NewRegion.Observatory, 1).Landmarks.Exists(l => l.Kind == RegionLandmark.Observatory), "천문대 마당에 천문대");
            // 확정 시안(12-23)에서 사용자가 바다 위 돌다리를 뺐고, 모래섬 길은 늘 걷는 젖은 모래다(밀물에 섬에 갇히지 않게). 물때 길은 만든 배치에만 있다.
            bool fixedLayouts = RegionZoneRules.UseFixedLayouts; // 스위치(상수)를 변수로 받아 "닿지 않는 코드" 경고를 피한다
            if (!fixedLayouts)
                Assert.Greater(RegionZoneRules.Build(NewRegion.Coast, 1).TideCells.Count, 0, "해안 구역에 물때 길");
        }

        [Test]
        public void FixedLayoutsMatchApprovedDrafts()
        {
            // 확정 시안 배치를 쓰면: 9구역 모두 표가 있고, 출구 자리가 걸을 수 있는 칸이며, 시안의 볼거리(풍차 언덕 셋·등대)가 그대로 있다.
            bool fixedLayouts = RegionZoneRules.UseFixedLayouts; // 스위치(상수)를 변수로 받아 "닿지 않는 코드" 경고를 피한다
            if (!fixedLayouts) return;
            for (int r = 0; r < (int)NewRegion.Observatory; r++)
                for (int z = 0; z < ZoneRules.ZonesPerHabitat; z++)
                {
                    Assert.IsNotNull(RegionFixedLayouts.Find((NewRegion)r, z), (NewRegion)r + " " + z + "구역 표가 없어요");
                    var rz = RegionZoneRules.Build((NewRegion)r, z);
                    foreach (var e in rz.Exits) Assert.IsTrue(rz.Map.Walkable(e.At.X, e.At.Y), Name(rz) + " " + e.Kind + " 출구 칸이 막혔어요");
                }
            Assert.AreEqual(3, RegionZoneRules.Build(NewRegion.Windmill, 1).Landmarks.FindAll(l => l.Kind == RegionLandmark.Windmill).Count, "풍차 언덕에 풍차 셋");
            Assert.IsNull(RegionFixedLayouts.Find(NewRegion.Observatory, 0), "별빛 숲은 만든 배치");
        }

        [Test]
        public void SecondZoneNextExitIsLockedByRegionElement()
        {
            for (int r = 0; r < RegionZoneRules.Count; r++)
            {
                var rz = RegionZoneRules.Build((NewRegion)r, 1);
                Assert.IsTrue(rz.Exits.Exists(e => e.Kind == ZoneExitKind.Next && e.Locked));
                Assert.AreEqual((RegionLock)r, rz.NextLock);
            }
        }

        [Test]
        public void UnlockLevelsMatchShepherdLevels()
        {
            for (int r = 0; r < RegionZoneRules.Count; r++)
                Assert.AreEqual(ShepherdLevelRules.RegionLevels[4 + r], RegionZoneRules.UnlockLevel((NewRegion)r));
        }

        [Test]
        public void RegionElementsAreTheNewFour()
        {
            Assert.AreEqual(LabiElement.Wind, RegionZoneRules.ElementOf(NewRegion.Windmill));
            Assert.AreEqual(LabiElement.Electric, RegionZoneRules.ElementOf(NewRegion.Antenna));
            Assert.AreEqual(LabiElement.Sea, RegionZoneRules.ElementOf(NewRegion.Coast));
            Assert.AreEqual(LabiElement.Star, RegionZoneRules.ElementOf(NewRegion.Observatory));
        }
    }
}
