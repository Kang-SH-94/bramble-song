// 역할: 건물·악기 값에 든 목장 부품 규칙 테스트.
// 왜: 그 부품을 만드는 작업대가 그 단계 뒤에 열리면 영영 못 짓는다(가상 테스트 12-21, 공명돌 작업대가 목장 2에서 열리는데 목장 2 값에 공명돌).
using BrambleSong.Logic;
using NUnit.Framework;

namespace BrambleSong.Tests
{
    public class PartCostRulesTests
    {
        private static readonly BuildingId[] Buildings = { BuildingId.Ranch, BuildingId.Workshop, BuildingId.Nursery, BuildingId.Stage };

        /// <summary>그 값을 낼 때 확실히 지어져 있는 목장 단계. 목장 자신은 바로 앞 단계, 다른 건물은 목장 1단계만 믿는다.</summary>
        private static int RanchLevelSure(BuildingId b, int n) { return b == BuildingId.Ranch ? n - 1 : 1; }

        [Test]
        public void BuildingPartsComeFromStationsAlreadyOpen()
        {
            foreach (var b in Buildings)
                for (int n = 1; n <= BuildingRules.MaxLevel; n++)
                {
                    var c = BuildingRules.CostToReach(b, n);
                    foreach (var p in c.Parts)
                        Assert.LessOrEqual(RanchWorkRules.RecipeOfPart(p.Kind).RanchLevel, RanchLevelSure(b, n), b + " " + n + " " + p.Kind);
                }
        }

        [Test]
        public void InstrumentGradePartsComeFromFirstRanchStations()
        {
            foreach (Instrument i in new[] { Instrument.Flute, Instrument.Drum, Instrument.Harp })
                for (int g = 2; g <= BuildingRules.MaxInstrumentGrade; g++)
                    foreach (var p in BuildingRules.InstrumentGradeCost(i, g).Parts)
                        Assert.LessOrEqual(RanchWorkRules.RecipeOfPart(p.Kind).RanchLevel, 1, i + " " + g);
        }

        [Test]
        public void TutorialStepsNeedNoParts()
        {
            // 튜토리얼에서 짓는 1단계와 샘가 가는 길(공방 2·하프)은 부품 없이(목장 일을 배우기 전).
            foreach (var b in Buildings) Assert.AreEqual(0, BuildingRules.CostToReach(b, 1).Parts.Length, b.ToString());
            Assert.AreEqual(0, BuildingRules.CostToReach(BuildingId.Workshop, 2).Parts.Length);
            Assert.AreEqual(0, BuildingRules.InstrumentCost(Instrument.Harp).Parts.Length);
        }

        [Test]
        public void CostFitsSixChips()
        {
            // 건물 칸은 멜 + 재료 + 부품을 6칸까지 그린다(CostView.MaxParts).
            foreach (var b in Buildings)
                for (int n = 1; n <= BuildingRules.MaxLevel; n++)
                {
                    var c = BuildingRules.CostToReach(b, n);
                    Assert.LessOrEqual(1 + c.Materials.Length + c.Parts.Length, 6, b + " " + n);
                }
        }

        [Test]
        public void UpgradeNeedsAndSpendsParts()
        {
            var s = new SaveData(); s.SetLevel(BuildingId.Ranch, 1); s.Coins = 999;
            for (int i = 0; i < CraftMaterials.Count; i++) s.AddMaterial((CraftMaterial)i, 99);
            Assert.AreEqual(UpgradeResult.NotEnoughMaterials, VillageRules.CheckUpgrade(s, BuildingId.Ranch), "부품이 없으면 못 올린다");
            RanchWorkRules.AddPart(s, RanchPart.Plank, 6); RanchWorkRules.AddPart(s, RanchPart.ReedCord, 3);
            Assert.AreEqual(UpgradeResult.Done, BuildingRules.Upgrade(s, BuildingId.Ranch));
            Assert.AreEqual(0, RanchWorkRules.PartCount(s, RanchPart.Plank));
        }

        [Test]
        public void EveryPartHasName()
        {
            foreach (RanchPart p in System.Enum.GetValues(typeof(RanchPart)))
                Assert.IsNotNull(RanchWorkRules.RecipeOfPart(p), p.ToString());
        }
    }
}
