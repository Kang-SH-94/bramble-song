// 역할: 도감 자세히 칸의 글 굴리기 계산(얼마나 굴릴 수 있는지, 휠 한 번에 얼마나 움직이는지).
// 붙이는 곳: 없음 (엔진 없는 계산). DexPanel이 부른다. 긴 설명이 창 밖으로 뚫고 나간 버그(12-17) 뒤로 칸 안에서 굴린다.
namespace BrambleSong.Logic
{
    public static class DexScrollRules
    {
        /// <summary>굴릴 수 있는 가장 큰 거리. 글이 칸에 다 들어가면 0(굴림 없음).</summary>
        public static float MaxOffset(float contentHeight, float viewHeight)
        {
            float d = contentHeight - viewHeight;
            return d > 0 ? d : 0;
        }

        /// <summary>휠 한 번(delta 부호로 방향) 굴린 뒤의 위치. 0~max 안에 머문다.</summary>
        public static float Step(float offset, float wheelDelta, float lineStep, float max)
        {
            float next = offset + (wheelDelta > 0 ? lineStep : wheelDelta < 0 ? -lineStep : 0);
            if (next < 0) return 0;
            return next > max ? max : next;
        }
    }
}
