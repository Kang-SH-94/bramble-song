// 역할: 높은 등급 라비의 성격과 맞는 부름 가락, 놀라게 했을 때 달아나는 규칙 검사.
// 붙이는 곳: 없음 (EditMode 테스트). 왜: 맞는 가락은 뚜렷이 편하고, 다른 가락도 아주 잘하면 되어야 한다(12-25 사용자).
using System;
using BrambleSong.Logic;
using NUnit.Framework;

namespace BrambleSong.Tests
{
    public class CallTraitTests
    {
        private const double Dt = 1 / 60.0;
        private static CallSong[] Tunes(string species) { return CallRules.SongsFor(MonsterCatalog.Get(species).LikedInstrument, InstrumentVersionRules.Wood); }

        /// <summary>느낌표 뒤 react초에 떼는 사람이 한 번도 놀라게·지루하게 하지 않고 부르는 비율(0~1)과 평균 시간.</summary>
        private static double Success(string species, string tune, double react, out double seconds)
        {
            var spec = MonsterCatalog.Get(species);
            var song = CallRules.SongFor(spec.LikedInstrument, InstrumentVersionRules.Wood, tune);
            int ok = 0;
            const int Tries = 200;
            seconds = 0;
            for (int seed = 0; seed < Tries; seed++)
            {
                var s = new CallSession(CallRules.TemperOf(spec.Grade), song, 1, false, new bool[CallRules.Moves], new SeededRandom(seed), CallTraitRules.Trouble(spec, song));
                double look = 0, t = 0;
                bool failed = false;
                for (; t < 120 && !s.Arrived && !failed; t += Dt)
                {
                    look = s.Looking ? look + Dt : 0;
                    var cue = s.Step(Dt, look < react);
                    failed = cue == CallCue.Startled || cue == CallCue.Bored;
                }
                if (s.Arrived) { ok++; seconds += t; }
            }
            if (ok > 0) seconds /= ok;
            return ok / (double)Tries;
        }

        [TestCase("owl", CallTrait.Sharp, "flute_night")]
        [TestCase("mistheron", CallTrait.Timid, "flute_warm")]
        [TestCase("raccoon", CallTrait.Hasty, "flute_bouncy")]
        [TestCase("mooncatfish", CallTrait.Sharp, "harp_night")]
        [TestCase("crystalpangolin", CallTrait.Timid, "harp_warm")]
        [TestCase("songbird", CallTrait.Hasty, "harp_bouncy")] // ★5: 참아 주는 시간이 등급을 따라가지 않으면 다른 가락으로는 한 번도 못 부른다
        public void FittingTuneIsClearlyEasier(string species, CallTrait trait, string fit)
        {
            var spec = MonsterCatalog.Get(species);
            Assert.AreEqual(trait, CallTraitRules.TraitOf(spec));
            Assert.AreEqual(fit, CallTraitRules.FittingSong(spec, trait).Id);
            foreach (var tune in Tunes(species))
            {
                double usual = Success(species, tune.Id, 0.42, out double sec), quick = Success(species, tune.Id, 0.3, out double quickSec);
                TestContext.WriteLine(species + " " + tune.Id + ": 보통 손 " + usual + " (" + sec.ToString("0.0") + "초), 빠른 손 " + quick + " (" + quickSec.ToString("0.0") + "초)");
                if (tune.Id == fit) Assert.AreEqual(1, usual, 1e-9, "맞는 가락이면 보통 손으로도 늘 된다");
                else Assert.IsTrue(usual < 0.5 || sec > 25, tune.Id + ": 다른 가락은 뚜렷이 어렵다");
            }
        }

        [Test]
        public void AnotherTuneStillWorksForAVeryGoodPlayer()
        {
            foreach (var species in new[] { "owl", "mistheron", "raccoon", "mooncatfish", "crystalpangolin", "songbird" })
            {
                var spec = MonsterCatalog.Get(species);
                double best = 0;
                foreach (var tune in Tunes(species))
                    if (!CallTraitRules.Fits(CallTraitRules.TraitOf(spec), tune)) best = Math.Max(best, Success(species, tune.Id, 0.25, out _));
                Assert.Greater(best, 0.3, species);
            }
        }

        [Test]
        public void OnlyHighGradesWithAllTunesHaveATrait()
        {
            foreach (var spec in MonsterCatalog.All.Values)
            {
                var trait = CallTraitRules.TraitOf(spec);
                if (spec.Grade < CallTraitRules.MinGrade) Assert.AreEqual(CallTrait.None, trait, spec.Id);
                if (trait != CallTrait.None) Assert.IsNotNull(CallTraitRules.FittingSong(spec, trait), spec.Id + ": 맞는 가락이 없는데 어렵기만 하다");
            }
            var on = new System.Collections.Generic.List<string>();
            foreach (var spec in MonsterCatalog.All.Values) if (CallTraitRules.TraitOf(spec) != CallTrait.None) on.Add(spec.Id + "=" + CallTraitRules.TraitOf(spec));
            TestContext.WriteLine(string.Join(" ", on));
            Assert.AreEqual(CallTrait.None, CallTraitRules.TraitOf(MonsterCatalog.Get("bear")), "북은 아직 가락이 없다");
        }

        [Test]
        public void FirstStartleIsForgivenUntilTheStrictLevel()
        {
            Assert.IsFalse(CallTraitRules.Flees(CallTraitRules.StrictLevel - 1, 1, true), "처음은 봐준다");
            Assert.IsTrue(CallTraitRules.Flees(CallTraitRules.StrictLevel - 1, 2, true), "두 번째는 달아난다");
            Assert.IsTrue(CallTraitRules.Flees(CallTraitRules.StrictLevel, 1, true), "높은 레벨은 바로 달아난다");
            Assert.IsFalse(CallTraitRules.Flees(1, 9, false), "첫 라비를 길들이기 전에는 달아나지 않는다");
        }
    }
}
