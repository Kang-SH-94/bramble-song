// 역할: 지역(구역)마다 알아낸 것(가 봤는지, 걸어 본 칸, 만난 라비)을 저장하고 읽는 규칙(엔진 없는 계산).
// 붙이는 곳: 없음. HabitatController가 걸을 때·라비가 나올 때 적고, 지도(RegionMapPanel)가 읽는다.
// 왜: 지도에서 한 번 가 본 지역으로 바로 가고, 지역별로 알아낸 정보와 걸어 본 곳만 그린 미니맵을 보여 준다(사용자 요청).
//     포켓몬 레전드 아르세우스(가 본 곳만 날아가기), 몬스터헌터 월드(지역 지도에 찾은 채집 자리 표시) 참고.
using System;
using System.Collections.Generic;

namespace BrambleSong.Logic
{
    /// <summary>지역 하나의 기억. 저장 파일(SaveData.ZoneMemories)에 들어간다.</summary>
    [Serializable]
    public sealed class ZoneMemory
    {
        /// <summary>서식지 숫자 × 10 + 구역 번호(ZoneMemoryRules.Key).</summary>
        public int Key;
        /// <summary>한 번이라도 들어가 봤는지. 가 본 지역만 지도에서 바로 간다.</summary>
        public bool Visited;
        /// <summary>
        /// 걸어 본 칸(64×36 = 2304칸)을 32칸씩 묶은 비트 72개. 문자열로 바꾸지 않고 숫자 목록으로 둬서
        /// 걸을 때 고치기 쉽고(매 프레임 새 문자열을 만들지 않음), JsonUtility가 그대로 저장한다.
        /// </summary>
        public List<int> Explored = new List<int>();
        /// <summary>이 지역에서 만난 라비 종 Id(숨은 라비가 나와 달래기를 시작한 종).</summary>
        public List<string> Met = new List<string>();
        /// <summary>이 지역에서 흔적을 읽은(아직 못 만난) 라비. 그 시간대에 더 잘 나오고 지도에 표시된다(TraceRestRules). 옛 저장은 null.</summary>
        public List<string> Traced = new List<string>();
    }

    public static class ZoneMemoryRules
    {
        /// <summary>기능 스위치(작업 규칙 9번): 끄면 걸어 본 칸·만난 라비를 적지 않는다(지도는 빈 미니맵).</summary>
        public static readonly bool Enabled = true;

        public const int Width = HabitatCatalog.Width;
        public const int Height = HabitatCatalog.Height;
        public const int Words = (Width * Height + 31) / 32;

        /// <summary>
        /// 걸으며 밝혀지는 둘레(칸). 화면 한가운데 목동 둘레가 대략 보이는 만큼만 밝힌다.
        /// 가로가 더 넓은 타원(세로는 ExploreRadiusY): 화면이 가로로 길어서.
        /// </summary>
        public const int ExploreRadiusX = 7;
        public const int ExploreRadiusY = 5;

        public static int Key(HabitatId h, int zone) { return (int)h * 10 + zone; }

        /// <summary>지역 기억을 찾는다. create면 없을 때 새로 만든다(아니면 null).</summary>
        public static ZoneMemory Find(SaveData save, HabitatId h, int zone, bool create)
        {
            if (save == null) return null;
            if (save.ZoneMemories == null) save.ZoneMemories = new List<ZoneMemory>();
            int key = Key(h, zone);
            for (int i = 0; i < save.ZoneMemories.Count; i++)
                if (save.ZoneMemories[i] != null && save.ZoneMemories[i].Key == key) return save.ZoneMemories[i];
            if (!create) return null;
            var m = new ZoneMemory { Key = key };
            save.ZoneMemories.Add(m);
            return m;
        }

        public static bool IsVisited(SaveData save, HabitatId h, int zone)
        {
            var m = Find(save, h, zone, false);
            return m != null && m.Visited;
        }

        public static void MarkVisited(SaveData save, HabitatId h, int zone)
        {
            Find(save, h, zone, true).Visited = true;
        }

