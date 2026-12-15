// 역할: 새 달래기 방식 "몸짓 읽고 대답하기"(CalmStyle.GestureAnswer) 규칙 테스트.
using System.Linq;
using BrambleSong.Logic;
using NUnit.Framework;

namespace BrambleSong.Tests
{
    public class GestureCalmTests
    {
        private static CalmSession New(string id, double rand = 0.4, CalmBoosts boosts = default(CalmBoosts), int day = 5)
        {
            return new CalmSession(MonsterCatalog.Get(id), 0, day, 0, new AlertModifiers(), new FixedRandom(rand, 0.7, 0.2, 0.9, 0.55), CalmStyle.GestureAnswer, boosts);
        }

        /// <summary>다음 대답을 정확히 분다.</summary>
        private static PlayOutcome AnswerNext(CalmSession s, int wrongBy = 0)
        {
            s.Tick(s.Notes.First(x => !x.Judged).Time - 0.05);
            var n = s.Notes.First(x => !x.Judged);
            return s.Play((n.Note + wrongBy) % 4, n.Time);
        }

        [Test]
        public void TierComesFromSongDifficulty()
        {
            Assert.AreEqual(GestureTier.Easy, GestureRules.TierFor(1));
            Assert.AreEqual(GestureTier.Easy, GestureRules.TierFor(2));
            Assert.AreEqual(GestureTier.Normal, GestureRules.TierFor(3));
            Assert.AreEqual(GestureTier.Hard, GestureRules.TierFor(4));
            Assert.AreEqual(GestureTier.Hard, GestureRules.TierFor(5));
            Assert.AreEqual(GestureTier.Easy, New("mouse").Tier.Tier);
            Assert.AreEqual(GestureTier.Hard, New("boar").Tier.Tier);
        }

        [Test]
        public void EveryLabiHasGradeMatchingItsSongs()
        {
            foreach (var spec in MonsterCatalog.All.Values)
            {
                Assert.That(spec.Grade, Is.InRange(1, 5), spec.Id);
            }
            foreach (var chart in CalmSongBook.All.Values)
            {
                var spec = MonsterCatalog.Get(chart.SpeciesId);
                Assert.IsNotNull(spec, chart.SpeciesId);
                Assert.AreEqual(spec.Grade, chart.Difficulty, chart.SpeciesId + " 등급과 곡 난이도가 달라요");
            }
            foreach (var id in new[] { "boar", "snake", "hawk", "panther", "croc", "songbird" })
                Assert.AreEqual(5, MonsterCatalog.Get(id).Grade, id);
        }

        [Test]
        public void EachGradeIsStrictlyHarderThanTheOneBelow()
        {
            for (int g = 1; g < 5; g++)
            {
                var lo = GestureRules.ForGrade(g, 100);
                var hi = GestureRules.ForGrade(g + 1, 100);
                Assert.AreEqual(g, lo.Grade);
                Assert.Greater(hi.MaxGestures, lo.MaxGestures, "부름 몸짓 수 " + g);
                Assert.Greater(hi.MinGestures, lo.MinGestures, "부름 몸짓 수 " + g);
                Assert.Less(hi.Window, lo.Window, "판정 폭 " + g);
                Assert.GreaterOrEqual(hi.KindCount, lo.KindCount);
                Assert.GreaterOrEqual(hi.OffBeatChance, lo.OffBeatChance);
                Assert.Greater(hi.MissPenalty + hi.WrongPenalty, lo.MissPenalty + lo.WrongPenalty, "벌점 " + g);
            }
            // ★1만 아무 박 대답·벌점 없음, ★3부터 엇박.
            Assert.IsFalse(GestureRules.ForGrade(1, 100).Exact);
            Assert.IsTrue(GestureRules.ForGrade(2, 100).Exact);
            Assert.IsFalse(GestureRules.ForGrade(2, 100).HalfBeats);
            Assert.IsTrue(GestureRules.ForGrade(3, 100).HalfBeats);
            // 빠른 곡에서도 ★4·★5는 엇박을 쓴다(예전에는 100 BPM 이상이면 꺼져 어려움이 쉬웠다).
            Assert.IsTrue(GestureRules.ForGrade(5, 128).HalfBeats);
        }

