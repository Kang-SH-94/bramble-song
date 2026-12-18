// 역할: 그림 원본 읽기 규칙과 실제 원본 파일(접지, 빠진 키, 변종)을 검사한다.
using System.Collections.Generic;
using System.IO;
using BrambleSong.Logic;
using NUnit.Framework;

namespace BrambleSong.Tests
{
    public class PixelSheetParserTests
    {
        private static PixelPalette Pal()
        {
            return PixelPalette.Parse("# 설명\nink #2a1f2b\ngold #e8bc4c\nshade #1f3a3260\n");
        }

        private const string Sheet =
            "colors o=ink b=shade\n" +
            "sprite test.box\n" +
            "size 3 2\n" +
            "pivot 1 0\n" +
            "fps walk 8\n" +
            "variant o=gold\n" +
            "frame walk\n" +
            "o..\n" +
            ".bo\n" +
            "frame walk\n" +
            "...\n" +
            "ooo\n";

        [Test]
        public void PaletteReadsAlpha()
        {
            Assert.AreEqual(0x2a1f2bFFu, Pal().Colors["ink"]);
            Assert.AreEqual(0x1f3a3260u, Pal().Colors["shade"]);
        }

        [Test]
        public void FramesGetKeysAndBottomUpPixels()
        {
            var list = PixelSheetParser.Parse(Sheet, Pal(), "test");
            Assert.AreEqual(2, list.Count); // 원래 그림 + 변종
            var s = list[0];
            Assert.AreEqual("test.box.walk.0", s.Frames[0].Key);
            Assert.AreEqual("test.box.walk.1", s.Frames[1].Key);
            Assert.AreEqual(8f, s.Fps["walk"]);
            // 글자 격자 맨 위 줄 "o.."는 텍스처의 맨 위(1번 줄)
            Assert.AreEqual(0x2a1f2bFFu, s.Frames[0].Pixels[1 * 3 + 0]);
            Assert.AreEqual(0u, s.Frames[0].Pixels[0 * 3 + 0]);
            Assert.AreEqual(0x1f3a3260u, s.Frames[0].Pixels[0 * 3 + 1]);
        }

        [Test]
        public void ResDoublesPixelsPerUnitAndCarriesToVariant()
        {
            // 두 배 해상도 그림(res 2)은 PPU도 두 배라 세계 속 크기가 1배 그림과 같다.
            var list = PixelSheetParser.Parse(Sheet.Replace("pivot 1 0\n", "pivot 1 0\nres 2\n"), Pal(), "test");
            Assert.AreEqual(2, list[0].Res);
            Assert.AreEqual(PixelArtSources.PixelsPerUnit * 2, list[0].PixelsPerUnit);
            Assert.AreEqual(2, list[1].Res); // 변종도 같은 해상도
            Assert.AreEqual(1, PixelSheetParser.Parse(Sheet, Pal(), "test")[0].Res); // 없으면 1배
        }

        [Test]
        public void ResOutOfRangeIsRejected()
        {
            Assert.Throws<PixelSheetException>(() => PixelSheetParser.Parse(Sheet.Replace("pivot 1 0\n", "pivot 1 0\nres 9\n"), Pal(), "test"));
        }

        [Test]
        public void VariantRecolorsOnlyMappedLetters()
        {
            var v = PixelSheetParser.Parse(Sheet, Pal(), "test")[1];
            Assert.AreEqual("test.box.variant.walk.0", v.Frames[0].Key);
            Assert.IsTrue(v.IsVariant);
            Assert.AreEqual(0xe8bc4cFFu, v.Frames[0].Pixels[1 * 3 + 0]);
            Assert.AreEqual(0x1f3a3260u, v.Frames[0].Pixels[0 * 3 + 1]);
        }

