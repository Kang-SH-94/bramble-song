// 역할: 서식지 막힌 자리(동료 능력·힘으로 여는 곳) 규칙 테스트.
using System.Collections.Generic;
using BrambleSong.Logic;
using NUnit.Framework;

namespace BrambleSong.Tests
{
    public class GateRulesTests
    {
        private static PartyInfo Party(int maxAttack, params CompanionAbility[] abilities)
        {
            var p = new PartyInfo { MaxAttack = maxAttack };
            p.Abilities.AddRange(abilities);
            return p;
        }

        [Test]
        public void EveryGateIsReachableAndKeepsBushesReachable()
        {
            foreach (var h in HabitatCatalog.All.Values)
            {
                Assert.AreEqual(3, h.Gates.Length, h.Id + " 막힌 자리 수");
                var layout = HabitatLayout.Generate(h);
                foreach (var s in h.Spots)
                    Assert.IsTrue(layout.Reachable(HabitatCatalog.Entrance, s), h.Id + " 덤불에 못 감 " + s.X + "," + s.Y);
                foreach (var g in h.Gates)
                {
                    // 막힌 칸은 지나갈 수 없다(보이는 줄기·바위·웅덩이에 맞춤)
                    foreach (var c in GateRules.BlockedCells(g)) Assert.IsTrue(layout.IsBlocked(c.X, c.Y));
                    // 바로 아래 칸에 서서 [E]를 누를 수 있어야 한다
                    var stand = new GridPoint(g.At.X, g.At.Y - 1);
                    Assert.IsFalse(layout.IsBlocked(stand.X, stand.Y), h.Id + " " + g.Kind + " 앞이 막힘");
                    Assert.IsTrue(layout.Reachable(HabitatCatalog.Entrance, stand), h.Id + " " + g.Kind + "에 못 감");
                    foreach (var s in h.Spots)
                        Assert.GreaterOrEqual(TrailRules.Dist(g.At.X, g.At.Y, s.X, s.Y), 5, "덤불과 너무 가까움");
                }
            }
        }

        [Test]
        public void EachHabitatNeedsDifferentHelpers()
        {
            var used = new HashSet<GateKind>();
            foreach (var h in HabitatCatalog.All.Values)
            {
                var kinds = new HashSet<GateKind>();
                foreach (var g in h.Gates)
                {
                    kinds.Add(g.Kind);
                    used.Add(g.Kind);
                }
                Assert.AreEqual(h.Gates.Length, kinds.Count, h.Id + " 같은 종류가 겹침(한 동료로 다 열면 고민이 없다)");
            }
            Assert.AreEqual(5, used.Count, "모든 종류가 어딘가에 있어야 한다");
        }

        [Test]
        public void AbilitiesOpenTheirGates()
        {
            Assert.IsTrue(GateRules.CanOpen(GateKind.Burrow, Party(1, CompanionAbility.Clue)));
            Assert.IsFalse(GateRules.CanOpen(GateKind.Burrow, Party(9, CompanionAbility.Swamp)));
            // 높은 둥지는 바람참새(Reach)가 연다. 판정 능력(Slow)은 없앴다(사용자 12-19).
            Assert.IsTrue(GateRules.CanOpen(GateKind.HighNest, Party(1, CompanionAbility.Reach)));
            Assert.IsTrue(GateRules.CanOpen(GateKind.DeepMud, Party(1, CompanionAbility.Swamp)));
            Assert.IsTrue(GateRules.CanOpen(GateKind.Hive, Party(1, CompanionAbility.Calm)));
            // 12-21: 큰 바위는 힘 수치가 아니라 힘센 종(곰 등)이나 미는 능력만. 힘을 먹이로 올려도 못 민다.
            Assert.IsFalse(GateRules.CanOpen(GateKind.Boulder, Party(99)));
            var bear = Party(1); bear.Species.Add("bear");
            Assert.IsTrue(GateRules.CanOpen(GateKind.Boulder, bear));
            Assert.IsTrue(GateRules.CanOpen(GateKind.Boulder, Party(1, CompanionAbility.Push)));
            Assert.Greater(GateRules.BoulderPushers().Count, 1);
            Assert.IsFalse(GateRules.CanOpen(GateKind.Hive, Party(0)));
            // 모든 능력에 그 능력을 가진 괴물이 있어야 안내 글이 비지 않는다
            foreach (GateKind k in System.Enum.GetValues(typeof(GateKind)))
                if (k != GateKind.Boulder) Assert.IsNotEmpty(GateRules.SpeciesWith(GateRules.AbilityFor(k)), k.ToString());
        }