        [Test]
        public void HighGradeCallsAreLongerAndSyncopated()
        {
            var pos = new double[8];
            var kinds = new PhraseKind[8];
            var r = new FixedRandom(0.1, 0.3, 0.6, 0.9, 0.2, 0.75, 0.45, 0.05, 0.85, 0.5);
            int n5 = GestureRules.BuildCall(GestureRules.ForGrade(5, 120), Mood.Angry, 0.9, r, pos, kinds);
            Assert.AreEqual(6, n5);
            Assert.AreEqual(0, pos[0], 1e-9);
            int offBeats = 0;
            for (int i = 0; i < n5; i++) if (pos[i] % 1 > 0.25) offBeats++;
            Assert.GreaterOrEqual(offBeats, 2, "★5 부름에는 엇박이 섞인다");

            for (int seed = 0; seed < 20; seed++)
            {
                var rr = new FixedRandom(seed / 20.0, (seed * 7 % 20) / 20.0, (seed * 13 % 20) / 20.0);
                int n2 = GestureRules.BuildCall(GestureRules.ForGrade(2, 100), Mood.Curious, seed / 20.0, rr, pos, kinds);
                Assert.That(n2, Is.InRange(2, 3));
                for (int i = 0; i < n2; i++)
                {
                    Assert.AreEqual(0, pos[i] % 1, 1e-9, "★2는 정박만");
                    Assert.IsTrue(GestureRules.KindInUse(Mood.Curious, kinds[i], 3), kinds[i].ToString());
                }
                int n1 = GestureRules.BuildCall(GestureRules.ForGrade(1, 100), Mood.Anxious, seed / 20.0, rr, pos, kinds);
                for (int i = 0; i < n1; i++)
                    Assert.IsTrue(kinds[i] == PhraseKind.Fall || kinds[i] == PhraseKind.Swell, "★1 불안은 꼬리·앞발 두 가지만");
            }
        }

        [Test]
        public void SessionUsesLabiGrade()
        {
            Assert.AreEqual(1, New("mouse").Tier.Grade);
            Assert.AreEqual(2, New("fox").Tier.Grade);
            Assert.AreEqual(3, New("turtle").Tier.Grade);
            Assert.AreEqual(4, New("deer").Tier.Grade);
            Assert.AreEqual(5, New("boar").Tier.Grade);
            // 완벽 폭은 판정 폭의 절반이라 ★5에서도 0.04초 넘게 남는다.
            Assert.Greater(New("boar").PerfectLimit, 0.04);
            Assert.Less(New("boar").GoodLimit, New("mouse").GoodLimit);
        }

        [Test]
        public void MonsterCallsFirstThenAnswersFollowFourBeatsLater()
        {
            var s = New("mouse");
            double spb = s.SecondsPerBeat;
            Assert.IsTrue(s.Cues.Count > 0);
            var first = s.Cues.First();
            Assert.AreEqual(s.StartTime, first.Time, 1e-9, "첫 몸짓은 마디 첫 박");
            var answer = s.Notes.First();
            Assert.AreEqual(first.Time + 4 * spb, answer.Time, 1e-9);
            Assert.AreEqual((int)first.Kind, answer.Note);
            // 대답만 노트로 남는다(괴물 부름 마디에는 대답할 노트가 없다).
            foreach (var n in s.Notes)
            {
                int cycle;
                double beat = s.CycleBeat(n.Time, out cycle);
                Assert.GreaterOrEqual(beat, 4 - 1e-6);
            }
        }

        [Test]
        public void EasyTierNeverRaisesAlert()
        {
            var s = New("mouse");
            // 부르는 마디에 끼어들기, 틀린 가락, 박자 어긋남, 그멜 흘려보내기 모두 벌점 없음.
            s.Tick(s.StartTime + 0.1);
            Assert.AreEqual(Judgement.Interrupt, s.Play(0, s.StartTime + 0.1).Judgement);
            var n = s.Notes.First(x => !x.Judged);
            s.Tick(n.Time - 0.05);
            s.Play((n.Note + 1) % 4, n.Time + 0.25);
            s.Tick(n.Time + 3 * s.SecondsPerBeat);
            Assert.AreEqual(0, s.Alert.Value, 1e-9);
            Assert.IsFalse(s.IsFailed);
        }

