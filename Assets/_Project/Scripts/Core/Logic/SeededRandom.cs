// 역할: 씨앗(seed)이 같으면 같은 값이 나오는 난수. 날씨, 서식지 배치를 재현하려고 쓴다.
// 붙이는 곳: 없음 (엔진 없는 규칙 코드). UnityEngine.Random은 테스트에서 못 쓰므로 직접 만든다.
namespace BrambleSong.Logic
{
    /// <summary>테스트에서 바꿔 끼울 수 있게 난수를 인터페이스로 받는다.</summary>
    public interface IRandom
    {
        /// <summary>0 이상 1 미만.</summary>
        double NextDouble();
    }

    /// <summary>mulberry32 방식. 빠르고 상태가 정수 하나라 저장·재현이 쉽다.</summary>
    public sealed class SeededRandom : IRandom
    {
        private uint state;

        public SeededRandom(int seed)
        {
            state = unchecked((uint)seed);
        }

        public double NextDouble()
        {
            unchecked
            {
                state += 0x6D2B79F5;
                uint t = state;
                t = (t ^ (t >> 15)) * (t | 1);
                t ^= t + (t ^ (t >> 7)) * (t | 61);
                return (t ^ (t >> 14)) / 4294967296.0;
            }
        }

        public int Range(int minInclusive, int maxExclusive)
        {
            return minInclusive + (int)(NextDouble() * (maxExclusive - minInclusive));
        }
    }

    public static class DayRules
    {
        /// <summary>
        /// 그날의 날씨. 첫날은 늘 맑음(처음 하는 사람이 솜털쥐를 만날 수 있게).
        /// 같은 날짜면 언제 불러도 같은 날씨가 나온다.
        /// </summary>
        public static Weather WeatherOf(int day)
        {
            if (day <= 1) return Weather.Sun;
            var rng = new SeededRandom(unchecked(day * 48271));
            return (Weather)(int)(rng.NextDouble() * 3);
        }
    }
}
