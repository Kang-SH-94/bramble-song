// 역할: 목장 일(RanchWorkRules·WorkAptitudeRules) 테스트. 작업대 짓기·맡기기·노래 기운·부품 만들기·배고픔을 본다.
using System.Collections.Generic;
using BrambleSong.Logic;
using NUnit.Framework;

namespace BrambleSong.Tests
{
    public class RanchWorkTests
    {
        private static SaveData Ranch(int level, params MonsterInstance[] labi)
        {
            var s = new SaveData();
            s.SetLevel(BuildingId.Ranch, level);
            foreach (var m in labi) s.Ranch.Add(m);
            RanchWorkRules.EnsureStarters(s);
            return s;
        }

        /// <summary>작업대가 쓸 수 있게 창고 남김(ReserveOf)만큼 더 넣는다.</summary>
        private static void Give(SaveData s, CraftMaterial m, int n) { s.AddMaterial(m, n + RanchWorkRules.ReserveOf(s, m)); }

        private static MonsterInstance M(int id, string species) { return new MonsterInstance { Id = id, SpeciesId = species, Hp = 8, Attack = 1, Speed = 4 }; }

        [Test]
        public void EverySpeciesCanDoSomeWork()
        {
            foreach (var kv in MonsterCatalog.All)
            {
                var a = WorkAptitudeRules.Of(kv.Key);
                Assert.IsTrue(a.Length >= 1 && a.Length <= 2, kv.Key);
                foreach (var w in a) Assert.IsTrue(w.Kind != WorkKind.None && w.Stars >= 1 && w.Stars <= WorkAptitudeRules.MaxStars, kv.Key);
            }
        }

        [Test]
        public void HigherGradeNeverWorksWorseThanTableRule()
        {
            // 등급이 높을수록 적성이 높다: ★ 합이 ★1~2 1~2, ★3 2, ★4 3, ★5 3~4, ★6 5.
            foreach (var kv in MonsterCatalog.All)
            {
                if (!WorkAptitudeRules.InTable(kv.Key)) continue;
                int sum = 0; foreach (var w in WorkAptitudeRules.Of(kv.Key)) sum += w.Stars;
                int g = kv.Value.Grade;
                int lo = g <= 2 ? 1 : g == 3 ? 2 : g == 4 ? 3 : g == 5 ? 3 : 5, hi = g == 5 ? 4 : g <= 2 ? 2 : lo;
                Assert.IsTrue(sum >= lo && sum <= hi, kv.Key + " 합 " + sum);
            }
        }

        [Test]
        public void RanchGivesStarterStationsOnce()
        {
            var s = Ranch(1);
            Assert.AreEqual(2, s.RanchStations.Count);
            Assert.IsNotNull(RanchWorkRules.StationOf(s, StationKind.Saw));
            Assert.IsNotNull(RanchWorkRules.StationOf(s, StationKind.Garden));
            Assert.IsFalse(RanchWorkRules.EnsureStarters(s), "두 번 주지 않는다");
            var none = new SaveData(); none.SetLevel(BuildingId.Ranch, 0);
            Assert.IsFalse(RanchWorkRules.EnsureStarters(none), "목장이 없으면 주지 않는다");
        }

        [Test]
        public void BuildNeedsLevelSlotAndMaterials()
        {
            var s = Ranch(1);
            Assert.AreEqual(RanchWorkRules.BuildResult.RanchTooLow, RanchWorkRules.CanBuild(s, StationKind.StoneBench));
            Assert.AreEqual(RanchWorkRules.BuildResult.CantAfford, RanchWorkRules.CanBuild(s, StationKind.Weaver));
            s.AddMaterial(CraftMaterial.Wood, 20); s.AddMaterial(CraftMaterial.Reed, 10);
            Assert.AreEqual(RanchWorkRules.BuildResult.Ok, RanchWorkRules.Build(s, StationKind.Weaver));
            Assert.AreEqual(14, s.MaterialCount(CraftMaterial.Wood));
            Assert.AreEqual(RanchWorkRules.BuildResult.AlreadyBuilt, RanchWorkRules.CanBuild(s, StationKind.Weaver));
            Assert.AreEqual(RanchWorkRules.BuildResult.NoSlot, RanchWorkRules.CanBuild(s, StationKind.CarryPost), "1단계는 3자리");
            var slots = new HashSet<int>(); foreach (var st in s.RanchStations) Assert.IsTrue(slots.Add(st.Slot), "자리가 겹치지 않는다");
        }

