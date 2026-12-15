// 역할: 노래하는 돌은 맞힐 때까지 다시 불러 주는지(튜토리얼 같은 자리) 확인하는 테스트. 어디에 쓰나: EditMode 테스트.
using BrambleSong.Logic;
using NUnit.Framework;

namespace BrambleSong.Tests
{
    public class StoneRetryTests
    {
        [Test]
        public void StoneNeverGivesUpWhileRetrySwitchIsOn()
        {
            Assume.That(HabitatEventRules.StoneRetryUntilSuccess);
            for (int misses = 0; misses <= HabitatEventRules.StoneTries * 4; misses++)
                Assert.IsFalse(HabitatEventRules.StoneGivesUp(misses), misses + "번 틀려도 돌은 조용해지지 않는다");
        }

        [Test]
        public void WrongPauseIsLongEnoughToSeeTheRedCell()
        {
            Assert.GreaterOrEqual(HabitatEventRules.StoneWrongPause, 1.0);
        }
    }
}
