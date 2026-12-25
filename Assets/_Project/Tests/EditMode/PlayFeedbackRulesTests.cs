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

        [Test]
        public void StoneGuideMovesBelowTutorialHint()
        {
            // 튜토리얼 안내(아래 끝 y 100)가 돌 가락 칸(위 끝 y 16)을 덮던 버그: 안내 아래로 비킨다.
            Assert.AreEqual(108f, PlayFeedbackRules.TopGuideY(16f, 100f, 8f));
            // 안내가 없으면 원래 자리.
            Assert.AreEqual(16f, PlayFeedbackRules.TopGuideY(16f, -1f, 8f));
            // 안내가 원래 자리보다 위에서 끝나면 그대로.
            Assert.AreEqual(50f, PlayFeedbackRules.TopGuideY(50f, 20f, 8f));
        }

        [Test]
        public void StoneGuideMovesBelowTheLevelChipOnlyWhenItWouldCoverIt()
        {
            // 16:9(1920)에서 따라 부르기 칸(왼쪽 끝 785)이 목동 레벨 칸(오른쪽 끝 889, 아래 끝 70)을 덮던 버그.
            Assert.AreEqual(78f, PlayFeedbackRules.BelowTopLeftChip(16f, 785f, 889f, 70f, 8f));
            Assert.AreEqual(16f, PlayFeedbackRules.BelowTopLeftChip(16f, 1105f, 889f, 70f, 8f), "넓은 화면에서는 걸리지 않으니 그대로");
            Assert.AreEqual(108f, PlayFeedbackRules.BelowTopLeftChip(108f, 785f, 889f, 70f, 8f), "이미 아래면 그대로");
            Assert.AreEqual(16f, PlayFeedbackRules.BelowTopLeftChip(16f, 785f, 0f, 0f, 8f), "레벨 칸이 없으면 그대로");
        }
    }
}
