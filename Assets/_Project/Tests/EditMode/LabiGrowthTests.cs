// 역할: 암수, 새끼 자라기, 짝짓기 조건, 물려받기 한계(LabiGrowthRules)를 지키는 테스트.
using System.Linq;
using BrambleSong.Logic;
using NUnit.Framework;

namespace BrambleSong.Tests
{
    public class LabiGrowthTests
    {
        private static MonsterInstance Adult(int id, string species, LabiGender g = LabiGender.None)
        {
            var spec = MonsterCatalog.Get(species);
            return new MonsterInstance { Id = id, SpeciesId = species, Hp = spec.BaseHp, Attack = spec.BaseAttack, Speed = spec.BaseSpeed, Gender = g };
        }

        private static SaveData Nursery(params MonsterInstance[] labi)
        {
            var s = new SaveData { Coins = 100 };
            s.SetLevel(BuildingId.Nursery, 1);
            s.Ranch.AddRange(labi);
            s.NextMonsterId = 100;
            return s;
        }

        [Test]
        public void SecondOfAKindIsAlwaysTheOtherGender()
        {
            for (int seed = 0; seed < 40; seed++)
            {
                var random = new SeededRandom(seed);
                var s = new SaveData();
                var first = Adult(1, "fox");
                LabiGrowthRules.GiveGender(s, first, random);
                s.Ranch.Add(first);
                s.Ranch.Add(Adult(9, "mouse", first.Gender)); // 다른 종은 상관없다
                var second = Adult(2, "fox");
                LabiGrowthRules.GiveGender(s, second, random);
                Assert.AreNotEqual(LabiGender.None, first.Gender);
                Assert.AreEqual(LabiGrowthRules.Opposite(first.Gender), second.Gender, "씨앗 " + seed);
            }
        }

        [Test]
        public void ThirdOfAKindIsRandom()
        {
            var s = Nursery(Adult(1, "fox", LabiGender.Male), Adult(2, "fox", LabiGender.Female));
            var a = Adult(3, "fox");
            var b = Adult(4, "fox");
            LabiGrowthRules.GiveGender(s, a, new FixedRandom(0.1));
            LabiGrowthRules.GiveGender(s, b, new FixedRandom(0.9));
            Assert.AreEqual(LabiGender.Male, a.Gender);
            Assert.AreEqual(LabiGender.Female, b.Gender);
        }

        [Test]
        public void OldSaveGetsMatchingPairsAndOnlyAdults()
        {
            var s = Nursery(Adult(4, "fox"), Adult(6, "fox"), Adult(8, "mouse"), Adult(10, "mouse"), Adult(12, "mouse"));
            SaveMigrator.Migrate(s);
            foreach (var kind in s.Ranch.GroupBy(m => m.SpeciesId))
            {
                Assert.IsTrue(kind.Any(m => m.Gender == LabiGender.Male), kind.Key);
                Assert.IsTrue(kind.Any(m => m.Gender == LabiGender.Female), kind.Key);
            }
            Assert.IsFalse(s.Ranch.Any(LabiGrowthRules.IsKid));
            var before = s.Ranch.Select(m => m.Gender).ToArray();
            SaveMigrator.Migrate(s);
            CollectionAssert.AreEqual(before, s.Ranch.Select(m => m.Gender).ToArray(), "다시 불러와도 성별이 바뀌면 안 된다");
        }

        [Test]
        public void LegendsAndTrailBossesNeverPair()
        {
            foreach (var spec in MonsterCatalog.All.Values.Where(x => x.IsLegend || x.IsTrailBoss))
            {
                var s = Nursery(Adult(1, spec.Id), Adult(2, spec.Id));
                SaveMigrator.Migrate(s);
                Assert.AreEqual(LabiGender.None, s.Ranch[0].Gender, spec.Id);
                Assert.AreEqual(BreedCheck.NeverPairs, VillageRules.Breed(s, s.Ranch[0], s.Ranch[1]), spec.Id);
            }
        }

        [Test]
        public void BreedingNeedsAdultsOfBothGendersOncePerDay()
        {
            var m = Adult(1, "fox", LabiGender.Male);
            var m2 = Adult(2, "fox", LabiGender.Male);
            var f = Adult(3, "fox", LabiGender.Female);
            var s = Nursery(m, m2, f);
            Assert.AreEqual(BreedCheck.SameGender, VillageRules.Breed(s, m, m2));
            f.GrowLeft = 1;
            Assert.AreEqual(BreedCheck.StillKid, VillageRules.Breed(s, m, f));
            f.GrowLeft = 0;
            Assert.AreEqual(BreedCheck.Ok, VillageRules.Breed(s, m, f));
            Assert.AreEqual(BreedCheck.RestingToday, VillageRules.Breed(s, m2, f), "암컷이 오늘 이미 알을 품었다");
            Assert.AreEqual(1, s.Eggs.Count);
            Assert.AreEqual(100 - RanchRules.BreedCost, s.Coins, "안 된 짝짓기에 멜을 받으면 안 된다");
            DayFlow.EndDay(s, new SeededRandom(3));
            Assert.AreEqual(BreedCheck.Ok, VillageRules.Breed(s, m2, f), "다음 날은 다시 된다");
        }