        [Test]
        public void OnlyFittingLabiCanWorkAndOnlyOneStation()
        {
            var s = Ranch(1, M(1, "squirrel"), M(2, "snail"));
            var saw = RanchWorkRules.StationOf(s, StationKind.Saw); var garden = RanchWorkRules.StationOf(s, StationKind.Garden);
            Assert.IsFalse(RanchWorkRules.Assign(s, saw, 2), "달팽이는 나무 다듬기를 못 한다");
            Assert.IsTrue(RanchWorkRules.Assign(s, saw, 1));
            Assert.IsTrue(RanchWorkRules.Assign(s, garden, 2));
            Assert.AreEqual(1, RanchWorkRules.StarsFor("squirrel", StationKind.Garden), "먹이밭은 누구나 ★1");
            s.Ranch.Add(M(3, "hedgehog"));
            Assert.IsTrue(RanchWorkRules.Assign(s, saw, 3), "다른 라비로 바꿀 수 있다");
            Assert.AreEqual(3, saw.WorkerId);
            s.CompanionIds.Add(2); RanchWorkRules.DropMissingWorkers(s);
            Assert.AreEqual(0, garden.WorkerId, "동료로 데려간 라비는 작업대에서 빠진다");
        }

        [Test]
        public void EnergyIsCappedAndOnlyGainedByPlay()
        {
            var s = Ranch(1);
            Assert.AreEqual(RanchWorkRules.EnergyFromTame, RanchWorkRules.GainEnergy(s, RanchWorkRules.EnergyFromTame));
            RanchWorkRules.GainEnergy(s, 100);
            Assert.AreEqual(RanchWorkRules.EnergyCap, s.SongEnergy);
            Assert.AreEqual(3, RanchWorkRules.ConcertEnergy(0f)); Assert.AreEqual(6, RanchWorkRules.ConcertEnergy(1f));
        }

        [Test]
        public void EnergyMakesPartsFromMaterials()
        {
            var s = Ranch(1, M(1, "squirrel"));
            RanchWorkRules.Assign(s, RanchWorkRules.StationOf(s, StationKind.Saw), 1);
            Give(s, CraftMaterial.Wood, 6);
            RanchWorkRules.GainEnergy(s, 10);
            int made = RanchWorkRules.Run(s);
            Assert.AreEqual(3, made, "나무 6개 → 판 3개(★1은 기운 2에 하나)");
            Assert.AreEqual(RanchWorkRules.ReserveOf(s, CraftMaterial.Wood), s.MaterialCount(CraftMaterial.Wood), "다음에 지을 것 몫은 남긴다");
            Assert.AreEqual(4, s.SongEnergy, "재료가 떨어지면 기운을 남긴다");
            Assert.AreEqual(3, RanchWorkRules.StationOf(s, StationKind.Saw).Stock, "나르기 라비가 없으면 작업대 옆에 쌓인다");
            Assert.AreEqual(3, RanchWorkRules.Collect(s));
            Assert.AreEqual(3, RanchWorkRules.PartCount(s, RanchPart.Plank));
        }

        [Test]
        public void HigherStarsWorkFasterAndSingerBoosts()
        {
            var s = Ranch(2, M(1, "bear"));     // 곰 = 나무 ★2
            RanchWorkRules.Assign(s, RanchWorkRules.StationOf(s, StationKind.Saw), 1);
            Give(s, CraftMaterial.Wood, 100);
            RanchWorkRules.GainEnergy(s, 2);
            Assert.AreEqual(2, RanchWorkRules.Run(s), "★2는 기운 1에 하나(★1의 두 배)");
            var t = Ranch(2, M(1, "squirrel"), M(2, "owl"));   // 부엉이 = 노래 ★2
            Give(t, CraftMaterial.Wood, 100); Give(t, CraftMaterial.Reed, 10);
            Assert.AreEqual(RanchWorkRules.BuildResult.Ok, RanchWorkRules.Build(t, StationKind.SongPerch));
            RanchWorkRules.Assign(t, RanchWorkRules.StationOf(t, StationKind.Saw), 1);
            RanchWorkRules.Assign(t, RanchWorkRules.StationOf(t, StationKind.SongPerch), 2);
            RanchWorkRules.GainEnergy(t, 4);
            Assert.AreEqual(3, RanchWorkRules.Run(t), "★1 + 노래 ★2 = 기운 4에 판 3(50% 빠름, 혼자면 2)");
        }

