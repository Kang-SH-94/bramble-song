// 역할: 달래기 미니게임 규칙 테스트.
using BrambleSong.Logic;
using NUnit.Framework;

namespace BrambleSong.Tests
{
    public class CalmSessionTests
    {
        private static MonsterSpec Mouse { get { return MonsterCatalog.Get("mouse"); } }

        private static CalmSession NewSession(int day = 5, double rand = 0.99)
        {
            return new CalmSession(Mouse, 0, day, false, new AlertModifiers(), new FixedRandom(rand));
        }

        /// <summary>박자마다 맞는 음을 쳐서 끝까지 간다.</summary>
        private static PlayResult PlayPerfect(CalmSession s, int maxBeats)
        {
            PlayResult last = PlayResult.Ignored;
            for (int i = 0; i < maxBeats && !s.IsCompleted; i++)
            {
                double t = s.NextBeatTime;
                last = s.Play(s.ExpectedNote, t);
                s.Tick(t + 1); // 판정 시간이 지나 다음 박자로
            }
            return last;
        }

        [Test]
        public void KeysDuringCountdownAreIgnored()
        {
            var s = NewSession();
            Assert.AreEqual(PlayResult.Ignored, s.Play(0, 1.0));
            Assert.AreEqual(0, s.Alert.Value);
        }

        [Test]
        public void PerfectPlayCompletesWithNeededNotes()
        {
            var s = NewSession(day: 5);
            Assert.AreEqual(PlayResult.Completed, PlayPerfect(s, 20));
            Assert.AreEqual(0, s.Alert.Value);
        }

        [Test]
        public void FirstTwoDaysNeedTwoFewerNotesButAtLeastFour()
        {
            var s = NewSession(day: 1);
            int beats = 0;
            while (!s.IsCompleted && beats < 20)
            {
                double t = s.NextBeatTime;
                s.Play(s.ExpectedNote, t);
                s.Tick(t + 1);
                beats++;
            }
            Assert.AreEqual(4, beats); // 솜털쥐 5개 - 2 = 3 이지만 최소 4
        }

        [Test]
        public void WarmupBeatsHaveNoPenalty()
        {
            var s = NewSession();
            double t = s.NextBeatTime;
            s.Play((s.ExpectedNote + 1) % 4, t);
            Assert.AreEqual(0, s.Alert.Value);
            s.Tick(t + 1);
            s.Tick(s.NextBeatTime + 1); // 연습 둘째 박자를 놓쳐도 벌점 없음
            Assert.AreEqual(0, s.Alert.Value);
        }

        [Test]
        public void MissedBeatAfterWarmupRaisesAlert()
        {
            var s = NewSession();
            s.Tick(s.NextBeatTime + 1);
            s.Tick(s.NextBeatTime + 1);
            Assert.AreEqual(TickResult.BeatMissed, s.Tick(s.NextBeatTime + 1));
            Assert.AreEqual(AlertPenalty.MissedBeat, s.Alert.Value);
        }

        [Test]
        public void WrongNoteRaisesAlertAfterWarmup()
        {
            var s = NewSession();
            s.Tick(s.NextBeatTime + 1);
            s.Tick(s.NextBeatTime + 1);
            Assert.AreEqual(PlayResult.WrongNote, s.Play((s.ExpectedNote + 1) % 4, s.NextBeatTime));
            Assert.AreEqual(AlertPenalty.WrongNote, s.Alert.Value);
        }

        [Test]
        public void FailingStopsTheSessionAndLaterCallsDoNothing()
        {
            var s = NewSession();
            s.Tick(s.NextBeatTime + 1);
            s.Tick(s.NextBeatTime + 1);
            TickResult r = TickResult.None;
            for (int i = 0; i < 40 && r != TickResult.Failed; i++) r = s.Tick(s.NextBeatTime + 1);
            Assert.AreEqual(TickResult.Failed, r);
            Assert.IsTrue(s.IsFailed);
            // 실패 뒤 다시 불러도 오류 없이 아무 일도 없어야 한다 (시험판에서 멈춤 버그가 있었던 경로)
            Assert.AreEqual(TickResult.None, s.Tick(s.NextBeatTime + 1));
            Assert.AreEqual(PlayResult.Ignored, s.Play(0, s.NextBeatTime));
        }

        [Test]
        public void MoodCanChangeAtEndOfMelodyAndStartsNewMelodyFromTop()
        {
            var s = new CalmSession(MonsterCatalog.Get("deer"), 0, 5, false, new AlertModifiers(), new FixedRandom(0.0));
            Mood start = s.Mood;
            PlayResult r = PlayResult.Ignored;
            for (int i = 0; i < 8; i++)
            {
                double t = s.NextBeatTime;
                r = s.Play(s.ExpectedNote, t);
                if (r == PlayResult.MoodChanged) break;
                s.Tick(t + 1);
            }
            Assert.AreEqual(PlayResult.MoodChanged, r);
            Assert.AreNotEqual(start, s.Mood);
            Assert.DoesNotThrow(() => { int n = s.ExpectedNote; });
            s.Tick(s.NextBeatTime + 1);
            Assert.AreEqual(0, s.Position);
        }

        [Test]
        public void SameSpeciesAlwaysGetsSameMelody()
        {
            CollectionAssert.AreEqual(MoodMelodies.MelodyFor("fox", Mood.Curious), MoodMelodies.MelodyFor("fox", Mood.Curious));
        }
    }
}
