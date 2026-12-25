// 역할: 맵과 캐릭터 어울림 규칙 테스트 — 왼쪽 보기 빛·발밑 그림자 그림이 빠짐없는지, 풀이 풀밭에만 땅에 고정돼 자라는지, 풀포기가 보호 구역을 비우는지.
using System.Collections.Generic;
using BrambleSong.Logic;
using NUnit.Framework;

namespace BrambleSong.Tests
{
    public class GroundBlendTests
    {
        private static HashSet<string> Keys()
        {
            var keys = new HashSet<string>();
            foreach (var e in NewArtAtlasTable.Entries) keys.Add(e.Key);
            return keys;
        }

        [Test]
        public void EveryCharacterSpriteHasLeftLightAndShadow()
        {
            // 새 캐릭터 그림을 묶음에 넣고 어울림 처리(art-authoring/blend/apply.py)를 빠뜨리면 여기서 걸린다.
            var keys = Keys();
            int checkedCount = 0;
            foreach (var k in keys)
            {
                bool shepherd = k.StartsWith("player.") || k.StartsWith("player_f.");
                if ((!shepherd && !k.StartsWith(NewArtRules.MonsterPrefix)) || k.EndsWith(NewArtRules.LeftLightSuffix)) continue;
                Assert.IsTrue(keys.Contains(k + NewArtRules.LeftLightSuffix), k + " 왼쪽 보기 빛");
                Assert.IsTrue(keys.Contains(NewArtRules.BlendShadowPrefix + k), k + " 발밑 그림자");
                checkedCount++;
            }
            Assert.GreaterOrEqual(checkedCount, 36 + NewArtRules.NewLabi.Length * 3);
            foreach (var table in new[] { NeighborAtlasTable.Entries, NaraeAtlasTable.Entries })
                foreach (var e in table)
                    if (e.Key.EndsWith(".idle.0")) Assert.IsTrue(keys.Contains(NewArtRules.BlendShadowPrefix + e.Key), e.Key + " 발밑 그림자");
        }

        [Test]
        public void EveryGrassPieceExists()
        {
            var keys = Keys();
            for (int v = 0; v < FootGrassRules.Variants; v++)
                for (int s = 0; s < FootGrassRules.Sizes; s++) Assert.IsTrue(keys.Contains("blend.blade." + v + "." + s));
            for (int v = 0; v < FootGrassRules.TuftVariants; v++) Assert.IsTrue(keys.Contains("blend.tuft." + v));
            foreach (var k in new[] { "blend.shadow.any", "blend.leaf.0", "blend.leaf.1", "blend.dust.0", "blend.dust.1", "blend.dust.2" }) Assert.IsTrue(keys.Contains(k), k);
        }

        [Test]
        public void GrassStaysOnTheGroundWhileWalking()
        {
            // 풀은 땅에 고정: 조금 걸어도 두 자리에 모두 있는 풀은 같은 자리에 있다(캐릭터를 따라 미끄러지지 않는다).
            var field = Field();
            var a = Fill(field, 10f, 10f, true);
            var b = Fill(field, 10.05f, 10f, true);
            int same = 0;
            foreach (var p in a) foreach (var q in b) if (p.X == q.X && p.Y == q.Y) same++;
            Assert.Greater(a.Count, 2);
            Assert.GreaterOrEqual(same, a.Count / 2);
        }

        [Test]
        public void FrontGrassIsBelowTheFeetAndBackGrassAbove()
        {
            var field = Field();
            for (int i = 0; i < 40; i++)
            {
                float x = 5f + i * 0.37f, y = 8f + i * 0.21f;
                foreach (var p in Fill(field, x, y, true)) Assert.Less(p.Y, y);
                foreach (var p in Fill(field, x, y, false)) Assert.GreaterOrEqual(p.Y, y);
            }
        }

        [Test]
        public void NoGrassOnPathsWaterOrCaveFloor()
        {
            foreach (HabitatId id in System.Enum.GetValues(typeof(HabitatId)))
                for (int zone = 0; zone < ZoneRules.ZonesPerHabitat; zone++)
                {
                    var spec = HabitatCatalog.Zone(id, zone);
                    var ground = FootGroundMap.ForHabitat(spec);
                    var layout = HabitatLayout.Generate(spec);
                    var tufts = FootGrassRules.Tufts(ground, 0, 0, ZoneMap.W, ZoneMap.H, zone, (x, y) => FootGrassRules.HabitatFree(spec, layout, x, y));
                    Assert.LessOrEqual(tufts.Count, FootGrassRules.MaxTufts);
                    if (id == HabitatId.Cave) Assert.AreEqual(0, tufts.Count, "동굴에는 풀이 없다");
                    else Assert.Greater(tufts.Count, 0, id + " " + zone);
                    foreach (var t in tufts)
                    {
                        Assert.AreEqual(ZoneTerrain.Open, spec.Map.At((int)t.X, (int)t.Y));
                        foreach (var s in spec.Spots) Assert.Greater(System.Math.Abs(s.X + 0.5f - t.X) + System.Math.Abs(s.Y + 0.5f - t.Y), 1f, "뒤지는 덤불을 가리지 않는다");
                    }
                    for (int x = 0; x < ZoneMap.W; x++)
                        for (int y = 0; y < ZoneMap.H; y++)
                            if (spec.Map.At(x, y) == ZoneTerrain.Path) Assert.AreEqual(FootGround.Dust, ground.At(x + 0.5f, y + 0.5f));
                            else if (spec.Map.At(x, y) != ZoneTerrain.Open) Assert.AreEqual(FootGround.None, ground.At(x + 0.5f, y + 0.5f));
                }
        }

        [Test]
        public void VillageGroundFollowsPathsAndWater()
        {
            var ground = FootGroundMap.ForVillage();
            var bridge = VillageLayout.Bridge;
            Assert.AreEqual(FootGround.None, ground.At(bridge.CenterX, bridge.Y + bridge.H * 0.5f), "다리 위에는 풀이 없다");
            Assert.AreEqual(FootGround.None, ground.At(VillageLayout.PondX, VillageLayout.PondY), "연못");
            Assert.AreEqual(FootGround.None, ground.At(VillageLayout.HalfWidth + 5f, 0f), "세계 밖");
            int dust = 0;
            for (int i = 0; i < VillageLayout.PathSamples.Length; i += 3)
                if (ground.At(VillageLayout.PathSamples[i], VillageLayout.PathSamples[i + 1]) == FootGround.Dust) dust++;
                else Assert.AreNotEqual(FootGround.Grass, ground.At(VillageLayout.PathSamples[i], VillageLayout.PathSamples[i + 1]), "길 가운데에 풀");
            Assert.Greater(dust, 0);
        }

        private static FootGroundMap Field()
        {
            return new FootGroundMap(0, 0, 30, 30, new[] { 1f, 1f, 1f }, (x, y) => FootGround.Grass);
        }

        private static List<GrassBlade> Fill(FootGroundMap ground, float x, float y, bool front)
        {
            var buffer = new GrassBlade[FootGrassRules.MaxBlades];
            int n = FootGrassRules.Fill(ground, x, y, 0.4f, front, buffer);
            var list = new List<GrassBlade>();
            for (int i = 0; i < n; i++) list.Add(buffer[i]);
            return list;
        }
    }
}
