// 역할: 화면 효과 나이 규칙(FxTiming)과 준비 화면 큰 그림 자세를 검사한다.
// 붙이는 곳: 없음 (EditMode 테스트).
// 버그 1: 서식지 시계가 다시 0부터 세면 지난 효과 나이가 음수가 되어 금빛 물결이 노트 길 전체를 불투명하게 덮었다.
// 버그 2: 준비 화면(세션 없음)에서 큰 그림 자세를 고르다 NullReferenceException이 나 그림과 그 뒤 화면이 안 그려졌다.
using BrambleSong.Logic;
using NUnit.Framework;

namespace BrambleSong.Tests
{
    public class FxTimingTests
    {
        [Test]
        public void NegativeAgeFromResetClockIsNotShown()
        {
            float cleanFxAt = 500f, nowInNewHabitat = 12f;
            float age = nowInNewHabitat - cleanFxAt;
            Assert.IsFalse(FxTiming.Alive(age, 1f));
            Assert.AreEqual(0f, FxTiming.Fade(age, 1f));
        }

        [Test]
        public void FadeStaysBetweenZeroAndOne()
        {
            for (float age = -5f; age < 2f; age += 0.05f)
            {
                float a = FxTiming.Fade(age, 1f);
                Assert.GreaterOrEqual(a, 0f);
                Assert.LessOrEqual(a, 1f);
            }
            Assert.AreEqual(1f, FxTiming.Fade(0f, 1f), 1e-6);
            Assert.AreEqual(0.5f, FxTiming.Fade(0.5f, 1f), 1e-6);
        }

        [Test]
        public void ReadyScreenWithoutSessionPicksAlertPose()
        {
            Assert.DoesNotThrow(() => PortraitPoseRules.ForCalm(null, 3.0));
            if (PortraitPoseRules.Enabled) Assert.AreEqual(PortraitPoseKind.Alert, PortraitPoseRules.ForCalm(null, 3.0));
        }
    }
}
