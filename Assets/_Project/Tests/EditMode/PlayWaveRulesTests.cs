// 역할: 연주 범위를 알리는 물결이 범위 끝까지 또렷이 가고 부드럽게 사라지는지 지킨다(점선 원이 시안과 달랐던 지적 12-26).
using BrambleSong.Logic;
using NUnit.Framework;

namespace BrambleSong.Tests
{
    public class PlayWaveRulesTests
    {
        [Test]
        public void WaveStaysVisibleNearTheEdgeThenDisappears()
        {
            Assert.Greater(PlayWaveRules.Alpha(PlayWaveRules.FadeFrom, 0, 1f), 0.35f, "범위 끝 가까이에서도 보여야 범위를 읽는다");
            Assert.AreEqual(0f, PlayWaveRules.Alpha(1f, 0, 1f), 0.001f);
            Assert.AreEqual(0f, PlayWaveRules.Alpha(0f, 0, 1f), 0.001f);
        }

        [Test]
        public void HoldingTheInstrumentShowsOneFaintWave()
        {
            Assert.Greater(PlayWaveRules.Alpha(0.5f, 0, 0f), 0.2f);
            Assert.Less(PlayWaveRules.Alpha(0.5f, 0, 0f), PlayWaveRules.Alpha(0.5f, 0, 1f));
            for (int i = 1; i < PlayWaveRules.Count; i++) Assert.AreEqual(0f, PlayWaveRules.Alpha(0.5f, i, 0f));
        }

        [Test]
        public void RingIsNotCutAtThePictureEdge()
        {
            var px = PlayWaveRules.Pixels();
            int n = PlayWaveRules.Size, max = 0;
            for (int i = 0; i < n; i++)
            {
                Assert.Less(px[i * 4 + 3], 24, "위 끝에서 잘리면 고리가 납작해 보인다");
                Assert.Less(px[(i * n) * 4 + 3], 24);
            }
            for (int i = 3; i < px.Length; i += 4) if (px[i] > max) max = px[i];
            Assert.Greater(max, 200);
        }
    }
}
