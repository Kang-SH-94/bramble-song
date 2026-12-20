// 역할: 아침 라비 소식·일 적성으로 라비 찾기(LabiNewsRules) 테스트.
using BrambleSong.Logic;
using NUnit.Framework;

namespace BrambleSong.Tests
{
    public class LabiNewsTests
    {
        private static SaveData NewGame()
        {
            var s = new SaveData { Day = 5 };
            return s;
        }

        [Test]
        public void SameDaySameNewsAndOnlyReachableLabi()
        {
            var s = NewGame();
            var a = LabiNewsRules.Today(s); var b = LabiNewsRules.Today(s);
            Assert.IsNotNull(a);
            Assert.AreEqual(a.SpeciesId, b.SpeciesId); Assert.AreEqual(a.Habitat, b.Habitat); Assert.AreEqual(a.Time, b.Time);
            var spec = MonsterCatalog.Get(a.SpeciesId);
            Assert.IsTrue(HabitatUnlockRules.IsOpen(s, a.Habitat), "열린 서식지만");
            Assert.IsTrue(EncounterRules.LevelAllows(spec, a.Habitat, ShepherdLevelRules.Level(s)), "지금 레벨로 나오는 라비만");
            Assert.IsFalse(spec.IsFierce || spec.IsTrailBoss || spec.IsLegend || spec.GroveOnly);
            if (spec.Times.Length > 0) CollectionAssert.Contains(spec.Times, a.Time, "실제로 나오는 시간대");
            if (spec.Weathers.Length > 0) CollectionAssert.Contains(spec.Weathers, DayRules.WeatherOf(s.Day), "오늘 날씨에 나오는 라비");
        }

        [Test]
        public void NewsPrefersUncaughtLabi()
        {
            var s = NewGame();
            for (int day = 2; day < 40; day++)
            {
                s.Day = day;
                var n = LabiNewsRules.Today(s);
                if (n == null) continue;
                s.DexFor(n.SpeciesId).Caught = true; // 잡은 종은 다음 날부터 빠진다(못 잡은 종이 남아 있는 동안)
            }
            int caught = 0; foreach (var d in s.Dex) if (d.Caught) caught++;
            Assert.Greater(caught, 3, "날마다 다른(못 잡은) 라비를 알려 준다");
        }

        [Test]
        public void NewsBoostsOnlyItsPlaceAndTime()
        {
            var n = new LabiNews { SpeciesId = "mouse", Habitat = HabitatId.Glade, Time = TimeSlot.Day };
            Assert.IsTrue(LabiNewsRules.Boosts(n, HabitatId.Glade, TimeSlot.Day));
            Assert.IsFalse(LabiNewsRules.Boosts(n, HabitatId.Glade, TimeSlot.Night));
            Assert.IsFalse(LabiNewsRules.Boosts(n, HabitatId.Spring, TimeSlot.Day));
            Assert.IsFalse(LabiNewsRules.Boosts(null, HabitatId.Glade, TimeSlot.Day));
        }

        [Test]
        public void WhoDoesListsBestWorkersFirst()
        {
            var s = NewGame();
            var list = LabiNewsRules.WhoDoes(s, WorkKind.Wood);
            Assert.IsNotEmpty(list, "첫 서식지에도 나무 다듬기 라비가 있다");
            for (int i = 1; i < list.Count; i++) Assert.GreaterOrEqual(list[i - 1].Stars, list[i].Stars);
            foreach (var e in list) Assert.Greater(WorkAptitudeRules.StarsFor(e.SpeciesId, WorkKind.Wood), 0);
        }
    }
}
