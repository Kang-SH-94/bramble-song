// 역할: 새 지역 넷(바람 언덕 풍차밭·눈 덮인 송신탑 고원·노을 해안 등대·별빛 천문대 숲)의 구역 셋 땅 모양, 나가는 길, 상징 건물(풍차·송신탑·등대·천문대) 자리, 물때 길.
// 붙이는 곳: 없음 (엔진 없는 규칙 코드). 아직 HabitatId에 새 지역이 없어서 게임에 연결하지 않았다(기능 스위치 Enabled = false).
//       연결할 때는 HabitatId에 지역을 더하고 ZoneRules.BuildMap이 새 지역이면 이 Build를 부르게 한다.
// 왜: 지금 네 지역(빈터·개울·섬·굴 방)과 다른 걷는 맛을 주려고 지역마다 땅 모양 규칙을 새로 둔다.
//     같은 씨앗이면 늘 같은 모양(길을 외울 수 있게, 버그 재현용). 길 잇기·출구·못 닿는 땅 메우기는 ZoneRules의 것을 그대로 쓴다.
using System;
using System.Collections.Generic;
using Unity.Scripting.LifecycleManagement;

namespace BrambleSong.Logic
{
    /// <summary>새 지역. 열림 레벨 순서(Lv9·11·13·15). 저장에 들어갈 수 있어 숫자를 직접 적고 끝에만 더한다.</summary>
    public enum NewRegion { Windmill = 0, Antenna = 1, Coast = 2, Observatory = 3 }

    /// <summary>구역의 상징 건물·자리. 화면이 그림을 놓고, 지역 놀이(바람 방향·송신탑 켜기·별자리 가락)가 이 자리를 쓴다.</summary>
    public enum RegionLandmark { Windmill = 0, Tower = 1, Lighthouse = 2, Observatory = 3, StarStone = 4, TidePool = 5 }

    /// <summary>2구역 → 3구역 길을 막는 것. 그 속성 동료가 연다(기획서 "속성과 지역" 5번).</summary>
    public enum RegionLock { Dune = 0, DeadTower = 1, Tide = 2, Darkness = 3 }

    public struct LandmarkSpot
    {
        public RegionLandmark Kind;
        /// <summary>건물 밑동 왼쪽 아래 칸. 건물은 2×2칸을 막는다(LandmarkCells).</summary>
        public GridPoint At;
    }

    public sealed class RegionZone
    {
        public NewRegion Region;
        public int Zone;
        public ZoneMap Map;
        public List<ZoneExit> Exits;
        public readonly List<LandmarkSpot> Landmarks = new List<LandmarkSpot>();
        /// <summary>물때 길(노을 해안): 썰물엔 걸어 건너고 밀물엔 물에 잠기는 칸. 지도에는 길(Path)로 들어 있다.</summary>
        public readonly List<GridPoint> TideCells = new List<GridPoint>();
        /// <summary>바람 언덕: 이 구역에 부는 바람 쪽(-1 왼쪽, +1 오른쪽). 바람 쪽으로 연주가 더 멀리 닿는다.</summary>
        public int WindDir;
        /// <summary>3구역 길을 막는 것(2구역에만 의미가 있다).</summary>
        public RegionLock NextLock;
    }

    public static class RegionZoneRules
    {
        /// <summary>기능 스위치: 새 지역을 지도·서식지에 보일지. 아직 HabitatId·그림·라비가 없어 꺼 둔다.</summary>
        public const bool Enabled = false;

        public const int Count = (int)NewRegion.Observatory + 1;

        /// <summary>
        /// 기능 스위치(작업 규칙 9번): 풍차밭·송신탑 고원·노을 해안을 사용자가 확정한 시안 배치(RegionFixedLayouts)로 만든다(12-23 확정).
        /// 끄면 예전처럼 씨앗으로 만든 배치. 별빛 숲은 늘 만든 배치다.
        /// </summary>
        public const bool UseFixedLayouts = true;