        [Test]
        public void FullStationStopsWithoutCarrierAndCarrierMovesParts()
        {
            var s = Ranch(1, M(1, "squirrel"), M(2, "fox"));
            RanchWorkRules.Assign(s, RanchWorkRules.StationOf(s, StationKind.Saw), 1);
            Give(s, CraftMaterial.Wood, 100);
            RanchWorkRules.GainEnergy(s, 30);
            RanchWorkRules.Run(s);
            Assert.AreEqual(RanchWorkRules.StockCapWithoutCarrier, RanchWorkRules.StationOf(s, StationKind.Saw).Stock);
            Assert.AreEqual(RanchWorkRules.EnergyCap - 10, s.SongEnergy, "가득 차면 멈추고 기운은 남는다");
            Assert.AreEqual(RanchWorkRules.BuildResult.Ok, RanchWorkRules.Build(s, StationKind.CarryPost));
            RanchWorkRules.Assign(s, RanchWorkRules.StationOf(s, StationKind.CarryPost), 2);
            RanchWorkRules.Run(s);
            Assert.AreEqual(0, s.SongEnergy);
            Assert.AreEqual((RanchWorkRules.EnergyCap - 10) / 2, RanchWorkRules.PartCount(s, RanchPart.Plank), "나르기 라비가 있으면 창고로 바로 간다");
        }

        [Test]
        public void HungryWorkerOnlyRestsToday()
        {
            var s = Ranch(1, M(1, "squirrel"), M(2, "snail"));
            RanchWorkRules.Assign(s, RanchWorkRules.StationOf(s, StationKind.Saw), 1);
            RanchWorkRules.Assign(s, RanchWorkRules.StationOf(s, StationKind.Garden), 2);
            RanchWorkRules.MorningFeed(s);
            Assert.AreEqual(1, s.RanchHungryIds.Count, "먹이가 없으면 제재대 라비만 배고프다(먹이밭 라비는 제 것을 먹음)");
            Assert.AreEqual(RanchWorkRules.StationState.Hungry, RanchWorkRules.StateOf(s, RanchWorkRules.StationOf(s, StationKind.Saw)));
            Assert.AreEqual(2, s.Ranch.Count, "배고파도 떠나지 않는다");
            RanchWorkRules.AddPart(s, RanchPart.LabiFood, 5);
            RanchWorkRules.MorningFeed(s);
            Assert.AreEqual(0, s.RanchHungryIds.Count, "다음 아침 먹으면 다시 일한다");
        }

        [Test]
        public void TunerUsesCrystalAndResoStone()
        {
            var s = Ranch(3, M(1, "turtle"));
            Give(s, CraftMaterial.Stone, 10); Give(s, CraftMaterial.SongCrystal, 3);
            Assert.AreEqual(RanchWorkRules.BuildResult.Ok, RanchWorkRules.Build(s, StationKind.Tuner));
            RanchWorkRules.Assign(s, RanchWorkRules.StationOf(s, StationKind.Tuner), 1);
            RanchWorkRules.AddPart(s, RanchPart.ResoStone, 1);
            RanchWorkRules.GainEnergy(s, 5);
            Assert.AreEqual(1, RanchWorkRules.Run(s), "공명돌이 하나라 한 번만");
            Assert.AreEqual(0, RanchWorkRules.PartCount(s, RanchPart.ResoStone));
        }

