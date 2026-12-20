// 역할: 서식지 구역 규칙 테스트 (모양이 서식지마다 다름, 모든 덤불·막힌 자리·출구에 걸어서 닿음, 같은 씨앗 같은 구역,
//       출구 짝(다음 구역·자물쇠·샛길), 저장 번호가 구역끼리 겹치지 않음).
using System.Collections.Generic;
using BrambleSong.Logic;
using NUnit.Framework;

namespace BrambleSong.Tests
{
    public class ZoneRulesTests
    {
        private static readonly HabitatId[] Habitats = { HabitatId.Glade, HabitatId.Spring, HabitatId.Swamp, HabitatId.Cave };

        private static IEnumerable<HabitatSpec> AllZones()
        {
            foreach (var h in Habitats)
                for (int z = 0; z < ZoneRules.ZonesPerHabitat; z++) yield return HabitatCatalog.Zone(h, z);
        }

        [Test]
        public void EveryZoneHasEnoughBushesAndGates()
        {
            foreach (var zone in AllZones())
            {
                Assert.GreaterOrEqual(zone.Spots.Length, 8, zone.Id + " " + zone.Zone + " 덤불이 너무 적다");
                Assert.AreEqual(ZoneRules.GatesPerZone, zone.Gates.Length, zone.Id + " " + zone.Zone);
            }
        }

        [Test]
        public void EverySpotGateAndExitIsReachableFromEntrance()
        {
            foreach (var zone in AllZones())
            {
                var layout = HabitatLayout.Generate(zone);
                string at = zone.Id + " " + zone.Zone;
                Assert.IsFalse(layout.IsBlocked(zone.Entrance.X, zone.Entrance.Y), at + " 입구가 막혔다");
                for (int i = 0; i < zone.Spots.Length; i++)
                {
                    var s = zone.Spots[i];
                    var kind = zone.KindOf(i);
                    if (kind == SpotKind.Branch || kind == SpotKind.Crevice)
                    {
                        // 나뭇가지·바위 틈은 그 칸 자체가 막힌다(나무·바위). 바로 옆 칸까지 걸어갈 수 있으면 된다.
                        Assert.IsTrue(layout.IsBlocked(s.X, s.Y), at + " 나뭇가지·바위 틈 칸이 막히지 않았다");
                        Assert.IsTrue(NeighborReachable(layout, zone.Entrance, s), at + " 숨는 곳 옆에 못 간다 " + s.X + "," + s.Y);
                        continue;
                    }
                    Assert.IsFalse(layout.IsBlocked(s.X, s.Y), at + " 덤불 칸이 막혔다");
                    Assert.IsTrue(layout.Reachable(zone.Entrance, s), at + " 덤불에 못 간다 " + s.X + "," + s.Y);
                    if (kind == SpotKind.Water)
                    {
                        // 물가 자리 그림은 물 위에 있고, 바로 옆(대각선 포함) 뭍 칸에 걸어가 살필 수 있어야 한다(살피기 거리 2칸).
                        var show = zone.SpotShow[i];
                        Assert.AreEqual(ZoneTerrain.Water, zone.Map.At(show.X, show.Y), at + " 물가 그림이 물 위가 아니다");
                        Assert.IsTrue(ShoreReachable(layout, zone.Entrance, show), at + " 물가 그림 옆 뭍에 못 간다 " + show.X + "," + show.Y);
                    }
                }
                foreach (var g in zone.Gates)
                {
                    // 막힌 자리 바로 아래 칸(서서 여는 자리)까지 걸어갈 수 있어야 한다.
                    Assert.IsTrue(layout.Reachable(zone.Entrance, new GridPoint(g.At.X, g.At.Y - 1)), at + " 막힌 자리 앞에 못 간다");
                }
                foreach (var e in zone.Exits)
                    Assert.IsTrue(layout.Reachable(zone.Entrance, e.At), at + " 출구 " + e.Kind + "에 못 간다");
            }
        }

