// 역할: 마을 건물 효과 연결 규칙 테스트(목장 자리, 부화장 번식, 짓기·만들기 미리 보기, 박자 판정, 재료 자리).
using BrambleSong.Logic;
using NUnit.Framework;

namespace BrambleSong.Tests
{
    public class VillageRulesTests
    {
        private static MonsterInstance Mouse(int id)
        {
            return new MonsterInstance { Id = id, SpeciesId = "mouse", Hp = 8, Attack = 1, Speed = 4 };
        }

        [Test]
        public void RanchRoomCountsEggs()
        {
            var s = new SaveData();
            // 1레벨 목장 칸 수 - 1마리 + 알 1개 = 가득(칸 수는 12-21에 6 → 8, BuildingRules.RanchCapacity).
            for (int i = 0; i < BuildingRules.RanchCapacity(1) - 1; i++) s.Ranch.Add(Mouse(i + 1));
            Assert.IsTrue(VillageRules.HasRanchRoom(s));
            s.Eggs.Add(new EggData { SpeciesId = "mouse" });
            Assert.IsFalse(VillageRules.HasRanchRoom(s), "칸 수 - 1마리 + 알 1개 = 1레벨 목장 가득");
            s.SetLevel(BuildingId.Ranch, 2);
            Assert.IsTrue(VillageRules.HasRanchRoom(s));
        }

        [Test]
        public void BreedingNeedsNurseryAndRoom()
        {
            var s = new SaveData { Coins = 100 };
            var a = Mouse(1);
            var b = Mouse(2);
            s.Ranch.Add(a);
            s.Ranch.Add(b);
            Assert.AreEqual(BreedCheck.NoNursery, VillageRules.Breed(s, a, b));
            Assert.AreEqual(100, s.Coins);

            s.SetLevel(BuildingId.Nursery, 1);
            Assert.AreEqual(BreedCheck.Ok, VillageRules.Breed(s, a, b));
            Assert.AreEqual(100 - RanchRules.BreedCost, s.Coins);
            Assert.AreEqual(1, s.Eggs.Count);

            // 목장 칸 수만큼 채운다(라비 + 알 1개). 칸 수는 BuildingRules.RanchCapacity(1).
            while (s.Ranch.Count + s.Eggs.Count < BuildingRules.RanchCapacity(1)) s.Ranch.Add(Mouse(10 + s.Ranch.Count));
            a.LastBredDay = b.LastBredDay = 0; // 다음 날이 된 셈: 쉬는 까닭이 아니라 칸 까닭을 본다
            Assert.AreEqual(BreedCheck.RanchFull, VillageRules.CheckBreed(s, a, b), "칸이 가득");
        }

        [Test]
        public void BreedingRejectsWrongPairAndNoCoins()
        {
            var s = new SaveData { Coins = 100 };
            s.SetLevel(BuildingId.Nursery, 1);
            var a = Mouse(1);
            var fox = new MonsterInstance { Id = 2, SpeciesId = "fox" };
            Assert.AreEqual(BreedCheck.NotAPair, VillageRules.CheckBreed(s, a, fox));
            Assert.AreEqual(BreedCheck.NotAPair, VillageRules.CheckBreed(s, a, a));
            Assert.AreEqual(BreedCheck.NotAPair, VillageRules.CheckBreed(s, a, null));
            s.Coins = RanchRules.BreedCost - 1;
            Assert.AreEqual(BreedCheck.NotEnoughCoins, VillageRules.CheckBreed(s, a, Mouse(3)));
        }

        [Test]
        public void CheckUpgradeMatchesUpgradeAndChargesNothing()
        {
            var s = new SaveData { Coins = 0 };
            Assert.AreEqual(UpgradeResult.NotEnoughCoins, VillageRules.CheckUpgrade(s, BuildingId.Workshop));
            s.Coins = 1000;
            Assert.AreEqual(UpgradeResult.NotEnoughMaterials, VillageRules.CheckUpgrade(s, BuildingId.Workshop));
            for (int i = 0; i < 5; i++) s.AddMaterial((CraftMaterial)i, 50);
            Assert.AreEqual(UpgradeResult.Done, VillageRules.CheckUpgrade(s, BuildingId.Workshop));
            Assert.AreEqual(1000, s.Coins, "미리 보기는 값을 빼지 않는다");
            Assert.AreEqual(UpgradeResult.Done, BuildingRules.Upgrade(s, BuildingId.Workshop));

            s.SetLevel(BuildingId.Ranch, BuildingRules.MaxLevel);
            Assert.AreEqual(UpgradeResult.MaxLevel, VillageRules.CheckUpgrade(s, BuildingId.Ranch));
        }

        [Test]
        public void CheckCraftMatchesCraft()
        {
            var s = new SaveData { Coins = 1000 };
            for (int i = 0; i < 5; i++) s.AddMaterial((CraftMaterial)i, 50);
            Assert.AreEqual(UpgradeResult.NeedsWorkshop, VillageRules.CheckCraft(s, Instrument.Harp));
            s.SetLevel(BuildingId.Workshop, 1);
            // 12-17 사용자 결정: 악기는 공방 단계로 연다(12-25부터 하프 1, 북 2).
            Assert.AreEqual(UpgradeResult.Done, VillageRules.CheckCraft(s, Instrument.Harp));
            Assert.AreEqual(UpgradeResult.NeedsWorkshop, VillageRules.CheckCraft(s, Instrument.Drum));
            Assert.AreEqual(UpgradeResult.AlreadyOwned, VillageRules.CheckCraft(s, Instrument.Flute));
            Assert.AreEqual(UpgradeResult.Done, BuildingRules.CraftInstrument(s, Instrument.Harp));
            Assert.AreEqual(UpgradeResult.AlreadyOwned, VillageRules.CheckCraft(s, Instrument.Harp));
        }

