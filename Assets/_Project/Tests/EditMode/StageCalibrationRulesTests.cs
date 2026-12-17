// 역할: 무대를 지은 뒤 박자 맞춰 보기를 한 번 띄우는 규칙(StageCalibrationRules)을 검사한다.
// 붙이는 곳: 없음 (EditMode 테스트).
using BrambleSong.Logic;
using NUnit.Framework;

namespace BrambleSong.Tests
{
    public class StageCalibrationRulesTests
    {
        [Test]
        public void AsksOnceAfterStageIsBuilt()
        {
            Assert.IsFalse(StageCalibrationRules.ShouldAsk(false, false, false, false, false, false, 5), "무대를 짓기 전에는 묻지 않는다");
            Assert.IsTrue(StageCalibrationRules.ShouldAsk(true, false, false, false, false, false, 5), "지은 뒤 처음 열면 묻는다");
            Assert.IsFalse(StageCalibrationRules.ShouldAsk(true, true, false, false, false, false, 5), "한 번 물었으면 다시 묻지 않는다");
        }

        [Test]
        public void SkippedTutorialIsNotAsked()
        {
            // 튜토리얼을 건너뛴 사람은 무대에서 따로 묻지 않는다(사용자 12-17).
            Assert.IsFalse(StageCalibrationRules.ShouldAsk(true, false, true, false, false, false, 5));
        }

        [Test]
        public void WaitsForHelpCardAndOtherScreens()
        {
            Assert.IsFalse(StageCalibrationRules.ShouldAsk(true, false, false, true, false, false, 5), "도움말 카드가 먼저");
            Assert.IsFalse(StageCalibrationRules.ShouldAsk(true, false, false, false, true, false, 5), "다른 화면이 떠 있으면 기다린다");
            Assert.IsFalse(StageCalibrationRules.ShouldAsk(true, false, false, false, false, true, 5), "공연 중에는 묻지 않는다");
            Assert.IsFalse(StageCalibrationRules.ShouldAsk(true, false, false, false, false, false, 0.1), "창이 막 열렸을 때는 카드가 올라올 틈을 준다");
        }
    }
}
