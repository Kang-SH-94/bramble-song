// 역할: 마을 ↔ 서식지 ↔ 하루 넘기기 흐름을 끝에서 끝까지 돌려 보는 테스트, 첫 버전 건물 밸런스(성장 속도) 확인.
// 숫자를 바꿔 이 테스트가 깨지면 성장 속도가 기획(괴물 몇 마리로 게임 안 날짜 10~45일 안에 첫 버전 건물·악기를 다 갖춤)에서 벗어났다는 뜻이다.
using System.Collections.Generic;
using BrambleSong.Logic;
using NUnit.Framework;

namespace BrambleSong.Tests
{
    public class VillageFlowTests
    {
        private static MonsterInstance Make(int id, string species)
        {
            var spec = MonsterCatalog.Get(species);
            return new MonsterInstance { Id = id, SpeciesId = species, Hp = spec.BaseHp, Attack = spec.BaseAttack, Speed = spec.BaseSpeed };
        }

        /// <summary>하루 4번 나들이를 서식지 넷에 한 번씩 가서 덤불을 다 살핀 셈으로 재료를 모은다.</summary>
        private static void GatherWholeDay(SaveData save, IRandom random)
        {
            foreach (HabitatId h in new[] { HabitatId.Glade, HabitatId.Spring, HabitatId.Swamp, HabitatId.Cave })
            {
                int spots = HabitatCatalog.Get(h).Spots.Length;
                MaterialCost got;
                for (int i = 0; i < spots; i++) VillageRules.TryGather(save, h, i, random, out got);
            }
        }

        private static bool BuyNext(SaveData save)
        {
            // 싼 것부터: 목장 → 공방 → 부화장 → 북 → 하프 순으로 살 수 있는 것을 산다.
            foreach (var b in VillageRules.FirstVersionBuildings)
                if (save.LevelOf(b) < BuildingRules.MaxLevel && BuildingRules.Upgrade(save, b) == UpgradeResult.Done) return true;
            foreach (var i in VillageRules.CraftableInstruments)
                if (BuildingRules.CraftInstrument(save, i) == UpgradeResult.Done) return true;
            return false;
        }

        private static bool AllDone(SaveData save)
        {
            foreach (var b in VillageRules.FirstVersionBuildings) if (save.LevelOf(b) < BuildingRules.MaxLevel) return false;
            foreach (var i in VillageRules.CraftableInstruments) if (!save.OwnedInstruments.Contains(i)) return false;
            return true;
        }

        /// <summary>괴물 3마리(쥐, 여우, 곰)로 매일 재료를 다 모으면 첫 버전 건물·악기를 다 갖추는 날. 지금 숫자로는 약 23일(멜이 먼저 모자람).</summary>
        private const int SimulatedDailyExp = 55;

        /// <summary>
        /// 12-17: 목장이 멜 대신 재료를 내면서 모의 하루의 멜이 따로 필요해졌다. 테이밍 등급 보너스·의뢰·노래 자리·라비 판매로
        /// 하루에 버는 멜 정도(예전 목장 수입 쥐 2 + 여우 5 + 곰 6 ≈ 13~16과 비슷하게).
        /// </summary>
        private const int SimulatedDailyCoins = 15;

        /// <summary>
        /// 12-21 목장 일: 건물 2단계부터 부품이 든다. 하루 놀이(테이밍 두 번 + 덤불 몇 번 ≈ 노래 기운 12)로 목장이 일하고,
        /// 목장 창을 열어 부품을 모은다. 곰(나무 ★2)은 제재대, 쥐(엮기 ★1)는 엮기대, 여우는 먹이밭, 나중 거북(돌 ★2)은 돌 작업대.
        /// </summary>
        private const int SimulatedDailyEnergy = 12;

        private static void RanchWorkDay(SaveData save)
        {
            RanchWorkRules.EnsureStarters(save);
            RanchWorkRules.Build(save, StationKind.Weaver);
            RanchWorkRules.Build(save, StationKind.StoneBench);
            Put(save, StationKind.Saw, "bear"); Put(save, StationKind.Weaver, "mouse"); Put(save, StationKind.Garden, "fox"); Put(save, StationKind.StoneBench, "turtle");
            RanchWorkRules.GainEnergy(save, SimulatedDailyEnergy);
            RanchWorkRules.Run(save);
            RanchWorkRules.Collect(save);
        }

        private static void Put(SaveData save, StationKind k, string species)
        {
            var st = RanchWorkRules.StationOf(save, k);
            if (st == null || st.WorkerId != 0) return;
            foreach (var m in save.Ranch) if (m.SpeciesId == species) { RanchWorkRules.Assign(save, st, m.Id); return; }
        }

        private static int DaysToFinish(int seed)
        {
            var save = new SaveData();
            save.Ranch.Add(Make(1, "mouse"));
            save.Ranch.Add(Make(2, "fox"));
            save.Ranch.Add(Make(3, "bear"));
            save.NextMonsterId = 4;
            var random = new SeededRandom(seed);
            for (int day = 1; day <= 200; day++)
            {
                GatherWholeDay(save, random);
                // 12-17: 악기·악기 등급·동료 칸이 목동 레벨로 열린다. 이 모의 하루에는 테이밍이 없으므로
                // 보통 하루 경험치(흔한 라비 두 마리 + 의뢰 하나 정도)를 따로 더한다.
                ShepherdLevelRules.Gain(save, SimulatedDailyExp);
                // 12-17 재화 개편: 마을 벌이(의뢰·공연·이웃 선물)가 목동 레벨 배율을 받으니 모의 하루 멜도 같이 오른다.
                save.Coins += ShepherdLevelRules.ScaleIncome(SimulatedDailyCoins, ShepherdLevelRules.Level(save));
                // 12-17: 목장 재료(솜털·비늘·노래 결정)는 ★3·★4 라비가 만든다. 늪이 열릴 즈음 거북(★3, 비늘),
                // 중반에 드문 사슴(★4, 노래 결정)을 데려온 것으로 친다.
                if (day == 8) save.Ranch.Add(Make(save.NextMonsterId++, "turtle"));
                if (day == 14) save.Ranch.Add(Make(save.NextMonsterId++, "deer"));
                RanchWorkDay(save);
                while (BuyNext(save)) { }
                if (AllDone(save)) return day;
                DayFlow.EndDay(save, random);
            }
            return 999;
        }

