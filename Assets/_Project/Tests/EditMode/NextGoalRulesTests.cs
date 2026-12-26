// 역할: 다음 목표 한 줄(NextGoalRules) 검사 — 튜토리얼 중엔 없음, 목장 가득이 먼저, 다음 잠긴 서식지의 첫 못 채운 조건, 다 열리면 새 라비 만나기.
using BrambleSong.Logic;
using NUnit.Framework;

namespace BrambleSong.Tests
{
    public class NextGoalRulesTests
    {
        private static SaveData NewSave(HabitatUnlockMode mode) { return new SaveData { HabitatUnlock = (int)mode, ShepherdVersion = 1 }; }

        [Test]
        public void TutorialRunningShowsNothing()
        {
            Assert.AreEqual(NextGoalKind.None, NextGoalRules.Pick(NewSave(HabitatUnlockMode.Tutorial), true).Kind);
        }

        [Test]
        public void FirstUnmetConditionOfNextLockedHabitat()
        {
            var save = NewSave(HabitatUnlockMode.Tutorial);
            var g = NextGoalRules.Pick(save, false);
            Assert.AreEqual(NextGoalKind.UnlockHabitat, g.Kind);
            Assert.AreEqual(HabitatId.Spring, g.Habitat);
            Assert.IsFalse(HabitatUnlockRules.Met(save, g.Cond), "보여 주는 조건은 아직 못 채운 것");
        }

        [Test]
        public void FullRanchComesFirst()
        {
            var save = NewSave(HabitatUnlockMode.Tutorial);
            int cap = VillageRules.RanchCapacity(save);
            for (int i = 0; i < cap; i++) save.Ranch.Add(new MonsterInstance { Id = i + 1, SpeciesId = "fox" });
            Assert.AreEqual(NextGoalKind.RanchFull, NextGoalRules.Pick(save, false).Kind);
        }

        [Test]
        public void AllOpenMeansMeetLabi()
        {
            var save = NewSave(HabitatUnlockMode.Tutorial);
            HabitatUnlockRules.OpenAllForTest(save);
            var g = NextGoalRules.Pick(save, false);
            Assert.AreEqual(NextGoalKind.MeetLabi, g.Kind);
            Assert.AreEqual(0, g.FriendCount);
        }

        [Test]
        public void FullRanchAtTopLevelDoesNotAskForUpgrade()
        {
            var save = NewSave(HabitatUnlockMode.Tutorial);
            save.SetLevel(BuildingId.Ranch, BuildingRules.MaxLevel);
            int cap = VillageRules.RanchCapacity(save);
            for (int i = 0; i < cap; i++) save.Ranch.Add(new MonsterInstance { Id = i + 1, SpeciesId = "fox" });
            Assert.AreEqual(NextGoalKind.RanchFullMax, NextGoalRules.Pick(save, false).Kind);
        }

        [Test]
        public void NoNewLabiGoalWhenEveryoneIsAFriend()
        {
            var save = NewSave(HabitatUnlockMode.Tutorial);
            HabitatUnlockRules.OpenAllForTest(save);
            foreach (var spec in MonsterCatalog.All.Values) save.DexFor(spec.Id).Caught = true;
            Assert.AreEqual(NextGoalKind.None, NextGoalRules.Pick(save, false).Kind);
        }
    }
}
