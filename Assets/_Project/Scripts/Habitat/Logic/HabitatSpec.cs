// 역할: 서식지 한 곳의 정해진 값(숨는 자리, 시간대별 위험도, 나오는 사나운 괴물).
// 붙이는 곳: 없음 (엔진 없는 규칙 코드). 자리 좌표는 서식지 화면 왼쪽 아래를 (0,0)으로 한 타일 단위다.
using System.Collections.Generic;
using Unity.Scripting.LifecycleManagement;

namespace BrambleSong.Logic
{
    public struct GridPoint
    {
        public int X;
        public int Y;

        public GridPoint(int x, int y)
        {
            X = x;
            Y = y;
        }
    }

    public sealed class HabitatSpec
    {
        public HabitatId Id;
        /// <summary>덤불(숨는 자리). 괴물이나 흔적이 이 자리 중 하나에 놓인다.</summary>
        public GridPoint[] Spots;
        /// <summary>시간대(아침, 낮, 저녁, 밤)마다 사나운 괴물이 나올 확률.</summary>
        public double[] DangerByTime;
        public string[] FierceIds;
        /// <summary>막힌 자리(동료 능력·힘이 있어야 여는 곳). 서식지마다 고정이라 외울 수 있다.</summary>
        public GateSpot[] Gates = new GateSpot[0];
        /// <summary>구역 번호(0~2). 구역이 아닌 옛 한 판(HabitatCatalog.Get)은 0이고 Map이 null이다.</summary>
        public int Zone;
        /// <summary>구역 땅 지도(트인 땅·벽·물·길). null이면 옛 한 판 배치(HabitatLayout의 가장자리 나무 띠).</summary>
        public ZoneMap Map;
        /// <summary>나가는 길(마을·다음 구역·샛길). 옛 한 판은 아래 가운데 출구 하나라 비어 있다.</summary>
        public ZoneExit[] Exits = new ZoneExit[0];
        /// <summary>마을에서 걸어 들어오는 칸. 길 닿는지 검사와 흔적·사건 자리 고르기의 기준.</summary>
        public GridPoint Entrance = HabitatCatalog.Entrance;
        /// <summary>오늘 주운 자리 기록(SaveData.GatheredSpots)에서 이 구역 덤불·막힌 자리 번호에 더하는 값. 구역끼리 겹치지 않게.</summary>
        public int SpotOffset;
        /// <summary>자리마다 숨는 곳 종류(Spots와 같은 순서). null이면 모두 덤불(옛 한 판).</summary>
        public SpotKind[] SpotKinds;
        /// <summary>자리 그림을 놓는 칸(물가는 물 위). null이면 Spots 그대로.</summary>
        public GridPoint[] SpotShow;

        /// <summary>지형 재료 자리(구역만). 하루 한 번 E로 줍는다.</summary>
        public GridPoint[] Nodes = new GridPoint[0];
        /// <summary>재료 자리 종류(Nodes와 같은 순서, 길이가 더 길 수 있다).</summary>
        public TerrainNode[] NodeKinds = new TerrainNode[0];
        /// <summary>상징 건물(별빛 숲의 천문대·별돌). 그림이 덮는 칸은 지나갈 수 없다(RegionZoneRules.LandmarkBlockCells). 없으면 빈 배열.</summary>
        public LandmarkSpot[] Landmarks = new LandmarkSpot[0];
        /// <summary>나무·장식을 두지 않고 비워 두는 자리(예전 확성기 자리, ZoneGatherRules.Place). HasClearSpot이 false면 없다.</summary>
        public GridPoint ClearSpot;
        public bool HasClearSpot;

        public SpotKind KindOf(int spotIndex)
        {
            return SpotKinds != null && spotIndex < SpotKinds.Length ? SpotKinds[spotIndex] : SpotKind.Bush;
        }
        public int GateOffset;

        public string NameKey { get { return "habitat." + Id.ToString().ToLowerInvariant() + ".name"; } }
        public string DescriptionKey { get { return "habitat." + Id.ToString().ToLowerInvariant() + ".desc"; } }

        public double Danger(TimeSlot time)
        {
            return DangerByTime[(int)time];
        }
    }

    public enum DangerLevel { Safe = 0, Normal = 1, Dangerous = 2 }

    public static class HabitatCatalog
    {
        // 서식지 크기(타일). 화면(30×17)의 두 배쯤이라 카메라가 플레이어를 따라간다.
        public const int Width = 64;
        public const int Height = 36;
        /// <summary>들어오고 나가는 곳(아래 가운데).</summary>
        public static readonly GridPoint Entrance = new GridPoint(32, 1);

        [NoAutoStaticsCleanup] // 한 번 만들면 바뀌지 않는 표라 빠른 Play(도메인 다시 읽기 끔)에서 남아도 된다
        private static Dictionary<HabitatId, HabitatSpec> all;

        public static IReadOnlyDictionary<HabitatId, HabitatSpec> All
        {
            get
            {
                if (all == null) all = Build();
                return all;
            }
        }

        public static HabitatSpec Get(HabitatId id)
        {
            return All[id];
        }

        [NoAutoStaticsCleanup] // 한 번 만들면 바뀌지 않는 표라 빠른 Play(도메인 다시 읽기 끔)에서 남아도 된다
        private static Dictionary<int, HabitatSpec> zones;

