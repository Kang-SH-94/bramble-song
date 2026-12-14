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
            double spb = MoodMelodies.ForSpecies("mouse", MonsterCatalog.Get("mouse").StartMood).SecondsPerBeat;
            // 준비 4박 + 노트가 다가오는 박
            Assert.AreEqual((4 + CalmSession.LeadBeatsFor(spb)) * spb, s.StartTime, 1e-9);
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
        public void NoNoteIsVisibleWhileCountingIn()
        {
            // 시험 소감: 준비 숫자를 세는 동안 노트가 벌써 내려왔다.
            // 노트는 (음표 시각 - 다가오는 시간)에 길 맨 위에 나타난다. 그 시각이 준비 숫자가 끝난 뒤여야 한다.
            foreach (var spec in MonsterCatalog.All.Values)
            {
                var s = new CalmSession(spec, 10, 5, 0, new AlertModifiers(), new FixedRandom(0.5));
                Assert.AreEqual(0, s.CountInLeft(s.NotesShowFrom), spec.Id);
                Assert.Greater(s.CountInLeft(s.NotesShowFrom - 0.01), 0, spec.Id);
                Assert.GreaterOrEqual(s.ApproachSeconds, CalmSession.MinApproachSeconds - 1e-9, spec.Id);
                foreach (var n in s.Notes)
                    Assert.GreaterOrEqual(n.Time - s.ApproachSeconds, s.NotesShowFrom - 1e-9, spec.Id);
                // 준비 박 소리는 예약 자리 8개 안에 들어간다.
                Assert.LessOrEqual(s.Loops[0].Chart.LoopBeats, 8, spec.Id);
            }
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
        public void SongKeepsStartMoodAndTempoForWholeCalm()
        {
            // 난수가 늘 0이어도(예전 규칙이면 바퀴마다 바뀜) 처음 곡과 빠르기가 끝까지 그대로여야 한다.
            // 시험 소감: 가시여우가 104 BPM 궁금 곡에서 74 BPM 불안 곡으로 바뀌며 박자를 놓치고 곡 느낌이 사라졌다.
            var mods = new AlertModifiers { HasCloak = true, HasCalmCompanion = true };
            var spec = MonsterCatalog.Get("fox");
            var s = new CalmSession(spec, 0, 5, 0, mods, new FixedRandom(0.0));
            bool changed = false;
            for (double t = 0; t < 60 && !s.IsFailed; t += 0.05)
                changed |= s.Tick(t).MoodChanged;
            Assert.IsFalse(changed);
            Assert.Greater(s.Loops.Count, 3);
            double bpm = MoodMelodies.ForSpecies("fox", spec.StartMood).Bpm;
            Assert.IsTrue(s.Loops.All(l => l.Chart.Mood == spec.StartMood));
            Assert.IsTrue(s.Loops.All(l => l.Chart.Bpm == bpm));
        }

        [Test]
        public void StartMoodCanBeChosenForSongTest()
        {
            // 노래 테스트(시험용 화면)는 괴물의 시작 기분이 아닌 곡도 고를 수 있어야 한다.
            var spec = MonsterCatalog.Get("fox");
            var other = spec.StartMood == Mood.Curious ? Mood.Anxious : Mood.Curious;
            var s = new CalmSession(spec, 0, 5, 0, new AlertModifiers(), new FixedRandom(0.5), other);
            for (double t = 0; t < 20 && !s.IsFailed; t += 0.5) s.Tick(t);
            Assert.IsTrue(s.Loops.All(l => l.Chart.Mood == other));
            Assert.AreEqual(MoodMelodies.ForSpecies("fox", other).Bpm, s.CurrentChart.Bpm);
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
