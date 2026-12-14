// 역할: 시간대·날씨·서식지에 맞는 주변광(2D 조명 Global Light) 색과 세기를 정한다.
// 붙이는 곳: 없음 (엔진 없는 규칙 코드). AmbientLightController가 이 값을 Light 2D에 넣는다.
// 어둠은 검은 판을 덮지 않고 주변광을 낮춰 만든다. 완전히 깜깜하게 하지 않는다(작업 규칙 10번).
namespace BrambleSong.Logic
{
    public struct AmbientLight
    {
        public float R, G, B;
        public float Intensity;

        public AmbientLight(float r, float g, float b, float intensity)
        {
            R = r; G = g; B = b; Intensity = intensity;
        }

        public static AmbientLight Lerp(AmbientLight a, AmbientLight b, float t)
        {
            if (t < 0f) t = 0f;
            if (t > 1f) t = 1f;
            return new AmbientLight(a.R + (b.R - a.R) * t, a.G + (b.G - a.G) * t, a.B + (b.B - a.B) * t,
                a.Intensity + (b.Intensity - a.Intensity) * t);
        }
    }

    public static class AmbientLightRules
    {
        /// <summary>벽 윤곽이 보이도록 남기는 가장 낮은 세기.</summary>
        public const float MinimumIntensity = 0.38f;

        public static AmbientLight For(TimeSlot time, Weather weather, HabitatId habitat)
        {
            AmbientLight a;
            switch (time)
            {
                // 아침: 살짝 노란 빛, 낮: 흰빛, 저녁: 주황 노을, 밤: 푸른 달빛
                case TimeSlot.Morning: a = new AmbientLight(1.00f, 0.95f, 0.85f, 0.95f); break;
                case TimeSlot.Day: a = new AmbientLight(1.00f, 1.00f, 1.00f, 1.00f); break;
                case TimeSlot.Evening: a = new AmbientLight(1.00f, 0.80f, 0.72f, 0.82f); break;
                default: a = new AmbientLight(0.58f, 0.68f, 0.95f, 0.55f); break;
            }
            if (weather == Weather.Rain) { a.R *= 0.88f; a.G *= 0.92f; a.Intensity *= 0.85f; }
            else if (weather == Weather.Fog) { a.R = a.R * 0.8f + 0.18f; a.G = a.G * 0.8f + 0.18f; a.B = a.B * 0.8f + 0.2f; a.Intensity *= 0.9f; }
            // 서식지마다 그곳만의 색과 명암 (작업 규칙 10번)
            switch (habitat)
            {
                case HabitatId.Spring: a.B = Clamp01(a.B * 1.05f); break;
                case HabitatId.Swamp: a.R *= 0.92f; a.B *= 0.9f; a.Intensity *= 0.92f; break;
                case HabitatId.Cave: a.R *= 0.9f; a.G *= 0.88f; a.Intensity *= 0.8f; break;
            }
            a.R = Clamp01(a.R); a.G = Clamp01(a.G); a.B = Clamp01(a.B);
            if (a.Intensity < MinimumIntensity) a.Intensity = MinimumIntensity;
            return a;
        }

        /// <summary>
        /// 마을에서 보이는 시간대. 마을은 "다음에 나갈 시간대"의 빛을 쓴다(0 아침 ~ 3 밤).
        /// 밤까지 다녀와 하루가 끝난 상태(4)는 밤으로 둔다.
        /// </summary>
        public static TimeSlot VillageSlot(int nextSlot)
        {
            if (nextSlot < 0) return TimeSlot.Morning;
            if (nextSlot > (int)TimeSlot.Night) return TimeSlot.Night;
            return (TimeSlot)nextSlot;
        }

        /// <summary>마을 주변광. 마을은 서식지가 아니므로 숲 공터(Glade)와 같은 기본 색을 쓴다.</summary>
        public static AmbientLight ForVillage(int nextSlot, Weather weather)
        {
            return For(VillageSlot(nextSlot), weather, HabitatId.Glade);
        }

        private static float Clamp01(float v)
        {
            return v < 0f ? 0f : (v > 1f ? 1f : v);
        }
    }
}
