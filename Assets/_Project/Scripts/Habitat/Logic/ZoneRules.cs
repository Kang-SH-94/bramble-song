// 역할: 서식지 구역(서식지마다 3곳) 규칙. 구역 지형(트인 땅·숲/바위 벽·물·길), 나가는 길(마을·다음 구역·샛길),
//       덤불·막힌 자리 위치를 씨앗으로 만든다. 같은 구역은 늘 같은 모양이라 길을 외울 수 있다.
// 붙이는 곳: 없음 (엔진 없는 규칙 코드). HabitatCatalog.Zone이 이 규칙으로 구역 HabitatSpec을 만들고,
//       HabitatLayout이 Map을 보고 막힌 칸·소품을 정하고, 화면(HabitatWorld)이 Map으로 길·물을 칠한다.
// 왜: 네모난 한 판 대신 숲 사이 빈터·개울·섬·굴 방이 길로 이어진 구역을 걸어 들어가며 탐험하게 한다
//     (젤다 신들의 트라이포스의 화면 단위 들판, 스타듀밸리 숲 지도의 숲 틈 출구 참고).
//     서식지마다 모양 규칙(ZoneShape)이 달라 네 서식지가 서로 다르게 생긴다.
using System;
using System.Collections.Generic;

namespace BrambleSong.Logic
{
    /// <summary>서식지마다 다른 구역 모양.</summary>
    public enum ZoneShape
    {
        Clearings = 0, // 숲속 빈터: 크고 작은 빈터를 굽은 오솔길이 잇는다
        Stream = 1,    // 샘가: 넓은 풀밭 가운데로 개울이 흐르고 여울(징검돌)로 건넌다
        Islands = 2,   // 늪: 물 위 작은 섬들을 좁은 나무 둑길이 잇는다
        Chambers = 3,  // 동굴: 넓은 방과 좁은 굴이 번갈아 나온다
        // 새 지역 넷(RegionZoneRules). 끝에만 더한다.
        Terraces = 4,  // 바람 언덕 풍차밭: 층층이 놓인 언덕 풀밭(띠)을 비탈길이 잇는다
        Plateau = 5,   // 눈 덮인 송신탑 고원: 넓게 트인 눈밭에 바위 무더기가 흩어져 있다
        Coast = 6,     // 노을 해안 등대: 오른쪽은 바다, 왼쪽 뭍의 모래밭을 길이 잇고 물때 길이 바다 물목을 건넌다
        StarGrove = 7, // 별빛 천문대 숲: 가운데 큰 마당 둘레에 작은 빈터들이 별자리처럼 고리로 이어진다
    }

    /// <summary>구역 칸 한 칸의 땅.</summary>
    public enum ZoneTerrain : byte
    {
        Wall = 0,  // 숲·바위 벽(지나갈 수 없음)
        Open = 1,  // 트인 땅
        Path = 2,  // 길(흙길, 둑길, 징검돌, 굴 바닥)
        Water = 3, // 물(지나갈 수 없음)
    }

    /// <summary>나가는 길 종류. 저장에 쓰지 않지만 끝에만 더한다(작업 규칙 9번).</summary>
    public enum ZoneExitKind
    {
        Village = 0, // 마을로 돌아가는 길(늘 아래쪽)
        Next = 1,    // 더 깊은 구역으로
        Side = 2,    // 이웃 서식지 2구역으로 잇는 샛길
        Back = 3,    // 앞 구역으로 돌아가는 길(2·3구역의 아래쪽). 마을 길은 1구역에만 있다.
    }

    /// <summary>라비가 숨는 곳의 종류. 덤불 말고도 물가·나뭇가지·바위 틈에 숨는다. 끝에만 더한다(작업 규칙 9번).</summary>
    public enum SpotKind
    {
        Bush = 0,    // 덤불
        Water = 1,   // 물가(수련잎 아래, 거품이 오른다)
        Branch = 2,  // 나뭇가지(잎덩이 속 둥지)
        Crevice = 3, // 바위 틈
    }

    public struct ZoneRoom
    {
        public int X, Y, Rx, Ry;
    }

    public sealed class ZoneExit
    {
        public ZoneExitKind Kind;
        /// <summary>길이 지도 가장자리에 닿는 칸.</summary>
        public GridPoint At;
        /// <summary>0 아래, 1 위, 2 왼쪽, 3 오른쪽.</summary>
        public int Side;
        public HabitatId ToHabitat;
        public int ToZone;
        /// <summary>동료 능력이 있어야 지나가는 길(3구역 입구).</summary>
        public bool Locked;
        public GateKind LockKind;
        /// <summary>아는 악보 곡을 곁에서 한 번 불어야 열리는 샛길.</summary>
        public bool NeedsSong;
    }

