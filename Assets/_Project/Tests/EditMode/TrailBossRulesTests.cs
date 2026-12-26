// 역할: 흔적 우두머리 보스전 규칙(TrailBossRules·BossDuelState)과 동료 합주 스킬 표(CompanionSkillRules)를 검사한다.
// 실패 경로(공연에서 기세를 다 못 꺾음, 공연이 멈춤)도 한 번씩 돌린다(작업 규칙 2번: 실패 경로 테스트).
using System;
using System.IO;
using BrambleSong.Logic;
using NUnit.Framework;

namespace BrambleSong.Tests
{
    public class TrailBossRulesTests
    {
        private static BossDuelState Duel(HabitatId habitat = HabitatId.Glade, string companion = "moth")
        {
            return new BossDuelState(habitat, companion);
        }

        [Test]
        public void StartsInDuelWithFullMorale()
        {
            var b = Duel();
            Assert.AreEqual(BossStage.Duel, b.Stage);
            Assert.AreEqual(TrailBossRules.Morale, b.MoraleLeft, 1e-9);
            Assert.AreEqual(0, b.Gauge);
            Assert.IsFalse(b.CanCast);
        }

        [Test]
        public void DefenseDependsOnHabitat()
        {
            Assert.AreEqual(BossDefense.Fog, TrailBossRules.DefenseFor(HabitatId.Glade));
            Assert.AreEqual(BossDefense.Thorns, TrailBossRules.DefenseFor(HabitatId.Spring));
            Assert.AreEqual(BossDefense.Fog, TrailBossRules.DefenseFor(HabitatId.Swamp));
            Assert.AreEqual(BossDefense.Thorns, TrailBossRules.DefenseFor(HabitatId.Cave));
        }

        [Test]
        public void FogHidesUntilSkillBreaksIt()
        {
            var b = Duel(HabitatId.Glade);
            Assert.IsTrue(b.FogActive);
            Assert.AreEqual(1.0, b.DuelGainScale, 1e-9);
            for (int i = 0; i < TrailBossRules.DuelGaugeMax; i++) b.OnAnswer(true);
            Assert.IsTrue(b.CanCast);
            Assert.IsTrue(b.Cast(10));
            Assert.IsFalse(b.FogActive);
            Assert.IsTrue(b.DefenseBroken);
            Assert.AreEqual(TrailBossRules.BrokenGain, b.DuelGainScale, 1e-9);
            Assert.AreEqual(0, b.Gauge);
            Assert.IsFalse(b.Cast(11), "1단계 스킬은 한 번만");
        }

        // 예전 장막은 부를 때부터 모든 키를 가려, 음높이를 알아맞혀야만 풀 수 있었다(사용자 12-26 "절대음감으로 알아야 해?").
        [Test]
        public void FogShowsEveryKeyDuringTheCallAndHidesWhenAnswering()
        {
            foreach (var id in new[] { "flowerbadger", "mooncatfish" })
            {
                var b = Duel();
                var s = new CalmSession(MonsterCatalog.Get(id), 0, 5, 0, new AlertModifiers(), new FixedRandom(0.4, 0.7, 0.2, 0.9, 0.55), CalmStyle.GestureAnswer, default(CalmBoosts));
                s.Tick(s.CycleStart(0));
                int seen = 0;
                for (int i = 0; i < s.Cues.Count; i++)
                {
                    if (s.Cues[i].Cycle != 0) continue;
                    seen++;
                    for (double beat = 0; beat <= GestureRules.AnswerStart - FogVeilRules.RollInBeats; beat += 0.25)
                        Assert.AreEqual(0f, FogVeilRules.CoverOf(b, s, i, beat), id + " 부르는 동안과 외우는 동안은 다 보인다");
                    Assert.AreEqual(1f, FogVeilRules.CoverOf(b, s, i, GestureRules.AnswerStart), id + " 칠 때는 가려진다");
                    Assert.AreEqual(0f, FogVeilRules.CoverOf(null, s, i, GestureRules.AnswerStart), "보통 테이밍은 안 가린다");
                }
                Assert.Greater(seen, 1);
                // 친 자리는 걷힌다.
                NoteEvent first = null;
                foreach (var n in s.Notes) if (n.Cycle == 0 && (first == null || n.Time < first.Time)) first = n;
                s.Play(first.Note, first.Time);
                Assert.AreEqual(0f, FogVeilRules.CoverOf(b, s, 0, GestureRules.AnswerStart), "친 자리는 다시 보인다");
                // 합주로 장막을 깨면 모두 보인다.
                for (int i = 0; i < TrailBossRules.DuelGaugeMax; i++) b.OnAnswer(true);
                b.Cast(1);
                Assert.AreEqual(0f, FogVeilRules.CoverOf(b, s, seen - 1, GestureRules.AnswerStart));
            }
        }

