// 역할: 지역 8곳 진행 계획 표(RegionPlan)가 등급 목표·레벨 표·지금 라비와 맞는지 지키는 테스트.
// 붙이는 곳: 없음 (EditMode 테스트).
using BrambleSong.Logic;
using NUnit.Framework;

namespace BrambleSong.Tests
{
    public class RegionPlanTests
    {
        [Test]
        public void GradeCountsAddUpToTargets()
        {
            var sum = new int[RegionPlan.GradeCount];
            int total = 0;
            foreach (var r in RegionPlan.Regions)
            {
                Assert.AreEqual(RegionPlan.GradeCount, r.GradeCounts.Length, r.Element);
                for (int g = 0; g < RegionPlan.GradeCount; g++) sum[g] += r.GradeCounts[g];
                total += r.Total;
            }
            CollectionAssert.AreEqual(RegionPlan.GradeTargets, sum);
            Assert.AreEqual(104, total);
            Assert.AreEqual(RegionPlan.RegionCount, RegionPlan.Regions.Length);
        }

        [Test]
        public void LegendsOnlyAfterTheirRecommendedLevel()
        {
            // ★6은 추천 레벨(11) 이후에 열리는 지역에만 산다.
            foreach (var r in RegionPlan.Regions)
                if (r.GradeCounts[5] > 0)
                    Assert.GreaterOrEqual(RegionPlan.UnlockLevel(r.Index), ShepherdLevelRules.RecommendedLevel(6), r.Element);
        }

        [Test]
        public void EveryRegionHasEasyLabiToStart()
        {
            // 새 지역에 가자마자 막히지 않게: 지역마다 ★1~2가 둘 이상.
            foreach (var r in RegionPlan.Regions)
                Assert.GreaterOrEqual(r.GradeCounts[0] + r.GradeCounts[1], 2, r.Element);
        }

        [Test]
        public void CurrentLabiFitThePlan()
        {
            // 지금 있는 순한 라비(사나운 라비 빼고)가 사는 첫 서식지의 등급 수가 계획을 넘지 않는다.
            var have = new int[4, RegionPlan.GradeCount];
            foreach (var s in MonsterCatalog.All.Values)
            {
                if (s.IsFierce || s.IsTrailBoss || s.Habitats.Length == 0) continue; // 우두머리는 계획 표에서 따로 센다(RegionPlan.GradeTargets 주석)
                have[(int)s.Habitats[0], s.Grade - 1]++;
            }
            for (int h = 0; h < 4; h++)
                for (int g = 0; g < RegionPlan.GradeCount; g++)
                    Assert.LessOrEqual(have[h, g], RegionPlan.Regions[h].GradeCounts[g], "지역 " + h + " ★" + (g + 1));
        }

        [Test]
        public void ZonesGetHarder()
        {
            for (int r = 0; r < RegionPlan.RegionCount; r++)
            {
                int lo0, hi0, lo2, hi2;
                RegionPlan.ZoneGrades(r, 0, out lo0, out hi0);
                RegionPlan.ZoneGrades(r, 2, out lo2, out hi2);
                Assert.LessOrEqual(lo0, lo2, "지역 " + r);
                Assert.LessOrEqual(hi0, hi2, "지역 " + r);
                Assert.LessOrEqual(lo0, hi0);
                Assert.Less(RegionPlan.ZoneLevel(r, 0), RegionPlan.ZoneLevel(r, 2));
            }
            // 3구역은 다음 지역 입구와 같은 레벨.
            Assert.AreEqual(RegionPlan.UnlockLevel(1), RegionPlan.ZoneLevel(0, 2));
        }

        [Test]
        public void RareInEarlyRegionsWaitsForLevel()
        {
            Assert.AreEqual(5, RegionPlan.AppearLevel(0, 4), "빈터 ★4는 Lv5부터");
            Assert.AreEqual(1, RegionPlan.AppearLevel(0, 2));
            Assert.AreEqual(9, RegionPlan.AppearLevel(4, 3), "지역 열림보다 이르지 않다");
        }

        [Test]
        public void HigherTiersCostMoreThanTierThree()
        {
            foreach (var b in new[] { BuildingId.Ranch, BuildingId.Workshop, BuildingId.Nursery, BuildingId.Stage })
            {
                int three = BuildingRules.CostToReach(b, 3).Coins;
                Assert.Greater(RegionPlan.Tier(b, 4).Coins, three, b.ToString());
                Assert.Greater(RegionPlan.Tier(b, 5).Coins, RegionPlan.Tier(b, 4).Coins, b.ToString());
                Assert.IsNotNull(RegionPlan.Tier(b, 4).RegionMaterial);
            }
            Assert.AreEqual(RegionPlan.RegionCount, RegionPlan.RegionMaterials.Length);
            Assert.AreEqual(RegionPlan.RegionCount, RegionPlan.BushBonus.Length);
        }
    }
}
