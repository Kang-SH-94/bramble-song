// 역할: 부르기 화면 글자: 숨은 자리 위 "좋아하는 소리 + 할 일" 칸, 멈춤 신호(느낌표), 목동 발밑의 부름 키 판.
// 붙이는 곳: 없음 (평범한 클래스). HabitatScreen이 하나 들고 OnGUI에서 부른다.
// 왜 HUD 층인지: 밤에는 세계 그림이 어두워져 신호가 안 보인다(작업 규칙 10번).
using BrambleSong.Logic;
using BrambleSong.Settings;
using BrambleSong.Village;
using UnityEngine;

namespace BrambleSong
{
    public sealed class HabitatCallHud
    {
        private enum Step { Raise = 0, Hold = 1, Switch = 2, Make = 3, Release = 4 }

        // 글은 상태가 바뀔 때만 다시 만든다(매 프레임 글 합치기 금지, 작업 규칙 1번).
        private string likeText, doText, traitText;
        private int builtKey = -1;
        private Language builtLang;

        /// <summary>숨은 라비 위 안내. 오는 중에는 느낌표만 띄워 화면을 비운다.</summary>
        public void DrawGuide(HabitatController ctrl, GameRoot root, Rect area, float s, BubbleAvoidRules avoid)
        {
            var call = ctrl.Call;
            if (call.Active && call.Session.Looking) { DrawStop(ctrl, root, area, s, avoid); return; }
            bool released = call.Active && call.Session.MustRelease;
            if (call.Active && call.Session.Started && !released)
            {
                if (call.Session.Bored01 >= CallTraitRules.BoredWarnAt) DrawBored(ctrl, root, area, s, avoid);
                return;
            }
            var t = call.Active ? call.Bush : ctrl.HiddenTarget();
            if (t == null) return;
            bool raised = ctrl.Sound != null && ctrl.Sound.Raised;
            // 걷는 동안에는 바로 곁에서만, 악기를 들면 부름이 들리는 데까지 보여 준다.
            float reach = raised ? ctrl.CallRange : (float)HabitatPhraseBook.TargetRange;
            if (Vector2.Distance(ctrl.Player.transform.position, t.Pos) > reach) return;
            var spec = MonsterCatalog.Get(t.TargetId);
            if (spec == null) return;

            bool hears = raised && CallRules.Hears(spec, ctrl.Sound.Instrument, ctrl.SoundVersion);
            var step = !raised ? Step.Raise : released ? Step.Release : hears ? Step.Hold : root.Save.OwnedInstruments.Contains(spec.LikedInstrument) ? Step.Switch : Step.Make;
            Build(spec, step);

            var st = Hud.Style(11);
            float pad = 6 * s, line = 16 * s, icon = 16 * s;
            float w = Mathf.Ceil(Mathf.Max(Hud.TextWidth(likeText, st) + icon + 4 * s, Hud.TextWidth(doText, st)) + 1), h = line * (traitText != null ? 3 : 2);
            if (traitText != null) w = Mathf.Max(w, Mathf.Ceil(Hud.TextWidth(traitText, st) + 1));
            Vector2 top = HabitatController.TopOf(t.Renderer, t.Pos, 1.4f);
            var r = Place(root, top, w + pad * 2, h + pad * 2 - 2 * s, area, s, avoid);
            Hud.Box(r, 0.8f);
            float x = r.x + pad, y = r.y + pad - s;
            VillageGui.Icon(new Rect(x, y, icon, icon), IconOf(spec.LikedInstrument));
            Hud.Label(new Rect(x + icon + 4 * s, y, w - icon - 4 * s, line), likeText, st);
            var c = st.normal.textColor;
            if (traitText != null)
            {
                y += line;
                Hud.Label(new Rect(x, y, w, line), traitText, st);
            }
            st.normal.textColor = step == Step.Hold ? UiSkin.Good : c;
            Hud.Label(new Rect(x, y + line, w, line), doText, st);
            st.normal.textColor = c;
        }

