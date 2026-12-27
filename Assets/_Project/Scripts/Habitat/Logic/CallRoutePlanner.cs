// 역할: 숨은 라비가 목동 곁까지 오는 길과 멈출 자리 넷을 정한다. 길은 되도록 피하고, 덤불이 있으면 거기 숨고, 없으면 풀·물속으로 온다.
// 붙이는 곳: 없음 (엔진 없는 규칙 코드). HabitatCall이 부르기 시작할 때 한 번 부른다(매 프레임 아님).
// 왜: 맵에 덤불이 모자라고 부는 자리마다 덤불 수가 달랐다(12-25 사용자 지적). 그래서 덤불 수와 상관없이 늘 세 번 옮겨 온다.
using System;
using System.Collections.Generic;

namespace BrambleSong.Logic
{
    /// <summary>라비가 지나가는 땅. Bare는 가릴 것이 없는 바닥(동굴)이라 몸이 보인다.</summary>
    public enum CallGround : byte { Blocked = 0, Grass = 1, Road = 2, Water = 3, Bare = 4 }

    /// <summary>멈춰 숨는 자리의 모습.</summary>
    public enum CallCover { Hideout = 0, Bush = 1, Grass = 2, Water = 3, Mushroom = 4, Open = 5 }

    public struct CallPoint
    {
        public float X, Y;
        public CallGround Ground;
    }

    public struct CallStop
    {
        public float X, Y;
        public CallCover Cover;
        /// <summary>Bush면 자리 번호(HabitatSpec.Spots), Mushroom이면 버섯 번호(CallField.Mushrooms). 아니면 -1.</summary>
        public int Spot;
    }

    public sealed class CallRoute
    {
        /// <summary>멈출 자리 넷(처음 숨은 곳 포함).</summary>
        public readonly CallStop[] Stops = new CallStop[CallRules.Moves + 1];
        /// <summary>자리 사이 길 셋. 점 간격은 고르다.</summary>
        public readonly CallPoint[][] Legs = new CallPoint[CallRules.Moves][];

        /// <summary>그 구간에서 라비 몸이 보이는지(길을 건너거나 맨바닥을 지날 때).</summary>
        public bool Seen(int leg)
        {
            foreach (var p in Legs[leg]) if (p.Ground == CallGround.Road || p.Ground == CallGround.Bare) return true;
            return false;
        }
    }

    /// <summary>구역 하나의 땅과 숨을 물건. 구역에 들어올 때 한 번 만든다.</summary>
    public sealed class CallField
    {
        public const int W = HabitatCatalog.Width, H = HabitatCatalog.Height;
        private readonly CallGround[] ground = new CallGround[W * H];
        /// <summary>진짜 덤불 자리(풀밭에서 길목 가까이에 있으면 거기 숨는다). 번호는 HabitatSpec.Spots.</summary>
        public readonly List<CallStop> Bushes = new List<CallStop>();
        /// <summary>동굴에 새로 놓는 버섯 무더기. 라비가 뒤에 숨고, 사람은 지나간다.</summary>
        public readonly List<CallStop> Mushrooms = new List<CallStop>();
        public readonly bool Swamp, Cave;

        // 버섯 무더기끼리 떨어지는 거리(타일). 너무 촘촘하면 바닥이 버섯밭이 되고, 멀면 옮겨 오는 동안 오래 보인다.
        private const float MushroomGap = 5.5f;

        public CallField(HabitatSpec spec, HabitatLayout layout)
        {
            bool grove = StarGroveRules.IsGroveZone(spec.Zone);
            Swamp = spec.Id == HabitatId.Swamp && !grove;
            Cave = spec.Id == HabitatId.Cave && !grove;
            for (int y = 0; y < H; y++)
                for (int x = 0; x < W; x++) ground[y * W + x] = GroundOf(spec, layout, x, y);
            for (int i = 0; i < spec.Spots.Length; i++)
                if (spec.KindOf(i) == SpotKind.Bush)
                    Bushes.Add(new CallStop { X = spec.Spots[i].X + 0.5f, Y = spec.Spots[i].Y + 0.3f, Cover = CallCover.Bush, Spot = i });
            if (Cave) PlaceMushrooms(spec, layout);
            var islet = IsletRules.For(spec);
            if (islet != null) SetIslet(islet, !layout.IsBlocked(islet.Box.X, islet.Box.Y));
        }