        private static bool ShoreReachable(HabitatLayout layout, GridPoint from, GridPoint water)
        {
            for (int dx = -1; dx <= 1; dx++)
                for (int dy = -1; dy <= 1; dy++)
                {
                    var n = new GridPoint(water.X + dx, water.Y + dy);
                    if (!layout.IsBlocked(n.X, n.Y) && layout.Reachable(from, n)) return true;
                }
            return false;
        }

        private static bool NeighborReachable(HabitatLayout layout, GridPoint from, GridPoint cell)
        {
            int[] dx = { 1, -1, 0, 0 }, dy = { 0, 0, 1, -1 };
            for (int d = 0; d < 4; d++)
            {
                var n = new GridPoint(cell.X + dx[d], cell.Y + dy[d]);
                if (!layout.IsBlocked(n.X, n.Y) && layout.Reachable(from, n)) return true;
            }
            return false;
        }

        [Test]
        public void ZonesAreDeterministic()
        {
            List<ZoneExit> a, b;
            var m1 = ZoneRules.BuildMap(HabitatId.Swamp, 1, out a);
            var m2 = ZoneRules.BuildMap(HabitatId.Swamp, 1, out b);
            for (int x = 0; x < ZoneMap.W; x++)
                for (int y = 0; y < ZoneMap.H; y++) Assert.AreEqual(m1.At(x, y), m2.At(x, y));
            Assert.AreEqual(a.Count, b.Count);
        }

        [Test]
        public void HabitatsHaveDifferentShapes()
        {
            // 서식지마다 모양 규칙이 달라야 한다(사용자: 구조가 다 똑같은 모양이면 안 된다).
            var shapes = new HashSet<ZoneShape>();
            foreach (var h in Habitats) shapes.Add(ZoneRules.ShapeOf(h));
            Assert.AreEqual(4, shapes.Count);
            // 늪은 물이, 샘가는 개울이 있어야 하고, 숲속 빈터는 물이 없다.
            Assert.Greater(Count(HabitatCatalog.Zone(HabitatId.Swamp, 0).Map, ZoneTerrain.Water), 200);
            Assert.Greater(Count(HabitatCatalog.Zone(HabitatId.Spring, 0).Map, ZoneTerrain.Water), 40);
            Assert.AreEqual(0, Count(HabitatCatalog.Zone(HabitatId.Glade, 0).Map, ZoneTerrain.Water));
        }

        [Test]
        public void ZonesOfOneHabitatDiffer()
        {
            var a = HabitatCatalog.Zone(HabitatId.Glade, 0).Map;
            var b = HabitatCatalog.Zone(HabitatId.Glade, 1).Map;
            int diff = 0;
            for (int x = 0; x < ZoneMap.W; x++)
                for (int y = 0; y < ZoneMap.H; y++) if (a.At(x, y) != b.At(x, y)) diff++;
            Assert.Greater(diff, 300);
        }