        /// <summary>지역이 열리는 목동 레벨. ShepherdLevelRules.RegionLevels의 뒤 넷과 같아야 한다(테스트).</summary>
        public static int UnlockLevel(NewRegion r)
        {
            return 9 + 2 * (int)r;
        }

        public static LabiElement ElementOf(NewRegion r)
        {
            switch (r)
            {
                case NewRegion.Antenna: return LabiElement.Electric;
                case NewRegion.Coast: return LabiElement.Sea;
                case NewRegion.Observatory: return LabiElement.Star;
                default: return LabiElement.Wind;
            }
        }

        public static ZoneShape ShapeOf(NewRegion r)
        {
            switch (r)
            {
                case NewRegion.Antenna: return ZoneShape.Plateau;
                case NewRegion.Coast: return ZoneShape.Coast;
                case NewRegion.Observatory: return ZoneShape.StarGrove;
                default: return ZoneShape.Terraces;
            }
        }

        public static RegionLock LockOf(NewRegion r)
        {
            return (RegionLock)(int)r; // 두 enum의 숫자 순서를 같게 두었다(바람 모래 둔덕·꺼진 송신탑·밀물·어둠)
        }

        [NoAutoStaticsCleanup] // 바뀌지 않는 키 표
        private static readonly string[] Keys = { "windmill", "antenna", "coast", "observatory" };

        [NoAutoStaticsCleanup] // 키 글자 캐시: 한 번 만들면 바뀌지 않는다
        private static string[] nameKeys;

        [NoAutoStaticsCleanup] // 키 글자 캐시
        private static string[] zoneKeys;

        /// <summary>지역 이름 번역 키(region.&lt;지역&gt;.name).</summary>
        public static string NameKey(NewRegion r)
        {
            BuildKeys();
            return nameKeys[(int)r];
        }

        /// <summary>구역 이름 번역 키(region.&lt;지역&gt;.zone0~2).</summary>
        public static string ZoneNameKey(NewRegion r, int zone)
        {
            BuildKeys();
            return zoneKeys[(int)r * ZoneRules.ZonesPerHabitat + Math.Max(0, Math.Min(ZoneRules.ZonesPerHabitat - 1, zone))];
        }

        private static void BuildKeys()
        {
            if (nameKeys != null) return;
            var n = new string[Count];
            var z = new string[Count * ZoneRules.ZonesPerHabitat];
            for (int i = 0; i < Count; i++)
            {
                n[i] = "region." + Keys[i] + ".name";
                for (int k = 0; k < ZoneRules.ZonesPerHabitat; k++) z[i * ZoneRules.ZonesPerHabitat + k] = "region." + Keys[i] + ".zone" + k;
            }
            zoneKeys = z;
            nameKeys = n;
        }

        /// <summary>상징 건물이 막는 칸(2×2).</summary>
        public static GridPoint[] LandmarkCells(LandmarkSpot l)
        {
            return new[] { l.At, new GridPoint(l.At.X + 1, l.At.Y), new GridPoint(l.At.X, l.At.Y + 1), new GridPoint(l.At.X + 1, l.At.Y + 1) };
        }

        /// <summary>
        /// 상징 건물 그림이 덮는 칸 = 지나갈 수 없는 칸(구운 바닥에 건물을 그리는 별빛 숲). 천문대는 그림이 크다(약 5.6×5.9칸,
        /// 기준 칸 오른쪽 경계가 가운데): 왼쪽 2칸·오른쪽 3칸·위로 5줄을 막는다. 마당 작은 망원경도 왼쪽 끝 칸 안이다.
        /// 바닥에 그린 건물은 캐릭터보다 늘 아래에 그려져, 그림 위를 걸으면 건물 위에 선 것처럼 보였다 → 그림 자리를 모두 막는다.
        /// 별돌은 2×2칸(LandmarkCells) 그대로.
        /// </summary>
        public static List<GridPoint> LandmarkBlockCells(LandmarkSpot l)
        {
            var cells = new List<GridPoint>();
            if (l.Kind != RegionLandmark.Observatory) { cells.AddRange(LandmarkCells(l)); return cells; }
            for (int dx = -ObservatoryLeft; dx <= ObservatoryRight; dx++)
                for (int dy = 0; dy < ObservatoryRows; dy++) cells.Add(new GridPoint(l.At.X + dx, l.At.Y + dy));
            return cells;
        }
        /// <summary>천문대 그림이 덮는 칸 수(기준 칸에서 왼쪽·오른쪽·위로 몇 줄). 그림 도구 h2_scene.py의 천문대 크기(1.5배)와 맞춘다.</summary>
        public const int ObservatoryLeft = 2, ObservatoryRight = 3, ObservatoryRows = 5;

