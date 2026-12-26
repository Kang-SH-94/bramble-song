// 역할: 구역 재료 자리·트인 자리 규칙 테스트 (구역마다 있음, 걸어서 닿음, 하루 한 번, 깊을수록 많이, 저장 번호가 겹치지 않음).
using System.Collections.Generic;
using BrambleSong.Logic;
using NUnit.Framework;

namespace BrambleSong.Tests
{
    public class ZoneGatherTests
    {
        private static readonly HabitatId[] Habitats = { HabitatId.Glade, HabitatId.Spring, HabitatId.Swamp, HabitatId.Cave };

        [Test]
        public void EveryZoneHasNodesAndClearSpotWithinReach()
        {
            foreach (var h in Habitats)
                for (int z = 0; z < ZoneRules.ZonesPerHabitat; z++)
                {
                    var zone = HabitatCatalog.Zone(h, z);
                    var layout = HabitatLayout.Generate(zone);
                    string at = h + " " + z;
                    Assert.AreEqual(ZoneGatherRules.NodesPerZone, zone.Nodes.Length, at + " 재료 자리 수");
                    Assert.IsTrue(zone.HasClearSpot, at + " 트인 자리가 없다");
                    foreach (var n in zone.Nodes)
                    {
                        Assert.IsFalse(layout.IsBlocked(n.X, n.Y), at + " 재료 자리가 막혔다");
                        Assert.IsTrue(layout.Reachable(zone.Entrance, n), at + " 재료 자리에 못 간다");
                        foreach (var s in zone.Spots) Assert.IsFalse(s.X == n.X && s.Y == n.Y, at + " 덤불과 겹친다");
                    }
                    // 확성기 기둥이 있던 자리: 기둥이 없어졌으니 걸어서 지나갈 수 있어야 한다.
                    Assert.IsFalse(layout.IsBlocked(zone.ClearSpot.X, zone.ClearSpot.Y), at + " 트인 자리가 막혔다");
                    Assert.IsTrue(layout.Reachable(zone.Entrance, zone.ClearSpot), at + " 트인 자리에 못 간다");
                }
        }

        [Test]
        public void NodesGiveTerrainMaterialOncePerDayAndMoreDeeper()
        {
            var save = new SaveData { Day = 3 };
            int before = save.MaterialCount(CraftMaterial.Stone);
            int got = ZoneGatherRules.Gather(save, HabitatId.Spring, 0, 0, TerrainNode.Pebbles);
            // 12-17 재화 개편: 기본 2 → 1 (재료가 너무 빨리 쌓였다).
            Assert.AreEqual(1, got);
            Assert.AreEqual(before + 1, save.MaterialCount(CraftMaterial.Stone));
            Assert.AreEqual(0, ZoneGatherRules.Gather(save, HabitatId.Spring, 0, 0, TerrainNode.Pebbles), "하루 두 번 줍지 못한다");
            Assert.IsTrue(ZoneGatherRules.NodeTakenToday(save, HabitatId.Spring, 0, 0));
            // 다른 구역의 같은 번호 자리는 따로다.
            Assert.AreEqual(2, ZoneGatherRules.Gather(save, HabitatId.Spring, 1, 0, TerrainNode.Pebbles), "깊은 구역은 더 많이");
            Assert.AreEqual(3, ZoneGatherRules.AmountOf(TerrainNode.Crystal, 2)); // 12-21: 깊이 덤 2구역 +1, 3구역도 +1(재료가 크게 남아서)
            save.Day = 4;
            Assert.IsFalse(ZoneGatherRules.NodeTakenToday(save, HabitatId.Spring, 0, 0), "다음 날 다시 생긴다");
        }

        [Test]
        public void SaveIndexesDoNotOverlap()
        {
            var used = new HashSet<int>();
            for (int z = 0; z < ZoneRules.ZonesPerHabitat; z++)
            {
                var zone = HabitatCatalog.Zone(HabitatId.Cave, z);
                for (int i = 0; i < zone.Spots.Length; i++) Assert.IsTrue(used.Add(zone.SpotOffset + i), "덤불 " + z);
                for (int i = 0; i < zone.Gates.Length; i++) Assert.IsTrue(used.Add(GateRules.SpotIndexBase + zone.GateOffset + i), "막힌 자리 " + z);
                for (int i = 0; i < ZoneGatherRules.NodeStride; i++) Assert.IsTrue(used.Add(ZoneGatherRules.NodeIndex(z, i)), "재료 자리 " + z);
                Assert.IsTrue(used.Add(ZoneGatherRules.OldSongSpotIndexBase + z), "옛 확성기 자리(다시 쓰지 않는 번호) " + z);
            }
            foreach (var k in used) Assert.Less(k, 100, "서식지 번호(×100)와 겹친다");
        }

}
}
