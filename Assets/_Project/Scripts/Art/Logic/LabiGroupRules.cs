// 역할: 창 안에 라비 여럿을 세우는 자리표(아침 창 "우리 라비들", 공연 결과 창, 나들이 결과 창이 같이 쓴다). 엔진 없는 계산만 둔다(테스트용).
// 붙이는 곳: 없음 (LabiGroup이 부른다). 테스트 LabiGroupRulesTests.
// 왜: 라비 수가 바뀌어도 칸 안에 들어가고, 옆 라비와 겹치지 않고, 넉넉히 커야 한다. 창마다 따로 세우니 작게 겹쳐 보였다(사용자 소감).
namespace BrambleSong.Logic
{
    /// <summary>라비 한 마리가 서는 자리(칸 왼쪽 위 기준 설계 픽셀): 발 가운데와 그림 너비.</summary>
    public struct LabiSpot
    {
        public float X, FeetY, Width;

        public LabiSpot(float x, float feetY, float width) { X = x; FeetY = feetY; Width = width; }

        /// <summary>수채 그림은 5:4(320×256)다.</summary>
        public float Height { get { return Width * 0.8f; } }
    }

    public static class LabiGroupRules
    {
        /// <summary>자리표가 쓰는 칸 크기(설계 픽셀). 이보다 큰 칸에서는 가운데에 놓는다.</summary>
        public const float BoxW = 210f, BoxH = 220f;
        /// <summary>한 칸에 세우는 가장 많은 수.</summary>
        public const int Max = 5;
        /// <summary>그림 너비에서 몸이 차지하는 가장 큰 몫(가재·코뿔소처럼 옆으로 긴 라비). 같은 줄 이웃은 이 폭으로도 겹치지 않아야 한다.</summary>
        public const float WidestBody = 0.96f;

        // 뒷줄부터 적는다: 먼저 그린 라비 위에 앞줄이 온다.
        private static readonly LabiSpot[][] Spots =
        {
            new[] { new LabiSpot(105, 180, 165) },
            new[] { new LabiSpot(54, 172, 104), new LabiSpot(156, 172, 104) },
            new[] { new LabiSpot(105, 108, 98), new LabiSpot(55, 198, 100), new LabiSpot(155, 198, 100) },
            new[] { new LabiSpot(56, 108, 98), new LabiSpot(154, 108, 98), new LabiSpot(56, 198, 98), new LabiSpot(154, 198, 98) },
            new[] { new LabiSpot(60, 108, 92), new LabiSpot(150, 108, 92), new LabiSpot(37, 198, 69), new LabiSpot(105, 202, 69), new LabiSpot(173, 198, 69) }
        };

        /// <summary>목동 그림의 가로/세로(400×520).</summary>
        public const float ShepherdAspect = 400f / 520f;

        // 목동과 함께 서는 자리(공연 결과 창). 각 줄의 첫 칸이 목동, 나머지가 라비다. 목동은 뒷줄에 두어 앞줄 라비가 크게 보인다.
        private static readonly LabiSpot[][] ShepherdSpots =
        {
            new[] { new LabiSpot(52, 190, 92), new LabiSpot(153, 190, 108) },
            new[] { new LabiSpot(105, 108, 75), new LabiSpot(55, 198, 100), new LabiSpot(155, 198, 100) },
            new[] { new LabiSpot(56, 108, 75), new LabiSpot(154, 108, 98), new LabiSpot(55, 198, 100), new LabiSpot(155, 198, 100) },
            new[] { new LabiSpot(105, 108, 62), new LabiSpot(37, 108, 70), new LabiSpot(173, 108, 70), new LabiSpot(55, 198, 100), new LabiSpot(155, 198, 100) },
            new[] { new LabiSpot(105, 108, 62), new LabiSpot(37, 108, 70), new LabiSpot(173, 108, 70), new LabiSpot(37, 198, 69), new LabiSpot(105, 202, 69), new LabiSpot(173, 198, 69) }
        };

        /// <summary>목동 하나와 라비 labis마리(1~Max)가 함께 설 자리. 0번이 목동.</summary>
        public static LabiSpot[] SpotsWithShepherd(int labis)
        {
            int i = labis < 1 ? 0 : labis > Max ? Max - 1 : labis - 1;
            return ShepherdSpots[i];
        }

        /// <summary>count마리(1~Max)가 설 자리.</summary>
        public static LabiSpot[] SpotsFor(int count)
        {
            int i = count < 1 ? 0 : count > Max ? Max - 1 : count - 1;
            return Spots[i];
        }
    }
}
