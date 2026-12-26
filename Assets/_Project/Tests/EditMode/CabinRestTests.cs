// 역할: 오두막에서 시간대를 골라 쉬는 규칙 검사 — 뒤 시간대만 고를 수 있는지, 쉰 뒤에도 그 시간대에 나갈 수 있는지, 저녁 약속이 쉬는 동안 사라지지 않는지.
using BrambleSong.Logic;
using NUnit.Framework;

namespace BrambleSong.Tests
{
    public class CabinRestTests
    {
        [Test]
        public void EveryLaterTimeOfTodayCanBePicked()
        {
            for (int next = 0; next <= 4; next++)
                for (int slot = 0; slot < CabinRestRules.SlotCount; slot++)
                    Assert.AreEqual(slot > next, CabinRestRules.CanRest((TimeSlot)slot, next, false), "지금 " + next + " → " + slot);
        }

        [Test]
        public void ExactlyOneTimeIsNow()
        {
            for (int next = 0; next <= 4; next++)
            {
                int now = 0;
                for (int slot = 0; slot < CabinRestRules.SlotCount; slot++)
                    if (CabinRestRules.StateOf((TimeSlot)slot, next, false) == RestChoice.Now) now++;
                Assert.AreEqual(1, now, "지금 " + next);
            }
            Assert.AreEqual(RestChoice.Now, CabinRestRules.StateOf(TimeSlot.Night, 4, false), "밤 나들이를 마쳐도 마을은 밤");
        }

        [Test]
        public void SkippedTripsPlusLeftTripsStayTheSame()
        {
            for (int next = 0; next < 4; next++)
                for (int slot = next + 1; slot < CabinRestRules.SlotCount; slot++)
                    Assert.AreEqual(4 - next, CabinRestRules.TripsSkipped((TimeSlot)slot, next) + (4 - slot), "쉰 뒤에도 그 시간대 나들이는 남는다");
        }

        [Test]
        public void TutorialFirstTripCannotBeSkipped()
        {
            for (int slot = 0; slot < CabinRestRules.SlotCount; slot++)
                Assert.IsFalse(CabinRestRules.CanRest((TimeSlot)slot, 0, true));
        }

        [Test]
        public void RestingUntilEveningMeetsSosoAndNightStillDoes()
        {
            var save = new SaveData { Day = 4, LetterStep = (int)LetterStep.Evening, LetterDay = 3 };
            Assert.AreEqual(DuskPromise.None, DuskPromiseRules.WaitingNow(save, (int)TimeSlot.Morning));
            foreach (var slot in new[] { TimeSlot.Evening, TimeSlot.Night })
            {
                Assert.IsTrue(CabinRestRules.CanRest(slot, (int)TimeSlot.Morning, false));
                Assert.AreEqual(DuskPromise.SosoLetter, DuskPromiseRules.WaitingNow(save, (int)slot), slot + "까지 쉬어도 약속을 놓치지 않는다");
            }
        }
    }
}
