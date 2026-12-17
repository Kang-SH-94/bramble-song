// 역할: 구역 이동 시간 규칙(ZoneTravelRules) 테스트. 어디에 쓰나: EditMode 테스트(Unity 없이 dotnet에서도 돈다).
// 12-17 규칙 바뀜(사용자 결정): 앞 구역으로 돌아가는 길도 시간이 흐른다. 대신 돌아간 지역은 다시 생긴다.
using BrambleSong.Logic;
using NUnit.Framework;

namespace BrambleSong.Tests
{
    public class ZoneTravelRulesTests
    {
        [Test]
        public void EveryZoneMoveCostsTime()
        {
            Assert.IsTrue(ZoneTravelRules.CostsTime(ZoneExitKind.Next));
            Assert.IsTrue(ZoneTravelRules.CostsTime(ZoneExitKind.Side));
            Assert.IsTrue(ZoneTravelRules.CostsTime(ZoneExitKind.Back), "왔던 길로 돌아가도 시간이 흐른다");
            Assert.IsFalse(ZoneTravelRules.CostsTime(ZoneExitKind.Village), "서식지를 나가는 길은 시간이 안 든다");
        }

        [Test]
        public void LateAtNightBackRouteGoesHome()
        {
            int night = 3;
            Assert.IsTrue(ZoneTravelRules.TooLate(ZoneExitKind.Next, night + 1, night));
            Assert.IsTrue(ZoneTravelRules.TooLate(ZoneExitKind.Back, night + 1, night));
            Assert.IsTrue(ZoneTravelRules.GoesHomeInstead(ZoneExitKind.Back, night + 1, night), "밤에 깊은 구역에 갇히지 않게 마을로");
            Assert.IsFalse(ZoneTravelRules.GoesHomeInstead(ZoneExitKind.Next, night + 1, night));
            Assert.IsFalse(ZoneTravelRules.GoesHomeInstead(ZoneExitKind.Back, night, night));
            Assert.IsFalse(ZoneTravelRules.TooLate(ZoneExitKind.Next, night, night));
        }

        [Test]
        public void FastTravelNeedsATimeSlot()
        {
            Assert.IsTrue(ZoneTravelRules.CanFastTravel(3, 3));
            Assert.IsFalse(ZoneTravelRules.CanFastTravel(4, 3));
        }
    }
}