    /// <summary>구역 땅 지도(64×36 칸).</summary>
    /// <summary>막힌 길의 막힘 물건(바위 등)이 차지하는 칸.</summary>
    public static class ZoneLockRules
    {
        /// <summary>
        /// 막힘 그림이 놓인 두 칸(길 폭 2). 그림만 두고 칸을 안 막아 목동이 바위를 뚫고 지나갔다(사용자 지적).
        /// 위(1) 출구는 가장자리 한 칸 안쪽 줄, 아래(0)는 가장자리 줄, 옆(2·3)은 가장자리 열의 위아래 두 칸.
        /// </summary>
        public static GridPoint[] Cells(ZoneExit e)
        {
            switch (e.Side)
            {
                case 1: return new[] { new GridPoint(e.At.X, e.At.Y - 1), new GridPoint(e.At.X + 1, e.At.Y - 1) };
                case 0: return new[] { new GridPoint(e.At.X, e.At.Y), new GridPoint(e.At.X + 1, e.At.Y) };
                default: return new[] { new GridPoint(e.At.X, e.At.Y), new GridPoint(e.At.X, e.At.Y + 1) };
            }
        }

        /// <summary>그 칸을 막아야 하는지: 막힌 길이고 지금 동료로 못 여는 때만. 열 수 있으면 밀려난(열린) 그림이라 지나간다.</summary>
        public static bool BlocksWay(ZoneExit e, bool partyCanOpen)
        {
            return e.Locked && !partyCanOpen;
        }
    }

    public sealed class ZoneMap
    {
        public const int W = HabitatCatalog.Width;
        public const int H = HabitatCatalog.Height;
        public readonly ZoneTerrain[,] Cells = new ZoneTerrain[W, H];
        public readonly List<ZoneRoom> Rooms = new List<ZoneRoom>();
        public ZoneShape Shape;

        public ZoneTerrain At(int x, int y)
        {
            if (x < 0 || y < 0 || x >= W || y >= H) return ZoneTerrain.Wall;
            return Cells[x, y];
        }

        public bool Walkable(int x, int y)
        {
            var t = At(x, y);
            return t == ZoneTerrain.Open || t == ZoneTerrain.Path;
        }
    }

    public static class ZoneRules
    {
        /// <summary>
        /// 기능 스위치(작업 규칙 9번): 서식지를 구역 셋으로 나눌지. 끄면 예전 네모난 한 판(HabitatCatalog.Get)으로 돌아간다.
        /// </summary>
        public static readonly bool Enabled = true;
        public const int ZonesPerHabitat = 3;
        /// <summary>구역 하나의 덤불 수. 예전 한 판(16곳)보다 작지만 구역이 셋이라 서식지 전체로는 늘었다.</summary>
        public const int SpotsPerZone = 12;
        public const int GatesPerZone = 2;
        /// <summary>오늘 주운 자리 기록(SaveData.GatheredSpots)의 번호 칸: 덤불은 구역마다 16칸씩(0~47), 막힌 자리는 50부터 구역마다 3칸.</summary>
        public const int SpotStride = 16;
        public const int GateStride = 3;

        public static ZoneShape ShapeOf(HabitatId h)
        {
            switch (h)
            {
                case HabitatId.Spring: return ZoneShape.Stream;
                case HabitatId.Swamp: return ZoneShape.Islands;
                case HabitatId.Cave: return ZoneShape.Chambers;
                default: return ZoneShape.Clearings;
            }
        }

        public static string NameKey(HabitatId h, int zone)
        {
            if (StarGroveRules.IsGroveZone(zone)) return StarGroveRules.ZoneNameKey(zone);
            return "zone." + h.ToString().ToLowerInvariant() + "." + zone + ".name";
        }

        /// <summary>샛길로 이어진 이웃 서식지(2구역끼리). 늪↔숲속 빈터, 샘가↔동굴. 지도에서 서로 옆 칸이다.</summary>
        public static HabitatId SidePartner(HabitatId h)
        {
            switch (h)
            {
                case HabitatId.Swamp: return HabitatId.Glade;
                case HabitatId.Glade: return HabitatId.Swamp;
                case HabitatId.Spring: return HabitatId.Cave;
                default: return HabitatId.Spring;
            }
        }

        /// <summary>샛길이 나는 쪽: 지도에서 왼쪽에 있는 서식지(늪, 샘가)는 오른쪽, 그 짝은 왼쪽.</summary>
        public static int SideOfSidePath(HabitatId h)
        {
            return h == HabitatId.Swamp || h == HabitatId.Spring ? 3 : 2;
        }