        public static bool IsExplored(ZoneMemory m, int x, int y)
        {
            if (m == null || m.Explored == null || x < 0 || y < 0 || x >= Width || y >= Height) return false;
            int i = y * Width + x;
            int w = i >> 5;
            return w < m.Explored.Count && (m.Explored[w] & (1 << (i & 31))) != 0;
        }

        /// <summary>
        /// (cx, cy) 둘레 타원 안 칸을 걸어 본 칸으로 적는다. 새로 밝힌 칸이 있으면 true(지도 그림을 다시 만들 때 쓴다).
        /// 목동이 새 칸으로 옮길 때만 부른다(같은 칸에 서 있는 동안은 부르지 않는다).
        /// </summary>
        public static bool Explore(ZoneMemory m, int cx, int cy)
        {
            if (m == null || !Enabled) return false;
            if (m.Explored == null) m.Explored = new List<int>();
            while (m.Explored.Count < Words) m.Explored.Add(0);
            bool changed = false;
            int rx = ExploreRadiusX, ry = ExploreRadiusY;
            for (int dy = -ry; dy <= ry; dy++)
            {
                int y = cy + dy;
                if (y < 0 || y >= Height) continue;
                for (int dx = -rx; dx <= rx; dx++)
                {
                    int x = cx + dx;
                    if (x < 0 || x >= Width) continue;
                    // 타원 안인지: (dx/rx)² + (dy/ry)² ≤ 1 을 나눗셈 없이(정수) 잰다.
                    if (dx * dx * ry * ry + dy * dy * rx * rx > rx * rx * ry * ry) continue;
                    int i = y * Width + x;
                    int w = i >> 5, bit = 1 << (i & 31);
                    if ((m.Explored[w] & bit) != 0) continue;
                    m.Explored[w] |= bit;
                    changed = true;
                }
            }
            return changed;
        }

        /// <summary>이 지역에서 라비를 만났다고 적는다. 처음 적으면 true.</summary>
        public static bool RecordMet(SaveData save, HabitatId h, int zone, string speciesId)
        {
            if (!Enabled || string.IsNullOrEmpty(speciesId)) return false;
            var m = Find(save, h, zone, true);
            if (m.Met == null) m.Met = new List<string>();
            // 만났으면 흔적 표시는 할 일을 다 했다(지도에서 "흔적" 칸이 "만남"으로 바뀐다).
            if (m.Traced != null) m.Traced.Remove(speciesId);
            if (m.Met.Contains(speciesId)) return false;
            m.Met.Add(speciesId);
            return true;
        }

        public static bool HasMet(SaveData save, HabitatId h, int zone, string speciesId)
        {
            var m = Find(save, h, zone, false);
            return m != null && m.Met != null && m.Met.Contains(speciesId);
        }

        /// <summary>
        /// 이 지역에 나올 수 있는 라비(사나운 라비 빼고). 흔한 라비가 먼저, 같은 별이면 Id 순.
        /// 드문 라비는 2구역부터, 전설은 3구역에서만(EncounterRules.MinZoneOf)이라 지역마다 칸 수가 다르다.
        /// </summary>
        public static List<MonsterSpec> SpeciesOf(HabitatId h, int zone)
        {
            var list = new List<MonsterSpec>();
            foreach (var s in MonsterCatalog.All.Values)
            {
                if (s.IsFierce || Array.IndexOf(s.Habitats, h) < 0) continue;
                if (EncounterRules.MinZoneOf(s) > zone) continue;
                list.Add(s);
            }
            list.Sort((a, b) => a.Grade != b.Grade ? a.Grade.CompareTo(b.Grade) : string.CompareOrdinal(a.Id, b.Id));
            return list;
        }

        /// <summary>이 지역에서 만난 종 수(SpeciesOf 안에서만 센다).</summary>
        public static int MetCount(SaveData save, HabitatId h, int zone)
        {
            var m = Find(save, h, zone, false);
            if (m == null || m.Met == null) return 0;
            int n = 0;
            foreach (var s in SpeciesOf(h, zone)) if (m.Met.Contains(s.Id)) n++;
            return n;
        }