        /// <summary>멈춤 신호: 라비가 있는 자리 위의 느낌표. 느낌표와 함께 놀람 막대가 바로 차기 시작하고, 가득 차기 전에 떼야 한다.</summary>
        private static void DrawStop(HabitatController ctrl, GameRoot root, Rect area, float s, BubbleAvoidRules avoid)
        {
            var call = ctrl.Call;
            Vector2 at = call.SpotNow;
            Vector2 top = call.Session.Stop == 0 ? HabitatController.TopOf(call.Bush.Renderer, at, 1.4f) : new Vector2(at.x, at.y + 1.3f);
            var st = Hud.Style(11);
            var mark = Hud.Style(12, TextAnchor.MiddleCenter, true); // 16은 한 줄 높이가 칸(18)보다 커서 판 밖으로 넘쳤다
            string text = call.Blowing ? (GameSettings.CallToggle ? Hud.Text("call.turn_off", "한 번 눌러 꺼요") : Hud.Text("call.let_go", "손을 떼요")) : Hud.Text("call.wait", "기다려요");
            float pad = 6 * s, side = 18 * s, w = side + 4 * s + Mathf.Ceil(Hud.TextWidth(text, st) + 1);
            var r = Place(root, top, w + pad * 2, side + pad, area, s, avoid);
            Hud.Box(r, 0.9f);
            var m = new Rect(r.x + pad, r.y + pad / 2, side, side);
            UiSkin.Fill(m, UiSkin.AccentFill);
            UiSkin.Label(m, "!", mark, UiSkin.KeyText);
            Hud.Label(new Rect(m.xMax + 4 * s, m.y, w - side - 4 * s, side), text, st);
            if (call.Session.Alarm > 0) Hud.Bar(new Rect(r.x + 4 * s, r.yMax - 3 * s, r.width - 8 * s, 2 * s), (float)(call.Session.Alarm / CallRules.AlarmMax), UiSkin.Warn);
        }

        /// <summary>성질 급한 라비가 지루해하는 것을 알린다. 막대가 가득 차면 돌아간다.</summary>
        private static void DrawBored(HabitatController ctrl, GameRoot root, Rect area, float s, BubbleAvoidRules avoid)
        {
            var call = ctrl.Call;
            Vector2 at = call.SpotNow;
            Vector2 top = call.Session.Stop == 0 ? HabitatController.TopOf(call.Bush.Renderer, at, 1.4f) : new Vector2(at.x, at.y + 1.3f);
            var st = Hud.Style(11);
            string text = Hud.Text("call.getting_bored", "지루해하고 있어요");
            float pad = 6 * s, h = 16 * s, w = Mathf.Ceil(Hud.TextWidth(text, st) + 1);
            var r = Place(root, top, w + pad * 2, h + pad, area, s, avoid);
            Hud.Box(r, 0.9f);
            Hud.Label(new Rect(r.x + pad, r.y + pad / 2 - s, w, h), text, st);
            Hud.Bar(new Rect(r.x + 4 * s, r.yMax - 3 * s, r.width - 8 * s, 2 * s), (float)call.Session.Bored01, UiSkin.Warn);
        }

        private static Rect Place(GameRoot root, Vector2 top, float w, float h, Rect area, float s, BubbleAvoidRules avoid)
        {
            var p = root.View.WorldToGui(new Vector3(top.x, top.y, 0));
            var spot = PromptPlacement.Place(p.x, p.y - h - 4 * s, p.y + 6 * s, w, h, area.x + 4 * s, area.y + 4 * s, area.xMax - 4 * s, area.yMax - 34 * s);
            float y = avoid.PlaceY(spot.X, spot.Y, w, h, area.y + 4 * s, 2 * s);
            var r = new Rect(Mathf.Round(spot.X), Mathf.Round(y), Mathf.Round(w), Mathf.Round(h));
            avoid.Reserve(r.x, r.y, r.width, r.height);
            return r;
        }

