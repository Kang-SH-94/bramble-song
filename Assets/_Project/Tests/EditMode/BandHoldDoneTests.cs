// 역할: 공연의 긴 노트를 끝까지 눌렀을 때 효과·소리가 읽는 시각(HoldDoneAt)을 검사한다. 어디에 쓰나: EditMode 테스트(Unity 없이 dotnet에서도 돈다).
// 왜: 끝까지 계속 누르고 있으면 터지는 효과가 아예 안 나왔다(키를 뗀 순간에만 알렸다).
using System.Collections.Generic;
using BrambleSong.Logic;
using NUnit.Framework;

namespace BrambleSong.Tests
{
    public class BandHoldDoneTests
    {
        private const double Start = 1.0, End = 2.0;

        private static BandPlaySession New()
        {
            return new BandPlaySession(new List<BandChartNote> { new BandChartNote { Step = 4, Lane = 1, HoldSteps = 4 } }, 0.25);
        }

        [Test]
        public void KeepingTheKeyDownStillTellsTheEnd()
        {
            var s = New();
            s.Press(1, Start);
            Assert.AreEqual(0, s.HoldingNote(1));
            Assert.Less(s.HoldDoneAt(1), 0, "아직 끝나지 않았다");
            s.Tick(End + 0.01);
            Assert.AreEqual(1, s.HoldDone);
            Assert.AreEqual(End, s.HoldDoneAt(1), 1e-9);
            Assert.AreEqual(-1, s.HoldingNote(1));
        }

        [Test]
        public void ReleasingALittleEarlyEndsOnTheSameBeat()
        {
            var s = New();
            s.Press(1, Start);
            Assert.AreEqual(BandJudge.HoldDone, s.Release(1, End - 0.05));
            Assert.AreEqual(End, s.HoldDoneAt(1), 1e-9, "효과는 노트가 끝나는 박에 난다");
        }

        [Test]
        public void BreakingTheHoldTellsNothing()
        {
            var s = New();
            s.Press(1, Start);
            Assert.AreEqual(BandJudge.HoldBroken, s.Release(1, Start + 0.4));
            s.Tick(End + 0.1);
            Assert.Less(s.HoldDoneAt(1), 0);
        }
    }
}
