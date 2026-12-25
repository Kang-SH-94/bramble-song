// 역할: 목동 레벨 규칙 테스트 (경험치 표, 레벨 계산, 옛 저장 어림, 악기·동료 칸 잠금).
using System.Collections.Generic;
using BrambleSong.Logic;
using NUnit.Framework;

namespace BrambleSong.Tests
{
    public class ShepherdLevelRulesTests
    {
        [Test]
        public void LevelCurveGrows()
        {
            Assert.AreEqual(1, ShepherdLevelRules.LevelOfExp(0));
            Assert.AreEqual(1, ShepherdLevelRules.LevelOfExp(39));
            Assert.AreEqual(2, ShepherdLevelRules.LevelOfExp(40));
            // 12-17 재화 개편: Lv2까지 40(튜토리얼 그대로), 그 뒤 100+70씩 → Lv3 = 40+170.
            Assert.AreEqual(2, ShepherdLevelRules.LevelOfExp(209));
            Assert.AreEqual(3, ShepherdLevelRules.LevelOfExp(210));
            Assert.AreEqual(20, ShepherdLevelRules.MaxLevel);
            Assert.AreEqual(ShepherdLevelRules.MaxLevel, ShepherdLevelRules.LevelOfExp(int.MaxValue / 2));
            for (int l = 1; l < ShepherdLevelRules.MaxLevel - 1; l++)
                Assert.Greater(ShepherdLevelRules.ExpToNext(l + 1), ShepherdLevelRules.ExpToNext(l));
        }

        [Test]
        public void GainReportsLevelUpsAndCaps()
        {
            var save = new SaveData { ShepherdVersion = 1 };
            Assert.AreEqual(0, ShepherdLevelRules.Gain(save, 39));
            Assert.AreEqual(1, ShepherdLevelRules.Gain(save, 1));
            ShepherdLevelRules.Gain(save, 1000000);
            Assert.AreEqual(ShepherdLevelRules.TotalFor(ShepherdLevelRules.MaxLevel), save.ShepherdExp);
            Assert.AreEqual(0, ShepherdLevelRules.Gain(save, -5));
        }

        [Test]
        public void TameExpUsesStarsAndFirstFriendBonus()
        {
            Assert.AreEqual(20, ShepherdLevelRules.TameExp(2, false));
            Assert.AreEqual(40, ShepherdLevelRules.TameExp(2, true));
            Assert.AreEqual(10, ShepherdLevelRules.TameExp(0, false));
            // 등급 표(12-17): ★1 10, ★2 20, ★3 35, ★4 55, ★5 80, ★6 120.
            Assert.AreEqual(35, ShepherdLevelRules.TameExp(3, false));
            Assert.AreEqual(80, ShepherdLevelRules.TameExp(5, false));
            Assert.AreEqual(240, ShepherdLevelRules.TameExp(6, true));
            Assert.AreEqual(120, ShepherdLevelRules.TameExp(9, false), "표 밖 등급은 끝값");
        }

        [Test]
        public void HundredSpeciesFitTheCurve()
        {
            // 104종(★1 22, ★2 24, ★3 22, ★4 16, ★5 12, ★6 8)을 처음 친구로 만든 경험치가
            // Lv20 누적의 절반~3/4쯤이어야 한다: 도감만 채워도 끝까지 가지는 않고, 공연·의뢰·보스도 할 이유가 남는다.
            int[] counts = { 22, 24, 22, 16, 12, 8 };
            int sum = 0;
            for (int g = 1; g <= 6; g++) sum += counts[g - 1] * ShepherdLevelRules.TameExp(g, true);
            int total = ShepherdLevelRules.TotalFor(ShepherdLevelRules.MaxLevel);
            Assert.That(sum, Is.InRange(total / 2, total * 3 / 4), sum + " / " + total);
        }

        [Test]
        public void RegionLevelsMatchTable()
        {
            // 지금 있는 네 서식지의 열림 레벨은 표와 같고, 지역 레벨은 오름차순이며 최고 레벨 안이다.
            Assert.AreEqual(1, ShepherdLevelRules.RegionLevels[(int)HabitatId.Glade]);
            Assert.AreEqual(ShepherdLevelRules.LevelFor(LevelUnlock.Spring), ShepherdLevelRules.RegionLevels[(int)HabitatId.Spring]);
            Assert.AreEqual(ShepherdLevelRules.LevelFor(LevelUnlock.Swamp), ShepherdLevelRules.RegionLevels[(int)HabitatId.Swamp]);
            Assert.AreEqual(ShepherdLevelRules.LevelFor(LevelUnlock.Cave), ShepherdLevelRules.RegionLevels[(int)HabitatId.Cave]);
            Assert.AreEqual(8, ShepherdLevelRules.RegionLevels.Length);
            for (int i = 1; i < ShepherdLevelRules.RegionLevels.Length; i++)
                Assert.Greater(ShepherdLevelRules.RegionLevels[i], ShepherdLevelRules.RegionLevels[i - 1]);
            Assert.LessOrEqual(ShepherdLevelRules.RegionLevels[7], ShepherdLevelRules.MaxLevel);
            // 등급 추천 레벨은 그 등급이 처음 나오는 지역 레벨과 맞는다(★6은 6번째 지역).
            Assert.AreEqual(ShepherdLevelRules.RegionLevels[5], ShepherdLevelRules.RecommendedLevel(6));
            Assert.AreEqual(ShepherdLevelRules.RegionLevels[3], ShepherdLevelRules.RecommendedLevel(5));
        }

