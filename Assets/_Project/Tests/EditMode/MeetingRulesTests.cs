// 역할: 라비를 못 만나고 돌아오는 일을 막는 규칙(MeetingRules) 테스트: 빈 시간대, 새 서식지 첫 만남, 이어서 헛걸음.
// 붙이는 곳: 없음 (EditMode 테스트).
using System;
using System.Collections.Generic;
using BrambleSong.Logic;
using NUnit.Framework;

namespace BrambleSong.Tests
{
    public class MeetingRulesTests
    {
        private static readonly HabitatId[] Main = { HabitatId.Glade, HabitatId.Spring, HabitatId.Swamp, HabitatId.Cave };

        /// <summary>그 서식지가 막 열렸을 때 가진 악기(HabitatUnlockRules: 샘가는 하프, 늪은 북).</summary>
        private static List<Instrument> OwnedAt(HabitatId h)
        {
            if (h == HabitatId.Glade) return new List<Instrument> { Instrument.Flute };
            if (h == HabitatId.Spring) return new List<Instrument> { Instrument.Flute, Instrument.Harp };
            return new List<Instrument> { Instrument.Flute, Instrument.Harp, Instrument.Drum };
        }

        private static VisitContext Ctx(HabitatId h, int zone, int day, TimeSlot t, Weather w)
        {
            var c = new VisitContext { Day = day, Time = t, Weather = w, Zone = zone, ShepherdLevel = RegionPlan.UnlockLevel((int)h) };
            foreach (var id in new[] { "mouse", "squirrel", "moth", "fox", "bird" }) c.CaughtSpecies.Add(id);
            return c;
        }

        private static void EachVisit(Action<HabitatId, HabitatSpec, VisitContext, string> check)
        {
            foreach (var h in Main)
                for (int z = 0; z < ZoneRules.ZonesPerHabitat; z++)
                    foreach (TimeSlot t in Enum.GetValues(typeof(TimeSlot)))
                        foreach (Weather w in Enum.GetValues(typeof(Weather)))
                            for (int day = 5; day <= 8; day++)
                                check(h, HabitatCatalog.Zone(h, z), Ctx(h, z, day, t, w), h + " " + (z + 1) + "구역 " + t + " " + w + " " + day + "일째");
        }

        private static void AssertEachBushHasOne(HabitatSpec zone, VisitPlan plan, string where)
        {
            Assert.AreEqual(zone.Spots.Length, plan.Traces.Count + 1, where + ": 덤불 수가 바뀌었어요");
            var seen = new HashSet<int> { plan.TargetSpot.X * 1000 + plan.TargetSpot.Y };
            foreach (var t in plan.Traces)
            {
                Assert.IsTrue(seen.Add(t.Spot.X * 1000 + t.Spot.Y), where + ": 한 덤불에 둘이 겹쳐요");
                Assert.AreNotEqual(plan.TargetId, t.SpeciesId, where + ": 숨어 있는 라비가 다른 때 오라고 해요");
            }
        }

        [Test]
        public void SpringEveningWasEmptyBeforeAndIsNotNow()
        {
            // 사용자가 겪은 자리: 안개 낀 저녁 샘가 1·2구역에 나올 라비가 0종이었다.
            var zone = HabitatCatalog.Zone(HabitatId.Spring, 1);
            var ctx = Ctx(HabitatId.Spring, 1, 7, TimeSlot.Evening, Weather.Fog);
            var plan = EncounterRules.Plan(zone, ctx);
            Assert.IsNull(plan.TargetId);
            var help = MeetingRules.Apply(plan, zone, ctx, OwnedAt(HabitatId.Spring), false, 0, zone.Entrance);
            Assert.IsNotNull(plan.TargetId);
            Assert.AreEqual(MeetingHelp.Filled, help);
        }

        [Test]
        public void EveryZoneAlwaysHidesSomeone()
        {
            EachVisit((h, zone, ctx, where) =>
            {
                var plan = EncounterRules.Plan(zone, ctx);
                string before = plan.TargetId;
                var spot = plan.TargetSpot;
                MeetingRules.Apply(plan, zone, ctx, OwnedAt(h), false, 0, zone.Entrance);
                Assert.IsNotNull(plan.TargetId, where);
                AssertEachBushHasOne(zone, plan, where);
                if (before != null)
                {
                    // 이미 있던 라비는 한 번 헛걸음하기 전에는 종도 자리도 그대로다.
                    Assert.AreEqual(before, plan.TargetId, where);
                    Assert.AreEqual(spot, plan.TargetSpot, where);
                    return;
                }
                var s = MonsterCatalog.Get(plan.TargetId);
                Assert.IsFalse(s.IsRare || s.IsFierce || s.IsLegend || s.Grade > MeetingRules.MaxGrade, where + ": 귀한 라비가 대신 나왔어요 " + s.Id);
                Assert.Contains(s.LikedInstrument, OwnedAt(h), where);
            });
        }