        /// <summary>
        /// 늪 작은 섬: 다리를 놓기 전에는 막힌 땅(물로 오는 라비가 섬 위로 헤엄치지 않게), 놓은 뒤에는 섬은 풀밭, 다리는 길.
        /// </summary>
        public void SetIslet(Islet islet, bool open)
        {
            for (int y = 0; y < H; y++)
                for (int x = 0; x < W; x++)
                    if (islet.OnLand(x, y)) ground[y * W + x] = open ? CallGround.Grass : CallGround.Blocked;
                    else if (open && islet.OnBridge(x, y)) ground[y * W + x] = CallGround.Road;
        }

        private CallGround GroundOf(HabitatSpec spec, HabitatLayout layout, int x, int y)
        {
            var t = spec.Map != null ? spec.Map.At(x, y) : ZoneTerrain.Open;
            if (t == ZoneTerrain.Water) return CallGround.Water;
            if (t == ZoneTerrain.Wall || layout.IsBlocked(x, y)) return CallGround.Blocked;
            if (Cave) return CallGround.Bare;
            return t == ZoneTerrain.Path ? CallGround.Road : CallGround.Grass;
        }

        /// <summary>구역마다 늘 같은 자리에 버섯을 둔다. 통로와 덤불·출구 앞은 비운다.</summary>
        private void PlaceMushrooms(HabitatSpec spec, HabitatLayout layout)
        {
            var cells = new List<GridPoint>();
            for (int y = 1; y < H - 1; y++)
                for (int x = 1; x < W - 1; x++)
                {
                    if (spec.Map != null && spec.Map.At(x, y) != ZoneTerrain.Open) continue;
                    if (FootGrassRules.HabitatFree(spec, layout, x + 0.5f, y + 0.5f)) cells.Add(new GridPoint(x, y));
                }
            int seed = 40 + spec.Zone;
            // 벽에 붙은 칸이 먼저: 버섯은 구석에서 자라고, 방 가운데는 비워 둔다.
            cells.Sort((a, b) => Order(a, seed).CompareTo(Order(b, seed)));
            foreach (var c in cells)
            {
                float x = c.X + 0.5f, y = c.Y + 0.3f;
                bool free = true;
                foreach (var m in Mushrooms) if (Distance(m.X, m.Y, x, y) < MushroomGap) { free = false; break; }
                if (free) Mushrooms.Add(new CallStop { X = x, Y = y, Cover = CallCover.Mushroom, Spot = Mushrooms.Count });
            }
        }

        private double Order(GridPoint c, int seed)
        {
            bool wall = At(c.X + 1, c.Y) == CallGround.Blocked || At(c.X - 1, c.Y) == CallGround.Blocked || At(c.X, c.Y + 1) == CallGround.Blocked || At(c.X, c.Y - 1) == CallGround.Blocked;
            return FootGrassRules.Hash(c.X, c.Y, seed) + (wall ? 0 : 1);
        }

        public CallGround At(int x, int y) { return x < 0 || y < 0 || x >= W || y >= H ? CallGround.Blocked : ground[y * W + x]; }
        public CallGround At(float x, float y) { return At((int)Math.Floor(x), (int)Math.Floor(y)); }

        public static float Distance(float ax, float ay, float bx, float by)
        {
            float dx = ax - bx, dy = ay - by;
            return (float)Math.Sqrt(dx * dx + dy * dy);
        }
    }

