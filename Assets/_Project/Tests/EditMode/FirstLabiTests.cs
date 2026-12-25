// 역할: 아직 라비를 못 길들인 플레이어의 서식지 방문에 입구 가까운 라비가 꼭 하나 숨는지 확인한다.
// 붙이는 곳: 없음 (EditMode 테스트).
using System.Collections.Generic;
using BrambleSong.Logic;
using NUnit.Framework;

namespace BrambleSong.Tests
{
    public class FirstLabiTests
    {
        private static HabitatSpec FirstZone(HabitatId h)
        {
            return ZoneRules.Enabled ? HabitatCatalog.Zone(h, 0) : HabitatCatalog.Get(h);
        }

        private static VisitContext NewPlayer(int day, TimeSlot time, Weather weather)
        {
            return new VisitContext { Day = day, Time = time, Weather = weather, Zone = 0 };
        }

        [Test]
        public void EveryFirstVisitHasACalmableLabiNearTheEntrance()
        {
            var flute = new List<Instrument> { Instrument.Flute };
            foreach (HabitatId h in System.Enum.GetValues(typeof(HabitatId)))
            {
                var habitat = FirstZone(h);
                foreach (TimeSlot t in System.Enum.GetValues(typeof(TimeSlot)))
                    foreach (Weather w in System.Enum.GetValues(typeof(Weather)))
                        for (int day = 1; day <= 6; day++)
                        {
                            var ctx = NewPlayer(day, t, w);
                            var plan = EncounterRules.Plan(habitat, ctx);
                            FirstLabiRules.Apply(plan, habitat, ctx, flute);
                            string where = h + " " + t + " " + w + " " + day + "일째";
                            Assert.IsNotNull(plan.TargetId, where + ": 숨은 라비가 없어요");
                            var spec = MonsterCatalog.Get(plan.TargetId);
                            Assert.AreEqual(Instrument.Flute, spec.LikedInstrument, where + ": 가진 피리로 달랠 수 없어요");
                            Assert.IsFalse(spec.IsRare || spec.IsFierce || spec.IsLegend, where);
                            Assert.IsNull(plan.FierceId, where + ": 처음 달래는데 사나운 라비가 나와요");
                            Assert.AreEqual(FirstLabiRules.NearSpot(habitat, ZoneRules.PreferredSpot(spec.Id)), plan.TargetSpot, where);
                            // 덤불 자리마다 숨은 라비나 흔적이 정확히 하나: 자리 수가 그대로다.
                            Assert.AreEqual(habitat.Spots.Length, plan.Traces.Count + 1, where + ": 덤불 수가 바뀌었어요");
                            foreach (var tr in plan.Traces)
                                Assert.IsFalse(tr.Spot.X == plan.TargetSpot.X && tr.Spot.Y == plan.TargetSpot.Y, where + ": 흔적과 겹쳐요");
                        }
            }
        }

        [Test]
        public void FirstDaysHideOnlyLabiTheFluteCanCall()
        {
            // 둘째 날 아침 빈터 1구역에 하프를 좋아하는 나비가 숨어, 하프가 없는 새 플레이어가 덤불을 찾고도 부를 수 없던 문제.
            var flute = new List<Instrument> { Instrument.Flute };
            bool changed = false;
            for (int day = 1; day <= FirstLabiRules.CallableDays; day++)
                foreach (TimeSlot t in System.Enum.GetValues(typeof(TimeSlot)))
                    for (int z = 0; z < 3; z++)
                    {
                        var habitat = HabitatCatalog.Zone(HabitatId.Glade, z);
                        var ctx = new VisitContext { Day = day, Time = t, Weather = DayRules.WeatherOf(day), Zone = z, ShepherdLevel = 2 };
                        ctx.CaughtSpecies.Add("mouse");
                        var plan = EncounterRules.Plan(habitat, ctx);
                        string before = plan.TargetId;
                        var spot = plan.TargetSpot;
                        FirstLabiRules.KeepCallable(plan, habitat, ctx, flute);
                        string where = day + "일째 " + t + " " + (z + 1) + "구역";
                        var spec = MonsterCatalog.Get(plan.TargetId);
                        Assert.IsTrue(spec.IsRare || spec.LikedInstrument == Instrument.Flute, where + ": " + plan.TargetId);
                        Assert.AreEqual(0, EncounterRules.Eligibility(spec, HabitatId.Glade, ctx).Count, where + ": 지금 나올 수 없는 라비");
                        Assert.AreEqual(spot, plan.TargetSpot, where);
                        if (before != plan.TargetId) changed = true;
                    }
            Assert.IsTrue(changed, "바꿀 것이 없었다면 이 테스트는 아무것도 지키지 않는다");
        }

        [Test]
        public void AfterTheFirstDaysOrWithTheInstrumentNothingChanges()
        {
            var habitat = HabitatCatalog.Zone(HabitatId.Glade, 0);
            var ctx = new VisitContext { Day = 2, Time = TimeSlot.Morning, Weather = DayRules.WeatherOf(2), Zone = 0, ShepherdLevel = 2 };
            var plan = new VisitPlan { TargetId = "butterfly" };
            FirstLabiRules.KeepCallable(plan, habitat, ctx, new List<Instrument> { Instrument.Flute, Instrument.Harp });
            Assert.AreEqual("butterfly", plan.TargetId);
            ctx.Day = FirstLabiRules.CallableDays + 1;
            FirstLabiRules.KeepCallable(plan, habitat, ctx, new List<Instrument> { Instrument.Flute });
            Assert.AreEqual("butterfly", plan.TargetId);
        }

        [Test]
        public void NearSpotIsCloseToTheEntrance()
        {
            foreach (HabitatId h in System.Enum.GetValues(typeof(HabitatId)))
            {
                var habitat = FirstZone(h);
                var p = FirstLabiRules.NearSpot(habitat, SpotKind.Bush);
                int d = System.Math.Abs(p.X - habitat.Entrance.X) + System.Math.Abs(p.Y - habitat.Entrance.Y);
                Assert.GreaterOrEqual(d, FirstLabiRules.MinDistanceFromEntrance, h.ToString());
                Assert.LessOrEqual(d, 20, h + ": 입구에서 너무 멀어요");
            }
        }

        [Test]
        public void AfterTheFirstTameVisitsAreLeftAlone()
        {
            var habitat = FirstZone(HabitatId.Glade);
            var ctx = NewPlayer(3, TimeSlot.Night, Weather.Rain);
            ctx.CaughtSpecies = new List<string> { "mouse" };
            var before = EncounterRules.Plan(habitat, ctx);
            var after = EncounterRules.Plan(habitat, ctx);
            FirstLabiRules.Apply(after, habitat, ctx, new List<Instrument> { Instrument.Flute });
            Assert.AreEqual(before.TargetId, after.TargetId);
            Assert.AreEqual(before.FierceId, after.FierceId);
            Assert.AreEqual(before.Traces.Count, after.Traces.Count);
        }

        [Test]
        public void DeeperZonesAreLeftAlone()
        {
            if (!ZoneRules.Enabled) return;
            var habitat = HabitatCatalog.Zone(HabitatId.Glade, 1);
            Assert.IsFalse(FirstLabiRules.Applies(NewPlayer(1, TimeSlot.Morning, Weather.Sun), habitat));
        }
    }
}
