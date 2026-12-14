// 역할: 달래기(리듬 미니게임) 규칙 테스트.
using System.Linq;
using BrambleSong.Logic;
using NUnit.Framework;

namespace BrambleSong.Tests
{
    public class CalmSessionTests
    {
        private static CalmSession New(string id = "mouse", int day = 5, double rand = 0.99, double extra = 0)
        {
            return new CalmSession(MonsterCatalog.Get(id), 0, day, extra, new AlertModifiers(), new FixedRandom(rand));
        }

        /// <summary>다음 음표를 정확히 친다. 친 음표를 돌려준다.</summary>
        private static PlayOutcome HitNext(CalmSession s, double offset = 0, int wrongBy = 0)
        {
            var n = s.Notes.First(x => !x.Judged);
            // 판정 시간이 지나 "놓침"이 되기 전 시각까지만 흘려 보낸다.
            s.Tick(n.Time - 0.2);
            return s.Play((n.Note + wrongBy) % 4, n.Time + offset);
        }

        [Test]
        public void CountInComesFirstAndKeysAreIgnored()
        {
            var s = New();
            Assert.AreEqual(4 * MoodMelodies.ForSpecies("mouse", MonsterCatalog.Get("mouse").StartMood).SecondsPerBeat, s.StartTime, 1e-9); // 준비 4박
            Assert.AreEqual(4, s.CountInLeft(0.01));
            Assert.AreEqual(Judgement.Ignored, s.Play(0, 1.0).Judgement);
            Assert.AreEqual(0, s.Alert.Value);
        }

        [Test]
        public void FirstNoteIsOnTheBeatAfterCountIn()
        {
            var s = New();
            Assert.AreEqual(s.StartTime, s.Notes.Min(n => n.Time), 1e-9);
        }

        [Test]
        public void PerfectHitsCompleteWithNeededNotes()
        {
            var s = New(day: 5);
            int hits = 0;
            PlayOutcome o = default(PlayOutcome);
            while (!s.IsCompleted && hits < 80)
            {
                o = HitNext(s);
                Assert.AreEqual(Judgement.Perfect, o.Judgement);
                hits++;
            }
            Assert.IsTrue(o.Completed);
            // 콤보 8 전에 끝나면 딱 Need개, 어울림이 붙으면 더 적게. 어느 쪽인지는 그 괴물 곡의 Need에 달려 있다.
            if (s.Need <= CalmSession.HarmonyCombo) Assert.AreEqual(s.Need, hits);
            Assert.LessOrEqual(hits, s.Need);
            Assert.AreEqual(0, s.Alert.Value);
        }

        [Test]
        public void GoodGivesLessCalmThanPerfect()
        {
            var a = New();
            var b = New();
            HitNext(a, 0.0);
            var o = HitNext(b, 0.1);
            Assert.AreEqual(Judgement.Good, o.Judgement);
            Assert.Less(b.Calm, a.Calm);
            Assert.Greater(o.Offset, 0); // 느림
        }

        [Test]
        public void ExtraWindowTurnsLateHitIntoGood()
        {
            var plain = New();
            var wide = New(extra: 0.08);
            Assert.AreEqual(Judgement.Miss, HitNext(plain, 0.18).Judgement);
            Assert.AreEqual(Judgement.Good, HitNext(wide, 0.18).Judgement);
        }

        [Test]
        public void WarmupNotesHaveNoPenalty()
        {
            var s = New();
            HitNext(s, 0, wrongBy: 1);
            HitNext(s, 0.2);
            Assert.AreEqual(0, s.Alert.Value);
            var o = HitNext(s, 0, wrongBy: 1);
            Assert.AreEqual(Judgement.WrongNote, o.Judgement);
            Assert.AreEqual(AlertPenalty.WrongNote, s.Alert.Value);
        }

        [Test]
        public void PassingNotesAreMissedAndRaiseAlertAfterWarmup()
        {
            var s = New();
            // 넷째 음표 직전까지 흘려 보내 앞의 세 음표가 지나가게 한다(악보가 바뀌어도 같은 뜻이 되게 음표 시간으로 잰다).
            var fourth = s.Notes.OrderBy(n => n.Time).ElementAt(3).Time;
            var r = s.Tick(fourth - 0.2);
            Assert.AreEqual(3, r.Misses);
            Assert.AreEqual(AlertPenalty.MissedBeat, s.Alert.Value);
            Assert.AreEqual(0, s.Combo);
        }

