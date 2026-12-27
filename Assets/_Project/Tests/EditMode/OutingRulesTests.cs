// 역할: 나들이 채비 규칙 검사. 만들면 부품이 줄고 쓰면 만든 것이 줄어드는지, 빼면 부품이 돌아오는지, 챙기기 한도, 도구가 막힌 자리와 맞는지.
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
            Assert.IsFalse(OutingRules.Make(s, OutingItem.Lunch));
            Assert.IsFalse(OutingRules.Available(s));
        }

        [Test]
        public void ThirdKindIsRefusedAndTheFirstTwoStay()
        {
            var s = Rich();
            Assert.IsTrue(OutingRules.Make(s, OutingItem.Snack));
            Assert.IsTrue(OutingRules.Make(s, OutingItem.Lunch));
            int cord = RanchWorkRules.PartCount(s, RanchPart.ReedCord);
            Assert.IsFalse(OutingRules.Make(s, OutingItem.Ladder));
            Assert.AreEqual(cord, RanchWorkRules.PartCount(s, RanchPart.ReedCord), "못 만들면 부품도 그대로");
            Assert.IsTrue(OutingRules.Ready(s, OutingItem.Snack) && OutingRules.Ready(s, OutingItem.Lunch));
            Assert.IsTrue(OutingRules.TakeOut(s, OutingItem.Snack));
            Assert.IsTrue(OutingRules.Make(s, OutingItem.Ladder), "하나를 빼면 자리가 난다");
        }

        [Test]
        public void UsedUpKindGivesItsPlaceToANewOne()
        {
            var s = Rich();
            OutingRules.Make(s, OutingItem.Snack);
            OutingRules.Make(s, OutingItem.Lunch);
            OutingRules.Use(s, OutingItem.Lunch);
            Assert.IsTrue(OutingRules.RanOut(s, OutingItem.Lunch), "다 써도 이름이 남아 지도에서 알릴 수 있다");
            Assert.IsTrue(OutingRules.Make(s, OutingItem.Ladder));
            Assert.IsFalse(OutingRules.Packed(s, OutingItem.Lunch));
            Assert.IsTrue(OutingRules.Ready(s, OutingItem.Snack), "남아 있는 것은 빼지 않는다");
        }

        [Test]
        public void ToolWhosePartCannotBeMadeYetIsLocked()
        {
            var s = new SaveData { Day = 5 };
            s.SetLevel(BuildingId.Ranch, 1);
            Assert.IsFalse(OutingRules.Unlocked(s, OutingItem.EchoStone));
            Assert.IsFalse(OutingRules.Make(s, OutingItem.EchoStone));
        }

        // 먹이 4개로 도시락을 챙겼으면 쓸 때 줄어드는 것도 먹이가 아니라 도시락이다(사용자 12-27)
        [Test]
        public void MakingSpendsPartsAndUsingSpendsTheItem()
        {
            foreach (var i in OutingRules.All)
            {
                var s = Rich();
                s.OpenHabitats.Add((int)HabitatId.Swamp);
                var c = OutingRules.CostOf(i);
                Assert.IsTrue(OutingRules.Make(s, i) && OutingRules.Make(s, i), i.ToString());
                Assert.AreEqual(2, OutingRules.Count(s, i));
                Assert.AreEqual(20 - 2 * c.Amount, RanchWorkRules.PartCount(s, c.Kind));
                Assert.IsTrue(OutingRules.Use(s, i));
                Assert.AreEqual(1, OutingRules.Count(s, i));
                Assert.AreEqual(20 - 2 * c.Amount, RanchWorkRules.PartCount(s, c.Kind), "쓸 때는 부품이 줄지 않는다");
                Assert.IsTrue(OutingRules.Use(s, i));
                Assert.IsFalse(OutingRules.Use(s, i), "다 쓰면 못 쓴다");
            }
        }

        [Test]
        public void TakingOutGivesAllPartsBack()
        {
            var s = Rich();
            OutingRules.Make(s, OutingItem.Lunch);
            OutingRules.Make(s, OutingItem.Lunch);
            Assert.IsTrue(OutingRules.TakeOut(s, OutingItem.Lunch));
            Assert.IsTrue(OutingRules.Packed(s, OutingItem.Lunch));
            Assert.IsTrue(OutingRules.TakeOut(s, OutingItem.Lunch));
            Assert.AreEqual(20, RanchWorkRules.PartCount(s, RanchPart.LabiFood));
            Assert.IsFalse(OutingRules.Packed(s, OutingItem.Lunch));
            Assert.IsFalse(OutingRules.TakeOut(s, OutingItem.Lunch));
            OutingRules.Make(s, OutingItem.Lunch);
            OutingRules.Use(s, OutingItem.Lunch);
            int food = RanchWorkRules.PartCount(s, RanchPart.LabiFood);
            Assert.IsTrue(OutingRules.TakeOut(s, OutingItem.Lunch), "다 쓴 이름은 치울 수 있다");
            Assert.AreEqual(food, RanchWorkRules.PartCount(s, RanchPart.LabiFood), "이미 쓴 것의 부품은 안 돌아온다");
        }

        [Test]
        public void OneKindStopsAtTheLimit()
        {
            var s = Rich();
            RanchWorkRules.AddPart(s, RanchPart.LabiFood, 100);
            for (int i = 0; i < OutingRules.MaxMade; i++) Assert.IsTrue(OutingRules.Make(s, OutingItem.Snack));
            Assert.IsFalse(OutingRules.Make(s, OutingItem.Snack));
        }

        [Test]
        public void WarnsWhenWorkersWouldGoHungry()
        {
            var s = Rich();
            Assert.IsFalse(OutingRules.LeavesWorkersHungry(s, OutingItem.Lunch));
            s.RanchStations.Add(new RanchStation { Kind = (int)StationKind.Garden, WorkerId = 1 });
            s.RanchStations.Add(new RanchStation { Kind = (int)StationKind.Saw, WorkerId = 2 });
            RanchWorkRules.AddPart(s, RanchPart.LabiFood, OutingRules.CostOf(OutingItem.Lunch).Amount - 20);
            Assert.IsTrue(OutingRules.LeavesWorkersHungry(s, OutingItem.Lunch), "먹이밭이 아닌 라비 한 마리 몫이 모자란다");
            Assert.IsTrue(OutingRules.CanMake(s, OutingItem.Lunch), "알리기만 하고 막지는 않는다");
            RanchWorkRules.AddPart(s, RanchPart.LabiFood, 1);
            Assert.IsFalse(OutingRules.LeavesWorkersHungry(s, OutingItem.Lunch));
        }

        // 판자 다리는 막힌 자리가 아니라 물을 건너는 데 쓴다(IsletTests). 진흙은 동료만 건넌다.
        [Test]
        public void ToolOpensOnlyItsOwnGate()
        {
            var s = Rich();
            OutingRules.Make(s, OutingItem.Ladder);
            OutingRules.Make(s, OutingItem.Bridge);
            foreach (GateKind k in Enum.GetValues(typeof(GateKind))) Assert.AreEqual(k == GateKind.HighNest, OutingRules.CanOpen(s, k), k.ToString());
            OutingRules.Use(s, OutingItem.Ladder);
            Assert.IsFalse(OutingRules.CanOpen(s, GateKind.HighNest), "다 쓰면 못 연다");
        }

        [Test]
        public void SnackGivesAGiftTwiceADay()
        {
            var s = Rich();
            for (int i = 0; i < OutingRules.SnackPerDay + 1; i++) OutingRules.Make(s, OutingItem.Snack);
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
            Assert.IsFalse(OutingRules.CanShareSnack(s), "만든 간식을 다 썼다");
            Assert.IsFalse(OutingRules.ShareSnack(s, spec, out gift));
        }

        [Test]
        public void OldSaveStartsWithNothingPacked()
        {
            var s = Rich();
            s.OutingItems = null;
            s.OutingStock = null;
            Assert.AreEqual(0, OutingRules.Count(s, OutingItem.Snack));
            Assert.IsFalse(OutingRules.Packed(s, OutingItem.Snack));
            Assert.IsNotNull(s.OutingItems);
            Assert.IsTrue(OutingRules.Make(s, OutingItem.Snack));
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
