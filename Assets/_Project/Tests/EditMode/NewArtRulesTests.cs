// 역할: 새 화풍 그림 규칙 테스트 — 키 바꾸기(빈터·목동·연주 동작), 걷는 방향 꼬리, 그림 묶음 칸 표가 겹치지 않는지.
using System.Collections.Generic;
using BrambleSong.Logic;
using NUnit.Framework;

namespace BrambleSong.Tests
{
    public class NewArtRulesTests
    {
        private static bool Has(string k)
        {
            foreach (var e in NewArtAtlasTable.Entries) if (e.Key == k) return true;
            return false;
        }

        [Test]
        public void GladePropsAndShepherdUseNewArt()
        {
            // 빈터 스위치를 끄면(새 디자인을 고르는 동안) 빈터는 옛 그림, 켜면 새 그림
            Assert.AreEqual(NewArtRules.GladeEnabled ? "habitat.glade.tree" : null, NewArtRules.AtlasKey("habitat.glade.tree", Has));
            Assert.AreEqual("player.walk_down.2", NewArtRules.AtlasKey("player.walk_down.2", Has));
            Assert.AreEqual("player_f.walk.1", NewArtRules.AtlasKey("player_f.walk.1", Has));
        }

        [Test]
        public void MissingGladeArtFallsBackToOldArt()
        {
            // 묶음에 없는 빈터 그림(출구 등)은 옛 그림 그대로
            Assert.IsNull(NewArtRules.AtlasKey("habitat.glade.exit", Has));
            Assert.IsNull(NewArtRules.AtlasKey("habitat.spring.exit", Has));
            Assert.IsNull(NewArtRules.AtlasKey("monster.boar.walk.0", Has));
        }

        [Test]
        public void ShepherdActionsNeverShowOldPixelArt()
        {
            // 새 목동에 연주 동작 그림이 아직 없다: 옛 픽셀 그림이 섞이지 않게 대기 그림으로 대신한다
            Assert.AreEqual("player.idle.0", NewArtRules.AtlasKey("player.act.flute.1", Has));
            Assert.AreEqual("player_f.idle.0", NewArtRules.AtlasKey("player_f.act.drum.0", Has));
            Assert.IsTrue(Has(NewArtRules.MaleActStandIn));
            Assert.IsTrue(Has(NewArtRules.FemaleActStandIn));
        }

        [Test]
        public void EveryShepherdFrameExists()
        {
            // Actor가 찾는 모든 장(옆·앞·뒤 대기 2장, 걷기 4장)이 남녀 모두 묶음에 있어야 방향마다 그림이 안 빈다
            foreach (var b in new[] { "player", "player_f" })
                foreach (var dir in new[] { "", "_down", "_up" })
                {
                    for (int i = 0; i < 2; i++) Assert.IsTrue(Has(b + ".idle" + dir + "." + i), b + ".idle" + dir + "." + i);
                    for (int i = 0; i < 4; i++) Assert.IsTrue(Has(b + ".walk" + dir + "." + i), b + ".walk" + dir + "." + i);
                }
        }

        [Test]
        public void FacingFollowsMainMoveDirection()
        {
            Assert.AreEqual("", NewArtRules.FacingSuffix(1f, 0.2f));
            Assert.AreEqual("_down", NewArtRules.FacingSuffix(0.1f, -1f));
            Assert.AreEqual("_up", NewArtRules.FacingSuffix(-0.3f, 1f));
            Assert.AreEqual("", NewArtRules.FacingSuffix(0f, 0f));
            Assert.AreEqual("", NewArtRules.FacingSuffix(0.7f, 0.7f)); // 대각선은 옆모습
        }

        [Test]
        public void AtlasCellsInsideAndNotOverlapping()
        {
            var seen = new HashSet<string>();
            var es = NewArtAtlasTable.Entries;
            for (int i = 0; i < es.Length; i++)
            {
                var a = es[i];
                Assert.IsTrue(seen.Add(a.Key), "같은 키 두 번: " + a.Key);
                Assert.IsTrue(a.X >= 0 && a.Y >= 0 && a.X + a.W <= NewArtAtlasTable.AtlasWidth && a.Y + a.H <= NewArtAtlasTable.AtlasHeight, a.Key);
                for (int j = i + 1; j < es.Length; j++)
                {
                    var b = es[j];
                    bool overlap = a.X < b.X + b.W && b.X < a.X + a.W && a.Y < b.Y + b.H && b.Y < a.Y + a.H;
                    Assert.IsFalse(overlap, a.Key + " / " + b.Key);
                }
            }
        }