        [Test]
        public void EasyTierAcceptsRightGestureOnAnyBeatOfTheAnswerBar()
        {
            var s = New("mouse");
            var n = s.Notes.First();
            // 자리는 다르지만(한 박 늦게) 같은 가락이면 맞힌 것으로 본다.
            double later = n.Time + s.SecondsPerBeat;
            int cycle;
            if (s.CycleBeat(later, out cycle) >= 8) later = n.Time - s.SecondsPerBeat * 0; // 마디 끝이면 제자리
            s.Tick(later - 0.05);
            var o = s.Play(n.Note, later);
            Assert.IsTrue(o.Judgement == Judgement.Good || o.Judgement == Judgement.Perfect, o.Judgement.ToString());
        }

        [Test]
        public void HardTierPunishesWrongGestureAndInterrupting()
        {
            var s = New("boar");
            s.Tick(s.StartTime + 0.05);
            var o = s.Play(0, s.StartTime + 0.05);
            Assert.AreEqual(Judgement.Interrupt, o.Judgement);
            Assert.Greater(s.Alert.Value, 0);
            double before = s.Alert.Value;
            // 연습 두 음은 벌점이 없으니 지나 보낸다.
            AnswerNext(s);
            AnswerNext(s);
            var w = AnswerNext(s, 1);
            Assert.AreEqual(Judgement.WrongNote, w.Judgement);
            Assert.Greater(s.Alert.Value, before);
        }

        [Test]
        public void AnsweringEveryGestureCalmsTheMonster()
        {
            var s = New("mouse");
            for (int i = 0; i < 400 && !s.IsCompleted; i++)
            {
                var o = AnswerNext(s);
                // 마디를 다 맞힌 덤(Tick)으로 먼저 다 찰 수 있다. 그때는 누름이 무시된다.
                Assert.IsTrue(o.Judgement == Judgement.Perfect || s.IsCompleted, o.Judgement.ToString());
            }
            Assert.IsTrue(s.IsCompleted);
            Assert.IsFalse(s.IsFailed);
        }

        [Test]
        public void CleanPhraseGivesBonus()
        {
            var s = New("mouse");
            // 첫 주고받기의 대답을 모두 맞힌다.
            var firstCycle = s.Notes.Where(n => n.Cycle == 0).ToList();
            foreach (var n in firstCycle)
            {
                s.Tick(n.Time - 0.05);
                s.Play(n.Note, n.Time);
            }
            double before = s.Calm;
            var r = s.Tick(s.CycleStart(1) + 0.01);
            Assert.IsTrue(r.PhraseEnded);
            Assert.IsTrue(r.PhraseClean);
            Assert.Greater(s.Calm, before);
        }

        [Test]
        public void FreeNotesAreJudgedByMoodTaste()
        {
            var cues = new TasteCue[3];
            int n = GestureRules.Taste(Mood.Anxious, PhraseKind.Fall, -1, -1, 99, cues);
            Assert.AreEqual(1, n);
            Assert.AreEqual(TasteCue.LikesFall, cues[0]);
            n = GestureRules.Taste(Mood.Anxious, PhraseKind.Trill, (int)PhraseKind.Fall, -1, 0.5, cues);
            Assert.IsTrue(cues.Take(n).Contains(TasteCue.DislikesTrill));
            Assert.IsTrue(cues.Take(n).Contains(TasteCue.DislikesRushing));
            n = GestureRules.Taste(Mood.Curious, PhraseKind.Bounce, (int)PhraseKind.Bounce, (int)PhraseKind.Bounce, 1, cues);
            Assert.IsTrue(cues.Take(n).Contains(TasteCue.DislikesRepeat));
            n = GestureRules.Taste(Mood.Angry, PhraseKind.Swell, (int)PhraseKind.Swell, -1, 1, cues);
            Assert.IsTrue(cues.Take(n).Contains(TasteCue.LikesSteady));
        }

