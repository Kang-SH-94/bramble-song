// 역할: 목동 레벨이 모자라면 경계가 더 오르고, 너무 모자라면 테이밍을 못 하는지 확인한다.
// 버그 재현: 첫 지역에서 ★5 폭풍매를 힘들게 싸우고도 테이밍하지 못했다(12-17 사용자 지적).
using BrambleSong.Logic;
using NUnit.Framework;

namespace BrambleSong.Tests
{
    public class TameLevelRulesTests
    {
        [Test]
        public void FierceLabiCannotBeTamedAtLevelOne()
        {
            Assert.IsFalse(TameLevelRules.CanTame(MonsterCatalog.Get("hawk").Grade, 1));
            Assert.IsTrue(TameLevelRules.CanTame(MonsterCatalog.Get("hawk").Grade, 5));
        }

        [Test]
        public void CommonLabiAreAlwaysFine()
        {
            Assert.AreEqual(0, TameLevelRules.Gap(1, 1));
            Assert.AreEqual(0, TameLevelRules.Gap(2, 1));
            Assert.AreEqual(1.0, TameLevelRules.AlertMultiplier(0));
        }

        [Test]
        public void AlertRisesFasterWhenLevelIsShort()
        {
            var even = new AlertModifiers();
            var shortBy2 = new AlertModifiers { LevelGap = 2 };
            Assert.AreEqual(1.0, even.Multiplier, 1e-9);
            Assert.AreEqual(1.7, shortBy2.Multiplier, 1e-9);
            var g = new AlertGauge();
            g.Add(10, shortBy2);
            Assert.AreEqual(17, g.Value, 1e-9);
        }

        [Test]
        public void EachHabitatsLabiCanBeTriedWhenItOpens()
        {
            // 서식지가 열리는 레벨(빈터 1, 샘가 3, 늪 5, 동굴 7)이면 그곳 ★1~4 라비는 시작은 할 수 있다.
            Assert.IsTrue(TameLevelRules.CanTame(4, 3));
            Assert.IsTrue(TameLevelRules.CanTame(3, 1));
            Assert.IsTrue(TameLevelRules.CanTame(5, 7));
            Assert.AreEqual(0, TameLevelRules.Gap(5, 7));
        }
    }
}
