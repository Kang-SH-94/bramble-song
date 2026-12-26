// 역할: 구역 지도에서 "풀만 있는데 막혀 있던 좁은 띠"를 여는 표. 나무·울타리·바위가 없어 지나갈 수 있어 보이는 칸만 적는다.
// 쓰는 곳: ZoneRules.BuildSpec(서식지 구역), StarGroveRules.Spec(별빛 숲). 덤불·막힌 자리·재료 자리를 모두 고른 "뒤에" 부른다
//   (먼저 열면 빈 땅이 달라져 덤불 자리와 저장된 "오늘 주운 자리" 번호가 바뀐다).
// 그림: 바닥은 미리 구운 한 장이라 여기서 칸을 열면 구운 그림도 같은 칸을 밝은 풀밭으로 고쳐야 한다
//   (안 고치면 짙은 풀 위를 걷는다. 도구: 프로젝트 파일 art-authoring/open-strips/patch.py).
namespace BrambleSong.Logic
{
    public static class ZoneOpenings
    {
        /// <summary>기능 스위치(작업 규칙 9번). 끄면 풀 띠가 예전처럼 막힌다(그림은 밝은 풀밭 그대로라 보이는 것과 어긋난다).</summary>
        public static readonly bool Enabled = true;

        private static readonly GridPoint[] None = new GridPoint[0];

        // 칸은 (가로, 세로), 세로는 아래가 0.
        private static readonly GridPoint[] Glade2 = Cells(
            27, 16, 28, 16, 29, 16, 30, 16, 31, 16,
            28, 17, 29, 17, 30, 17, 31, 17,
            29, 15, 30, 15);

        private static readonly GridPoint[] Spring0 = Cells(
            39, 9, 39, 8, 38, 7, 39, 7, 40, 7,
            25, 16, 25, 17, 26, 17);

        // 물안개 샘: 이 한 칸 폭 풀 띠를 돌아가려면 40칸 넘게 걸어야 했다(사용자 지적 12-26).
        private static readonly GridPoint[] Spring1 = Cells(
            40, 10, 41, 10, 41, 11, 41, 12, 41, 13, 41, 14, 41, 15, 42, 15);

        private static readonly GridPoint[] Spring2 = Cells(
            39, 13, 40, 13, 41, 13, 39, 14, 40, 14, 41, 14, 42, 14,
            21, 23, 22, 23, 23, 23, 22, 24, 23, 24, 22, 25, 23, 25, 23, 26);

        private static readonly GridPoint[] Grove0 = Cells(
            33, 12, 34, 12, 35, 12, 36, 12,
            33, 13, 34, 13, 35, 13, 36, 13, 37, 13,
            36, 14, 37, 14,
            37, 24, 38, 24, 39, 24, 37, 25, 38, 25, 37, 26, 38, 26);

        private static readonly GridPoint[] Grove1 = Cells(
            23, 13, 24, 13, 25, 13, 23, 14, 24, 14, 23, 15,
            24, 23, 25, 23, 24, 24, 25, 24, 26, 24, 27, 24, 28, 24,
            18, 10, 18, 11, 19, 11, 20, 11, 18, 12, 19, 12);

        /// <summary>이 구역에서 여는 칸. 없으면 빈 표. 별빛 숲은 어느 서식지에서 들어와도 같은 모양이라 구역 번호만 본다.</summary>
        public static GridPoint[] Of(HabitatId habitat, int zone)
        {
            if (zone == StarGroveRules.FirstZone) return Grove0;
            if (zone == StarGroveRules.FirstZone + 1) return Grove1;
            if (habitat == HabitatId.Glade && zone == 2) return Glade2;
            if (habitat == HabitatId.Spring && zone == 0) return Spring0;
            if (habitat == HabitatId.Spring && zone == 1) return Spring1;
            if (habitat == HabitatId.Spring && zone == 2) return Spring2;
            return None;
        }

        /// <summary>표에 적힌 벽 칸을 트인 풀밭으로 바꾼다. 벽이 아닌 칸(지도 규칙이 바뀐 경우)은 건드리지 않는다.</summary>
        public static void Apply(ZoneMap map, HabitatId habitat, int zone)
        {
            if (!Enabled) return;
            foreach (var c in Of(habitat, zone))
                if (map.At(c.X, c.Y) == ZoneTerrain.Wall) map.Cells[c.X, c.Y] = ZoneTerrain.Open;
        }

        private static GridPoint[] Cells(params int[] xy)
        {
            var cells = new GridPoint[xy.Length / 2];
            for (int i = 0; i < cells.Length; i++) cells[i] = new GridPoint(xy[i * 2], xy[i * 2 + 1]);
            return cells;
        }
    }
}
