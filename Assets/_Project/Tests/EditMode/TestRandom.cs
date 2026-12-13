// 역할: 테스트용 난수. 정해 둔 값을 차례로 돌려준다.
using BrambleSong.Logic;

namespace BrambleSong.Tests
{
    public sealed class FixedRandom : IRandom
    {
        private readonly double[] values;
        private int index;

        public FixedRandom(params double[] values)
        {
            this.values = values.Length > 0 ? values : new[] { 0.5 };
        }

        public double NextDouble()
        {
            double v = values[index % values.Length];
            index++;
            return v;
        }
    }
}