    public static class CallRoutePlanner
    {
        private const int W = CallField.W, H = CallField.H;
        // 길 칸은 비싸게 쳐서 되도록 피한다. 물은 늪에서는 풀보다 싸다(늪 라비는 물로 온다).
        private const float RoadCost = 9f, WaterCost = 3f, SwampGrassCost = 2.5f, NearShepherdCost = 6f, NearShepherd = 0.8f;
        /// <summary>목동 곁에서 나오는 자리: 이보다 가깝지 않게, 이 둘레 안에서 차례로 넓혀 찾는다.</summary>
        public const float EndMin = 1f;
        private static readonly float[] EndMax = { 1.8f, 2.8f, 4.2f, 6f };
        private const float BushSnap = 1.2f, BushFromStart = 1.25f, BushFromShepherd = 1f, CoverFromShepherd = 0.9f;
        private const float PointGap = 0.25f;
        private const int SideSearch = 5;

        /// <summary>
        /// 길을 짠다. start는 숨은 자리 칸(막힌 칸이어도 된다: 나뭇가지·바위 틈), show는 그 그림이 보이는 자리.
        /// 목동까지 올 길이 없으면 null(강 건너 막힌 방 등).
        /// </summary>
        public static CallRoute Plan(CallField f, GridPoint start, float showX, float showY, int spot, float herX, float herY)
        {
            var flood = new Flood(f, start.X, start.Y, herX, herY);
            var r = new CallRoute();
            r.Stops[0] = new CallStop { X = showX, Y = showY, Cover = CallCover.Hideout, Spot = spot };
            if (!(f.Cave && CaveStops(f, flood, r, herX, herY)) && !GroundStops(f, flood, r, herX, herY)) return null;
            for (int i = 0; i < CallRules.Moves; i++)
            {
                CallStop a = r.Stops[i], b = r.Stops[i + 1];
                var from = i == 0 ? flood : new Flood(f, (int)Math.Floor(a.X), (int)Math.Floor(a.Y), herX, herY);
                var cells = from.Trace((int)Math.Floor(b.X), (int)Math.Floor(b.Y));
                if (cells == null) return null;
                r.Legs[i] = Smooth(f, cells, a, b);
            }
            return r;
        }

        /// <summary>풀밭·물: 가장 싼 길의 3분의 1·3분의 2쯤에서 숨는다. 길 위에서는 멈추지 않는다.</summary>
        private static bool GroundStops(CallField f, Flood flood, CallRoute r, float herX, float herY)
        {
            GridPoint end;
            if (!FindEnd(f, flood, herX, herY, out end)) return false;
            var way = flood.Trace(end.X, end.Y);
            int n = way.Count - 1;
            for (int k = 1; k < CallRules.Moves; k++)
            {
                var c = PickOnWay(f, flood, way, (int)Math.Round(n * (k == 1 ? 0.36 : 0.7)), k == 1 ? new GridPoint(-9, -9) : new GridPoint((int)Math.Floor(r.Stops[1].X), (int)Math.Floor(r.Stops[1].Y)), herX, herY);
                r.Stops[k] = Open(f, c);
                foreach (var b in f.Bushes)
                {
                    // 길목 가까이에 진짜 덤불이 있으면 거기 숨는다.
                    if (CallField.Distance(b.X, b.Y, r.Stops[k].X, r.Stops[k].Y) >= BushSnap) continue;
                    if (CallField.Distance(b.X, b.Y, r.Stops[0].X, r.Stops[0].Y) <= BushFromStart || CallField.Distance(b.X, b.Y, herX, herY) <= BushFromShepherd) continue;
                    if (b.Spot == r.Stops[0].Spot || (k > 1 && r.Stops[k - 1].Cover == CallCover.Bush && r.Stops[k - 1].Spot == b.Spot)) continue;
                    r.Stops[k] = b;
                    break;
                }
            }
            r.Stops[CallRules.Moves] = Open(f, end);
            return true;
        }