        /// <summary>3구역 입구 자물쇠: 서식지마다 다른 동료 능력(바위 밀기, 물·진흙 건너기, 굴 파기).</summary>
        public static GateKind LockOf(HabitatId h)
        {
            switch (h)
            {
                case HabitatId.Glade: return GateKind.Boulder;
                case HabitatId.Cave: return GateKind.Burrow;
                default: return GateKind.DeepMud;
            }
        }

        /// <summary>구역의 막힌 자리 종류. 서식지의 세 종류 중 둘씩 돌려 쓴다.</summary>
        public static GateKind[] GateKindsOf(HabitatId h, int zone)
        {
            GateKind[] all;
            switch (h)
            {
                case HabitatId.Spring: all = new[] { GateKind.HighNest, GateKind.Boulder, GateKind.Hive }; break;
                case HabitatId.Swamp: all = new[] { GateKind.DeepMud, GateKind.Hive, GateKind.Burrow }; break;
                case HabitatId.Cave: all = new[] { GateKind.Burrow, GateKind.Boulder, GateKind.DeepMud }; break;
                default: all = new[] { GateKind.Burrow, GateKind.HighNest, GateKind.Boulder }; break;
            }
            return new[] { all[zone % 3], all[(zone + 1) % 3] };
        }

        /// <summary>깊은 구역일수록 사나운 라비가 조금 더 자주 나온다.</summary>
        public const double DangerPerZone = 0.06;

        // ---------- 지형 만들기 ----------

        public static ZoneMap BuildMap(HabitatId h, int zone, out List<ZoneExit> exits)
        {
            var map = new ZoneMap { Shape = ShapeOf(h) };
            var rng = new SeededRandom(EncounterRules.Mix(4001 + (int)h * 7919 + zone * 104729));
            int W = ZoneMap.W, H = ZoneMap.H;
            // 바탕: 늪은 물, 나머지는 벽(숲·바위). 테두리 2칸은 늘 벽이라 지도 끝이 들쭉날쭉한 숲·바위로 막힌다.
            var fill = map.Shape == ZoneShape.Islands ? ZoneTerrain.Water : ZoneTerrain.Wall;
            for (int x = 0; x < W; x++)
                for (int y = 0; y < H; y++)
                    map.Cells[x, y] = x < 2 || y < 2 || x >= W - 2 || y >= H - 2 ? ZoneTerrain.Wall : fill;

            PlaceRooms(map, rng);
            foreach (var r in map.Rooms) StampRoom(map, r);
            // 길 폭 2칸: 3칸이면 흙길이 빈터를 덮어 풀밭이 좁아 보였다(구역 미리보기에서 확인).
            int pathWidth = 2;
            if (map.Shape == ZoneShape.Stream) CarveStream(map, rng);
            foreach (var e in Connections(map.Rooms, rng)) Corridor(map, map.Rooms[e.Key], map.Rooms[e.Value], pathWidth, rng);

            exits = new List<ZoneExit>();
            // 아래 길: 가장 아래 방에서 곧장 아래로. 1구역은 마을로, 2·3구역은 앞 구역으로 돌아간다.
            // 예전엔 모든 구역의 아래 길이 마을로 나가서 왔던 길로 앞 구역에 못 돌아갔다(사용자 지적).
            var low = Extreme(map.Rooms, r => -r.Y);
            exits.Add(zone == 0
                ? new ZoneExit { Kind = ZoneExitKind.Village, At = new GridPoint(low.X, 0), Side = 0, ToHabitat = h, ToZone = -1 }
                : new ZoneExit { Kind = ZoneExitKind.Back, At = new GridPoint(low.X, 0), Side = 0, ToHabitat = h, ToZone = zone - 1 });
            if (zone < ZonesPerHabitat - 1)
            {
                var high = Extreme(map.Rooms, r => r.Y);
                bool locked = zone == ZonesPerHabitat - 2;
                exits.Add(new ZoneExit
                {
                    Kind = ZoneExitKind.Next, At = new GridPoint(high.X, H - 1), Side = 1, ToHabitat = h, ToZone = zone + 1,
                    Locked = locked, LockKind = LockOf(h),
                });
            }
            if (zone == 1)
            {
                int side = SideOfSidePath(h);
                var edge = side == 3 ? Extreme(map.Rooms, r => r.X) : Extreme(map.Rooms, r => -r.X);
                exits.Add(new ZoneExit
                {
                    Kind = ZoneExitKind.Side, At = new GridPoint(side == 3 ? W - 1 : 0, edge.Y), Side = side,
                    ToHabitat = SidePartner(h), ToZone = 1, NeedsSong = true,
                });
            }
            foreach (var e in exits) ExitPath(map, e, pathWidth);
            CloseUnreachable(map, exits[0]);
            return map;
        }

