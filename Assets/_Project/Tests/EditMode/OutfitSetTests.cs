// 역할: 의상 세트(별빛 무대) 규칙 테스트 — 사기·갈아입기·색과 같이 못 입기, 옛 저장, 낱장 그림이 빠짐없는지.
using System.Collections.Generic;
using BrambleSong.Logic;
using NUnit.Framework;

namespace BrambleSong.Tests
{
    public class OutfitSetTests
    {
        private const int Star = (int)OutfitSet.StarStage;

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
        public void SetAndColorsAreNotTriedTogether()
        {
            var s = new SaveData { Threads = 50 };
            var t = new WardrobeTryOn();
            t.Pick(s, OutfitPart.Hat, 3);
            Assert.IsFalse(t.PickSet(s, Star), "사기 전에는 저장이 안 바뀐다");
            Assert.AreEqual(OutfitSet.StarStage, t.ShownSet(s));
            Assert.AreEqual(OutfitSetRules.Price, t.Cost(s), "같이 못 입는 색 값은 받지 않는다");
            t.PickSet(s, Star);
            Assert.AreEqual(0, t.Count(s), "다시 누르면 벗는다");
            t.PickSet(s, Star);
            Assert.AreEqual(OutfitSetRules.Price, t.BuyAll(s));
            Assert.AreEqual(50 - OutfitSetRules.Price, s.Threads);
            Assert.AreEqual(OutfitSet.StarStage, OutfitSetRules.Worn(s));
            Assert.AreEqual(0, t.Count(s));
        }

        // 별빛 무대를 고른 뒤 색을 누르면 의상이 벗겨지고 원래 옷으로 돌아가던 버그(12-26 사용자 지적).
        [Test]
        public void PickingAColorDoesNotTakeTheSetOff()
        {
            var s = new SaveData { Threads = 50, OutfitHat = 3 };
            s.OwnedOutfits.Add(WardrobeRules.Code(OutfitPart.Hat, 3));
            var t = new WardrobeTryOn();
            t.PickSet(s, Star);
            foreach (int color in new[] { 0, 1, 3 }) Assert.IsFalse(t.Pick(s, OutfitPart.Hat, color));
            Assert.AreEqual(OutfitSet.StarStage, t.ShownSet(s), "입어 보는 동안");
            Assert.AreEqual(OutfitSetRules.Price, t.BuyAll(s));
            foreach (int color in new[] { 0, 1, 3 }) Assert.IsFalse(t.Pick(s, OutfitPart.Hat, color));
            Assert.AreEqual(OutfitSet.StarStage, OutfitSetRules.Worn(s), "산 뒤");
            Assert.AreEqual(0, t.Count(s));
            Assert.IsTrue(t.PickSet(s, 0));
            Assert.AreEqual(3, WardrobeRules.Worn(s, OutfitPart.Hat), "평상복으로 돌아오면 고른 색이 그대로다");
            t.Pick(s, OutfitPart.Scarf, 1);
            Assert.AreEqual(1, t.Shown(s, OutfitPart.Scarf), "평상복에서는 다시 색을 고른다");
        }

        [Test]
        public void WardrobeFitsTheScreenWithoutScrolling()
        {
            // 창 머리·탭·꼬리 130, 옷장의 위 줄·살 것 줄·단추 줄·여백 86, 줄 사이 3칸. 화면 540에서 위아래 64를 뺀 476 안이어야 사기 단추가 바로 보인다.
            Assert.LessOrEqual(130 + 86 + WardrobeRules.PartCount * (WardrobeRules.RowHeight + 3) + OutfitSetRules.RowHeight, 540 - 64);
        }

        [Test]
        public void EveryPlainShepherdFrameHasAStarFrame()
        {
            var star = new HashSet<string>();
            foreach (var e in OutfitStarAtlasTable.Entries)
            {
                Assert.IsTrue(star.Add(e.Key), "같은 칸이 두 번: " + e.Key);
                Assert.IsTrue(e.X >= 0 && e.Y >= 0 && e.X + e.W <= OutfitStarAtlasTable.AtlasWidth && e.Y + e.H <= OutfitStarAtlasTable.AtlasHeight, e.Key);
            }
            int checkedFrames = 0;
            foreach (var e in NewArtAtlasTable.Entries)
            {
                if (!e.Key.StartsWith(NewArtRules.MaleBase) && !e.Key.StartsWith(NewArtRules.FemaleBase)) continue;
                Assert.IsTrue(star.Contains(NewArtRules.StarPrefix + e.Key), "별빛 무대 낱장이 없다: " + e.Key);
                checkedFrames++;
            }
            Assert.Greater(checkedFrames, 20);
            foreach (var key in star)
                if (!key.StartsWith(NewArtRules.BlendShadowPrefix)) Assert.IsTrue(star.Contains(NewArtRules.BlendShadowPrefix + key.Replace(NewArtRules.LeftLightSuffix, "")), "발밑 그림자가 없다: " + key);
            string left = NewArtRules.StarPrefix + "player.walk.1" + NewArtRules.LeftLightSuffix;
            if (NewArtRules.ShepherdEnabled) Assert.AreEqual(left, NewArtRules.AtlasKey(left, star.Contains), "GroundBlend가 왼쪽 보기 그림을 찾을 수 있어야 한다");
        }
    }
}
