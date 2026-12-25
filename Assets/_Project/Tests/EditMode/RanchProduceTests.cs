// 역할: 목장 산물 규칙(RanchProduceRules)과 바뀐 건물 비용·상인 알 제한을 지키는 테스트.
// 붙이는 곳: 없음 (EditMode 테스트).
// 왜: 사용자 결정(12-17) — 목장 라비는 멜 대신 종류·등급별 재료를 내고, 높은 등급은 새 재료(솜털·비늘·노래 결정)를 준다.
using BrambleSong.Logic;
using NUnit.Framework;

namespace BrambleSong.Tests
{
    public class RanchProduceTests
    {
        private static MonsterInstance Mon(int id, string species)
        {
            return new MonsterInstance { Id = id, SpeciesId = species, Hp = 10, Attack = 2, Speed = 3 };
        }

        [Test]
        public void EveryTameableSpeciesHasProduce()
        {
            // 새 종을 더하면 산물 표에도 넣는다(표에 없으면 등급 기본값이라 뜻이 안 맞을 수 있다).
            foreach (var spec in MonsterCatalog.All.Values)
                Assert.IsTrue(RanchProduceRules.HasEntry(spec.Id), spec.Id + " 산물이 표에 없다");
        }

        [Test]
        public void GradeDecidesKindAndAmount()
        {
            foreach (var spec in MonsterCatalog.All.Values)
            {
                var p = RanchProduceRules.BaseOf(spec);
                if (spec.Grade <= 2)
                {
                    Assert.AreEqual(spec.Grade, p.MainAmount, spec.Id + ": ★1은 1개, ★2는 2개");
                    Assert.IsFalse(CraftMaterials.IsRanchOnly(p.Main), spec.Id + ": ★1~2는 기본 재료");
                    Assert.AreEqual(0, p.ExtraAmount, spec.Id);
                }
                else if (spec.Grade == 3)
                    Assert.IsTrue(p.Main == CraftMaterial.Down || p.Main == CraftMaterial.Scale, spec.Id + ": ★3은 솜털·비늘");
                else if (spec.Grade == 4)
                    Assert.AreEqual(CraftMaterial.SongCrystal, p.Main, spec.Id + ": ★4는 노래 결정");
                else
                    Assert.IsTrue(p.Main == CraftMaterial.SongCrystal || p.Extra == CraftMaterial.SongCrystal, spec.Id + ": ★5도 노래 결정");
            }
        }

        [Test]
        public void MinGradeMatchesTable()
        {
            // 건물 창 "★N 이상 라비를 두면 만들어요" 안내가 표와 맞는다.
            foreach (var m in new[] { CraftMaterial.Down, CraftMaterial.Scale, CraftMaterial.SongCrystal })
            {
                int lowest = 99;
                foreach (var spec in MonsterCatalog.All.Values)
                {
                    var p = RanchProduceRules.BaseOf(spec);
                    if ((p.Main == m && p.MainAmount > 0) || (p.Extra == m && p.ExtraAmount > 0)) lowest = System.Math.Min(lowest, spec.Grade);
                }
                Assert.AreEqual(RanchProduceRules.MinGradeFor(m), lowest, m.ToString());
            }
        }

        [Test]
        public void HappyVariantAndFedEachAddOne()
        {
            var spec = MonsterCatalog.Get("sheep");
            var m = Mon(1, "sheep");
            Assert.AreEqual(1, RanchProduceRules.Of(m, spec, false, 5).MainAmount);
            Assert.AreEqual(2, RanchProduceRules.Of(m, spec, true, 5).MainAmount);
            m.IsVariant = true;
            m.LastFedDay = 5;
            var p = RanchProduceRules.Of(m, spec, true, 5);
            Assert.AreEqual(4, p.MainAmount, "기분 좋음·변종·먹이 각각 +1");
            Assert.AreEqual(1, p.ExtraAmount, "덤 재료는 그대로");
        }

        [Test]
        public void EndDayGivesMaterialsNotMel()
        {
            var s = new SaveData { Coins = 10, Day = 3 };
            s.SetLevel(BuildingId.Ranch, 1);
            s.Ranch.Add(Mon(1, "turtle")); // 물 구역을 좋아함(목장 1레벨엔 없음): 보너스 없이 비늘 1 + 이끼 1
            var fed = Mon(2, "mole");
            fed.LastFedDay = 3; // 오늘 먹음: 날짜를 넘기기 전에 세야 +1이 붙는다
            s.Ranch.Add(fed);
            var r = DayFlow.EndDay(s, new SeededRandom(1));
            Assert.AreEqual(10, s.Coins, "목장은 멜을 내지 않는다");
            Assert.AreEqual(1, s.MaterialCount(CraftMaterial.Scale));
            Assert.AreEqual(1, s.MaterialCount(CraftMaterial.Moss));
            Assert.AreEqual(2, s.MaterialCount(CraftMaterial.Stone), "두더지 돌 1 + 먹이 1");
            Assert.AreEqual(2, r.Produce[(int)CraftMaterial.Stone]);
        }

