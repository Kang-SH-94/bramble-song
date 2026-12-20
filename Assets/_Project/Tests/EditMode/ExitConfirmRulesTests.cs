// 역할: 구역 이동 확인(ExitConfirmRules) 검사 — 첫 누름은 안내만, 같은 길에서 시간 안에 다시 눌러야 옮긴다.
using BrambleSong.Logic;
using NUnit.Framework;

namespace BrambleSong.Tests
{
    public class ExitConfirmRulesTests
    {
        [Test]
        public void SecondPressOnSameExitWithinWindowTravels()
        {
            Assert.IsTrue(ExitConfirmRules.IsConfirmed(true, 10f, 11f));
        }

        [Test]
        public void FirstPressOrOtherExitOrLatePressDoesNotTravel()
        {
            Assert.IsFalse(ExitConfirmRules.IsConfirmed(false, 10f, 11f), "다른 길");
            Assert.IsFalse(ExitConfirmRules.IsConfirmed(true, 10f, 10f + ExitConfirmRules.WindowSeconds + 0.1f), "너무 늦게");
            Assert.IsFalse(ExitConfirmRules.IsConfirmed(true, -100f, 0f), "처음(아직 안 누름)");
        }
    }
}
