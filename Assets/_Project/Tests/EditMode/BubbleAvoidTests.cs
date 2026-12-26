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
    
        [Test]
        public void GuideAndNoticesOnSameBushDoNotStack()
        {
            // 숨은 라비 안내와 덤불 알림 말풍선이 같은 덤불 위에 겹쳐 글이 섞인 지적(12-17 일지).
            // 그린 말풍선마다 자리를 적으면 다음 말풍선은 그 위로 비킨다.
            var a = new BubbleAvoidRules();
            a.Reserve(400, 300, 220, 26);            // E 키 말풍선
            float gy = a.PlaceY(380, 220, 373, 112, 0, 2);
            a.Reserve(380, gy, 373, 112);             // 숨은 라비 안내
            float ny = a.PlaceY(370, 230, 444, 86, 0, 2);
            a.Reserve(370, ny, 444, 86);              // 덤불 알림
            float my = a.PlaceY(390, 240, 300, 40, 0, 2);
            Assert.IsFalse(gy < 300 + 26 && gy + 112 > 300, "안내가 E 말풍선을 덮으면 안 된다");
            Assert.IsFalse(ny < gy + 112 && ny + 86 > gy, "알림이 안내를 덮으면 안 된다");
            Assert.IsFalse(my < ny + 86 && my + 40 > ny, "다음 알림이 앞 알림을 덮으면 안 된다");
        }

        [Test]
        public void CapacityHoldsHeadBoxesGuideAndAllNotices()
        {
            // 머리 위 칸(키 말풍선·연주 결과·박자 칸) + 숨은 라비 안내 + 알림 말풍선 모두를 적을 수 있어야 한다.
            Assert.GreaterOrEqual(BubbleAvoidRules.Capacity, 3 + 4 + 1 + WorldNoticeLog.Capacity);
        }

        [Test]
        public void NoticeNearTopGoesBelowFixedTopPanels()
        {
            // 화면 위쪽 덤불 알림이 왼쪽 위 정보 칸·레벨 칸을 덮었다(12-17 일지). 위로 못 가면 칸 아래로, 다른 말풍선도 피해서.
            var a = new BubbleAvoidRules();
            a.Reserve(16, 16, 472, 248);   // 왼쪽 위 정보 칸
            a.Reserve(500, 16, 392, 56);   // 레벨 칸
            a.Reserve(470, 80, 300, 60);   // 앞서 놓인 말풍선
            float y = a.PlaceY(445, 8, 444, 118, 8, 2);
            Assert.GreaterOrEqual(y, 264f + 2, "정보 칸 아래로 내려가야 한다");
            Assert.IsFalse(y < 140 && y + 118 > 80, "앞 말풍선과도 겹치면 안 된다");
        }

        [Test]
        public void GainPopupMovesAboveTrailBubble()
        {
            // 흔적 말풍선 뒤에 "갈대 +2" 알림이 가려졌다(사용자 지적, 12-17). 말풍선을 먼저 적으면 얻은 것 알림은 그 위로 간다.
            var a = new BubbleAvoidRules();
            a.Reserve(400, 300, 220, 60);            // 흔적 말풍선(목동 머리 위)
            float y = a.PlaceY(470, 320, 90, 36, 0, 2);
            Assert.LessOrEqual(y + 36 + 2, 300f, "알림이 말풍선 위에 와야 한다");
            a.Reserve(470, y, 90, 36);
            float y2 = a.PlaceY(480, 320, 90, 36, 0, 2);
            Assert.IsFalse(y2 < y + 36 && y2 + 36 > y, "알림끼리도 겹치지 않는다");
        }

        [Test]
        public void NoticeNeverLeavesTheScreenWhenPushedDown()
        {
            // 화면 맨 아래에서 띄운 알림이 머리 위 칸에 밀려 아래 키 띠 밑(화면 밖)까지 내려갔다(12-26 일지, 2560×1440).
            var a = new BubbleAvoidRules();
            a.Reserve(1700, 1240, 700, 100);
            float x = 1737, y = 1385;
            Assert.IsTrue(a.PlaceInside(ref x, ref y, 592, 113, 11, 11, 2549, 1349, 5));
            Assert.LessOrEqual(y + 113, 1349f, "키 띠 위에 있어야 한다");
            Assert.IsFalse(x < 2400 && x + 592 > 1700 && y < 1340 && y + 113 > 1240, "다른 칸과 겹치지 않는다");
        }

        [Test]
        public void ManyBubblesNearOneSpotNeverOverlap()
        {
            // 여우와 흙더미: 정보 칸·레벨 업 판·합주 칸·알림 셋이 한곳에 몰려 겹쳤다(사용자 지적 12-26). 960×540 화면.
            var a = new BubbleAvoidRules();
            var boxes = new System.Collections.Generic.List<float[]>();
            void Put(float x, float y, float w, float h)
            {
                Assert.IsTrue(a.PlaceInside(ref x, ref y, w, h, 4, 4, 956, 506, 2));
                foreach (var b in boxes)
                    Assert.IsFalse(x < b[0] + b[2] && x + w > b[0] && y < b[1] + b[3] && y + h > b[1], "칸끼리 겹치면 안 된다");
                Assert.IsTrue(x >= 4 && y >= 4 && x + w <= 956 && y + h <= 506, "화면 안에 있어야 한다");
                a.Reserve(x, y, w, h);
                boxes.Add(new[] { x, y, w, h });
            }
            Put(8, 8, 236, 110);    // 왼쪽 위 정보
            Put(250, 8, 196, 28);   // 레벨 칸
            Put(250, 42, 236, 48);  // 레벨 업 판
            Put(462, 42, 140, 56);  // 합주 칸
            for (int i = 0; i < 6; i++) Put(300 + i * 12, 60 + i * 5, 222, 42);
        }

        [Test]
        public void PlaceInsideKeepsAFreeSpot()
        {
            var a = new BubbleAvoidRules();
            a.Reserve(0, 0, 100, 100);
            float x = 300, y = 200;
            Assert.IsTrue(a.PlaceInside(ref x, ref y, 100, 40, 4, 4, 956, 506, 2));
            Assert.AreEqual(300f, x);
            Assert.AreEqual(200f, y);
        }

        [Test]
        public void CapacityAlsoHoldsGainPopups()
        {
            Assert.GreaterOrEqual(BubbleAvoidRules.Capacity, 3 + 4 + 1 + WorldNoticeLog.Capacity + GainPopupLog.MaxPopups);
        }
}
}
