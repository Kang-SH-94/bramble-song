// 역할: 별라비(별 속성 라비) 몸 둘레를 도는 큰 반짝임의 자리·밝기 계산(엔진 없는 규칙 코드).
// 붙이는 곳: 없음. Art/StarLabiSparkle이 매 프레임 부른다.
// 왜: 사용자 12-18 "별빛 숲 라비 반짝임은 훨씬 크게"(가시여우 변종 반짝임은 거의 안 느껴졌다).
//     승인된 시안(mockups/star-grove 마): 네 갈래 별 7개가 몸 둘레를 천천히 돌며 하나씩 엇갈려 반짝인다.
//     화면 전체가 한꺼번에 번쩍이지 않게(작업 규칙 10번 눈 피로) 별마다 위상을 다르게 둔다.
using System;
using Unity.Scripting.LifecycleManagement;

namespace BrambleSong.Logic
{
    public static class StarSparkleRules
    {
        /// <summary>몸 둘레에 도는 별 수.</summary>
        public const int Count = 7;
        /// <summary>한 바퀴 도는 데 걸리는 초.</summary>
        public const double OrbitSeconds = 4.0;
        /// <summary>한 번 반짝였다 잦아드는 초.</summary>
        public const double TwinkleSeconds = 1.0;
        /// <summary>반짝임 그림 크기 단계 수(fx.star4.loop.0~2).</summary>
        public const int Sizes = 3;

        // 별마다 시작 각도(라디안)와 궤도 크기 배수. 고르게 돌지 않고 조금씩 어긋나게(자연스럽게).
        [NoAutoStaticsCleanup] // 바뀌지 않는 표라 빠른 Play에서 남아도 된다
        private static readonly double[] phase = { 0.0, 0.9, 1.7, 2.6, 3.4, 4.3, 5.2 };
        [NoAutoStaticsCleanup] // 바뀌지 않는 표
        private static readonly double[] radius = { 1.0, 0.8, 1.15, 0.9, 1.05, 0.85, 1.1 };

        /// <summary>
        /// 별 i의 자리: 몸 가운데 기준, 몸 너비·높이에 대한 비율(x는 ±0.65, y는 ±0.5 안팎).
        /// 위쪽 절반 별이 조금 더 위에 오도록 0.1 올린다(발밑 땅에 박혀 보이지 않게).
        /// </summary>
        public static void Offset(int i, double time, out double x, out double y)
        {
            int k = ((i % Count) + Count) % Count;
            double a = time / OrbitSeconds * Math.PI * 2 + phase[k];
            x = Math.Cos(a) * 0.65 * radius[k];
            y = Math.Sin(a) * 0.5 * radius[k] + 0.1;
        }

        /// <summary>별 i의 밝기 0~1(사인 곡선이라 갑자기 켜지지 않는다).</summary>
        public static double Twinkle(int i, double time)
        {
            int k = ((i % Count) + Count) % Count;
            return 0.5 + 0.5 * Math.Sin(time / TwinkleSeconds * Math.PI * 2 + phase[k] * 2);
        }

        /// <summary>밝기에 맞는 그림 크기 단계(0 작음 ~ 2 큼).</summary>
        public static int SizeOf(double twinkle)
        {
            if (twinkle > 0.66) return 2;
            if (twinkle > 0.33) return 1;
            return 0;
        }

        /// <summary>밝기에 맞는 그림 불투명도. 가장 어두워도 0.45라 늘 보인다(밤에도 별라비인 걸 안다).</summary>
        public static float AlphaOf(double twinkle)
        {
            return (float)(0.45 + 0.55 * twinkle);
        }
    }
}
