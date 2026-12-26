// 역할: 서식지 흔적 길 규칙 테스트 (흔적 자리, 끝 덤불, 하루 한 번, 저장 옮기기).
using System.Collections.Generic;
using BrambleSong.Logic;
using NUnit.Framework;

namespace BrambleSong.Tests
{
    public class TrailRulesTests
    {
        private static VisitContext Ctx(int day, TimeSlot t)
        {
            return new VisitContext
            {
                Day = day, Time = t, Weather = DayRules.WeatherOf(day),
                CompanionSpecies = new List<string> { "bear" },
                RanchAreas = new List<RanchArea> { RanchArea.Water },
            };
        }

        private static IEnumerable<TrailPlan> AllPlans()
        {
            foreach (var h in HabitatCatalog.All.Values)
            {
                var layout = HabitatLayout.Generate(h);
                for (int day = 1; day <= 30; day++)
                    for (int t = 0; t < 4; t++)
                    {
                        var ctx = Ctx(day, (TimeSlot)t);
                        var visit = EncounterRules.Plan(h, ctx);
                        var p = TrailRules.Plan(h, layout, ctx, visit, false);
                        if (p != null) yield return p;
                    }
            }
        }

        // 못 이기고 떠난 첫 우두머리를 운으로 잃지 않게, 기다리는 동안은 언제 와도 흔적 길이 난다.
        [Test]
        public void WaitingBossTrailAppearsOnEveryVisit()
        {
            foreach (var h in HabitatCatalog.All.Values)
            {
                var layout = HabitatLayout.Generate(h);
                for (int day = 1; day <= 30; day++)
                    for (int t = 0; t < 4; t++)
                    {
                        var ctx = Ctx(day, (TimeSlot)t);
                        Assert.IsNotNull(TrailRules.PlanWaiting(h, layout, ctx, EncounterRules.Plan(h, ctx)), h.Id + " " + day + " " + t);
                    }
            }
        }

        [Test]
        public void MarksAreWalkableAndSpacedFromBushes()
        {
            int count = 0;
            foreach (var h in HabitatCatalog.All.Values)
            {
                var layout = HabitatLayout.Generate(h);
                for (int day = 1; day <= 30; day++)
                    for (int t = 0; t < 4; t++)
                    {
                        var ctx = Ctx(day, (TimeSlot)t);
                        var visit = EncounterRules.Plan(h, ctx);
                        var p = TrailRules.Plan(h, layout, ctx, visit, false);
                        if (p == null) continue;
                        count++;
                        Assert.AreEqual(TrailRules.MarkCount, p.Marks.Count);
                        // 끝 덤불은 보통 숨은 괴물 덤불과 겹치지 않는다(한 덤불에 괴물 하나).
                        if (visit.TargetId != null) Assert.IsFalse(visit.TargetSpot.X == p.Den.X && visit.TargetSpot.Y == p.Den.Y);
                        for (int i = 0; i < p.Marks.Count; i++)
                        {
                            var m = p.Marks[i];
                            Assert.IsTrue(layout.Reachable(HabitatCatalog.Entrance, m), h.Id + " 흔적에 걸어서 못 감 " + m.X + "," + m.Y);
                            foreach (var s in h.Spots)
                                Assert.GreaterOrEqual(TrailRules.Dist(m.X, m.Y, s.X, s.Y), TrailRules.KeepAwayFromSpots, "덤불과 [E] 안내가 겹침");
                            for (int j = 0; j < i; j++)
                                Assert.GreaterOrEqual(TrailRules.Dist(m.X, m.Y, p.Marks[j].X, p.Marks[j].Y), TrailRules.MinMarkGap);
                        }
                        // 흔적마다 끝 덤불에 가까워진다(되돌아가지 않는다)
                        double prev = TrailRules.Dist(HabitatCatalog.Entrance.X, HabitatCatalog.Entrance.Y, p.Den.X, p.Den.Y);
                        foreach (var m in p.Marks)
                        {
                            double d = TrailRules.Dist(m.X, m.Y, p.Den.X, p.Den.Y);
                            Assert.Less(d, prev - TrailRules.MinProgress + 0.001);
                            prev = d;
                        }
                        var last = p.Marks[p.Marks.Count - 1];
                        Assert.LessOrEqual(TrailRules.Dist(last.X, last.Y, p.Den.X, p.Den.Y), TrailRules.MaxLastGap);
                    }
            }
            Assert.Greater(count, 100, "흔적 길이 너무 드물게 나온다");
        }