        private void Build(MonsterSpec spec, Step step)
        {
            int liked = CallRules.LikedVersion(spec);
            bool toggle = GameSettings.CallToggle;
            var trait = CallTraitRules.TraitOf(spec);
            int key = ((((int)spec.LikedInstrument * 10 + liked) * 10 + (int)step) * 2 + (toggle ? 1 : 0)) * 10 + (int)trait;
            var lang = BrambleSong.Localization.Loc.Current;
            if (likeText != null && key == builtKey && lang == builtLang) return;
            builtKey = key;
            builtLang = lang;
            likeText = Hud.Format("call.likes", "좋아하는 소리: {0}", HabitatController.SoundName(spec.LikedInstrument, liked));
            traitText = null;
            if (trait != CallTrait.None)
            {
                var fit = CallTraitRules.FittingSong(spec, trait);
                traitText = Hud.Format(trait == CallTrait.Sharp ? "call.trait.sharp" : trait == CallTrait.Timid ? "call.trait.timid" : "call.trait.hasty",
                    "성격에 맞는 가락: {0}", Hud.Text(fit.NameKey, fit.Id));
            }
            switch (step)
            {
                case Step.Raise: doText = Hud.Format("call.do.raise", "[{0}] 악기를 꺼내요", PlayInput.KeyName("Instrument")); break;
                case Step.Switch: doText = Hud.Format("call.do.switch", "[{0}] {1} 바꿔요", PlayInput.KeyName("SwitchInstrument"), HintText.J(HintText.InstrumentName(spec.LikedInstrument), "으로", "로")); break;
                case Step.Make: doText = Hud.Text("call.do.make", "마을 공방에서 악기를 만들어요"); break;
                case Step.Release: doText = Hud.Text("call.do.release", "손을 뗐다가 다시 불어요"); break;
                default:
                    doText = toggle ? Hud.Format("call.do.toggle", "[{0}] 한 번 눌러 켜면 다가와요", PlayInput.KeyName("Cheer")) : Hud.Format("call.do.hold", "[{0}] 누르고 있으면 다가와요", PlayInput.KeyName("Cheer"));
                    break;
            }
        }

        private static string IconOf(Instrument i) { return i == Instrument.Drum ? "icon.drum" : i == Instrument.Harp ? "icon.harp" : "icon.flute"; }

        /// <summary>목동 발밑의 부름 키 하나. 마우스로 누르고 있어도 된다.</summary>
        public void DrawHoldKey(HabitatController ctrl, GameRoot root, Rect area, float s)
        {
            var c = root.View.WorldToGui(ctrl.Player.transform.position);
            var st = Hud.Style(11, TextAnchor.MiddleCenter, true);
            string key = PlayInput.KeyName("Cheer");
            float h = PlayKeyFanRules.KeySize * s, w = Mathf.Max(44 * s, Hud.TextWidth(key, st) + 14 * s);
            float y = Mathf.Min(c.y + 10 * s, area.yMax - 34 * s - h - 4 * s);
            var r = new Rect(Mathf.Round(Mathf.Clamp(c.x - w / 2, area.x + 4 * s, area.xMax - w - 4 * s)), Mathf.Round(y), Mathf.Round(w), Mathf.Round(h));
            bool hover = Hud.ClickArea(r, ClickAction.Call);
            if (Event.current.type != EventType.Repaint) return;
            bool down = ctrl.Call.Blowing;
            UiSkin.Fill(new Rect(r.x - s, r.y - s, r.width + 2 * s, r.height + 2 * s), down || hover ? UiSkin.Accent : UiSkin.Outline);
            UiSkin.Fill(r, UiSkin.NoteFill);
            if (!down) UiSkin.Fill(new Rect(r.x, r.yMax - 2 * s, r.width, 2 * s), UiSkin.KeyShade); // 누르면 두께가 사라져 눌린 것처럼
            UiSkin.Label(new Rect(r.x, r.y - (down ? 0 : s), r.width, r.height), key, st, UiSkin.KeyText);
        }
    }
}