        /// <summary>서식지의 구역(0~2). 지형·덤불·출구를 씨앗으로 한 번 만들어 둔다(같은 구역은 늘 같은 모양).</summary>
        public static HabitatSpec Zone(HabitatId id, int zone)
        {
            if (zones == null) zones = new Dictionary<int, HabitatSpec>();
            // 별빛 숲(특수 구역 3·4): 들어온 서식지에 딸린 두 구역(StarGroveRules).
            if (StarGroveRules.IsGroveZone(zone)) return StarGroveRules.Spec(Get(id), zone);
            if (zone < 0) zone = 0;
            if (zone >= ZoneRules.ZonesPerHabitat) zone = ZoneRules.ZonesPerHabitat - 1;
            int key = (int)id * 10 + zone;
            HabitatSpec spec;
            if (!zones.TryGetValue(key, out spec))
            {
                spec = ZoneRules.BuildSpec(Get(id), zone);
                zones[key] = spec;
            }
            return spec;
        }

        public static DangerLevel LevelOf(double danger)
        {
            if (danger <= 0) return DangerLevel.Safe;
            return danger < 0.3 ? DangerLevel.Normal : DangerLevel.Dangerous;
        }

        private static Dictionary<HabitatId, HabitatSpec> Build()
        {
            // 막힌 자리 3곳: 덤불에서 5칸, 입구에서 8칸 넘게 떨어진 트인 땅 중에서 서로 멀리 고른 자리(TrailRules 도구로 뽑음).
            // 서식지마다 필요한 동료가 달라서 "오늘 어디에 누구를 데려갈까"가 생긴다.
            var gates = new Dictionary<HabitatId, GateSpot[]>
            {
                { HabitatId.Glade, new[] { new GateSpot(GateKind.Burrow, 53, 13), new GateSpot(GateKind.HighNest, 5, 24), new GateSpot(GateKind.Boulder, 25, 5) } },
                { HabitatId.Spring, new[] { new GateSpot(GateKind.HighNest, 36, 28), new GateSpot(GateKind.Boulder, 5, 10), new GateSpot(GateKind.Hive, 58, 5) } },
                { HabitatId.Swamp, new[] { new GateSpot(GateKind.DeepMud, 8, 17), new GateSpot(GateKind.Hive, 58, 23), new GateSpot(GateKind.Burrow, 31, 30) } },
                { HabitatId.Cave, new[] { new GateSpot(GateKind.Burrow, 56, 27), new GateSpot(GateKind.Boulder, 5, 10), new GateSpot(GateKind.DeepMud, 27, 30) } },
            };
            var map = Build16();
            foreach (var kv in map) kv.Value.Gates = gates[kv.Key];
            return map;
        }

        private static Dictionary<HabitatId, HabitatSpec> Build16()
        {
            // 덤불 자리 16곳: 넓은 서식지(64×36)를 빈틈없이 둘러보게, 서로 7칸 넘게 떨어뜨려 입구 근처부터 먼 구석까지 고르게 흩었다.
            return new Dictionary<HabitatId, HabitatSpec>
            {
                { HabitatId.Glade, new HabitatSpec { Id = HabitatId.Glade, Spots = Pts(12, 24, 50, 27, 44, 10, 18, 9, 30, 30, 57, 16, 7, 15, 36, 19, 31, 13, 56, 23, 15, 16, 44, 22, 57, 5, 7, 29, 19, 30, 35, 7), DangerByTime = new[] { 0, 0, 0.12, 0.2 }, FierceIds = new[] { "boar", "bison" } } },
                { HabitatId.Spring, new HabitatSpec { Id = HabitatId.Spring, Spots = Pts(13, 26, 54, 22, 20, 8, 47, 8, 32, 31, 8, 17, 58, 31, 38, 15, 7, 5, 12, 11, 21, 28, 34, 22, 34, 8, 26, 14, 5, 24, 55, 13), DangerByTime = new[] { 0, 0, 0.1, 0.2 }, FierceIds = new[] { "boar", "bison" } } },
                { HabitatId.Swamp, new HabitatSpec { Id = HabitatId.Swamp, Spots = Pts(14, 23, 49, 23, 30, 14, 55, 8, 9, 8, 22, 31, 44, 31, 6, 28, 26, 7, 38, 10, 56, 28, 19, 7, 36, 29, 26, 22, 20, 15, 51, 15), DangerByTime = new[] { 0.15, 0.15, 0.35, 0.5 }, FierceIds = new[] { "snake", "croc" } } },
                { HabitatId.Cave, new HabitatSpec { Id = HabitatId.Cave, Spots = Pts(17, 19, 46, 19, 32, 26, 22, 8, 56, 12, 9, 29, 52, 31, 32, 12, 6, 17, 58, 22, 7, 5, 44, 30, 43, 5, 48, 10, 16, 26, 13, 9), DangerByTime = new[] { 0.3, 0.3, 0.5, 0.6 }, FierceIds = new[] { "boar", "snake", "panther" } } },
            };
        }

        private static GridPoint[] Pts(params int[] xy)
        {
            var r = new GridPoint[xy.Length / 2];
            for (int i = 0; i < r.Length; i++) r[i] = new GridPoint(xy[i * 2], xy[i * 2 + 1]);
            return r;
        }
    }
}
