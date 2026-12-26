// 역할: 악기 알아보기, 발소리, 사나운 괴물, 목장, 저장 규칙 테스트.
using System.Collections.Generic;
using BrambleSong.Logic;
using NUnit.Framework;

namespace BrambleSong.Tests
{
    public class InstrumentProbeTests
    {
        [Test]
        public void FindsLikedInstrument()
        {
            var p = new InstrumentProbe(MonsterCatalog.Get("bear"), false);
            var owned = new List<Instrument> { Instrument.Flute, Instrument.Drum };
            Assert.AreEqual(ProbeResult.NoReaction, p.Try(Instrument.Flute, owned));
            Assert.AreEqual(ProbeResult.Liked, p.Try(Instrument.Drum, owned));
            Assert.AreEqual(Instrument.Drum, p.Found);
        }

        [Test]
        public void TellsWhenNoOwnedInstrumentFits()
        {
            var p = new InstrumentProbe(MonsterCatalog.Get("deer"), false);
            var owned = new List<Instrument> { Instrument.Flute };
            Assert.AreEqual(ProbeResult.NotOwned, p.Try(Instrument.Harp, owned));
            Assert.AreEqual(ProbeResult.NoOwnedInstrumentFits, p.Try(Instrument.Flute, owned));
            Assert.IsNull(p.Found);
        }

        [Test]
        public void KnownMonsterStartsFound()
        {
            var p = new InstrumentProbe(MonsterCatalog.Get("toad"), true);
            Assert.AreEqual(Instrument.Drum, p.Found);
        }
    }

    public class FootstepAndFierceTests
    {
        [Test]
        public void FootstepsFillGaugeInAFewSecondsNearBush()
        {
            double rate = FootstepRules.RisePerSecond(20, false, false);
            Assert.That(100 / rate, Is.InRange(2.0, 4.0));
            Assert.AreEqual(0, FootstepRules.RisePerSecond(FootstepRules.HearingRange, false, false));
            Assert.AreEqual(rate * 0.5, FootstepRules.RisePerSecond(20, true, false), 1e-9);
        }

        [Test]
        public void SneakingShrinksAwareness()
        {
            Assert.IsTrue(FierceRules.NoticesPlayer(40, false));
            Assert.IsFalse(FierceRules.NoticesPlayer(40, true));
            Assert.IsFalse(FierceRules.NoticesCompanion(40, false));
        }

        [Test]
        public void TiredBelowThirtyPercent()
        {
            Assert.IsTrue(FierceRules.IsTired(6, 20));
            Assert.IsFalse(FierceRules.IsTired(7, 20));
        }
    }

    public class RanchTests
    {
        private static MonsterInstance Mon(int lv = 1, bool variant = false)
        {
            return new MonsterInstance { Id = 1, SpeciesId = "fox", Level = lv, IsVariant = variant, Hp = 10, Attack = 3, Speed = 5 };
        }

        [Test]
        public void FeedOncePerDay()
        {
            var m = Mon();
            int coins = 10;
            Assert.AreEqual(FeedResult.Fed, RanchRules.Feed(m, Food.Berry, 3, ref coins));
            Assert.AreEqual(10, m.Hp, "먹이는 능력치를 올리지 않는다(12-21, RanchRules.FeedRaisesStats)");
            Assert.AreEqual(7, coins);
            Assert.AreEqual(FeedResult.AlreadyFedToday, RanchRules.Feed(m, Food.Meat, 3, ref coins));
            Assert.AreEqual(7, coins);
            Assert.AreEqual(FeedResult.Fed, RanchRules.Feed(m, Food.Meat, 4, ref coins));
        }

        [Test]
        public void FeedNeedsCoins()
        {
            var m = Mon();
            int coins = 2;
            Assert.AreEqual(FeedResult.NotEnoughCoins, RanchRules.Feed(m, Food.Berry, 1, ref coins));
            Assert.AreEqual(0, m.LastFedDay);
        }

        [Test]
        public void SellPrice()
        {
            var fox = MonsterCatalog.Get("fox");
            Assert.AreEqual(15, RanchRules.SellPrice(Mon(), fox));
            Assert.AreEqual(15 + 6 + 15, RanchRules.SellPrice(Mon(3, true), fox));
        }

        [Test]
        public void LevelUpAddsStats()
        {
            var m = Mon();
            int ups = m.GainExp(20, new FixedRandom(0.1));
            Assert.AreEqual(1, ups);
            Assert.AreEqual(2, m.Level);
            Assert.AreEqual(12, m.Hp);
            Assert.AreEqual(4, m.Attack);
        }

        [Test]
        public void EggKeepsParentStatsEvenIfParentsAreSold()
        {
            var a = Mon();
            var b = new MonsterInstance { Id = 2, SpeciesId = "fox", Hp = 14, Attack = 5, Speed = 5, IsVariant = true };
            int coins = 10;
            var egg = RanchRules.Breed(a, b, ref coins);
            Assert.AreEqual(5, coins);
            Assert.AreEqual(11, egg.Hp, 1e-9); // 기본 10 + 부모가 키운 몫 평균 2의 절반(통째로 물려주면 세대마다 끝없이 세진다)
            Assert.IsTrue(egg.ParentVariant);
            var baby = RanchRules.Hatch(9, egg, new FixedRandom(0.9, 0.5, 0.5, 0.5));
            Assert.IsFalse(baby.IsVariant); // 0.9 ≥ 0.2
            Assert.AreEqual(11, baby.Hp);
            Assert.AreEqual("fox", baby.SpeciesId);
        }

