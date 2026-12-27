// 역할: 늪 작은 섬 검사. 다리를 놓기 전에는 못 가고, 놓으면 걸어서 갔다 올 수 있고, 섬 때문에 원래 길·자리가 막히거나 겹치지 않는지.
// 붙이는 곳: 없음(EditMode 테스트).
using System;
using System.Collections.Generic;
using BrambleSong.Logic;
using NUnit.Framework;

namespace BrambleSong.Tests
{
    public class IsletTests
    {
        private const int Zones = 3;

        private static HashSet<int> Reach(HabitatLayout l, GridPoint from)
        {
            var seen = new HashSet<int>();
            var q = new Queue<GridPoint>();
            void Add(int x, int y) { if (!l.IsBlocked(x, y) && seen.Add(y * 1000 + x)) q.Enqueue(new GridPoint(x, y)); }
            Add(from.X, from.Y);
            while (q.Count > 0)
            {
                var p = q.Dequeue();
                Add(p.X + 1, p.Y); Add(p.X - 1, p.Y); Add(p.X, p.Y + 1); Add(p.X, p.Y - 1);
            }
            return seen;
        }

        private static SaveData WithBridge()
        {
            var s = new SaveData { Day = 5 };
            s.SetLevel(BuildingId.Ranch, 1);
            RanchWorkRules.AddPart(s, RanchPart.Plank, 2);
            s.OutingItems = new List<int> { (int)OutingItem.Bridge };
            return s;
        }

        [Test]
        public void IslandIsReachedOnlyByWalkingOverTheBridge()
        {
            for (int z = 0; z < Zones; z++)
            {
                var spec = HabitatCatalog.Zone(HabitatId.Swamp, z);
                var layout = HabitatLayout.Generate(spec);
                var islet = IsletRules.For(spec);
                var before = Reach(layout, spec.Entrance);
                foreach (var c in islet.ShoreCells()) Assert.IsTrue(before.Contains(c.Y * 1000 + c.X), z + "구역 물가에 걸어서 닿는다");
                foreach (var c in new[] { islet.Box, islet.Moss, islet.Reed })
                {
                    Assert.IsTrue(islet.OnLand(c.X, c.Y), z + "구역 물건은 섬 땅 위에 있다");
                    Assert.IsFalse(before.Contains(c.Y * 1000 + c.X), z + "구역 다리 없이는 못 간다");
                }
                IsletRules.OpenWay(layout, islet);
                var after = Reach(layout, spec.Entrance);
                for (int x = 0; x < HabitatCatalog.Width; x++)
                    for (int y = 0; y < HabitatCatalog.Height; y++)
                        if (islet.OnLand(x, y) || islet.OnBridge(x, y)) Assert.IsTrue(after.Contains(y * 1000 + x), z + "구역 다리와 섬은 모두 이어진다 " + x + "," + y);
                        else Assert.AreEqual(before.Contains(y * 1000 + x), after.Contains(y * 1000 + x), z + "구역 다른 길은 그대로다 " + x + "," + y);
            }
        }

        // 사람이 실제로 걷는 규칙(발밑 상자)으로 물가에서 섬까지 갔다가 돌아온다.
        [Test]
        public void ShepherdWalksOverAndBack()
        {
            for (int z = 0; z < Zones; z++)
            {
                var spec = HabitatCatalog.Zone(HabitatId.Swamp, z);
                var layout = HabitatLayout.Generate(spec);
                var islet = IsletRules.For(spec);
                IsletRules.OpenWay(layout, islet);
                float dx = islet.Vertical ? 0 : 0.05f, dy = islet.Vertical ? 0.05f : 0;
                foreach (float side in new[] { -0.5f, 0f, 0.5f }) // 다리 가운데뿐 아니라 양옆에 치우쳐도
                {
                    float x0 = islet.Vertical ? islet.ShoreX + side : islet.ShoreX, y0 = islet.Vertical ? islet.ShoreY : islet.ShoreY + side, x = x0, y = y0;
                    for (int i = 0; i < 100; i++) HabitatMove.Step(layout, ref x, ref y, dx, dy);
                    Assert.IsTrue(islet.OnLand((int)x, (int)y), z + "구역 건너감 " + x + "," + y);
                    for (int i = 0; i < 100; i++) HabitatMove.Step(layout, ref x, ref y, -dx, -dy);
                    Assert.AreEqual(x0, x, 0.6f, z + "구역 돌아옴");
                    Assert.AreEqual(y0, y, 0.6f, z + "구역 돌아옴");
                }
            }
        }

