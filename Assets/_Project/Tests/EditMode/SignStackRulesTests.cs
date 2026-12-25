// 역할: 마을 이름표 자리 고르기(SignStackRules) 테스트: 겹치면 위로 비키고, 화면 끝에서는 안으로 당긴다.
// 왜: "지을 곳" 이름표가 공사 터·옆 이름표와 겹쳐 보인 지적(12-18) 뒤 다시 겹치지 않게 지킨다.
using BrambleSong.Logic;
using NUnit.Framework;

namespace BrambleSong.Tests
{
    public class SignStackRulesTests
    {
        [Test]
        public void OverlappingSignsStackUpward()
        {
            var cx = new[] { 100f, 130f };
            var bottom = new[] { 200f, 205f };
            var w = new[] { 80f, 80f };
            var left = new float[2];
            SignStackRules.Resolve(cx, bottom, w, 15f, new[] { true, true }, 0f, 960f, 2f, left);
            // 두 번째는 첫 번째 위(작은 y)로 올라가 세로로 겹치지 않는다.
            Assert.LessOrEqual(bottom[1], bottom[0] - 15f - 2f + 0.01f);
        }

        [Test]
        public void SeparateSignsStayPut()
        {
            var cx = new[] { 100f, 400f };
            var bottom = new[] { 200f, 205f };
            var left = new float[2];
            SignStackRules.Resolve(cx, bottom, new[] { 80f, 80f }, 15f, new[] { true, true }, 0f, 960f, 2f, left);
            Assert.AreEqual(205f, bottom[1]);
            Assert.AreEqual(60f, left[0], 0.01f);
        }

        [Test]
        public void SignsAreClampedInsideScreen()
        {
            var cx = new[] { 10f, 950f };
            var bottom = new[] { 200f, 200f };
            var w = new[] { 100f, 100f };
            var left = new float[2];
            SignStackRules.Resolve(cx, bottom, w, 15f, new[] { true, true }, 0f, 960f, 2f, left);
            Assert.GreaterOrEqual(left[0], 0f);
            Assert.LessOrEqual(left[1] + w[1], 960f);
        }

        [Test]
        public void InactiveSignsIgnored()
        {
            var cx = new[] { 100f, 100f };
            var bottom = new[] { 200f, 200f };
            var left = new float[2];
            SignStackRules.Resolve(cx, bottom, new[] { 80f, 80f }, 15f, new[] { false, true }, 0f, 960f, 2f, left);
            Assert.AreEqual(200f, bottom[1]);
        }

        /// <summary>화면 왼쪽으로 당겨진 공방 이름표가 "목동 Lv" 칸을 덮던 버그. 떨어져 있는 이름표는 그대로 보인다.</summary>
        [Test]
        public void SignUnderHudPanelRests()
        {
            var hud = new ScreenZones();
            hud.Add(14, 80, 390, 50, ScreenZones.HudGroup, false);
            var left = new[] { 6f, 600f };
            var bottom = new[] { 106f, 106f };
            var width = new[] { 346f, 300f };
            var active = new[] { true, true };
            SignStackRules.HideUnderHud(hud, left, bottom, width, 36, active);
            Assert.IsFalse(active[0]);
            Assert.IsTrue(active[1]);
        }

        /// <summary>게시판 이름표가 곁에 선 소소 얼굴과 느낌표를 덮던 버그. 옆으로 떨어진 이름표는 그대로 둔다.</summary>
        [Test]
        public void SignLiftsOverFaceAndQuestMark()
        {
            var left = new[] { 100f, 600f };
            var bottom = new[] { 300f, 300f };
            var width = new[] { 200f, 100f };
            // 이름표 0이 사람 0 위로 오르면 그 위의 사람 1에 걸린다: 한 번 더 오른다. 사람 2는 마을에 없다.
            SignStackRules.LiftOverPeople(left, bottom, width, 36, new[] { true, true }, 4,
                new[] { 250f, 90f, 600f }, new[] { 270f, 200f, 250f }, new[] { 60f, 40f, 0f }, new[] { 70f, 50f, 0f });
            Assert.AreEqual(196f, bottom[0]);
            Assert.AreEqual(300f, bottom[1]);
        }

