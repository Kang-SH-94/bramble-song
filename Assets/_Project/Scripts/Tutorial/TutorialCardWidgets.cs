// 역할: 도움말 카드 장면 위에 게임 화면 표시를 작게 덧그린다 — "라비의 경계" 막대(차오르는 모습), 숨은 덤불 위 토막 칸(하나씩 차는 모습).
//       글로 "오른쪽 위 막대가…"라고 길게 쓰는 대신 그림으로 보여 주려고(사용자 "글자수는 줄이고 그림으로").
// 붙이는 곳: 없음 (TutorialCardScreen이 부른다). 어떤 장에 어떤 표시를 둘지는 Logic/TutorialArt 표(Widget)에 적는다.
// 모양은 서식지 HUD(HabitatScreen.DrawAlert·DrawHiddenGuide)와 같은 UiSkin 부품을 써서 게임에서 바로 알아보게 한다.
using BrambleSong.Localization;
using BrambleSong.Logic;
using BrambleSong.UI;
using UnityEngine;

namespace BrambleSong.Guide
{
    public static class TutorialCardWidgets
    {
        // 경계 막대 한 바퀴(초): 차오름 → 가득 → 내려감. 움직임은 부드럽게(깜빡임 없음, 작업 규칙 10번).
        private const float AlertRise = 4f, AlertHold = 1.2f, AlertFall = 1.2f;
        // 토막 칸: 칸 수와 한 칸 차는 간격(초). 칸 수는 그림 예시일 뿐이라 글에 숫자를 쓰지 않는다.
        private const int ExampleSlots = 3;
        private const float SlotStep = 1.1f;

        /// <param name="inner">장면 칸(화면 좌표)</param>
        /// <param name="s">UI 배율(논리 1 = 화면 s픽셀)</param>
        public static void Draw(TutorialArtScene scene, Rect inner, float s)
        {
            float now = Time.unscaledTime; // 카드가 떠 있는 동안 게임이 멈춰 있다
            if (scene.Widget == TutorialArtWidget.AlertBar) DrawAlertBar(inner, s, now);
            else if (scene.Widget == TutorialArtWidget.StreakSlots) DrawStreakSlots(scene, inner, s, now);
        }

        /// <summary>서식지 오른쪽 위와 같은 자리·모양(눈 아이콘 + "라비의 경계" + 10칸 막대)을 장면 오른쪽 위에.</summary>
        private static void DrawAlertBar(Rect inner, float s, float now)
        {
            var r = new Rect(inner.xMax - 120 * s, inner.y + 4 * s, 116 * s, 38 * s);
            UiSkin.ThinFrame(r, s, UiSkin.PanelFill);
            float v = AlertValue(now);
            var col = UiSkin.AlertBarColor(v);
            UiSkin.Icon(new Rect(r.x + 7 * s, r.y + 8 * s, 8 * s, 8 * s), UiIcon.Eye, col);
            UiSkin.Label(new Rect(r.x + 19 * s, r.y + 4 * s, r.width - 26 * s, 16 * s), Loc.Get("habitat.alert"), Hud.Style(11, TextAnchor.MiddleLeft), UiSkin.Text);
            UiSkin.SegmentBar(new Rect(r.x + 7 * s, r.y + 23 * s, r.width - 14 * s, 9 * s), s, v, 10, col);
        }

        /// <summary>0~1: AlertRise초 동안 차오르고, 잠깐 가득, 내려가 다시 0.</summary>
        public static float AlertValue(float time)
        {
            float t = time % (AlertRise + AlertHold + AlertFall);
            if (t < AlertRise) return t / AlertRise;
            if (t < AlertRise + AlertHold) return 1f;
            return 1f - (t - AlertRise - AlertHold) / AlertFall;
        }

        /// <summary>덤불 위 이어 분 토막 칸(서식지 DrawHiddenGuide와 같은 칸 모양)이 하나씩 차고, 다 차면 잠깐 멈췄다가 다시.</summary>
        private static void DrawStreakSlots(TutorialArtScene scene, Rect inner, float s, float now)
        {
            float k = 2f * s; // 설계 1픽셀 = 화면 몇 픽셀(장면 그림과 같다)
            float cx = inner.x + Mathf.Round(scene.WidgetX * inner.width / k) * k;
            float bottom = inner.yMax - scene.WidgetY * k;
            float slot = 10 * s, gap = 3 * s, pad = 5 * s;
            float w = ExampleSlots * slot + (ExampleSlots - 1) * gap + pad * 2, h = slot + pad * 2;
            var r = new Rect(Mathf.Round(cx - w / 2), Mathf.Round(bottom - h), w, h);
            UiSkin.ThinFrame(r, s, UiSkin.PanelFill);
            int filled = Mathf.Min(ExampleSlots, (int)((now % (SlotStep * (ExampleSlots + 1))) / SlotStep));
            for (int i = 0; i < ExampleSlots; i++)
            {
                var c = new Rect(r.x + pad + i * (slot + gap), r.y + pad, slot, slot);
                UiSkin.Fill(new Rect(c.x - s, c.y - s, c.width + 2 * s, c.height + 2 * s), UiSkin.Outline);
                UiSkin.Fill(c, i < filled ? UiSkin.Accent : UiSkin.BarEmpty);
            }
        }
    }
}