        // 처음 보는 방식에 적응하다 놓치면 너무 아깝다. 첫 번째는 될 때까지, 두 번째는 기회 3번, 그다음부터는 1번(사용자 12-26).
        [Test]
        public void TriesShrinkAsTheSameDefenseIsFoughtAgain()
        {
            var save = new SaveData();
            Assert.AreEqual(TrailBossRules.Unlimited, TrailBossRules.TriesFor(save, BossDefense.Fog));
            Assert.IsFalse(TrailBossRules.Waiting(save, HabitatId.Glade), "아직 만나지 않았으면 기다리는 길도 없다");
            TrailBossRules.MarkMet(save, HabitatId.Glade);
            Assert.IsTrue(TrailBossRules.Waiting(save, HabitatId.Glade));
            Assert.IsFalse(TrailBossRules.Waiting(save, HabitatId.Spring), "다른 서식지는 그대로");
            TrailBossRules.EndBout(save, BossDefense.Fog);
            save.DexFor(TrailBossRules.SpeciesFor(HabitatId.Glade)).Caught = true;
            Assert.IsFalse(TrailBossRules.Waiting(save, HabitatId.Glade));
            Assert.AreEqual(3, TrailBossRules.TriesFor(save, TrailBossRules.DefenseFor(HabitatId.Swamp)));
            TrailBossRules.EndBout(save, BossDefense.Fog);
            Assert.AreEqual(1, TrailBossRules.TriesFor(save, BossDefense.Fog));
            TrailBossRules.EndBout(save, BossDefense.Fog);
            Assert.AreEqual(1, TrailBossRules.TriesFor(save, BossDefense.Fog));
            Assert.AreEqual(TrailBossRules.Unlimited, TrailBossRules.TriesFor(save, BossDefense.Thorns), "방어가 바뀌면 새로 센다");
        }

        [Test]
        public void OldSaveWithBefriendedBossCountsAsFirstDone()
        {
            var save = new SaveData();
            save.DexFor(TrailBossRules.SpeciesFor(HabitatId.Cave)).Caught = true;
            Assert.AreEqual(3, TrailBossRules.TriesFor(save, BossDefense.Thorns));
        }

        [Test]
        public void ThirdLossOfThreeTriesLetsTheBossRun()
        {
            var b = new BossDuelState(HabitatId.Swamp, "moth", 3);
            Assert.IsTrue(b.LoseTry());
            Assert.AreEqual(2, b.TriesLeft);
            b.ClearDuel();
            b.BeginConcert(40, 0);
            Assert.AreEqual(BossStage.ConcertReady, b.FinishConcert(false));
            b.BeginConcert(40, 0);
            Assert.AreEqual(BossStage.Lost, b.FinishConcert(false), "1단계와 2단계에서 진 것을 함께 센다");
            Assert.IsFalse(new BossDuelState(HabitatId.Swamp, "moth", 1).LoseTry());
        }

        [Test]
        public void LosingWithTriesLeftKeepsTheSpiritAlreadyBroken()
        {
            var b = new BossDuelState(HabitatId.Glade, "moth", TrailBossRules.Unlimited);
            b.ClearDuel();
            Assert.AreEqual(TrailBossRules.ConcertMorale, b.MoraleLeft, 1e-9);
            b.BeginConcert(40, 0);
            for (int i = 0; i < 10; i++) b.OnConcertHit(true, i);
            int points = b.ConcertPoints;
            double left = b.MoraleLeft;
            Assert.AreEqual(BossStage.ConcertReady, b.FinishConcert(false), "달아나지 않고 2단계 앞으로");
            Assert.AreEqual(left, b.MoraleLeft, 1e-9);
            b.BeginConcert(40, 0);
            Assert.AreEqual(points, b.ConcertPoints);
            b.PauseConcert();
            b.BeginConcert(40, 0);
            Assert.AreEqual(points, b.ConcertPoints, "멈췄다 다시 해도 남는다");
            while (b.ConcertPoints < b.ConcertNeed) b.OnConcertHit(true, 1);
            Assert.AreEqual(BossStage.Won, b.FinishConcert(false));
        }