        [Test]
        public void AtlasWithinTextureLimit()
        {
            // 작업 규칙 1번: 텍스처(아틀라스 포함) 최대 2048px
            Assert.LessOrEqual(NewArtAtlasTable.AtlasWidth, 2048);
            Assert.LessOrEqual(NewArtAtlasTable.AtlasHeight, 2048);
        }

        [Test]
        public void NewLabiUseOneStillPerDirection()
        {
            // 걷기·공격·몸짓·루미 모두 그 방향의 서 있는 그림 한 장(움직임은 코드 튀기)
            Assert.AreEqual("monster.fox.idle.0", NewArtRules.AtlasKey("monster.fox.walk.3", Has));
            Assert.AreEqual("monster.fox.idle_down.0", NewArtRules.AtlasKey("monster.fox.walk_down.1", Has));
            Assert.AreEqual("monster.hawk.idle_up.0", NewArtRules.AtlasKey("monster.hawk.idle_up.1", Has));
            Assert.AreEqual("monster.sheep.idle.0", NewArtRules.AtlasKey("monster.sheep.gesture_tail.0", Has));
            Assert.AreEqual("monster.sheep.idle.0", NewArtRules.AtlasKey("monster.sheep.variant.idle.0", Has));
            // 새 그림이 없는 라비는 옛 그림
            Assert.IsNull(NewArtRules.AtlasKey("monster.wolf.walk.0", Has));
            Assert.IsNull(NewArtRules.NewLabiSpecies("monster.foxglove.idle.0"));
            foreach (var sp in NewArtRules.NewLabi)
                foreach (var d in new[] { "idle.0", "idle_down.0", "idle_up.0" })
                    Assert.IsTrue(Has("monster." + sp + "." + d), sp + " " + d);
        }

        [Test]
        public void BounceKeepsFeetAndIsGentle()
        {
            for (int f = 0; f < 4; f++)
                foreach (var heavy in new[] { false, true })
                {
                    var p = BounceWalkRules.At(f, heavy);
                    Assert.GreaterOrEqual(p.Up, 0f);
                    Assert.LessOrEqual(p.Up, 2f);              // 2설계픽셀 이하로만 뜬다(폴짝 뛰는 것처럼 보이지 않게)
                    Assert.That(p.ScaleX, Is.InRange(0.95f, 1.05f));
                    Assert.That(p.ScaleY, Is.InRange(0.95f, 1.05f));
                }
            // 큰 라비는 덜 뜬다
            Assert.Less(BounceWalkRules.At(1, true).Up, BounceWalkRules.At(1, false).Up);
            // 장 번호가 범위를 벗어나도 돌려 쓴다
            Assert.AreEqual(BounceWalkRules.At(1, false).Up, BounceWalkRules.At(5, false).Up);
            Assert.AreEqual(BounceWalkRules.At(3, false).ScaleY, BounceWalkRules.At(-1, false).ScaleY);
        }

        [Test]
        public void EveryGladePropKindHasNewArt()
        {
            // 숲속 빈터가 놓는 물건(HabitatWorld: 나무·바위·갈대·꽃, 덤불)은 모두 새 그림이 있어야 옛 픽셀 그림이 섞이지 않는다
            // (12-22 막힘 확인 때 갈대 51개가 옛 그림으로 남은 것을 찾음).
            foreach (var part in new[] { "tree", "rock", "reed", "flowers", "bush" })
                Assert.IsTrue(Has("habitat.glade." + part), part);
        }