        // ---------- 땅 만들기 ----------

        /// <summary>새 지역 구역 하나의 땅 지도·출구·상징 자리. 같은 지역·구역이면 늘 같다.</summary>
        public static RegionZone Build(NewRegion region, int zone)
        {
            return Build(region, zone, ZoneRules.ZonesPerHabitat);
        }

        /// <summary>
        /// 구역 수를 정해 만든다. 별빛 숲(특수 맵)은 두 구역이라 2구역 위 길이 없다(StarGroveRules).
        /// 위 길 잠금은 세 구역 지역의 2구역에만 둔다.
        /// </summary>
        public static RegionZone Build(NewRegion region, int zone, int zoneCount)
        {
            if (UseFixedLayouts && zoneCount == ZoneRules.ZonesPerHabitat)
            {
                var f = RegionFixedLayouts.Find(region, zone);
                if (f != null) return BuildFixed(f, zoneCount);
            }
            var map = new ZoneMap { Shape = ShapeOf(region) };
            var rng = new SeededRandom(EncounterRules.Mix(9001 + (int)region * 7919 + zone * 104729));
            var rz = new RegionZone { Region = region, Zone = zone, Map = map, NextLock = LockOf(region) };
            int W = ZoneMap.W, H = ZoneMap.H;
            for (int x = 0; x < W; x++)
                for (int y = 0; y < H; y++)
                    map.Cells[x, y] = ZoneTerrain.Wall;

            const int pathWidth = 2;
            switch (map.Shape)
            {
                case ZoneShape.Terraces: BuildTerraces(map, rng, pathWidth); rz.WindDir = rng.NextDouble() < 0.5 ? -1 : 1; break;
                case ZoneShape.Plateau: BuildPlateau(map, rng, pathWidth); break;
                case ZoneShape.Coast: BuildCoast(map, rng, pathWidth, rz.TideCells, zone); break;
                default: BuildStarGrove(map, rng, pathWidth, zone); break;
            }

            // 출구: ZoneRules.BuildMap과 같은 규칙(1구역 아래 = 마을, 2·3구역 아래 = 앞 구역, 위 = 다음 구역, 2구역의 위 길은 잠김).
            // 새 지역은 이웃 지역과 잇는 샛길이 없다(지도에서 떨어진 먼 곳).
            var exits = new List<ZoneExit>();
            var low = ZoneRules.Extreme(map.Rooms, r => -r.Y);
            exits.Add(zone == 0
                ? new ZoneExit { Kind = ZoneExitKind.Village, At = new GridPoint(low.X, 0), Side = 0, ToZone = -1 }
                : new ZoneExit { Kind = ZoneExitKind.Back, At = new GridPoint(low.X, 0), Side = 0, ToZone = zone - 1 });
            if (zone < zoneCount - 1)
            {
                var high = ZoneRules.Extreme(map.Rooms, r => r.Y);
                exits.Add(new ZoneExit
                {
                    Kind = ZoneExitKind.Next, At = new GridPoint(high.X, H - 1), Side = 1, ToZone = zone + 1,
                    Locked = zoneCount == ZoneRules.ZonesPerHabitat && zone == zoneCount - 2,
                });
            }
            foreach (var e in exits) ZoneRules.ExitPath(map, e, pathWidth);
            ZoneRules.CloseUnreachable(map, exits[0]);
            rz.Exits = exits;
            // 물때 칸이 메워졌으면(닿지 않는 곳) 목록에서 뺀다.
            rz.TideCells.RemoveAll(p => map.At(p.X, p.Y) != ZoneTerrain.Path);
            PlaceLandmarks(rz, rng);
            return rz;
        }

