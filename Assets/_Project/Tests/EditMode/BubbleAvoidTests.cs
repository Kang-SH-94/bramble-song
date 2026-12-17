// 역할: 알림 말풍선이 상호작용 키 말풍선·연주 결과 줄을 가리지 않게 비키는 계산(BubbleAvoidRules) 테스트.
// 붙이는 곳: EditMode 테스트(Unity 없이 자동 검사에서 돈다).
using BrambleSong.Logic;
using NUnit.Framework;

namespace BrambleSong.Tests
{
    public class BubbleAvoidTests
    {
        [Test]
        public void NoticeOverPromptMovesAboveIt()
        {
            // 돌 알림 말풍선이 "E 돌의 노래 듣기" 말풍선과 같은 자리에 놓이던 버그(사용자 지적).
            var a = new BubbleAvoidRules();
            a.Reserve(100, 200, 120, 26);
            float y = a.PlaceY(110, 190, 150, 30, 0, 2);
            Assert.LessOrEqual(y + 30 + 2, 200f, "말풍선 아래 끝이 키 말풍선 위에 와야 한다");
        }

        [Test]
        public void StacksAboveEveryReservedBox()
        {
            var a = new BubbleAvoidRules();
            a.Reserve(100, 200, 120, 26);  // 키 말풍선
            a.Reserve(100, 160, 120, 36);  // 그 위 연주 결과 줄
            float y = a.PlaceY(110, 190, 150, 30, 0, 2);
            Assert.LessOrEqual(y + 32, 160f);
        }

        [Test]
        public void GoesBelowWhenNoRoomAbove()
        {
            var a = new BubbleAvoidRules();
            a.Reserve(100, 20, 120, 26);
            float y = a.PlaceY(110, 10, 150, 30, 4, 2);
            Assert.GreaterOrEqual(y, 48f);
        }

        [Test]
        public void UntouchedWhenNotOverlapping()
        {
            var a = new BubbleAvoidRules();
            a.Reserve(400, 200, 120, 26);
            Assert.AreEqual(190f, a.PlaceY(110, 190, 150, 30, 0, 2));
            a.Clear();
            Assert.AreEqual(0, a.Count);
        }
    }
}