        [Test]
        public void SpotIsGatheredOncePerDay()
        {
            var s = new SaveData { Day = 3 };
            var got = VillageRules.GatherSpot(s, HabitatId.Glade, 0, new FixedRandom(0.0, 0.0));
            Assert.Greater(got.Amount, 0);
            Assert.AreEqual(got.Amount, s.MaterialCount(got.Kind));
            Assert.IsTrue(VillageRules.IsSpotGathered(s, HabitatId.Glade, 0));
            Assert.IsFalse(VillageRules.IsSpotGathered(s, HabitatId.Glade, 1));
            Assert.IsFalse(VillageRules.IsSpotGathered(s, HabitatId.Spring, 0), "다른 서식지의 같은 번호 자리는 따로");

            Assert.AreEqual(0, VillageRules.GatherSpot(s, HabitatId.Glade, 0, new FixedRandom(0.0)).Amount);
            Assert.AreEqual(got.Amount, s.MaterialCount(got.Kind), "두 번 줍지 못한다");

            MaterialCost again;
            Assert.IsFalse(VillageRules.TryGather(s, HabitatId.Glade, 0, new FixedRandom(0.0), out again));

            s.Day = 4;
            Assert.IsFalse(VillageRules.IsSpotGathered(s, HabitatId.Glade, 0), "다음 날은 다시 찬다");
            Assert.Greater(VillageRules.GatherSpot(s, HabitatId.Glade, 0, new FixedRandom(0.0)).Amount, 0);
        }

        [Test]
        public void MigrateFillsMissingGatheredSpots()
        {
            var s = new SaveData { GatheredSpots = null };
            Assert.IsTrue(SaveMigrator.Migrate(s));
            Assert.IsNotNull(s.GatheredSpots);
        }

        [Test]
        public void EveryFavoriteAreaOpensAtSomeRanchLevel()
        {
            Assert.AreEqual(1, VillageRules.RanchLevelFor(RanchArea.Hay));
            Assert.AreEqual(2, VillageRules.RanchLevelFor(RanchArea.Water));
            Assert.AreEqual(3, VillageRules.RanchLevelFor(RanchArea.Rocks));
            // 괴물이 좋아하는 구역은 모두 목장을 올리면 열려야 한다(영영 기분 좋을 수 없는 괴물이 없게).
            foreach (var spec in MonsterCatalog.All.Values)
                if (spec.FavoriteArea != RanchArea.None)
                    Assert.Greater(VillageRules.RanchLevelFor(spec.FavoriteArea), 0, spec.Id);
        }

        [Test]
        public void FirstVersionShowsThreeBuildings()
        {
            CollectionAssert.AreEqual(new[] { BuildingId.Ranch, BuildingId.Workshop, BuildingId.Nursery }, VillageRules.FirstVersionBuildings);
        }

        [Test]
        public void StoneComesFromSpringAndCave()
        {
            // 테스트 지적(북에 쓸 돌이 안 나온다): 건물 창이 알려 주는 "어디서 나오는지"가 실제 줍기 규칙과 같아야 한다.
            CollectionAssert.AreEquivalent(new[] { HabitatId.Spring, HabitatId.Cave }, BuildingRules.HabitatsWith(CraftMaterial.Stone));
            // 건물·악기에 드는 재료는 송곳니와 목장 재료 말고 모두 어느 서식지에서든 나와야 한다(구할 길 없는 재료가 없게).
            // 목장 재료(솜털·비늘·노래 결정)는 서식지에서 안 나오고 목장 라비가 만든다(RanchProduceTests.MinGradeMatchesTable).
            foreach (CraftMaterial m in System.Enum.GetValues(typeof(CraftMaterial)))
                if (m != CraftMaterial.Fang && !CraftMaterials.IsRanchOnly(m)) Assert.Greater(BuildingRules.HabitatsWith(m).Length, 0, m.ToString());
                else if (CraftMaterials.IsRanchOnly(m)) Assert.AreEqual(0, BuildingRules.HabitatsWith(m).Length, m.ToString());
            Assert.AreEqual(0, BuildingRules.HabitatsWith(CraftMaterial.Fang).Length);
        }

        [Test]
        public void ExitWarnsOnceWhenRanchIsFull()
        {
            var save = new SaveData();
            Assert.IsFalse(VillageRules.ExitNeedsRanchWarning(save, false), "자리가 있으면 경고하지 않는다");
            while (VillageRules.HasRanchRoom(save)) save.Eggs.Add(new EggData());
            Assert.IsTrue(VillageRules.ExitNeedsRanchWarning(save, false), "가득 차면 경고한다");
            Assert.IsFalse(VillageRules.ExitNeedsRanchWarning(save, true), "한 번 경고한 뒤에는 그대로 나간다");
        }
    }
}
