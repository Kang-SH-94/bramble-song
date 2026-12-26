// 역할: 노트 이펙트를 얻고 갈아 끼우는 규칙(RhythmBurstRules)과 이펙트 그림 파일을 검사한다. 어디에 쓰나: EditMode 테스트(Unity 없이 dotnet에서도 돈다).
using System.IO;
using System.Linq;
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
        public void EveryEffectHasFourPictures()
        {
            var dir = new DirectoryInfo(TestContext.CurrentContext.TestDirectory);
            while (dir != null && !Directory.Exists(Path.Combine(dir.FullName, "Assets", "_Project"))) dir = dir.Parent;
            Assert.IsNotNull(dir);
            string folder = Path.Combine(dir.FullName, "Assets", "_Project", "Art", "Rhythm", "Resources", "RhythmFx");
            foreach (var name in new[] { "star", "note", "snow", "leaf", "fly", "drop" })
                foreach (var color in new[] { "blue", "green", "gold", "pink" })
                    FileAssert.Exists(Path.Combine(folder, "b_" + name + "_" + color + ".bytes"));
        }
    }
}