        [Test]
        public void SingleFrameUsesPlainKey()
        {
            var list = PixelSheetParser.Parse("colors o=ink\nsprite a.b\nsize 1 1\nframe -\no\n", Pal(), "t");
            Assert.AreEqual("a.b", list[0].Frames[0].Key);
        }

        [Test]
        public void WrongWidthUnknownLetterAndUnknownColorFail()
        {
            Assert.Throws<PixelSheetException>(() =>
                PixelSheetParser.Parse("colors o=ink\nsprite a\nsize 2 1\nframe -\no\n", Pal(), "t"));
            Assert.Throws<PixelSheetException>(() =>
                PixelSheetParser.Parse("colors o=ink\nsprite a\nsize 1 1\nframe -\nx\n", Pal(), "t"));
            Assert.Throws<PixelSheetException>(() =>
                PixelSheetParser.Parse("colors o=neon\nsprite a\nsize 1 1\nframe -\no\n", Pal(), "t"));
            Assert.Throws<PixelSheetException>(() =>
                PixelSheetParser.Parse("colors o=ink\nsprite a\nsize 1 2\nframe -\no\n", Pal(), "t"));
        }

        [Test]
        public void FloatingSpriteIsReported()
        {
            var list = PixelSheetParser.Parse("colors o=ink\nsprite a\nsize 1 2\npivot 0 0\nframe -\no\n.\n", Pal(), "t");
            CollectionAssert.IsNotEmpty(PixelArtSources.FindProblems(list));
        }
    }

    /// <summary>저장소에 들어 있는 실제 그림 원본 검사.</summary>
    public class PixelArtSourceTests
    {
        private static List<PixelSprite> sprites;
        private static Dictionary<string, PixelSprite> byName;

        private static void Load()
        {
            if (sprites != null) return;
            var root = PixelArtSources.FindSourceRoot(Directory.GetCurrentDirectory())
                       ?? PixelArtSources.FindSourceRoot(TestContext.CurrentContext.TestDirectory);
            Assert.IsNotNull(root, "그림 원본 폴더를 찾지 못했다");
            sprites = PixelArtSources.LoadAll(root);
            byName = new Dictionary<string, PixelSprite>();
            foreach (var s in sprites) byName[s.Name] = s;
        }

        [Test]
        public void AllSourcesFollowArtRules()
        {
            Load();
            CollectionAssert.IsEmpty(PixelArtSources.FindProblems(sprites));
        }

        [Test]
        public void EveryMonsterHasIdleWalkAndVariant()
        {
            Load();
            foreach (var id in MonsterCatalog.All.Keys)
            {
                foreach (var name in new[] { "monster." + id, "monster." + id + ".variant" })
                {
                    Assert.IsTrue(byName.ContainsKey(name), name + " 그림이 없다");
                    Assert.AreEqual(2, byName[name].CountOf("idle"), name + " 대기 장 수");
                    Assert.AreEqual(4, byName[name].CountOf("walk"), name + " 걷기 장 수");
                    // 공격 전에는 눈에 보이는 예고 동작이 있다 (작업 규칙 10번): 0 = 움츠림, 1 = 덮치기
                    Assert.AreEqual(2, byName[name].CountOf("attack"), name + " 공격 장 수");
                }
            }
            Assert.AreEqual(2, byName["player"].CountOf("idle"));
            Assert.AreEqual(4, byName["player"].CountOf("walk"));
            // 모든 상호작용은 그 일에 맞는 동작이 있다 (작업 규칙 10번)
            foreach (var act in new[] { "flute", "drum", "harp", "pickup", "cheer" })
                Assert.AreEqual(2, byName["player.act"].CountOf(act), "player.act." + act);
            // 동작 그림과 기본 그림의 발 위치가 같아야 바꿔 끼울 때 미끄러지지 않는다
            Assert.AreEqual(byName["player"].PivotX, byName["player.act"].PivotX);
            Assert.AreEqual(byName["player"].Height, byName["player.act"].Height);
        }

