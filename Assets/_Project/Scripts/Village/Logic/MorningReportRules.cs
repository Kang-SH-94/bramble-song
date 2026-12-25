// 역할: 아침 창("N일째 아침이에요")의 규칙 — 칸 크기와 덤이 붙은 라비 수 세기. 라비를 세우는 자리는 여러 창이 같이 쓰는 LabiGroupRules에 있다. 엔진 없는 계산만 둔다(테스트용).
// 붙이는 곳: 없음 (MorningReportWindow가 부른다).
using System.Collections.Generic;

namespace BrambleSong.Logic
{
    /// <summary>덤이 붙은 라비 수(까닭별).</summary>
    public struct MorningBonus
    {
        public int Happy, Fed, Lumi;
        public bool Any { get { return Happy + Fed + Lumi > 0; } }
    }

    public static class MorningReportRules
    {
        /// <summary>왼쪽 칸 크기(설계 픽셀).</summary>
        public const float LeftW = LabiGroupRules.BoxW, LeftH = LabiGroupRules.BoxH;
        /// <summary>왼쪽 칸에 세우는 라비 수, 재료 칸 하나에 보이는 얼굴 수.</summary>
        public const int MaxFriends = LabiGroupRules.Max, MaxFaces = 3;

        public static MorningBonus BonusOf(List<RanchGift> gifts)
        {
            var b = new MorningBonus();
            foreach (var g in gifts)
            {
                if (g.Happy) b.Happy++;
                if (g.Fed) b.Fed++;
                if (g.IsVariant) b.Lumi++;
            }
            return b;
        }
    }
}