        /// <summary>
        /// 확정 배치 표(RegionFixedLayouts)로 구역을 만든다. 칸 글자를 땅으로 옮기고, 맨 아래·맨 위 줄에서 걸을 수 있는 칸 무리의 가운데를 출구로 삼는다.
        /// 배치는 그림과 한 벌이라 길을 새로 파지 않는다(파면 구운 바닥 그림과 어긋난다).
        /// </summary>
        private static RegionZone BuildFixed(RegionFixedLayouts.FixedZone f, int zoneCount)
        {
            var map = new ZoneMap { Shape = ShapeOf(f.Region) };
            var rz = new RegionZone { Region = f.Region, Zone = f.Zone, Map = map, NextLock = LockOf(f.Region) };
            int W = ZoneMap.W, H = ZoneMap.H;
            for (int r = 0; r < H; r++)
            {
                string row = f.Rows[r]; int y = H - 1 - r;   // 표의 맨 윗줄이 맨 위 칸
                for (int x = 0; x < W; x++)
                {
                    char c = row[x];
                    map.Cells[x, y] = c == '.' ? ZoneTerrain.Open : c == '=' || c == 't' ? ZoneTerrain.Path : c == '~' ? ZoneTerrain.Water : ZoneTerrain.Wall;
                    if (c == 't') rz.TideCells.Add(new GridPoint(x, y));
                }
            }
            var exits = new List<ZoneExit>();
            int lowX = EdgeRunCenter(map, 0);
            exits.Add(f.Zone == 0
                ? new ZoneExit { Kind = ZoneExitKind.Village, At = new GridPoint(lowX, 0), Side = 0, ToZone = -1 }
                : new ZoneExit { Kind = ZoneExitKind.Back, At = new GridPoint(lowX, 0), Side = 0, ToZone = f.Zone - 1 });
            if (f.Zone < zoneCount - 1)
                exits.Add(new ZoneExit
                {
                    Kind = ZoneExitKind.Next, At = new GridPoint(EdgeRunCenter(map, H - 1), H - 1), Side = 1, ToZone = f.Zone + 1,
                    Locked = f.Zone == zoneCount - 2,
                });
            rz.Exits = exits;
            // 나무·바위 무더기에 둘러싸여 못 가는 작은 풀밭 조각은 막힘으로(그 안에 덤불·재료가 생기면 못 줍는다)
            ZoneRules.CloseUnreachable(map, exits[0]);
            rz.TideCells.RemoveAll(p => map.At(p.X, p.Y) != ZoneTerrain.Path);
            rz.Landmarks.AddRange(f.Landmarks);
            if (map.Shape == ZoneShape.Terraces)
                rz.WindDir = new SeededRandom(EncounterRules.Mix(9001 + (int)f.Region * 7919 + f.Zone * 104729)).NextDouble() < 0.5 ? -1 : 1;
            return rz;
        }

        /// <summary>그 줄(맨 아래 또는 맨 위)에서 가장 넓은 걸을 수 있는 칸 무리의 가운데 x. 없으면 가운데.</summary>
        public static int EdgeRunCenter(ZoneMap map, int y)
        {
            int best = -1, bestLen = 0, start = -1;
            for (int x = 0; x <= ZoneMap.W; x++)
            {
                bool w = x < ZoneMap.W && map.Walkable(x, y);
                if (w && start < 0) start = x;
                if (!w && start >= 0)
                {
                    if (x - start > bestLen) { bestLen = x - start; best = (start + x - 1) / 2; }
                    start = -1;
                }
            }
            return best >= 0 ? best : ZoneMap.W / 2;
        }

