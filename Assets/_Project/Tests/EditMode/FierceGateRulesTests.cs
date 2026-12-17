// 역할: 첫 서식지(빈터·샘가)에 사나운 라비가 목동 Lv5 전에는 나오지 않는지 확인한다.
// 버그 재현: 초반에 ★5 사나운 라비가 나와 힘들게 싸우고도 테이밍하지 못했다(12-17 사용자 지적).
using BrambleSong.Logic;
using NUnit.Framework;

namespace BrambleSong.Tests
{
    public class FierceGateRulesTests
    {
        private static int FierceCount(HabitatId h, int level)
        {
            int count = 0;
            for (int day = 1; day <= 60; day++)
            {
                var ctx = new VisitContext { Day = day, Time = TimeSlot.Night, ShepherdLevel = level };
                if (EncounterRules.Plan(HabitatCatalog.Get(h), ctx).FierceId != null) count++;
            }
            return count;
        }

        [Test]
        public void EarlyHabitatsHaveNoFierceBeforeLevelFive()
        {
            Assert.AreEqual(0, FierceCount(HabitatId.Glade, 1));
            Assert.AreEqual(0, FierceCount(HabitatId.Spring, 4));
        }

        [Test]
        public void EarlyHabitatsGetFierceFromLevelFive()
        {
            Assert.Greater(FierceCount(HabitatId.Glade, 5), 0);
            Assert.Greater(FierceCount(HabitatId.Spring, 5), 0);
        }

        [Test]
        public void LaterHabitatsKeepFierceAtAnyLevel()
        {
            Assert.Greater(FierceCount(HabitatId.Swamp, 1), 0);
            Assert.IsTrue(FierceGateRules.Allows(HabitatId.Cave, 1));
        }

        [Test]
        public void LevelDoesNotChangeTheRestOfThePlan()
        {
            // 같은 씨앗이면 숨은 라비·흔적은 레벨과 상관없이 같아야 한다(버그 재현용).
            var low = EncounterRules.Plan(HabitatCatalog.Get(HabitatId.Glade), new VisitContext { Day = 7, Time = TimeSlot.Night, ShepherdLevel = 1 });
            var high = EncounterRules.Plan(HabitatCatalog.Get(HabitatId.Glade), new VisitContext { Day = 7, Time = TimeSlot.Night, ShepherdLevel = 10 });
            Assert.AreEqual(high.TargetId, low.TargetId);
            Assert.AreEqual(high.Traces.Count, low.Traces.Count);
        }
    }
}
