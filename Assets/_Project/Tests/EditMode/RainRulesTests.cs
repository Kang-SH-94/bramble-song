// 역할: 비가 화면 전체에 고르게 내리는지 잰다. 가만히 있을 때, 걸을 때, 카메라가 멀리 뛴 바로 뒤, 여러 프레임 속도에서 모두 본다.
// 붙이는 곳: 없음(EditMode 테스트).
using System;
using BrambleSong.Logic;
using NUnit.Framework;

namespace BrambleSong.Tests
{
    public class RainRulesTests
    {
        private const float W = 34f, H = 19f, Speed = 9f;
        private const int Count = 4000; // 우연한 치우침이 아니라 규칙의 치우침을 보려고 많이 둔다

        private static void CheckEven(RainDrop[] drops, float x, float y, string what)
        {
            int[] cols = new int[4], rows = new int[4];
            int seen = 0;
            foreach (var d in drops)
            {
                if (d.Y < y || d.Y >= y + H) continue; // 화면 아래 바깥
                seen++;
                Assert.IsTrue(d.X >= x && d.X < x + W, what + " 옆으로 벗어남");
                cols[Math.Min(3, (int)((d.X - x) / W * 4))]++;
                rows[Math.Min(3, (int)((d.Y - y) / H * 4))]++;
            }
            for (int i = 0; i < 4; i++)
            {
                Assert.That(cols[i] / (float)seen, Is.InRange(0.2f, 0.3f), what + " 가로 " + i);
                Assert.That(rows[i] / (float)seen, Is.InRange(0.2f, 0.3f), what + " 세로 " + i);
            }
        }

        [TestCase(30, 0f, 0f)]
        [TestCase(60, 4f, 0f)]
        [TestCase(60, -4f, 0f)]
        [TestCase(165, 0f, 4f)]
        [TestCase(240, 0f, -4f)]
        public void RainCoversTheWholeScreenEvenly(int fps, float vx, float vy)
        {
            var rng = new Random(3);
            var drops = new RainDrop[Count];
            for (int i = 0; i < Count; i++) drops[i] = RainRules.Start(rng, 0f, 0f, W, H);
            CheckEven(drops, 0f, 0f, "시작하자마자");
            float x = 0f, y = 0f, dt = 1f / fps, hx, hy;
            for (int f = 0; f < fps * 3; f++)
            {
                x += vx * dt;
                y += vy * dt;
                for (int i = 0; i < Count; i++) RainRules.Step(ref drops[i], rng, Speed, dt, x, y, W, H, out hx, out hy);
            }
            CheckEven(drops, x, y, fps + "프레임");
            // 카메라가 멀리 뛰어도 한 줄로 모이지 않는다
            x += 41f;
            y += 27f;
            for (int i = 0; i < Count; i++) RainRules.Step(ref drops[i], rng, Speed, dt, x, y, W, H, out hx, out hy);
            CheckEven(drops, x, y, "카메라가 뛴 뒤");
        }
    }
}