        /// <summary>바람 언덕: 세 줄 언덕 띠(아래·가운데·위)에 넓고 낮은 풀밭 2~3개씩. 띠 사이 비탈(벽)은 비탈길로만 넘는다.</summary>
        private static void BuildTerraces(ZoneMap map, SeededRandom rng, int width)
        {
            int[] bandY = { 8, 18, 27 };
            for (int b = 0; b < bandY.Length; b++)
            {
                int n = b == 1 ? 3 : 2;
                float cw = (ZoneMap.W - 10) / (float)n;
                for (int k = 0; k < n; k++)
                {
                    int rx = 7 + (int)(rng.NextDouble() * 3), ry = 3;
                    int x = (int)Math.Round(5 + cw * (k + 0.5f) + (rng.NextDouble() - 0.5) * cw * 0.3);
                    int y = bandY[b] + (int)Math.Round((rng.NextDouble() - 0.5) * 2);
                    x = ZoneRules.Clamp(x, 3 + rx, ZoneMap.W - 4 - rx);
                    map.Rooms.Add(new ZoneRoom { X = x, Y = y, Rx = rx, Ry = ry });
                }
            }
            foreach (var r in map.Rooms) ZoneRules.StampRoom(map, r);
            foreach (var e in ZoneRules.Connections(map.Rooms, rng)) ZoneRules.Corridor(map, map.Rooms[e.Key], map.Rooms[e.Value], width, rng);
        }

        /// <summary>송신탑 고원: 가운데 큰 눈밭 하나 + 아래·위 작은 눈밭, 눈밭 안에 바위 무더기(지나갈 수 없음)를 흩어 둔다.</summary>
        private static void BuildPlateau(ZoneMap map, SeededRandom rng, int width)
        {
            map.Rooms.Add(new ZoneRoom { X = 32, Y = 18, Rx = 21 + (int)(rng.NextDouble() * 3), Ry = 9 });
            map.Rooms.Add(new ZoneRoom { X = 20 + (int)(rng.NextDouble() * 24), Y = 5, Rx = 5, Ry = 2 });
            map.Rooms.Add(new ZoneRoom { X = 20 + (int)(rng.NextDouble() * 24), Y = 30, Rx = 5, Ry = 2 });
            foreach (var r in map.Rooms) ZoneRules.StampRoom(map, r);
            foreach (var e in ZoneRules.Connections(map.Rooms, rng)) ZoneRules.Corridor(map, map.Rooms[e.Key], map.Rooms[e.Value], width, rng);
            // 바위 무더기: 큰 눈밭 안에 7개. 가운데 세로 줄(아래·위 길이 지나가는 곳) 둘레 4칸은 비워 길이 막히지 않게 한다.
            var big = map.Rooms[0];
            int placed = 0, tries = 0;
            while (placed < 7 && tries++ < 200)
            {
                int cx = big.X - big.Rx + 3 + (int)(rng.NextDouble() * (big.Rx * 2 - 5));
                int cy = big.Y - big.Ry + 2 + (int)(rng.NextDouble() * (big.Ry * 2 - 3));
                if (Math.Abs(cx - map.Rooms[1].X) < 5 || Math.Abs(cx - map.Rooms[2].X) < 5 || Math.Abs(cx - big.X) < 4) continue;
                int rad = 1 + (int)(rng.NextDouble() * 2);
                for (int x = cx - rad; x <= cx + rad; x++)
                    for (int y = cy - rad; y <= cy + rad; y++)
                        if ((x - cx) * (x - cx) + (y - cy) * (y - cy) <= rad * rad + 1 && map.At(x, y) == ZoneTerrain.Open)
                            ZoneRules.SetInside(map, x, y, ZoneTerrain.Wall);
                placed++;
            }
        }