        [Test]
        public void EveryGladeZoneHasBakedGround()
        {
            // 구역마다 구운 바닥 한 장이 있어야 한다. 빠지면 그 구역만 옛 칸 칠하기로 돌아가 그림이 섞인다.
            Assert.AreEqual(ZoneRules.ZonesPerHabitat, NewArtRules.BakedGladeZones);
            // 테스트 폴더에서 위로 올라가며 저장소 뿌리(Assets 폴더가 있는 곳)를 찾는다(Unity·자동 검사 둘 다)
            string root = TestContext.CurrentContext.TestDirectory;
            while (root != null && !System.IO.Directory.Exists(System.IO.Path.Combine(root, "Assets/_Project"))) root = System.IO.Path.GetDirectoryName(root);
            if (root == null) root = System.IO.Directory.GetCurrentDirectory();
            Assert.IsNotNull(root);
            for (int z = 0; z < NewArtRules.BakedGladeZones; z++)
            {
                var key = NewArtRules.BakedZoneKey(true, true, z);
                if (!NewArtRules.GladeEnabled) { Assert.IsNull(key); continue; }
                var path = System.IO.Path.Combine(root, "Assets/_Project/Art/NewArt/Resources/NewArt/" + key + ".bytes");
                Assert.IsTrue(System.IO.File.Exists(path), key);
                // JPG 머리글의 크기 = 칸 지도 × 32px(한 칸이 한 칸에 맞아야 막힌 칸과 그림이 어긋나지 않는다)
                var b = System.IO.File.ReadAllBytes(path);
                int w = 0, h = 0;
                for (int i = 2; i + 8 < b.Length;)
                {
                    if (b[i] != 0xFF) { i++; continue; }
                    int m = b[i + 1];
                    if (m == 0xC0 || m == 0xC2) { h = b[i + 5] << 8 | b[i + 6]; w = b[i + 7] << 8 | b[i + 8]; break; }
                    i += 2 + (b[i + 2] << 8 | b[i + 3]);
                }
                Assert.AreEqual(ZoneMap.W * 32, w, key);
                Assert.AreEqual(ZoneMap.H * 32, h, key);
            }
        }

        [Test]
        public void EveryHabitatZoneHasBakedGroundOfMapSize()
        {
            // 샘가·늪·동굴도 구역마다 구운 바닥이 있고 크기가 칸 지도 × 32px여야 한다(막힌 칸과 그림이 어긋나지 않게)
            string root = TestContext.CurrentContext.TestDirectory;
            while (root != null && !System.IO.Directory.Exists(System.IO.Path.Combine(root, "Assets/_Project"))) root = System.IO.Path.GetDirectoryName(root);
            if (root == null) root = System.IO.Directory.GetCurrentDirectory();
            foreach (HabitatId h in System.Enum.GetValues(typeof(HabitatId)))
                for (int z = 0; z < ZoneRules.ZonesPerHabitat; z++)
                {
                    var key = NewArtRules.BakedHabitatZoneKey(h, true, z);
                    bool on = h == HabitatId.Glade ? NewArtRules.GladeEnabled : NewArtRules.HabitatsEnabled;
                    if (!on) { Assert.IsNull(key); continue; }
                    Assert.IsNotNull(key, h + " " + z);
                    var path = System.IO.Path.Combine(root, "Assets/_Project/Art/NewArt/Resources/NewArt/" + key + ".bytes");
                    Assert.IsTrue(System.IO.File.Exists(path), key);
                    Assert.IsTrue(System.IO.File.Exists(path + ".meta"), key + ".meta");
                    var b = System.IO.File.ReadAllBytes(path);
                    int w = 0, hh = 0;
                    for (int i = 2; i + 8 < b.Length;)
                    {
                        if (b[i] != 0xFF) { i++; continue; }
                        int m = b[i + 1];
                        if (m == 0xC0 || m == 0xC2) { hh = b[i + 5] << 8 | b[i + 6]; w = b[i + 7] << 8 | b[i + 8]; break; }
                        i += 2 + (b[i + 2] << 8 | b[i + 3]);
                    }
                    Assert.AreEqual(ZoneMap.W * 32, w, key);
                    Assert.AreEqual(ZoneMap.H * 32, hh, key);
                }
            // 빈터 줄은 옛 함수와 같은 이름
            Assert.AreEqual(NewArtRules.BakedZoneKey(true, true, 1), NewArtRules.BakedHabitatZoneKey(HabitatId.Glade, true, 1));
            Assert.IsNull(NewArtRules.BakedHabitatZoneKey(HabitatId.Spring, false, 0));
            // 구역 번호 3·4는 별빛 숲이다(아래 GroveZonesUseOneBakedGroundFromAnyHabitat). 그 너머는 그림 없음
            Assert.IsNull(NewArtRules.BakedHabitatZoneKey(HabitatId.Cave, true, StarGroveRules.FirstZone + StarGroveRules.ZoneCount));
        }

