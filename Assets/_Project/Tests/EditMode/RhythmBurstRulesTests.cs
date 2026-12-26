// 역할: 노트 이펙트를 얻고 갈아 끼우는 규칙(RhythmBurstRules)과 이펙트 그림 파일을 검사한다. 어디에 쓰나: EditMode 테스트(Unity 없이 dotnet에서도 돈다).
using System;
using System.IO;
using System.Linq;
using System.Text.RegularExpressions;
using BrambleSong.Logic;
using NUnit.Framework;

namespace BrambleSong.Tests
{
    public class RhythmBurstRulesTests
    {
        [Test]
        public void EveryoneStartsWithFlowersAndTheRestIsSplit()
        {
            var save = new SaveData();
            Assert.AreEqual(RhythmBurst.Flower, RhythmBurstRules.Worn(save));
            Assert.AreEqual(1, RhythmBurstRules.Order.Count(b => RhythmBurstRules.IsOwned(save, b)));
            Assert.AreEqual(3, RhythmBurstRules.Order.Count(b => RhythmBurstRules.SourceOf(b) == FrameSource.Quest));
            Assert.AreEqual(3, RhythmBurstRules.Order.Count(b => RhythmBurstRules.SourceOf(b) == FrameSource.Shop));
            Assert.AreEqual(RhythmBurstRules.Count, RhythmBurstRules.Order.Distinct().Count());
        }

        [Test]
        public void BuyingTakesMelOnceAndUsesIt()
        {
            var save = new SaveData { Coins = RhythmBurstRules.SnowPrice - 1 };
            Assert.IsFalse(RhythmBurstRules.Buy(save, RhythmBurst.Snow), "멜이 모자라면 못 산다");
            save.Coins = RhythmBurstRules.SnowPrice + 5;
            Assert.IsTrue(RhythmBurstRules.Buy(save, RhythmBurst.Snow));
            Assert.AreEqual(5, save.Coins);
            Assert.AreEqual(RhythmBurst.Snow, RhythmBurstRules.Worn(save));
            save.Coins = 9999;
            Assert.IsFalse(RhythmBurstRules.Buy(save, RhythmBurst.Snow), "이미 가진 것은 다시 사지 않는다");
            Assert.AreEqual(9999, save.Coins);
        }

        [Test]
        public void QuestEffectsCannotBeBoughtOrUsedEarly()
        {
            var save = new SaveData { Coins = 99999 };
            Assert.IsFalse(RhythmBurstRules.Buy(save, RhythmBurst.Star));
            Assert.IsFalse(RhythmBurstRules.Wear(save, RhythmBurst.Star));
            save.BurstWorn = (int)RhythmBurst.Star; // 고친 저장이어도 꽃으로 본다
            Assert.AreEqual(RhythmBurst.Flower, RhythmBurstRules.Worn(save));
            save.BurstWorn = 77;
            Assert.AreEqual(RhythmBurst.Flower, RhythmBurstRules.Worn(save));
        }

        [Test]
        public void FinishedQuestsGiveEffectsAndTellOnce()
        {
            var save = new SaveData { NaraeSongSeen = true, StormHawkTamed = true, StarNoteGiven = true };
            Assert.IsTrue(RhythmBurstRules.Wear(save, RhythmBurst.Drop));
            Assert.AreEqual(RhythmBurst.Note, RhythmBurstRules.TakeNews(save));
            Assert.AreEqual(RhythmBurst.Drop, RhythmBurstRules.TakeNews(save));
            Assert.AreEqual(RhythmBurst.Star, RhythmBurstRules.TakeNews(save));
            Assert.IsNull(RhythmBurstRules.TakeNews(save));
        }

        [Test]
        public void OwnedEffectShowsTheTabAndOldSavesStillWork()
        {
            var save = new SaveData { OwnedBursts = null, BurstsTold = null };
            SaveMigrator.Migrate(save);
            Assert.IsNotNull(save.OwnedBursts);
            Assert.IsNotNull(save.BurstsTold);
            Assert.IsFalse(StageGuideRules.ShowsFrameTab(save));
            save.OwnedBursts.Add((int)RhythmBurst.Leaf);
            Assert.IsTrue(StageGuideRules.ShowsFrameTab(save));
        }

        [Test]
        public void EveryEffectHasItsShapes()
        {
            string folder = Path.Combine(ProjectFolder(), "Art", "Rhythm", "Resources", "RhythmFx");
            foreach (var name in new[] { "flower_0", "star_0", "leaf_0", "fly_0", "drop_0", "note_0", "note_1", "note_2", "note_3", "snow_0", "snow_1", "snow_2", "snow_3" })
                FileAssert.Exists(Path.Combine(folder, "b_" + name + ".bytes"));
        }

        /// <summary>이펙트가 모두 노트 줄 색 넷을 써서 모양이 달라도 색감이 똑같아 보였다. 이펙트마다 색 넷의 평균이 서로 뚜렷이 달라야 한다.</summary>
        [Test]
        public void EveryBurstHasItsOwnColors()
        {
            // 색 표는 Unity의 Color를 써서 여기서 바로 부를 수 없다. 글로 읽는다.
            string code = File.ReadAllText(Path.Combine(ProjectFolder(), "Scripts", "Rhythm", "RhythmBurstLook.cs"));
            var averages = Regex.Matches(code, @"Colors = new\[\] \{(.*?)\} ?[,}]").Cast<Match>().Select(m =>
            {
                var c = Regex.Matches(m.Groups[1].Value, @"C\((\d+), (\d+), (\d+)\)").Cast<Match>().ToArray();
                Assert.AreEqual(4, c.Length);
                return Enumerable.Range(1, 3).Select(k => c.Average(x => int.Parse(x.Groups[k].Value))).ToArray();
            }).ToArray();
            Assert.AreEqual(RhythmBurstRules.Count, averages.Length);
            for (int a = 0; a < averages.Length; a++)
                for (int b = a + 1; b < averages.Length; b++)
                {
                    double far = Math.Sqrt(Enumerable.Range(0, 3).Sum(k => Math.Pow(averages[a][k] - averages[b][k], 2)));
                    Assert.Greater(far, 40, (RhythmBurst)a + "와 " + (RhythmBurst)b + "의 색이 너무 비슷하다");
                }
        }

        private static string ProjectFolder()
        {
            var dir = new DirectoryInfo(TestContext.CurrentContext.TestDirectory);
            while (dir != null && !Directory.Exists(Path.Combine(dir.FullName, "Assets", "_Project"))) dir = dir.Parent;
            Assert.IsNotNull(dir);
            return Path.Combine(dir.FullName, "Assets", "_Project");
        }
    }
}