        /// <summary>
        /// 노을 해안: 오른쪽 약 40%는 바다(굽은 해안선), 왼쪽 뭍에 모래밭 셋을 세로로 둔다. 가운데쯤 바다 물목이 뭍을 파고들고,
        /// 그 위를 건너는 물때 길(썰물에만 걸음)이 있다. 물때 길이 잠겨도 돌아가는 길이 따로 있다(고리 길).
        /// </summary>
        private static void BuildCoast(ZoneMap map, SeededRandom rng, int width, List<GridPoint> tide, int zone)
        {
            double phase = rng.NextDouble() * Math.PI * 2;
            for (int y = 2; y < ZoneMap.H - 2; y++)
            {
                int coastX = (int)Math.Round(ZoneMap.W * 0.6 + Math.Sin(y * 0.22 + phase) * 3);
                for (int x = coastX; x < ZoneMap.W - 2; x++) map.Cells[x, y] = ZoneTerrain.Water;
            }
            // 모래밭: 왼쪽 줄 셋 + 해안 쪽 둘(바다를 보는 곶).
            int[] ys = { 7, 18, 29 };
            foreach (int y0 in ys)
            {
                int rx = 6 + (int)(rng.NextDouble() * 3);
                map.Rooms.Add(new ZoneRoom { X = 12 + (int)(rng.NextDouble() * 4), Y = y0, Rx = rx, Ry = 3 });
            }
            map.Rooms.Add(new ZoneRoom { X = 30 + (int)(rng.NextDouble() * 3), Y = 11, Rx = 5, Ry = 3 });
            map.Rooms.Add(new ZoneRoom { X = 30 + (int)(rng.NextDouble() * 3), Y = 25, Rx = 5, Ry = 3 });
            // 3구역(등대 곶)은 위쪽 곶을 넓혀 바닷가에 등대가 설 자리를 둔다.
            if (zone == 2) map.Rooms.Add(new ZoneRoom { X = 33, Y = 27, Rx = 6, Ry = 4 });
            foreach (var r in map.Rooms) ZoneRules.StampRoom(map, r);
            // 길: 왼쪽 줄 위아래, 곶 둘을 각자 가까운 왼쪽 모래밭과, 그리고 곶끼리 물때 길로.
            ZoneRules.Corridor(map, map.Rooms[0], map.Rooms[1], width, rng);
            ZoneRules.Corridor(map, map.Rooms[1], map.Rooms[2], width, rng);
            ZoneRules.Corridor(map, map.Rooms[0], map.Rooms[3], width, rng);
            ZoneRules.Corridor(map, map.Rooms[2], map.Rooms[4], width, rng);
            if (map.Rooms.Count > 5) ZoneRules.Corridor(map, map.Rooms[4], map.Rooms[5], width, rng);
            // 물목: 해안에서 왼쪽으로 곶 사이를 파고드는 바다(폭 3). 곶 둘 사이를 가르고, 물때 길이 그 위를 세로로 건넌다.
            int inletY = 17 + (int)(rng.NextDouble() * 2);
            for (int x = 24; x < ZoneMap.W - 2; x++)
                for (int y = inletY; y < inletY + 3; y++)
                    ZoneRules.SetInside(map, x, y, ZoneTerrain.Water);
            // 왼쪽 줄 세로 길이 물목에 잘리지 않게 물목은 x 24부터만 판다(왼쪽 모래밭 길은 x 20 안쪽).
            int tx = (map.Rooms[3].X + map.Rooms[4].X) / 2;
            for (int y = map.Rooms[3].Y; y <= map.Rooms[4].Y; y++)
                for (int dx = 0; dx < width; dx++)
                {
                    bool overWater = map.At(tx + dx, y) == ZoneTerrain.Water;
                    ZoneRules.SetInside(map, tx + dx, y, ZoneTerrain.Path);
                    if (overWater) tide.Add(new GridPoint(tx + dx, y));
                }
        }