        private static void PlaceRooms(ZoneMap map, SeededRandom rng)
        {
            int cols, rows, rxMin, rxMax, ryMin, ryMax, skip;
            switch (map.Shape)
            {
                case ZoneShape.Stream: cols = 3; rows = 2; rxMin = 7; rxMax = 9; ryMin = 5; ryMax = 6; skip = 0; break;
                case ZoneShape.Islands: cols = 4; rows = 3; rxMin = 3; rxMax = 5; ryMin = 2; ryMax = 3; skip = 2; break;
                case ZoneShape.Chambers: cols = 3; rows = 3; rxMin = 5; rxMax = 7; ryMin = 3; ryMax = 4; skip = 2; break;
                default: cols = 3; rows = 2; rxMin = 6; rxMax = 8; ryMin = 4; ryMax = 6; skip = 1; break;
            }
            int n = cols * rows;
            var skipped = new HashSet<int>();
            while (skipped.Count < skip)
            {
                int k = (int)(rng.NextDouble() * n);
                // 아래 가운데 칸은 남긴다(마을에서 들어오는 첫 방).
                if (k / cols == 0 && k % cols == cols / 2) continue;
                skipped.Add(k);
            }
            float cw = (ZoneMap.W - 8) / (float)cols, ch = (ZoneMap.H - 8) / (float)rows;
            for (int k = 0; k < n; k++)
            {
                if (skipped.Contains(k)) continue;
                int c = k % cols, r = k / cols;
                int rx = rxMin + (int)(rng.NextDouble() * (rxMax - rxMin + 1));
                int ry = ryMin + (int)(rng.NextDouble() * (ryMax - ryMin + 1));
                float jx = (float)(rng.NextDouble() - 0.5) * cw * 0.4f, jy = (float)(rng.NextDouble() - 0.5) * ch * 0.4f;
                int x = (int)Math.Round(4 + cw * (c + 0.5f) + jx);
                int y = (int)Math.Round(4 + ch * (r + 0.5f) + jy);
                x = Clamp(x, 3 + rx, ZoneMap.W - 4 - rx);
                y = Clamp(y, 3 + ry, ZoneMap.H - 4 - ry);
                map.Rooms.Add(new ZoneRoom { X = x, Y = y, Rx = rx, Ry = ry });
            }
        }

        internal static void StampRoom(ZoneMap map, ZoneRoom r)
        {
            // 동굴 방은 모서리만 둥근 네모(굴 방), 나머지는 타원(빈터·섬).
            double p = map.Shape == ZoneShape.Chambers ? 4.0 : 2.0;
            for (int x = r.X - r.Rx; x <= r.X + r.Rx; x++)
                for (int y = r.Y - r.Ry; y <= r.Y + r.Ry; y++)
                {
                    double u = Math.Abs((x - r.X) / (r.Rx + 0.5)), v = Math.Abs((y - r.Y) / (r.Ry + 0.5));
                    if (Math.Pow(u, p) + Math.Pow(v, p) <= 1) SetInside(map, x, y, ZoneTerrain.Open);
                }
        }

        /// <summary>샘가 개울: 왼쪽 끝에서 오른쪽 끝까지 굽이치는 물줄기(폭 2). 길이 나중에 그 위를 징검돌로 지나간다.</summary>
        private static void CarveStream(ZoneMap map, SeededRandom rng)
        {
            double phase = rng.NextDouble() * Math.PI * 2, baseY = ZoneMap.H * (0.42 + rng.NextDouble() * 0.16);
            for (int x = 2; x < ZoneMap.W - 2; x++)
            {
                int y = (int)Math.Round(baseY + Math.Sin(x * 0.18 + phase) * 3.2);
                // 숲 속도 지나 흐른다(테두리 벽만 빼고). 끊긴 풀밭 조각은 CloseUnreachable이 메운다.
                for (int k = 0; k < 2; k++)
                    if (y + k >= 2 && y + k < ZoneMap.H - 2) map.Cells[x, y + k] = ZoneTerrain.Water;
            }
        }

