// 역할: 악기를 넣으면 머리 위 연주 기록을 바로 지우는지 테스트. 어디에 쓰나: EditMode 테스트(Unity 없이 dotnet에서도 돈다).
using BrambleSong.Logic;
using NUnit.Framework;

namespace BrambleSong.Tests
{
    public class PlayFeedbackRulesTests
    {
        [Test]
        public void LoweredInstrumentHidesHeadFeedback()
        {
            Assume.That(PlayFeedbackRules.HideWhenLowered);
            // 악기를 넣은 뒤 기록이 남아 안내 말풍선과 겹치던 버그
            Assert.IsFalse(PlayFeedbackRules.Visible(false));
            Assert.IsTrue(PlayFeedbackRules.Visible(true));
        }
    }
}