        [Test]
        public void OldSaveGetsEmptyRanchWorkFields()
        {
            var s = new SaveData { RanchParts = null, RanchStations = null, RanchHungryIds = null, SongEnergy = -3 };
            SaveMigrator.Migrate(s);
            Assert.IsNotNull(s.RanchParts); Assert.IsNotNull(s.RanchStations); Assert.IsNotNull(s.RanchHungryIds);
            Assert.AreEqual(0, s.SongEnergy);
        }
        [Test]
        public void SerenadeGivesEnergyAndRanchWorks()
        {
            var s = Ranch(1, M(1, "squirrel"));
            RanchWorkRules.Assign(s, RanchWorkRules.StationOf(s, StationKind.Saw), 1);
            Give(s, CraftMaterial.Wood, 10);
            if (!s.OwnedInstruments.Contains(Instrument.Flute)) s.OwnedInstruments.Add(Instrument.Flute);
            int listeners, ups;
            Assert.AreEqual(SerenadeResult.Played, SerenadeRules.Play(s, Instrument.Flute, new SeededRandom(1), out listeners, out ups));
            Assert.AreEqual(1, RanchWorkRules.StationOf(s, StationKind.Saw).Stock, "저녁 연주 기운 2로 판 하나");
        }

        [Test]
        public void MorningFeedsWorkersAfterDayEnds()
        {
            var s = Ranch(1, M(1, "squirrel"));
            RanchWorkRules.Assign(s, RanchWorkRules.StationOf(s, StationKind.Saw), 1);
            var report = DayFlow.EndDay(s, new SeededRandom(3));
            Assert.AreEqual(1, report.RanchHungry, "먹이가 없으면 아침에 배고프다");
            Assert.AreEqual(1, s.Ranch.Count, "배고파도 떠나지 않는다");
        }

        [Test]
        public void BuildingRanchPlacesStarters()
        {
            var s = new SaveData(); s.SetLevel(BuildingId.Ranch, 0); s.Coins = 999;
            for (int i = 0; i < CraftMaterials.Count; i++) s.AddMaterial((CraftMaterial)i, 99);
            BuildingRules.Upgrade(s, BuildingId.Ranch);
            Assert.AreEqual(2, s.RanchStations.Count, "목장을 지으면 바로 제재대·먹이밭");
        }
        [Test]
        public void GardenWorkerNeverStarvesSoFoodCanStartFromZero()
        {
            // 먹이 0개로 시작해도 먹이밭은 쉬지 않아야 한다(가상 테스트에서 30일 내내 부품 0이던 막힘).
            var s = Ranch(1, M(1, "snail"), M(2, "squirrel"));
            RanchWorkRules.Assign(s, RanchWorkRules.StationOf(s, StationKind.Garden), 1);
            RanchWorkRules.Assign(s, RanchWorkRules.StationOf(s, StationKind.Saw), 2);
            Give(s, CraftMaterial.Moss, 5); Give(s, CraftMaterial.Wood, 10);
            DayFlow.EndDay(s, new SeededRandom(3));
            Assert.IsFalse(RanchWorkRules.IsHungry(s, 1), "먹이밭 라비는 배고프지 않다");
            Assert.IsTrue(RanchWorkRules.IsHungry(s, 2));
            RanchWorkRules.GainEnergy(s, 10);
            RanchWorkRules.Run(s); RanchWorkRules.Collect(s);
            Assert.Greater(RanchWorkRules.PartCount(s, RanchPart.LabiFood), 0, "먹이가 생긴다");
            DayFlow.EndDay(s, new SeededRandom(4));
            Assert.IsFalse(RanchWorkRules.IsHungry(s, 2), "다음 아침엔 제재대 라비도 먹는다");
        }

        [Test]
        public void StationsKeepWhatTheNextBuildNeeds()
        {
            // 가상 테스트(12-21): 작업대가 나무·갈대를 다 먹어 공방 2 + 하프를 못 모았다.
            var s = Ranch(1, M(1, "squirrel"));
            s.SetLevel(BuildingId.Workshop, 1);
            RanchWorkRules.Assign(s, RanchWorkRules.StationOf(s, StationKind.Saw), 1);
            int keep = RanchWorkRules.ReserveOf(s, CraftMaterial.Wood);
            Assert.GreaterOrEqual(keep, BuildingRules.CostToReach(BuildingId.Workshop, 2).Materials[0].Amount);
            s.AddMaterial(CraftMaterial.Wood, keep);
            RanchWorkRules.GainEnergy(s, 10);
            Assert.AreEqual(0, RanchWorkRules.Run(s), "남김만 있으면 쓰지 않는다");
            Assert.AreEqual(10, s.SongEnergy, "기운도 그대로");
        }