        [Test]
        public void GroveZonesUseOneBakedGroundFromAnyHabitat()
        {
            // 별빛 숲은 어느 서식지에서 들어와도 모양이 같으니 같은 바닥 그림을 쓴다. 그림이 있고 크기가 칸 지도 × 32px여야 한다
            string root = TestContext.CurrentContext.TestDirectory;
            while (root != null && !System.IO.Directory.Exists(System.IO.Path.Combine(root, "Assets/_Project"))) root = System.IO.Path.GetDirectoryName(root);
            if (root == null) root = System.IO.Directory.GetCurrentDirectory();
            for (int k = 0; k < StarGroveRules.ZoneCount; k++)
            {
                int z = StarGroveRules.FirstZone + k;
                var key = NewArtRules.BakedHabitatZoneKey(HabitatId.Glade, true, z);
                if (!NewArtRules.GroveEnabled) { Assert.IsNull(key); continue; }
                Assert.AreEqual("grove_bg_z" + k, key);
                foreach (HabitatId h in System.Enum.GetValues(typeof(HabitatId)))
                    Assert.AreEqual(key, NewArtRules.BakedHabitatZoneKey(h, true, z), h.ToString());
                var path = System.IO.Path.Combine(root, "Assets/_Project/Art/NewArt/Resources/NewArt/" + key + ".bytes");
                Assert.IsTrue(System.IO.File.Exists(path) && System.IO.File.Exists(path + ".meta"), key);
                foreach (var t in NewArtRules.HiResTileSuffix)
                    Assert.IsTrue(System.IO.File.Exists(System.IO.Path.Combine(root, "Assets/_Project/Art/NewArt/Resources/NewArt/" + key + t + ".bytes")), key + t);
            }
            Assert.IsFalse(NewArtRules.DrawPropOverBakedGrove());
        }

        [Test]
        public void GroveBlocksExactlyTheSameCellsFromEveryHabitat()
        {
            // 바닥 그림은 하나라, 막힌 칸이 들어온 서식지마다 다르면 보이지 않는 벽·나무 위 걷기가 생긴다
            for (int k = 0; k < StarGroveRules.ZoneCount; k++)
            {
                int z = StarGroveRules.FirstZone + k;
                var first = HabitatLayout.Generate(StarGroveRules.Spec(HabitatCatalog.Get(HabitatId.Glade), z));
                foreach (HabitatId h in System.Enum.GetValues(typeof(HabitatId)))
                {
                    var spec = StarGroveRules.Spec(HabitatCatalog.Get(h), z);
                    var lay = HabitatLayout.Generate(spec);
                    for (int x = 0; x < ZoneMap.W; x++)
                        for (int y = 0; y < ZoneMap.H; y++)
                            Assert.AreEqual(first.IsBlocked(x, y), lay.IsBlocked(x, y), h + " zone " + z + " (" + x + "," + y + ")");
                    // 천문대·별돌 그림 자리는 막힌다
                    foreach (var l in spec.Landmarks)
                        foreach (var c in RegionZoneRules.LandmarkBlockCells(l))
                            Assert.IsTrue(lay.IsBlocked(c.X, c.Y), l.Kind + " " + c.X + "," + c.Y);
                }
            }
        }