        [Test]
        public void MorningGiftsTellWhoBroughtWhatAndAddUp()
        {
            // 아침 창이 보여 주는 "누가 왜"가 실제로 창고에 들어온 양과 같아야 한다. 동료도 가져온다(사용자 확정 12-26).
            var s = new SaveData { Day = 3 };
            s.SetLevel(BuildingId.Ranch, 1);
            s.Ranch.Add(Mon(1, "turtle"));
            var fed = Mon(2, "mole");
            fed.LastFedDay = 3;
            fed.IsVariant = true;
            s.Ranch.Add(fed);
            s.CompanionIds.Add(2);
            var r = DayFlow.EndDay(s, new SeededRandom(1));
            Assert.AreEqual(2, r.Gifts.Count, "동료도 가져온다");
            var sum = new int[CraftMaterials.Count];
            foreach (var g in r.Gifts)
            {
                sum[(int)g.Made.Main] += g.Made.MainAmount;
                sum[(int)g.Made.Extra] += g.Made.ExtraAmount;
            }
            CollectionAssert.AreEqual(r.Produce, sum);
            Assert.IsTrue(r.Gifts[1].Fed, "날짜가 넘어가기 전에 먹이를 센다");
            Assert.IsTrue(r.Gifts[1].Brought(CraftMaterial.Stone));
            Assert.IsFalse(r.Gifts[1].Brought(CraftMaterial.Wood), "덤 재료가 없으면 나무(기본값)로 세지 않는다");
            var b = MorningReportRules.BonusOf(r.Gifts);
            Assert.AreEqual(1, b.Fed);
            Assert.AreEqual(1, b.Lumi);
        }

        [Test]
        public void MorningFriendsStayInsideTheirBox()
        {
            for (int n = 1; n <= MorningReportRules.MaxFriends; n++)
            {
                var spots = MorningReportRules.SpotsFor(n);
                Assert.AreEqual(n, spots.Length);
                foreach (var p in spots)
                {
                    Assert.GreaterOrEqual(p.X - p.Width / 2, 0, n + "마리: 왼쪽");
                    Assert.LessOrEqual(p.X + p.Width / 2, MorningReportRules.LeftW, n + "마리: 오른쪽");
                    Assert.GreaterOrEqual(p.FeetY - p.Height, 8, n + "마리: 칸 제목 아래");
                    Assert.LessOrEqual(p.FeetY, MorningReportRules.LeftH - 8, n + "마리: 아래");
                }
            }
        }

        [Test]
        public void HigherBuildingLevelsNeedRanchMaterials()
        {
            foreach (var b in VillageRules.VisibleBuildings)
            {
                foreach (var m in BuildingRules.CostToReach(b, 1).Materials)
                    Assert.IsFalse(CraftMaterials.IsRanchOnly(m.Kind), b + " 1단계는 목장 재료 없이 지을 수 있어야 한다");
                bool ranch2 = false, crystal3 = false;
                foreach (var m in BuildingRules.CostToReach(b, 2).Materials) ranch2 |= CraftMaterials.IsRanchOnly(m.Kind);
                foreach (var m in BuildingRules.CostToReach(b, 3).Materials) crystal3 |= m.Kind == CraftMaterial.SongCrystal;
                // 공방 2레벨은 하프(샘가 열쇠 악기)를 여는 단계라 예외: 서식지 재료만 받는다.
                if (b == BuildingId.Workshop) Assert.IsFalse(ranch2, "공방 2단계는 목장 재료 없이");
                // 12-21 목장 일: 목장 부품도 "목장에서 나는 것"으로 친다(무대 2는 비늘 대신 부품만, 가상 테스트에서 2단계가 모두 비늘·솜털에 막혔다).
                else Assert.IsTrue(ranch2 || BuildingRules.CostToReach(b, 2).Parts.Length > 0, b + " 2단계는 솜털·비늘이나 목장 부품을 받는다");
                Assert.IsTrue(crystal3, b + " 3단계는 노래 결정을 받는다");
            }
        }

        [Test]
        public void PeddlerEggsOnlyFromOpenHabitats()
        {
            // 새 저장은 빈터만 열려 있다: 동굴 두더지 같은 알을 먼저 사서 그 지역 재료를 얻지 않게.
            var s = new SaveData { Day = 1 };
            for (int day = 1; day <= 90; day++)
            {
                var offers = PeddlerRules.Offers(s, day);
                foreach (var o in offers)
                {
                    if (o.Kind != PeddlerOfferKind.Egg) continue;
                    var spec = MonsterCatalog.Get(o.SpeciesId);
                    Assert.IsTrue(PeddlerRules.LivesInOpenHabitat(s, spec), day + "일째 알 " + o.SpeciesId + "은 안 열린 지역 라비");
                }
            }
        }
    }
}