        private static CallStop Open(CallField f, GridPoint c)
        {
            var g = f.At(c.X, c.Y);
            return new CallStop { X = c.X + 0.5f, Y = c.Y + 0.4f, Spot = -1, Cover = g == CallGround.Water ? CallCover.Water : g == CallGround.Grass ? CallCover.Grass : CallCover.Open };
        }

        /// <summary>길의 at번째 칸에서 가장 가까운 숨을 칸(풀·물). 길목에 없으면 옆으로 몇 칸 비켜 찾는다: 흙길 위에서는 멈추지 않는다.</summary>
        private static GridPoint PickOnWay(CallField f, Flood flood, List<GridPoint> way, int at, GridPoint last, float herX, float herY)
        {
            for (int e = 0; e < way.Count; e++)
                for (int s = 1; s >= -1; s -= 2)
                {
                    int q = at + e * s;
                    if (q > 0 && q < way.Count - 1 && Hides(f, way[q].X, way[q].Y) && !Same(way[q], last)) return way[q];
                }
            var c = way[Math.Max(0, Math.Min(way.Count - 1, at))];
            var best = c;
            float near = float.MaxValue;
            for (int y = Math.Max(0, c.Y - SideSearch); y <= Math.Min(H - 1, c.Y + SideSearch); y++)
                for (int x = Math.Max(0, c.X - SideSearch); x <= Math.Min(W - 1, c.X + SideSearch); x++)
                {
                    var g = new GridPoint(x, y);
                    if (!Hides(f, x, y) || !flood.Reaches(x, y) || Same(g, last) || Same(g, way[0]) || Same(g, way[way.Count - 1])) continue;
                    if (CallField.Distance(x + 0.5f, y + 0.4f, herX, herY) < CoverFromShepherd) continue;
                    float d = CallField.Distance(x, y, c.X, c.Y);
                    if (d >= near) continue;
                    near = d;
                    best = g;
                }
            return best;
        }

        private static bool Hides(CallField f, int x, int y)
        {
            var g = f.At(x, y);
            return g == CallGround.Grass || g == CallGround.Water;
        }

        private static bool Same(GridPoint a, GridPoint b) { return a.X == b.X && a.Y == b.Y; }

        /// <summary>목동 곁에서 나올 풀 칸. 가까운 곳에 풀이 없으면 넓혀 찾고, 그래도 없으면 맨땅이라도 고른다.</summary>
        private static bool FindEnd(CallField f, Flood flood, float herX, float herY, out GridPoint end)
        {
            end = default(GridPoint);
            for (int pass = 0; pass < 2; pass++)
                foreach (float far in EndMax)
                {
                    float best = float.MaxValue;
                    for (int y = Math.Max(0, (int)(herY - far) - 1); y <= Math.Min(H - 1, (int)(herY + far) + 1); y++)
                        for (int x = Math.Max(0, (int)(herX - far) - 1); x <= Math.Min(W - 1, (int)(herX + far) + 1); x++)
                        {
                            var g = f.At(x, y);
                            if (g == CallGround.Blocked || g == CallGround.Water || (pass == 0 && g != CallGround.Grass)) continue;
                            float d = CallField.Distance(x + 0.5f, y + 0.4f, herX, herY);
                            if (d < EndMin || d > far || !flood.Reaches(x, y)) continue;
                            // 목동 바로 아래는 목동을 가리므로 되도록 피한다.
                            float v = flood.Cost(x, y) + d * 2 + (Math.Abs(x + 0.5f - herX) < 0.7f && y + 0.4f < herY ? 6 : 0);
                            if (v >= best) continue;
                            best = v;
                            end = new GridPoint(x, y);
                        }
                    if (best < float.MaxValue) return true;
                }
            return false;
        }

