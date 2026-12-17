// 역할: 라비 머리 위 막대(체력 등)를 놓을 높이 계산. 엔진 없는 계산.
// 붙이는 곳: 없음. HabitatScreen이 사나운 라비·동료 체력 막대를 그릴 때 부른다.
// 왜: 막대를 발에서 정해 둔 높이(1.6칸)에 놓아 키 큰 라비(폭풍매)는 머리를 막대가 가렸다(사용자 지적).
//     그림 위 끝(실제 키)을 보고 그보다 조금 위에 놓는다.
namespace BrambleSong.Logic
{
    public static class OverheadBarRules
    {
        /// <summary>그림 위 끝과 막대 아래 끝 사이 틈(타일).</summary>
        public const float GapTiles = 0.2f;
        /// <summary>그림이 아주 작아도 막대는 발에서 이만큼 위(타일).</summary>
        public const float MinAboveFeet = 1.0f;

        /// <summary>막대 아래 끝의 세계 y. spriteTop은 그림 위 끝 y, feetY는 발 자리 y.</summary>
        public static float BarBottom(float spriteTop, float feetY)
        {
            float y = spriteTop + GapTiles;
            float min = feetY + MinAboveFeet;
            return y < min ? min : y;
        }
    }
}