        /// <summary>별빛 천문대 숲: 가운데 큰 마당(2구역은 천문대가 서는 더 큰 마당), 둘레에 작은 빈터 여섯이 고리로 이어지고 바퀴살 길 둘이 마당과 잇는다.</summary>
        private static void BuildStarGrove(ZoneMap map, SeededRandom rng, int width, int zone)
        {
            int cx = 32, cy = 18;
            map.Rooms.Add(new ZoneRoom { X = cx, Y = cy, Rx = zone == 1 ? 9 : 7, Ry = zone == 1 ? 6 : 4 });
            int ring = 6;
            double start = rng.NextDouble() * Math.PI * 2 / ring;
            for (int i = 0; i < ring; i++)
            {
                double a = start + i * Math.PI * 2 / ring + (rng.NextDouble() - 0.5) * 0.3;
                int x = (int)Math.Round(cx + Math.Cos(a) * 22), y = (int)Math.Round(cy + Math.Sin(a) * 11);
                int rx = 4 + (int)(rng.NextDouble() * 2), ry = 2 + (int)(rng.NextDouble() * 2);
                x = ZoneRules.Clamp(x, 3 + rx, ZoneMap.W - 4 - rx);
                y = ZoneRules.Clamp(y, 3 + ry, ZoneMap.H - 4 - ry);
                map.Rooms.Add(new ZoneRoom { X = x, Y = y, Rx = rx, Ry = ry });
            }
            foreach (var r in map.Rooms) ZoneRules.StampRoom(map, r);
            for (int i = 0; i < ring; i++) ZoneRules.Corridor(map, map.Rooms[1 + i], map.Rooms[1 + (i + 1) % ring], width, rng);
            // 바퀴살 둘: 가장 아래·가장 위 빈터와 마당을 잇는다.
            int lowI = 1, highI = 1;
            for (int i = 1; i <= ring; i++)
            {
                if (map.Rooms[i].Y < map.Rooms[lowI].Y) lowI = i;
                if (map.Rooms[i].Y > map.Rooms[highI].Y) highI = i;
            }
            ZoneRules.Corridor(map, map.Rooms[0], map.Rooms[lowI], width, rng);
            ZoneRules.Corridor(map, map.Rooms[0], map.Rooms[highI], width, rng);
        }

        // ---------- 상징 자리 ----------

        private static void PlaceLandmarks(RegionZone rz, SeededRandom rng)
        {
            var map = rz.Map;
            switch (rz.Region)
            {
                case NewRegion.Windmill:
                    // 풍차: 1구역 1개, 2구역(풍차 언덕) 3개, 3구역 2개. 언덕 띠의 풀밭 위쪽 가장자리에 선다.
                    AddLandmarks(rz, RegionLandmark.Windmill, rz.Zone == 1 ? 3 : rz.Zone == 0 ? 1 : 2, rng);
                    break;
                case NewRegion.Antenna:
                    // 송신탑: 구역마다 2개(꺼진 탑을 연주로 켠다). 3구역(번개 능선)은 3개.
                    AddLandmarks(rz, RegionLandmark.Tower, rz.Zone == 2 ? 3 : 2, rng);
                    break;
                case NewRegion.Coast:
                    // 3구역(등대 곶)에 등대 하나, 나머지는 물웅덩이 둘.
                    if (rz.Zone == 2)
                    {
                        // 등대는 넓힌 위쪽 곶(마지막 방) 안 가장 가까운 빈 자리에. 없으면 바다 가까운 아무 빈 자리.
                        AddNear(rz, RegionLandmark.Lighthouse, map.Rooms[map.Rooms.Count - 1]);
                        if (rz.Landmarks.Count == 0) AddLandmarks(rz, RegionLandmark.Lighthouse, 1, rng);
                    }
                    AddLandmarks(rz, RegionLandmark.TidePool, 2, rng);
                    break;
                default:
                    // 2구역(천문대 마당)에 천문대, 모든 구역 둘레 빈터에 별자리 돌 넷.
                    if (rz.Zone == 1)
                    {
                        // 마당 가운데가 바퀴살 길에 걸리면 마당 안의 가장 가까운 빈 자리로.
                        if (Clear(rz, map.Rooms[0].X - 1, map.Rooms[0].Y + 1)) AddAt(rz, RegionLandmark.Observatory, map.Rooms[0].X - 1, map.Rooms[0].Y + 1);
                        else AddNear(rz, RegionLandmark.Observatory, map.Rooms[0]);
                    }
                    AddLandmarks(rz, RegionLandmark.StarStone, 4, rng);
                    break;
            }
        }