        [Test]
        public void ExitsLinkZonesInOrder()
        {
            foreach (var h in Habitats)
            {
                var z0 = HabitatCatalog.Zone(h, 0);
                var z1 = HabitatCatalog.Zone(h, 1);
                var z2 = HabitatCatalog.Zone(h, 2);
                Assert.AreEqual(ZoneExitKind.Village, z0.Exits[0].Kind);
                // 2·3구역의 아래 길은 앞 구역으로 돌아간다(왔던 길로 못 돌아간 버그). 마을 길은 1구역에만.
                Assert.AreEqual(ZoneExitKind.Back, z1.Exits[0].Kind);
                Assert.AreEqual(0, z1.Exits[0].ToZone);
                Assert.AreEqual(ZoneExitKind.Back, z2.Exits[0].Kind);
                Assert.AreEqual(1, z2.Exits[0].ToZone);
                Assert.IsNull(Find(z1, ZoneExitKind.Village));
                Assert.IsNull(Find(z2, ZoneExitKind.Village));
                var backCell = ZoneRules.ArrivalCell(z0, ZoneExitKind.Back);
                Assert.IsTrue(z0.Map.Walkable(backCell.X, backCell.Y), "돌아온 자리는 걸을 수 있는 길");
                var next0 = Find(z0, ZoneExitKind.Next);
                Assert.AreEqual(1, next0.ToZone);
                Assert.IsFalse(next0.Locked, "1구역 → 2구역은 열려 있다");
                var next1 = Find(z1, ZoneExitKind.Next);
                Assert.AreEqual(2, next1.ToZone);
                Assert.IsTrue(next1.Locked, "3구역 입구는 동료 능력 자물쇠");
                Assert.AreEqual(ZoneRules.LockOf(h), next1.LockKind);
                Assert.IsNull(Find(z2, ZoneExitKind.Next), "3구역이 끝");
                // 샛길: 2구역끼리, 짝끼리 서로 반대쪽 가장자리.
                var side = Find(z1, ZoneExitKind.Side);
                Assert.IsNotNull(side);
                Assert.IsTrue(side.NeedsSong);
                Assert.AreEqual(ZoneRules.SidePartner(h), side.ToHabitat);
                var back = Find(HabitatCatalog.Zone(side.ToHabitat, 1), ZoneExitKind.Side);
                Assert.AreEqual(h, back.ToHabitat);
                Assert.AreNotEqual(side.Side, back.Side);
                Assert.IsNull(Find(z0, ZoneExitKind.Side));
            }
        }

        /// <summary>
        /// 덤불·막힌 자리·재료 자리·노래 자리·이정표 바로 아래(잎이 덮는 칸)에는 나무가 없다.
        /// 왜: 가장자리 숲 나무 잎이 위로 솟아 물건을 가렸다(사용자 테스트 12-20).
        /// </summary>
        [Test]
        public void NoTreeCrownCoversObjects()
        {
            foreach (var h in Habitats)
                for (int z = 0; z < ZoneRules.ZonesPerHabitat; z++)
                {
                    var zone = HabitatCatalog.Zone(h, z);
                    var layout = HabitatLayout.Generate(zone);
                    var clear = HabitatLayout.ObjectCoverClear(zone);
                    foreach (var p in layout.Props)
                        if (p.Kind == PropKind.Tree)
                            Assert.IsFalse(HabitatLayout.CoversObject(clear, p.At.X, p.At.Y), h + " " + z + "구역 나무 (" + p.At.X + "," + p.At.Y + ")가 물건을 덮는다");
                }
        }

        /// <summary>
        /// 어느 길로 들어오든(아래 입구·돌아온 길·샛길) 도착 자리 발밑 상자가 막힌 칸과 겹치지 않는다. 동료가 못 여는 잠긴 길 바위도 막힌 칸으로 친다.
        /// 왜: 위 구역에서 내려오면 도착 자리가 잠긴 위 길 바위 줄과 겹쳐 끼어 못 움직였다(사용자 테스트 12-20).
        /// </summary>
        [Test]
        public void ArrivalSpotIsNeverInsideBlockedCells()
        {
            foreach (var h in Habitats)
                for (int z = 0; z < ZoneRules.ZonesPerHabitat; z++)
                {
                    var zone = HabitatCatalog.Zone(h, z);
                    var layout = HabitatLayout.Generate(zone);
                    foreach (var e in zone.Exits)
                        if (ZoneLockRules.BlocksWay(e, false))
                            foreach (var c in ZoneLockRules.Cells(e)) layout.BlockCell(c.X, c.Y);
                    foreach (var kind in new[] { ZoneExitKind.Village, ZoneExitKind.Next, ZoneExitKind.Back, ZoneExitKind.Side })
                    {
                        var cell = ZoneRules.ArrivalCell(zone, kind);
                        float x = cell.X + 0.5f, y = cell.Y + (kind == ZoneExitKind.Side || kind == ZoneExitKind.Back ? 0.5f : 1.5f);
                        Assert.IsFalse(HabitatMove.Blocked(layout, x, y), h + " " + z + "구역 " + kind + " 도착 자리가 막혔다 (" + x + "," + y + ")");
                    }
                }
        }

