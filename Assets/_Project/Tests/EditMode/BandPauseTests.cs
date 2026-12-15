// 역할: 공연 멈춤 규칙 테스트. 공연 테스트(타이틀 위 메뉴)에서 시작하자마자 멈추던 버그를 다시 일으키지 않는지 본다.
using BrambleSong.Logic;
using NUnit.Framework;

namespace BrambleSong.Tests
{
    public class BandPauseTests
    {
        [Test]
        public void TestScreenOverTitleDoesNotStopConcert()
        {
            var allowed = PauseReason.Title | PauseReason.Menu;
            Assert.IsFalse(BandPause.ShouldStop(PauseReason.Title | PauseReason.Menu, allowed), "공연 테스트가 스스로 건 일시정지로는 멈추지 않는다");
            Assert.IsTrue(BandPause.ShouldStop(PauseReason.Title | PauseReason.Menu | PauseReason.FocusLost, allowed), "창 포커스를 잃으면 멈춘다");
        }

        [Test]
        public void VillageConcertStopsOnAnyPause()
        {
            Assert.IsFalse(BandPause.ShouldStop(PauseReason.None, PauseReason.None));
            Assert.IsTrue(BandPause.ShouldStop(PauseReason.Menu, PauseReason.None), "마을에서 일시정지 메뉴를 열면 멈춘다");
            Assert.IsTrue(BandPause.ShouldStop(PauseReason.FocusLost, PauseReason.None));
            Assert.IsTrue(BandPause.ShouldStop(PauseReason.Tutorial, PauseReason.Title | PauseReason.Menu));
        }
    }
}
