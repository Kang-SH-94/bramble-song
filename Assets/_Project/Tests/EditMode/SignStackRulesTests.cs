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
    }
}
