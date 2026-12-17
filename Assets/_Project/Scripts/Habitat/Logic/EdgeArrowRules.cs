// 역할: 화면 밖 목표를 가리키는 표시를 화면 가장자리 어디에 둘지, 화살표를 어느 쪽으로 그릴지 정하는 계산. 엔진 없는 계산.
// 붙이는 곳: 없음(정적 함수). HabitatEvents가 길 잃은 라비의 둥지 덤불 표시를 그릴 때 쓴다.
// 왜: "둥지 덤불은 오른쪽 쪽이에요" 말풍선이 5초 만에 사라져 어딘지 못 봤다(사용자 지적).
//     데려다주는 동안 둥지 자리를 늘 보여 주고, 화면 밖이면 가장자리에서 그쪽을 가리킨다.
namespace BrambleSong.Logic
{
    public enum EdgeDir { Right = 0, Left = 1, Up = 2, Down = 3 }

    public static class EdgeArrowRules
    {
        /// <summary>
        /// 목표(tx, ty: 화면 좌표, y는 아래로 커짐)가 화면 칸 안이면 true. 밖이면 x, y를 칸 안 가장자리로 당긴다.
        /// 가운데(cx, cy)에서 목표로 가는 선이 칸 가장자리와 만나는 곳에 두어, 표시가 실제 방향을 가리키게 한다.
        /// </summary>
        public static bool Place(float tx, float ty, float minX, float minY, float maxX, float maxY, out float x, out float y)
        {
            if (tx >= minX && tx <= maxX && ty >= minY && ty <= maxY) { x = tx; y = ty; return true; }
            float cx = (minX + maxX) * 0.5f, cy = (minY + maxY) * 0.5f;
            float dx = tx - cx, dy = ty - cy;
            float hx = (maxX - minX) * 0.5f, hy = (maxY - minY) * 0.5f;
            // 가로·세로 중 먼저 닿는 가장자리까지의 비율(0~1).
            float kx = dx != 0 ? hx / System.Math.Abs(dx) : float.MaxValue;
            float ky = dy != 0 ? hy / System.Math.Abs(dy) : float.MaxValue;
            float k = System.Math.Min(1f, System.Math.Min(kx, ky));
            x = cx + dx * k;
            y = cy + dy * k;
            return false;
        }

        /// <summary>화살표 방향: 가로·세로 중 더 크게 벗어난 쪽(화면 좌표, y 아래로).</summary>
        public static EdgeDir Direction(float dx, float dy)
        {
            if (System.Math.Abs(dx) >= System.Math.Abs(dy)) return dx >= 0 ? EdgeDir.Right : EdgeDir.Left;
            return dy >= 0 ? EdgeDir.Down : EdgeDir.Up;
        }
    }
}
