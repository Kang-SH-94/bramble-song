// 역할: 출력 지연 어림과 소리 맞춤 나머지 계산 테스트.
// 붙이는 곳: 없음 (EditMode 테스트). 시험 소감: 가이드음·몸짓·내가 친 음이 서로 어긋나게 느껴졌다(출력 지연 미보정).
using BrambleSong.Logic;
using NUnit.Framework;

namespace BrambleSong.Tests
{
    public class AudioLatencyRulesTests
    {
        [Test]
        public void EstimateFromBuffers()
        {
            Assert.AreEqual(1024.0 * 4 / 48000, AudioLatencyRules.Estimate(1024, 4, 48000), 1e-9);
            Assert.AreEqual(256.0 * 4 / 48000, AudioLatencyRules.Estimate(256, 4, 48000), 1e-9);
        }

        [Test]
        public void BadValuesGiveZeroAndHugeValuesAreCapped()
        {
            Assert.AreEqual(0, AudioLatencyRules.Estimate(0, 4, 48000));
            Assert.AreEqual(0, AudioLatencyRules.Estimate(256, 4, 0));
            Assert.AreEqual(AudioLatencyRules.MaxSeconds, AudioLatencyRules.Estimate(8192, 8, 8000));
        }

        [Test]
        public void CalibrationStoresOnlyTheRestAfterAutoLatency()
        {
            // 잰 전체 지연 60ms, 자동 21ms → 옵션에는 39ms. 판정 때 다시 더하면 60ms로 같아진다(두 번 더하지 않는다).
            int stored = AudioLatencyRules.ResidualMs(60, 0.021);
            Assert.AreEqual(39, stored);
            Assert.AreEqual(60, stored + 21);
        }
    }
}
