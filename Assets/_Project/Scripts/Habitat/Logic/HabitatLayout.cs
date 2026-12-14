// 역할: 서식지 지형 배치(나무, 바위, 갈대 덩어리)를 씨앗으로 만든다. 같은 서식지는 늘 같은 모양(외울 수 있게).
// 붙이는 곳: 없음 (엔진 없는 규칙 코드). 화면 쪽은 Props를 받아 그림을 놓고, Blocks로 지나갈 수 없는 칸을 막는다.
// 작업 규칙 10번: 장식은 덩어리로 모으고, 덤불 자리·입구·길(보호 구역)에는 놓지 않고, 모든 덤불까지 걸어갈 수 있어야 한다.
using System;
using System.Collections.Generic;

namespace BrambleSong.Logic
{
    public enum PropKind { Tree = 0, Rock = 1, Reed = 2, Flowers = 3 }

    public struct Prop
    {
        public PropKind Kind;
        public GridPoint At;
        /// <summary>지나갈 수 없음(나무 줄기, 바위). 갈대와 꽃은 지나간다.</summary>
        public bool Blocks;
    }

    public sealed class HabitatLayout
    {
        public readonly List<Prop> Props = new List<Prop>();
        private readonly bool[,] blocked = new bool[HabitatCatalog.Width, HabitatCatalog.Height];

        public bool IsBlocked(int x, int y)
        {
            if (x < 0 || y < 0 || x >= HabitatCatalog.Width || y >= HabitatCatalog.Height) return true;
            return blocked[x, y];
        }

        public static HabitatLayout Generate(HabitatSpec habitat)
        {
            var layout = new HabitatLayout();
            var rng = new SeededRandom(1000 + (int)habitat.Id * 7919);
            var protectedCells = ProtectedCells(habitat);

            // 가장자리: 들쭉날쭉한 나무·바위 띠로 막는다(반듯한 벽 대신, 작업 규칙 10번). 입구 칸은 비운다.
            var edgeKind = habitat.Id == HabitatId.Cave ? PropKind.Rock : PropKind.Tree;
            for (int x = 0; x < HabitatCatalog.Width; x++)
            {
                int top = 1 + (int)(rng.NextDouble() * 2);
                for (int k = 0; k < top; k++) layout.Add(edgeKind, x, HabitatCatalog.Height - 1 - k, true, protectedCells);
                int bottom = (int)(rng.NextDouble() * 2);
                if (Math.Abs(x - HabitatCatalog.Entrance.X) > 2)
                    for (int k = 0; k <= bottom; k++) layout.Add(edgeKind, x, k, true, protectedCells);
            }
            for (int y = 0; y < HabitatCatalog.Height; y++)
            {
                int w = 1 + (int)(rng.NextDouble() * 2);
                for (int k = 0; k < w; k++)
                {
                    layout.Add(edgeKind, k, y, true, protectedCells);
                    layout.Add(edgeKind, HabitatCatalog.Width - 1 - k, y, true, protectedCells);
                }
            }

            // 안쪽 덩어리: 서식지마다 다른 재료로 덩어리 몇 개.
            int clusters = 10;
            for (int c = 0; c < clusters; c++)
            {
                int cx = 4 + (int)(rng.NextDouble() * (HabitatCatalog.Width - 8));
                int cy = 4 + (int)(rng.NextDouble() * (HabitatCatalog.Height - 8));
                var kind = ClusterKind(habitat.Id, rng);
                int count = 3 + (int)(rng.NextDouble() * 5);
                for (int i = 0; i < count; i++)
                {
                    int x = cx + (int)Math.Round((rng.NextDouble() - 0.5) * 5);
                    int y = cy + (int)Math.Round((rng.NextDouble() - 0.5) * 4);
                    layout.Add(kind, x, y, kind == PropKind.Tree || kind == PropKind.Rock, protectedCells);
                }
            }
            // 막힌 자리의 줄기·바위·웅덩이 칸은 지나갈 수 없다(보이는 모양에 맞춰, 작업 규칙 10번).
            foreach (var g in habitat.Gates)
                foreach (var c in GateRules.BlockedCells(g))
                    if (c.X >= 0 && c.Y >= 0 && c.X < HabitatCatalog.Width && c.Y < HabitatCatalog.Height) layout.blocked[c.X, c.Y] = true;
            return layout;
        }

        private static PropKind ClusterKind(HabitatId h, SeededRandom rng)
        {
            double r = rng.NextDouble();
            switch (h)
            {
                case HabitatId.Glade: return r < 0.4 ? PropKind.Tree : r < 0.8 ? PropKind.Flowers : PropKind.Rock;
                case HabitatId.Spring: return r < 0.45 ? PropKind.Rock : r < 0.75 ? PropKind.Tree : PropKind.Flowers;
                case HabitatId.Swamp: return r < 0.6 ? PropKind.Reed : r < 0.85 ? PropKind.Tree : PropKind.Rock;
                default: return r < 0.7 ? PropKind.Rock : PropKind.Reed;
            }
        }