        [Test]
        public void TrailAppearsOftenButNotAlways()
        {
            int visits = 0, trails = 0;
            foreach (var h in HabitatCatalog.All.Values)
            {
                var layout = HabitatLayout.Generate(h);
                for (int day = 1; day <= 50; day++)
                {
                    var ctx = Ctx(day, TimeSlot.Day);
                    visits++;
                    if (TrailRules.Plan(h, layout, ctx, EncounterRules.Plan(h, ctx), false) != null) trails++;
                }
            }
            double rate = trails / (double)visits;
            Assert.That(rate, Is.InRange(0.4, 0.8));
        }

        [Test]
        public void SameSeedSameTrail()
        {
            var h = HabitatCatalog.Get(HabitatId.Swamp);
            var layout = HabitatLayout.Generate(h);
            for (int day = 1; day <= 10; day++)
            {
                var ctx = Ctx(day, TimeSlot.Evening);
                var a = TrailRules.Plan(h, layout, ctx, EncounterRules.Plan(h, ctx), false);
                var b = TrailRules.Plan(h, layout, ctx, EncounterRules.Plan(h, ctx), false);
                Assert.AreEqual(a == null, b == null);
                if (a == null) continue;
                Assert.AreEqual(a.SpeciesId, b.SpeciesId);
                Assert.AreEqual(a.DenSpotIndex, b.DenSpotIndex);
                for (int i = 0; i < a.Marks.Count; i++) Assert.AreEqual(a.Marks[i].X, b.Marks[i].X);
            }
        }

        [Test]
        public void OncePerHabitatPerDay()
        {
            foreach (var h in HabitatCatalog.All.Values)
            {
                var layout = HabitatLayout.Generate(h);
                for (int day = 1; day <= 10; day++)
                {
                    var ctx = Ctx(day, TimeSlot.Morning);
                    Assert.IsNull(TrailRules.Plan(h, layout, ctx, EncounterRules.Plan(h, ctx), true));
                }
            }
        }

        [Test]
        public void TrailMonsterLivesThereAndKeepsCompanionRules()
        {
            foreach (var p in AllPlans())
            {
                var s = MonsterCatalog.Get(p.SpeciesId);
                Assert.IsFalse(s.IsFierce);
            }
            // 그림자늑대는 꿀곰 동료가 있어야 하고, 이끼거북은 목장 물 구역이 있어야 한다(흔적 길도 같은 조건).
            var none = new VisitContext { Day = 1, Time = TimeSlot.Night, Weather = Weather.Sun };
            Assert.IsFalse(TrailRules.CanLead(MonsterCatalog.Get("wolf"), HabitatId.Cave, none));
            Assert.IsFalse(TrailRules.CanLead(MonsterCatalog.Get("turtle"), HabitatId.Swamp, none));
            // 시간대·날씨는 따지지 않는다: 동굴박쥐(밤)는 아침에도 흔적 길로 만난다.
            var morning = new VisitContext { Day = 1, Time = TimeSlot.Morning, Weather = Weather.Rain };
            Assert.IsTrue(TrailRules.CanLead(MonsterCatalog.Get("bat"), HabitatId.Cave, morning));
            Assert.IsFalse(TrailRules.CanLead(MonsterCatalog.Get("bat"), HabitatId.Glade, morning));
        }

        [Test]
        public void CluesComeInOrder()
        {
            Assert.AreEqual(TrailClue.Direction, TrailRules.ClueAt(0));
            Assert.AreEqual(TrailClue.Species, TrailRules.ClueAt(1));
            Assert.AreEqual(TrailClue.Instrument, TrailRules.ClueAt(2));
            Assert.AreEqual(TrailClue.Den, TrailRules.ClueAt(TrailRules.MarkCount - 1));
        }

        [Test]
        public void DirectionsUseScreenUpAsNorth()
        {
            var o = new GridPoint(10, 10);
            Assert.AreEqual("dir.e", TrailRules.DirectionKey(o, new GridPoint(15, 10)));
            Assert.AreEqual("dir.n", TrailRules.DirectionKey(o, new GridPoint(10, 16)));
            Assert.AreEqual("dir.sw", TrailRules.DirectionKey(o, new GridPoint(5, 5)));
            Assert.AreEqual("dir.here", TrailRules.DirectionKey(o, o));
        }

        [Test]
        public void SaveV2GetsEmptyTrailListAndDayEndClearsIt()
        {
            var data = new SaveData { Version = 2, DayTrailsDone = null };
            Assert.IsTrue(SaveMigrator.Migrate(data));
            Assert.AreEqual(SaveData.CurrentVersion, data.Version);
            Assert.IsNotNull(data.DayTrailsDone);
            data.DayTrailsDone.Add((int)HabitatId.Cave);
            data.ClearToday();
            Assert.IsEmpty(data.DayTrailsDone);
        }
    }
}
