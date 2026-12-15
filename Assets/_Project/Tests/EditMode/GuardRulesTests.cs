// 역할: 길목지기 규칙 테스트 (일부 길목만, 길 위에 서고 걸어서 닿음, 졸기 주기, 막기 판단, 달래 준 날은 없음).
using System.Collections.Generic;
using BrambleSong.Logic;
using NUnit.Framework;

namespace BrambleSong.Tests
{
    public class GuardRulesTests
    {
        private static readonly HabitatId[] Habitats = { HabitatId.Glade, HabitatId.Spring, HabitatId.Swamp, HabitatId.Cave };

        [Test]
        public void OnlySomeChokepointsAreGuarded()
        {
            int guarded = 0, exits = 0;
            foreach (var h in Habitats)
                for (int z = 0; z < ZoneRules.ZonesPerHabitat; z++)
                {
                    var zone = HabitatCatalog.Zone(h, z);
                    foreach (var e in zone.Exits) if (e.Kind != ZoneExitKind.Village) exits++;
                    if (GuardRules.GuardedExit(zone) != null) guarded++;
                }
            Assert.AreEqual(4, guarded);
            Assert.Less(guarded, exits, "모든 길목을 지키면 안 된다");
            Assert.IsNull(GuardRules.GuardedExit(HabitatCatalog.Get(HabitatId.Swamp)), "옛 한 판에는 길목지기가 없다");
        }

        [Test]
        public void GuardStandsOnReachablePathCell()
        {
            foreach (var h in Habitats)
                for (int z = 0; z < ZoneRules.ZonesPerHabitat; z++)
                {
                    var zone = HabitatCatalog.Zone(h, z);
                    var g = GuardRules.GuardFor(zone, new List<string>());
                    if (g == null) continue;
                    Assert.IsTrue(zone.Map.Walkable(g.At.X, g.At.Y), h + " " + z);
                    var layout = HabitatLayout.Generate(zone);
                    Assert.IsTrue(layout.Reachable(zone.Entrance, g.At), h + " " + z);
                    Assert.IsNotNull(MonsterCatalog.Get(g.SpeciesId));
                    Assert.IsTrue(MonsterCatalog.Get(g.SpeciesId).IsFierce);
                }
        }

        [Test]
        public void CalmedGuardIsGoneForTheDay()
        {
            var zone = HabitatCatalog.Zone(HabitatId.Swamp, 0);
            Assert.IsNotNull(GuardRules.GuardFor(zone, new List<string>()));
            var passed = new List<string> { GuardRules.PassedKey(HabitatId.Swamp, 0) };
            Assert.IsNull(GuardRules.GuardFor(zone, passed));
            // 라비 달아남 키(서식지:종)와 섞이지 않는다.
            Assert.AreNotEqual(EncounterRules.FledKey(HabitatId.Swamp, "snake"), GuardRules.PassedKey(HabitatId.Swamp, 0));
        }

        [Test]
        public void GuardDozesPartOfEveryCycle()
        {
            int dozing = 0, steps = 0;
            for (double t = 0; t < GuardRules.Cycle * 3; t += 0.1, steps++) if (GuardRules.Dozing(t, 0)) dozing++;
            double share = dozing / (double)steps;
            Assert.AreEqual(GuardRules.DozeSeconds / GuardRules.Cycle, share, 0.03);
            // 깨우면(오프셋 = 지금) 바로는 졸지 않는다.
            Assert.IsFalse(GuardRules.Dozing(50, 50));
            Assert.IsFalse(GuardRules.Dozing(50 + GuardRules.Cycle - GuardRules.DozeSeconds - 0.1, 50));
            Assert.IsTrue(GuardRules.Dozing(50 + GuardRules.Cycle - GuardRules.DozeSeconds + 0.1, 50));
        }

        [Test]
        public void BlockingRules()
        {
            Assert.IsFalse(GuardRules.Blocks(GuardRules.WatchRadius + 0.5, false, false, false), "멀면 안 막는다");
            Assert.IsTrue(GuardRules.Blocks(1, false, true, false), "깨어 있으면 살금살금도 막는다");
            Assert.IsTrue(GuardRules.Blocks(1, true, false, false), "졸아도 뛰면 막는다");
            Assert.IsFalse(GuardRules.Blocks(1, true, true, false), "졸 때 살금살금은 지나간다");
            Assert.IsFalse(GuardRules.Blocks(1, false, false, true), "자장가로 재우면 지나간다");
        }
    }
}
