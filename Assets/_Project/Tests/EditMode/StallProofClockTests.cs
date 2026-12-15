// 역할: dspTime(소리 장치 시계)이 멈춰도 달래기 판정 시계가 흐르는지 확인한다.
// 버그: 노래 테스트에서 dspTime이 멈추자 준비 숫자·노트가 안 나오고 키도 안 먹었다.
using BrambleSong.Logic;
using NUnit.Framework;

namespace BrambleSong.Tests
{
    public class StallProofClockTests
    {
        [Test]
        public void FollowsDspWhenItRuns()
        {
            var c = new StallProofClock();
            Assert.AreEqual(10.0, c.Sample(10.0, 100.0), 1e-9);
            Assert.AreEqual(10.5, c.Sample(10.5, 100.5), 1e-9);
            Assert.AreEqual(0.0, c.Offset, 1e-9);
            Assert.AreEqual(10.5, c.ToDsp(10.5), 1e-9);
        }

        [Test]
        public void AdvancesWithRealTimeWhenDspIsStuck()
        {
            var c = new StallProofClock();
            c.Sample(10.0, 100.0);
            // dspTime이 10.0에 멈춘 채 실제 시간만 2초 흐른다.
            double t = 10.0;
            for (int i = 1; i <= 120; i++) t = c.Sample(10.0, 100.0 + i / 60.0);
            Assert.Greater(t, 11.5, "멈춘 dspTime에 같이 멈추면 노트·준비 숫자가 안 움직인다");
            Assert.AreEqual(2.0 - StallProofClock.StallSeconds, t - 10.0, 0.02);
        }

        [Test]
        public void NeverGoesBackwardWhenDspResumes()
        {
            var c = new StallProofClock();
            c.Sample(10.0, 100.0);
            double stuck = c.Sample(10.0, 102.0);
            double resumed = c.Sample(10.02, 102.02);
            Assert.GreaterOrEqual(resumed, stuck);
            // 다시 흐르면 그 뒤로는 dspTime과 같은 빠르기로 간다.
            double later = c.Sample(11.02, 103.02);
            Assert.AreEqual(1.0, later - resumed, 1e-9);
            Assert.AreEqual(11.02, c.ToDsp(later), 1e-9);
        }

        [Test]
        public void ShortDspStepsAreNotTreatedAsStall()
        {
            var c = new StallProofClock();
            c.Sample(10.0, 100.0);
            // 평소 dspTime은 버퍼 단위로 계단처럼 오른다: 몇 프레임 같은 값이어도 멈춘 게 아니다.
            c.Sample(10.0, 100.016);
            c.Sample(10.0, 100.033);
            c.Sample(10.043, 100.05);
            Assert.AreEqual(0.0, c.Offset, 1e-9);
        }
    }
}
