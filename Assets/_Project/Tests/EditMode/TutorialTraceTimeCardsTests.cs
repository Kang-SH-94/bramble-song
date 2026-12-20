// 역할: 흔적·시간 도움말 카드 검사 — 신호가 오면 한 번만 뜨고, 다른 카드와 "봤음" 비트가 겹치지 않는다.
using BrambleSong.Logic;
using NUnit.Framework;

namespace BrambleSong.Tests
{
    public class TutorialTraceTimeCardsTests
    {
        [TestCase(TutorialSignal.TraceFound, "tutorial.once.trace", TutorialOnce.TraceIntro)]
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

        [Test]
        public void NewBitsDoNotOverlapOldCards()
        {
            int all = 0;
            foreach (TutorialOnce o in System.Enum.GetValues(typeof(TutorialOnce)))
            {
                int b = TutorialFlow.BitOf(o);
                if (b == 0) continue;
                Assert.AreEqual(0, all & b, o + " 비트가 다른 카드와 겹친다");
                all |= b;
            }
        }
    }
}
