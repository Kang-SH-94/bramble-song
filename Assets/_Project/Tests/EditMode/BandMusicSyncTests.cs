// 역할: 공연 박 시계를 음악 위치에 맞추는 규칙(BandMusicSync) 테스트.
// 붙이는 곳: 없음 (EditMode 테스트). 버그: 음악이 조금 늦게 시작해 노트·판정이 음악과 어긋났다(12-16 소감).
using BrambleSong.Logic;
using NUnit.Framework;

namespace BrambleSong.Tests
{
    public class BandMusicSyncTests
    {
        /// <summary>음악이 60ms 늦게 시작한 경우: 박 시계를 음악 쪽으로 옮기고 나면 어긋남이 사라진다.</summary>
        [Test]
        public void LateMusicPullsClockToMusic()
        {
            var sync = new BandMusicSync();
            double startShift = 0; // 박 시계 시작점에 더해진 값(startClock -= move)
            double late = 0.06;
            for (int f = 0; f < 600; f++)
            {
                double clock = 0.5 + f / 60.0;
                double song = clock - startShift;
                double music = clock - late;
                startShift += sync.Measure(song, music) * -1; // startClock -= move → song = clock - startClock 가 move만큼 커진다
            }
            // 마지막 위치에서 박 시계와 음악 차이
            double lastClock = 0.5 + 599 / 60.0;
            double diff = (lastClock - late) - (lastClock - startShift);
            Assert.Less(System.Math.Abs(diff), BandMusicSync.Deadband + 0.002, "음악과 박 시계가 맞아야 한다");
        }

        [Test]
        public void SmallJitterIsIgnored()
        {
            var sync = new BandMusicSync();
            for (int f = 0; f < 300; f++)
            {
                double song = 1 + f / 60.0;
                double jitter = (f % 2 == 0 ? 1 : -1) * 0.005; // 소리 버퍼 계단
                Assert.AreEqual(0, sync.Measure(song, song + jitter), 1e-12);
            }
        }

        [Test]
        public void NoMeasureDuringWarmUpOrWildValues()
        {
            var sync = new BandMusicSync();
            for (int i = 0; i < 20; i++) Assert.AreEqual(0, sync.Measure(0.1, 0.3), 1e-12, "시작 직후는 재지 않는다");
            for (int i = 0; i < 20; i++) Assert.AreEqual(0, sync.Measure(5, 9), 1e-12, "말이 안 되게 큰 차이는 버린다");
        }
    }
}