        /// <summary>동굴: 버섯 셋을 골라 가장 긴 한 걸음(몸이 보이는 구간)이 짧아지게 한다. 고를 것이 모자라면 false.</summary>
        private static bool CaveStops(CallField f, Flood flood, CallRoute r, float herX, float herY)
        {
            var near = new List<CallStop>();
            var s = r.Stops[0];
            // 가는 길에서 먼 버섯까지 모두 견주면 느려서, 처음 자리와 목동 사이 둘레 것만 본다.
            float direct = CallField.Distance(s.X, s.Y, herX, herY);
            foreach (var m in f.Mushrooms)
            {
                float toHer = CallField.Distance(m.X, m.Y, herX, herY);
                if (toHer > CoverFromShepherd && toHer + CallField.Distance(m.X, m.Y, s.X, s.Y) < direct + 14f && flood.Reaches((int)Math.Floor(m.X), (int)Math.Floor(m.Y))) near.Add(m);
            }
            double best = double.MaxValue;
            for (int a = 0; a < near.Count; a++)
                for (int b = 0; b < near.Count; b++)
                    for (int c = 0; c < near.Count; c++)
                    {
                        // 벽으로 갈린 작은 방에는 갈 수 있는 버섯이 둘뿐일 때가 있다. 맨바닥에 멈추느니 그 둘 사이를 오가게 한다.
                        if (a == b || b == c || (a == c && near.Count > 2)) continue;
                        double sa = CallField.Distance(s.X, s.Y, near[a].X, near[a].Y), ab = CallField.Distance(near[a].X, near[a].Y, near[b].X, near[b].Y), bc = CallField.Distance(near[b].X, near[b].Y, near[c].X, near[c].Y);
                        double end = CallField.Distance(near[c].X, near[c].Y, herX, herY);
                        double v = Math.Pow(Math.Max(sa, Math.Max(ab, bc)), 1.5) + sa + ab + bc + end * 9;
                        if (v >= best) continue;
                        best = v;
                        r.Stops[1] = near[a];
                        r.Stops[2] = near[b];
                        r.Stops[3] = near[c];
                    }
            return best < double.MaxValue;
        }

        /// <summary>칸 길을 부드럽게 펴고 고른 간격의 점으로 나눈다. 처음과 끝은 자리 그대로다.</summary>
        private static CallPoint[] Smooth(CallField f, List<GridPoint> cells, CallStop a, CallStop b)
        {
            int n = Math.Max(2, cells.Count);
            var xs = new float[n];
            var ys = new float[n];
            for (int i = 0; i < cells.Count; i++) { xs[i] = cells[i].X + 0.5f; ys[i] = cells[i].Y + 0.4f; }
            xs[0] = a.X; ys[0] = a.Y; xs[n - 1] = b.X; ys[n - 1] = b.Y;
            for (int pass = 0; pass < 2; pass++)
            {
                float px = xs[0], py = ys[0];
                for (int i = 1; i < n - 1; i++)
                {
                    float x = xs[i], y = ys[i];
                    xs[i] = (px + 2 * x + xs[i + 1]) / 4;
                    ys[i] = (py + 2 * y + ys[i + 1]) / 4;
                    px = x; py = y;
                }
            }
            float length = 0;
            for (int i = 1; i < n; i++) length += CallField.Distance(xs[i - 1], ys[i - 1], xs[i], ys[i]);
            int count = Math.Max(2, (int)Math.Ceiling(length / PointGap) + 1);
            var points = new CallPoint[count];
            int seg = 1;
            float passed = 0, segLength = CallField.Distance(xs[0], ys[0], xs[1], ys[1]);
            for (int i = 0; i < count; i++)
            {
                float want = length * i / (count - 1);
                while (seg < n - 1 && want > passed + segLength)
                {
                    passed += segLength;
                    seg++;
                    segLength = CallField.Distance(xs[seg - 1], ys[seg - 1], xs[seg], ys[seg]);
                }
                float t = segLength <= 0 ? 0 : Math.Min(1, (want - passed) / segLength);
                float x = xs[seg - 1] + (xs[seg] - xs[seg - 1]) * t, y = ys[seg - 1] + (ys[seg] - ys[seg - 1]) * t;
                var g = f.At(x, y);
                points[i] = new CallPoint { X = x, Y = y, Ground = g == CallGround.Blocked ? (f.Cave ? CallGround.Bare : CallGround.Grass) : g };
            }
            return points;
        }