        [TestCase(false, 3)]
        [TestCase(true, 2)]
        public void KidGrowsUpAfterNights(bool serenadeEveryDay, int nights)
        {
            var s = Nursery(Adult(1, "fox", LabiGender.Male), Adult(2, "fox", LabiGender.Female));
            VillageRules.Breed(s, s.Ranch[0], s.Ranch[1]);
            var born = DayFlow.EndDay(s, new SeededRandom(5));
            var kid = born.Hatched[0];
            Assert.AreEqual(0, born.GrownUp.Count);
            Assert.AreNotEqual(LabiGender.None, kid.Gender);
            for (int n = 1; n <= nights; n++)
            {
                Assert.IsTrue(LabiGrowthRules.IsKid(kid), n + "번째 밤 전");
                if (serenadeEveryDay) s.SerenadeDay = s.Day;
                var r = DayFlow.EndDay(s, new SeededRandom(n));
                Assert.AreEqual(n == nights ? 1 : 0, r.GrownUp.Count, "다 컸다는 소식은 한 번만");
            }
            Assert.IsFalse(LabiGrowthRules.IsKid(kid));
        }

        [Test]
        public void KidRestsFromWorkButBringsMaterials()
        {
            var kid = Adult(1, "mouse", LabiGender.Male);
            kid.GrowLeft = LabiGrowthRules.GrowNights;
            var s = Nursery(kid);
            s.CompanionSlots = 3;
            s.SetLevel(BuildingId.Stage, 1);
            RanchWorkRules.EnsureStarters(s);
            Assert.IsFalse(s.ToggleCompanion(1));
            CompanionJoinRules.Join(s, 1);
            Assert.AreEqual(0, s.CompanionIds.Count);
            Assert.AreEqual(SeatResult.StillKid, BandRules.Seat(s, 0, 1));
            Assert.AreEqual(0, StageGuideRules.FillEmpty(s, BandSongId.Village));
            foreach (var st in s.RanchStations) Assert.IsFalse(RanchWorkRules.Assign(s, st, 1));
            Assert.Greater(DayFlow.EndDay(s, new SeededRandom(1)).Gifts.Count, 0, "새끼도 아침 재료는 가져온다");
            kid.GrowLeft = 0;
            Assert.IsTrue(s.ToggleCompanion(1));
        }

        [Test]
        public void RaisedParentsGiveStrongerKidsButNotForever()
        {
            var random = new SeededRandom(11);
            foreach (var spec in MonsterCatalog.All.Values.Where(x => LabiGrowthRules.CanPair(x.Id)))
            {
                var a = Adult(1, spec.Id);
                var b = Adult(2, spec.Id);
                int limit = LimitOf(spec.BaseHp);
                for (int generation = 0; generation < 12; generation++)
                {
                    a.GainExp(4000, random);
                    b.GainExp(4000, random);
                    int coins = 100;
                    var egg = RanchRules.Breed(a, b, ref coins);
                    Assert.Greater(egg.Hp, spec.BaseHp, spec.Id + " 잘 키운 부모의 새끼는 더 튼튼하다");
                    a = RanchRules.Hatch(3, egg, random);
                    b = RanchRules.Hatch(4, egg, random);
                    Assert.LessOrEqual(a.Hp, limit, spec.Id + " " + generation + "대");
                    Assert.LessOrEqual(a.Attack, LimitOf(spec.BaseAttack), spec.Id);
                    Assert.LessOrEqual(a.Speed, LimitOf(spec.BaseSpeed), spec.Id);
                }
            }
        }

        // 태어날 때 가장 클 수 있는 값: 기본값 × 1.1 × 루미 1.2 + 물려받는 몫의 한계(반올림 여유 1).
        private static int LimitOf(int speciesBase)
        {
            return (int)System.Math.Ceiling(speciesBase * 1.32 + System.Math.Max(1, speciesBase * LabiGrowthRules.InheritCap)) + 1;
        }

        [Test]
        public void NestsHoldThreeEggsWhereverTheyComeFrom()
        {
            var s = Nursery(Adult(1, "fox", LabiGender.Male), Adult(2, "fox", LabiGender.Female));
            s.SetLevel(BuildingId.Ranch, 3);
            for (int i = 0; i < LabiGrowthRules.MaxEggs; i++) s.Eggs.Add(new EggData { SpeciesId = "mouse" });
            Assert.IsTrue(VillageRules.HasRanchRoom(s), "목장 칸은 남아 있다");
            Assert.AreEqual(BreedCheck.NestsFull, VillageRules.Breed(s, s.Ranch[0], s.Ranch[1]));
            for (int seed = 0; seed < 30; seed++)
            {
                BandModifiers.RollGoldenEgg(s, s.Ranch, ~0, BandRank.S, new SeededRandom(seed));
                Assert.IsNull(GateRules.Open(s, HabitatId.Glade, seed, GateKind.HighNest, new SeededRandom(seed)).EggSpecies);
            }
            Assert.AreEqual(LabiGrowthRules.MaxEggs, s.Eggs.Count);
        }

        [Test]
        public void OldEggWithFullParentStatsIsCappedWhenHatched()
        {
            // 옛 규칙으로 품은 알에는 부모 능력치가 그대로 적혀 있다.
            var spec = MonsterCatalog.Get("fox");
            var baby = RanchRules.Hatch(1, new EggData { SpeciesId = "fox", Hp = 90, Attack = 40, Speed = 30 }, new FixedRandom(0.99, 0.5, 0.5, 0.5));
            Assert.AreEqual(spec.BaseHp + (int)System.Math.Round(spec.BaseHp * LabiGrowthRules.InheritCap), baby.Hp);
        }

        [Test]
        public void FullRanchNeverSendsAwayAKid()
        {
            var kid = Adult(1, "mouse");
            kid.GrowLeft = 2;
            var s = Nursery(kid, Adult(2, "mouse"));
            s.Ranch[1].Level = 9;
            Assert.AreEqual(2, RanchSwapRules.Candidate(s, MonsterCatalog.Get("bear"), false));
        }
    }
}