        /// <summary>방들을 잇는 짝: 가장 짧은 나무(모든 방이 이어짐) + 고리 하나(되돌아가지 않고 돌 수 있게).</summary>
        internal static List<KeyValuePair<int, int>> Connections(List<ZoneRoom> rooms, SeededRandom rng)
        {
            var edges = new List<KeyValuePair<int, int>>();
            var inTree = new List<int> { 0 };
            var used = new HashSet<long>();
            while (inTree.Count < rooms.Count)
            {
                int bestA = -1, bestB = -1;
                double bd = double.MaxValue;
                foreach (int a in inTree)
                    for (int b = 0; b < rooms.Count; b++)
                    {
                        if (inTree.Contains(b)) continue;
                        double d = Dist(rooms[a], rooms[b]);
                        if (d < bd) { bd = d; bestA = a; bestB = b; }
                    }
                inTree.Add(bestB);
                edges.Add(new KeyValuePair<int, int>(bestA, bestB));
                used.Add(PairKey(bestA, bestB));
            }
            // 고리: 나무에 없는 짝 중 가장 짧은 것.
            int la = -1, lb = -1;
            double ld = double.MaxValue;
            for (int a = 0; a < rooms.Count; a++)
                for (int b = a + 1; b < rooms.Count; b++)
                {
                    if (used.Contains(PairKey(a, b))) continue;
                    double d = Dist(rooms[a], rooms[b]);
                    if (d < ld) { ld = d; la = a; lb = b; }
                }
            if (la >= 0) edges.Add(new KeyValuePair<int, int>(la, lb));
            return edges;
        }

        private static long PairKey(int a, int b)
        {
            return a < b ? ((long)a << 32) | (uint)b : ((long)b << 32) | (uint)a;
        }

        private static double Dist(ZoneRoom a, ZoneRoom b)
        {
            return Math.Sqrt((a.X - b.X) * (a.X - b.X) + (a.Y - b.Y) * (a.Y - b.Y));
        }

        /// <summary>두 방 사이 길. 빈터·개울은 굽은 오솔길, 섬·굴은 곧은 ㄱ자 길(둑길·굴).</summary>
        internal static void Corridor(ZoneMap map, ZoneRoom a, ZoneRoom b, int width, SeededRandom rng)
        {
            if (map.Shape == ZoneShape.Islands || map.Shape == ZoneShape.Chambers)
            {
                bool xFirst = rng.NextDouble() < 0.5;
                int cx = xFirst ? b.X : a.X, cy = xFirst ? a.Y : b.Y;
                Line(map, a.X, a.Y, cx, cy, width, 0, 0);
                Line(map, cx, cy, b.X, b.Y, width, 0, 0);
                return;
            }
            double bend = (rng.NextDouble() - 0.5) * 6;
            Line(map, a.X, a.Y, b.X, b.Y, width, bend, rng.NextDouble() * Math.PI);
        }

        /// <summary>폭 width의 길을 긋는다. bend는 가운데가 옆으로 휘는 칸 수.</summary>
        internal static void Line(ZoneMap map, int x0, int y0, int x1, int y1, int width, double bend, double wobblePhase)
        {
            double len = Math.Sqrt((x1 - x0) * (x1 - x0) + (y1 - y0) * (y1 - y0));
            int steps = Math.Max(1, (int)(len * 2));
            double nx = len > 0 ? -(y1 - y0) / len : 0, ny = len > 0 ? (x1 - x0) / len : 0;
            for (int i = 0; i <= steps; i++)
            {
                double t = i / (double)steps;
                double off = bend * Math.Sin(t * Math.PI) + (bend != 0 ? Math.Sin(t * 9 + wobblePhase) * 0.6 : 0);
                double px = x0 + (x1 - x0) * t + nx * off, py = y0 + (y1 - y0) * t + ny * off;
                Stamp(map, px, py, width);
            }
        }

        private static void Stamp(ZoneMap map, double px, double py, int width)
        {
            int lo = -(width - 1) / 2, hi = width / 2;
            for (int dx = lo; dx <= hi; dx++)
                for (int dy = lo; dy <= hi; dy++)
                    SetInside(map, (int)Math.Round(px) + dx, (int)Math.Round(py) + dy, ZoneTerrain.Path);
        }

        /// <summary>나가는 길: 가장 가까운 방 가운데에서 지도 가장자리까지 곧게. 테두리 벽도 뚫는다.</summary>
        internal static void ExitPath(ZoneMap map, ZoneExit e, int width)
        {
            ZoneRoom from = map.Rooms[0];
            double bd = double.MaxValue;
            foreach (var r in map.Rooms)
            {
                double d = Math.Abs(r.X - e.At.X) + Math.Abs(r.Y - e.At.Y);
                if (d < bd) { bd = d; from = r; }
            }
            int tx = e.At.X, ty = e.At.Y;
            // 방 가운데 → (가장자리 쪽으로 꺾는 곳) → 가장자리. 위·아래 길은 세로로, 옆 길은 가로로 끝난다.
            if (e.Side <= 1) { LineAll(map, from.X, from.Y, tx, from.Y, width); LineAll(map, tx, from.Y, tx, ty, width); }
            else { LineAll(map, from.X, from.Y, from.X, ty, width); LineAll(map, from.X, ty, tx, ty, width); }
        }

