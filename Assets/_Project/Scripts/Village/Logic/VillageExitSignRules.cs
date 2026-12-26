// 역할: 마을 출구를 알리는 두 가지(출구 위 "서식지 지도" 표지, 화면 아래 "아래쪽 길 끝에서…" 글) 가운데 지금 무엇을 보일지 정한다.
// 붙이는 곳: 없음 (엔진 없는 규칙 코드). VillageScreen·VillageExitMarker가 부른다.
// 왜: 둘이 화면 아래 가운데 같은 자리에 와서 표지가 글을 덮었다(사용자 화면, 12-26). 같은 말을 하는 둘이라 하나만 보이면 된다.
namespace BrambleSong.Logic
{
    public static class VillageExitSignRules
    {
        /// <summary>화면 맨 아래 키 안내 줄이 차지하는 높이(논리 픽셀).</summary>
        public const float KeyRowHeight = 32f;
        /// <summary>표지가 위아래로 흔들리는 폭(논리 픽셀).</summary>
        public const float BobRoom = 1f;

        /// <summary>표지의 화살표 끝(signBottom, 아래로 갈수록 큰 화면 픽셀)이 키 안내 줄 위에 있어 온전히 보이는지. s는 화면 배율.</summary>
        public static bool SignVisible(float signBottom, float screenBottom, float s)
        {
            return signBottom + BobRoom * s <= screenBottom - KeyRowHeight * s;
        }

        /// <summary>글을 보일지. 표지가 보이거나 길 안내 화살표(WayMarker, 같은 자리에 이름 칸이 뜬다)가 떠 있으면 쉰다.</summary>
        public static bool TextVisible(bool signVisible, bool guiding)
        {
            return !signVisible && !guiding;
        }
    }
}
