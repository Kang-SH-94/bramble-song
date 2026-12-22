// 역할: 떠돌이 상인이 서는 자리가 물건과 겹치거나 길을 막지 않는지, 새 이웃 그림(다섯 명)이 빠짐없이 있는지 지키는 테스트.
using System.Collections.Generic;
using BrambleSong.Logic;
using NUnit.Framework;

namespace BrambleSong.Tests
{
    public class PeddlerStandTests
    {
        private const float Step = 0.1f;

        private static List<DecorItem> VillageWithPeddler()
        {
            return new List<DecorItem>(VillageDecor.Generate(VillageDecor.VillageSeed)) { PeddlerRules.Body };
        }

        [Test]
        public void StandsOnFreeGroundBesideStall()
        {
            // 상인이 없을 때 그 자리는 비어 있다(좌판·가로등·나무 속에 서지 않는다).
            Assert.IsFalse(VillageLayout.IsBlocked(PeddlerRules.StandX, PeddlerRules.StandY, NeighborRules.BodyRadius, VillageDecor.Generate(VillageDecor.VillageSeed)));
            // 온 날에는 사람이라 지나갈 수 없다.
            Assert.IsTrue(VillageLayout.IsBlocked(PeddlerRules.StandX, PeddlerRules.StandY, VillageLayout.BodyRadius, VillageWithPeddler()));
            var stall = VillageLayout.Footprint(VillageSpot.Stall);
            Assert.Less(PeddlerRules.StandX - stall.XMax, 1.2f, "좌판 바로 옆");
        }

        [Test]
        public void RoomyBodyStillReachesEverythingWithPeddler()
        {
            // 상인이 온 날에도 넉넉한 몸으로 모든 문과 출구, 상인 앞에 닿는다.
            var roomy = VillageRoominess.Reach(VillageWithPeddler(), VillageRoominess.RoomyRadius, Step);
            for (int i = 0; i < VillageLayout.SpotCount; i++)
            {
                float dx, dy;
                VillageLayout.DoorOf((VillageSpot)i, out dx, out dy);
                Assert.IsTrue(Near(roomy, dx, dy, VillageLayout.InteractRadius * 0.8f), (VillageSpot)i + " 문");
            }
            Assert.IsTrue(Near(roomy, PeddlerRules.StandX, PeddlerRules.StandY - 0.9f, 0.3f), "상인 앞");
            Assert.IsTrue(Near(roomy, VillageLayout.Exit.CenterX, VillageLayout.Exit.Y + 0.7f, 0.6f), "출구");
        }

        [Test]
        public void SouthRoadStaysOpenBesidePeddler()
        {
            // 남쪽 큰길(광장 → 출구)을 곧장 걸어 내려갈 때 상인에게 걸리지 않는다: 길 가운데와 그 양옆이 비어 있다.
            var decor = VillageWithPeddler();
            // 길 가운데 선은 (-12, -5.7) → (-12.8, -8.5)를 지난다(VillageLayout.PathControls): 상인 높이에서 x 약 -12.7.
            for (float x = -12.8f; x <= -11.95f; x += 0.1f)
                Assert.IsFalse(VillageLayout.IsBlocked(x, PeddlerRules.StandY, VillageLayout.BodyRadius, decor), "길 " + x);
        }

        [Test]
        public void OnlyStandsOnVisitDays()
        {
            for (int day = 1; day <= 12; day++)
                Assert.AreEqual(NewArtRules.NeighborsEnabled && PeddlerRules.IsHere(day), PeddlerRules.StandsBesideStall(day), day + "일째");
        }

        [Test]
        public void EveryNeighborFrameExistsAndCellsDoNotOverlap()
        {
            var es = NeighborAtlasTable.Entries;
            var keys = new HashSet<string>();
            for (int i = 0; i < es.Length; i++)
            {
                var a = es[i];
                Assert.IsTrue(keys.Add(a.Key), a.Key);
                Assert.IsTrue(a.X >= 0 && a.Y >= 0 && a.X + a.W <= NeighborAtlasTable.AtlasWidth && a.Y + a.H <= NeighborAtlasTable.AtlasHeight, a.Key);
                for (int j = i + 1; j < es.Length; j++)
                {
                    var b = es[j];
                    Assert.IsFalse(a.X < b.X + b.W && b.X < a.X + a.W && a.Y < b.Y + b.H && b.Y < a.Y + a.H, a.Key + " / " + b.Key);
                }
            }
            var names = new List<string> { "peddler" };
            for (int i = 0; i < NeighborRules.Count; i++) names.Add(((NeighborId)i).ToString().ToLowerInvariant());
            foreach (var n in names)
                for (int f = 0; f < 4; f++)
                {
                    string key = NewArtRules.NeighborPrefix + n + ".idle." + f;
                    Assert.IsTrue(keys.Contains(key), key);
                    Assert.AreEqual(NewArtRules.NeighborsEnabled ? key : null, NewArtRules.AtlasKey(key, keys.Contains));
                }
            // 묶음에 없는 이웃 키는 옛 그림을 본다.
            Assert.IsNull(NewArtRules.AtlasKey("neighbor.nobody.idle.0", keys.Contains));
        }

        private static bool Near(bool[,] reach, float x, float y, float radius)
        {
            int w = reach.GetLength(0), h = reach.GetLength(1);
            for (int i = 0; i < w; i++)
                for (int j = 0; j < h; j++)
                {
                    float dx = i * Step - VillageLayout.HalfWidth - x, dy = j * Step - VillageLayout.HalfHeight - y;
                    if (reach[i, j] && dx * dx + dy * dy <= radius * radius) return true;
                }
            return false;
        }
    }
}
