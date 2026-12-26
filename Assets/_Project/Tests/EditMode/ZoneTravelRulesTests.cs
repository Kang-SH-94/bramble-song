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

        [Test]
        public void StayingInThisAreaAlwaysMovesTimeForward()
        {
            // 지금 지역에서 시간만 보낼 방법이 없던 지적. 도시락을 쓴 나들이(다음 시간대 = 지금)에서도 눌렀으면 꼭 흐른다.
            int night = (int)TimeSlot.Night;
            Assert.AreEqual(1, ZoneTravelRules.StaySlot(0, 1, night), "아침 → 낮");
            Assert.AreEqual(night, ZoneTravelRules.StaySlot(2, 3, night), "저녁 → 밤");
            Assert.AreEqual(2, ZoneTravelRules.StaySlot(1, 1, night), "도시락을 쓴 낮 → 저녁");
            Assert.AreEqual(-1, ZoneTravelRules.StaySlot(night, night + 1, night), "밤에는 더 흐를 시간이 없다");
            Assert.AreEqual(-1, ZoneTravelRules.StaySlot(night, night, night), "도시락을 쓴 밤도 마찬가지");
        }

        [Test]
        public void ExitSaysVillageExactlyWhenItLeadsThere()
        {
            // 길 안내 글과 실제 이동이 LeadsToVillage 하나를 쓴다. 밤에 마을로 가는 앞 구역 길에 구역 이름이 적혔던 버그.
            int last = (int)TimeSlot.Night;
            Assert.IsTrue(ZoneTravelRules.LeadsToVillage(ZoneExitKind.Village, 1, last, false), "1구역 아래 길");
            Assert.IsTrue(ZoneTravelRules.LeadsToVillage(ZoneExitKind.Village, last + 1, last, true), "별빛 숲 나가는 길");
            Assert.IsTrue(ZoneTravelRules.LeadsToVillage(ZoneExitKind.Back, last + 1, last, false), "밤에 앞 구역 길");
            Assert.IsFalse(ZoneTravelRules.LeadsToVillage(ZoneExitKind.Back, last, last, false), "시간이 남은 앞 구역 길");
            Assert.IsFalse(ZoneTravelRules.LeadsToVillage(ZoneExitKind.Back, last + 1, last, true), "별빛 숲 안쪽끼리");
            Assert.IsFalse(ZoneTravelRules.LeadsToVillage(ZoneExitKind.Next, last + 1, last, false), "더 깊은 길");
        }

        [Test]
        public void OnlyFirstZonesConnectToVillage()
        {
            foreach (HabitatId h in System.Enum.GetValues(typeof(HabitatId)))
                for (int z = 0; z < ZoneRules.ZonesPerHabitat; z++)
                {
                    bool village = false;
                    foreach (var e in HabitatCatalog.Zone(h, z).Exits) if (e.Kind == ZoneExitKind.Village) village = true;
                    Assert.AreEqual(z == 0, village, h + " " + (z + 1) + "구역");
                }
        }
    }
}
