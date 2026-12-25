// 역할: 좋아하는 먹이 규칙(RanchRules.FavoriteFood·ProduceBonus) 테스트.
// 붙이는 곳: 없음 (EditMode 테스트).
using NUnit.Framework;
using BrambleSong.Logic;

namespace BrambleSong.Tests
{
    public class FavoriteFoodTests
    {
        [Test]
        public void FavoriteFoodGivesOneMoreMaterialNextMorning()
        {
            var bear = new MonsterInstance { Id = 1, SpeciesId = "bear" };
            var spec = MonsterCatalog.Get("bear");
            int coins = 100;
            Assert.AreEqual(Food.Honey, RanchRules.FavoriteFood("bear"), "꿀곰은 꿀");
            int plain = RanchProduceRules.Of(bear, spec, false, 3).MainAmount;
            Assert.AreEqual(FeedResult.Fed, RanchRules.Feed(bear, Food.Honey, 3, ref coins));
            Assert.AreEqual(plain + 2, RanchProduceRules.Of(bear, spec, false, 3).MainAmount, "좋아하는 먹이 +2");

            var fox = new MonsterInstance { Id = 2, SpeciesId = "fox" };
            var foxSpec = MonsterCatalog.Get("fox");
            int foxPlain = RanchProduceRules.Of(fox, foxSpec, false, 3).MainAmount;
            Assert.AreEqual(FeedResult.Fed, RanchRules.Feed(fox, Food.Berry, 3, ref coins));
            Assert.AreEqual(foxPlain + 1, RanchProduceRules.Of(fox, foxSpec, false, 3).MainAmount, "다른 먹이는 +1");
            Assert.AreEqual(2, RanchRules.ProduceBonus("fox", Food.Meat));
            Assert.AreEqual(1, RanchRules.ProduceBonus("fox", Food.Honey));
        }

        [Test]
        public void StillOncePerDayAndNoStatChange()
        {
            var m = new MonsterInstance { Id = 1, SpeciesId = "fox", Hp = 10, Attack = 3, Speed = 4 };
            int coins = 100;
            Assert.AreEqual(FeedResult.Fed, RanchRules.Feed(m, Food.Meat, 5, ref coins));
            Assert.AreEqual(FeedResult.AlreadyFedToday, RanchRules.Feed(m, Food.Meat, 5, ref coins));
            Assert.AreEqual(10, m.Hp); Assert.AreEqual(3, m.Attack); Assert.AreEqual(4, m.Speed);
            Assert.IsTrue(m.LastFedFavorite);
            Assert.AreEqual(FeedResult.Fed, RanchRules.Feed(m, Food.Berry, 6, ref coins));
            Assert.IsFalse(m.LastFedFavorite, "다음 날 다른 먹이를 먹으면 덤이 다시 +1");
        }

        [Test]
        public void EveryFoodIsSomeonesFavorite()
        {
            // 셋 다 좋아하는 라비가 있어야 비싼 먹이를 살 까닭이 있다.
            int meat = 0, berry = 0, honey = 0;
            foreach (var s in MonsterCatalog.All.Values)
            {
                var f = RanchRules.FavoriteFood(s.Id);
                if (f == Food.Meat) meat++; else if (f == Food.Berry) berry++; else honey++;
            }
            Assert.Greater(meat, 0); Assert.Greater(berry, 0); Assert.Greater(honey, 0);
            Assert.Less(RanchRules.FoodCost(Food.Berry), RanchRules.FoodCost(Food.Meat));
            Assert.Less(RanchRules.FoodCost(Food.Meat), RanchRules.FoodCost(Food.Honey));
        }
    }
}
