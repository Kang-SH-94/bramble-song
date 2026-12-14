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

        public static DangerLevel LevelOf(double danger)
        {
            if (danger <= 0) return DangerLevel.Safe;
            return danger < 0.3 ? DangerLevel.Normal : DangerLevel.Dangerous;
        }

        private static Dictionary<HabitatId, HabitatSpec> Build()
        {
            // 덤불 자리 8곳: 입구(아래 가운데)에서 가까운 곳부터 먼 구석까지 고르게 흩었다.
            return new Dictionary<HabitatId, HabitatSpec>
            {
                { HabitatId.Glade, new HabitatSpec { Id = HabitatId.Glade, Spots = Pts(12, 24, 50, 27, 44, 10, 18, 9, 30, 30, 57, 16, 7, 15, 36, 19), DangerByTime = new[] { 0, 0, 0.12, 0.2 }, FierceIds = new[] { "boar" } } },
                { HabitatId.Spring, new HabitatSpec { Id = HabitatId.Spring, Spots = Pts(13, 26, 54, 22, 20, 8, 47, 8, 32, 31, 8, 17, 58, 31, 38, 15), DangerByTime = new[] { 0, 0, 0.1, 0.2 }, FierceIds = new[] { "boar" } } },
                { HabitatId.Swamp, new HabitatSpec { Id = HabitatId.Swamp, Spots = Pts(14, 23, 49, 23, 30, 14, 55, 8, 9, 8, 22, 31, 44, 31, 6, 28), DangerByTime = new[] { 0.15, 0.15, 0.35, 0.5 }, FierceIds = new[] { "snake" } } },
                { HabitatId.Cave, new HabitatSpec { Id = HabitatId.Cave, Spots = Pts(17, 19, 46, 19, 32, 26, 22, 8, 56, 12, 9, 29, 52, 31, 32, 12), DangerByTime = new[] { 0.3, 0.3, 0.5, 0.6 }, FierceIds = new[] { "boar", "snake" } } },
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
