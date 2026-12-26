// 역할: 결과 창(공연 결과·나들이 결과)의 높이 나누기. 본문이 아무리 길어도 창이 화면을 넘지 않고, 아래 버튼 자리를 침범하지 않게 한다. 엔진 없는 계산(테스트용).
// 붙이는 곳: 없음 (BandResultWindow·VisitResultWindow가 부른다).
// 왜: 창 높이만 화면에 맞춰 줄이고 안의 칸은 그대로 길게 그려서, 새 곡·새 합주 보너스가 많으면 글이 창 밖으로 나가고 버튼에 가렸다(공연 결과 창 지적).
namespace BrambleSong.Logic
{
    public static class ResultLayoutRules
    {
        /// <summary>본문 높이. 필요한 만큼 쓰되 화면에서 위 여백·제목·버튼 자리를 뺀 높이를 넘지 않는다(모두 설계 픽셀).</summary>
        public static float BodyHeight(float need, float screenHeight, float topMargin, float titleHeight, float buttonHeight)
        {
            float room = screenHeight - topMargin - BottomMargin - titleHeight - buttonHeight;
            return need < room ? need : room;
        }

        /// <summary>창 아래 끝과 화면 아래 끝 사이 여백.</summary>
        public const float BottomMargin = 10f;

        /// <summary>나들이 결과의 재료 카드가 이 줄 수를 넘으면 낮은 카드로 바꿔 소식 줄 자리를 남긴다.</summary>
        public const int TallCardRows = 3;
    }
}
