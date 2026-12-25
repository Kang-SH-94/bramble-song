// 역할: 마을로 돌아온 뒤 이어지는 안내(목장 → 공방 → 다시 서식지) 규칙 테스트. 어디에 쓰나: EditMode 테스트(Unity 없이 dotnet에서도 돈다).
using BrambleSong.Logic;
using NUnit.Framework;

namespace BrambleSong.Tests
{
    public class VillageGuideRulesTests
    {
        private static SaveData NewSave() { return new SaveData { HabitatUnlock = (int)HabitatUnlockMode.Tutorial, ShepherdVersion = 1 }; }

        private static TutorialFlow BackFromFirstTrip()
        {
            var t = new TutorialFlow(new TutorialData());
            t.DismissCard();
            t.OnScreen(TutorialScreen.Habitat);
            t.OnSignal(TutorialSignal.CalmSucceeded);
            t.OnSignal(TutorialSignal.CompanionJoined);
            return t;
        }

        private static void Give(SaveData save, BuildCost cost)
        {
            save.Coins += cost.Coins;
            foreach (var m in cost.Materials) save.AddMaterial(m.Kind, m.Amount);
        }

        // 첫 라비가 저절로 동료가 되면 마을에 오자마자 튜토리얼이 끝나 목장을 알 길이 없었다(사용자 지적 12-26).
        [Test]
        public void GuideContinuesAfterComingHome()
        {
            var save = NewSave();
            var t = BackFromFirstTrip();
            Assert.IsTrue(t.OnScreen(TutorialScreen.Village));
            Assert.IsTrue(t.IsDone);
            Assert.IsTrue(t.UpdateGuide(TutorialScreen.Village, save));
            Assert.AreEqual(VillageGuideStep.Ranch, t.GuideStep(save));

            t.OnSignal(TutorialSignal.RanchOpened);
            while (t.DismissCard()) { }
            Assert.AreEqual(VillageGuideStep.WorkshopGather, t.GuideStep(save), "재료가 없으면 무엇을 모을지");
            Assert.IsFalse(t.UpdateGuide(TutorialScreen.Habitat, save), "모으러 나가도 안내는 이어진다");
            Assert.AreEqual("guide.workshop_gather", VillageGuideRules.TextKey(t.GuideStep(save), false, true));

            Give(save, BuildingRules.CostToReach(BuildingId.Workshop, 1));
            Assert.AreEqual("guide.workshop_ready", VillageGuideRules.TextKey(t.GuideStep(save), false, true));
            Assert.AreEqual(VillageGuideTarget.Workshop, VillageGuideRules.TargetOf(t.GuideStep(save), false));

            Assert.AreEqual(UpgradeResult.Done, BuildingRules.Upgrade(save, BuildingId.Workshop));
            Assert.AreEqual(VillageGuideStep.GoOut, t.GuideStep(save));
            Assert.IsTrue(t.UpdateGuide(TutorialScreen.Map, save));
            Assert.IsFalse(t.GuideRunning);
            Assert.IsFalse(t.UpdateGuide(TutorialScreen.Village, save), "다시 시작하지 않는다");
        }

        // 노래하는 돌을 지나치고 돌아오면 순서 단계가 끝나지 않는다: 그때도 마을 안내는 나와야 한다.
        [Test]
        public void GuideRunsEvenIfTheStoneWasMissed()
        {
            var save = NewSave();
            var t = BackFromFirstTrip();
            t.StonePending = true;
            t.OnScreen(TutorialScreen.Village);
            Assert.IsFalse(t.IsDone);
            Assert.IsTrue(t.UpdateGuide(TutorialScreen.Village, save));
            Assert.AreEqual(VillageGuideStep.Ranch, t.GuideStep(save));
            Assert.AreEqual(PromptKind.None, t.Current(TutorialScreen.Village, true).Kind, "마을에서 다른 안내와 겹치지 않는다");
            Assert.AreEqual("tutorial.find_stone", t.Current(TutorialScreen.Habitat, true).TextKey, "서식지에서는 돌 찾기가 먼저다");
        }

        [Test]
        public void SkippedTutorialHasNoGuide()
        {
            var t = new TutorialFlow(new TutorialData());
            t.Skip();
            Assert.IsFalse(t.UpdateGuide(TutorialScreen.Village, NewSave()));
            Assert.AreEqual(VillageGuideStep.None, t.GuideStep(NewSave()));

            // 이 안내가 생기기 전에 건너뛴 저장(기록 0)도 나오지 않는다.
            var old = new TutorialFlow(new TutorialData { Stage = TutorialStage.Done });
            var skipped = NewSave();
            skipped.HabitatUnlock = (int)HabitatUnlockMode.Skipped;
            old.UpdateGuide(TutorialScreen.Village, skipped);
            Assert.IsFalse(old.GuideRunning);
        }

        [Test]
        public void OldSaveWithWorkshopHasNoGuide()
        {
            var save = NewSave();
            save.SetLevel(BuildingId.Workshop, 1);
            var t = new TutorialFlow(new TutorialData { Stage = TutorialStage.Done });
            t.UpdateGuide(TutorialScreen.Village, save);
            Assert.IsFalse(t.GuideRunning);
        }

        // 늦은 밤에는 출구가 막힌다: 나가라고 하면 갇힌 것처럼 느낀다. 모든 단계에 글과 가리킬 곳이 있어야 한다.
        [Test]
        public void EveryStepPointsSomewhereReachable()
        {
            foreach (VillageGuideStep step in System.Enum.GetValues(typeof(VillageGuideStep)))
            {
                if (step == VillageGuideStep.None) continue;
                foreach (bool over in new[] { false, true })
                {
                    Assert.IsNotNull(VillageGuideRules.TextKey(step, over, false), step.ToString());
                    Assert.AreNotEqual(VillageGuideTarget.None, VillageGuideRules.TargetOf(step, over), step.ToString());
                }
                Assert.AreNotEqual(VillageGuideTarget.Exit, VillageGuideRules.TargetOf(step, true), step + ": 늦으면 출구를 가리키지 않는다");
            }
        }

        // 마을과 목장은 다리로만 오간다: 건너편 목표는 다리 쪽을 가리켜야 울타리로 이끌지 않는다.
        [Test]
        public void HeadingGoesThroughTheBridge()
        {
            var ranch = VillageLayout.Footprint(VillageSpot.Ranch);
            float x, y;
            VillageGuideRules.Heading(VillageLayout.SpawnX, ranch.CenterX, ranch.Y, out x, out y);
            Assert.AreEqual(VillageLayout.EastGateY, y);
            Assert.Less(x, ranch.CenterX);
            VillageGuideRules.Heading(ranch.CenterX, VillageLayout.Exit.CenterX, VillageLayout.Exit.Y, out x, out y);
            Assert.AreEqual(VillageLayout.EastGateY, y);
            VillageGuideRules.Heading(VillageLayout.SpawnX, VillageLayout.Exit.CenterX, VillageLayout.Exit.Y, out x, out y);
            Assert.AreEqual(VillageLayout.Exit.Y, y, "같은 쪽이면 곧장");
        }
    }
}
