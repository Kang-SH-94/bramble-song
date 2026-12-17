// 역할: 지나가는 무리를 꾀었을 때 가끔 나오는 덤(한 마리 남기·숨은 자리 힌트) 확률 테스트. 어디에 쓰나: EditMode 테스트(Unity 없이 dotnet에서도 돈다).
using BrambleSong.Logic;
using NUnit.Framework;

namespace BrambleSong.Tests
{
    public class HerdBonusTests
    {
        [Test]
        public void BonusesFollowTheirChances()
        {
            var both = HabitatEventRules.RollHerdBonus(new FixedRandom(0.1, 0.1));
            Assert.IsTrue(both.Straggler); Assert.IsTrue(both.Hint);
            var none = HabitatEventRules.RollHerdBonus(new FixedRandom(0.9, 0.9));
            Assert.IsFalse(none.Straggler); Assert.IsFalse(none.Hint);
            var hintOnly = HabitatEventRules.RollHerdBonus(new FixedRandom(0.3, 0.3));
            Assert.IsFalse(hintOnly.Straggler, "0.3은 한 마리 남기(25%) 밖");
            Assert.IsTrue(hintOnly.Hint, "0.3은 힌트(40%) 안");
        }

        [Test]
        public void OverManyVisitsBothAppearSometimesNotAlways()
        {
            // 랜덤성: 늘 나오지도, 안 나오지도 않는다.
            var rng = new SeededRandom(1234);
            int s = 0, h = 0, n = 2000;
            for (int i = 0; i < n; i++)
            {
                var b = HabitatEventRules.RollHerdBonus(rng);
                if (b.Straggler) s++;
                if (b.Hint) h++;
            }
            Assert.That(s / (double)n, Is.InRange(0.2, 0.3));
            Assert.That(h / (double)n, Is.InRange(0.35, 0.45));
        }
    }
}