        private static void LineAll(ZoneMap map, int x0, int y0, int x1, int y1, int width)
        {
            int n = Math.Max(Math.Abs(x1 - x0), Math.Abs(y1 - y0));
            int lo = -(width - 1) / 2, hi = width / 2;
            for (int i = 0; i <= n; i++)
            {
                int x = n == 0 ? x0 : x0 + (x1 - x0) * i / n, y = n == 0 ? y0 : y0 + (y1 - y0) * i / n;
                for (int dx = lo; dx <= hi; dx++)
                    for (int dy = lo; dy <= hi; dy++)
                    {
                        int xx = x + dx, yy = y + dy;
                        if (xx >= 0 && yy >= 0 && xx < ZoneMap.W && yy < ZoneMap.H) map.Cells[xx, yy] = ZoneTerrain.Path;
                    }
            }
        }

        /// <summary>마을 길에서 걸어 닿지 않는 트인 땅은 벽으로 메운다(개울에 끊긴 풀밭 조각 등). 덤불이 못 가는 곳에 생기지 않게.</summary>
        internal static void CloseUnreachable(ZoneMap map, ZoneExit village)
        {
            var seen = Reach(map, new GridPoint(village.At.X, 1));
            for (int x = 0; x < ZoneMap.W; x++)
                for (int y = 0; y < ZoneMap.H; y++)
                    if (map.Walkable(x, y) && !seen[x, y]) map.Cells[x, y] = map.Shape == ZoneShape.Islands ? ZoneTerrain.Water : ZoneTerrain.Wall;
        }

        public static bool[,] Reach(ZoneMap map, GridPoint from)
        {
            var seen = new bool[ZoneMap.W, ZoneMap.H];
            if (!map.Walkable(from.X, from.Y)) return seen;
            var q = new Queue<GridPoint>();
            q.Enqueue(from);
            seen[from.X, from.Y] = true;
            while (q.Count > 0)
            {
                var p = q.Dequeue();
                for (int d = 0; d < 4; d++)
                {
                    int x = p.X + (d == 0 ? 1 : d == 1 ? -1 : 0), y = p.Y + (d == 2 ? 1 : d == 3 ? -1 : 0);
                    if (x < 0 || y < 0 || x >= ZoneMap.W || y >= ZoneMap.H || seen[x, y] || !map.Walkable(x, y)) continue;
                    seen[x, y] = true;
                    q.Enqueue(new GridPoint(x, y));
                }
            }
            return seen;
        }

        internal static void SetInside(ZoneMap map, int x, int y, ZoneTerrain t)
        {
            if (x < 2 || y < 2 || x >= ZoneMap.W - 2 || y >= ZoneMap.H - 2) return;
            map.Cells[x, y] = t;
        }

        internal static ZoneRoom Extreme(List<ZoneRoom> rooms, Func<ZoneRoom, int> score)
        {
            var best = rooms[0];
            foreach (var r in rooms) if (score(r) > score(best)) best = r;
            return best;
        }

        internal static int Clamp(int v, int lo, int hi)
        {
            return v < lo ? lo : v > hi ? hi : v;
        }

        // ---------- 자리 고르기 ----------

        /// <summary>
        /// 덤불·막힌 자리 후보: 트인 땅(길 아님)이고 둘레 8칸이 모두 걸을 수 있는 칸, 나가는 길에서 6칸 넘게.
        /// 서로 멀리(가장 먼 점 고르기) count개. 씨앗이 같으면 늘 같은 자리.
        /// </summary>
        public static List<GridPoint> PickSpots(ZoneMap map, List<ZoneExit> exits, List<GridPoint> avoid, int count, double minGap)
        {
            var cand = new List<GridPoint>();
            for (int y = 3; y < ZoneMap.H - 3; y++)
                for (int x = 3; x < ZoneMap.W - 3; x++)
                {
                    if (map.At(x, y) != ZoneTerrain.Open) continue;
                    bool roomy = true;
                    for (int dx = -1; dx <= 1 && roomy; dx++)
                        for (int dy = -1; dy <= 1 && roomy; dy++)
                            if (!map.Walkable(x + dx, y + dy)) roomy = false;
                    if (!roomy) continue;
                    bool farExit = true;
                    foreach (var e in exits) if (TrailRules.Dist(x, y, e.At.X, e.At.Y) < 6) farExit = false;
                    if (farExit) cand.Add(new GridPoint(x, y));
                }
            var chosen = new List<GridPoint>();
            var anchors = new List<GridPoint>(avoid);
            anchors.Add(new GridPoint(exits[0].At.X, 0));
            while (chosen.Count < count && cand.Count > 0)
            {
                int best = -1;
                double bd = -1;
                for (int i = 0; i < cand.Count; i++)
                {
                    double d = double.MaxValue;
                    foreach (var a in anchors) d = Math.Min(d, TrailRules.Dist(cand[i].X, cand[i].Y, a.X, a.Y));
                    if (d > bd) { bd = d; best = i; }
                }
                if (bd < minGap) break;
                chosen.Add(cand[best]);
                anchors.Add(cand[best]);
                cand.RemoveAt(best);
            }
            return chosen;
        }

