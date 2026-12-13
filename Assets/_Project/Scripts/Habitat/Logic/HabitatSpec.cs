// 역할: 서식지 한 곳의 정해진 값(숨는 자리, 시간대별 위험도, 나오는 사나운 괴물).
// 붙이는 곳: 없음 (엔진 없는 규칙 코드). 자리 좌표는 서식지 화면 왼쪽 아래를 (0,0)으로 한 타일 단위다.
using System.Collections.Generic;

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
        // 서식지 화면 크기(타일). 480×270 화면에 16픽셀 타일이면 30×17이다.
        public const int Width = 30;
        public const int Height = 17;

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
            // 시험판 자리(320×200 픽셀)를 30×17 타일로 옮겼다: x×30/320, y는 위아래를 뒤집어 (200-y)×17/200.
            return new Dictionary<HabitatId, HabitatSpec>
            {
                { HabitatId.Glade, new HabitatSpec { Id = HabitatId.Glade, Spots = Pts(6, 11, 23, 12, 20, 5, 9, 5), DangerByTime = new[] { 0, 0, 0.12, 0.2 }, FierceIds = new[] { "boar" } } },
                { HabitatId.Spring, new HabitatSpec { Id = HabitatId.Spring, Spots = Pts(6, 12, 25, 10, 9, 4, 22, 4), DangerByTime = new[] { 0, 0, 0.1, 0.2 }, FierceIds = new[] { "boar" } } },
                { HabitatId.Swamp, new HabitatSpec { Id = HabitatId.Swamp, Spots = Pts(7, 11, 23, 11, 14, 7, 25, 4), DangerByTime = new[] { 0.15, 0.15, 0.35, 0.5 }, FierceIds = new[] { "snake" } } },
                { HabitatId.Cave, new HabitatSpec { Id = HabitatId.Cave, Spots = Pts(8, 9, 22, 9, 15, 12, 11, 4), DangerByTime = new[] { 0.3, 0.3, 0.5, 0.6 }, FierceIds = new[] { "boar", "snake" } } },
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
