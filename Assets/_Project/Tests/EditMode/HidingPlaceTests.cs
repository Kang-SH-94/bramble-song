// 역할: 숨는 곳·깊이 규칙 테스트 (서식지마다 덤불 말고 물가·나뭇가지·바위 틈이 섞임, 좋아하는 숨는 곳에 숨기,
//       드문 라비는 2구역부터·전설은 3구역에서만, 2구역에는 늘 돌아다니는 라비).
using System.Collections.Generic;
using BrambleSong.Logic;
using NUnit.Framework;

namespace BrambleSong.Tests
{
    public class HidingPlaceTests
    {
        private static int Count(HabitatSpec zone, SpotKind kind)
        {
            int n = 0;
            for (int i = 0; i < zone.Spots.Length; i++) if (zone.KindOf(i) == kind) n++;
            return n;
        }

        [Test]
        public void EachHabitatMixesItsOwnHidingPlaces()
        {
            for (int z = 0; z < ZoneRules.ZonesPerHabitat; z++)
            {
                // 숲은 나뭇가지, 샘가·늪은 물가, 동굴은 바위 틈. 덤불도 늘 남는다(덤불 놀이가 사라지지 않게).
                Assert.Greater(Count(HabitatCatalog.Zone(HabitatId.Glade, z), SpotKind.Branch), 0, "숲 나뭇가지 " + z);
                Assert.Greater(Count(HabitatCatalog.Zone(HabitatId.Spring, z), SpotKind.Water), 0, "샘가 물가 " + z);
                Assert.Greater(Count(HabitatCatalog.Zone(HabitatId.Swamp, z), SpotKind.Water), 0, "늪 물가 " + z);
                Assert.Greater(Count(HabitatCatalog.Zone(HabitatId.Cave, z), SpotKind.Crevice), 0, "동굴 바위 틈 " + z);
                foreach (var h in new[] { HabitatId.Glade, HabitatId.Spring, HabitatId.Swamp, HabitatId.Cave })
                {
                    var zone = HabitatCatalog.Zone(h, z);
                    Assert.Greater(Count(zone, SpotKind.Bush), zone.Spots.Length / 3, h + " " + z + " 덤불이 너무 적다");
                    Assert.AreEqual(0, Count(zone, SpotKind.Crevice) * (h == HabitatId.Cave ? 0 : 1), h + " 동굴 밖에 바위 틈");
                }
            }
        }

        [Test]
        public void HiddenLabiPrefersItsHidingPlace()
        {
            int checkedCount = 0;
            foreach (var h in new[] { HabitatId.Glade, HabitatId.Spring, HabitatId.Swamp, HabitatId.Cave })
                for (int z = 0; z < ZoneRules.ZonesPerHabitat; z++)
                {
                    var zone = HabitatCatalog.Zone(h, z);
                    for (int day = 1; day <= 12; day++)
                        foreach (var t in new[] { TimeSlot.Morning, TimeSlot.Day, TimeSlot.Evening, TimeSlot.Night })
                        {
                            var ctx = new VisitContext { Day = day, Time = t, Weather = DayRules.WeatherOf(day), Zone = z };
                            var plan = EncounterRules.Plan(zone, ctx);
                            if (plan.TargetId == null) continue;
                            var want = ZoneRules.PreferredSpot(plan.TargetId);
                            if (want == SpotKind.Bush || Count(zone, want) == 0) continue;
                            int i = System.Array.FindIndex(zone.Spots, s => s.X == plan.TargetSpot.X && s.Y == plan.TargetSpot.Y);
                            Assert.AreEqual(want, zone.KindOf(i), h + " " + z + " " + plan.TargetId + " 좋아하는 곳에 숨지 않았다");
                            checkedCount++;
                        }
                }
            Assert.Greater(checkedCount, 0, "좋아하는 숨는 곳을 고른 경우가 한 번도 없다");
        }

        [Test]
        public void RareLabiLiveDeeperIn()
        {
            MonsterSpec rare = null, legend = null, common = null;
            foreach (var s in MonsterCatalog.All.Values)
            {
                if (s.IsLegend) legend = legend ?? s;
                else if (s.IsRare) rare = rare ?? s;
                else common = common ?? s;
            }
            Assert.AreEqual(0, EncounterRules.MinZoneOf(common));
            Assert.AreEqual(1, EncounterRules.MinZoneOf(rare));
            Assert.AreEqual(2, EncounterRules.MinZoneOf(legend));
            var shallow = new VisitContext { Day = 1, Time = TimeSlot.Day, Weather = Weather.Sun, Zone = 0 };
            var why = EncounterRules.Eligibility(rare, rare.Habitats[0], shallow);
            Assert.Contains(AbsenceReason.TooShallow, why);
            // 지도 정찰(구역 모름)에서는 깊이를 따지지 않는다.
            var scout = new VisitContext { Day = 1, Time = TimeSlot.Day, Weather = Weather.Sun };
            Assert.IsFalse(EncounterRules.Eligibility(rare, rare.Habitats[0], scout).Contains(AbsenceReason.TooShallow));
            Assert.IsFalse(TrailRules.CanLead(rare, rare.Habitats[0], shallow), "깊이 때문에 못 나온 라비는 흔적 길로 이끌지 않는다");
        }

        [Test]
        public void SecondZoneAlwaysHasRoamingLabi()
        {
            foreach (var h in new[] { HabitatId.Glade, HabitatId.Spring, HabitatId.Swamp, HabitatId.Cave })
            {
                var zone = HabitatCatalog.Zone(h, HabitatEventRules.RoamingZone);
                var layout = HabitatLayout.Generate(zone);
                for (int day = 1; day <= 5; day++)
                    foreach (var t in new[] { TimeSlot.Morning, TimeSlot.Day, TimeSlot.Evening, TimeSlot.Night })
                    {
                        var ctx = new VisitContext { Day = day, Time = t, Weather = DayRules.WeatherOf(day), Zone = zone.Zone };
                        var ev = HabitatEventRules.Plan(zone, layout, ctx, new List<GridPoint>());
                        Assert.IsNotNull(ev, h + " " + day + " " + t + " 2구역에 돌아다니는 라비가 없다");
                        bool bright = t == TimeSlot.Morning || t == TimeSlot.Day;
                        Assert.AreEqual(bright ? HabitatEventKind.PassingHerd : HabitatEventKind.FireflyChoir, ev.Kind, h + " " + t);
                    }
            }
        }
    }
}