        /// <summary>막힌 자리에 서 있어도 걸어서 빠져나올 수 있고, FreeSpotNear는 트인 자리를 찾는다.</summary>
        [Test]
        public void StuckPlayerCanWalkOutAndFreeSpotIsOpen()
        {
            var zone = HabitatCatalog.Zone(HabitatId.Glade, 0);
            var layout = HabitatLayout.Generate(zone);
            float x = zone.Entrance.X + 0.5f, y = zone.Entrance.Y + 3.5f;
            int bx = (int)x, by = (int)y;
            layout.BlockCell(bx, by);
            Assert.IsTrue(HabitatMove.Blocked(layout, x, y));
            float sx = x, sy = y;
            HabitatMove.Step(layout, ref sx, ref sy, 0f, -0.1f);
            Assert.AreNotEqual(y, sy, "막힌 자리에서도 누른 쪽으로 움직인다");
            float fx = x, fy = y;
            HabitatMove.FreeSpotNear(layout, zone.Entrance, ref fx, ref fy);
            Assert.IsFalse(HabitatMove.Blocked(layout, fx, fy));
        }

        [Test]
        public void SideArrivalLandsOnWalkableCell()
        {
            foreach (var h in Habitats)
            {
                var z1 = HabitatCatalog.Zone(h, 1);
                var c = ZoneRules.ArrivalCell(z1, ZoneExitKind.Side);
                var layout = HabitatLayout.Generate(z1);
                Assert.IsFalse(layout.IsBlocked(c.X, c.Y), h + " 샛길 도착 칸이 막혔다");
                Assert.IsTrue(layout.Reachable(z1.Entrance, c));
            }
        }

        [Test]
        public void SaveSpotNumbersDoNotOverlapBetweenZones()
        {
            // 오늘 주운 덤불·연 막힌 자리 기록(서식지×100 + 번호)이 구역끼리, 덤불과 막힌 자리끼리 겹치면
            // 1구역 덤불을 주웠더니 2구역 덤불도 주운 것으로 보인다.
            var used = new HashSet<int>();
            for (int z = 0; z < ZoneRules.ZonesPerHabitat; z++)
            {
                var zone = HabitatCatalog.Zone(HabitatId.Glade, z);
                for (int i = 0; i < zone.Spots.Length; i++) Assert.IsTrue(used.Add(zone.SpotOffset + i));
                for (int i = 0; i < zone.Gates.Length; i++) Assert.IsTrue(used.Add(GateRules.SpotIndexBase + zone.GateOffset + i));
            }
            foreach (var n in used) Assert.Less(n, 100, "다른 서식지 번호와 겹친다");
            foreach (var n in used) if (n < GateRules.SpotIndexBase) Assert.Less(n, GateRules.SpotIndexBase);
        }

        [Test]
        public void FirstZoneKeepsOldEncounterSeed()
        {
            // 1구역은 예전 한 판과 같은 씨앗(구역 번호 0을 섞어도 그대로)이라 같은 날 같은 라비가 고른다.
            var ctx = new VisitContext { Day = 4, Time = TimeSlot.Morning, Weather = DayRules.WeatherOf(4) };
            var old = EncounterRules.Plan(HabitatCatalog.Get(HabitatId.Glade), ctx);
            var zone = EncounterRules.Plan(HabitatCatalog.Zone(HabitatId.Glade, 0), ctx);
            Assert.AreEqual(old.TargetId, zone.TargetId);
            Assert.AreEqual(old.FierceId, zone.FierceId);
        }

        [Test]
        public void DeeperZonesAreALittleMoreDangerous()
        {
            var z0 = HabitatCatalog.Zone(HabitatId.Swamp, 0);
            var z2 = HabitatCatalog.Zone(HabitatId.Swamp, 2);
            Assert.Greater(z2.Danger(TimeSlot.Night), z0.Danger(TimeSlot.Night));
        }

