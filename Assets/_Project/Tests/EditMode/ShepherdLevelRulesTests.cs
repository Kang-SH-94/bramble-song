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
            Assert.AreEqual(3, ShepherdLevelRules.LevelOfExp(110));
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
            // 12-17 규칙 변경(사용자): 악기는 공방 단계(북 1, 하프 2), 키 수(다듬기)는 목동 레벨.
            var save = new SaveData { ShepherdVersion = 1, Coins = 999 };
            for (int i = 0; i <= (int)CraftMaterial.Fang; i++) save.AddMaterial((CraftMaterial)i, 99);
            Assert.AreEqual(UpgradeResult.NeedsWorkshop, BuildingRules.CraftInstrument(save, Instrument.Drum));
            save.SetLevel(BuildingId.Workshop, 1);
            Assert.AreEqual(UpgradeResult.NeedsWorkshop, BuildingRules.CraftInstrument(save, Instrument.Harp), "하프는 공방 2레벨");
            Assert.AreEqual(UpgradeResult.Done, BuildingRules.CraftInstrument(save, Instrument.Drum), "목동 Lv1이어도 공방 1레벨이면 북");
            save.SetLevel(BuildingId.Workshop, 2);
            Assert.AreEqual(UpgradeResult.Done, BuildingRules.CraftInstrument(save, Instrument.Harp));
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
