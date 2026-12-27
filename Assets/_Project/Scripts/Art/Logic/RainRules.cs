// 역할: 빗줄기 하나의 움직임 규칙. 떨어질 땅 자리를 화면 전체에서 고르게 뽑고, 카메라가 움직이거나 뛰어도 늘 고르게 퍼져 있게 한다.
// 붙이는 곳: 없음(엔진 없는 계산). WeatherEffects가 줄기마다 부르고, RainRulesTests가 고른지 잰다.
// 왜: 예전에는 화면 위 끝에서 다시 떨어지면서 도중에 사라져, 빗줄기 절반이 화면 위쪽 4분의 1에 몰렸다(비가 일부에만 내린다는 지적, 사용자 12-28).
using System;

namespace BrambleSong.Logic
{
    /// <summary>빗줄기 하나. 그려지는 높이 = 땅 자리(Land) + 남은 높이(Left).</summary>
    public struct RainDrop
    {
        public float X, Land, Left;
        public float Y { get { return Land + Left; } }
    }

    public static class RainRules
    {
        /// <summary>한 줄기가 보이며 떨어지는 높이(칸). 짧으면 깜빡이는 점처럼, 길면 땅 어디에 닿는지 안 보인다.</summary>
        public const float FallHeight = 5f;
        /// <summary>바람에 살짝 기운 정도(떨어지는 빠르기의 배수).</summary>
        public const float Slant = 0.08f;

        /// <summary>비가 시작될 때의 줄기. 이미 내리던 것처럼 저마다 다른 높이에 둔다.</summary>
        public static RainDrop Start(Random rng, float xMin, float yMin, float width, float height)
        {
            var d = Land(rng, xMin, yMin, width, height);
            d.Left = (float)rng.NextDouble() * FallHeight;
            return d;
        }

        /// <summary>한 프레임 움직인다. 땅에 닿았으면 true이고 hitX·hitY가 닿은 자리다(그 자리에 물이 튄다).</summary>
        public static bool Step(ref RainDrop d, Random rng, float speed, float dt, float xMin, float yMin, float width, float height, out float hitX, out float hitY)
        {
            d.Left -= speed * dt;
            d.X -= speed * Slant * dt;
            hitX = d.X;
            hitY = d.Land;
            bool hit = d.Left <= 0f;
            if (hit)
            {
                d = Land(rng, xMin, yMin, width, height);
                d.Left = FallHeight;
            }
            // 카메라가 움직이면 벗어난 줄기를 반대쪽에서 들어오게 한다. 한 줄로 모으지 않아 카메라가 멀리 뛰어도 고르다.
            d.X = Wrap(d.X, xMin, width);
            d.Land = Wrap(d.Land, yMin - FallHeight, height + FallHeight);
            return hit;
        }

        // 화면 아래 바깥에도 떨어뜨려야 화면 맨 아래에도 지나가는 줄기가 있다
        private static RainDrop Land(Random rng, float xMin, float yMin, float width, float height)
        {
            return new RainDrop { X = xMin + (float)rng.NextDouble() * width, Land = yMin - FallHeight + (float)rng.NextDouble() * (height + FallHeight) };
        }

        private static float Wrap(float v, float min, float size)
        {
            if (v >= min && v < min + size) return v;
            float t = (v - min) / size;
            return min + (t - (float)Math.Floor(t)) * size;
        }
    }
}