        [Test]
        public void OpensOncePerDayAndRefillsNextDay()
        {
            var save = new SaveData { Day = 3 };
            int coins = save.Coins;
            var r = GateRules.Open(save, HabitatId.Spring, 2, GateKind.Hive, new SeededRandom(5));
            Assert.IsNotNull(r);
            Assert.Greater(r.Coins, 0);
            Assert.AreEqual(coins + r.Coins, save.Coins);
            Assert.IsTrue(GateRules.OpenedToday(save, HabitatId.Spring, 2));
            Assert.IsNull(GateRules.Open(save, HabitatId.Spring, 2, GateKind.Hive, new SeededRandom(6)), "같은 날 두 번");
            // 덤불 재료 자리와 겹치지 않는다
            Assert.IsFalse(VillageRules.IsSpotGathered(save, HabitatId.Spring, 2));
            save.Day = 4;
            Assert.IsFalse(GateRules.OpenedToday(save, HabitatId.Spring, 2));
            Assert.IsNotNull(GateRules.Open(save, HabitatId.Spring, 2, GateKind.Hive, new SeededRandom(7)));
        }

        [Test]
        public void RewardsGoToStorage()
        {
            var save = new SaveData();
            var r = GateRules.Open(save, HabitatId.Cave, 1, GateKind.Boulder, new SeededRandom(1));
            Assert.AreEqual(3, save.MaterialCount(CraftMaterial.Stone));
            Assert.AreEqual(r.Materials.Count > 1 ? 1 : 0, save.MaterialCount(CraftMaterial.Fang));
            GateRules.Open(save, HabitatId.Swamp, 0, GateKind.DeepMud, new SeededRandom(1));
            Assert.AreEqual(2, save.MaterialCount(CraftMaterial.Moss));
        }

        [Test]
        public void NestGivesEggOnlyWhenRanchHasRoom()
        {
            var save = new SaveData();
            var r = GateRules.Open(save, HabitatId.Glade, 1, GateKind.HighNest, new SeededRandom(2));
            Assert.IsNotNull(r.EggSpecies);
            Assert.AreEqual(1, save.Eggs.Count);
            var s = MonsterCatalog.Get(r.EggSpecies);
            Assert.IsFalse(s.IsRare || s.IsFierce);
            CollectionAssert.Contains(s.Habitats, HabitatId.Glade);

            // 목장이 가득 차면 알 대신 둥지 재료
            var full = new SaveData();
            while (VillageRules.HasRanchRoom(full)) full.Ranch.Add(new MonsterInstance { Id = full.NextMonsterId++, SpeciesId = "mouse" });
            var r2 = GateRules.Open(full, HabitatId.Glade, 1, GateKind.HighNest, new SeededRandom(2));
            Assert.IsNull(r2.EggSpecies);
            Assert.IsEmpty(full.Eggs);
            Assert.Greater(full.MaterialCount(CraftMaterial.Reed), 0);
        }

        [Test]
        public void TrailMarksStayAwayFromGates()
        {
            foreach (var h in HabitatCatalog.All.Values)
            {
                var layout = HabitatLayout.Generate(h);
                var gates = new List<GridPoint>();
                foreach (var g in h.Gates) gates.Add(g.At);
                for (int day = 1; day <= 20; day++)
                {
                    var ctx = new VisitContext { Day = day, Time = TimeSlot.Day, Weather = Weather.Sun };
                    var p = TrailRules.Plan(h, layout, ctx, EncounterRules.Plan(h, ctx), false, gates);
                    if (p == null) continue;
                    foreach (var m in p.Marks)
                        foreach (var g in gates)
                            Assert.GreaterOrEqual(TrailRules.Dist(m.X, m.Y, g.X, g.Y), TrailRules.KeepAwayFromSpots);
                }
            }
        }

        [Test]
        public void OtterWadesMudAndCrabPushesBoulder()
        {
            Assert.IsTrue(GateRules.CanOpen(GateKind.DeepMud, Party(1, CompanionAbility.Wade)), "갈대수달은 진흙을 건넌다");
            Assert.IsTrue(GateRules.CanOpen(GateKind.Boulder, Party(1, CompanionAbility.Push)), "바위게는 힘이 약해도 바위를 민다");
            Assert.IsFalse(GateRules.CanOpen(GateKind.Hive, Party(1, CompanionAbility.Wade, CompanionAbility.Push)));
            Assert.IsFalse(GateRules.CanOpen(GateKind.Boulder, Party(1, CompanionAbility.Wade)));
            CollectionAssert.Contains(GateRules.SpeciesWith(CompanionAbility.Wade), "otter");
            CollectionAssert.Contains(GateRules.SpeciesWith(CompanionAbility.Push), "crab");
        }
    }
}
