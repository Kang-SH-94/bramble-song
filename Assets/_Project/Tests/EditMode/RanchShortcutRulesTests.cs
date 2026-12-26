// 역할: 목장 바로 열기 키를 언제 막고 언제 여는지 테스트. 어디에 쓰나: EditMode 테스트(Unity 없이 dotnet에서도 돈다).
using BrambleSong.Logic;
using NUnit.Framework;

namespace BrambleSong.Tests
{
    public class RanchShortcutRulesTests
    {
        private static SaveData Save(int ranchLevel, int labi)
        {
            var save = new SaveData { HabitatUnlock = (int)HabitatUnlockMode.Tutorial, ShepherdVersion = 1 };
            save.SetLevel(BuildingId.Ranch, ranchLevel);
            for (int i = 1; i <= labi; i++) save.Ranch.Add(new MonsterInstance { Id = i, SpeciesId = "thornfox" });
            return save;
        }

        [Test]
        public void OpensOnceRanchHasLabi()
        {
            Assert.AreEqual(RanchShortcutResult.Open, RanchShortcutRules.Check(Save(1, 1), false));
            Assert.AreEqual(RanchShortcutResult.Open, RanchShortcutRules.Check(Save(1, 1), true), "튜토리얼의 동료 고르기 단계에서도 열려야 한다");
        }

        [Test]
        public void StaysClosedWithoutRanch()
        {
            Assert.AreEqual(RanchShortcutResult.NotBuilt, RanchShortcutRules.Check(Save(0, 1), false));
        }

        [Test]
        public void EmptyRanchOpensOnlyOutsideTutorial()
        {
            Assert.AreEqual(RanchShortcutResult.NoLabiYet, RanchShortcutRules.Check(Save(1, 0), true));
            Assert.AreEqual(RanchShortcutResult.Open, RanchShortcutRules.Check(Save(1, 0), false), "라비를 모두 보낸 뒤에도 목장 레벨은 올릴 수 있어야 한다");
        }

        // 바로 열기로 목장 창을 연 것도 걸어가 연 것과 똑같이 안내를 다음 일로 넘긴다(소개 카드를 보면 넘어간다).
        [Test]
        public void GuideMovesOnAfterRanchOpenedByKey()
        {
            var save = Save(1, 1);
            var flow = new TutorialFlow(new TutorialData());
            flow.DismissCard();
            flow.OnScreen(TutorialScreen.Habitat);
            flow.OnSignal(TutorialSignal.CalmSucceeded);
            flow.OnSignal(TutorialSignal.CompanionJoined);
            flow.OnScreen(TutorialScreen.Village);
            flow.UpdateGuide(TutorialScreen.Village, save);
            Assert.AreEqual(VillageGuideStep.Ranch, flow.GuideStep(save));
            Assert.AreEqual(RanchShortcutResult.Open, RanchShortcutRules.Check(save, !flow.IsDone));
            flow.OnSignal(TutorialSignal.RanchOpened);
            flow.DismissCard();
            Assert.AreNotEqual(VillageGuideStep.Ranch, flow.GuideStep(save));
        }
    }
}
