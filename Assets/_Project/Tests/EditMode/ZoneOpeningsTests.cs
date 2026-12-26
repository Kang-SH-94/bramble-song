// 역할: "풀만 있어 지나갈 수 있어 보이는데 막힌 좁은 띠"가 구역 길을 가르지 않는지 검사한다(물안개 샘 풀 띠 지적).
using System;
using System.Collections.Generic;
using BrambleSong.Logic;
using NUnit.Framework;

namespace BrambleSong.Tests
{
    public class ZoneOpeningsTests
    {
        // 이 칸 수 이하로 얇은 띠만 본다(그보다 두꺼우면 숲 덩어리로 보인다).
        private const int ThinCells = 3;
        // 띠 건너편까지 이만큼 넘게 돌아가면 불쾌하다. 물안개 샘은 43칸이었다.
        private const int LongDetour = 20;

        private static IEnumerable<HabitatSpec> GrassZones()
        {
            // 동굴 벽은 바위 앞면으로 그려져 막힌 곳이 분명하다. 풀 바닥 서식지만 본다.
            foreach (var h in new[] { HabitatId.Glade, HabitatId.Spring, HabitatId.Swamp })
                for (int z = 0; z < ZoneRules.ZonesPerHabitat; z++) yield return HabitatCatalog.Zone(h, z);
            for (int k = 0; k < StarGroveRules.ZoneCount; k++) yield return HabitatCatalog.Zone(HabitatId.Glade, StarGroveRules.FirstZone + k);
        }

        [Test]
        public void NoPlainGrassStripForcesALongDetour()
        {
            var bad = new List<string>();
            foreach (var s in GrassZones())
            {
                var layout = HabitatLayout.Generate(s);
                for (int x = 2; x < ZoneMap.W - 2; x++)
                    for (int y = 2; y < ZoneMap.H - 2; y++)
                    {
                        if (s.Map.At(x, y) != ZoneTerrain.Wall) continue;
                        int detour = Math.Max(Detour(s, layout, x, y, 1, 0), Detour(s, layout, x, y, 0, 1));
                        if (detour >= LongDetour) bad.Add(s.Id + " " + s.Zone + " (" + x + "," + y + ") " + detour);
                    }
            }
            Assert.IsEmpty(bad, string.Join(", ", bad));
        }

        [Test]
        public void OpenedCellsCanBeWalkedAndHoldNoObjects()
        {
            foreach (var s in GrassZones())
            {
                var layout = HabitatLayout.Generate(s);
                foreach (var c in ZoneOpenings.Of(s.Id, s.Zone))
                {
                    string where = s.Id + " " + s.Zone + " (" + c.X + "," + c.Y + ")";
                    Assert.AreEqual(ZoneTerrain.Open, s.Map.At(c.X, c.Y), where);
                    Assert.IsFalse(layout.IsBlocked(c.X, c.Y), where + " 막힘");
                    foreach (var spot in s.Spots) Assert.IsFalse(spot.X == c.X && spot.Y == c.Y, where + " 덤불 자리");
                }
            }
        }

        [Test]
        public void MistSpringStripIsCrossedStraight()
        {
            var layout = HabitatLayout.Generate(HabitatCatalog.Zone(HabitatId.Spring, 1));
            for (int y = 10; y <= 15; y++)
                for (int x = 39; x <= 43; x++) Assert.IsFalse(layout.IsBlocked(x, y), x + "," + y);
        }

        /// <summary>(x,y)를 지나는 얇은 띠의 양쪽 트인 칸 사이를 걸어서 돌아가는 칸 수. 얇지 않거나 물이 끼면 0.</summary>
        private static int Detour(HabitatSpec s, HabitatLayout layout, int x, int y, int dx, int dy)
        {
            int a = 1, b = 1;
            while (a <= ThinCells && layout.IsBlocked(x - dx * a, y - dy * a)) a++;
            while (b <= ThinCells && layout.IsBlocked(x + dx * b, y + dy * b)) b++;
            if (a + b - 1 > ThinCells) return 0;
            for (int k = -a; k <= b; k++)
                if (s.Map.At(x + dx * k, y + dy * k) == ZoneTerrain.Water) return 0;
            return WalkDistance(layout, new GridPoint(x - dx * a, y - dy * a), new GridPoint(x + dx * b, y + dy * b));
        }

        private static int WalkDistance(HabitatLayout layout, GridPoint from, GridPoint to)
        {
            var steps = new int[ZoneMap.W, ZoneMap.H];
            var queue = new Queue<GridPoint>();
            queue.Enqueue(from);
            steps[from.X, from.Y] = 1;
            while (queue.Count > 0)
            {
                var c = queue.Dequeue();
                if (c.X == to.X && c.Y == to.Y) return steps[c.X, c.Y] - 1;
                for (int i = 0; i < 4; i++)
                {
                    int nx = c.X + (i == 0 ? 1 : i == 1 ? -1 : 0), ny = c.Y + (i == 2 ? 1 : i == 3 ? -1 : 0);
                    if (nx < 0 || ny < 0 || nx >= ZoneMap.W || ny >= ZoneMap.H || layout.IsBlocked(nx, ny) || steps[nx, ny] > 0) continue;
                    steps[nx, ny] = steps[c.X, c.Y] + 1;
                    queue.Enqueue(new GridPoint(nx, ny));
                }
            }
            return int.MaxValue; // 아예 갈 수 없으면 가장 나쁜 경우
        }
    }
}
