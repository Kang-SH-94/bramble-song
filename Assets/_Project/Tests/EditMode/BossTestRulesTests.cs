// 역할: 노래 테스트 화면의 우두머리전(시험용) 규칙 테스트. 네 우두머리를 모두 고를 수 있는지, 두 단계가 이어지는지, 실제 저장을 건드리지 않는지 본다.
// 붙이는 곳: 없음 (EditMode 테스트).
using System.IO;
using BrambleSong.Logic;
using NUnit.Framework;

namespace BrambleSong.Tests
{
    public class BossTestRulesTests
    {
        [TestCase(HabitatId.Glade, BossDefense.Fog)]
        [TestCase(HabitatId.Spring, BossDefense.Thorns)]
        [TestCase(HabitatId.Swamp, BossDefense.Fog)]
        [TestCase(HabitatId.Cave, BossDefense.Thorns)]
        public void EveryBossCanBeTriedWithItsRealDefense(HabitatId habitat, BossDefense defense)
        {
            string id = TrailBossRules.SpeciesFor(habitat);
            // 노래 테스트 목록은 달래기 곡이 있는 종만 보여 준다
            Assert.IsTrue(CalmSongBook.Has(id, MonsterCatalog.Get(id).StartMood), id);
            var duel = BossTestRules.Open(id, BossTestStart.FirstStage);
            Assert.AreEqual(BossStage.Duel, duel.Stage);
            Assert.AreEqual(defense, duel.Defense);
            Assert.IsTrue(duel.HasCompanion);
        }

        [Test]
        public void ConcertOnlyStartsRightBeforeTheConcertAndCanBeWon()
        {
            var duel = BossTestRules.Open("flowerbadger", BossTestStart.ConcertOnly);
            Assert.AreEqual(BossStage.ConcertReady, duel.Stage);
            duel.BeginConcert(10, 0);
            Assert.AreEqual(0, BossTestRules.BrokenPercent(duel));
            for (int i = 0; i < 10; i++) duel.OnConcertHit(true, i);
            Assert.AreEqual(100, BossTestRules.BrokenPercent(duel));
            Assert.AreEqual(BossStage.Won, duel.FinishConcert(false));
        }

        [Test]
        public void LosingTheConcertEndsTheTest()
        {
            var duel = BossTestRules.Open("mistheron", BossTestStart.ConcertOnly);
            duel.BeginConcert(100, 0);
            duel.OnConcertHit(true, 0);
            Assert.AreEqual(BossStage.Lost, duel.FinishConcert(false));
            Assert.Less(BossTestRules.BrokenPercent(duel), 100);
        }

        [Test]
        public void PlainTamingAndOrdinaryLabiHaveNoBossFight()
        {
            Assert.IsNull(BossTestRules.Open("flowerbadger", BossTestStart.PlainTaming));
            Assert.IsNull(BossTestRules.Open("mouse", BossTestStart.FirstStage));
        }

        /// <summary>시험이 실제 기회 수·도감·저장 파일을 바꾸는 함수를 부르지 않는다.</summary>
        [Test]
        public void TestFightNeverTouchesTheRealSave()
        {
            foreach (var file in new[] { "BossTestRun.cs", "SongTestScreen.cs", "Logic/BossTestRules.cs" })
            {
                string code = File.ReadAllText(Path.Combine(ScriptsUi(), file));
                foreach (var word in new[] { "EndBout", "MarkMet", "TriesFor", "DexFor", "StoreSave", "SaveService", "FinishTaming", "CalmMemory", "Tutorial." })
                    StringAssert.DoesNotContain(word, code, file);
            }
        }

        private static string ScriptsUi()
        {
            for (var d = new DirectoryInfo(TestContext.CurrentContext.TestDirectory); d != null; d = d.Parent)
            {
                string p = Path.Combine(d.FullName, "Assets/_Project/Scripts/UI");
                if (Directory.Exists(p)) return p;
            }
            return "Assets/_Project/Scripts/UI"; // Unity Test Runner는 프로젝트 폴더에서 돈다
        }
    }
}
