// 역할: 시간 바뀜 하늘 띠 규칙(SkyArcRules) 테스트. 해·달이 늘 앞으로 움직이고, 밤에는 달만 보이는지 확인한다.
using BrambleSong.Logic;
using NUnit.Framework;

namespace BrambleSong.Tests
{
    public class SkyArcTests
    {
        [Test]
        public void FirstScreenOfPlayDoesNotAnimate()
        {
            Assert.IsFalse(SkyArcRules.ShouldAnimate(-1, TimeSlot.Night));
            Assert.IsFalse(SkyArcRules.ShouldAnimate((int)TimeSlot.Day, TimeSlot.Day));
            Assert.IsTrue(SkyArcRules.ShouldAnimate((int)TimeSlot.Day, TimeSlot.Evening));
        }

        [Test]
        public void BodiesAlwaysMoveForwardEvenAcrossMidnight()
        {
            foreach (TimeSlot from in System.Enum.GetValues(typeof(TimeSlot)))
                foreach (TimeSlot to in System.Enum.GetValues(typeof(TimeSlot)))
                {
                    if (from == to) continue;
                    float s, e;
                    SkyArcRules.Span(from, to, out s, out e);
                    Assert.Greater(e, s, from + " → " + to);
                    Assert.LessOrEqual(e - s, 2f, from + " → " + to);
                }
        }

        [Test]
        public void DaySlotsShowSunAndNightShowsMoon()
        {
            foreach (var slot in new[] { TimeSlot.Morning, TimeSlot.Day, TimeSlot.Evening })
            {
                Assert.IsTrue(SkyArcRules.Sun(SkyArcRules.AngleOf(slot)).Visible, slot.ToString());
                Assert.IsFalse(SkyArcRules.Moon(SkyArcRules.AngleOf(slot)).Visible, slot.ToString());
            }
            float night = SkyArcRules.AngleOf(TimeSlot.Night);
            Assert.IsFalse(SkyArcRules.Sun(night).Visible);
            Assert.IsTrue(SkyArcRules.Moon(night).Visible);
        }

        [Test]
        public void NightSkyIsDarkButNotBlack()
        {
            float r, g, b;
            SkyArcRules.SkyColor(1.5f, out r, out g, out b);
            Assert.Less(r + g + b, 1f);
            Assert.Greater(r + g + b, 0.3f);
            SkyArcRules.SkyColor(0.5f, out r, out g, out b);
            Assert.Greater(r + g + b, 1.5f);
        }

        [Test]
        public void EaseStaysInRange()
        {
            Assert.AreEqual(0f, SkyArcRules.Ease(-1f));
            Assert.AreEqual(1f, SkyArcRules.Ease(2f));
            Assert.AreEqual(0.5f, SkyArcRules.Ease(0.5f), 1e-5f);
        }
    }
}
