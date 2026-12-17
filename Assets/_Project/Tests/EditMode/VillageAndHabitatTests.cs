// 역할: 서식지 만남, 마을 건물, 하루 끝 규칙 테스트.
using System.Collections.Generic;
using BrambleSong.Logic;
using NUnit.Framework;

namespace BrambleSong.Tests
{
    public class EncounterTests
    {
        private static VisitContext Ctx(TimeSlot t, Weather w)
        {
            return new VisitContext { Day = 1, Time = t, Weather = w };
        }

        [Test]
        public void MouseHidesInGladeOnFirstMorning()
        {
            var plan = EncounterRules.Plan(HabitatCatalog.Get(HabitatId.Glade), Ctx(TimeSlot.Morning, Weather.Sun));
            // 아침 맑은 빈터에는 솜털쥐와 바람참새가 나올 수 있다
            Assert.That(plan.TargetId, Is.EqualTo("mouse").Or.EqualTo("bird"));
        }

        [Test]
        public void SamePlanForSameSeed()
        {
            var h = HabitatCatalog.Get(HabitatId.Cave);
            var a = EncounterRules.Plan(h, Ctx(TimeSlot.Night, Weather.Fog));
            var b = EncounterRules.Plan(h, Ctx(TimeSlot.Night, Weather.Fog));
            Assert.AreEqual(a.TargetId, b.TargetId);
            Assert.AreEqual(a.TargetSpot.X, b.TargetSpot.X);
            Assert.AreEqual(a.FierceAt, b.FierceAt);
            Assert.AreEqual(h.Spots.Length, a.Traces.Count + (a.TargetId != null ? 1 : 0));
        }

        [Test]
        public void TurtleNeedsWaterAreaAndWolfNeedsBear()
        {
            var ctx = Ctx(TimeSlot.Morning, Weather.Fog);
            CollectionAssert.Contains(EncounterRules.Eligibility(MonsterCatalog.Get("turtle"), HabitatId.Swamp, ctx), AbsenceReason.NeedsRanchArea);
            ctx.RanchAreas = new List<RanchArea> { RanchArea.Water };
            Assert.AreEqual(0, EncounterRules.Eligibility(MonsterCatalog.Get("turtle"), HabitatId.Swamp, ctx).Count);

            var night = Ctx(TimeSlot.Night, Weather.Fog);
            CollectionAssert.Contains(EncounterRules.Eligibility(MonsterCatalog.Get("wolf"), HabitatId.Cave, night), AbsenceReason.NeedsCompanion);
            Assert.IsNull(EncounterRules.Eligibility(MonsterCatalog.Get("wolf"), HabitatId.Glade, night));
        }

        [Test]
        public void FledMonsterDoesNotReturnToday()
        {
            var ctx = Ctx(TimeSlot.Morning, Weather.Sun);
            ctx.FledToday = new List<string> { EncounterRules.FledKey(HabitatId.Glade, "mouse") };
            CollectionAssert.Contains(EncounterRules.Eligibility(MonsterCatalog.Get("mouse"), HabitatId.Glade, ctx), AbsenceReason.FledToday);
        }

        [Test]
        public void SafeHabitatHasNoFierce()
        {
            var plan = EncounterRules.Plan(HabitatCatalog.Get(HabitatId.Glade), Ctx(TimeSlot.Day, Weather.Sun));
            Assert.AreEqual(-1, plan.FierceAt);
            Assert.AreEqual(DangerLevel.Safe, HabitatCatalog.LevelOf(HabitatCatalog.Get(HabitatId.Glade).Danger(TimeSlot.Day)));
            Assert.AreEqual(DangerLevel.Dangerous, HabitatCatalog.LevelOf(HabitatCatalog.Get(HabitatId.Cave).Danger(TimeSlot.Night)));
        }
    }

    public class BuildingTests
    {
        [Test]
        public void NewSaveHasRanchAndPantry()
        {
            var s = new SaveData();
            Assert.AreEqual(1, s.LevelOf(BuildingId.Ranch));
            Assert.AreEqual(1, s.LevelOf(BuildingId.Pantry));
            Assert.AreEqual(0, s.LevelOf(BuildingId.Workshop));
        }

        [Test]
        public void UpgradeNeedsCoinsAndMaterials()
        {
            var s = new SaveData { Coins = 100 };
            Assert.AreEqual(UpgradeResult.NotEnoughMaterials, BuildingRules.Upgrade(s, BuildingId.Workshop));
            s.AddMaterial(CraftMaterial.Wood, 3);
            s.AddMaterial(CraftMaterial.Reed, 2);
            Assert.AreEqual(UpgradeResult.Done, BuildingRules.Upgrade(s, BuildingId.Workshop));
            Assert.AreEqual(1, s.LevelOf(BuildingId.Workshop));
            Assert.AreEqual(85, s.Coins);
            Assert.AreEqual(0, s.MaterialCount(CraftMaterial.Wood));
        }