        [Test]
        public void StrayPressIsLight()
        {
            var s = New();
            // 60 BPM 악보: 3박째는 쉼표. 3박 시각에 누르면 근처(±0.25초)에 음표가 없다.
            var o = s.Play(0, s.StartTime + 3.0);
            Assert.AreEqual(Judgement.Stray, o.Judgement);
            Assert.AreEqual(AlertPenalty.Stray, s.Alert.Value);
        }

        [Test]
        public void HarmonyAfterEightComboBoostsCalm()
        {
            var s = New("deer", rand: 0.99);
            for (int i = 0; i < CalmSession.HarmonyCombo; i++) HitNext(s);
            Assert.IsTrue(s.IsHarmony);
            double before = s.Calm;
            HitNext(s);
            Assert.AreEqual(100.0 / s.Need * CalmSession.HarmonyBonus, s.Calm - before, 1e-9);
        }

        [Test]
        public void FailingStopsTheSessionAndLaterCallsDoNothing()
        {
            var s = New();
            TickReport r = default(TickReport);
            for (double t = 0; t < 200 && !r.Failed; t += 0.5) r = s.Tick(t);
            Assert.IsTrue(r.Failed);
            Assert.IsTrue(s.IsFailed);
            // 실패 뒤 다시 불러도 오류 없이 아무 일도 없어야 한다 (시험판에서 멈춤 버그가 있었던 경로)
            Assert.AreEqual(0, s.Tick(500).Misses);
            Assert.AreEqual(Judgement.Ignored, s.Play(0, 500).Judgement);
        }

        [Test]
        public void MoodCanChangeOnLaterLoopsAndTempoFollows()
        {
            // 늘 바뀌게(rand 0). 이끼 망토와 이끼거북 동료로 놓침 경계를 줄여, 치지 않고도 두 바퀴를 넘기게 한다.
            var mods = new AlertModifiers { HasCloak = true, HasCalmCompanion = true };
            var s = new CalmSession(MonsterCatalog.Get("deer"), 0, 5, 0, mods, new FixedRandom(0.0));
            bool changed = false;
            for (double t = 0; t < 120 && !changed && !s.IsFailed; t += 0.05)
                changed = s.Tick(t).MoodChanged;
            Assert.IsTrue(changed);
            Assert.AreNotEqual(MonsterCatalog.Get("deer").StartMood, s.CurrentMood);
            // 빠르기도 바뀐 기분의 악보를 따른다.
            Assert.AreEqual(MoodMelodies.ForSpecies("deer", s.CurrentMood).Bpm, s.CurrentChart.Bpm);
        }

        [Test]
        public void FierceMonsterStaysAngry()
        {
            var s = New("boar", rand: 0.0);
            for (double t = 0; t < 20; t += 0.5) s.Tick(t);
            Assert.IsTrue(s.Loops.All(l => l.Chart.Mood == Mood.Angry));
        }

        [Test]
        public void SongBookChartsBecomeJudgedNotes()
        {
            foreach (var spec in MonsterCatalog.All.Values)
            {
                var c = MoodMelodies.ForSpecies(spec.Id, spec.StartMood);
                Assert.Greater(c.Notes.Length, 0, spec.Id);
                Assert.Greater(c.LoopBeats, 0, spec.Id);
                foreach (var n in c.Notes)
                {
                    Assert.That(n.Note, Is.InRange(0, 3), spec.Id);
                    Assert.That(n.Beat, Is.LessThan(c.LoopBeats), spec.Id);
                }
            }
        }

        [Test]
        public void SameSpeciesAlwaysGetsSameChart()
        {
            var a = MoodMelodies.ForSpecies("fox", Mood.Curious).Notes.Select(n => n.Note).ToArray();
            var b = MoodMelodies.ForSpecies("fox", Mood.Curious).Notes.Select(n => n.Note).ToArray();
            CollectionAssert.AreEqual(a, b);
        }
    }
}
