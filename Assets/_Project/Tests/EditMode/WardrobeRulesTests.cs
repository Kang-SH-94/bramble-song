// 역할: 옷장 규칙 테스트(실타래로 사기·입기, 옛 저장의 실타래 채우기, 그림 글자·팔레트 맞춤).
using System.Collections.Generic;
using System.IO;
using BrambleSong.Logic;
using NUnit.Framework;

namespace BrambleSong.Tests
{
    public class WardrobeRulesTests
    {
        [Test]
        public void DefaultColorsAreOwnedAndWorn()
        {
            var s = new SaveData();
            for (int p = 0; p < WardrobeRules.PartCount; p++)
            {
                Assert.IsTrue(WardrobeRules.IsOwned(s, (OutfitPart)p, 0));
                Assert.AreEqual(0, WardrobeRules.Worn(s, (OutfitPart)p));
            }
            Assert.IsTrue(WardrobeRules.IsDefault(s));
        }

        [Test]
        public void BuyCostsThreadsAndWears()
        {
            var s = new SaveData { Threads = WardrobeRules.Price + 1 };
            Assert.IsFalse(WardrobeRules.Wear(s, OutfitPart.Hat, 2), "안 가진 색은 못 입는다");
            Assert.IsTrue(WardrobeRules.Buy(s, OutfitPart.Hat, 2));
            Assert.AreEqual(1, s.Threads);
            Assert.AreEqual(2, WardrobeRules.Worn(s, OutfitPart.Hat));
            Assert.IsFalse(WardrobeRules.IsDefault(s));
            Assert.IsFalse(WardrobeRules.Buy(s, OutfitPart.Hat, 2), "두 번 사지 않는다");
            Assert.IsFalse(WardrobeRules.Buy(s, OutfitPart.Scarf, 1), "실타래가 모자라면 못 산다");
            Assert.IsTrue(WardrobeRules.Wear(s, OutfitPart.Hat, 0));
            Assert.IsTrue(WardrobeRules.Wear(s, OutfitPart.Hat, 2), "산 색은 다시 입을 수 있다");
        }

        [Test]
        public void BrokenSaveValuesFallBackToDefault()
        {
            var s = new SaveData { OutfitShirt = 9, OutfitScarf = 3 }; // 범위 밖 / 안 산 색
            Assert.AreEqual(0, WardrobeRules.Worn(s, OutfitPart.Shirt));
            Assert.AreEqual(0, WardrobeRules.Worn(s, OutfitPart.Scarf));
        }

        [Test]
        public void OldSaveGetsThreadsForClaimedMilestonesOnce()
        {
            var s = new SaveData();
            s.ClaimedMilestones.Add((int)MilestoneId.Species3);
            s.ClaimedMilestones.Add((int)MilestoneId.Species7);
            int expect = MilestoneRules.Get(MilestoneId.Species3).RewardThreads + MilestoneRules.Get(MilestoneId.Species7).RewardThreads;
            Assert.IsTrue(SaveMigrator.Migrate(s));
            Assert.AreEqual(expect, s.Threads);
            WardrobeRules.InitFromProgress(s);
            Assert.AreEqual(expect, s.Threads, "한 번만 채운다");
        }

        [Test]
        public void ClaimOnOldSaveCountsNewMilestoneOnce()
        {
            var s = new SaveData();
            s.ClaimedMilestones.Add((int)MilestoneId.Requests5); // 옷장 전에 받은 기록
            s.RequestsDone = 15;
            Assert.IsTrue(MilestoneRules.Claim(s, MilestoneId.Requests15));
            Assert.AreEqual(MilestoneRules.Get(MilestoneId.Requests5).RewardThreads + MilestoneRules.Get(MilestoneId.Requests15).RewardThreads, s.Threads);
        }

        [Test]
        public void NewGameDoesNotRefillThreads()
        {
            var s = new SaveData { WardrobeVersion = 1 };
            s.ClaimedMilestones.Add((int)MilestoneId.Species3);
            WardrobeRules.InitFromProgress(s);
            Assert.AreEqual(0, s.Threads);
        }

