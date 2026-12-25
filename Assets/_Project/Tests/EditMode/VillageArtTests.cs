// 역할: 새 화풍 마을 그림이 빠짐없이 있는지, 구운 땅 그림이 지금 배치와 맞는지, 이웃이 건물·나무에 가리지 않는지 지키는 테스트.
// 왜: 그림이 하나 빠지면 옛 픽셀 그림이 섞여 보이고, 배치만 바꾸고 땅을 다시 굽지 않으면 보이는 길과 막힘이 어긋난다.
using System.Collections.Generic;
using BrambleSong.Logic;
using NUnit.Framework;

namespace BrambleSong.Tests
{
    public class VillageArtTests
    {
        private static Dictionary<string, NewArtAtlasTable.Entry> Table()
        {
            var t = new Dictionary<string, NewArtAtlasTable.Entry>();
            foreach (var e in VillageAtlasTable.Entries) t[e.Key] = e;
            return t;
        }

        [Test]
        public void BakedGroundMatchesLayout()
        {
            if (!NewArtRules.VillageEnabled) Assert.Ignore("새 화풍 마을이 꺼져 있다");
            Assert.AreEqual(VillageAtlasTable.LayoutFingerprint, VillageArtLayout.Fingerprint(VillageDecor.Generate(VillageDecor.VillageSeed)),
                "마을 배치가 바뀌었다: art-authoring/village-game/build.py로 땅 그림을 다시 굽는다");
        }

        [Test]
        public void EveryVillageKeyHasNewArt()
        {
            var t = Table();
            var keys = new List<string>
            {
                "building.plot", "building.cabin", "village.bridge", "village.board", "village.sign", "village.stall.empty", "village.stall.open",
                "village.tree", "village.bigtree", "village.bush", "village.rock", "village.flower", "village.grass", "village.well", "village.lamp",
                "village.cherry", "village.post", "village.stop", "village.flowerbed", "village.bench", "village.shrub.white", "village.shrub.pink", "village.fern",
                "village.flower.yellow", "village.flower.pink", "village.flower.white", "village.flower.purple", "village.crop.leaf", "village.crop.lettuce", "village.crop.cabbage",
                "village.ground", "village.fence", "village.fence.side", "village.fence.post",
            };
            foreach (var b in new[] { "ranch", "workshop", "nursery", "stage" })
                for (int lv = 1; lv <= BuildingRules.MaxLevel; lv++) keys.Add("building." + b + ".lv" + lv);
            for (int i = 0; i < VillageLayout.Houses.Length; i++) keys.Add("building.house." + i);
            for (int i = 0; i < VillageLayout.FenceCount; i++) keys.Add("village.fence.run." + i);
            foreach (var k in keys)
            {
                Assert.IsTrue(t.ContainsKey(k), k);
                Assert.AreEqual(NewArtRules.VillageEnabled ? k : null, NewArtRules.AtlasKey(k, t.ContainsKey), k);
            }
        }

        [Test]
        public void AtlasCellsStayInsideAndNeverOverlap()
        {
            var e = VillageAtlasTable.Entries;
            for (int i = 0; i < e.Length; i++)
            {
                Assert.IsTrue(e[i].X >= 0 && e[i].Y >= 0 && e[i].X + e[i].W <= VillageAtlasTable.AtlasWidth && e[i].Y + e[i].H <= VillageAtlasTable.AtlasHeight, e[i].Key);
                for (int j = i + 1; j < e.Length; j++)
                    Assert.IsFalse(e[i].X < e[j].X + e[j].W && e[j].X < e[i].X + e[i].W && e[i].Y < e[j].Y + e[j].H && e[j].Y < e[i].Y + e[i].H, e[i].Key + " / " + e[j].Key);
            }
        }

        /// <summary>그림 상자(타일). 기준점은 가로 가운데·맨 아래.</summary>
        private static TileRect Box(NewArtAtlasTable.Entry e, float x, float y)
        {
            const float ppu = 32f;   // 세계 그림판 1타일 = 32픽셀(Units.RenderPixelsPerUnit)
            return new TileRect(x - e.W / ppu / 2, y, e.W / ppu, e.H / ppu);
        }

