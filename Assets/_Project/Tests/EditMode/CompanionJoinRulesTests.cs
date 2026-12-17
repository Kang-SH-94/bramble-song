// 역할: 테이밍 뒤 동료 처리 규칙을 확인한다. 동료가 없으면 바로 동료, 빈 칸이면 묻기, 다 찼으면 바꿀지 묻기.
using BrambleSong.Logic;
using NUnit.Framework;

namespace BrambleSong.Tests
{
    public class CompanionJoinRulesTests
    {
        private static MonsterInstance Add(SaveData s, string species)
        {
            var m = new MonsterInstance { Id = s.NextMonsterId++, SpeciesId = species };
            s.Ranch.Add(m);
            return m;
        }

        [Test]
        public void FirstLabiJoinsRightAway()
        {
            var s = new SaveData();
            Assert.AreEqual(CompanionJoin.AutoJoin, CompanionJoinRules.Decide(s, false));
            var m = Add(s, "fox");
            Assert.AreEqual(-1, CompanionJoinRules.Join(s, m.Id));
            CollectionAssert.AreEqual(new[] { m.Id }, s.CompanionIds);
        }

        [Test]
        public void RanchFullNeverAsks()
        {
            Assert.AreEqual(CompanionJoin.None, CompanionJoinRules.Decide(new SaveData(), true));
        }

        [Test]
        public void EmptySlotAsksAndFullSlotsAskToSwapOldest()
        {
            var s = new SaveData { CompanionSlots = 2 };
            var a = Add(s, "fox");
            CompanionJoinRules.Join(s, a.Id);
            Assert.AreEqual(CompanionJoin.Ask, CompanionJoinRules.Decide(s, false));
            var b = Add(s, "mouse");
            Assert.AreEqual(-1, CompanionJoinRules.Join(s, b.Id));
            Assert.AreEqual(CompanionJoin.AskSwap, CompanionJoinRules.Decide(s, false));
            Assert.AreEqual(a.Id, CompanionJoinRules.SwapOutId(s));
            var c = Add(s, "bear");
            Assert.AreEqual(a.Id, CompanionJoinRules.Join(s, c.Id));
            CollectionAssert.AreEqual(new[] { b.Id, c.Id }, s.CompanionIds);
            // 목장 라비 수는 그대로(마을로 간 동료도 목장에 남는다).
            Assert.AreEqual(3, s.Ranch.Count);
        }

        [Test]
        public void TutorialSkipsCompanionStepWhenLabiAlreadyJoined()
        {
            var f = new TutorialFlow(new TutorialData { Stage = TutorialStage.Calm });
            f.OnSignal(TutorialSignal.CompanionJoined);
            f.OnSignal(TutorialSignal.CalmSucceeded);
            Assert.AreEqual(TutorialStage.ReturnHome, f.Data.Stage);
            f.OnScreen(TutorialScreen.Village);
            Assert.AreEqual(TutorialStage.Done, f.Data.Stage);
        }
    }
}
