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

        // 부름은 멀리서도 되는데 카드는 덤불 바로 곁에서만 떠서 세 번째 라비에서야 나왔다(사용자 지적 12-26).
        [Test]
        public void CallCardComesBeforeTheFirstCall()
        {
            float call = (float)CallRules.Range;
            Assert.AreEqual(7f, HiddenIntroRules.SeenRange(true, false, 7f, call, 3.6f), "걷는 중: 덤불이 흔들리기 시작하는 거리");
            Assert.AreEqual(call, HiddenIntroRules.SeenRange(true, true, 7f, call, 3.6f), "악기를 꺼냈으면 부를 수 있는 거리 전부");
        }

        // "흔들리는 풀숲이 화면 외곽에 일부만 걸쳤을 때도 안 돼"(사용자 지적 12-26): 실제로 그린 HUD 칸에 조금이라도 가리면 안 보인 것이다.
        // 창 비율과 UI 배율을 바꿔 가며 본다.
        [TestCase(1280, 720, 1.33f)]
        [TestCase(1920, 1200, 2f)]
        [TestCase(2560, 1440, 2.67f)]
        [TestCase(3440, 1440, 2.67f)]
        public void BushUnderHudPanelIsNotSeen(int w, int h, float s)
        {
            var z = new ScreenZones();
            z.Add(8 * s, 8 * s, 150 * s, 90 * s, ScreenZones.HudGroup, false);           // 왼쪽 위 정보 칸
            z.Add(w - 208 * s, 8 * s, 200 * s, 60 * s, 5, true);                         // 오른쪽 위 튜토리얼 안내
            z.Add(w * 0.5f, h * 0.5f, 80 * s, 20 * s, ScreenZones.HudGroup, false);      // 물건을 따라다니는 이름표
            float edge = ViewRules.PanelEdge * s, b = 64 * s;
            Assert.IsTrue(z.HiddenByEdgePanel(150 * s, 60 * s, b, b, 0, 0, w, h, edge), "정보 칸에 끝만 걸침");
            Assert.IsFalse(z.HiddenByEdgePanel(170 * s, 110 * s, b, b, 0, 0, w, h, edge), "칸 옆에 다 보임");
            Assert.IsTrue(z.HiddenByEdgePanel(w - 100 * s, 50 * s, b, b, 0, 0, w, h, edge), "안내 창에 가림");
            Assert.IsFalse(z.HiddenByEdgePanel(w * 0.5f, h * 0.5f, b, b, 0, 0, w, h, edge), "이름표는 가린 것으로 치지 않는다");
        }
    }
}
