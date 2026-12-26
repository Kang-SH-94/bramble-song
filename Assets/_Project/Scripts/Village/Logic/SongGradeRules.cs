// 역할: "곡 난이도"(1~5)를 정한다. 고른 난이도·키 수·길이와 상관없이 곡마다 늘 같은 값이다.
// 붙이는 곳: 없음 (엔진 없는 규칙 코드). BandLevels.GradeOf/AskGrade가 부른다.
// 왜 악보 단계(BandLevelRules, 1~10)와 따로 두나: 한 숫자로 같이 쓰면 "8레벨 곡"인데 4키 보통으로는 4레벨이라 말이 어긋난다.
//     곡 난이도는 "다른 곡보다 손이 바쁜 곡인가"만 말하고, 지금 칠 악보가 얼마나 어려운지는 난이도 단추의 숫자가 말한다.
// 왜 네 난이도를 모두 보나: 한 난이도만 재면 그 난이도의 노트를 조금 고칠 때마다 곡 전체의 인상이 바뀐다.
using System;

namespace BrambleSong.Logic
{
    public static class SongGradeRules
    {
        public const int Min = 1, Max = 5;
        /// <summary>모든 곡을 견주는 조건: 4키, 전체 길이.</summary>
        public const int Keys = 4;

        // 난이도(쉬움~마스터)마다 가운데 곡의 1초 치는 양. 곡을 더해도 이미 매긴 곡의 난이도가 안 바뀌게 숫자로 적어 둔다.
        private static readonly double[] Usual = { 0.92, 1.81, 3.66, 5.44 };
        // 가운데 곡의 몇 배부터 다음 칸인가. 곡들이 뚜렷이 갈라지는 틈에 둔다.
        private static readonly double[] Starts = { 0.76, 0.86, 0.99, 1.24 };

        public static double UsualOf(int difficulty) { return Usual[difficulty]; }

        /// <summary>가운데 곡과 견준 배수(1 = 보통). 네 난이도의 배수를 곱해서 평균 낸다(한 난이도만 튀어도 덜 끌려가게).</summary>
        public static double RatioOf(double[] loads)
        {
            double sum = 0;
            for (int d = 0; d < Usual.Length; d++) sum += Math.Log(Math.Max(0.01, loads[d]) / Usual[d]);
            return Math.Exp(sum / Usual.Length);
        }

        public static int GradeOf(double[] loads)
        {
            double ratio = RatioOf(loads);
            int grade = Min;
            while (grade < Max && ratio >= Starts[grade - 1]) grade++;
            return grade;
        }
    }
}