        [Test]
        public void FirstTimeInAHabitatMeetsANewCallableLabiNearby()
        {
            EachVisit((h, zone, ctx, where) =>
            {
                if (h == HabitatId.Glade) return; // 빈터 첫 만남은 FirstLabiRules가 맡는다
                var plan = EncounterRules.Plan(zone, ctx);
                var help = MeetingRules.Apply(plan, zone, ctx, OwnedAt(h), true, 0, zone.Entrance);
                var s = MonsterCatalog.Get(plan.TargetId);
                Assert.IsFalse(ctx.CaughtSpecies.Contains(s.Id), where + ": 이미 친구인 라비예요 " + s.Id);
                Assert.Contains(s.LikedInstrument, OwnedAt(h), where);
                Assert.AreNotEqual(MeetingHelp.None, help & MeetingHelp.Newcomer, where);
                Assert.AreNotEqual(MeetingHelp.None, help & MeetingHelp.Nearby, where);
                Assert.IsNull(plan.FierceId, where);
                Assert.AreEqual(FirstLabiRules.NearSpot(zone, ZoneRules.PreferredSpot(s.Id)), plan.TargetSpot, where);
                AssertEachBushHasOne(zone, plan, where);
            });
        }

        [Test]
        public void AfterAMissTheNextZoneIsCallableAndNearby()
        {
            // 하프가 없을 때 나비가 이어서 숨으면 며칠째 못 부른다: 한 번 헛걸음하면 부를 수 있는 라비가 가까이 온다.
            var flute = OwnedAt(HabitatId.Glade);
            for (int z = 0; z < 3; z++)
                for (int day = 5; day <= 30; day++)
                    foreach (TimeSlot t in Enum.GetValues(typeof(TimeSlot)))
                    {
                        var zone = HabitatCatalog.Zone(HabitatId.Glade, z);
                        var ctx = Ctx(HabitatId.Glade, z, day, t, DayRules.WeatherOf(day));
                        var plan = EncounterRules.Plan(zone, ctx);
                        var help = MeetingRules.Apply(plan, zone, ctx, flute, false, MeetingRules.HelpAfterMisses, zone.Entrance);
                        string where = day + "일째 " + t + " " + (z + 1) + "구역";
                        Assert.Contains(MonsterCatalog.Get(plan.TargetId).LikedInstrument, flute, where);
                        Assert.AreNotEqual(MeetingHelp.None, help & MeetingHelp.Nearby, where);
                        AssertEachBushHasOne(zone, plan, where);
                    }
        }

        [Test]
        public void RareLabiIsNeverSwappedOrPointedAt()
        {
            var zone = HabitatCatalog.Zone(HabitatId.Spring, 1);
            var ctx = Ctx(HabitatId.Spring, 1, 5, TimeSlot.Night, Weather.Sun);
            var plan = new VisitPlan { TargetId = "deer", TargetSpot = zone.Spots[3] };
            var help = MeetingRules.Apply(plan, zone, ctx, OwnedAt(HabitatId.Spring), false, 5, zone.Entrance);
            Assert.AreEqual("deer", plan.TargetId);
            Assert.AreEqual(zone.Spots[3], plan.TargetSpot);
            Assert.AreEqual(MeetingHelp.None, help);
        }

        [Test]
        public void LabiThatFledTodayDoesNotComeBack()
        {
            var zone = HabitatCatalog.Zone(HabitatId.Spring, 0);
            for (int day = 5; day <= 25; day++)
            {
                var ctx = Ctx(HabitatId.Spring, 0, day, TimeSlot.Evening, Weather.Fog);
                ctx.FledToday.Add(EncounterRules.FledKey(HabitatId.Spring, "snail"));
                var plan = EncounterRules.Plan(zone, ctx);
                MeetingRules.Apply(plan, zone, ctx, OwnedAt(HabitatId.Spring), false, 0, zone.Entrance);
                Assert.IsNotNull(plan.TargetId);
                Assert.AreNotEqual("snail", plan.TargetId);
            }
        }

        [Test]
        public void NewcomerLastsUntilALabiOfThatHabitatIsMet()
        {
            var save = new SaveData();
            save.DexFor("mouse").Caught = true;
            save.DexFor("bird").Caught = true; // 빈터에서도 사는 라비라 샘가를 안다는 뜻이 아니다
            Assert.IsFalse(MeetingRules.IsNewcomer(save, HabitatId.Glade));
            Assert.IsTrue(MeetingRules.IsNewcomer(save, HabitatId.Spring));
            // 가 보기만 하고 못 만난 저장(사용자)은 다음 방문에도 도움을 받는다.
            ZoneMemoryRules.MarkVisited(save, HabitatId.Spring, 0);
            ZoneMemoryRules.MarkVisited(save, HabitatId.Spring, 1);
            Assert.IsTrue(MeetingRules.IsNewcomer(save, HabitatId.Spring));
            ZoneMemoryRules.RecordMet(save, HabitatId.Spring, 1, "otter");
            Assert.IsFalse(MeetingRules.IsNewcomer(save, HabitatId.Spring));
        }

        [Test]
        public void MissStreakCountsZonesAndResetsWhenMet()
        {
            var save = new SaveData();
            Assert.AreEqual(0, MeetingRules.Enter(save));
            Assert.AreEqual(1, MeetingRules.Enter(save));
            MeetingRules.Met(save);
            Assert.AreEqual(0, MeetingRules.Enter(save));
        }
    }
}
