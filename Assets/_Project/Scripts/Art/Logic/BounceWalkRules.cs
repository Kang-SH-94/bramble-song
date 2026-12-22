// 역할: 라비 걷기 = 그림 한 장을 몸 전체로 튀게 하는 움직임 표(네 방향 공용). 엔진 없는 규칙 코드.
// 붙이는 곳: 없음. Actor가 걷는 동안 장(0~3)마다 읽어 그림의 높이·크기·기울기를 바꾼다.
// 왜: 12-22 사용자 결정 "튀는 걸로 가자". 다리를 잘라 움직이면 라비마다·방향마다 끊김을 고치느라 비용이 컸다.
//   그림 한 장만 있으면 모든 라비가 같은 코드로 걷는다. 큰 라비(우두머리)는 Heavy로 더 낮고 느긋하게.
namespace BrambleSong.Logic
{
    public static class BounceWalkRules
    {
        public struct Pose
        {
            /// <summary>위로 뜨는 높이(설계 픽셀, 16칸 = 1타일).</summary>
            public readonly float Up;
            /// <summary>가로·세로 늘림(1 = 그대로). 발밑 기준이라 발은 땅에 붙어 있다.</summary>
            public readonly float ScaleX, ScaleY;
            /// <summary>앞으로 기울기(도). 옆모습에서만 쓴다(미끄러지는 느낌을 줄인다).</summary>
            public readonly float Lean;
            public Pose(float up, float sx, float sy, float lean) { Up = up; ScaleX = sx; ScaleY = sy; Lean = lean; }
        }

        // 제자리 → 살짝 떠오르며 길쭉 + 앞으로 기울기 → 제자리 → 내려앉으며 납작
        private static readonly Pose[] Light =
        {
            new Pose(0f, 1f, 1f, 0f), new Pose(1.5f, 0.98f, 1.03f, 4f), new Pose(0f, 1f, 1f, 0f), new Pose(0f, 1.03f, 0.965f, 0f),
        };
        // 큰 라비: 덜 뜨고 덜 눌려 묵직하게
        private static readonly Pose[] Heavy =
        {
            new Pose(0f, 1f, 1f, 0f), new Pose(0.75f, 0.99f, 1.015f, 2f), new Pose(0f, 1f, 1f, 0f), new Pose(0f, 1.02f, 0.98f, 0f),
        };

        /// <summary>걷기 장(0~3)의 자세. 장 번호가 범위를 벗어나도 돌려 쓴다.</summary>
        public static Pose At(int frame, bool heavy)
        {
            var t = heavy ? Heavy : Light;
            int i = ((frame % t.Length) + t.Length) % t.Length;
            return t[i];
        }

        /// <summary>큰 라비는 걷기 속도(초당 장 수)를 이만큼 곱해 느긋하게.</summary>
        public const float HeavyFpsScale = 0.7f;
    }
}
