// 역할: 화면 판 겹침 검사·안내 빈자리 찾기(ScreenZones)를 검사한다.
// 붙이는 곳: 없음 (EditMode 테스트). 버그: 서식지 튜토리얼 안내 창이 달래기 장 꼭대기를 덮었다(가림 지적 반복).
using BrambleSong.Logic;
using NUnit.Framework;

namespace BrambleSong.Tests
{
    public class ScreenZonesTests
    {
        // 사용자 사진(2560×1440 게임 창, 배율 약 1.8) 자리를 화면 픽셀로 옮긴 달래기 화면.
        private static ScreenZones CalmScreen()
        {
            var z = new ScreenZones();
            z.Add(190, 140, 400, 100, 0, false);   // 왼쪽 위 서식지 이름 칸
            z.Add(645, 262, 335, 230, 0, false);   // 라비 정보 칸
            z.Add(1040, 260, 480, 1090, 0, false); // 나무 라디오 장(꼭대기~받침, 게이지 포함)
            z.Add(1580, 262, 340, 310, 0, false);  // 큰 그림 칸
            z.Add(1580, 1235, 340, 120, 0, false); // 알아낸 취향 칸
            return z;
        }

        [Test]
        public void OldHintSpotCoversCalmCabinet()
        {
            var z = CalmScreen();
            // 예전 자리: 보기 위 60(논리) = 화면 약 230, 가운데, 너비 약 750.
            Assert.IsTrue(z.Blocked(905, 230, 750, 50), "예전 안내 자리가 장을 덮는지 재현");
        }

        [Test]
        public void HintFindsSpotThatCoversNothing()
        {
            var z = CalmScreen();
            float x, y;
            bool found = z.FindFreeSpot(170, 125, 2220, 1250, 360, 80, 230, 12, 8, out x, out y);
            Assert.IsTrue(found);
            Assert.IsFalse(z.Blocked(x, y, 360, 80));
        }

        [Test]
        public void NestedSectionIsNotAnOverlap()
        {
            var z = new ScreenZones();
            z.Add(100, 100, 300, 300, 0, false);
            z.Add(120, 120, 100, 100, 0, false);
            Assert.AreEqual(-1, z.OverlapWithEarlier(1));
        }

        [Test]
        public void StraddlingPanelsAreReported()
        {
            var z = new ScreenZones();
            z.Add(100, 100, 300, 300, 0, false);
            z.Add(350, 120, 100, 100, 0, false);
            Assert.AreEqual(0, z.OverlapWithEarlier(1));
        }

        [Test]
        public void MenuOverHudIsNotReportedButFloatingHintIs()
        {
            var z = new ScreenZones();
            z.Add(100, 100, 300, 300, 0, false);
            z.Add(350, 120, 100, 100, -50, false); // 메뉴(다른 묶음)는 일부러 위에 뜬다
            Assert.AreEqual(-1, z.OverlapWithEarlier(1));
            z.Add(350, 120, 100, 100, -40, true);  // 떠 있는 안내는 HUD를 가리면 안 된다
            Assert.AreEqual(0, z.OverlapWithEarlier(2));
        }

        [Test]
        public void TooBigForViewIsNotFound()
        {
            var z = new ScreenZones();
            float x, y;
            Assert.IsFalse(z.FindFreeSpot(0, 0, 100, 100, 200, 20, 0, 4, 4, out x, out y));
        }
    
        [Test]
        public void ButtonPokingOutOfWindowIsSpill()
        {
            // 도감 창(0,0 400×300) 아래 끝에 걸친 키 안내(10,290 80×20)는 창을 뚫고 나간 것(12-17 지적).
            var z = new ScreenZones();
            z.Add(0, 0, 400, 300, 0, false);
            Assert.AreEqual(0, z.Spill(10, 290, 80, 20, 0));
        }

        [Test]
        public void TextInsideWindowOrOnWorldIsFine()
        {
            var z = new ScreenZones();
            z.Add(0, 0, 400, 300, 0, false);
            Assert.AreEqual(-1, z.Spill(10, 270, 80, 20, 0));   // 창 안
            Assert.AreEqual(-1, z.Spill(500, 500, 80, 20, 0));  // 창과 안 겹치는 세계 위 글
            Assert.AreEqual(-1, z.Spill(10, 290, 80, 20, -50)); // 다른 묶음(메뉴)은 견주지 않는다
        }

