// 역할: 달래기 연주 등급(S/A/B/C)과 등급 보너스. 리듬게임처럼 잘 칠수록 보상이 조금 늘어난다.
// 붙이는 곳: 없음 (엔진 없는 규칙 코드).
namespace BrambleSong.Logic
{
    public enum CalmRank { C = 0, B = 1, A = 2, S = 3 }

    public static class CalmGrade
    {
        /// <summary>정확도(0~1): 완벽 1, 좋아요 0.6, 놓침 0으로 친 평균. 친 음이 없으면 0.</summary>
        public static double Accuracy(int perfect, int good, int miss)
        {
            int n = perfect + good + miss;
            if (n <= 0) return 0;
            return (perfect + 0.6 * good) / n;
        }

        public static CalmRank Rank(int perfect, int good, int miss)
        {
            double a = Accuracy(perfect, good, miss);
            if (miss == 0 && a >= 0.9) return CalmRank.S;
            if (a >= 0.75) return CalmRank.A;
            if (a >= 0.5) return CalmRank.B;
            return CalmRank.C;
        }

        /// <summary>등급 보너스 멜. S +3, A +2, B +1, C 0.</summary>
        public static int Bonus(CalmRank rank)
        {
            return (int)rank;
        }
    }
}
