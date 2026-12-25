// 역할: 여러 날을 돌려 보며 "기획대로 다 잡을 수 있는지" 확인하는 진행 테스트.
// 붙이는 곳: 없음 (EditMode 테스트).
using System.Collections.Generic;
using BrambleSong.Logic;
using NUnit.Framework;

namespace BrambleSong.Tests
{
    public class ProgressionTests
    {
        private static VisitContext Ctx(int day, TimeSlot t, ICollection<string> party, ICollection<RanchArea> areas)
        {
            return new VisitContext { Day = day, Time = t, Weather = DayRules.WeatherOf(day), CompanionSpecies = party, RanchAreas = areas };
        }

        private static IEnumerable<VisitPlan> AllPlans(int days, ICollection<string> party, ICollection<RanchArea> areas, ICollection<string> caught = null)
        {
            for (int d = 1; d <= days; d++)
                foreach (TimeSlot t in System.Enum.GetValues(typeof(TimeSlot)))
                    foreach (var h in HabitatCatalog.All.Values)
                    {
                        var ctx = Ctx(d, t, party, areas);
                        if (caught != null) ctx.CaughtSpecies = caught;
                        yield return EncounterRules.Plan(h, ctx);
                    }
        }

        [Test]
        public void FirstDayHasAFluteMonster()
        {
            // 새로 시작: 피리만 있고 동료 없음, 목장 첫 레벨.
            var save = new SaveData();
            var areas = BuildingRules.OpenAreas(save.LevelOf(BuildingId.Ranch));
            bool found = false;
            foreach (var p in AllPlans(1, new List<string>(), areas))
                if (p.TargetId != null && MonsterCatalog.Get(p.TargetId).LikedInstrument == Instrument.Flute) found = true;
            Assert.IsTrue(found, "첫날 피리로 달랠 괴물이 하나도 안 나와요");
        }

        [Test]
        public void EveryWeatherShowsUpInTwoWeeks()
        {
            var seen = new HashSet<Weather>();
            for (int d = 1; d <= 14; d++) seen.Add(DayRules.WeatherOf(d));
            Assert.AreEqual(3, seen.Count);
        }

        [Test]
        public void EveryCalmMonsterAppearsInThreeWeeksWhenFullyGrown()
        {
            // 다 키운 마을(목장 최고 레벨, 짝 동료가 필요한 괴물의 짝들)이면 3주 안에 사나운 괴물 말고 모든 괴물이 한 번은 나온다.
            // 전설 괴물은 다른 괴물을 모두 길들인 뒤의 조건이라 도감을 다 채운 상태로 본다.
            var areas = BuildingRules.OpenAreas(3);
            var party = new List<string> { "bear", "squirrel", "mole", "moth" };
            var caught = new List<string>();
            foreach (var s in MonsterCatalog.All.Values) if (!s.IsLegend) caught.Add(s.Id);
            var seen = new HashSet<string>();
            foreach (var p in AllPlans(21, party, areas, caught))
                if (p.TargetId != null) seen.Add(p.TargetId);
            foreach (var s in MonsterCatalog.All.Values)
                // 흔적 우두머리는 숨은 라비 계획이 아니라 흔적 길 끝(TrailBossRules.SpeciesFor)에서 나온다.
                // 별빛 숲 라비(GroveOnly)는 별빛 숲에서만 나온다(StarGroveTests가 따로 본다).
                if (!s.IsFierce && !s.IsTrailBoss && !s.GroveOnly) Assert.IsTrue(seen.Contains(s.Id), s.Id + "이(가) 3주 동안 한 번도 안 나와요");
        }

        [Test]
        public void EveryFierceMonsterAppears()
        {
            var seen = new HashSet<string>();
            foreach (var p in AllPlans(14, new List<string>(), BuildingRules.OpenAreas(1)))
                if (p.FierceId != null) seen.Add(p.FierceId);
            foreach (var s in MonsterCatalog.All.Values)
                if (s.IsFierce && !s.GroveOnly && s.Id != StormQuestRules.Species) Assert.IsTrue(seen.Contains(s.Id), s.Id + "이(가) 2주 동안 한 번도 안 나와요"); // 별빛 숲 사나운 라비는 StarGroveTests
        }

        [Test]
        public void FierceIsNotTooFrequent()
        {
            // 시험판 2 소감: 전투가 너무 잦으면 도망만 다닌다. 방문의 절반 넘게 나오면 안 된다.
            int visits = 0, fierce = 0;
            foreach (var p in AllPlans(14, new List<string>(), BuildingRules.OpenAreas(1)))
            {
                visits++;
                if (p.FierceId != null) fierce++;
            }
            Assert.Less(fierce, visits / 2);
        }
    }
}