        [Test]
        public void MistakesThinTheFogButNeverMoreThanHalf()
        {
            var b = Duel();
            Assert.IsFalse(b.OnPhraseEnd(true), "다 맞히면 그대로");
            for (int i = 0; i < 10; i++) b.OnPhraseEnd(false);
            Assert.AreEqual(FogVeilRules.MaxGaps, b.FogGaps);
            Assert.IsFalse(Duel(HabitatId.Spring).OnPhraseEnd(false), "가시 갑옷에는 안개가 없다");
            for (int count = 1; count <= 8; count++)
                for (int gaps = 0; gaps <= FogVeilRules.MaxGaps; gaps++)
                {
                    int shown = 0;
                    for (int i = 0; i < count; i++) if (FogVeilRules.IsGap(i, count, gaps)) shown++;
                    Assert.AreEqual(System.Math.Min(gaps, count / 2), shown, count + "개 가운데 " + gaps);
                }
        }

        [Test]
        public void ThornsHalveGainUntilBroken()
        {
            var b = Duel(HabitatId.Spring);
            Assert.IsFalse(b.FogActive);
            Assert.AreEqual(TrailBossRules.ThornsGain, b.DuelGainScale, 1e-9);
            for (int i = 0; i < TrailBossRules.DuelGaugeMax; i++) b.OnAnswer(true);
            b.Cast(1);
            Assert.AreEqual(TrailBossRules.BrokenGain, b.DuelGainScale, 1e-9);
        }

        [Test]
        public void MissesDoNotFillGauge()
        {
            var b = Duel();
            b.OnAnswer(false);
            b.OnAnswer(false);
            Assert.AreEqual(0, b.Gauge);
            for (int i = 0; i < 20; i++) b.OnAnswer(true);
            Assert.AreEqual(TrailBossRules.DuelGaugeMax, b.Gauge, "게이지는 가득에서 멈춘다");
        }

        [Test]
        public void NoCompanionCannotCastButCanStillWin()
        {
            var b = Duel(HabitatId.Glade, null);
            for (int i = 0; i < 10; i++) b.OnAnswer(true);
            Assert.IsFalse(b.CanCast);
            Assert.IsFalse(b.Cast(1));
            b.ClearDuel();
            b.BeginConcert(20, 0);
            for (int i = 0; i < 20; i++) b.OnConcertHit(true, i);
            Assert.AreEqual(BossStage.Won, b.FinishConcert(false));
        }

        [Test]
        public void FullFightWins()
        {
            var b = Duel();
            b.ClearDuel();
            Assert.AreEqual(BossStage.ConcertReady, b.Stage);
            Assert.AreEqual(TrailBossRules.ConcertMorale, b.MoraleLeft, 1e-9, "1단계를 깨면 기세 1칸이 꺾인다");
            b.BeginConcert(40, 0);
            Assert.AreEqual(TrailBossRules.ConcertNeed(40), b.ConcertNeed);
            int t = 0;
            while (b.ConcertPoints < b.ConcertNeed) b.OnConcertHit(true, t++);
            Assert.AreEqual(0, b.MoraleLeft, 1e-9);
            Assert.AreEqual(BossStage.Won, b.FinishConcert(false));
        }

        [Test]
        public void ConcertWithTooFewHitsLoses()
        {
            var b = Duel();
            b.ClearDuel();
            b.BeginConcert(40, 0);
            for (int i = 0; i < 5; i++) b.OnConcertHit(false, i);
            Assert.Greater(b.MoraleLeft, 0);
            Assert.AreEqual(BossStage.Lost, b.FinishConcert(false));
        }

        [Test]
        public void FailedConcertLosesEvenWithPoints()
        {
            var b = Duel();
            b.ClearDuel();
            b.BeginConcert(4, 0);
            for (int i = 0; i < 10; i++) b.OnConcertHit(true, i);
            Assert.AreEqual(BossStage.Lost, b.FinishConcert(true), "놓쳐서 멈춘 공연은 진다");
        }

        [Test]
        public void PausedConcertRestartsFromScratch()
        {
            var b = Duel();
            b.ClearDuel();
            b.BeginConcert(40, 0);
            for (int i = 0; i < 10; i++) b.OnConcertHit(true, i);
            b.PauseConcert();
            Assert.AreEqual(BossStage.ConcertReady, b.Stage);
            b.BeginConcert(40, 100);
            Assert.AreEqual(0, b.ConcertPoints);
            Assert.AreEqual(0, b.Gauge);
        }