        /// <summary>좁은 구역(굴 방)에서 자리가 모자라면 간격을 한 칸씩 줄여 다시 고른다(최소 2칸).</summary>
        public static List<GridPoint> PickSpotsLoosening(ZoneMap map, List<ZoneExit> exits, List<GridPoint> avoid, int count, double gap)
        {
            var r = PickSpots(map, exits, avoid, count, gap);
            while (r.Count < count && gap > 2)
            {
                gap -= 1;
                r = PickSpots(map, exits, avoid, count, gap);
            }
            return r;
        }

        /// <summary>구역 하나의 HabitatSpec(덤불, 막힌 자리, 나가는 길, 땅 지도). HabitatCatalog.Zone이 한 번 만들어 둔다.</summary>
        public static HabitatSpec BuildSpec(HabitatSpec habitat, int zone)
        {
            List<ZoneExit> exits;
            var map = BuildMap(habitat.Id, zone, out exits);
            var spots = PickSpotsLoosening(map, exits, new List<GridPoint>(), SpotsPerZone, 5);
            var gateAt = PickSpotsLoosening(map, exits, spots, GatesPerZone, 4);
            GridPoint[] show;
            var spotKinds = AssignSpotKinds(map, spots, out show);
            // 재료 자리·노래 자리는 덤불·막힌 자리를 고른 뒤에 고른다(기존 자리가 바뀌지 않게).
            GridPoint[] nodes = new GridPoint[0];
            GridPoint song = new GridPoint(0, 0);
            bool hasSong = false;
            if (ZoneGatherRules.Enabled)
            {
                var taken = new List<GridPoint>(spots);
                taken.AddRange(gateAt);
                ZoneGatherRules.Place(map, exits, taken, out nodes, out song, out hasSong);
            }
            // 풀만 있는 좁은 띠는 자리들을 모두 고른 뒤에 연다(기존 자리가 바뀌지 않게).
            ZoneOpenings.Apply(map, habitat.Id, zone);
            var kinds = GateKindsOf(habitat.Id, zone);
            var gates = new GateSpot[gateAt.Count];
            for (int i = 0; i < gates.Length; i++) gates[i] = new GateSpot(kinds[i % kinds.Length], gateAt[i].X, gateAt[i].Y);
            var danger = new double[habitat.DangerByTime.Length];
            for (int i = 0; i < danger.Length; i++) danger[i] = Math.Min(0.8, habitat.DangerByTime[i] + DangerPerZone * zone);
            return new HabitatSpec
            {
                Id = habitat.Id,
                Zone = zone,
                Spots = spots.ToArray(),
                Gates = gates,
                DangerByTime = danger,
                FierceIds = habitat.FierceIds,
                Map = map,
                Exits = exits.ToArray(),
                Entrance = new GridPoint(exits[0].At.X, 1),
                SpotKinds = spotKinds,
                SpotShow = show,
                Nodes = nodes,
                NodeKinds = ZoneGatherRules.NodesOf(habitat.Id),
                ClearSpot = song,
                HasClearSpot = hasSong,
                SpotOffset = zone * SpotStride,
                GateOffset = zone * GateStride,
            };
        }

