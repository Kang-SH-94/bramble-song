// 역할: 흔적·시간 도움말 카드 검사 — 신호가 오면 한 번만 뜨고, 다른 카드와 "봤음" 비트가 겹치지 않는다.
using BrambleSong.Logic;
using NUnit.Framework;

namespace BrambleSong.Tests
{
    public class TutorialTraceTimeCardsTests
    {
        [TestCase(TutorialSignal.TraceFound, "tutorial.once.trace", TutorialOnce.TraceIntro)]
        [TestCase(TutorialSignal.WorkTabOpened, "tutorial.once.work", TutorialOnce.WorkIntro)]
        [TestCase(TutorialSignal.CabinRestReady, "tutorial.once.cabin_rest", TutorialOnce.CabinRest)]
        [TestCase(TutorialSignal.ZoneTraveled, "tutorial.once.time", TutorialOnce.TimeIntro)]
        public void SignalShowsCardOnce(TutorialSignal signal, string key, TutorialOnce once)
        {
            var flow = new TutorialFlow(new TutorialData { Stage = TutorialStage.Done });
            Assert.IsTrue(flow.OnSignal(signal));
            Assert.AreEqual(key, flow.Current(TutorialScreen.Habitat).TextKey);
            flow.DismissCard();
            Assert.IsTrue(flow.HasSeen(once));
            Assert.IsFalse(flow.OnSignal(signal), "두 번째는 안 뜬다");
        }

        // 마을로 돌아가라고 할 때 벌써 낮으로 바뀌는데, 시간 도움말은 다음 구역에서야 떴다(사용자 지적 12-26).
        [Test]
        public void TimeCardComesWithFirstReturnHomeHint()
        {
            var flow = new TutorialFlow(new TutorialData { Stage = TutorialStage.Calm });
            flow.StonePending = true;
            flow.OnSignal(TutorialSignal.CompanionJoined);
            flow.OnSignal(TutorialSignal.CalmSucceeded);
            Assert.IsFalse(flow.Tick(0.1f, false, false), "동료 카드보다 먼저 뜨지 않는다");
            flow.OnSignal(TutorialSignal.CompanionCardReady);
            flow.DismissCard();
            Assert.IsFalse(flow.Tick(0.1f, false, false), "돌부터 찾는 동안에는 아직");
            flow.StonePending = false;
            Assert.IsTrue(flow.Tick(0.1f, false, false));
            Assert.AreEqual("tutorial.once.time", flow.Current(TutorialScreen.Habitat).TextKey);
            flow.DismissCard();
            Assert.AreEqual("tutorial.return_home", flow.Current(TutorialScreen.Habitat).TextKey);
            Assert.IsFalse(flow.OnSignal(TutorialSignal.ZoneTraveled), "다음 구역에서 다시 뜨지 않는다");
        }

        [Test]
        public void TimeCardShowsInVillageWhenPlayerLeftBeforeTheHint()
        {
            var flow = new TutorialFlow(new TutorialData { Stage = TutorialStage.ReturnHome, CompanionJoined = true });
            flow.OnSignal(TutorialSignal.CompanionCardReady);
            flow.DismissCard();
            flow.StonePending = true;
            flow.OnScreen(TutorialScreen.Village);
            Assert.AreEqual("tutorial.once.time", flow.Current(TutorialScreen.Village).TextKey);
        }

        [Test]
        public void NewBitsDoNotOverlapOldCards()
        {
            int all = 0, more = 0;
            foreach (TutorialOnce o in System.Enum.GetValues(typeof(TutorialOnce)))
            {
                int b = TutorialFlow.BitOf(o), m = TutorialFlow.MoreBitOf(o);
                if (o != TutorialOnce.None) Assert.IsTrue((b != 0) != (m != 0), o + " 은(는) 두 칸 가운데 꼭 한 칸에 적힌다");
                Assert.AreEqual(0, more & m, o + " 비트가 다른 카드와 겹친다");
                more |= m;
                if (b == 0) continue;
                Assert.AreEqual(0, all & b, o + " 비트가 다른 카드와 겹친다");
                all |= b;
            }
        }
    }
}
