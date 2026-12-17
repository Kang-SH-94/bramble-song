// 역할: 떠돌이 상인 규칙 테스트(오는 날, 같은 날 같은 물건, 하루 한 번, 알은 다음 아침에 깸, 목장 자리).
using BrambleSong.Logic;
using NUnit.Framework;

namespace BrambleSong.Tests
{
    public class PeddlerRulesTests
    {
        [Test]
        public void VisitsEveryThirdDay()
        {
            Assert.IsFalse(PeddlerRules.IsHere(1));
            Assert.IsFalse(PeddlerRules.IsHere(2));
            Assert.IsTrue(PeddlerRules.IsHere(3));
            Assert.IsTrue(PeddlerRules.IsHere(6));
            Assert.AreEqual(3, PeddlerRules.NextVisit(1));
            Assert.AreEqual(6, PeddlerRules.NextVisit(4));
            Assert.AreEqual(6, PeddlerRules.NextVisit(6));
        }

        [Test]
        public void SameDaySameOffers()
        {
            var a = PeddlerRules.Offers(new SaveData(), 9);
            var b = PeddlerRules.Offers(new SaveData(), 9);
            for (int i = 0; i < PeddlerRules.OfferCount; i++)
            {
                Assert.AreEqual(a[i].Kind, b[i].Kind);
                Assert.AreEqual(a[i].Material, b[i].Material);
                Assert.AreEqual(a[i].SpeciesId, b[i].SpeciesId);
                Assert.AreEqual(a[i].Price, b[i].Price);
            }
            Assert.AreNotEqual(a[0].Material, a[1].Material, "두 꾸러미는 다른 재료");
            Assert.AreEqual(PeddlerOfferKind.Egg, a[2].Kind);
        }

        [Test]
        public void BundleOncePerDay()
        {
            var s = new SaveData { Day = 3, Coins = 200 };
            var offer = PeddlerRules.Offers(s, 3)[0];
            Assert.AreEqual(PeddlerBuyResult.Bought, PeddlerRules.Buy(s, 0));
            Assert.AreEqual(offer.Amount, s.MaterialCount(offer.Material));
            Assert.AreEqual(200 - offer.Price, s.Coins);
            Assert.AreEqual(PeddlerBuyResult.SoldOut, PeddlerRules.Buy(s, 0));
            s.Day = 6;
            Assert.IsFalse(PeddlerRules.IsSold(s, 0), "다음에 오면 다시 판다");
        }

        [Test]
        public void NotHereOrPoor()
        {
            var s = new SaveData { Day = 4, Coins = 500 };
            Assert.AreEqual(PeddlerBuyResult.NotHere, PeddlerRules.Buy(s, 0));
            s.Day = 3;
            s.Coins = 0;
            Assert.AreEqual(PeddlerBuyResult.NotEnoughCoins, PeddlerRules.Buy(s, 0));
        }

        [Test]
        public void EggHatchesNextMorning()
        {
            var s = new SaveData { Day = 3, Coins = 500 };
            s.SetLevel(BuildingId.Nursery, 1); // 알은 부화장이 있어야 깬다
            var egg = PeddlerRules.Offers(s, 3)[2];
            Assert.IsFalse(MonsterCatalog.Get(egg.SpeciesId).IsFierce);
            Assert.IsFalse(MonsterCatalog.Get(egg.SpeciesId).IsRare, "드문 괴물 알은 팔지 않는다");
            Assert.AreEqual(PeddlerBuyResult.Bought, PeddlerRules.Buy(s, 2));
            Assert.AreEqual(1, s.Eggs.Count);
            var report = DayFlow.EndDay(s, new SeededRandom(3));
            Assert.AreEqual(1, report.Hatched.Count);
            Assert.AreEqual(egg.SpeciesId, report.Hatched[0].SpeciesId);
        }

        [Test]
        public void EggNeedsRanchRoom()
        {
            var s = new SaveData { Day = 3, Coins = 500 };
            while (VillageRules.HasRanchRoom(s)) s.Eggs.Add(new EggData { SpeciesId = "mouse" });
            Assert.AreEqual(PeddlerBuyResult.RanchFull, PeddlerRules.Buy(s, 2));
        }

        [Test]
        public void EggPrefersMonstersNotMetYet()
        {
            var s = new SaveData();
            foreach (var spec in MonsterCatalog.All.Values)
                if (!spec.IsFierce && spec.Id != "bear") s.DexFor(spec.Id).Caught = true;
            for (int day = 3; day <= 30; day += 3)
                Assert.AreEqual("bear", PeddlerRules.Offers(s, day)[2].SpeciesId);
        }
    }
}