        [Test]
        public void CannotGoPastMaxLevel()
        {
            var s = new SaveData();
            s.SetLevel(BuildingId.Lookout, BuildingRules.MaxLevel);
            Assert.AreEqual(UpgradeResult.MaxLevel, BuildingRules.Upgrade(s, BuildingId.Lookout));
        }

        [Test]
        public void DrumNeedsWorkshopThenMaterials()
        {
            var s = new SaveData { Coins = 100 };
            Assert.AreEqual(UpgradeResult.NeedsWorkshop, BuildingRules.CraftInstrument(s, Instrument.Drum));
            s.SetLevel(BuildingId.Workshop, 1);
            // 12-17 규칙 변경: 악기는 목동 레벨로 연다(북 Lv2, 하프 Lv3).
            Assert.AreEqual(UpgradeResult.NeedsLevel, BuildingRules.CraftInstrument(s, Instrument.Drum));
            s.ShepherdExp = ShepherdLevelRules.TotalFor(2);
            Assert.AreEqual(UpgradeResult.NotEnoughMaterials, BuildingRules.CraftInstrument(s, Instrument.Drum));
            s.AddMaterial(CraftMaterial.Wood, 3);
            s.AddMaterial(CraftMaterial.Stone, 2);
            Assert.AreEqual(UpgradeResult.Done, BuildingRules.CraftInstrument(s, Instrument.Drum));
            CollectionAssert.Contains(s.OwnedInstruments, Instrument.Drum);
            Assert.AreEqual(UpgradeResult.AlreadyOwned, BuildingRules.CraftInstrument(s, Instrument.Drum));
            Assert.AreEqual(UpgradeResult.NeedsLevel, BuildingRules.CraftInstrument(s, Instrument.Harp));
        }

        [Test]
        public void RanchLevelOpensAreas()
        {
            CollectionAssert.DoesNotContain(BuildingRules.OpenAreas(1), RanchArea.Water);
            CollectionAssert.Contains(BuildingRules.OpenAreas(2), RanchArea.Water);
            Assert.AreEqual(6, BuildingRules.RanchCapacity(1));
            Assert.AreEqual(16, BuildingRules.RanchCapacity(3));
        }

        [Test]
        public void GatherGivesHabitatMaterial()
        {
            var g = BuildingRules.Gather(HabitatId.Swamp, new FixedRandom(0.0, 0.9));
            Assert.AreEqual(CraftMaterial.Reed, g.Kind);
            Assert.AreEqual(1, g.Amount);
        }
    }

    public class DayFlowTests
    {
        [Test]
        public void EggsWaitUntilNurseryIsBuilt()
        {
            // 버그: 부화장을 짓지 않았는데 둥지에서 얻은 알이 다음 아침에 깼다.
            var s = new SaveData();
            s.Eggs.Add(new EggData { SpeciesId = "mouse", Hp = 8, Attack = 1, Speed = 4 });
            s.NextMonsterId = 1;
            var r = DayFlow.EndDay(s, new SeededRandom(1));
            Assert.AreEqual(0, r.Hatched.Count, "부화장 없이 알이 깨면 안 된다");
            Assert.AreEqual(1, s.Eggs.Count, "알은 버리지 않고 남는다");
            Assert.AreEqual(0, s.Ranch.Count);
            // 부화장을 지으면 다음 아침에 깬다.
            s.SetLevel(BuildingId.Nursery, 1);
            r = DayFlow.EndDay(s, new SeededRandom(1));
            Assert.AreEqual(1, r.Hatched.Count);
            Assert.AreEqual(0, s.Eggs.Count);
        }

        [Test]
        public void EndDayMakesRanchMaterialsHatchesEggsAndAdvances()
        {
            var s = new SaveData { Coins = 0 };
            s.Ranch.Add(new MonsterInstance { Id = 1, SpeciesId = "mouse", Hp = 8, Attack = 1, Speed = 4 }); // 건초 좋아함, 목장 1레벨에 열림
            s.Ranch.Add(new MonsterInstance { Id = 2, SpeciesId = "fox", Hp = 10, Attack = 3, Speed = 5 });  // 그늘 좋아함, 아직 닫힘
            s.Eggs.Add(new EggData { SpeciesId = "mouse", Hp = 8, Attack = 1, Speed = 4 });
            s.SetLevel(BuildingId.Nursery, 1); // 알은 부화장이 있어야 깬다
            s.NextMonsterId = 3;
            var r = DayFlow.EndDay(s, new FixedRandom(0.99, 0.5));
            // 목장은 멜 대신 재료를 낸다: 솜털쥐 갈대 1 + 기분 좋음(건초) 1, 가시여우 나무 2 (그늘 구역이 아직 닫힘). 멜은 그대로.
            Assert.AreEqual(0, s.Coins);
            Assert.AreEqual(2, r.Produce[(int)CraftMaterial.Reed]);
            Assert.AreEqual(2, r.Produce[(int)CraftMaterial.Wood]);
            Assert.AreEqual(2, s.MaterialCount(CraftMaterial.Reed));
            Assert.AreEqual(2, s.Day);
            Assert.AreEqual(3, s.Ranch.Count);
            Assert.AreEqual(0, s.Eggs.Count);
        }

