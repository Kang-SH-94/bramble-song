// 역할: 아무것도 답하지 않으면 악기를 넣는 규칙 테스트. 어디에 쓰나: EditMode 테스트(Unity 없이 dotnet에서도 돈다).
using BrambleSong.Logic;
using NUnit.Framework;

namespace BrambleSong.Tests
{
    public class AutoLowerRulesTests
    {
        [Test]
        public void NothingAnswered_Lowers()
        {
            Assert.IsTrue(AutoLowerRules.ShouldLower(false, false, false, false, false));
        }

        [Test]
        public void AnythingAnswering_KeepsInstrument()
        {
            Assert.IsFalse(AutoLowerRules.ShouldLower(true, false, false, false, false), "합주 중");
            Assert.IsFalse(AutoLowerRules.ShouldLower(false, true, false, false, false), "사건이 받음");
            Assert.IsFalse(AutoLowerRules.ShouldLower(false, false, true, false, false), "덤불 등이 답함");
            Assert.IsFalse(AutoLowerRules.ShouldLower(false, false, false, true, false), "곡을 맞춰 가는 중");
            Assert.IsFalse(AutoLowerRules.ShouldLower(false, false, false, false, true), "숨은 라비 앞");
        }
    }
}
