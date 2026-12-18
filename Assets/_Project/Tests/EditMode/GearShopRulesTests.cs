// 역할: 오두막 상점 새 물건 규칙 테스트(단계 장비, 연주 도구, 하루 쓰는 물건, 옛 저장 이어받기, 악보 받침 봐주기).
using BrambleSong.Logic;
using NUnit.Framework;

namespace BrambleSong.Tests
{
    public class GearShopRulesTests
    {
        /// <summary>목동 레벨이 level이 되는 경험치를 채운 저장.</summary>
        private static SaveData AtLevel(int level, int coins = 1000)
        {
            int exp = 0;
            for (int l = 1; l < level; l++) exp += ShepherdLevelRules.ExpToNext(l);
            var s = new SaveData { Coins = coins, ShepherdExp = exp, ShepherdVersion = 1 };
            Assert.AreEqual(level, ShepherdLevelRules.Level(s));
            return s;
        }

        [Test]
        public void OldBootsAndCloakCountAsTierOne()
        {
            var s = new SaveData { HasSoftBoots = true, HasMossCloak = true };
            Assert.AreEqual(1, GearShopRules.BootsLevel(s));
            Assert.AreEqual(1, GearShopRules.CloakLevel(s));
            Assert.AreEqual(GearShopRules.BootsPrices[1], GearShopRules.Price(s, ShopItem.Boots), "옛 신발이 있으면 다음 값은 2단계 값");
        }

        [Test]
        public void TiersNeedLevelAndStopAtThree()
        {
            var s = AtLevel(1);
            Assert.AreEqual(BuyResult.Bought, GearShopRules.Buy(s, ShopItem.Boots));
            Assert.IsTrue(s.HasSoftBoots, "옛 칸도 같이 켠다(옛 코드가 읽어도 맞게)");
            Assert.AreEqual(ShopState.NeedsLevel, GearShopRules.State(s, ShopItem.Boots));
            Assert.AreEqual(BuyResult.NeedsLevel, GearShopRules.Buy(s, ShopItem.Boots));
            s.ShepherdExp = AtLevel(GearShopRules.TierLevels[2]).ShepherdExp;
            Assert.AreEqual(BuyResult.Bought, GearShopRules.Buy(s, ShopItem.Boots));
            Assert.AreEqual(BuyResult.Bought, GearShopRules.Buy(s, ShopItem.Boots));
            Assert.AreEqual(3, GearShopRules.BootsLevel(s));
            Assert.AreEqual(ShopState.Maxed, GearShopRules.State(s, ShopItem.Boots));
            Assert.AreEqual(BuyResult.AlreadyOwned, GearShopRules.Buy(s, ShopItem.Boots));
            int spent = GearShopRules.BootsPrices[0] + GearShopRules.BootsPrices[1] + GearShopRules.BootsPrices[2];
            Assert.AreEqual(1000 - spent, s.Coins);
        }

        [Test]
        public void HigherTiersAreStrictlyBetter()
        {
            for (int t = 1; t <= GearShopRules.MaxTier; t++)
            {
                Assert.Less(GearShopRules.FootstepMultiplier(t), GearShopRules.FootstepMultiplier(t - 1));
                Assert.Less(GearShopRules.AlertMultiplier(t), GearShopRules.AlertMultiplier(t - 1));
                Assert.Greater(GearShopRules.BagChance(t), GearShopRules.BagChance(t - 1));
            }
            Assert.AreEqual(0.75, GearShopRules.AlertMultiplier(1), 1e-9, "망토 1단계는 예전 이끼 망토와 같다");
            Assert.AreEqual(0.5, GearShopRules.FootstepMultiplier(1), 1e-9, "신발 1단계는 예전 부드러운 신발과 같다");
        }

