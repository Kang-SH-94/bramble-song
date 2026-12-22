// 역할: 폭풍의 밝기와 세기를 정한다: 하늘이 어두워지는 정도, 비·바람이 차오르는 차례, 번개 빛의 때와 세기.
// 붙이는 곳: 없음 (엔진 없는 규칙 코드). StormEffects(비·바람·번개 그림)와 AmbientLightController(화면 빛)가 부른다.
// 왜: 어둠은 검은 판이 아니라 주변 빛을 낮춰 만든다(작업 규칙 10번). 번개는 승인된 시안(12-22)의 "약하게" 세기이고 옵션에서 끌 수 있다.
//     한 번에 부드럽게 밝아졌다 1초에 걸쳐 가라앉고, 연달아 깜빡이지 않게 간격을 길게 둔다(눈 피로).
namespace BrambleSong.Logic
{
    public static class StormSkyRules
    {
        /// <summary>폭풍이 한창일 때의 빛 색(푸르고 어둡게). 이보다 어두운 밤에는 밤 색을 그대로 둔다.</summary>
        public const float DarkR = 0.40f, DarkG = 0.49f, DarkB = 0.66f;
        private const float LightR = 0.92f, LightG = 0.97f, LightB = 1f;
        /// <summary>번개 빛이 가장 밝을 때 섞이는 몫(시안의 "약하게").</summary>
        public const float LightningStrength = 0.28f;

        public const double RiseSeconds = 0.15, HoldSeconds = 0.2, FadeSeconds = 1.0;
        /// <summary>번개 사이 가장 짧은 간격(초).</summary>
        public const double MinGapSeconds = 5, MaxGapSeconds = 10;
        /// <summary>번개 빛 뒤 천둥소리까지(초). 조금 떨어진 곳에 친 느낌.</summary>
        public const double ThunderDelay = 0.9;

        /// <summary>폭풍이 다 차오르는 데 걸리는 시간과 걷히는 시간(초).</summary>
        public const double BuildSeconds = 7, ClearSeconds = 2.5;

        /// <summary>번개가 친 뒤 지난 시간(초)에 따른 빛 0~1.</summary>
        public static double Pulse(double age)
        {
            if (age < 0) return 0;
            if (age < RiseSeconds) return age / RiseSeconds;
            if (age < RiseSeconds + HoldSeconds) return 1;
            double k = 1 - (age - RiseSeconds - HoldSeconds) / FadeSeconds;
            return k <= 0 ? 0 : System.Math.Pow(k, 1.5);
        }

        private static double Ease(double k)
        {
            k = k < 0 ? 0 : k > 1 ? 1 : k;
            return k * k * (3 - 2 * k);
        }

        // 바람이 먼저 불고, 어두워지고, 비가 마지막에 온다(시안 순서).
        public static double Wind(double t) { return Ease(t / 3); }
        public static double Dark(double t) { return Ease((t - 0.3) / 4); }
        public static double Rain(double t) { return Ease((t - 3) / (BuildSeconds - 3)); }

        /// <summary>화면 빛 한 채널에 폭풍 어둠과 번개 빛을 얹는다. dark·light는 0~1.</summary>
        public static float Channel(float value, float darkTarget, float lightTarget, double dark, double light)
        {
            // 이미 더 어두우면(밤) 폭풍이라고 더 어둡게 하지 않는다: 길과 벽 윤곽은 늘 보여야 한다.
            float low = value < darkTarget ? value : darkTarget;
            double v = value + (low - value) * dark;
            v += (lightTarget - v) * light * LightningStrength;
            return (float)v;
        }

        public static void Apply(ref float r, ref float g, ref float b, double dark, double light)
        {
            r = Channel(r, DarkR, LightR, dark, light);
            g = Channel(g, DarkG, LightG, dark, light);
            b = Channel(b, DarkB, LightB, dark, light);
        }
    }
}