        [Test]
        public void TrainingYardGivesExpToMonstersLeftHome()
        {
            var s = new SaveData();
            s.SetLevel(BuildingId.TrainingYard, 3);
            s.Ranch.Add(new MonsterInstance { Id = 1, SpeciesId = "mouse", Hp = 8, Attack = 1, Speed = 4 });
            s.Ranch.Add(new MonsterInstance { Id = 2, SpeciesId = "mouse", Hp = 8, Attack = 1, Speed = 4 });
            s.CompanionIds.Add(2);
            DayFlow.EndDay(s, new FixedRandom(0.5));
            Assert.AreEqual(10, s.Ranch[0].Exp);
            Assert.AreEqual(0, s.Ranch[1].Exp);
        }
    }

    public class ShopTests
    {
        [Test]
        public void CompanionSlotsCapAtThree()
        {
            var s = new SaveData { Coins = 1000 };
            // 12-17 규칙 변경: 동료 2칸은 목동 Lv4, 3칸은 Lv8에 열린다.
            Assert.AreEqual(BuyResult.NeedsLevel, ShopRules.BuyCompanionSlot(s));
            s.ShepherdExp = ShepherdLevelRules.TotalFor(4);
            Assert.AreEqual(BuyResult.Bought, ShopRules.BuyCompanionSlot(s));
            Assert.AreEqual(BuyResult.NeedsLevel, ShopRules.BuyCompanionSlot(s));
            s.ShepherdExp = ShepherdLevelRules.TotalFor(8);
            Assert.AreEqual(BuyResult.Bought, ShopRules.BuyCompanionSlot(s));
            Assert.AreEqual(BuyResult.AlreadyOwned, ShopRules.BuyCompanionSlot(s));
            Assert.AreEqual(3, s.CompanionSlots);
        }
    }
}

namespace BrambleSong.Tests
{
    public class HabitatLayoutTests
    {
        [Test]
        public void EverySpotIsReachableFromEntranceInEveryHabitat()
        {
            foreach (var h in HabitatCatalog.All.Values)
            {
                var layout = HabitatLayout.Generate(h);
                Assert.IsFalse(layout.IsBlocked(HabitatCatalog.Entrance.X, HabitatCatalog.Entrance.Y), h.Id + " 입구가 막힘");
                foreach (var s in h.Spots)
                {
                    Assert.IsFalse(layout.IsBlocked(s.X, s.Y), h.Id + " 덤불 자리가 막힘");
                    Assert.IsTrue(layout.Reachable(HabitatCatalog.Entrance, s), h.Id + " 덤불에 못 감: " + s.X + "," + s.Y);
                }
            }
        }

        [Test]
        public void SameHabitatSameLayout()
        {
            var h = HabitatCatalog.Get(HabitatId.Swamp);
            Assert.AreEqual(HabitatLayout.Generate(h).Props.Count, HabitatLayout.Generate(h).Props.Count);
        }

        [Test]
        public void HabitatHasEnoughSpotsAndProps()
        {
            foreach (var h in HabitatCatalog.All.Values)
            {
                Assert.AreEqual(16, h.Spots.Length);
                Assert.Greater(HabitatLayout.Generate(h).Props.Count, 100);
            }
        }

        [Test]
        public void SearchedEmptyBushHasNothingToDo()
        {
            // 이미 살핀 빈 덤불(오늘 재료도 주움)은 [E] 안내를 띄우지 않는다. 누르면 아무 일도 없기 때문이다.
            Assert.IsFalse(EncounterRules.BushHasSomething(false, false, true, true));
            Assert.IsFalse(EncounterRules.BushHasSomething(false, false, true, false), "재료를 오늘 이미 준 빈 덤불은 처음 살펴도 얻을 것이 없음");
            Assert.IsTrue(EncounterRules.BushHasSomething(false, false, false, true), "오늘 아직 안 주운 자리");
            Assert.IsTrue(EncounterRules.BushHasSomething(true, false, true, true), "숨은 괴물이 남아 있음");
            Assert.IsTrue(EncounterRules.BushHasSomething(false, true, true, false), "아직 안 읽은 흔적");
            Assert.IsFalse(EncounterRules.BushHasSomething(false, true, true, true), "재료도 주웠고 흔적도 읽은 덤불(다 뒤진 덤불)");
            Assert.IsTrue(EncounterRules.BushHasSomething(true, true, true, true), "숨은 라비는 다 뒤져도 남는다");
        }
    }
}