        private static void AddLandmarks(RegionZone rz, RegionLandmark kind, int count, SeededRandom rng)
        {
            // 후보: 2×2 건물 둘레 한 칸까지 모두 트인 땅(길 아님)이고, 출구·다른 건물에서 멀리. 해안의 물웅덩이·등대는 바다 가까운 곳부터.
            var cands = new List<GridPoint>();
            for (int x = 3; x < ZoneMap.W - 4; x++)
                for (int y = 3; y < ZoneMap.H - 4; y++)
                    if (Clear(rz, x, y)) cands.Add(new GridPoint(x, y));
            for (int n = 0; n < count && cands.Count > 0; n++)
            {
                GridPoint best = cands[0];
                double bestScore = double.MinValue;
                foreach (var c in cands)
                {
                    if (!Clear(rz, c.X, c.Y)) continue;
                    double score = MinDistToTaken(rz, c);
                    if (kind == RegionLandmark.Lighthouse || kind == RegionLandmark.TidePool) score -= DistToWater(rz.Map, c) * 3;
                    if (kind == RegionLandmark.Lighthouse) score += c.X * 2; // 등대는 바다 쪽 곶 끝(오른쪽)에 선다
                    if (kind == RegionLandmark.Windmill) score += c.Y % 9 * 0.1; // 띠 위쪽 가장자리 쪽을 조금 더
                    score += rng.NextDouble() * 0.5;
                    if (score > bestScore) { bestScore = score; best = c; }
                }
                if (bestScore == double.MinValue) break;
                AddAt(rz, kind, best.X, best.Y);
            }
        }

        private static void AddNear(RegionZone rz, RegionLandmark kind, ZoneRoom room)
        {
            for (int r = 1; r <= Math.Max(room.Rx, room.Ry); r++)
                for (int dx = -r; dx <= r; dx++)
                    for (int dy = -r; dy <= r; dy++)
                        if (Clear(rz, room.X + dx, room.Y + dy)) { AddAt(rz, kind, room.X + dx, room.Y + dy); return; }
        }

        private static void AddAt(RegionZone rz, RegionLandmark kind, int x, int y)
        {
            rz.Landmarks.Add(new LandmarkSpot { Kind = kind, At = new GridPoint(x, y) });
        }

        private static bool Clear(RegionZone rz, int x, int y)
        {
            // 건물 밑동 2×2는 트인 땅(길 위에 세우지 않음), 둘레 한 칸은 걸을 수 있는 땅(길이 곁을 지나가도 된다: 돌아갈 수 있게).
            for (int dx = -1; dx <= 2; dx++)
                for (int dy = -1; dy <= 2; dy++)
                {
                    bool foot = dx >= 0 && dx <= 1 && dy >= 0 && dy <= 1;
                    var t = rz.Map.At(x + dx, y + dy);
                    if (foot ? t != ZoneTerrain.Open : !rz.Map.Walkable(x + dx, y + dy)) return false;
                }
            foreach (var e in rz.Exits)
                if (Math.Abs(e.At.X - x) + Math.Abs(e.At.Y - y) < 8) return false;
            foreach (var l in rz.Landmarks)
                if (Math.Abs(l.At.X - x) < 4 && Math.Abs(l.At.Y - y) < 4) return false;
            return true;
        }

        private static double MinDistToTaken(RegionZone rz, GridPoint c)
        {
            double best = 40;
            foreach (var l in rz.Landmarks)
                best = Math.Min(best, Math.Sqrt((l.At.X - c.X) * (l.At.X - c.X) + (l.At.Y - c.Y) * (l.At.Y - c.Y)));
            return best;
        }

        private static double DistToWater(ZoneMap map, GridPoint c)
        {
            for (int r = 1; r < 20; r++)
                for (int dx = -r; dx <= r; dx++)
                    for (int dy = -r; dy <= r; dy++)
                        if (map.At(c.X + dx, c.Y + dy) == ZoneTerrain.Water) return r;
            return 20;
        }
    }
}
