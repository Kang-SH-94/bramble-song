// 역할: 목동 머리 위 상호작용 말풍선("[E] ○○로 가기")을 세계 그림 영역 안에 놓는 규칙(엔진 없음).
// 어디에 쓰나: HabitatScreen.DrawPrompt. 테스트 PromptPlacementTests.
// 왜: 화면 위쪽 끝(출구 근처)에 붙으면 말풍선이 화면 밖으로 나가 키 글자가 잘렸다(사용자 지적, 12-17).
//     위로 넘치면 목동 발 아래로 옮기고, 좌우·아래는 안쪽으로 밀어 넣는다(사방 모서리 모두).
namespace BrambleSong.Logic
{
    public struct PromptSpot
    {
        public float X, Y;
        /// <summary>true면 목동 아래에 놓였다(꼬리를 위로 그린다).</summary>
        public bool Below;
    }

    public static class PromptPlacement
    {
        /// <param name="centerX">목동 가운데 x(말풍선 가운데로 맞춘다)</param>
        /// <param name="aboveY">머리 위에 놓을 때의 말풍선 위 끝</param>
        /// <param name="belowY">발 아래에 놓을 때의 말풍선 위 끝</param>
        /// <param name="minX">영역 왼쪽 끝 + 여백</param>
        /// <param name="minY">영역 위 끝 + 여백</param>
        /// <param name="maxX">영역 오른쪽 끝 - 여백</param>
        /// <param name="maxY">영역 아래 끝 - 여백(아래 키 띠 위)</param>
        public static PromptSpot Place(float centerX, float aboveY, float belowY, float w, float h,
            float minX, float minY, float maxX, float maxY)
        {
            var spot = new PromptSpot { X = centerX - w / 2, Y = aboveY };
            if (spot.Y < minY)
            {
                spot.Y = belowY;
                spot.Below = true;
            }
            if (spot.Y + h > maxY) spot.Y = maxY - h;
            if (spot.Y < minY) spot.Y = minY;
            if (spot.X + w > maxX) spot.X = maxX - w;
            if (spot.X < minX) spot.X = minX;
            return spot;
        }

        /// <summary>말풍선이 대상(가운데 x·y, 반너비·반높이)을 덮는지. 덮으면 부른 쪽이 발 아래로 옮긴다: 무엇에 하는 일인지 보여야 한다.</summary>
        public static bool Covers(PromptSpot spot, float w, float h, float targetX, float targetY, float halfW, float halfH)
        {
            return targetX + halfW > spot.X && targetX - halfW < spot.X + w && targetY + halfH > spot.Y && targetY - halfH < spot.Y + h;
        }
    }
}
