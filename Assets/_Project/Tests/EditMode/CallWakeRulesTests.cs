// 역할: 부르는 라비가 지나간 자리의 풀이 금방, 부드럽게 가라앉는지 지킨다(오래 남아 이상하다는 지적 12-26).
using BrambleSong.Logic;
using NUnit.Framework;

namespace BrambleSong.Tests
{
    public class CallWakeRulesTests
    {
        [Test]
        public void GrassIsClearAtLabiAndGoneWithinOneTile()
        {
            Assert.AreEqual(1f, CallWakeRules.Show(0f, 0.5f), 0.001f);
            Assert.Less(CallWakeRules.Show(0.5f, 0.5f), 0.4f);
            Assert.AreEqual(0f, CallWakeRules.Show(1f, 0.5f));
            Assert.AreEqual(0f, CallWakeRules.Show(-1f, 0.5f));
        }

        [Test]
        public void TailFadesSmoothlyAndIsGoneWhenLabiStops()
        {
            for (float t = 0; t <= 1f; t += 0.05f)
            {
                float last = CallWakeRules.Show(0f, t);
                for (float d = 0.02f; d < 1f; d += 0.02f)
                {
                    float now = CallWakeRules.Show(d, t);
                    Assert.LessOrEqual(now, last + 0.0001f, "멀어질수록 옅어진다");
                    if (t < 0.7f) Assert.Less(last - now, 0.1f, "뚝 끊기지 않는다");
                    last = now;
                }
            }
            Assert.AreEqual(0f, CallWakeRules.Show(0.1f, 1f));
        }
    }
}