        [Test]
        public void SoloDoublesHitsAndDoesNotRefillGauge()
        {
            var b = Duel();
            b.ClearDuel();
            b.BeginConcert(100, 0);
            for (int i = 0; i < TrailBossRules.ConcertGaugeMax; i++) b.OnConcertHit(false, 1);
            int before = b.ConcertPoints;
            Assert.IsTrue(b.CanCast);
            Assert.IsTrue(b.Cast(2));
            Assert.IsTrue(b.SoloActive(3));
            b.OnConcertHit(true, 3);
            Assert.AreEqual(before + 4, b.ConcertPoints, "솔로 중 완벽 = 2 × 2");
            Assert.AreEqual(0, b.Gauge, "솔로 중에는 게이지가 다시 차지 않는다");
            Assert.IsFalse(b.SoloActive(2 + TrailBossRules.SoloSeconds + 0.01));
        }

        [Test]
        public void ConcertNeedHasFloor()
        {
            Assert.AreEqual(4, TrailBossRules.ConcertNeed(0));
            Assert.AreEqual(12, TrailBossRules.ConcertNeed(10));
        }

        [Test]
        public void StatsGrowOnBoss()
        {
            var m = new MonsterInstance { Hp = 10, Attack = 4, Speed = 6 };
            TrailBossRules.ApplyStats(m);
            Assert.AreEqual(15, m.Hp);
            Assert.AreEqual(6, m.Attack);
            Assert.AreEqual(9, m.Speed);
        }

        [Test]
        public void HarderBossesGetNormalConcert()
        {
            Assert.AreEqual(BandDifficulty.Easy, TrailBossRules.ConcertDifficulty(3));
            Assert.AreEqual(BandDifficulty.Normal, TrailBossRules.ConcertDifficulty(4));
            Assert.AreEqual(BandDifficulty.Normal, TrailBossRules.ConcertDifficulty(5));
            Assert.AreEqual(BandDifficulty.Hard, TrailBossRules.ConcertDifficulty(6)); // ★6 주인(12-18)
        }

        [Test]
        public void EveryHabitatHasItsOwnBossOneGradeAbove()
        {
            // 서식지마다 흔적 길에서만 나오는 우두머리 한 종, 늪·동굴 등급이 겹치지 않게 ★3~★6(사용자 12-18).
            var seen = new System.Collections.Generic.HashSet<string>();
            int prevGrade = 0;
            foreach (var h in new[] { HabitatId.Glade, HabitatId.Spring, HabitatId.Swamp, HabitatId.Cave })
            {
                var spec = MonsterCatalog.Get(TrailBossRules.SpeciesFor(h));
                Assert.IsNotNull(spec, h.ToString());
                Assert.IsTrue(spec.IsTrailBoss, spec.Id);
                Assert.IsTrue(seen.Add(spec.Id), spec.Id + " 우두머리가 두 서식지에 겹친다");
                Assert.Greater(spec.Grade, prevGrade, spec.Id + " 등급은 서식지 순서대로 올라간다");
                prevGrade = spec.Grade;
                // 흔적 길 끝 말고는 나오지 않는다.
                Assert.IsNull(EncounterRules.Eligibility(spec, h, new VisitContext { ShepherdLevel = ShepherdLevelRules.MaxLevel }), spec.Id);
                Assert.IsFalse(spec.CanAppear(h, TimeSlot.Day, Weather.Sun), spec.Id);
                Assert.IsFalse(CollectionRules.SetOf(h).Contains(spec.Id), spec.Id + " 서식지 모으기에 들면 흔적 운에 달린다");
            }
            Assert.AreEqual(6, prevGrade, "동굴 우두머리는 ★6 주인");
            // 우두머리를 다 못 잡아도 전설 노래새 조건(다른 라비 모두)은 채워진다.
            var caught = new System.Collections.Generic.List<string>();
            foreach (var s in MonsterCatalog.All.Values) if (!s.IsLegend && !s.IsTrailBoss) caught.Add(s.Id);
            Assert.IsTrue(EncounterRules.AllFriendsCaught(caught));
        }

