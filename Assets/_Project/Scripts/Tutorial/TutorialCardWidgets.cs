// 역할: 도움말 카드 장면 위에 게임 화면 표시를 작게 덧그린다 — "라비의 경계" 막대(차오르는 모습), 숨은 덤불 위 토막 칸(하나씩 차는 모습),
//       부르기 칸(누르고 있기·느낌표·좋아하는 소리·성격에 맞는 가락), 보스전 기세 칸(하나씩 꺾임)·동료 합주 게이지(차오른 뒤 금빛).
//       글로 "오른쪽 위 막대가…"라고 길게 쓰는 대신 그림으로 보여 주려고(사용자 "글자수는 줄이고 그림으로").
// 붙이는 곳: 없음 (TutorialCardScreen이 부른다). 어떤 장에 어떤 표시를 둘지는 Logic/TutorialArt 표(Widget)에 적는다.
// 모양은 서식지 HUD(HabitatScreen.DrawAlert·DrawHiddenGuide)와 같은 UiSkin 부품을 써서 게임에서 바로 알아보게 한다.
using BrambleSong.Localization;
using BrambleSong.Logic;
using BrambleSong.Settings;
using BrambleSong.UI;
using BrambleSong.Village;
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
            else if (scene.Widget == TutorialArtWidget.BossMorale) DrawBossMorale(inner, s, now);
            else if (scene.Widget == TutorialArtWidget.DuetGauge) DrawDuetGauge(inner, s, now);
            else if (scene.Widget == TutorialArtWidget.SongEnergy) DrawSongEnergy(inner, s, now);
            else if (scene.Widget == TutorialArtWidget.LevelChip) DrawLevelChip(inner, s, now);
            else if (scene.Widget == TutorialArtWidget.TodaySong) DrawTodaySongChip(inner, s);
            else if (scene.Widget == TutorialArtWidget.Welcome) DrawWelcomeChip(inner, s);
            else if (scene.Widget == TutorialArtWidget.Outing) DrawOutingChip(inner, s);
            else if (scene.Widget == TutorialArtWidget.FogMarks) DrawFogMarks(scene, inner, s, now);
            else if (scene.Widget >= TutorialArtWidget.CallHold && scene.Widget <= TutorialArtWidget.CallTrait) DrawCallBubble(scene, inner, s);
        }

        // 안개 장막 한 바퀴(초): 키가 보이는 동안 → 안개가 덮는 동안 → 가려진 동안.
        private const float FogShow = 2.4f, FogRoll = 0.6f, FogHide = 2f;
        private const int FogKeys = 4;

        /// <summary>테이밍 판의 부름 줄처럼 방울 네 개의 키가 보였다가 "?"로 가려진다. 위 글도 "라비 부름"에서 "내 대답"으로 바뀐다.</summary>
        private static void DrawFogMarks(TutorialArtScene scene, Rect inner, float s, float now)
        {
            if (Event.current.type != EventType.Repaint) return;
            float t = now % (FogShow + FogRoll + FogHide), cover = Mathf.Clamp01((t - FogShow) / FogRoll);
            float size = 24 * s, gap = 8 * s, pad = 8 * s, w = FogKeys * size + (FogKeys - 1) * gap + pad * 2, h = 18 * s + size + pad * 2;
            var r = new Rect(Mathf.Round(inner.x + scene.WidgetX * inner.width - w / 2), Mathf.Round(Mathf.Max(inner.y + 4 * s, inner.yMax - scene.WidgetY * 2 * s - h)), w, h);
            UiSkin.Round(r, 6 * s, UiSkin.WoodDark);
            UiSkin.Label(new Rect(r.x + pad, r.y + 4 * s, w - pad * 2, 16 * s), Loc.Get(cover < 0.5f ? "calm.g.call" : "taming.row.answer"), Hud.Style(11, TextAnchor.MiddleCenter), UiSkin.TextOnDark);
            var key = Hud.Style(12, TextAnchor.MiddleCenter, true);
            for (int i = 0; i < FogKeys; i++)
            {
                var m = new Rect(r.x + pad + i * (size + gap), r.y + 18 * s + pad, size, size);
                Color col = TamingSceneHud.KindColor(i), ink = UiSkin.RoleGoldInk;
                UiSkin.Round(m, size / 2, Color.Lerp(col, new Color(UiSkin.FogMark.r, UiSkin.FogMark.g, UiSkin.FogMark.b, 1), cover));
                UiSkin.Label(m, cover < 0.5f ? CalmHud.RhythmKeyLabel(i) : "?", key, ink);
            }
        }

        /// <summary>목장 "일 맡기기" 탭의 노래 기운 칸과 같은 이름·막대가 장면 오른쪽 위에서 차오른다.</summary>
        private static void DrawSongEnergy(Rect inner, float s, float now)
        {
            var r = new Rect(inner.xMax - 132 * s, inner.y + 4 * s, 128 * s, 38 * s);
            UiSkin.ThinFrame(r, s, UiSkin.PanelFill);
            UiSkin.Label(new Rect(r.x + 7 * s, r.y + 4 * s, r.width - 14 * s, 16 * s), Loc.Get("ranch.work.energy"), Hud.Style(11, TextAnchor.MiddleLeft), UiSkin.Text);
            UiSkin.SegmentBar(new Rect(r.x + 7 * s, r.y + 23 * s, r.width - 14 * s, 9 * s), s, GaugeValue(now), 10, UiSkin.AccentFill);
        }

        /// <summary>지도 위쪽과 같은 오늘의 노래 칸(TodaySongDesk가 그린다).</summary>
        private static void DrawTodaySongChip(Rect inner, float s)
        {
            if (Event.current.type != EventType.Repaint) return;
            string text = Loc.Get("todaysong.none"), key = TutorialDirector.KeyFor("SwitchInstrument");
            var r = new Rect(inner.x + 6 * s, inner.y + 6 * s, TodaySongDesk.ChipWidth(text, key, s), TodaySongDesk.ChipH * s);
            UiSkin.ThinFrame(r, s, UiSkin.PanelFill);
            TodaySongDesk.DrawChipBody(r, s, text, key, false, true);
        }

        /// <summary>지도 안내 줄과 같은 마중 자리 칸(WelcomeDesk가 그린다).</summary>
        private static void DrawWelcomeChip(Rect inner, float s)
        {
            if (Event.current.type != EventType.Repaint) return;
            var save = GameRoot.Instance != null ? GameRoot.Instance.Save : null;
            string text = Loc.Format("welcome.chip", 0, save != null ? Mathf.Max(1, WelcomeRules.Slots(save)) : 1), key = TutorialDirector.KeyFor("Instrument");
            var r = new Rect(inner.x + 6 * s, inner.y + 6 * s, WelcomeDesk.ChipWidth(text, key, s), WelcomeDesk.ChipH * s);
            UiSkin.ThinFrame(r, s, UiSkin.PanelFill);
            WelcomeDesk.DrawChipBody(r, s, text, key, false, true);
        }

        /// <summary>지도 안내 줄과 같은 나들이 채비 칸.</summary>
        private static void DrawOutingChip(Rect inner, float s)
        {
            if (Event.current.type != EventType.Repaint) return;
            string text = Loc.Format("outing.chip", 0, OutingRules.MaxPacked), key = TutorialDirector.KeyFor("Party");
            var r = new Rect(inner.x + 6 * s, inner.y + 6 * s, WelcomeDesk.ChipWidth(text, key, s), WelcomeDesk.ChipH * s);
            UiSkin.ThinFrame(r, s, UiSkin.PanelFill);
            WelcomeDesk.DrawChipBody(r, s, text, key, false, true, UiIcon.Leaf);
        }

        /// <summary>화면 왼쪽 위와 같은 목동 레벨 칸(ShepherdLevelHud가 그린다). 지금 레벨에서 막대가 차오른다.</summary>
        private static void DrawLevelChip(Rect inner, float s, float now)
        {
            if (Event.current.type != EventType.Repaint) return;
            var save = GameRoot.Instance != null ? GameRoot.Instance.Save : null;
            int level = save != null ? ShepherdLevelRules.Level(save) : 1;
            var r = new Rect(inner.x + 5 * s, inner.y + 5 * s, ShepherdLevelHud.Width * s, ShepherdLevelHud.Height * s);
            UiSkin.ThinFrame(r, s, UiSkin.PanelFill);
            ShepherdLevelHud.DrawChipBody(r, s, level, GaugeValue(now), false);
        }

        /// <summary>덤불 위 부르기 칸. 글은 서식지 화면(HabitatCallHud)과 같은 번역표 키를 써서 게임 글이 바뀌면 카드도 같이 바뀐다.</summary>
        private static void DrawCallBubble(TutorialArtScene scene, Rect inner, float s)
        {
            if (Event.current.type != EventType.Repaint) return;
            var st = Hud.Style(11, TextAnchor.MiddleLeft);
            bool stop = scene.Widget == TutorialArtWidget.CallStop, likes = scene.Widget == TutorialArtWidget.CallLikes;
            // 카드가 떠 있는 동안 게임은 멈춰 있어 글을 그때그때 만들어도 놀이 프레임에 영향이 없다.
            string text = stop ? Loc.Get(GameSettings.CallToggle ? "call.turn_off" : "call.let_go")
                : likes ? Loc.Format("call.likes", Loc.Get("call.sound.drum.1"))
                : scene.Widget == TutorialArtWidget.CallTrait ? Loc.Format("call.trait.sharp", Loc.Get("call.song.flute_night"))
                : Loc.Format(GameSettings.CallToggle ? "call.do.toggle" : "call.do.hold", TutorialDirector.KeyFor("Cheer"));
            float side = 18 * s, pad = 7 * s, lead = stop || likes ? side + 4 * s : 0;
            float w = lead + Mathf.Ceil(Hud.TextWidth(text, st) + 1) + pad * 2, h = side + pad;
            float k = 2f * s; // 설계 1픽셀 = 화면 몇 픽셀(장면 그림과 같다)
            float x = Mathf.Clamp(inner.x + scene.WidgetX * inner.width - w / 2, inner.x + 4 * s, inner.xMax - w - 4 * s);
            var r = new Rect(Mathf.Round(x), Mathf.Round(inner.yMax - scene.WidgetY * k - h), Mathf.Round(w), Mathf.Round(h));
            UiSkin.ThinFrame(r, s, UiSkin.PanelFill);
            var m = new Rect(r.x + pad, r.y + pad / 2, side, side);
            if (stop)
            {
                UiSkin.Fill(m, UiSkin.AccentFill);
                UiSkin.Label(m, "!", Hud.Style(12, TextAnchor.MiddleCenter, true), UiSkin.KeyText);
            }
            else if (likes) VillageGui.Icon(m, "icon.drum");
            UiSkin.Label(new Rect(m.x + lead, m.y, r.width - pad * 2 - lead, side), text, st, UiSkin.Text);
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

        // 보스전 기세 칸 한 바퀴: 칸 수만큼 하나씩 꺾이고(MoraleStep초 간격) 잠깐 빈 채로 있다가 다시 가득.
        // 칸 수는 그림 예시라 규칙 상수(TrailBossRules)를 읽지 않고, 글에도 숫자를 쓰지 않는다.
        private const int ExampleMorale = 3;
        private const float MoraleStep = 1.3f;
        // 합주 게이지 한 바퀴: GaugeRise초 차오름 → GaugeHold초 금빛("지금").
        private const float GaugeRise = 3f, GaugeHold = 1.6f;

        /// <summary>보스전 화면 위 "기세" 칸과 같은 모양(제목 + 칸)이 장면 왼쪽 위에서 하나씩 꺾인다.</summary>
        private static void DrawBossMorale(Rect inner, float s, float now)
        {
            var r = new Rect(inner.x + 4 * s, inner.y + 4 * s, 92 * s, 38 * s);
            UiSkin.ThinFrame(r, s, UiSkin.PanelFill);
            UiSkin.Label(new Rect(r.x + 7 * s, r.y + 4 * s, r.width - 14 * s, 16 * s), Loc.Get("boss.morale"), Hud.Style(11, TextAnchor.MiddleLeft), UiSkin.Text);
            // 보스전 HUD(BossDuetHud)와 같은 칸 막대·색
            UiSkin.SegmentBar(new Rect(r.x + 7 * s, r.y + 23 * s, r.width - 14 * s, 9 * s), s, MoraleLeft(now) / (float)ExampleMorale, ExampleMorale, UiSkin.Warn);
        }

        /// <summary>남은 기세 칸 수: 가득 → 하나씩 줄어 0 → 잠깐 0 → 다시 가득.</summary>
        public static int MoraleLeft(float time)
        {
            int step = (int)((time % (MoraleStep * (ExampleMorale + 2))) / MoraleStep);
            return Mathf.Max(0, ExampleMorale - step);
        }

        /// <summary>보스전 "동료 합주" 게이지와 같은 모양(제목 + 막대)이 장면 왼쪽 위에서 차오르고, 가득 차면 금빛이 된다.</summary>
        private static void DrawDuetGauge(Rect inner, float s, float now)
        {
            var r = new Rect(inner.x + 4 * s, inner.y + 4 * s, 116 * s, 38 * s);
            UiSkin.ThinFrame(r, s, UiSkin.PanelFill);
            float v = GaugeValue(now);
            UiSkin.Label(new Rect(r.x + 7 * s, r.y + 4 * s, r.width - 14 * s, 16 * s), Loc.Get("boss.duet.title"), Hud.Style(11, TextAnchor.MiddleLeft), UiSkin.Text);
            UiSkin.SegmentBar(new Rect(r.x + 7 * s, r.y + 23 * s, r.width - 14 * s, 9 * s), s, v, 10, v >= 1f ? UiSkin.Accent : UiSkin.Good);
        }

        /// <summary>0~1: GaugeRise초 동안 차오르고 GaugeHold초 가득(금빛).</summary>
        public static float GaugeValue(float time)
        {
            float t = time % (GaugeRise + GaugeHold);
            return t < GaugeRise ? t / GaugeRise : 1f;
        }
    }
}