        [Test]
        public void StationRestsWhenWarehouseHasEnoughOfItsPart()
        {
            // 가상 테스트(12-21): 공명돌을 148개 만들고 5개만 썼다. 창고가 가득한 부품의 작업대는 쉬고 기운을 남긴다.
            var s = Ranch(1, M(1, "squirrel"), M(2, "fox"));
            RanchWorkRules.Assign(s, RanchWorkRules.StationOf(s, StationKind.Saw), 1);
            Give(s, CraftMaterial.Wood, 200);
            Assert.AreEqual(RanchWorkRules.BuildResult.Ok, RanchWorkRules.Build(s, StationKind.CarryPost));
            RanchWorkRules.Assign(s, RanchWorkRules.StationOf(s, StationKind.CarryPost), 2);
            RanchWorkRules.AddPart(s, RanchPart.Plank, RanchWorkRules.PartStockCap - 1);
            RanchWorkRules.GainEnergy(s, 30);
            RanchWorkRules.Run(s);
            Assert.AreEqual(RanchWorkRules.PartStockCap, RanchWorkRules.PartCount(s, RanchPart.Plank), "가득 차면 더 만들지 않는다");
            Assert.AreEqual(RanchWorkRules.StationState.Full, RanchWorkRules.StateOf(s, RanchWorkRules.StationOf(s, StationKind.Saw)));
            Assert.AreEqual(RanchWorkRules.EnergyCap - 2, s.SongEnergy, "남은 기운은 버리지 않는다");
        }

        [Test]
        public void EveryLevelSaysHowToGetMoreStations()
        {
            // 자리가 다 찼을 때 "목장을 몇 레벨로 올리면" 안내가 실제로 자리가 느는 단계를 말해야 한다.
            for (int lv = 1; lv <= BuildingRules.MaxLevel; lv++)
            {
                int next = RanchWorkRules.NextSlotLevel(lv);
                if (next == 0) { Assert.AreEqual(RanchWorkRules.SlotsFor(lv), RanchWorkRules.SlotsFor(BuildingRules.MaxLevel)); continue; }
                Assert.Greater(next, lv);
                Assert.Greater(RanchWorkRules.SlotsFor(next), RanchWorkRules.SlotsFor(lv));
            }
            Assert.AreEqual(2, RanchWorkRules.NextSlotLevel(1));
        }

        [Test]
        public void FreeSlotAlwaysHasSomethingToBuild()
        {
            // "1개 더 지을 수 있어요"라고 적고 아래에 지을 것이 하나도 없으면 안 된다.
            for (int lv = 1; lv <= BuildingRules.MaxLevel; lv++)
            {
                var s = Ranch(lv);
                for (int m = 0; m < CraftMaterials.Count; m++) s.AddMaterial((CraftMaterial)m, 500);
                while (s.RanchStations.Count < RanchWorkRules.SlotsFor(lv))
                {
                    bool built = false;
                    foreach (var r in RanchWorkRules.AllRecipes)
                        if (RanchWorkRules.Build(s, r.Kind) == RanchWorkRules.BuildResult.Ok) { built = true; break; }
                    Assert.IsTrue(built, "목장 " + lv + "레벨: 빈 자리가 있는데 지을 것이 없다");
                }
            }
        }

        [Test]
        public void EveryPartHasItsOwnPicture()
        {
            // 부품 그림이 없으면 건물 값 칸과 일 맡기기 탭이 빈칸으로 나온다(그림 키는 VillageGui.PartIcon과 같은 이름).
            string path = System.IO.Path.Combine(System.IO.Path.GetDirectoryName(StringsFileTests.FindStringsFile()), "../../Art/Source/Shared/icons_hud.txt");
            string art = System.IO.File.ReadAllText(path);
            foreach (RanchPart p in System.Enum.GetValues(typeof(RanchPart)))
                StringAssert.Contains("sprite icon.part." + p.ToString().ToLowerInvariant() + "\n", art.Replace("\r", ""));
            StringAssert.Contains("sprite icon.work.carry", art);
            StringAssert.Contains("sprite icon.work.song", art);
        }
    }
}
