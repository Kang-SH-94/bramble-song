// 역할: 구역 이동 시간 규칙(ZoneTravelRules) 테스트. 어디에 쓰나: EditMode 테스트(Unity 없이 dotnet에서도 돈다).
using BrambleSong.Logic;
using NUnit.Framework;

namespace BrambleSong.Tests
{
    public class ZoneTravelRulesTests
    {
        [Test]
        public void GoingDeeperCostsTimeButGoingBackDoesNot()
        {
            Assert.IsTrue(ZoneTravelRules.CostsTime(ZoneExitKind.Next));
            Assert.IsTrue(ZoneTravelRules.CostsTime(ZoneExitKind.Side));
            Assert.IsFalse(ZoneTravelRules.CostsTime(ZoneExitKind.Back), "왔던 길로 돌아가면 시간이 흐르지 않는다");
        }

        [Test]
        public void BackRouteIsOpenLateAtNight()
        {
            int night = 3;
            Assert.IsTrue(ZoneTravelRules.TooLate(ZoneExitKind.Next, night + 1, night));
            Assert.IsFalse(ZoneTravelRules.TooLate(ZoneExitKind.Back, night + 1, night));
            Assert.IsFalse(ZoneTravelRules.TooLate(ZoneExitKind.Next, night, night));
        }
    }
}