        [Test]
        public void IslandSitsInOpenWaterAwayFromEverythingElse()
        {
            for (int z = 0; z < Zones; z++)
            {
                var spec = HabitatCatalog.Zone(HabitatId.Swamp, z);
                var islet = IsletRules.For(spec);
                var things = new List<GridPoint>(spec.Spots);
                things.AddRange(spec.SpotShow);
                things.AddRange(spec.Nodes);
                foreach (var g in spec.Gates) things.AddRange(GateRules.BlockedCells(g));
                foreach (var t in things)
                {
                    Assert.IsFalse(islet.OnLand(t.X, t.Y) || islet.OnBridge(t.X, t.Y), z + "구역 자리와 겹침");
                    foreach (var c in islet.ShoreCells()) Assert.IsFalse(c.X == t.X && c.Y == t.Y, z + "구역 물가를 다른 것이 차지함");
                }
                // 덤불 그림이 말뚝과 목동을 가리고 E가 덤불로 가던 자리가 있었다
                foreach (var b in spec.SpotShow)
                    Assert.Greater(Math.Sqrt(Math.Pow(b.X + 0.5 - islet.ShoreX, 2) + Math.Pow(b.Y + 0.3 - islet.ShoreY, 2)), 2.0, z + "구역 덤불이 물가를 가림");
                for (int x = 0; x < HabitatCatalog.Width; x++)
                    for (int y = 0; y < HabitatCatalog.Height; y++)
                    {
                        if (islet.OnBridge(x, y)) Assert.AreEqual(ZoneTerrain.Water, spec.Map.At(x, y), z + "구역 다리는 물 위에 놓인다");
                        if (!islet.OnLand(x, y)) continue;
                        // 섬 둘레 두 칸은 물: 다리가 없어도 이어진 땅처럼 보이지 않게
                        for (int dx = -2; dx <= 2; dx++)
                            for (int dy = -2; dy <= 2; dy++) Assert.AreEqual(ZoneTerrain.Water, spec.Map.At(x + dx, y + dy), z + "구역 섬이 뭍에 너무 가깝다 " + x + "," + y);
                    }
            }
        }

        // 초대한 라비의 차림이 다리 놓는 물가를 막으면 섬에 못 간다.
        [Test]
        public void WelcomeMatNeverSitsOnTheShore()
        {
            for (int z = 0; z < Zones; z++)
            {
                var spec = HabitatCatalog.Zone(HabitatId.Swamp, z);
                var layout = HabitatLayout.Generate(spec);
                var islet = IsletRules.For(spec);
                foreach (var spot in spec.Spots)
                {
                    var mat = WelcomeRules.MatCell(spec, layout, spot);
                    if (mat.HasValue) foreach (var c in islet.ShoreCells()) Assert.IsFalse(c.X == mat.Value.X && c.Y == mat.Value.Y, z + "구역");
                }
            }
        }