        [Test]
        public void FirstVersionGrowthTakesTenToFortyFiveDays()
        {
            for (int seed = 1; seed <= 10; seed++)
            {
                int days = DaysToFinish(seed);
                Assert.That(days, Is.InRange(10, 45), "씨앗 " + seed + ": " + days + "일");
            }
        }

        [Test]
        public void FirstVersionNeedsNoFang()
        {
            // 송곳니는 사나운 괴물에게서만 나온다. 싸움 없이도 첫 버전 건물을 다 올릴 수 있어야 한다(전투 필수 아님).
            foreach (var b in VillageRules.FirstVersionBuildings)
                for (int lv = 1; lv <= BuildingRules.MaxLevel; lv++)
                    foreach (var m in BuildingRules.CostToReach(b, lv).Materials)
                        Assert.AreNotEqual(CraftMaterial.Fang, m.Kind, b + " " + lv);
            foreach (var i in VillageRules.CraftableInstruments)
                foreach (var m in BuildingRules.InstrumentCost(i).Materials)
                    Assert.AreNotEqual(CraftMaterial.Fang, m.Kind, i.ToString());
        }

        [Test]
        public void HigherLevelsCostMore()
        {
            foreach (var b in VillageRules.FirstVersionBuildings)
                for (int lv = 2; lv <= BuildingRules.MaxLevel; lv++)
                    Assert.Greater(BuildingRules.CostToReach(b, lv).Coins, BuildingRules.CostToReach(b, lv - 1).Coins, b + " " + lv);
        }

        [Test]
        public void HatchingNeverOverfillsRanch()
        {
            // 알도 자리를 차지하므로, 자는 동안 알이 깨도 목장 칸을 넘지 않는다.
            var save = new SaveData { Coins = 1000 };
            save.SetLevel(BuildingId.Nursery, 1);
            save.Ranch.Add(Make(1, "mouse"));
            save.Ranch.Add(Make(2, "mouse"));
            save.NextMonsterId = 3;
            int bred = 0;
            while (save.Ranch.Count < VillageRules.RanchCapacity(save) - 2) save.Ranch.Add(Make(50 + save.Ranch.Count, "mouse")); // 둥지(3개)보다 목장 칸이 먼저 차게
            int before = save.Ranch.Count;
            while (VillageRules.Breed(save, save.Ranch[0], save.Ranch[1]) == BreedCheck.Ok)
            {
                bred++;
                save.Ranch[0].LastBredDay = save.Ranch[1].LastBredDay = 0; // 하루 한 번 규칙은 따로 본다(LabiGrowthTests). 여기서는 칸만 센다
            }
            Assert.AreEqual(VillageRules.RanchCapacity(save) - before, bred);
            DayFlow.EndDay(save, new FixedRandom(0.9));
            Assert.AreEqual(VillageRules.RanchCapacity(save), save.Ranch.Count);
            Assert.AreEqual(BreedCheck.RanchFull, VillageRules.CheckBreed(save, save.Ranch[0], save.Ranch[1]));
        }

        [Test]
        public void SpotsRefillAfterSleeping()
        {
            var save = new SaveData();
            var r = new FixedRandom(0.1);
            MaterialCost got;
            Assert.IsTrue(VillageRules.TryGather(save, HabitatId.Glade, 0, r, out got));
            Assert.IsFalse(VillageRules.TryGather(save, HabitatId.Glade, 0, r, out got), "같은 날 같은 자리는 한 번");
            DayFlow.EndDay(save, r);
            Assert.IsTrue(VillageRules.TryGather(save, HabitatId.Glade, 0, r, out got), "자고 나면 다시 주울 수 있다");
        }

        [Test]
        public void SellingCompanionFreesSlot()
        {
            var save = new SaveData();
            save.Ranch.Add(Make(1, "fox"));
            Assert.IsTrue(save.ToggleCompanion(1));
            Assert.IsTrue(save.RemoveMonster(1));
            Assert.IsFalse(save.CompanionIds.Contains(1), "판 괴물이 동료 목록에 남으면 서식지에 유령 동료가 따라간다");
        }

        [Test]
        public void MigrateKeepsVillageProgress()
        {
            // 옛 저장(재료 줍기 기록이 없던 형식)을 옮겨도 건물 레벨·재료·멜이 그대로다.
            var save = new SaveData { Coins = 77, GatheredSpots = null };
            save.SetLevel(BuildingId.Workshop, 2);
            save.AddMaterial(CraftMaterial.Wood, 9);
            Assert.IsTrue(SaveMigrator.Migrate(save));
            Assert.AreEqual(2, save.LevelOf(BuildingId.Workshop));
            Assert.AreEqual(9, save.MaterialCount(CraftMaterial.Wood));
            Assert.AreEqual(77, save.Coins);
            Assert.IsNotNull(save.GatheredSpots);
        }
    }
}