        [Test]
        public void RampsMatchLettersAndPalette()
        {
            string root = PixelArtSources.FindSourceRoot(TestContext.CurrentContext.TestDirectory) ?? PixelArtSources.FindSourceRoot(Directory.GetCurrentDirectory());
            Assert.IsNotNull(root);
            var palette = PixelPalette.Parse(File.ReadAllText(Path.Combine(root, "palette.txt")));
            string player = File.ReadAllText(Path.Combine(root, "Characters/player.txt"));
            string colorsLine = null;
            foreach (var l in player.Split('\n')) if (l.StartsWith("colors ")) colorsLine = l;
            Assert.IsNotNull(colorsLine);
            for (int p = 0; p < WardrobeRules.PartCount; p++)
            {
                Assert.AreEqual(WardrobeRules.ColorsPerPart, WardrobeRules.Ramps[p].Length);
                foreach (char c in WardrobeRules.Letters[p]) StringAssert.Contains(" " + c + "=", colorsLine, "player.txt에 없는 글자 " + c);
                // 0번(기본) 색 = 지금 그림 색이어야 기본 옷이 그대로 보인다
                for (int i = 0; i < WardrobeRules.Letters[p].Length; i++)
                    StringAssert.Contains(" " + WardrobeRules.Letters[p][i] + "=" + WardrobeRules.Ramps[p][0][i] + " ", colorsLine + " ");
                foreach (var ramp in WardrobeRules.Ramps[p])
                {
                    Assert.AreEqual(WardrobeRules.Letters[p].Length, ramp.Length);
                    foreach (var name in ramp) Assert.IsTrue(palette.Colors.ContainsKey(name), "팔레트에 없는 색 " + name);
                }
            }
        }

        // 악기(하프 금빛·북·기타 빨강)는 옷 글자를 쓰지 않아야 옷 색을 바꿔도 그대로다.
        [Test]
        public void InstrumentsDoNotUseOutfitLetters()
        {
            string root = PixelArtSources.FindSourceRoot(TestContext.CurrentContext.TestDirectory) ?? PixelArtSources.FindSourceRoot(Directory.GetCurrentDirectory());
            var sprites = PixelArtSources.LoadAll(root);
            var map = new Dictionary<char, string>();
            WardrobeRules.ColorMap(1, 1, 1, map);
            foreach (var s in sprites)
            {
                if (s.Name != "player.act") continue;
                foreach (var f in s.Frames)
                {
                    // 몸(목동)은 가로 0~23칸 안에 있다. 그 밖 아래쪽(악기 자리, 모자 챙보다 아래)에 모자·목도리 글자가 있으면 악기가 옷 색을 탄다.
                    for (int y = 0; y < f.Rows.Length; y++)
                        for (int x = 24; x < f.Rows[y].Length; x++)
                        {
                            char c = f.Rows[y][x];
                            bool hatOrScarf = WardrobeRules.Letters[0].IndexOf(c) >= 0 || WardrobeRules.Letters[1].IndexOf(c) >= 0;
                            if (hatOrScarf && y >= 19) Assert.Fail(f.Key + " (" + x + "," + y + ") 악기 자리에 옷 글자 '" + c + "'");
                        }
                }
            }
        }

        [Test]
        public void RecolorChangesOnlyOutfitPixels()
        {
            string root = PixelArtSources.FindSourceRoot(TestContext.CurrentContext.TestDirectory) ?? PixelArtSources.FindSourceRoot(Directory.GetCurrentDirectory());
            var palette = PixelPalette.Parse(File.ReadAllText(Path.Combine(root, "palette.txt")));
            var sprites = PixelSheetParser.Parse(File.ReadAllText(Path.Combine(root, OutfitPixels.SourceFile)), palette, OutfitPixels.SourceFile);
            var map = new Dictionary<char, string>();
            WardrobeRules.ColorMap(2, 0, 0, map); // 회색 모자만
            int changed = 0, other = 0;
            foreach (var s in sprites)
                foreach (var f in s.Frames)
                {
                    var px = OutfitPixels.Recolor(s, f, map, palette);
                    for (int y = 0; y < s.Height; y++)
                        for (int x = 0; x < s.Width; x++)
                        {
                            int i = (s.Height - 1 - y) * s.Width + x;
                            if (px[i] == f.Pixels[i]) continue;
                            if (WardrobeRules.Letters[0].IndexOf(f.Rows[y][x]) >= 0) changed++;
                            else other++;
                        }
                }
            Assert.Greater(changed, 0, "모자 픽셀이 바뀐다");
            Assert.AreEqual(0, other, "모자 밖 픽셀은 그대로");
            map.Clear();
            var first = sprites[0];
            CollectionAssert.AreEqual(first.Frames[0].Pixels, OutfitPixels.Recolor(first, first.Frames[0], map, palette), "기본 옷은 원래 그림 그대로");
        }

        [Test]
        public void PlayerKeyMatchesOnlyShepherd()
        {
            Assert.IsTrue(OutfitPixels.IsPlayerKey("player.idle.0"));
            Assert.IsTrue(OutfitPixels.IsPlayerKey("player.act.harp.1"));
            Assert.IsFalse(OutfitPixels.IsPlayerKey("playerx.idle.0"));
            Assert.IsFalse(OutfitPixels.IsPlayerKey("monster.fox.idle.0"));
            Assert.IsFalse(OutfitPixels.IsPlayerKey(null));
        }
    }
}