        [Test]
        public void LayingSpendsOnePlankSetAndLootIsPickedOnce()
        {
            var s = WithBridge();
            int cost = OutingRules.CostOf(OutingItem.Bridge).Amount;
            Assert.IsTrue(IsletRules.Lay(s, 0));
            Assert.AreEqual(2 - cost, RanchWorkRules.PartCount(s, RanchPart.Plank));
            Assert.IsFalse(IsletRules.Lay(s, 0), "이미 놓인 다리에 판자를 또 쓰지 않는다");
            Assert.AreEqual(2 - cost, RanchWorkRules.PartCount(s, RanchPart.Plank));
            int coins = s.Coins;
            int got = IsletRules.OpenBox(s, 0, new SeededRandom(1));
            Assert.GreaterOrEqual(got, IsletRules.BoxMin);
            Assert.AreEqual(coins + got, s.Coins);
            Assert.AreEqual(0, IsletRules.OpenBox(s, 0, new SeededRandom(1)));
            Assert.AreEqual(IsletRules.NodeAmount, ZoneGatherRules.Gather(s, HabitatId.Swamp, 0, IsletRules.ReedNode, TerrainNode.Reed));
            Assert.AreEqual(IsletRules.NodeAmount, s.MaterialCount(CraftMaterial.Reed));
            Assert.AreEqual(0, ZoneGatherRules.Gather(s, HabitatId.Swamp, 0, IsletRules.ReedNode, TerrainNode.Reed));
        }

        // 다른 자리와 기록 번호가 겹치면 섬 상자를 열었을 때 딴 자리가 주운 것으로 바뀐다.
        [Test]
        public void ReturningToTheZoneRefillsTheIslandButNotOtherZones()
        {
            var s = WithBridge();
            for (int z = 0; z < Zones; z++) { IsletRules.MarkLaid(s, z); IsletRules.OpenBox(s, z, new SeededRandom(1)); }
            for (int z = 0; z < Zones; z++)
                for (int g = 0; g < ZoneRules.GatesPerZone; g++) Assert.IsFalse(GateRules.OpenedToday(s, HabitatId.Swamp, z * ZoneRules.GateStride + g));
            ZoneMemoryRules.ResetZoneGathered(s, HabitatId.Swamp, 1);
            for (int z = 0; z < Zones; z++)
            {
                Assert.AreEqual(z != 1, IsletRules.Laid(s, z));
                Assert.AreEqual(z != 1, IsletRules.BoxOpened(s, z));
            }
        }

        // 섬에 서서 불러도 라비가 올라올 수 있고, 다리를 놓기 전에는 물로 오는 라비가 섬 땅 위로 헤엄치지 않는다.
        [Test]
        public void LabiCanBeCalledFromTheIsland()
        {
            for (int z = 0; z < Zones; z++)
            {
                var spec = HabitatCatalog.Zone(HabitatId.Swamp, z);
                var islet = IsletRules.For(spec);
                var field = new CallField(spec, HabitatLayout.Generate(spec));
                Assert.AreEqual(CallGround.Blocked, field.At(islet.Box.X, islet.Box.Y));
                field.SetIslet(islet, true);
                var spot = spec.Spots[0];
                var route = CallRoutePlanner.Plan(field, spot, spot.X + 0.5f, spot.Y + 0.3f, 0, islet.At.X + 3f, islet.At.Y + 2f);
                Assert.IsNotNull(route, z + "구역");
                var end = route.Stops[CallRules.Moves];
                Assert.IsTrue(islet.OnLand((int)end.X, (int)end.Y), z + "구역 섬 위로 온다");
            }
        }

        [Test]
        public void BridgeCannotBePackedBeforeTheSwampOpens()
        {
            var s = WithBridge();
            s.OutingItems.Clear();
            s.HabitatUnlock = (int)HabitatUnlockMode.Tutorial; // 새 게임 판. 없으면 옛 저장처럼 모두 열린 것으로 본다
            Assert.IsFalse(HabitatUnlockRules.IsOpen(s, HabitatId.Swamp));
            Assert.IsFalse(OutingRules.Toggle(s, OutingItem.Bridge));
            s.OpenHabitats.Add((int)HabitatId.Swamp);
            Assert.IsTrue(OutingRules.Toggle(s, OutingItem.Bridge));
        }
    }
}