        /// <summary>
        /// 숨는 곳 종류 정하기: 물 가까운 자리는 물가(샘가·늪), 숲 가장자리 자리는 나뭇가지(숲속 빈터·샘가),
        /// 굴 벽 가까운 자리는 바위 틈(동굴). 서식지마다 몇 곳까지만, 나머지는 덤불.
        /// show는 그림을 놓을 칸(물가는 가장 가까운 물 칸, 나머지는 자리 그대로).
        /// </summary>
        public static SpotKind[] AssignSpotKinds(ZoneMap map, List<GridPoint> spots, out GridPoint[] show)
        {
            var kinds = new SpotKind[spots.Count];
            show = spots.ToArray();
            int water = 0, branch = 0, crevice = 0;
            int maxWater = map.Shape == ZoneShape.Islands ? 5 : map.Shape == ZoneShape.Stream ? 4 : 0;
            int maxBranch = map.Shape == ZoneShape.Clearings ? 4 : map.Shape == ZoneShape.Stream ? 2 : 0;
            int maxCrevice = map.Shape == ZoneShape.Chambers ? 5 : 0;
            for (int i = 0; i < spots.Count; i++)
            {
                var s = spots[i];
                GridPoint w;
                // 자리에서 2칸 안의 물 칸에 그림을 둔다. 살필 때는 그 물가 뭍에 서면 된다(테스트가 물가 옆 뭍 칸에 닿는지 본다).
                if (water < maxWater && NearestOf(map, s, ZoneTerrain.Water, 2, out w))
                {
                    kinds[i] = SpotKind.Water;
                    show[i] = w;
                    water++;
                    continue;
                }
                GridPoint wall;
                bool nearWall = NearestOf(map, s, ZoneTerrain.Wall, 3, out wall);
                if (nearWall && branch < maxBranch) { kinds[i] = SpotKind.Branch; branch++; continue; }
                if (nearWall && crevice < maxCrevice) { kinds[i] = SpotKind.Crevice; crevice++; continue; }
            }
            return kinds;
        }

        private static bool NearestOf(ZoneMap map, GridPoint from, ZoneTerrain t, int radius, out GridPoint found)
        {
            found = from;
            double best = double.MaxValue;
            for (int dx = -radius; dx <= radius; dx++)
                for (int dy = -radius; dy <= radius; dy++)
                {
                    if (map.At(from.X + dx, from.Y + dy) != t) continue;
                    double d = dx * dx + dy * dy;
                    if (d < best) { best = d; found = new GridPoint(from.X + dx, from.Y + dy); }
                }
            return best < double.MaxValue;
        }

        /// <summary>그 종이 좋아하는 숨는 곳. 새는 나뭇가지, 물 라비는 물가, 굴 라비는 바위 틈, 나머지는 덤불.</summary>
        public static SpotKind PreferredSpot(string speciesId)
        {
            switch (speciesId)
            {
                case "bird":
                case "owl":
                case "songbird":
                case "squirrel": return SpotKind.Branch;
                case "otter":
                case "carp":
                case "newt":
                case "catkin":
                case "turtle":
                case "toad": return SpotKind.Water;
                case "bat":
                case "mole":
                case "lizard":
                case "echoling":
                case "geode":
                case "crab": return SpotKind.Crevice;
                default: return SpotKind.Bush;
            }
        }

        /// <summary>
        /// 이정표 칸: 위·아래 길은 길 오른쪽 옆, 옆 길은 길 아래쪽 옆, 가장자리에서 서너 칸 안쪽.
        /// HabitatLayout은 이 둘레에 나무를 심지 않아 이정표가 잎에 가리지 않는다.
        /// </summary>
        public static GridPoint SignCell(ZoneExit e)
        {
            switch (e.Side)
            {
                case 0: return new GridPoint(e.At.X + 2, e.At.Y + 3);
                case 1: return new GridPoint(e.At.X + 2, e.At.Y - 4);
                case 2: return new GridPoint(e.At.X + 3, e.At.Y - 2);
                default: return new GridPoint(e.At.X - 3, e.At.Y - 2);
            }
        }

        /// <summary>도착할 칸: 마을·이전 구역에서 오면 아래 입구, 샛길로 오면 그 샛길 끝(가장자리 한 칸 안).</summary>
        public static GridPoint ArrivalCell(HabitatSpec zone, ZoneExitKind cameBy)
        {
            if (cameBy == ZoneExitKind.Side && zone.Exits != null)
                foreach (var e in zone.Exits)
                    if (e.Kind == ZoneExitKind.Side) return new GridPoint(e.Side == 3 ? e.At.X - 2 : e.At.X + 2, e.At.Y);
            // 뒤 구역에서 돌아오면 그 구역으로 가는 위쪽 길 끝에 선다(왔던 길로 돌아온 자리).
            if (cameBy == ZoneExitKind.Back && zone.Exits != null)
                foreach (var e in zone.Exits)
                    if (e.Kind == ZoneExitKind.Next) return new GridPoint(e.At.X, e.At.Y - 2);
            return zone.Entrance;
        }
    }
}