        [Test]
        public void CloakLevelChangesAlertMultiplier()
        {
            var old = new AlertModifiers { HasCloak = true };
            var tier3 = new AlertModifiers { HasCloak = true, CloakLevel = 3 };
            Assert.AreEqual(0.75, old.Multiplier, 1e-9);
            Assert.AreEqual(0.5, tier3.Multiplier, 1e-9);
            Assert.AreEqual(FootstepRules.Rise(10, true, new AlertModifiers()), FootstepRules.Rise(10, 1, new AlertModifiers()), 1e-9);
        }

        [Test]
        public void NotEnoughCoinsBuysNothing()
        {
            var s = AtLevel(5, GearShopRules.TuningForkPrice - 1);
            Assert.AreEqual(BuyResult.NotEnoughCoins, GearShopRules.Buy(s, ShopItem.TuningFork));
            Assert.IsFalse(GearShopRules.HasTool(s, ShopItem.TuningFork));
            Assert.AreEqual(GearShopRules.TuningForkPrice - 1, s.Coins);
        }

        [Test]
        public void ToolsBuyOnceAndApply()
        {
            var s = AtLevel(5);
            Assert.IsFalse(GearShopRules.KnowsMotifAtStart(s));
            Assert.AreEqual(0, GearShopRules.Forgives(s));
            Assert.AreEqual(BuyResult.Bought, GearShopRules.Buy(s, ShopItem.TuningFork));
            Assert.AreEqual(BuyResult.Bought, GearShopRules.Buy(s, ShopItem.MusicStand));
            Assert.AreEqual(BuyResult.AlreadyOwned, GearShopRules.Buy(s, ShopItem.MusicStand));
            Assert.IsTrue(GearShopRules.KnowsMotifAtStart(s));
            Assert.AreEqual(1, GearShopRules.Forgives(s));
        }

        [Test]
        public void EchoBellNeedsOneLessButNeverBelowTwo()
        {
            var s = AtLevel(5);
            for (int g = 1; g <= 5; g++)
                Assert.AreEqual(HiddenListenRules.RequiredPhrases(g), GearShopRules.RequiredPhrases(s, g));
            GearShopRules.Buy(s, ShopItem.EchoBell);
            for (int g = 1; g <= 5; g++)
            {
                int need = HiddenListenRules.RequiredPhrases(g);
                Assert.AreEqual(need - 1, GearShopRules.RequiredPhrases(s, g));
                Assert.GreaterOrEqual(GearShopRules.RequiredPhrases(s, g), GearShopRules.EchoBellMin);
            }
        }

        [Test]
        public void DailyGoodsLastOneDayAndOneUse()
        {
            var s = AtLevel(1);
            s.Day = 4;
            Assert.IsFalse(GearShopRules.TryUseLunchbox(s), "안 샀으면 못 쓴다");
            Assert.AreEqual(BuyResult.Bought, GearShopRules.Buy(s, ShopItem.Lunchbox));
            Assert.AreEqual(ShopState.HaveToday, GearShopRules.State(s, ShopItem.Lunchbox));
            Assert.AreEqual(BuyResult.AlreadyOwned, GearShopRules.Buy(s, ShopItem.Lunchbox), "하루 하나");
            Assert.IsTrue(GearShopRules.TryUseLunchbox(s));
            Assert.IsFalse(GearShopRules.TryUseLunchbox(s), "하루 한 번");
            Assert.AreEqual(ShopState.UsedToday, GearShopRules.State(s, ShopItem.Lunchbox));

            Assert.AreEqual(BuyResult.Bought, GearShopRules.Buy(s, ShopItem.Snack));
            Assert.AreEqual(GearShopRules.SnackStartCalm, GearShopRules.TryUseSnack(s));
            Assert.AreEqual(0, GearShopRules.TryUseSnack(s), "첫 테이밍만");

            Assert.AreEqual(BuyResult.Bought, GearShopRules.Buy(s, ShopItem.Lamp));
            Assert.IsFalse(GearShopRules.LampLit(s, TimeSlot.Day));
            Assert.IsTrue(GearShopRules.LampLit(s, TimeSlot.Night));

            s.Day = 5; // 다음 날: 어제 산 것은 사라지고 다시 살 수 있다
            Assert.IsFalse(GearShopRules.TryUseLunchbox(s));
            Assert.AreEqual(0, GearShopRules.TryUseSnack(s));
            Assert.IsFalse(GearShopRules.LampLit(s, TimeSlot.Night));
            Assert.AreEqual(ShopState.CanBuy, GearShopRules.State(s, ShopItem.Lunchbox));
        }