        [Test]
        public void GradeSixIsHarderThanFive()
        {
            var five = GestureRules.ForGrade(5, 110);
            var six = GestureRules.ForGrade(6, 110);
            Assert.AreEqual(6, six.Grade);
            Assert.Greater(six.MinGestures, five.MinGestures);
            Assert.Greater(six.OffBeatChance, five.OffBeatChance);
            Assert.Greater(six.WrongPenalty, five.WrongPenalty);
            Assert.AreEqual(five.Window, six.Window, "판정 폭은 모든 등급이 같다");
            Assert.AreEqual(11, TameLevelRules.RecommendedLevel(6), "★6 추천 레벨은 재화 표(ShepherdLevelRules)와 같다");
            for (int g = 1; g <= 6; g++) Assert.AreEqual(ShepherdLevelRules.RecommendedLevel(g), TameLevelRules.RecommendedLevel(g), "★" + g);
        }

        [Test]
        public void BossLevelFollowsHabitatUnlockTable()
        {
            // 해금 레벨 + 2와 우두머리 등급 추천 레벨 중 높은 것(12-18: ★6 동굴 우두머리는 추천 Lv11).
            Assert.AreEqual(ShepherdLevelRules.LevelFor(LevelUnlock.Glade) + 2, TrailBossRules.RequiredLevel(HabitatId.Glade));
            int cave = Math.Max(ShepherdLevelRules.LevelFor(LevelUnlock.Cave) + 2, ShepherdLevelRules.RecommendedLevel(6));
            Assert.AreEqual(cave, TrailBossRules.RequiredLevel(HabitatId.Cave));
            foreach (var h in new[] { HabitatId.Glade, HabitatId.Spring, HabitatId.Swamp, HabitatId.Cave })
                Assert.GreaterOrEqual(TrailBossRules.RequiredLevel(h), TameLevelRules.RecommendedLevel(MonsterCatalog.Get(TrailBossRules.SpeciesFor(h)).Grade), h + ": 나오자마자 레벨이 모자라면 안 된다");
            Assert.Less(TrailBossRules.RequiredLevel(HabitatId.Glade), TrailBossRules.RequiredLevel(HabitatId.Spring));
            Assert.Less(TrailBossRules.RequiredLevel(HabitatId.Swamp), TrailBossRules.RequiredLevel(HabitatId.Cave));
        }

        [Test]
        public void GateReportsFirstMissingStep()
        {
            int lv = TrailBossRules.RequiredLevel(HabitatId.Spring);
            Assert.AreEqual(BossGate.Tutorial, TrailBossRules.Gate(HabitatId.Spring, false, 0, 0, false, 1));
            Assert.AreEqual(BossGate.Companion, TrailBossRules.Gate(HabitatId.Spring, true, 0, 0, false, 1));
            Assert.AreEqual(BossGate.Concert, TrailBossRules.Gate(HabitatId.Spring, true, 1, 0, false, 1));
            Assert.AreEqual(BossGate.Instrument, TrailBossRules.Gate(HabitatId.Spring, true, 1, 1, false, 1));
            Assert.AreEqual(BossGate.Level, TrailBossRules.Gate(HabitatId.Spring, true, 1, 1, true, lv - 1));
            Assert.AreEqual(BossGate.Ready, TrailBossRules.Gate(HabitatId.Spring, true, 1, 1, true, lv));
        }

        [Test]
        public void EverySpeciesHasSkillNameInAllLanguages()
        {
            string path = FindStrings();
            Assert.IsNotNull(path, "번역표 파일을 찾지 못함");
            var table = LocalizationTable.Parse(File.ReadAllText(path));
            foreach (var spec in MonsterCatalog.All.Values)
            {
                string key = CompanionSkillRules.NameKey(spec.Id);
                foreach (Language lang in Enum.GetValues(typeof(Language)))
                    Assert.IsFalse(string.IsNullOrEmpty(table.Get(key, lang)), key + " " + lang);
            }
        }

        [Test]
        public void SkillColorsAreSoft()
        {
            foreach (SkillFx f in Enum.GetValues(typeof(SkillFx)))
            {
                int r, g, b;
                CompanionSkillRules.ColorOf(f, out r, out g, out b);
                int max = Math.Max(r, Math.Max(g, b)), min = Math.Min(r, Math.Min(g, b));
                Assert.Less(max - min, 140, f + " 채도가 너무 높음(작업 규칙 10번: 눈이 편하게)");
            }
        }

        private static string FindStrings()
        {
            foreach (string start in new[] { Directory.GetCurrentDirectory(), AppContext.BaseDirectory })
            {
                var dir = new DirectoryInfo(start);
                while (dir != null)
                {
                    string p = Path.Combine(dir.FullName, "Assets", "_Project", "Localization", "Resources", "Strings.txt");
                    if (File.Exists(p)) return p;
                    dir = dir.Parent;
                }
            }
            return null;
        }
    }
}
