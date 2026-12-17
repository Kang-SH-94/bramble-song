// 역할: "몸 전체가 화면에 보이는지" 판정 테스트. 어디에 쓰나: EditMode 테스트(Unity 없이 dotnet에서도 돈다).
using BrambleSong.Logic;
using NUnit.Framework;

namespace BrambleSong.Tests
{
    public class ViewRulesTests
    {
        // 화면: 카메라 (0,0), 반너비 15, 반높이 8.44(타일). 라비 몸 2×2.
        private static bool Seen(float x, float y) { return ViewRules.FullyInView(x, y, 2, 2, 0, 0, 15, 8.44f); }

        [Test]
        public void BodyCutAtTopIsNotSeen()
        {
            // 무리가 화면 위 끝에서 걸어 들어올 때: 발은 화면 안(위 끝 1칸 아래)이지만 몸 위쪽이 잘려 있다 → 아직 알리지 않는다(재발 버그).
            Assert.IsFalse(Seen(0, 7.4f));
            Assert.IsFalse(Seen(0, 8.44f - ViewRules.TopInset - 1.9f), "몸 꼭대기가 HUD 띠에 걸치면 안 보인 것");
            Assert.IsTrue(Seen(0, 8.44f - ViewRules.TopInset - 2.1f));
        }

        [Test]
        public void EdgesAndBottomStrip()
        {
            Assert.IsTrue(Seen(0, 0));
            Assert.IsFalse(Seen(14.2f, 0), "옆 끝에 몸이 걸침");
            Assert.IsFalse(Seen(0, -8.44f + 0.5f), "아래 키 띠에 가림");
        }
    }
}