        [Test]
        public void TextCrossingInnerSectionIsSpill()
        {
            // 목록 칸(10,10 150×200)에서 옆 자세히 칸으로 넘어간 글도 넘침: 창 안이어도 칸을 걸치면 잡는다.
            var z = new ScreenZones();
            z.Add(0, 0, 400, 300, 0, false);
            z.Add(10, 10, 150, 200, 0, false);
            Assert.AreEqual(1, z.Spill(120, 100, 80, 16, 0));
        }

        [Test]
        public void TextInsideTopWindowIgnoresWindowUnderneath()
        {
            // 저장 칸 화면(0,0 520×400)이 타이틀 메뉴 판(150,100 240×240) 위에 뜬다. 저장 화면 안의 글이 아래 메뉴 판을 걸쳐도 넘침이 아니다.
            var z = new ScreenZones();
            z.Add(150, 100, 240, 240, 0, false);
            z.Add(0, 0, 520, 400, 0, false);
            Assert.AreEqual(-1, z.Spill(110, 300, 280, 16, 0));
        }
    
        [Test]
        public void WindowOnNewBackdropLayerDoesNotOverlapOldWindow()
        {
            // 저장 칸 화면(어두운 막 위)이 타이틀 메뉴 판과 걸쳐도 "화면겹침"이 아니다(일지에 잘못 적힌 겹침).
            var z = new ScreenZones();
            z.Add(1036, 680, 488, 492, -50, false);
            z.NewLayer();
            z.Add(760, 362, 1040, 716, -50, false);
            Assert.AreEqual(-1, z.OverlapWithEarlier(1));
            Assert.AreEqual(-1, z.Spill(1100, 1100, 300, 30, -50), "아래 겹의 판과는 넘침도 따지지 않는다");
            // 같은 겹 안의 두 창은 여전히 잡는다.
            z.Add(1700, 300, 200, 200, -50, false);
            Assert.AreEqual(1, z.OverlapWithEarlier(2));
        }

        [Test]
        public void NoFreeSpotPicksLeastCoveredInsteadOfBottom()
        {
            // 달래기 장·옆 칸이 화면을 거의 덮으면 안내를 맨 아래(키 판 위)에 두던 버그(12-17 일지).
            var z = new ScreenZones();
            z.Add(0, 600, 1000, 120, 0, false);   // 아래 키 판(넓게)
            z.Add(300, 0, 700, 600, 0, false);    // 오른쪽 큰 장
            z.Add(0, 0, 300, 560, 0, false);      // 왼쪽 칸
            float x, y;
            Assert.IsFalse(z.FindFreeSpot(0, 0, 1000, 720, 200, 60, 650, 8, 4, out x, out y));
            z.LeastCoveredSpot(0, 0, 1000, 720, 200, 60, 8, 4, out x, out y);
            Assert.Less(z.CoveredArea(x, y, 200, 60), z.CoveredArea(400, 652, 200, 60), "맨 아래보다 덜 가려야 한다");
        }

        [Test]
        public void KeyHintKnowsWhetherAPanelIsBehindIt()
        {
            // 키 안내 글은 어두운 색이라 창 밖(밤 화면·막 위)에서는 작은 종이를 깐다. 창 안인지 이 함수로 가린다.
            var z = new ScreenZones();
            z.Add(100, 100, 400, 300, 0, false);
            Assert.IsTrue(z.Covered(120, 360, 80, 20, 0), "창 안");
            Assert.IsFalse(z.Covered(20, 500, 80, 20, 0), "창 밖");
            Assert.IsFalse(z.Covered(450, 360, 80, 20, 0), "반만 걸치면 창 안이 아니다");
            Assert.IsFalse(z.Covered(120, 360, 80, 20, -50), "다른 화면 묶음의 창은 치지 않는다");
            z.NewLayer();
            Assert.IsFalse(z.Covered(120, 360, 80, 20, 0), "어두운 막 아래 깔린 창은 치지 않는다");
        }
}
}