        [Test]
        public void VariantChancesStayLow()
        {
            // 둘 다 변종 35%, 한쪽만 변종 20%, 아니면 8%, 서식지 3% (사용자 12-26 결정). 경계 바로 아래·위로 확인한다.
            var plain = new EggData { SpeciesId = "fox", Hp = 10, Attack = 3, Speed = 5 };
            var fromVariant = new EggData { SpeciesId = "fox", Hp = 10, Attack = 3, Speed = 5, ParentVariant = true };
            Assert.IsTrue(RanchRules.Hatch(1, fromVariant, new FixedRandom(0.19, 0.5, 0.5, 0.5)).IsVariant);
            Assert.IsFalse(RanchRules.Hatch(1, fromVariant, new FixedRandom(0.21, 0.5, 0.5, 0.5)).IsVariant);
            Assert.IsTrue(RanchRules.Hatch(1, plain, new FixedRandom(0.07, 0.5, 0.5, 0.5)).IsVariant);
            Assert.IsFalse(RanchRules.Hatch(1, plain, new FixedRandom(0.09, 0.5, 0.5, 0.5)).IsVariant);
            var fromBoth = new EggData { SpeciesId = "fox", Hp = 10, Attack = 3, Speed = 5, ParentVariant = true, BothParentsVariant = true };
            Assert.IsTrue(RanchRules.Hatch(1, fromBoth, new FixedRandom(0.34, 0.5, 0.5, 0.5)).IsVariant);
            Assert.IsFalse(RanchRules.Hatch(1, fromBoth, new FixedRandom(0.36, 0.5, 0.5, 0.5)).IsVariant);
            Assert.AreEqual(0.03, RanchRules.WildVariantChance, 1e-9);
            Assert.AreEqual(0.02, BuildingRules.VariantBonus(2), 1e-9);
            Assert.AreEqual(0.04, BuildingRules.VariantBonus(3), 1e-9);
        }

        [Test]
        public void BreedOnlySameSpecies()
        {
            var a = Mon();
            var b = new MonsterInstance { Id = 2, SpeciesId = "fox" };
            var c = new MonsterInstance { Id = 3, SpeciesId = "mouse" };
            Assert.IsTrue(RanchRules.CanBreed(a, b, 5));
            Assert.IsFalse(RanchRules.CanBreed(a, c, 5));
            Assert.IsFalse(RanchRules.CanBreed(a, a, 5));
            Assert.IsFalse(RanchRules.CanBreed(a, b, 4));
        }
    }

    public class SaveAndDayTests
    {
        [Test]
        public void WeatherIsDeterministicAndFirstDayIsSunny()
        {
            Assert.AreEqual(Weather.Sun, DayRules.WeatherOf(1));
            for (int d = 2; d < 30; d++) Assert.AreEqual(DayRules.WeatherOf(d), DayRules.WeatherOf(d));
        }

        [Test]
        public void MigrateFillsMissingLists()
        {
            var data = new SaveData { Ranch = null, OwnedInstruments = null, Dex = null };
            Assert.IsTrue(SaveMigrator.Migrate(data));
            Assert.IsNotNull(data.Ranch);
            CollectionAssert.Contains(data.OwnedInstruments, Instrument.Flute);
        }

        [Test]
        public void MigrateV1StartsTodayFresh()
        {
            var data = new SaveData { Version = 1, DayNextSlot = 3, DayFled = null, DayDowned = null };
            Assert.IsTrue(SaveMigrator.Migrate(data));
            Assert.AreEqual(SaveData.CurrentVersion, data.Version); // 1 → 2 → 3(지금) 차례로 옮겨진다
            Assert.AreEqual(0, data.DayNextSlot);
            Assert.IsNotNull(data.DayFled);
            Assert.IsNotNull(data.DayDowned);
        }

        [Test]
        public void TodayProgressKeptOnCurrentVersion()
        {
            var data = new SaveData { DayNextSlot = 2 };
            data.DayDowned.Add(7);
            Assert.IsTrue(SaveMigrator.Migrate(data));
            Assert.AreEqual(2, data.DayNextSlot);
            CollectionAssert.Contains(data.DayDowned, 7);
        }

        [Test]
        public void EndDayClearsToday()
        {
            var data = new SaveData { DayNextSlot = 4 };
            data.DayFled.Add("mouse");
            data.DayDowned.Add(1);
            DayFlow.EndDay(data, new SeededRandom(1));
            Assert.AreEqual(0, data.DayNextSlot);
            Assert.IsEmpty(data.DayFled);
            Assert.IsEmpty(data.DayDowned);
        }

        [Test]
        public void CloakCountsOnceForFootsteps()
        {
            double plain = FootstepRules.Rise(1, false, new AlertModifiers());
            double cloak = FootstepRules.Rise(1, false, new AlertModifiers { HasCloak = true });
            Assert.AreEqual(plain * 0.75, cloak, 1e-9);
        }

        [Test]
        public void NewerSaveIsNotTouched()
        {
            var data = new SaveData { Version = SaveData.CurrentVersion + 1 };
            Assert.IsFalse(SaveMigrator.Migrate(data));
        }

        [Test]
        public void SellingRemovesFromCompanions()
        {
            var data = new SaveData();
            data.Ranch.Add(new MonsterInstance { Id = 7, SpeciesId = "mouse" });
            Assert.IsTrue(data.ToggleCompanion(7));
            Assert.IsTrue(data.RemoveMonster(7));
            CollectionAssert.DoesNotContain(data.CompanionIds, 7);
        }

        [Test]
        public void CompanionSlotsAreLimited()
        {
            var data = new SaveData();
            data.Ranch.Add(new MonsterInstance { Id = 1, SpeciesId = "mouse" });
            data.Ranch.Add(new MonsterInstance { Id = 2, SpeciesId = "mouse" });
            Assert.IsTrue(data.ToggleCompanion(1));
            Assert.IsFalse(data.ToggleCompanion(2));
        }
    }
}