        [Test]
        public void BagWithoutLevelNeverRolls()
        {
            var s = new SaveData();
            var r = new CountingRandom();
            Assert.AreEqual(0, GearShopRules.BagExtra(s, r));
            Assert.AreEqual(0, r.Calls, "가방이 없으면 난수를 안 뽑는다(서식지 씨앗 진행이 그대로)");
            s.BagLevel = 3;
            Assert.AreEqual(1, GearShopRules.BagExtra(s, 0.7));
            Assert.AreEqual(0, GearShopRules.BagExtra(s, 0.8));
        }

        [Test]
        public void CompanionSlotGoesThroughOldRule()
        {
            var s = AtLevel(1);
            Assert.AreEqual(ShopState.NeedsLevel, GearShopRules.State(s, ShopItem.CompanionSlot));
            Assert.AreEqual(ShopRules.CompanionSlotPrice(s.CompanionSlots), GearShopRules.Price(s, ShopItem.CompanionSlot));
        }

        [Test]
        public void CompanionSlotPricesDouble()
        {
            Assert.AreEqual(60, ShopRules.CompanionSlotPrice(1), "2칸째");
            Assert.AreEqual(120, ShopRules.CompanionSlotPrice(2), "3칸째");
            Assert.AreEqual(GearShopRules.CloakPrices[0], ShopRules.MossCloakPrice, "옛 망토 값과 1단계 값이 같다");
            Assert.AreEqual(GearShopRules.BootsPrices[0], ShopRules.SoftBootsPrice, "옛 신발 값과 1단계 값이 같다");
        }

        [Test]
        public void OrderListsEveryItemOnce()
        {
            var seen = new System.Collections.Generic.HashSet<ShopItem>(GearShopRules.Order);
            Assert.AreEqual(System.Enum.GetValues(typeof(ShopItem)).Length, GearShopRules.Order.Length);
            Assert.AreEqual(GearShopRules.Order.Length, seen.Count);
        }

        [Test]
        public void MusicStandForgivesFirstMistakeOnly()
        {
            var s = new CalmSession(MonsterCatalog.Get("mouse"), 0, 5, 0, new AlertModifiers(), new FixedRandom(0.99));
            s.ForgivesLeft = 1;
            s.AddAlertFromOutside(5);
            Assert.AreEqual(5, s.Alert.Value, 1e-9, "발소리로 넘어온 경계는 봐주지 않는다");
            Assert.AreEqual(1, s.ForgivesLeft);
            // 연습 음(처음 몇 음)은 벌점이 없으니 그 뒤 음부터 일부러 틀린다.
            for (int i = 0; i < CalmSession.WarmupNotes; i++) Hit(s, 0);
            Hit(s, 1);
            Assert.AreEqual(5, s.Alert.Value, 1e-9, "첫 실수는 봐준다");
            Assert.AreEqual(1, s.ForgivenCount);
            Hit(s, 1);
            Assert.Greater(s.Alert.Value, 5, "두 번째 실수부터는 오른다");
        }

        private static void Hit(CalmSession s, int wrongBy)
        {
            NoteEvent n = null;
            foreach (var x in s.Notes) if (!x.Judged) { n = x; break; }
            s.Tick(n.Time - 0.2);
            s.Play((n.Note + wrongBy) % 4, n.Time);
        }

        private sealed class CountingRandom : IRandom
        {
            public int Calls;
            public double NextDouble() { Calls++; return 0; }
        }
    }
}