        private void Add(PropKind kind, int x, int y, bool blocks, HashSet<long> protectedCells)
        {
            if (x < 0 || y < 0 || x >= HabitatCatalog.Width || y >= HabitatCatalog.Height) return;
            if (protectedCells.Contains(Key(x, y))) return;
            foreach (var p in Props) if (p.At.X == x && p.At.Y == y) return;
            Props.Add(new Prop { Kind = kind, At = new GridPoint(x, y), Blocks = blocks });
            if (blocks) blocked[x, y] = true;
        }

        /// <summary>
        /// 보호 구역: 덤불 자리 둘레, 입구, 그리고 입구에서 각 덤불까지 가는 곧은 길(ㄱ자). 이 칸들에는 아무것도 놓지 않아서
        /// 모든 덤불까지 늘 걸어갈 수 있다.
        /// </summary>
        public static HashSet<long> ProtectedCells(HabitatSpec habitat)
        {
            var set = new HashSet<long>();
            var e = HabitatCatalog.Entrance;
            for (int dx = -2; dx <= 2; dx++)
                for (int dy = -1; dy <= 2; dy++) set.Add(Key(e.X + dx, e.Y + dy));
            for (int y = 0; y <= 2; y++) for (int dx = -2; dx <= 2; dx++) set.Add(Key(e.X + dx, y));
            var targets = new List<GridPoint>(habitat.Spots);
            foreach (var g in habitat.Gates) targets.Add(g.At);
            foreach (var s in targets)
            {
                for (int dx = -2; dx <= 2; dx++)
                    for (int dy = -2; dy <= 2; dy++) set.Add(Key(s.X + dx, s.Y + dy));
                // 입구에서 위로 올라간 뒤 옆으로 가는 길(폭 2).
                int y0 = Math.Min(e.Y, s.Y), y1 = Math.Max(e.Y, s.Y);
                for (int y = y0; y <= y1; y++) { set.Add(Key(e.X, y)); set.Add(Key(e.X + 1, y)); }
                int x0 = Math.Min(e.X, s.X), x1 = Math.Max(e.X, s.X);
                for (int x = x0; x <= x1; x++) { set.Add(Key(x, s.Y)); set.Add(Key(x, s.Y + 1)); }
            }
            return set;
        }

        public static long Key(int x, int y)
        {
            return ((long)x << 32) | (uint)y;
        }

        /// <summary>그 방문에만 놓이는 물건(노래하는 돌 등)의 칸을 막는다. 서식지 배치는 들를 때마다 새로 만들므로 다음 방문에 남지 않는다.</summary>
        public void BlockCell(int x, int y)
        {
            if (x < 0 || y < 0 || x >= HabitatCatalog.Width || y >= HabitatCatalog.Height) return;
            blocked[x, y] = true;
        }

        /// <summary>두 칸 사이 걸어가는 길(4방향, 가장 짧은 길). 못 가면 null. 지나가는 괴물 무리가 땅 규칙을 지키게 쓴다.</summary>
        public List<GridPoint> FindPath(GridPoint from, GridPoint to)
        {
            int w = HabitatCatalog.Width, h = HabitatCatalog.Height;
            var prev = new int[w, h];
            for (int y = 0; y < h; y++) for (int x = 0; x < w; x++) prev[x, y] = -1;
            var q = new Queue<GridPoint>();
            q.Enqueue(from);
            prev[from.X, from.Y] = from.Y * w + from.X;
            while (q.Count > 0)
            {
                var p = q.Dequeue();
                if (p.X == to.X && p.Y == to.Y)
                {
                    var path = new List<GridPoint>();
                    var c = p;
                    while (!(c.X == from.X && c.Y == from.Y))
                    {
                        path.Add(c);
                        int v = prev[c.X, c.Y];
                        c = new GridPoint(v % w, v / w);
                    }
                    path.Add(from);
                    path.Reverse();
                    return path;
                }
                for (int d = 0; d < 4; d++)
                {
                    int nx = p.X + (d == 0 ? 1 : d == 1 ? -1 : 0);
                    int ny = p.Y + (d == 2 ? 1 : d == 3 ? -1 : 0);
                    if (IsBlocked(nx, ny) || prev[nx, ny] >= 0) continue;
                    prev[nx, ny] = p.Y * w + p.X;
                    q.Enqueue(new GridPoint(nx, ny));
                }
            }
            return null;
        }

        /// <summary>입구에서 걸어서 닿는 칸인지(테스트와 디버그용, 4방향 너비 우선 탐색).</summary>
        public bool Reachable(GridPoint from, GridPoint to)
        {
            var seen = new bool[HabitatCatalog.Width, HabitatCatalog.Height];
            var q = new Queue<GridPoint>();
            q.Enqueue(from);
            seen[from.X, from.Y] = true;
            while (q.Count > 0)
            {
                var p = q.Dequeue();
                if (p.X == to.X && p.Y == to.Y) return true;
                Step(p.X + 1, p.Y, seen, q);
                Step(p.X - 1, p.Y, seen, q);
                Step(p.X, p.Y + 1, seen, q);
                Step(p.X, p.Y - 1, seen, q);
            }
            return false;
        }

        private void Step(int x, int y, bool[,] seen, Queue<GridPoint> q)
        {
            if (IsBlocked(x, y) || seen[x, y]) return;
            seen[x, y] = true;
            q.Enqueue(new GridPoint(x, y));
        }
    }
}
