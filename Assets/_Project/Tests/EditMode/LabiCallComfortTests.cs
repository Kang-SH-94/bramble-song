// 역할: 라비 울음이 귀를 찌르는 높은 소리로 돌아가지 않는지 검사한다.
// 붙이는 곳: 없음 (EditMode 테스트). 버그: 늪불 정령 부름이 높은 종소리라 테이밍 내내 귀가 아팠다(12-26 소감).
using System;
using BrambleSong.Logic.Sound;
using NUnit.Framework;

namespace BrambleSong.Tests
{
    public class LabiCallComfortTests
    {
        /// <summary>소리의 대표 높이(Hz). 이웃 샘플의 차이가 클수록 높은 소리다. 푸리에 변환 없이 재는 간단한 방법.</summary>
        private static double Brightness(float[] s)
        {
            double diff = 0, sum = 0;
            for (int i = 1; i < s.Length; i++)
            {
                double d = s[i] - s[i - 1];
                diff += d * d;
                sum += s[i] * s[i];
            }
            return sum <= 0 ? 0 : Math.Sqrt(diff / sum) * SoundMath.SampleRate / (2 * Math.PI);
        }

        [TestCase("monster.gesture.wisp")]
        [TestCase("monster.call.wisp")]
        public void MarshwispCallIsLowAndSoft(string key)
        {
            bool found = false;
            foreach (var e in SoundBank.All())
            {
                if (e.Key != key) continue;
                found = true;
                double hz = Brightness(e.Render().Samples);
                Assert.Greater(hz, 100, key + " 소리가 비었다");
                // 테이밍에서는 몸짓에 따라 반음 7개까지 더 높여 튼다. 그때도 귀가 예민한 2000Hz 아래에 있어야 한다.
                Assert.Less(hz * Math.Pow(2, 7 / 12.0), 2000, key + " 소리가 너무 높다: " + hz.ToString("0") + "Hz");
            }
            Assert.IsTrue(found, key);
        }
    }
}
