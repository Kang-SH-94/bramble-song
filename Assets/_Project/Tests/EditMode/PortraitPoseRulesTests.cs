// 역할: 큰 라비 그림의 상황별 자세 고르기(PortraitPoseRules)를 검사한다.
// 왜: 자세가 잘못 고르면 오류 없이 엉뚱한 그림이 보인다(달래기 중 몸짓이 안 보이는 옆모습 대신 다른 그림 등).
using BrambleSong.Logic;
using NUnit.Framework;

namespace BrambleSong.Tests
{
    public class PortraitPoseRulesTests
    {
        [Test]
        public void CalmWaitsAlertThenShowsSideForGestures()
        {
            Assert.AreEqual(PortraitPoseKind.Alert, PortraitPoseRules.ForCalm(true, 99, 99));
            // 진행 중 기본은 옆모습: 몸짓(꼬리·앞발·귀·고개)이 부위 움직임으로 보여야 대답할 수 있다.
            Assert.AreEqual(PortraitPoseKind.Side, PortraitPoseRules.ForCalm(false, 99, 99));
            Assert.AreEqual(PortraitPoseKind.Side, PortraitPoseRules.ForCalm(false, -1, -1));
        }

        [Test]
        public void CleanAnswerShowsHappyForAWhile()
        {
            Assert.AreEqual(PortraitPoseKind.Happy, PortraitPoseRules.ForCalm(false, 99, 0));
            Assert.AreEqual(PortraitPoseKind.Happy, PortraitPoseRules.ForCalm(false, 99, PortraitPoseRules.HappySeconds - 0.01));
            Assert.AreEqual(PortraitPoseKind.Side, PortraitPoseRules.ForCalm(false, 99, PortraitPoseRules.HappySeconds));
        }

        [Test]
        public void FavoriteMelodySingsAndBeatsHappy()
        {
            Assert.AreEqual(PortraitPoseKind.Sing, PortraitPoseRules.ForCalm(false, 0.5, 0.5));
            Assert.AreEqual(PortraitPoseKind.Side, PortraitPoseRules.ForCalm(false, PortraitPoseRules.SingSeconds, 99));
            // 대기 중엔 무엇이 있었든 경계(새 판이 시작하기 전).
            Assert.AreEqual(PortraitPoseKind.Alert, PortraitPoseRules.ForCalm(true, 0.1, 0.1));
        }

        [Test]
        public void DexRelaxesAndLooksFrontAfterClick()
        {
            Assert.AreEqual(PortraitPoseKind.Relax, PortraitPoseRules.ForDex(99));
            Assert.AreEqual(PortraitPoseKind.Relax, PortraitPoseRules.ForDex(-1));
            Assert.AreEqual(PortraitPoseKind.Front, PortraitPoseRules.ForDex(0.2));
            Assert.AreEqual(PortraitPoseKind.Relax, PortraitPoseRules.ForDex(PortraitPoseRules.FrontSeconds));
        }

        [Test]
        public void FadeGoesFromZeroToOne()
        {
            Assert.AreEqual(0f, PortraitPoseRules.FadeIn(0));
            Assert.AreEqual(0.5f, PortraitPoseRules.FadeIn(PortraitPoseRules.FadeSeconds / 2), 1e-4);
            Assert.AreEqual(1f, PortraitPoseRules.FadeIn(PortraitPoseRules.FadeSeconds));
            Assert.AreEqual(1f, PortraitPoseRules.FadeIn(5));
        }

        [Test]
        public void EveryPoseButSideHasAFileName()
        {
            Assert.IsNull(PortraitPoseRules.FileName(PortraitPoseKind.Side));
            for (int i = 1; i <= 5; i++) Assert.IsNotNull(PortraitPoseRules.FileName((PortraitPoseKind)i));
        }
    }
}
