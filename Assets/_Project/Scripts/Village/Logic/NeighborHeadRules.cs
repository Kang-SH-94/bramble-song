// 역할: 이웃 그림에서 머리 한가운데가 그림 가운데(발밑 기준점)에서 옆으로 얼마나 비켜 있는지 적은 표.
// 붙이는 곳: 없음 (엔진 없는 규칙 코드). VillagePeopleBoxes가 느낌표·말풍선·이름표 비킴 자리를 머리에 맞출 때 쓴다.
// 왜: 소소는 날리는 목도리까지 한 그림이라 그림 가운데가 몸 왼쪽이다. 그대로 쓰니 느낌표가 머리 왼쪽에 떴다(사용자 지적).
//     이웃 그림을 다시 만들면 이 숫자도 다시 잰다.
namespace BrambleSong.Logic
{
    public static class NeighborHeadRules
    {
        /// <summary>느낌표·이름표가 피할 머리 칸의 반 너비(타일). 느낌표 판(1타일)보다 조금 넓다. 망치·목도리 끝은 넣지 않는다.</summary>
        public const float HalfWidth = 0.6f;

        private const float PixelsPerTile = 32f;

        /// <summary>머리 가운데 - 그림 가운데(타일, 오른쪽이 +).</summary>
        public static float OffsetX(int person)
        {
            if (!NewArtRules.NeighborsEnabled) return 0f;
            switch (person)
            {
                case (int)NeighborId.Soso: return 5f / PixelsPerTile;
                case (int)NeighborId.Daon: return 1f / PixelsPerTile;
                default: return 0f;
            }
        }
    }
}
