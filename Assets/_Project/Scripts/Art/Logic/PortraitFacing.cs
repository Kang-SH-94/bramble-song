// 역할: 도감·달래기 큰 라비 그림(초상)이 어느 쪽을 보는지(오른쪽/왼쪽)와 돌아서는 동작을 시간으로 계산한다.
// 붙이는 곳: 없음 (엔진 없는 규칙 코드). RabiPortrait가 그릴 때 ScaleX를 받아 그림을 좌우로 뒤집거나 돌아서는 중간 모양(가로로 좁아짐)으로 그린다.
// 왜: 늘 같은 쪽만 보면 그림이 박제처럼 보인다(사용자 소감). 시작 방향을 칸마다 달리 하고, 가끔 주위를 둘러보듯 돌아선다.
using System;

namespace BrambleSong.Logic
{
    public static class PortraitFacing
    {
        /// <summary>기능 스위치(작업 규칙 9번): 끄면 예전처럼 늘 오른쪽만 본다.</summary>
        public static readonly bool Enabled = true;

        /// <summary>돌아서는 사이(초): 이 사이 어딘가에서 한 번 돈다. 너무 잦으면 어지럽고(눈 피로), 너무 드물면 안 보인다.</summary>
        public const double TurnGapMin = 7.0, TurnGapMax = 12.0;
        /// <summary>돌아서는 데 걸리는 시간(초). 그동안 그림 너비가 줄었다가 반대쪽으로 펴진다(뒤집힘이 툭 튀지 않게).</summary>
        public const double TurnLength = 0.35;

        /// <summary>
        /// t초(연출 시계)의 가로 배율: +1 = 오른쪽을 봄, -1 = 왼쪽을 봄, 그 사이 = 돌아서는 중.
        /// seed는 칸마다 다른 수(돌 때를 정함), startLeft는 처음에 왼쪽을 보는지. 같은 입력이면 늘 같은 값.
        /// </summary>
        public static float ScaleX(double t, int seed, bool startLeft)
        {
            float start = startLeft ? -1f : 1f;
            if (!Enabled) return 1f;
            if (t < 0) t = 0;
            double avg = (TurnGapMin + TurnGapMax) / 2;
            long cell = (long)Math.Floor(t / avg);
            // 칸 안에서 도는 때를 해시로 옮긴다: 칸 사이가 TurnGapMin~TurnGapMax처럼 고르지 않게 보인다.
            double turnAt = cell * avg + Unit(seed ^ (int)cell) * (avg - TurnLength);
            long turnsBefore = cell;                        // 앞 칸마다 한 번씩 돌았다
            float before = (turnsBefore & 1) == 0 ? start : -start;
            if (t < turnAt) return before;
            if (t >= turnAt + TurnLength) return -before;
            double u = (t - turnAt) / TurnLength;           // 0→1
            return before * (float)Math.Cos(u * Math.PI);   // +1 → 0 → -1: 몸을 돌리는 것처럼 좁아졌다 펴진다
        }

        /// <summary>처음 보는 쪽을 seed로 정한다(같은 seed면 같은 쪽).</summary>
        public static bool StartsLeft(int seed)
        {
            return Unit(seed ^ 0x5bd1e995) < 0.5;
        }

        private static double Unit(int seed)
        {
            unchecked
            {
                uint x = (uint)seed * 0x9E3779B1u + 0x7F4A7C15u;
                x ^= x >> 15; x *= 0x2C1B3C6Du; x ^= x >> 12; x *= 0x297A2D39u; x ^= x >> 15;
                return (x & 0xFFFFFF) / (double)0x1000000;
            }
        }
    }
}