        /// <summary>한 자리에서 모든 칸까지 가장 싼 길(다익스트라, 작은 힙).</summary>
        private sealed class Flood
        {
            private readonly float[] cost = new float[W * H];
            private readonly int[] from = new int[W * H];
            private readonly List<KeyValuePair<float, int>> heap = new List<KeyValuePair<float, int>>(256);
            private readonly int start;

            public Flood(CallField f, int sx, int sy, float herX, float herY)
            {
                for (int i = 0; i < cost.Length; i++) { cost[i] = float.MaxValue; from[i] = -1; }
                start = sy * W + sx;
                cost[start] = 0;
                Push(0, start);
                while (heap.Count > 0)
                {
                    var top = Pop();
                    int i = top.Value;
                    if (top.Key > cost[i]) continue;
                    int x = i % W, y = i / W;
                    for (int dx = -1; dx <= 1; dx++)
                        for (int dy = -1; dy <= 1; dy++)
                        {
                            if (dx == 0 && dy == 0) continue;
                            var g = f.At(x + dx, y + dy);
                            if (g == CallGround.Blocked) continue;
                            // 막힌 모서리를 비스듬히 뚫지 않는다.
                            if (dx != 0 && dy != 0 && (f.At(x + dx, y) == CallGround.Blocked || f.At(x, y + dy) == CallGround.Blocked)) continue;
                            float step = g == CallGround.Road ? RoadCost : g == CallGround.Water ? (f.Swamp ? 1f : WaterCost) : f.Swamp ? SwampGrassCost : 1f;
                            if (CallField.Distance(x + dx + 0.5f, y + dy + 0.5f, herX, herY) < NearShepherd) step += NearShepherdCost;
                            if (dx != 0 && dy != 0) step *= 1.4142f;
                            int j = (y + dy) * W + x + dx;
                            if (cost[i] + step >= cost[j]) continue;
                            cost[j] = cost[i] + step;
                            from[j] = i;
                            Push(cost[j], j);
                        }
                }
            }

            public bool Reaches(int x, int y) { return cost[y * W + x] < float.MaxValue; }
            public float Cost(int x, int y) { return cost[y * W + x]; }

            /// <summary>시작 칸부터 그 칸까지의 칸들. 못 가면 null.</summary>
            public List<GridPoint> Trace(int x, int y)
            {
                if (x < 0 || y < 0 || x >= W || y >= H || !Reaches(x, y)) return null;
                var list = new List<GridPoint>();
                for (int i = y * W + x; i >= 0; i = from[i]) list.Add(new GridPoint(i % W, i / W));
                list.Reverse();
                return list;
            }

            private void Push(float c, int v)
            {
                heap.Add(new KeyValuePair<float, int>(c, v));
                int i = heap.Count - 1;
                while (i > 0 && heap[(i - 1) / 2].Key > heap[i].Key) { Swap(i, (i - 1) / 2); i = (i - 1) / 2; }
            }

            private KeyValuePair<float, int> Pop()
            {
                var top = heap[0];
                heap[0] = heap[heap.Count - 1];
                heap.RemoveAt(heap.Count - 1);
                for (int i = 0; ;)
                {
                    int l = i * 2 + 1, m = i;
                    if (l < heap.Count && heap[l].Key < heap[m].Key) m = l;
                    if (l + 1 < heap.Count && heap[l + 1].Key < heap[m].Key) m = l + 1;
                    if (m == i) return top;
                    Swap(i, m);
                    i = m;
                }
            }

            private void Swap(int a, int b) { var t = heap[a]; heap[a] = heap[b]; heap[b] = t; }
        }
    }
}