        [Test]
        public void FreeNoteOnEmptyBeatIsRecordedAsLearnedTaste()
        {
            // 보통 단계(자리까지 맞춰야 함): 빈 박의 가락은 대답으로 옮겨 치지 않고 취향으로 판단한다.
            var s = New("turtle");
            Assert.AreEqual(GestureTier.Normal, s.Tier.Tier);
            var mood = MonsterCatalog.Get("turtle").StartMood;
            int liked = mood == Mood.Curious ? (int)PhraseKind.Bounce : (int)PhraseKind.Swell;
            // 대답 마디에서 대답 노트가 없는 박을 찾아 분다.
            double spb = s.SecondsPerBeat;
            double t = -1;
            for (int b = 4; b < 8 && t < 0; b++)
            {
                double at = s.CycleStart(0) + b * spb;
                if (s.Notes.All(n => System.Math.Abs(n.Time - at) > 0.3)) t = at;
            }
            Assume.That(t > 0, "이 씨앗에서는 빈 박이 없다");
            s.Tick(t - 0.05);
            var o = s.Play(liked, t);
            Assert.AreEqual(Judgement.Free, o.Judgement);
            Assert.Greater(o.TasteCount, 0);
            Assert.Greater(s.LearnedTastes.Count, 0);
        }

        [Test]
        public void FavoriteMotifIsStablePerSpeciesAndGivesBigBonus()
        {
            var a = new PhraseKind[3];
            var b = new PhraseKind[3];
            GestureRules.FavoriteMotif("fox", Mood.Curious, a);
            GestureRules.FavoriteMotif("fox", Mood.Curious, b);
            CollectionAssert.AreEqual(a, b);

            var s = New("mouse");
            var m = s.Motif.ToArray();
            double spb = s.SecondsPerBeat;
            // 대답 마디의 빈 반 박들에 숨은 가락 세 토막을 분다(대답 노트를 피해서).
            double start = s.CycleStart(0) + 4 * spb;
            int played = 0;
            PlayOutcome last = default(PlayOutcome);
            for (int h = 0; h < 8 && played < 3; h++)
            {
                double at = start + h * 0.5 * spb;
                if (s.Notes.Any(n => !n.Judged && System.Math.Abs(n.Time - at) <= s.GoodLimit)) continue;
                s.Tick(at - 0.01);
                last = s.Play((int)m[played], at);
                played++;
            }
            Assume.That(played == 3);
            Assert.IsTrue(last.Motif);
            Assert.IsTrue(s.MotifFound);
        }

        [Test]
        public void BoostsChangeStartAndGain()
        {
            var plain = New("mouse");
            var warm = New("mouse", boosts: new CalmBoosts { StartCalm = 20 });
            Assert.AreEqual(0, plain.Calm);
            Assert.AreEqual(20, warm.Calm, 1e-9);
            var fast = New("mouse", boosts: new CalmBoosts { GainMultiplier = 2 });
            AnswerNext(plain);
            AnswerNext(fast);
            Assert.AreEqual(plain.Calm * 2, fast.Calm, 1e-6);
        }

        [Test]
        public void HarmonyComboCutLowersThreshold()
        {
            var s = New("mouse", boosts: new CalmBoosts { HarmonyComboCut = 3, GainMultiplier = 0.01 });
            for (int i = 0; i < CalmSession.HarmonyCombo - 3; i++) { var o = AnswerNext(s); Assert.AreEqual(Judgement.Perfect, o.Judgement, "combo " + s.Combo); }
            Assert.IsTrue(s.IsHarmony);
        }

        [Test]
        public void LaneStyleIsUnchangedByDefault()
        {
            var s = new CalmSession(MonsterCatalog.Get("mouse"), 0, 5, 0, new AlertModifiers(), new FixedRandom(0.5));
            Assert.AreEqual(CalmStyle.Lanes, s.Style);
            Assert.IsNull(s.Tier);
            Assert.AreEqual(0, s.Cues.Count);
        }
    }
}
