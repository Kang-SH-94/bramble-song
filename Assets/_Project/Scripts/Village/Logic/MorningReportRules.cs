// 역할: 아침 창("N일째 아침이에요")의 규칙 — 왼쪽 칸에 라비를 세우는 자리, 덤이 붙은 라비 수 세기. 엔진 없는 계산만 둔다(테스트용).
// 붙이는 곳: 없음 (MorningReportWindow가 부른다).
// 왜: 라비 수가 하루하루 바뀌어도 칸 안에 들어가고 발이 겹치지 않아야 한다. 자리를 표로 두어 테스트로 지킨다.
using System.Collections.Generic;

namespace BrambleSong.Logic
{
    /// <summary>라비 한 마리가 서는 자리(칸 왼쪽 위 기준 설계 픽셀): 발 가운데와 그림 너비.</summary>
    public struct MorningSpot
    {
        public float X, FeetY, Width;

        public MorningSpot(float x, float feetY, float width) { X = x; FeetY = feetY; Width = width; }

        /// <summary>수채 그림은 5:4(320×256)다.</summary>
        public float Height { get { return Width * 0.8f; } }
    }

    /// <summary>덤이 붙은 라비 수(까닭별).</summary>
    public struct MorningBonus
    {
        public int Happy, Fed, Lumi;
        public bool Any { get { return Happy + Fed + Lumi > 0; } }
    }

    public static class MorningReportRules
    {
        /// <summary>왼쪽 칸 크기(설계 픽셀).</summary>
        public const float LeftW = 210f, LeftH = 220f;
        /// <summary>왼쪽 칸에 세우는 라비 수, 재료 칸 하나에 보이는 얼굴 수.</summary>
        public const int MaxFriends = 5, MaxFaces = 3;

        // 뒷줄부터 적는다: 먼저 그린 라비 위에 앞줄이 겹친다.
        private static readonly MorningSpot[][] Spots =
        {
            new[] { new MorningSpot(105, 180, 165) },
            new[] { new MorningSpot(57, 172, 104), new MorningSpot(153, 172, 104) },
            new[] { new MorningSpot(105, 108, 98), new MorningSpot(56, 198, 100), new MorningSpot(154, 198, 100) },
            new[] { new MorningSpot(60, 108, 98), new MorningSpot(150, 108, 98), new MorningSpot(60, 198, 98), new MorningSpot(150, 198, 98) },
            new[] { new MorningSpot(62, 108, 92), new MorningSpot(148, 108, 92), new MorningSpot(40, 198, 76), new MorningSpot(105, 202, 76), new MorningSpot(170, 198, 76) }
        };

        /// <summary>count마리(1~MaxFriends)가 설 자리.</summary>
        public static MorningSpot[] SpotsFor(int count)
        {
            int i = count < 1 ? 0 : count > MaxFriends ? MaxFriends - 1 : count - 1;
            return Spots[i];
        }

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