        private static bool Overlaps(TileRect a, TileRect b)
        {
            return a.X < b.XMax && b.X < a.XMax && a.Y < b.YMax && b.Y < a.YMax;
        }

        [Test]
        public void NeighborsAreNotHiddenBehindAnything()
        {
            if (!NewArtRules.VillageEnabled) Assert.Ignore("새 화풍 마을이 꺼져 있다");
            var t = Table();
            // 앞(더 아래)에 그려질 수 있는 큰 것: 건물 모든 단계, 집, 나무, 소품.
            var fronts = new List<KeyValuePair<string, DecorItem>>();
            foreach (var b in new[] { BuildingId.Ranch, BuildingId.Workshop, BuildingId.Nursery, BuildingId.Stage })
            {
                var f = VillageLayout.Footprint(VillageLayout.SpotOf(b));
                for (int lv = 1; lv <= BuildingRules.MaxLevel; lv++)
                    fronts.Add(new KeyValuePair<string, DecorItem>("building." + b.ToString().ToLowerInvariant() + ".lv" + lv, new DecorItem { X = f.CenterX, Y = f.Y }));
            }
            var board = VillageLayout.Footprint(VillageSpot.Board);
            fronts.Add(new KeyValuePair<string, DecorItem>("village.board", new DecorItem { X = board.CenterX, Y = board.Y }));
            for (int i = 0; i < VillageLayout.Houses.Length; i++)
                fronts.Add(new KeyValuePair<string, DecorItem>("building.house." + i, new DecorItem { X = VillageLayout.Houses[i].CenterX, Y = VillageLayout.Houses[i].Y }));
            foreach (var d in VillageDecor.Generate(VillageDecor.VillageSeed))
                if (d.Kind == DecorKind.Tree) fronts.Add(new KeyValuePair<string, DecorItem>("village.tree", d));
            foreach (var d in VillageLayout.Props)
                if (d.Kind == DecorKind.BigTree || d.Kind == DecorKind.Bench || d.Kind == DecorKind.Lamp || d.Kind == DecorKind.Well || d.Kind == DecorKind.Cherry)
                    fronts.Add(new KeyValuePair<string, DecorItem>("village." + d.Kind.ToString().ToLowerInvariant(), d));

            foreach (var d in VillageLayout.Props)
                if (d.Kind == DecorKind.PostBox) fronts.Add(new KeyValuePair<string, DecorItem>("village.post", d));
            fronts.Add(new KeyValuePair<string, DecorItem>("village.stop", new DecorItem { X = VillageLayout.StopFoot.CenterX, Y = VillageLayout.StopFoot.Y }));

            for (int i = 0; i < NeighborRules.Count; i++)
            {
                float x, y;
                NeighborRules.PositionOf((NeighborId)i, out x, out y);
                // 몸(폭 1타일, 키 1.4타일)이 보여야 한다. 소품(망치 등)이 조금 걸치는 것은 괜찮다.
                var body = new TileRect(x - 0.5f, y, 1f, 1.4f);
                foreach (var f in fronts)
                    if (f.Value.Y < y) Assert.IsFalse(Overlaps(body, Box(t[f.Key], f.Value.X, f.Value.Y)), (NeighborId)i + "가 " + f.Key + "에 가린다");
                // 서로 너무 붙지 않게.
                for (int j = i + 1; j < NeighborRules.Count; j++)
                {
                    float ox, oy;
                    NeighborRules.PositionOf((NeighborId)j, out ox, out oy);
                    Assert.Greater((ox - x) * (ox - x) + (oy - y) * (oy - y), 9f, (NeighborId)i + "·" + (NeighborId)j);
                }
                Assert.IsFalse(VillageLayout.IsOnPath(x, y), (NeighborId)i + "가 길 위에 선다");
            }
        }
    }
}
