// 역할: 나들이 채비 규칙 검사. 챙기기 한도, 부품이 쓴 순간에만 줄어드는지, 간식이 먹이를 다 쓰지 않는지, 도구가 막힌 자리와 맞는지.
// 붙이는 곳: 없음(EditMode 테스트).
using System;
using BrambleSong.Logic;
using NUnit.Framework;

namespace BrambleSong.Tests
{
    public class OutingRulesTests
    {
        private static SaveData Rich()
        {
            var s = new SaveData { Day = 5 };
            s.SetLevel(BuildingId.Ranch, 1);
            foreach (RanchPart p in Enum.GetValues(typeof(RanchPart))) RanchWorkRules.AddPart(s, p, 20);
            return s;
        }

        [Test]
        public void NothingWithoutARanch()
        {
            var s = Rich();
            s.SetLevel(BuildingId.Ranch, 0);
            Assert.IsFalse(OutingRules.Toggle(s, OutingItem.Lunch));
            Assert.IsFalse(OutingRules.Available(s));
        }

        [Test]
        public void ThirdItemIsRefusedAndTheFirstTwoStay()
        {
            var s = Rich();
            Assert.IsTrue(OutingRules.Toggle(s, OutingItem.Snack));
            Assert.IsTrue(OutingRules.Toggle(s, OutingItem.Bridge));
            Assert.IsFalse(OutingRules.Toggle(s, OutingItem.Ladder));
            Assert.IsTrue(OutingRules.Packed(s, OutingItem.Snack) && OutingRules.Packed(s, OutingItem.Bridge) && !OutingRules.Packed(s, OutingItem.Ladder));
            Assert.IsTrue(OutingRules.Toggle(s, OutingItem.Snack), "뺄 수 있다");
            Assert.IsTrue(OutingRules.Toggle(s, OutingItem.Ladder));
        }

        [Test]
        public void ToolWhosePartCannotBeMadeYetIsLocked()
        {
            var s = new SaveData { Day = 5 };
            s.SetLevel(BuildingId.Ranch, 1);
            Assert.IsFalse(OutingRules.Unlocked(s, OutingItem.EchoStone));
            Assert.IsFalse(OutingRules.Toggle(s, OutingItem.EchoStone));
        }

        [Test]
        public void PackingCostsNothingAndUsingSpendsParts()
        {
            var s = Rich();
            OutingRules.Toggle(s, OutingItem.Ladder);
            Assert.AreEqual(20, RanchWorkRules.PartCount(s, RanchPart.ReedCord), "챙기기만 하면 줄지 않는다");
            Assert.IsTrue(OutingRules.Use(s, OutingItem.Ladder));
            Assert.AreEqual(20 - OutingRules.CostOf(OutingItem.Ladder).Amount, RanchWorkRules.PartCount(s, RanchPart.ReedCord));
            Assert.IsTrue(OutingRules.Packed(s, OutingItem.Ladder), "써도 다음 나들이에 그대로 챙겨져 있다");
            Assert.IsFalse(OutingRules.Use(s, OutingItem.Bridge), "안 챙긴 것은 못 쓴다");
        }

        // 판자 다리는 막힌 자리가 아니라 물을 건너는 데 쓴다(IsletTests). 진흙은 동료만 건넌다.
        [Test]
        public void ToolOpensOnlyItsOwnGate()
        {
            var s = Rich();
            s.OutingItems = new System.Collections.Generic.List<int> { (int)OutingItem.Ladder, (int)OutingItem.Bridge };
            foreach (GateKind k in Enum.GetValues(typeof(GateKind))) Assert.AreEqual(k == GateKind.HighNest, OutingRules.CanOpen(s, k), k.ToString());
            RanchWorkRules.AddPart(s, RanchPart.ReedCord, -20);
            Assert.IsFalse(OutingRules.CanOpen(s, GateKind.HighNest), "부품이 없으면 못 쓴다");
        }

        [Test]
        public void SnackGivesAGiftTwiceADayAndKeepsFood()
        {
            var s = Rich();
            OutingRules.Toggle(s, OutingItem.Snack);
            var spec = MonsterCatalog.Get("mouse");
            RanchProduce gift;
            for (int i = 0; i < OutingRules.SnackPerDay; i++)
            {
                Assert.IsTrue(OutingRules.ShareSnack(s, spec, out gift));
                Assert.Greater(gift.MainAmount, 0);
            }
            Assert.IsFalse(OutingRules.ShareSnack(s, spec, out gift), "하루 몫을 다 썼다");
            s.Day++;
            Assert.IsTrue(OutingRules.ShareSnack(s, spec, out gift), "다음 날 다시");
            s.Day++;
            int food = RanchWorkRules.PartCount(s, RanchPart.LabiFood);
            RanchWorkRules.AddPart(s, RanchPart.LabiFood, OutingRules.FoodKept - food);
            Assert.IsFalse(OutingRules.ShareSnack(s, spec, out gift), "초대에 쓸 먹이는 남긴다");
            Assert.AreEqual(OutingRules.FoodKept, RanchWorkRules.PartCount(s, RanchPart.LabiFood));
        }

        [Test]
        public void OldSaveStartsWithNothingPacked()
        {
            var s = Rich();
            s.OutingItems = null;
            Assert.IsFalse(OutingRules.Packed(s, OutingItem.Snack));
            Assert.IsNotNull(s.OutingItems);
        }

        [Test]
        public void CardComesAfterTheSignalOnce()
        {
            var data = new TutorialData();
            var flow = new TutorialFlow(data);
            flow.Skip();
            Assert.AreEqual(PromptKind.None, flow.Current(TutorialScreen.Map).Kind, "알리기 전에는 안 떠야 해요");
            flow.OnSignal(TutorialSignal.OutingReady);
            var card = flow.Current(TutorialScreen.Map);
            Assert.AreEqual(PromptKind.Card, card.Kind);
            Assert.AreEqual("tutorial.once.outing", card.TextKey);
            for (int i = 0; i < 5 && flow.Current(TutorialScreen.Map).Kind == PromptKind.Card; i++) flow.DismissCard();
            flow.OnSignal(TutorialSignal.OutingReady);
            Assert.AreEqual(PromptKind.None, flow.Current(TutorialScreen.Map).Kind, "한 번 본 카드는 다시 안 떠야 해요");
        }
    }
}
