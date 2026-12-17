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
        }

        [Test]
        public void BossLevelFollowsHabitatUnlockTable()
        {
            Assert.AreEqual(ShepherdLevelRules.LevelFor(LevelUnlock.Glade) + 2, TrailBossRules.RequiredLevel(HabitatId.Glade));
            Assert.AreEqual(ShepherdLevelRules.LevelFor(LevelUnlock.Cave) + 2, TrailBossRules.RequiredLevel(HabitatId.Cave));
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