        [Test]
        public void TrailsAndEventsWorkInZones()
        {
            // 흔적 길과 우연한 사건이 구역 입구 기준으로 자리를 찾는다(예전 고정 입구 칸은 구역에서 벽일 수 있다).
            int trails = 0, events = 0;
            foreach (var zone in AllZones())
            {
                var layout = HabitatLayout.Generate(zone);
                for (int day = 1; day <= 6; day++)
                {
                    var ctx = new VisitContext { Day = day, Time = TimeSlot.Day, Weather = DayRules.WeatherOf(day), CompanionSpecies = new List<string>() };
                    var plan = EncounterRules.Plan(zone, ctx);
                    var t = TrailRules.Plan(zone, layout, ctx, plan, false);
                    if (t != null)
                    {
                        trails++;
                        foreach (var m in t.Marks) Assert.IsTrue(layout.Reachable(zone.Entrance, m), zone.Id + " " + zone.Zone + " 흔적에 못 간다");
                    }
                    var ev = HabitatEventRules.Plan(zone, layout, ctx, new List<GridPoint>());
                    if (ev != null && ev.Kind != HabitatEventKind.None)
                    {
                        events++;
                        Assert.IsTrue(layout.Reachable(zone.Entrance, ev.At), zone.Id + " " + zone.Zone + " 사건 자리에 못 간다");
                    }
                }
            }
            Assert.Greater(trails, 0);
            Assert.Greater(events, 0);
        }

        [Test]
        public void LockedPathBoulderBlocksButExitPromptStillReachable()
        {
            // 막힌 길 바위 그림을 목동이 뚫고 지나간 버그: 바위 칸을 막아도 그 앞에서 출구 말풍선(2.4칸)이 떠야 한다.
            foreach (var h in Habitats)
            {
                var z1 = HabitatCatalog.Zone(h, 1);
                var e = Find(z1, ZoneExitKind.Next);
                Assert.IsTrue(ZoneLockRules.BlocksWay(e, false));
                Assert.IsFalse(ZoneLockRules.BlocksWay(e, true), "동료로 열 수 있으면 지나간다");
                var layout = HabitatLayout.Generate(z1);
                var cells = ZoneLockRules.Cells(e);
                foreach (var c in cells) Assert.IsFalse(layout.IsBlocked(c.X, c.Y), h + " 바위 칸이 원래 길이어야 막는 뜻이 있다");
                foreach (var c in cells) layout.BlockCell(c.X, c.Y);
                // 바위 바로 앞(안쪽) 칸에 설 수 있고, 그 자리에서 출구까지 2.4칸 안
                bool standable = false;
                foreach (var c in cells)
                {
                    int fx = c.X, fy = e.Side == 1 ? c.Y - 1 : e.Side == 0 ? c.Y + 1 : c.Y;
                    if (e.Side == 2) fx = c.X + 1;
                    if (e.Side == 3) fx = c.X - 1;
                    if (layout.IsBlocked(fx, fy)) continue;
                    double d = System.Math.Sqrt((fx - e.At.X) * (fx - e.At.X) + (fy - e.At.Y) * (fy - e.At.Y));
                    if (d < 2.4) standable = true;
                }
                Assert.IsTrue(standable, h + " 바위 앞에 서서 막힌 까닭을 볼 수 있어야 한다");
            }
        }

        private static ZoneExit Find(HabitatSpec zone, ZoneExitKind kind)
        {
            foreach (var e in zone.Exits) if (e.Kind == kind) return e;
            return null;
        }

        private static int Count(ZoneMap map, ZoneTerrain t)
        {
            int n = 0;
            for (int x = 0; x < ZoneMap.W; x++)
                for (int y = 0; y < ZoneMap.H; y++) if (map.At(x, y) == t) n++;
            return n;
        }
    }
}
