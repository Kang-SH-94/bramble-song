// 역할: 저녁 약속 알림(DuskPromiseRules) 검사. 약속을 잊고 지나친 플레이에서도 다시 알려 주는지 본다.
// 왜: 서식지에서 놀다가 소소와의 저녁 약속을 잊으면 다음 날 저녁까지 또 기다려야 했다(사용자 지적).
using System.Collections.Generic;
using BrambleSong.Logic;
using NUnit.Framework;

namespace BrambleSong.Tests
{
    public class DuskPromiseTests
    {
        private static SaveData Letter() { return new SaveData { Day = 4, LetterStep = (int)LetterStep.Evening, LetterDay = 3 }; }

        private static SaveData NaraeStageReady()
        {
            var save = new SaveData { Day = 8, LetterStep = (int)LetterStep.Blossom, NaraeRumorHeard = true, NaraeMet = true, NaraeFriendDay = 5, NaraeFirstSongDay = 6, NaraeAudience = new List<int>() };
            for (int i = 0; i < NeighborRules.Count; i++) save.NaraeAudience.Add(i);
            return save;
        }

        private static IEnumerable<TestCaseData> Promises()
        {
            yield return new TestCaseData(Letter(), DuskPromise.SosoLetter).SetName("Letter");
            yield return new TestCaseData(NaraeStageReady(), DuskPromise.NaraeStage).SetName("NaraeStage");
        }

        [TestCaseSource(nameof(Promises))]
        public void ForgetfulPlayerIsRemindedAtDuskAtNightAndBeforeSleeping(SaveData save, DuskPromise promise)
        {
            // 하루 네 번 나들이를 하며 알림을 모두 지나친다.
            for (int slot = 0; slot <= (int)TimeSlot.Night; slot++)
            {
                bool dusk = slot >= (int)TimeSlot.Evening;
                Assert.AreEqual(dusk ? promise : DuskPromise.None, DuskPromiseRules.At(save, (TimeSlot)slot), "서식지 " + (TimeSlot)slot);
                Assert.IsTrue(DuskPromiseRules.AsksBeforeSleep(save, false), "나들이가 남았으면 늘 묻는다");
            }
            // 밤까지 다 다녀온 뒤에도 마을은 아직 밤이라 만날 수 있고, 그대로 자려고 하면 붙잡는다.
            int over = (int)TimeSlot.Night + 1;
            Assert.AreEqual(promise, DuskPromiseRules.WaitingNow(save, over));
            Assert.IsTrue(DuskPromiseRules.HoldsRestHint(save, over), "약속이 기다리는데 자러 가라고 안내한다");
            Assert.IsTrue(DuskPromiseRules.AsksBeforeSleep(save, true), "약속을 남긴 채 한 번에 자 버린다");
            // 그래도 잤으면 다음 날 낮에도 약속이 남아 있고, 언제 갈 수 있는지 센다.
            save.Day++;
            Assert.AreEqual(promise, DuskPromiseRules.Pending(save));
            Assert.AreEqual(DuskPromise.None, DuskPromiseRules.WaitingNow(save, 0));
            Assert.AreEqual(2, DuskPromiseRules.TripsBeforeDusk(0));
            Assert.AreEqual(0, DuskPromiseRules.TripsBeforeDusk(over));
        }

        [Test]
        public void KeptPromiseIsNotRemindedAgain()
        {
            var save = Letter();
            LetterReward reward;
            Assert.IsTrue(UnsentLetterRules.Finish(save, LetterScene.Handover, TimeSlot.Evening, out reward));
            Assert.AreEqual(DuskPromise.None, DuskPromiseRules.Pending(save));
            Assert.IsFalse(DuskPromiseRules.HoldsRestHint(save, 4));
            Assert.IsFalse(DuskPromiseRules.AsksBeforeSleep(save, true), "약속이 없으면 밤에는 예전처럼 한 번에 잔다");

            save = NaraeStageReady();
            Assert.IsTrue(NaraeSongRules.SceneShown(save));
            Assert.AreEqual(DuskPromise.None, DuskPromiseRules.Pending(save));
        }

        [Test]
        public void NothingToRemindBeforeThePromise()
        {
            for (int step = 0; step < (int)LetterStep.Evening; step++)
                Assert.AreEqual(DuskPromise.None, DuskPromiseRules.Pending(new SaveData { Day = 4, LetterStep = step, LetterDay = 3 }), ((LetterStep)step).ToString());
        }

        [TestCaseSource(nameof(Promises))]
        public void PromiseBelongsToAQuestInTheJournal(SaveData save, DuskPromise promise)
        {
            QuestStatus q;
            Assert.IsTrue(promise == DuskPromise.SosoLetter ? UnsentLetterRules.Status(save, out q) : NaraeSongRules.Status(save, out q));
            Assert.AreEqual(q.Id, DuskPromiseRules.QuestIdOf(promise));
        }
    }
}