        /// <summary>
        /// 지도에 이름이 보이는 지역인지. 1구역은 늘 보인다(서식지가 열려 있으면 바로 갈 수 있다).
        /// 그 밖은 가 봤거나, 그곳으로 가는 길(막힌 길 포함)을 다른 지역에서 걸어서 본 적이 있어야 한다.
        /// 가 보기 전에는 이름도, 어떤 동료가 필요한지도 알 수 없다(사용자 결정).
        /// </summary>
        public static bool IsKnown(SaveData save, HabitatId h, int zone)
        {
            if (zone == 0 || IsVisited(save, h, zone)) return true;
            for (int hh = 0; hh < 4; hh++)
            {
                for (int z = 0; z < ZoneRules.ZonesPerHabitat; z++)
                {
                    var from = (HabitatId)hh;
                    if (from == h && z == zone) continue;
                    var m = Find(save, from, z, false);
                    if (m == null || !m.Visited) continue;
                    var spec = HabitatCatalog.Zone(from, z);
                    if (spec.Exits == null) continue;
                    foreach (var e in spec.Exits)
                    {
                        if (e.Kind == ZoneExitKind.Village || e.ToHabitat != h || e.ToZone != zone) continue;
                        if (SawExit(m, e)) return true;
                    }
                }
            }
            return false;
        }

        /// <summary>길 끝 칸 둘레(3칸 안)를 걸어서 봤는지.</summary>
        public static bool SawExit(ZoneMemory m, ZoneExit e)
        {
            for (int dy = -3; dy <= 3; dy++)
                for (int dx = -3; dx <= 3; dx++)
                    if (IsExplored(m, e.At.X + dx, e.At.Y + dy)) return true;
            return false;
        }

        /// <summary>지도에서 바로 갈 수 있는지: 서식지가 열려 있고, 1구역이거나 한 번 가 본 지역.</summary>
        public static bool CanFastTravel(SaveData save, HabitatId h, int zone)
        {
            if (!HabitatUnlockRules.IsOpen(save, h)) return false;
            return zone == 0 || IsVisited(save, h, zone);
        }

        /// <summary>
        /// 지역에 들어올 때 그 지역의 오늘 주운 기록을 지운다: 왔던 지역으로 돌아가도 처음 온 것처럼
        /// 덤불·막힌 자리·재료 자리·노래 자리가 다시 생긴다(사용자 결정). 다른 지역 기록은 그대로 둔다.
        /// 숨은 라비는 시간대가 바뀌어 방문 계획(EncounterRules.Plan 씨앗)이 새로 정해지므로 따로 할 일이 없다.
        /// </summary>
        public static void ResetZoneGathered(SaveData save, HabitatId h, int zone)
        {
            if (save == null || save.GatheredSpots == null || save.GatheredSpots.Count == 0) return;
            int baseKey = (int)h * 100;
            for (int i = save.GatheredSpots.Count - 1; i >= 0; i--)
            {
                int k = save.GatheredSpots[i] - baseKey;
                if (k < 0 || k >= 100) continue;
                if (ZoneOfSpotIndex(k) == zone) save.GatheredSpots.RemoveAt(i);
            }
        }

        /// <summary>오늘 주운 자리 번호(서식지 안 0~99)가 어느 구역 것인지. 모르는 번호면 -1.</summary>
        public static int ZoneOfSpotIndex(int k)
        {
            if (k >= IsletRules.BoxIndexBase) return k - IsletRules.BoxIndexBase;
            if (k >= ZoneGatherRules.OldSongSpotIndexBase) return k - ZoneGatherRules.OldSongSpotIndexBase;
            if (k >= ZoneGatherRules.NodeIndexBase) return (k - ZoneGatherRules.NodeIndexBase) / ZoneGatherRules.NodeStride;
            if (k >= GateRules.SpotIndexBase) return (k - GateRules.SpotIndexBase) / ZoneRules.GateStride;
            return k / ZoneRules.SpotStride;
        }
    }
}
