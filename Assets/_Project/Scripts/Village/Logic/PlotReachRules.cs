// 역할: 아직 짓지 않은 건물 터를 위·아래·옆 어디서든 열 수 있게, 터 가장자리까지의 거리로 "가까운 터"를 고른다.
// 붙이는 곳: 없음 (엔진 없는 규칙 코드). VillageScreen이 가까운 문·사람이 없을 때 매 프레임 부른다(새 메모리 없음).
// 왜: 터는 낮은 울타리만 있는 땅이라 위에서도 다가갈 수 있어 보이는데, 지은 건물처럼 아래쪽 문 자리에서만 열렸다(사용자 지적 12-26).
namespace BrambleSong.Logic
{
    public static class PlotReachRules
    {
        /// <summary>터 가장자리에서 이만큼(타일) 안에 서면 열린다. 몸 반지름(0.35)보다 커서 울타리에 바짝 붙지 않아도 된다.</summary>
        public const float EdgeReach = 0.9f;

        /// <summary>(x, y)에서 가장 가까운 짓지 않은 터의 VillageSpot 숫자. 없으면 -1. 지은 건물은 고르지 않는다(문으로만 연다).</summary>
        public static int NearestPlot(SaveData save, float x, float y)
        {
            int best = -1;
            float bestD = EdgeReach * EdgeReach;
            Consider(save, BuildingId.Ranch, x, y, ref best, ref bestD);
            Consider(save, BuildingId.Workshop, x, y, ref best, ref bestD);
            Consider(save, BuildingId.Nursery, x, y, ref best, ref bestD);
            if (BandRules.Enabled) Consider(save, BuildingId.Stage, x, y, ref best, ref bestD); // 기능 스위치를 끄면 무대 터도 없다
            return best;
        }

        private static void Consider(SaveData save, BuildingId building, float x, float y, ref int best, ref float bestD)
        {
            if (save.LevelOf(building) > 0) return;
            var spot = VillageLayout.SpotOf(building);
            var f = VillageLayout.Footprint(spot);
            float dx = x < f.X ? f.X - x : x > f.XMax ? x - f.XMax : 0f;
            float dy = y < f.Y ? f.Y - y : y > f.YMax ? y - f.YMax : 0f;
            float d = dx * dx + dy * dy;
            if (d >= bestD) return;
            bestD = d;
            best = (int)spot;
        }
    }
}
