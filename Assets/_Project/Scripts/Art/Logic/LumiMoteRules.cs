// 역할: 루미(색 다른 변종 라비) 몸에서 피어오르는 빛 알갱이의 자리·밝기·색 계산(엔진 없는 규칙 코드).
// 붙이는 곳: 없음. Art/LumiMotes가 매 프레임 부른다.
// 왜: 사용자 12-19 승인 시안(mockups/star-grove/lumi-particles 1안): 작은 동그란 빛 알갱이 9개가
//     몸 여기저기서 하나씩 생겨 오로라 색(민트·하늘·연보라)으로 천천히 떠오르다 사라진다.
//     별라비(네 갈래 별이 몸 둘레를 돎)와 모양·움직임이 달라 헷갈리지 않는다.
//     알갱이마다 시작 시각을 고르게 어긋나게 두어 한꺼번에 켜지거나 꺼지지 않는다(작업 규칙 10번 눈 피로).
using System;

namespace BrambleSong.Logic
{
    public static class LumiMoteRules
    {
        /// <summary>한 마리에 동시에 떠 있는 알갱이 수(승인 시안 1안 = 9).</summary>
        public const int Count = 9;
        /// <summary>알갱이 하나가 생겨서 사라질 때까지의 초.</summary>
        public const double LifeSeconds = 1.6;
        /// <summary>사는 동안 떠오르는 높이(몸 높이에 대한 비율).</summary>
        public const double RiseOfHeight = 0.35;
        /// <summary>가장 밝을 때의 불투명도. 시안대로 은은하게 1보다 낮춘다.</summary>
        public const double PeakAlpha = 0.85;
        /// <summary>오로라 색 수(민트·하늘·연보라).</summary>
        public const int Colors = 3;

        /// <summary>알갱이 i의 나이 0~1과 몇 번째 삶인지(새로 생길 때마다 1 늘어 자리가 바뀐다).</summary>
        public static double Age(int i, double time, out long cycle)
        {
            int k = Wrap(i);
            double t = time / LifeSeconds + (double)k / Count; // 알갱이마다 1/9씩 어긋남
            double f = Math.Floor(t);
            cycle = (long)f;
            return t - f;
        }

        /// <summary>
        /// 알갱이 i의 자리: 몸 그림 발밑(피벗) 기준, 몸 너비·높이에 대한 비율.
        /// 생기는 자리는 몸 안쪽(너비 ±0.4, 높이 0.2~0.8)이라 몸에서 피어나 보인다. 조금씩 좌우로 흔들린다.
        /// </summary>
        public static void Offset(int i, double time, out double x, out double y)
        {
            long cycle;
            double a = Age(i, time, out cycle);
            int k = Wrap(i);
            double rx = Hash01(k, cycle, 1), ry = Hash01(k, cycle, 2);
            x = (rx * 2 - 1) * 0.4 + Math.Sin(a * Math.PI * 2 * 0.8 + k) * 0.04;
            y = 0.2 + ry * 0.6 + a * RiseOfHeight;
        }

        /// <summary>나이 a(0~1)의 불투명도. 사인 곡선이라 갑자기 켜지거나 꺼지지 않는다.</summary>
        public static float AlphaOf(double age)
        {
            if (age <= 0 || age >= 1) return 0f;
            return (float)(PeakAlpha * Math.Sin(age * Math.PI));
        }

        /// <summary>나이에 맞는 그림 크기 단계(0 작음, 1 큼). 한가운데 나이에 가장 크다.</summary>
        public static int SizeOf(double age)
        {
            return age > 0.25 && age < 0.75 ? 1 : 0;
        }

        /// <summary>알갱이 i의 이번 삶 색 번호(0 민트, 1 하늘, 2 연보라).</summary>
        public static int ColorOf(int i, double time)
        {
            long cycle;
            Age(i, time, out cycle);
            return (int)(((Wrap(i) + cycle) % Colors + Colors) % Colors);
        }

        private static int Wrap(int i) { return ((i % Count) + Count) % Count; }

        // 알갱이·삶·갈래로 정해지는 0~1 수. 메모리를 쓰지 않고, 같은 값을 넣으면 늘 같은 자리가 나온다.
        private static double Hash01(int k, long cycle, int salt)
        {
            unchecked
            {
                uint h = (uint)k * 0x9E3779B1u ^ (uint)cycle * 0x85EBCA77u ^ (uint)salt * 0xC2B2AE3Du;
                h ^= h >> 15; h *= 0x2C1B3C6Du; h ^= h >> 12; h *= 0x297A2D39u; h ^= h >> 15;
                return (h & 0xFFFFFF) / (double)0x1000000;
            }
        }
    }
}