        [Test]
        public void IncomeScalesWithLevel()
        {
            Assert.AreEqual(20, ShepherdLevelRules.ScaleIncome(20, 1));
            Assert.AreEqual(40, ShepherdLevelRules.ScaleIncome(20, 11));
            Assert.AreEqual(0, ShepherdLevelRules.ScaleIncome(0, 15));
            Assert.Greater(ShepherdLevelRules.ScaleIncome(20, 20), ShepherdLevelRules.ScaleIncome(20, 19));
        }

        [Test]
        public void TutorialCostsStayCheap()
        {
            // 사용자(12-17): 튜토리얼에 필요한 것은 빨리 열어도 된다 → 목장 1·공방 1·첫 악기는 예전 값.
            // 12-25 첫 악기가 북에서 하프로 바뀜(하프 먼저) → 예전 북 값 10멜을 하프가 이어받는다.
            Assert.AreEqual(20, BuildingRules.CostToReach(BuildingId.Ranch, 1).Coins);
            Assert.AreEqual(15, BuildingRules.CostToReach(BuildingId.Workshop, 1).Coins);
            Assert.AreEqual(10, BuildingRules.InstrumentCost(Instrument.Harp).Coins);
            Assert.AreEqual(40, ShepherdLevelRules.ExpToNext(1));
        }

        [Test]
        public void TableIsSortedAndUnlocksBetweenListsNewOnes()
        {
            var t = ShepherdLevelRules.Table;
            for (int i = 1; i < t.Length; i++) Assert.GreaterOrEqual(t[i].Level, t[i - 1].Level);
            var list = new List<LevelUnlock>();
            ShepherdLevelRules.UnlocksBetween(2, 3, list);
            CollectionAssert.AreEquivalent(new[] { LevelUnlock.Spring }, list); // 12-17: 북·하프는 공방 단계로 옮겨 표에서 빠졌다
        }

        [Test]
        public void OldSaveGetsLevelFromProgressOnce()
        {
            var save = new SaveData(); // ShepherdVersion 0 = 레벨 전 저장
            save.Dex.Add(new DexEntry { SpeciesId = "mouse", Caught = true });
            save.RequestsDone = 2;
            ShepherdLevelRules.InitFromProgress(save);
            int grade = MonsterCatalog.All["mouse"].Grade;
            Assert.AreEqual(ShepherdLevelRules.TameExp(grade, true) + 2 * ShepherdLevelRules.RequestExp, save.ShepherdExp);
            save.ShepherdExp = 5;
            ShepherdLevelRules.InitFromProgress(save);
            Assert.AreEqual(5, save.ShepherdExp, "두 번 돌지 않는다");
        }

        [Test]
        public void InstrumentsOpenByWorkshopAndKeysByLevel()
        {
            // 12-17 규칙 변경(사용자): 악기는 공방 단계, 키 수(다듬기)는 목동 레벨. 12-25 하프 1, 북 2로 바꿈.
            var save = new SaveData { ShepherdVersion = 1, Coins = 999 };
            for (int i = 0; i < CraftMaterials.Count; i++) save.AddMaterial((CraftMaterial)i, 99);
            foreach (RanchPart p in System.Enum.GetValues(typeof(RanchPart))) RanchWorkRules.AddPart(save, p, 99); // 12-21 악기 단계에 부품
            Assert.AreEqual(UpgradeResult.NeedsWorkshop, BuildingRules.CraftInstrument(save, Instrument.Harp));
            save.SetLevel(BuildingId.Workshop, 1);
            Assert.AreEqual(UpgradeResult.NeedsWorkshop, BuildingRules.CraftInstrument(save, Instrument.Drum), "북은 공방 2레벨");
            Assert.AreEqual(UpgradeResult.Done, BuildingRules.CraftInstrument(save, Instrument.Harp), "목동 Lv1이어도 공방 1레벨이면 하프");
            save.SetLevel(BuildingId.Workshop, 2);
            Assert.AreEqual(UpgradeResult.Done, BuildingRules.CraftInstrument(save, Instrument.Drum));
            Assert.AreEqual(UpgradeResult.NeedsLevel, BuildingRules.CheckInstrumentGrade(save, Instrument.Harp));
            save.ShepherdExp = ShepherdLevelRules.TotalFor(ShepherdLevelRules.LevelFor(LevelUnlock.Grade2));
            Assert.AreEqual(UpgradeResult.Done, BuildingRules.CheckInstrumentGrade(save, Instrument.Harp));
        }

        [Test]
        public void CompanionSlotOpensByLevel()
        {
            var save = new SaveData { ShepherdVersion = 1, Coins = 9999 };
            Assert.AreEqual(BuyResult.NeedsLevel, ShopRules.BuyCompanionSlot(save));
            save.ShepherdExp = ShepherdLevelRules.TotalFor(ShepherdLevelRules.LevelFor(LevelUnlock.CompanionSlot2));
            Assert.AreEqual(BuyResult.Bought, ShopRules.BuyCompanionSlot(save));
            Assert.AreEqual(BuyResult.NeedsLevel, ShopRules.BuyCompanionSlot(save));
        }
    }
}