        [Test]
        public void EveryHabitatHasSceneKeys()
        {
            Load();
            var keys = new HashSet<string>();
            foreach (var s in sprites) foreach (var f in s.Frames) keys.Add(f.Key);
            foreach (var h in new[] { "glade", "spring", "swamp", "cave" })
            {
                // ground.alt.0~2: HabitatWorld.BuildGround가 무늬 조각 세 장 중 하나를 골라 놓는다(빠지면 임시 색 덩어리가 깔린다)
                foreach (var k in new[] { "ground", "ground.alt.0", "ground.alt.1", "ground.alt.2", "bush", "bush.rustle.0", "bush.rustle.1", "tree", "rock", "reed", "exit" })
                    Assert.IsTrue(keys.Contains("habitat." + h + "." + k), "habitat." + h + "." + k + " 그림이 없다");
            }
        }

        [Test]
        public void VillageKeysExist()
        {
            Load();
            var keys = new HashSet<string>();
            foreach (var s in sprites) foreach (var f in s.Frames) keys.Add(f.Key);
            foreach (var b in new[] { "ranch", "workshop", "nursery" })
                for (int lv = 1; lv <= 3; lv++)
                    Assert.IsTrue(keys.Contains("building." + b + ".lv" + lv), b + " lv" + lv);
            foreach (var k in new[] { "building.plot", "building.cabin", "village.ground", "village.fence", "village.tree", "village.bush",
                                      "village.sign", "village.fence.side", "village.rock", "village.flower", "village.grass", "material.wood", "material.reed", "material.stone", "material.moss", "material.fang",
                                      "village.well", "village.lamp", "village.flowerbed", "village.bridge" })
                Assert.IsTrue(keys.Contains(k), k + " 그림이 없다");
        }

        [Test]
        public void ClueKeysExist()
        {
            Load();
            foreach (var k in new[] { "clue.tracks.small", "clue.tracks.large", "clue.feather", "clue.fur", "clue.dim",
                                      "icon.flute", "icon.drum", "icon.harp", "icon.meat", "icon.berry", "icon.honey", "icon.coin",
                                      "icon.mood.anxious", "icon.mood.curious", "icon.mood.angry", "ui.title.backdrop" })
                Assert.IsTrue(byName.ContainsKey(k), k + " 그림이 없다");
        }

        [Test]
        public void TopBarIconsExist()
        {
            // 마을 위 정보 줄(VillageTopBar) 아이콘: 없으면 임시 색 덩어리가 칸에 그려진다(오류 없음).
            Load();
            Assert.IsTrue(byName.ContainsKey(VillageRules.HudDayIconKey), "날짜 아이콘이 없다");
            Assert.IsTrue(byName.ContainsKey(VillageRules.HudDexIconKey), "도감 아이콘이 없다");
            foreach (CraftMaterial m in System.Enum.GetValues(typeof(CraftMaterial)))
                Assert.IsTrue(byName.ContainsKey(VillageRules.MaterialHudIconKey(m)), VillageRules.MaterialHudIconKey(m) + " 그림이 없다");
            // 테이밍 결과 창(TameResultWindow) 아이콘
            foreach (var key in TameResultRules.IconKeys)
                Assert.IsTrue(byName.ContainsKey(key), key + " 그림이 없다");
            Assert.IsTrue(byName.ContainsKey(BandResultRules.IconHold), "공연 결과 홀드 아이콘이 없다");
        }

