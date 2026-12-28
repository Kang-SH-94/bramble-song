// 역할: 의상 세트(별빛 무대·벨벳 밤무대) 규칙 테스트 — 사기·갈아입기·색과 같이 못 입기, 옛 저장, 낱장 그림이 빠짐없는지.
using System.Collections.Generic;
using BrambleSong.Logic;
using NUnit.Framework;

namespace BrambleSong.Tests
{
    public class OutfitSetTests
    {
        private const int Star = (int)OutfitSet.StarStage;

        // 저장소(또는 Unity 프로젝트) 폴더를 위로 올라가며 찾는다
        private static string AssetPath(string under)
        {
            for (var dir = new System.IO.DirectoryInfo(TestContext.CurrentContext.TestDirectory); dir != null; dir = dir.Parent)
            {
                string path = System.IO.Path.Combine(dir.FullName, "Assets", "_Project", under);
                if (System.IO.File.Exists(path) || System.IO.Directory.Exists(path)) return path;
            }
            Assert.Fail("파일을 못 찾음: " + under);
            return null;
        }

        [Test]
        public void BuyCostsThreadsOnceAndWears()
        {
            var s = new SaveData { Threads = OutfitSetRules.Price - 1 };
            Assert.IsFalse(OutfitSetRules.Buy(s, Star), "모자라면 못 산다");
            Assert.IsFalse(OutfitSetRules.Wear(s, Star), "안 산 의상은 못 입는다");
            s.Threads = OutfitSetRules.Price + 1;
            Assert.IsTrue(OutfitSetRules.Buy(s, Star));
            Assert.AreEqual(1, s.Threads);
            Assert.AreEqual(OutfitSet.StarStage, OutfitSetRules.Worn(s));
            s.Threads = 99;
            Assert.IsFalse(OutfitSetRules.Buy(s, Star), "두 번 사지 않는다");
            Assert.IsTrue(OutfitSetRules.Wear(s, 0));
            Assert.AreEqual(OutfitSet.None, OutfitSetRules.Worn(s));
            Assert.IsTrue(OutfitSetRules.Wear(s, Star), "산 의상은 다시 입는다");
        }

        [Test]
        public void OldOrBrokenSavesWearEverydayClothes()
        {
            var old = new SaveData { OwnedOutfitSets = null, OutfitSet = Star };
            Assert.AreEqual(OutfitSet.None, OutfitSetRules.Worn(old));
            SaveMigrator.Migrate(old);
            Assert.IsNotNull(old.OwnedOutfitSets);
            Assert.AreEqual(OutfitSet.None, OutfitSetRules.Worn(new SaveData { OutfitSet = 99 }));
            Assert.AreEqual(OutfitSet.None, OutfitSetRules.Worn(null));
        }

        [Test]
        public void LookingAtAnOutfitChangesNothingUntilTheButton()
        {
            var s = new SaveData { Threads = 50 };
            var t = new WardrobeTryOn();
            t.Pick(s, OutfitPart.Hat, 3);
            t.Look(Star);
            Assert.AreEqual(OutfitSet.StarStage, t.ShownSet(s));
            Assert.AreEqual(OutfitSet.None, OutfitSetRules.Worn(s), "사기 전에는 저장이 안 바뀐다");
            Assert.IsFalse(t.CanWear(s), "안 가진 옷은 입기 단추가 아니라 사기 단추");
            Assert.AreEqual(OutfitSetRules.Price, t.Cost(s), "같이 못 입는 색 값은 받지 않는다");
            Assert.AreEqual(OutfitSetRules.Price, t.BuyAll(s));
            Assert.AreEqual(50 - OutfitSetRules.Price, s.Threads);
            Assert.AreEqual(OutfitSet.StarStage, OutfitSetRules.Worn(s));
            Assert.AreEqual(0, t.Count(s));

            // 가진 옷도 카드를 눌러 구경만 하면 그대로고, 단추를 눌러야 갈아입는다
            t.Look(0);
            Assert.AreEqual(OutfitSet.StarStage, OutfitSetRules.Worn(s));
            Assert.AreEqual(3, t.Shown(s, OutfitPart.Hat), "입어 보던 색은 다른 의상을 보고 와도 남는다");
            t.ClearColors();
            Assert.IsTrue(t.CanWear(s));
            Assert.IsTrue(t.WearShown(s));
            Assert.AreEqual(OutfitSet.None, OutfitSetRules.Worn(s));
            Assert.IsFalse(t.WearShown(s), "이미 입은 옷");
            t.Look(Star);
            Assert.AreEqual(0, t.Count(s), "산 옷은 다시 값을 받지 않는다");
            Assert.IsTrue(t.WearShown(s));
        }

