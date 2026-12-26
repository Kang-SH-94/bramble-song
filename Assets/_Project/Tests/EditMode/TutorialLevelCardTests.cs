// 역할: 목동 레벨 도움말 카드 검사 — 경험치를 얻은 뒤 마을이 조용할 때 한 번만 뜨고, 다른 카드와 몰리지 않고, 글 속 숫자가 규칙 값이다.
using System.IO;
using BrambleSong.Logic;
using NUnit.Framework;

namespace BrambleSong.Tests
{
    public class TutorialLevelCardTests
    {
        private const float Long = TutorialFlow.LevelCardQuietSeconds + 0.1f;

        // 오래 하던 저장에서도 한 번은 나와야 한다(사용자 12-26 "목동 레벨 튜토리얼을 못 본 것 같다").
        [Test]
        public void OldSaveSeesLevelCardOnce()
        {
            var flow = new TutorialFlow(new TutorialData { Stage = TutorialStage.Done });
            Assert.IsTrue(flow.TickLevelCard(Long, true, 240));
            Assert.AreEqual("tutorial.once.level", flow.Current(TutorialScreen.Village).TextKey);
            flow.DismissCard();
            Assert.IsTrue(flow.HasSeen(TutorialOnce.LevelIntro));
            Assert.IsFalse(flow.TickLevelCard(Long, true, 240), "두 번째는 안 뜬다");
        }

        [Test]
        public void WaitsForFirstExpAndForAQuietMoment()
        {
            var flow = new TutorialFlow(new TutorialData { Stage = TutorialStage.Done });
            Assert.IsFalse(flow.TickLevelCard(Long, true, 0), "경험치를 얻기 전");
            Assert.IsFalse(flow.TickLevelCard(Long, false, 20), "서식지이거나 창이 떠 있음");
            Assert.IsFalse(flow.TickLevelCard(TutorialFlow.LevelCardQuietSeconds * 0.6f, true, 20));
            Assert.IsFalse(flow.TickLevelCard(0.1f, false, 20), "창이 열리면 처음부터 다시 잰다");
            Assert.IsFalse(flow.TickLevelCard(TutorialFlow.LevelCardQuietSeconds * 0.6f, true, 20));
            Assert.IsTrue(flow.TickLevelCard(TutorialFlow.LevelCardQuietSeconds * 0.6f, true, 20));
        }

        [Test]
        public void DoesNotPushAsideTheCompanionCard()
        {
            var flow = new TutorialFlow(new TutorialData { Stage = TutorialStage.Done });
            flow.OnSignal(TutorialSignal.CompanionCardReady);
            Assert.IsFalse(flow.TickLevelCard(Long, true, 20));
            Assert.AreEqual("tutorial.once.companion", flow.Current(TutorialScreen.Village).TextKey);
            flow.DismissCard();
            Assert.IsTrue(flow.TickLevelCard(Long, true, 20));
        }

        // 목장 소개 카드를 이미 본 저장에는 나중에 덧붙인 "노래 기운" 장이 안 나왔다(사용자 12-26 "노래 기운은 어떻게 올려").
        [Test]
        public void SaveThatSawRanchCardStillGetsWorkCard()
        {
            var data = new TutorialData { Version = 1, Stage = TutorialStage.Done, VillageGuide = VillageGuideRules.Finished };
            data.Seen = (TutorialOnce)TutorialFlow.BitOf(TutorialOnce.RanchIntro);
            var flow = new TutorialFlow(data);
            Assert.IsFalse(flow.OnSignal(TutorialSignal.RanchOpened));
            Assert.IsTrue(flow.OnSignal(TutorialSignal.WorkTabOpened));
            flow.DismissCard();
            Assert.IsFalse(new TutorialFlow(data).OnSignal(TutorialSignal.WorkTabOpened), "저장한 뒤 다시 열어도 한 번만");
        }

        // 부르기를 한 키로 바꾸기 전 저장은 덤불 카드를 "봤음"이라 새 부르는 법이 안 나왔다.
        [Test]
        public void SaveFromBeforeOneKeyCallSeesNewCallCardOnce()
        {
            var old = new TutorialData { Version = 1, Stage = TutorialStage.Done };
            old.Seen = (TutorialOnce)(TutorialFlow.BitOf(TutorialOnce.HiddenListen) | TutorialFlow.BitOf(TutorialOnce.HerdIntro));
            var flow = new TutorialFlow(old);
            Assert.IsTrue(flow.HasSeen(TutorialOnce.HerdIntro), "다른 카드는 그대로");
            Assert.IsTrue(flow.OnSignal(TutorialSignal.HiddenBushSeen));
            flow.DismissCard();
            Assert.IsFalse(new TutorialFlow(old).OnSignal(TutorialSignal.HiddenBushSeen));

            var recent = new TutorialData { Version = 1, Stage = TutorialStage.Done, VillageGuide = VillageGuideRules.Finished };
            recent.Seen = (TutorialOnce)TutorialFlow.BitOf(TutorialOnce.HiddenListen);
            Assert.IsFalse(new TutorialFlow(recent).OnSignal(TutorialSignal.HiddenBushSeen), "새 카드를 이미 본 저장에는 다시 안 뜬다");
        }

        [Test]
        public void LowEnergyIsWhenLittleIsLeft()
        {
            var save = new SaveData();
            save.SongEnergy = 0;
            Assert.IsTrue(RanchWorkRules.EnergyIsLow(save));
            save.SongEnergy = RanchWorkRules.EnergyCap;
            Assert.IsFalse(RanchWorkRules.EnergyIsLow(save));
        }

        [Test]
        public void TextTakesItsNumbersFromTheRules()
        {
            string path = StringsFileTests.FindStringsFile();
            Assert.IsNotNull(path);
            var table = LocalizationTable.Parse(File.ReadAllText(path));
            foreach (Language lang in System.Enum.GetValues(typeof(Language)))
            {
                string text = table.Get("tutorial.once.level", lang);
                for (int i = 0; i < 4; i++) StringAssert.Contains("{" + i + "}", text, lang + ": 숫자 자리 " + i);
                text = table.Get("tutorial.once.work.p2", lang);
                for (int i = 0; i < 6; i++) StringAssert.Contains("{" + i + "}", text, lang + ": 노래 기운 숫자 자리 " + i);
            }
        }
    }
}
