// 역할: "테스터 버전" 스위치(TesterMode)를 껐을 때 테스터용 기능이 멈추고 저장은 그대로인지 검사한다.
// 스위치 밖에 남은 테스터용 코드는 tools/check_tester_switch.py가, 출시판 컴파일은 compile-check가 본다.
using System.Collections.Generic;
using BrambleSong.Logic;
using NUnit.Framework;

namespace BrambleSong.Tests
{
    public class TesterModeTests
    {
        private bool before;

        [SetUp] public void Remember() { before = TesterMode.On; }
        [TearDown] public void PutBack() { TesterMode.Set(before); } // 에디터에서 돌리면 메뉴로 고른 값을 되돌린다

        [Test]
        public void SwitchOffStopsStarterHeartsAndKeepsPlayersOwn()
        {
            var hearts = new List<int> { (int)BandSongId.MoonLullaby };
            var given = new List<int>();
            TesterMode.Set(false);
            Assert.IsFalse(StarterHearts.Give(hearts, given));
            CollectionAssert.AreEqual(new[] { (int)BandSongId.MoonLullaby }, hearts);
            Assert.IsEmpty(given, "끈 동안 넣었다고 적으면 다시 켰을 때 하트가 안 들어간다");
        }
    }
}