        // 별빛 무대를 고른 뒤 색을 누르면 의상이 벗겨지고 원래 옷으로 돌아가던 버그(12-26 사용자 지적).
        [Test]
        public void PickingAColorDoesNotTakeTheSetOff()
        {
            var s = new SaveData { Threads = 50, OutfitHat = 3 };
            s.OwnedOutfits.Add(WardrobeRules.Code(OutfitPart.Hat, 3));
            var t = new WardrobeTryOn();
            t.Look(Star);
            foreach (int color in new[] { 0, 1, 3 }) Assert.IsFalse(t.Pick(s, OutfitPart.Hat, color));
            Assert.AreEqual(OutfitSet.StarStage, t.ShownSet(s), "입어 보는 동안");
            Assert.AreEqual(OutfitSetRules.Price, t.BuyAll(s));
            foreach (int color in new[] { 0, 1, 3 }) Assert.IsFalse(t.Pick(s, OutfitPart.Hat, color));
            Assert.AreEqual(OutfitSet.StarStage, OutfitSetRules.Worn(s), "산 뒤");
            Assert.AreEqual(0, t.Count(s));
            t.Look(0);
            Assert.IsTrue(t.WearShown(s));
            Assert.AreEqual(3, WardrobeRules.Worn(s, OutfitPart.Hat), "평상복으로 돌아오면 고른 색이 그대로다");
            t.Pick(s, OutfitPart.Scarf, 1);
            Assert.AreEqual(1, t.Shown(s, OutfitPart.Scarf), "평상복에서는 다시 색을 고른다");
        }

        // 의상을 입은 채 평상복 색을 사면 산 색이 바로 보이게 평상복으로 갈아입는다.
        [Test]
        public void BuyingColorsWhileInAnOutfitShowsTheColors()
        {
            var s = new SaveData { Threads = 50 };
            Assert.IsTrue(OutfitSetRules.Buy(s, Star));
            var t = new WardrobeTryOn();
            t.Look(0);
            t.Pick(s, OutfitPart.Shirt, 2);
            Assert.AreEqual(OutfitSet.StarStage, OutfitSetRules.Worn(s));
            Assert.AreEqual(WardrobeRules.Price, t.BuyAll(s));
            Assert.AreEqual(OutfitSet.None, OutfitSetRules.Worn(s));
            Assert.AreEqual(2, WardrobeRules.Worn(s, OutfitPart.Shirt));
        }

        [Test]
        public void EveryOutfitHasPicturesAndWords()
        {
            string dir = AssetPath("Art/NewArt/Resources/NewArt");
            Assert.AreEqual(OutfitSetRules.Count * 2, System.IO.Directory.GetFiles(dir, "illust_*.bytes").Length, "의상마다 남녀 일러스트 한 장씩(OutfitIllust 표에도 적는다)");
            string strings = System.IO.File.ReadAllText(AssetPath("Localization/Resources/Strings.txt"));
            for (int i = 0; i < OutfitSetRules.Count; i++)
            {
                StringAssert.Contains("\n" + OutfitSetRules.NameKey(i) + "\t", strings);
                StringAssert.Contains("\n" + OutfitSetRules.AboutKey(i) + "\t", strings);
                for (int k = 0; i > 0 && k < OutfitSetRules.ItemLines; k++)
                {
                    StringAssert.Contains("\n" + OutfitSetRules.ItemKey(i, false, k) + "\t", strings);
                    StringAssert.Contains("\n" + OutfitSetRules.ItemKey(i, true, k) + "\t", strings);
                }
            }
        }

        [Test]
        public void EveryPlainShepherdFrameHasAnOutfitFrame()
        {
            CheckFrames(OutfitSet.StarStage, OutfitStarAtlasTable.Entries, OutfitStarAtlasTable.AtlasWidth, OutfitStarAtlasTable.AtlasHeight);
            CheckFrames(OutfitSet.VelvetNight, OutfitVelvetAtlasTable.Entries, OutfitVelvetAtlasTable.AtlasWidth, OutfitVelvetAtlasTable.AtlasHeight);
            for (int i = 1; i < OutfitSetRules.Count; i++) Assert.IsNotNull(NewArtRules.OutfitPrefix((OutfitSet)i), "의상 낱장 이름이 없다: " + i);
        }

        private static void CheckFrames(OutfitSet set, NewArtAtlasTable.Entry[] entries, int width, int height)
        {
            string prefix = NewArtRules.OutfitPrefix(set);
            var frames = new HashSet<string>();
            foreach (var e in entries)
            {
                Assert.IsTrue(frames.Add(e.Key), "같은 칸이 두 번: " + e.Key);
                Assert.IsTrue(e.X >= 0 && e.Y >= 0 && e.X + e.W <= width && e.Y + e.H <= height, e.Key);
            }
            int checkedFrames = 0;
            foreach (var e in NewArtAtlasTable.Entries)
            {
                if (!e.Key.StartsWith(NewArtRules.MaleBase) && !e.Key.StartsWith(NewArtRules.FemaleBase)) continue;
                Assert.IsTrue(frames.Contains(prefix + e.Key), set + " 낱장이 없다: " + e.Key);
                checkedFrames++;
            }
            Assert.Greater(checkedFrames, 20);
            foreach (var key in frames)
                if (!key.StartsWith(NewArtRules.BlendShadowPrefix)) Assert.IsTrue(frames.Contains(NewArtRules.BlendShadowPrefix + key.Replace(NewArtRules.LeftLightSuffix, "")), "발밑 그림자가 없다: " + key);
            string left = prefix + "player.walk.1" + NewArtRules.LeftLightSuffix;
            if (NewArtRules.ShepherdEnabled) Assert.AreEqual(left, NewArtRules.AtlasKey(left, frames.Contains), "GroundBlend가 왼쪽 보기 그림을 찾을 수 있어야 한다");
        }
    }
}