        [Test]
        public void EveryGateSpriteHasClosedAndOpen()
        {
            // 막힌 자리 그림: 코드가 고르는 모든 키(높은 둥지 세 그림 포함)에 닫힌 모습과 연 뒤 모습(.open.0)이 있다.
            // 없는 키는 오류 없이 임시 색 덩어리로 보여서 놓치기 쉽다.
            Load();
            var keys = new HashSet<string>();
            foreach (var s in sprites) foreach (var f in s.Frames) keys.Add(f.Key);
            var all = new List<string>(GateRules.NestKeys);
            foreach (GateKind k in System.Enum.GetValues(typeof(GateKind))) all.Add(GateRules.SpriteKey(k));
            foreach (var k in all)
            {
                Assert.IsTrue(keys.Contains(k), k + " 그림이 없다");
                Assert.IsTrue(keys.Contains(k + ".open.0"), k + ".open.0 그림이 없다");
            }
            // 둥지는 자리마다 세 그림을 고루 쓴다(사용자: 셋 다 쓰기)
            var seen = new HashSet<string>();
            for (int x = 0; x < 6; x++) seen.Add(GateRules.SpriteKey(GateKind.HighNest, x, 3));
            Assert.AreEqual(3, seen.Count);
        }

        [Test]
        public void ModernInstrumentArtExists()
        {
            // 최신 악기(전자 키보드, 일렉 기타, 신스)와 노래 채집기: 아이콘과 목동 연주 동작 2장씩.
            Load();
            foreach (var k in new[] { "icon.keyboard", "icon.guitar", "icon.synth", "icon.collector" })
                Assert.IsTrue(byName.ContainsKey(k), k + " 그림이 없다");
            foreach (var a in new[] { "keyboard", "guitar", "synth" })
                Assert.AreEqual(2, byName["player.act"].CountOf(a), "player.act." + a + " 장 수");
        }

        [Test]
        public void MotionFxKeysExist()
        {
            // RabiMotionFx가 부르는 그림 3장: 없으면 임시 색 덩어리가 라비 뒤에 흩날린다(오류 없음).
            Load();
            foreach (MotionFxKind k in System.Enum.GetValues(typeof(MotionFxKind)))
            {
                var key = RabiMotionFxRules.SpriteKey(k);
                if (key == null) continue;
                Assert.IsTrue(byName.ContainsKey(key), key + " 그림이 없다");
                Assert.AreEqual(3, byName[key].CountOf("loop"), key + " 장 수");
            }
        }

        [Test]
        public void AmbientMoteKeysExist()
        {
            // AmbientMotes가 부르는 그림: 없으면 임시 색 덩어리가 화면을 떠다닌다(오류 없음).
            Load();
            foreach (TimeSlot t in System.Enum.GetValues(typeof(TimeSlot)))
                foreach (Weather w in System.Enum.GetValues(typeof(Weather)))
                    foreach (HabitatId h in System.Enum.GetValues(typeof(HabitatId)))
                    {
                        var plan = AmbientMoteRules.For(h, t, w);
                        if (plan.Count == 0) continue;
                        bool flutter = plan.Kind == MoteKind.Leaf || plan.Kind == MoteKind.Petal;
                        Assert.IsTrue(byName.ContainsKey(plan.SpriteKey), plan.SpriteKey + " 그림이 없다");
                        // 팔랑이는 것은 AmbientMotes가 fall 0~3장을 부른다
                        if (flutter) Assert.AreEqual(4, byName[plan.SpriteKey].CountOf("fall"), plan.SpriteKey + " 팔랑임 장 수");
                    }
        }

        [Test]
        public void TilesAreOneUnitAndCentered()
        {
            Load();
            foreach (var s in sprites)
            {
                if (!(s.Name.EndsWith(".ground") || s.Name.EndsWith(".path"))) continue;
                // 타일 한 장 = 1유닛. 두 배 해상도 타일(res 2)은 32칸이고 PPU도 32라 세계 속 크기가 같다.
                Assert.AreEqual(s.PixelsPerUnit, s.Width, s.Name);
                Assert.AreEqual(s.PixelsPerUnit, s.Height, s.Name);
                Assert.AreEqual(s.PixelsPerUnit / 2, s.PivotX, s.Name);
                Assert.AreEqual(s.PixelsPerUnit / 2, s.PivotY, s.Name);
            }
        }
    }
}
