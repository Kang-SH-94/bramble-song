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
            if (habitat.Map != null) return GenerateZone(habitat);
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

        /// <summary>
        /// 구역 배치: 막힘은 구역 땅 지도(벽·물)를 그대로 따른다. 벽은 나무(동굴은 큰 바위)를 2칸 간격으로 빽빽하게 심고,
        /// 트인 땅 바로 아래 벽 칸에는 나무 대신 갈대·덤불을 둔다(나무 잎이 위로 3칸 솟아 길과 빈터를 가리지 않게).
        /// 물가에는 갈대, 빈터 안에는 꽃·풀 덩어리(지나감)만 두어 모든 길이 늘 지나갈 수 있다.
        /// </summary>
        private static HabitatLayout GenerateZone(HabitatSpec habitat)
        {
            var layout = new HabitatLayout();
            var map = habitat.Map;
            var rng = new SeededRandom(EncounterRules.Mix(2000 + (int)habitat.Id * 7919 + habitat.Zone * 613));
            int W = HabitatCatalog.Width, H = HabitatCatalog.Height;
            for (int x = 0; x < W; x++)
                for (int y = 0; y < H; y++)
                    layout.blocked[x, y] = !map.Walkable(x, y);
            var keepClear = ZoneKeepClear(habitat);
            // 이정표 둘레(잎이 위로 3칸 솟으니 아래쪽 3칸까지)는 나무를 비운다.
            var signClear = new HashSet<long>();
            foreach (var e in habitat.Exits)
            {
                var sc = ZoneRules.SignCell(e);
                for (int dx = -2; dx <= 2; dx++)
                    for (int dy = -3; dy <= 1; dy++) signClear.Add(Key(sc.X + dx, sc.Y + dy));
            }
            // 물건(덤불·막힌 자리·재료 자리·노래 자리·출구) 바로 아래에는 나무를 심지 않는다. 잎이 위로 3칸·옆으로 1칸 솟아
            // 물건을 덮었다(사용자 테스트 12-20 "맵 외각 나무가 튀어나와 가리는 곳"). 그 자리는 갈대(벽은 그대로 막힘)로 둔다.
            var coverClear = ObjectCoverClear(habitat);
            layout.coverClear = coverClear;
            // 벽: 2칸 격자에 한 칸씩 흔들어 심는다(한 칸마다 심으면 그림 수가 너무 많다).
            for (int y = H - 1; y >= 0; y -= 2)
                for (int x = (y / 2) % 2; x < W; x += 2)
                {
                    int px = x + (rng.NextDouble() < 0.5 ? 0 : 1), py = y - (rng.NextDouble() < 0.5 ? 0 : 1);
                    if (px >= W || py < 0 || map.At(px, py) != ZoneTerrain.Wall) continue;
                    bool hidesOpen = map.Walkable(px, py + 1) || map.Walkable(px, py + 2) || map.Walkable(px - 1, py + 1) || map.Walkable(px + 1, py + 1);
                    if (signClear.Contains(Key(px, py))) continue;
                    if (hidesOpen || coverClear.Contains(Key(px, py))) layout.AddProp(PropKind.Reed, px, py, false);
                    else layout.AddProp(PropKind.Tree, px, py, true);
                }
            // 물가 갈대(물 칸 위, 땅과 닿은 곳만 드문드문).
            for (int x = 1; x < W - 1; x++)
                for (int y = 1; y < H - 1; y++)
                {
                    if (map.At(x, y) != ZoneTerrain.Water) continue;
                    bool shore = map.Walkable(x + 1, y) || map.Walkable(x - 1, y) || map.Walkable(x, y + 1) || map.Walkable(x, y - 1);
                    if (shore && rng.NextDouble() < 0.18) layout.AddProp(PropKind.Reed, x, y, false);
                }
            // 빈터 안 꽃·풀 덩어리(덩어리로 모으고, 길·덤불·출구 둘레는 비운다).
            int clusters = 9;
            for (int c = 0; c < clusters; c++)
            {
                int cx = 3 + (int)(rng.NextDouble() * (W - 6)), cy = 3 + (int)(rng.NextDouble() * (H - 6));
                if (map.At(cx, cy) != ZoneTerrain.Open) continue;
                var kind = habitat.Id == HabitatId.Cave || habitat.Id == HabitatId.Swamp ? PropKind.Reed : PropKind.Flowers;
                int count = 3 + (int)(rng.NextDouble() * 4);
                for (int i = 0; i < count; i++)
                {
                    int x = cx + (int)Math.Round((rng.NextDouble() - 0.5) * 4), y = cy + (int)Math.Round((rng.NextDouble() - 0.5) * 3);
                    if (map.At(x, y) != ZoneTerrain.Open || keepClear.Contains(Key(x, y))) continue;
                    layout.AddProp(kind, x, y, false);
                }
            }
            foreach (var g in habitat.Gates)
                foreach (var c in GateRules.BlockedCells(g))
                    if (c.X >= 0 && c.Y >= 0 && c.X < W && c.Y < H) layout.blocked[c.X, c.Y] = true;
            // 나뭇가지(나무 줄기)·바위 틈 자리는 지나갈 수 없다(보이는 모양에 맞춰, 작업 규칙 10번). 곁에 서서 연주한다.
            for (int i = 0; i < habitat.Spots.Length; i++)
            {
                var k = habitat.KindOf(i);
                if (k == SpotKind.Branch || k == SpotKind.Crevice) layout.blocked[habitat.Spots[i].X, habitat.Spots[i].Y] = true;
            }
            // 상징 건물(별빛 숲 천문대·별돌)은 그림이 덮는 칸을 막는다. 그림이 바닥에 구워져 있어 그 위를 걸으면 건물 위에 선 것처럼 보였다.
            foreach (var l in habitat.Landmarks)
                foreach (var c in RegionZoneRules.LandmarkBlockCells(l))
                    if (c.X >= 0 && c.Y >= 0 && c.X < W && c.Y < H) layout.blocked[c.X, c.Y] = true;
            // 메운 나무 곁에 새 홈이 생길 수 있어 바뀌지 않을 때까지(최대 3번) 다시 본다.
            for (int pass = 0; pass < 3 && layout.FillNarrowPockets(habitat); pass++) { }
            return layout;
        }

        /// <summary>
        /// 발밑 상자가 겨우 들어가 걸리는 좁은 구석(숲 벽 홈, 물과 벽 사이 틈)을 나무(동굴은 바위)로 메운다. 하나라도 메웠으면 true.
        /// 출구 길은 건드리지 않고, 메운 뒤 덤불·막힌 자리·출구 중 하나라도 전에 닿던 곁 칸에 못 가게 되면 그 구석은 되돌린다.
        /// 덤불 곁 틈도 메운다(덤불 옆 나뭇가지와 벽 사이 한 칸 틈에서 걸렸다). 다른 쪽 곁에 서서 연주한다.
        /// </summary>
        private bool FillNarrowPockets(HabitatSpec habitat)
        {
            var pockets = HabitatRoominess.FindNarrowPockets(this, habitat.Entrance);
            if (pockets.Count == 0) return false;
            int propsBefore = Props.Count;
            var targets = new List<GridPoint>(habitat.Spots);
            foreach (var g in habitat.Gates) targets.Add(g.At);
            foreach (var e in habitat.Exits) targets.Add(e.At);
            targets.AddRange(habitat.Nodes);
            if (habitat.HasClearSpot) targets.Add(habitat.ClearSpot);
            var before = ReachableCells(habitat.Entrance);
            var kind = habitat.Id == HabitatId.Cave ? PropKind.Rock : PropKind.Tree;
            var cells = new List<GridPoint>();
            foreach (var part in pockets)
            {
                if (part.Count < HabitatRoominess.AllowedPocketSamples) continue;
                cells.Clear();
                foreach (int sample in part)
                {
                    var c = HabitatRoominess.CellOf(sample);
                    if (blocked[c.X, c.Y] || NearExit(habitat, c) || targets.Contains(c) || cells.Contains(c)) continue;
                    cells.Add(c);
                }
                // 한 칸씩 막아 보고, 갈 곳에 못 가게 되는 칸만 되돌린다.
                foreach (var c in cells)
                {
                    blocked[c.X, c.Y] = true;
                    // 물건 바로 아래 구석은 키 큰 나무 대신 바위로 메운다(나무 잎이 물건을 덮지 않게, ObjectCoverClear).
                    var fill = kind == PropKind.Tree && coverClear != null && coverClear.Contains(Key(c.X, c.Y)) ? PropKind.Rock : kind;
                    if (TargetsStillReachable(targets, before, ReachableCells(habitat.Entrance))) AddProp(fill, c.X, c.Y, true);
                    else blocked[c.X, c.Y] = false;
                }
            }
            return Props.Count > propsBefore;
        }

        /// <summary>출구 길(출구 칸 둘레 2칸)인지. 출구 길은 메우지 않는다.</summary>
        private static bool NearExit(HabitatSpec habitat, GridPoint c)
        {
            foreach (var e in habitat.Exits)
                if (Math.Abs(c.X - e.At.X) <= 2 && Math.Abs(c.Y - e.At.Y) <= 2) return true;
            var en = habitat.Entrance;
            return Math.Abs(c.X - en.X) <= 2 && Math.Abs(c.Y - en.Y) <= 2;
        }

        /// <summary>목표마다 전에 닿던 곁 칸(자기 칸 + 네 이웃) 중 하나라도 아직 닿으면 true.</summary>
        private static bool TargetsStillReachable(List<GridPoint> targets, bool[,] before, bool[,] after)
        {
            foreach (var t in targets)
            {
                bool had = false, has = false;
                for (int d = 0; d < 5; d++)
                {
                    int x = t.X + (d == 1 ? 1 : d == 2 ? -1 : 0), y = t.Y + (d == 3 ? 1 : d == 4 ? -1 : 0);
                    if (x < 0 || y < 0 || x >= HabitatCatalog.Width || y >= HabitatCatalog.Height) continue;
                    had |= before[x, y];
                    has |= after[x, y];
                }
                if (had && !has) return false;
            }
            return true;
        }

        /// <summary>start 칸에서 4방향으로 걸어 닿는 칸.</summary>
        private bool[,] ReachableCells(GridPoint start)
        {
            var seen = new bool[HabitatCatalog.Width, HabitatCatalog.Height];
            if (IsBlocked(start.X, start.Y)) return seen;
            var q = new Queue<GridPoint>();
            q.Enqueue(start);
            seen[start.X, start.Y] = true;
            while (q.Count > 0)
            {
                var p = q.Dequeue();
                Step(p.X + 1, p.Y, seen, q);
                Step(p.X - 1, p.Y, seen, q);
                Step(p.X, p.Y + 1, seen, q);
                Step(p.X, p.Y - 1, seen, q);
            }
            return seen;
        }

        /// <summary>구역에서 장식을 두지 않는 곳: 덤불·막힌 자리·재료 자리·노래 자리 둘레 2칸, 출구 둘레 3칸.</summary>
        /// <summary>구역 배치 때 만든 "나무 금지" 칸(물건 아래). 좁은 구석 메우기도 같은 칸을 본다. 옛 한 판 배치는 null.</summary>
        private HashSet<long> coverClear;

        /// <summary>나무 잎이 위로 솟는 높이(칸)와 옆 너비(칸). 나무 그림 크기에 맞춘 값.</summary>
        public const int TreeCrownUp = 3, TreeCrownSide = 1;

        /// <summary>
        /// 나무를 심으면 잎이 물건을 덮는 칸: 물건 칸에서 아래로 1~TreeCrownUp칸, 옆으로 TreeCrownSide+1칸(큰 둥지·이정표 폭).
        /// 물건 = 덤불 자리, 막힌 자리, 재료 자리, 노래 자리, 출구 이정표.
        /// </summary>
        public static HashSet<long> ObjectCoverClear(HabitatSpec habitat)
        {
            var set = new HashSet<long>();
            var objs = new List<GridPoint>(habitat.Spots);
            foreach (var g in habitat.Gates) objs.Add(g.At);
            objs.AddRange(habitat.Nodes);
            if (habitat.HasClearSpot) objs.Add(habitat.ClearSpot);
            foreach (var e in habitat.Exits) objs.Add(ZoneRules.SignCell(e));
            int side = TreeCrownSide + 1;
            foreach (var o in objs)
                for (int dx = -side; dx <= side; dx++)
                    for (int dy = 1; dy <= TreeCrownUp; dy++) set.Add(Key(o.X + dx, o.Y - dy));
            return set;
        }

        /// <summary>이 칸이 물건을 덮는 나무 자리인지(테스트용).</summary>
        public static bool CoversObject(HashSet<long> clear, int x, int y) { return clear.Contains(Key(x, y)); }

        private static HashSet<long> ZoneKeepClear(HabitatSpec habitat)
        {
            var set = new HashSet<long>();
            var around = new List<GridPoint>(habitat.Spots);
            foreach (var g in habitat.Gates) around.Add(g.At);
            around.AddRange(habitat.Nodes);
            if (habitat.HasClearSpot) around.Add(habitat.ClearSpot);
            foreach (var s in around)
                for (int dx = -2; dx <= 2; dx++)
                    for (int dy = -2; dy <= 2; dy++) set.Add(Key(s.X + dx, s.Y + dy));
            foreach (var e in habitat.Exits)
                for (int dx = -3; dx <= 3; dx++)
                    for (int dy = -3; dy <= 3; dy++) set.Add(Key(e.At.X + dx, e.At.Y + dy));
            return set;
        }

        /// <summary>구역용: 칸이 이미 막혔는지 따지지 않고 소품만 더한다(벽 칸에 나무를 심을 때).</summary>
        private void AddProp(PropKind kind, int x, int y, bool blocks)
        {
            if (x < 0 || y < 0 || x >= HabitatCatalog.Width || y >= HabitatCatalog.Height) return;
            Props.Add(new Prop { Kind = kind, At = new GridPoint(x, y), Blocks = blocks });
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

        /// <summary>그 방문에만 새로 생긴 길(판자 다리와 섬)의 칸을 연다.</summary>
        public void OpenCell(int x, int y)
        {
            if (x < 0 || y < 0 || x >= HabitatCatalog.Width || y >= HabitatCatalog.Height) return;
            blocked[x, y] = false;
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
