// 역할: 세계 물체가 화면 안에 "다 보이는지"를 판단한다(엔진 없는 계산).
// 붙이는 곳: 없음. HabitatController.FullyInView가 부른다.
// 왜: 지나가는 무리가 화면 위 끝에 몸이 잘려 거의 안 보이는데 설명 카드가 떴다(사용자가 미리 주의 준 버그 재발).
//     예전 판정은 발 자리 한 점만 화면 가장자리 1칸 안인지 봐서, 발 위로 솟은 몸은 화면 밖이어도 "보인다"고 쳤다.
namespace BrambleSong.Logic
{
    public static class ViewRules
    {
        /// <summary>화면 위쪽에서 HUD(서식지 이름 칸·튜토리얼 안내)가 덮는 높이(타일). 이 안에 걸친 몸은 안 보인 것으로 친다.</summary>
        public const float TopInset = 1.6f;
        /// <summary>화면 아래 키 띠가 덮는 높이(타일).</summary>
        public const float BottomInset = 1.2f;
        /// <summary>화면 좌우 여백(타일).</summary>
        public const float SideInset = 0.5f;
        /// <summary>화면 가장자리에서 이만큼(UI 칸, 배율 곱하기 전) 안에 닿은 판은 늘 떠 있는 HUD로 본다(ScreenZones.HiddenByEdgePanel).</summary>
        public const float PanelEdge = 16f;

        /// <summary>
        /// 발 자리(feetX, feetY)에 서 있고 높이 bodyH·너비 bodyW인 몸 전체가 화면(카메라 중심 cam, 반너비 halfW·반높이 halfH) 안,
        /// HUD에 덮이지 않은 곳에 들어왔는지. 단위는 타일, 위가 +y.
        /// </summary>
        public static bool FullyInView(float feetX, float feetY, float bodyW, float bodyH,
            float camX, float camY, float halfW, float halfH)
        {
            float left = camX - halfW + SideInset, right = camX + halfW - SideInset;
            float bottom = camY - halfH + BottomInset, top = camY + halfH - TopInset;
            return feetX - bodyW / 2 >= left && feetX + bodyW / 2 <= right
                && feetY >= bottom && feetY + bodyH <= top;
        }
    }
}