        /// <summary>실제 마을 배치로 계산한 게시판 이름표 자리(화면 배율 1, 1타일 = 32픽셀, y는 아래로).</summary>
        private static void BoardSign(float width, out float left, out float bottom)
        {
            const float px = 32f, h = 18f, gapAboveArt = 0.3f;
            NewArtAtlasTable.Entry board = default, soso = default;
            foreach (var e in VillageAtlasTable.Entries) if (e.Key == "village.board") board = e;
            foreach (var e in NeighborAtlasTable.Entries) if (e.Key == "neighbor.soso.idle.0") soso = e;
            var foot = VillageLayout.Footprint(VillageSpot.Board);
            float nx, ny;
            NeighborRules.PositionOf(NeighborId.Soso, out nx, out ny);
            float head = (nx + NeighborHeadRules.OffsetX((int)NeighborId.Soso)) * px, half = NeighborHeadRules.HalfWidth * px;
            const float mark = 40f; // NeighborQuestMarker.TotalHeight
            float center = foot.CenterX * px; // 목동이 게시판 앞에 선 화면(가로 960)
            var cx = new[] { center };
            var b = new[] { -(foot.Y + gapAboveArt) * px - board.H };
            var l = new float[1];
            var w = new[] { width };
            var on = new[] { true };
            float[] pl = { head - half }, pt = { -ny * px - soso.H - mark }, pw = { half * 2 }, ph = { soso.H * 0.6f + mark };
            SignStackRules.Resolve(cx, b, w, h, on, center - 480f, center + 480f, 2f, l);
            float before = b[0];
            SignStackRules.SlideBesidePeople(cx, l, b, w, h, on, 2f, 16f, center - 480f, center + 480f, pl, pt, pw, ph);
            SignStackRules.LiftOverPeople(l, b, w, h, on, 2f, pl, pt, pw, ph);
            Assert.AreEqual(before, b[0], "이름표가 게시판에서 떠올라 뒤쪽 나무에 걸린다");
            Assert.LessOrEqual(l[0] + width, pl[0], "소소 느낌표를 덮는다");
            left = l[0];
            bottom = b[0];
        }

        /// <summary>"끝낸 의뢰 2개"가 느낌표를 피하려다 큰 나무 줄기 위에 떠 있던 버그.</summary>
        [TestCase(84f)]   // 끝낸 의뢰 2개
        [TestCase(150f)]  // 가장 긴 글(의뢰 + 보상)
        public void BoardSignStaysRightAboveTheBoard(float width)
        {
            if (!NewArtRules.VillageEnabled || !NewArtRules.NeighborsEnabled) Assert.Ignore("새 화풍이 꺼져 있다");
            float left, bottom;
            BoardSign(width, out left, out bottom);
            float center = VillageLayout.Footprint(VillageSpot.Board).CenterX * 32f;
            Assert.IsTrue(left < center - 16f && left + width > center + 16f, "게시판 위에 있어야 한다");
        }

        /// <summary>옆으로 비킬 자리가 없으면 그대로 두고 위로 올리는 쪽에 맡긴다.</summary>
        [Test]
        public void SignDoesNotSlideAwayFromItsOwnArt()
        {
            var left = new[] { 100f };
            SignStackRules.SlideBesidePeople(new[] { 150f }, left, new[] { 300f }, new[] { 100f }, 18f, new[] { true }, 2f, 16f, 0f, 960f,
                new[] { 130f }, new[] { 270f }, new[] { 40f }, new[] { 70f });
            Assert.AreEqual(100f, left[0]);
        }
    }
}
