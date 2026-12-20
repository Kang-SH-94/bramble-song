// 역할: 구역 재료 자리·노래 자리 규칙 테스트 (구역마다 있음, 걸어서 닿음, 하루 한 번, 깊을수록 많이, 저장 번호가 겹치지 않음).
using System.Collections.Generic;
using BrambleSong.Logic;
using NUnit.Framework;

namespace BrambleSong.Tests
{
    public class ZoneGatherTests
    {
        private static readonly HabitatId[] Habitats = { HabitatId.Glade, HabitatId.Spring, HabitatId.Swamp, HabitatId.Cave };

        [Test]
        public void EveryZoneHasNodesAndSongSpotWithinReach()
        {
            foreach (var h in Habitats)
                for (int z = 0; z < ZoneRules.ZonesPerHabitat; z++)
                {
                    var zone = HabitatCatalog.Zone(h, z);
                    var layout = HabitatLayout.Generate(zone);
                    string at = h + " " + z;
                    Assert.AreEqual(ZoneGatherRules.NodesPerZone, zone.Nodes.Length, at + " 재료 자리 수");
                    Assert.IsTrue(zone.HasSongSpot, at + " 노래 자리가 없다");
                    foreach (var n in zone.Nodes)
                    {
                        Assert.IsFalse(layout.IsBlocked(n.X, n.Y), at + " 재료 자리가 막혔다");
                        Assert.IsTrue(layout.Reachable(zone.Entrance, n), at + " 재료 자리에 못 간다");
                        foreach (var s in zone.Spots) Assert.IsFalse(s.X == n.X && s.Y == n.Y, at + " 덤불과 겹친다");
                    }
                    // 기둥은 막히고, 곁에 서서 연주할 수 있어야 한다.
                    var p = zone.SongSpot;
                    Assert.IsTrue(layout.IsBlocked(p.X, p.Y), at + " 기둥 칸이 막히지 않았다");
                    bool near = false;
                    for (int dx = -1; dx <= 1; dx++)
                        for (int dy = -1; dy <= 1; dy++)
                            if (!layout.IsBlocked(p.X + dx, p.Y + dy) && layout.Reachable(zone.Entrance, new GridPoint(p.X + dx, p.Y + dy))) near = true;
                    Assert.IsTrue(near, at + " 노래 자리 곁에 못 간다");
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
        public void SongSpotPaysOncePerZonePerDay()
        {
            var save = new SaveData { Day = 2 };
            int coins = save.Coins;
            Assert.AreEqual(ZoneGatherRules.SongCoins, ZoneGatherRules.PlaySong(save, HabitatId.Glade, 0));
            Assert.AreEqual(0, ZoneGatherRules.PlaySong(save, HabitatId.Glade, 0));
            Assert.AreEqual(ZoneGatherRules.SongCoins + 2, ZoneGatherRules.PlaySong(save, HabitatId.Glade, 2));
            Assert.AreEqual(coins + ZoneGatherRules.SongCoins * 2 + 2, save.Coins);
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
                Assert.IsTrue(used.Add(ZoneGatherRules.SongIndex(z)), "노래 자리 " + z);
            }
            foreach (var k in used) Assert.Less(k, 100, "서식지 번호(×100)와 겹친다");
        }

        [Test]
        public void PolePromptOnlyWhenASongIsKnown()
        {
            // 아는 악보 곡이 없는데 노래 자리에서 "악기 꺼내 곡 부르기"가 떠서 왜 뜨는지 몰랐다(사용자 질문).
            Assert.IsFalse(ZoneGatherRules.ShowPolePrompt(0, false));
            Assert.IsTrue(ZoneGatherRules.ShowPolePrompt(1, false));
            Assert.IsFalse(ZoneGatherRules.ShowPolePrompt(2, true), "오늘 이미 퍼졌으면 말풍선 없음");
        }
    
        [Test]
        public void PoleSongShakesOnlyHiddenSpotsNotPlainMaterialBushes()
        {
            // 노래 자리 노래를 부르면 재료만 주는 보통 덤불까지 다 흔들렸다(사용자 지적).
            Assert.IsFalse(ZoneGatherRules.PoleReveals(false, false, false), "재료만 있는 덤불");
            Assert.IsTrue(ZoneGatherRules.PoleReveals(true, false, false), "숨은 라비 덤불");
            Assert.IsTrue(ZoneGatherRules.PoleReveals(false, true, false), "안 읽은 흔적");
            Assert.IsFalse(ZoneGatherRules.PoleReveals(false, true, true), "이미 읽은 흔적");
            // 흔적 덤불은 라비 덤불과 다르게 보여야 한다(사용자 테스트 12-20).
            Assert.AreEqual(ZoneGatherRules.PoleReveal.Labi, ZoneGatherRules.PoleRevealOf(true, true, false));
            Assert.AreEqual(ZoneGatherRules.PoleReveal.Trace, ZoneGatherRules.PoleRevealOf(false, true, false));
            Assert.AreEqual(ZoneGatherRules.PoleReveal.None, ZoneGatherRules.PoleRevealOf(false, true, true));
            Assert.AreEqual(ZoneGatherRules.PoleReveal.None, ZoneGatherRules.PoleRevealOf(false, false, false));
        }
}
}