        [Test]
        public void HabitatPropsUseNewArtWhenSwitchOn()
        {
            // 트인 땅에 따로 놓는 물건과 덤불 뒤지기 자리(흔들림 2장 포함)는 새 묶음에 있어야 한다. 빠지면 옛 픽셀 그림이 섞인다.
            foreach (var pre in new[] { NewArtRules.SpringPrefix, NewArtRules.SwampPrefix, NewArtRules.CavePrefix })
                foreach (var part in new[] { "tree", "rock", "reed", "flowers", "bush", "bush.rustle.0", "bush.rustle.1" })
                    Assert.AreEqual(NewArtRules.HabitatsEnabled ? pre + part : null, NewArtRules.AtlasKey(pre + part, Has), pre + part);
            Assert.AreEqual(NewArtRules.HabitatsEnabled ? "habitat.cave.boulder" : null, NewArtRules.AtlasKey("habitat.cave.boulder", Has));
        }

        [Test]
        public void SearchSpotsAndLoosePropsOnNewHabitats()
        {
            // 물가·나뭇가지·바위틈 뒤지기 자리(흔들림 2장 포함)는 새 묶음에 있어야 한다
            foreach (var k in new[] { "habitat.spot.water", "habitat.spot.water.bubble.0", "habitat.spot.water.bubble.1",
                "habitat.spot.branch", "habitat.spot.branch.rustle.0", "habitat.spot.branch.rustle.1",
                "habitat.spot.crevice", "habitat.spot.crevice.rustle.0", "habitat.spot.crevice.rustle.1" })
                Assert.AreEqual(NewArtRules.HabitatsEnabled ? k : null, NewArtRules.AtlasKey(k, Has), k);
            // 둑길 옆·뒤지기 자리 옆 낱물건은 건너뛴다. 갈대와 빈터는 그대로.
            Assert.AreEqual(NewArtRules.HabitatsEnabled, NewArtRules.SkipLooseProp(HabitatId.Swamp, false, true, false));
            Assert.AreEqual(NewArtRules.HabitatsEnabled, NewArtRules.SkipLooseProp(HabitatId.Cave, false, false, true));
            Assert.IsFalse(NewArtRules.SkipLooseProp(HabitatId.Spring, true, true, true));
            Assert.IsFalse(NewArtRules.SkipLooseProp(HabitatId.Glade, false, true, true));
            Assert.IsFalse(NewArtRules.SkipLooseProp(HabitatId.Swamp, false, false, false));
            // 뒤지기 자리 모양 바꾸기: 이웃한 두 자리는 뒤집힘이 다르고, 빈터는 그대로
            bool f0, f1; float s0, s1;
            NewArtRules.SpotLook(HabitatId.Cave, 0, out f0, out s0);
            NewArtRules.SpotLook(HabitatId.Cave, 1, out f1, out s1);
            if (NewArtRules.HabitatsEnabled) { Assert.AreNotEqual(f0, f1); Assert.AreNotEqual(s0, s1); }
            NewArtRules.SpotLook(HabitatId.Glade, 1, out f1, out s1);
            Assert.IsFalse(f1); Assert.AreEqual(1f, s1);
        }

        [Test]
        public void BakedGroundOnlyForGladeZones()
        {
            Assert.IsNull(NewArtRules.BakedZoneKey(false, true, 0));      // 다른 서식지
            Assert.IsNull(NewArtRules.BakedZoneKey(true, false, 0));      // 구역 없는 옛 서식지
            Assert.IsNull(NewArtRules.BakedZoneKey(true, true, NewArtRules.BakedGladeZones));
            Assert.IsFalse(NewArtRules.DrawPropOverBaked(true));          // 벽 칸 숲은 바닥에 이미 있다
            Assert.IsTrue(NewArtRules.DrawPropOverBaked(false));          // 트인 땅의 나무·바위는 따로
            // 샘가·늪·동굴: 막는 물건은 바닥에 구웠다(따로 세우면 겹친다), 갈대·꽃만 따로
            Assert.IsFalse(NewArtRules.DrawPropOverBakedHabitat(HabitatId.Spring, false, true));
            Assert.IsTrue(NewArtRules.DrawPropOverBakedHabitat(HabitatId.Swamp, false, false));
            Assert.IsFalse(NewArtRules.DrawPropOverBakedHabitat(HabitatId.Cave, true, false));
            Assert.IsTrue(NewArtRules.DrawPropOverBakedHabitat(HabitatId.Glade, false, true));
        }
    }
}
