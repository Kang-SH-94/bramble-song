// 역할: 서식지 화면을 GameRoot에 등록하고, 돌아다닐 때의 글자 화면(HUD)을 그린다.
//       악기 알아보기·달래기·결과창은 CalmHud가 그린다.
// 붙이는 곳: 없음. Play를 누르면 스스로 등록된다 (RuntimeInitializeOnLoadMethod).
using BrambleSong.Logic;
using UnityEngine;

namespace BrambleSong
{
    public sealed class HabitatScreen : MonoBehaviour
    {
        private HabitatController ctrl;
        private readonly GUIContent measure = new GUIContent();
        // 왼쪽 위 줄·응원 대기 글: 값(동료 수, 남은 초, 언어)이 바뀔 때만 다시 만든다.
        // OnGUI는 한 프레임에 여러 번 불려서 매번 합치면 서식지에서 가비지가 계속 쌓인다(끊김 원인).
        private string topLine, cheerWaitText;
        private int topLineAlive = -1, cheerWaitSeconds = -1;
        private Language topLineLang, cheerWaitLang;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
        private static void Register()
        {
            GameRoot.ScreenFactories[GameScreen.Habitat] = parent =>
            {
                var go = new GameObject("Habitat");
                go.transform.SetParent(parent, false);
                var c = go.AddComponent<HabitatController>();
                go.AddComponent<HabitatScreen>().ctrl = c;
                var root = GameRoot.Instance;
                c.Begin(root, root.PendingHabitat, root.Day.CurrentSlot);
                return go;
            };
        }

        private void OnGUI()
        {
            GUI.depth = GuiOrder.Hud; // 세계 화면 위, 메뉴 아래. return보다 먼저 정한다 (GuiOrder 설명 참고).
            if (ctrl == null || ctrl.Player == null) return;
            var root = GameRoot.Instance;
            if (root == null || root.View == null) return;
            var area = root.View.ScreenRect;
            if (area.width <= 0) return;
            float s = Hud.UiScale;

            DrawTopLeft(area, s);
            DrawAlert(area, s);
            DrawFierceBar(root, s);
            DrawCompanionBars(root, s);
            DrawPrompt(root, s);
            if (ctrl.Events != null) ctrl.Events.DrawGui(ctrl, root, s);
            DrawDuet(root, s);
            DrawMessages(area, s);
            if (ctrl.Phase == HabitatPhase.Explore) DrawKeys(area, s);
            CalmHud.Draw(ctrl, area, s);
        }

        private void DrawTopLeft(Rect area, float s)
        {
            var r = new Rect(area.x + 8 * s, area.y + 8 * s, 230 * s, 46 * s);
            Hud.Box(r);
            GUI.Label(new Rect(r.x + 8 * s, r.y + 4 * s, r.width - 16 * s, 18 * s), HintText.HabitatName(ctrl.Habitat.Id), Hud.Style(12, TextAnchor.UpperLeft, true));
            int alive = 0;
            for (int i = 0; i < ctrl.Companions.Count; i++) if (!ctrl.Companions[i].Down) alive++;
            var lang = BrambleSong.Localization.Loc.Current;
            if (topLine == null || alive != topLineAlive || lang != topLineLang)
            {
                topLineAlive = alive;
                topLineLang = lang;
                topLine = HintText.TimeName(ctrl.Time) + " · " + HintText.WeatherName(ctrl.Weather)
                    + " · " + Hud.Format("habitat.companions", "동료 {0}", alive);
            }
            GUI.Label(new Rect(r.x + 8 * s, r.y + 22 * s, r.width - 16 * s, 18 * s), topLine, Hud.Style(11));
        }

        private void DrawAlert(Rect area, float s)
        {
            if (ctrl.Phase != HabitatPhase.Explore && ctrl.Phase != HabitatPhase.Probe) return;
            if (ctrl.ExploreAlert <= 0.5) return;
            // 위쪽 가운데는 튜토리얼 안내 자리라 오른쪽 위에 둔다.
            var r = new Rect(area.xMax - 228 * s, area.y + 8 * s, 220 * s, 34 * s);
            Hud.Box(r);
            GUI.Label(new Rect(r.x + 8 * s, r.y + 2 * s, 200 * s, 16 * s), Hud.Text("habitat.alert", "괴물의 경계"), Hud.Style(11));
            float v = (float)(ctrl.ExploreAlert / AlertGauge.Max);
            Hud.Bar(new Rect(r.x + 8 * s, r.y + 20 * s, r.width - 16 * s, 8 * s), v, Color.Lerp(new Color(0.95f, 0.8f, 0.3f), new Color(0.9f, 0.3f, 0.25f), v));
        }

        private void DrawFierceBar(GameRoot root, float s)
        {
            var f = ctrl.Fierce;
            if (f == null || f.Tamed || f.Actor == null) return;
            var p = root.View.WorldToGui(f.Actor.transform.position + new Vector3(0, 1.6f, 0));
            var r = new Rect(p.x - 26 * s, p.y - 6 * s, 52 * s, 6 * s);
            Hud.Bar(r, f.Hp / f.MaxHp, f.Tired ? new Color(0.6f, 0.75f, 0.9f) : new Color(0.9f, 0.35f, 0.3f));
            if (f.Tired)
                GUI.Label(new Rect(p.x - 60 * s, p.y - 24 * s, 120 * s, 16 * s), Hud.Text("habitat.tired", "지쳤어요"), Hud.Style(11, TextAnchor.MiddleCenter, true));
        }

        private void DrawCompanionBars(GameRoot root, float s)
        {
            if (ctrl.Fierce == null || !ctrl.Fierce.Aware || ctrl.Fierce.Tamed) return;
            foreach (var c in ctrl.Companions)
            {
                if (c.Down) continue;
                var p = root.View.WorldToGui(c.Actor.transform.position + new Vector3(0, 1.2f, 0));
                Hud.Bar(new Rect(p.x - 14 * s, p.y, 28 * s, 4 * s), c.Hp / Mathf.Max(1, c.Monster.Hp), new Color(0.5f, 0.85f, 0.45f));
            }
        }

        private void DrawPrompt(GameRoot root, float s)
        {
            var text = ctrl.InteractPrompt();
            if (text == null) return;
            var p = root.View.WorldToGui(ctrl.Player.transform.position + new Vector3(0, 1.9f, 0));
            var st = Hud.Style(11);
            float w = Hud.TextWidth(text, st) + 40 * s; // 매 프레임 new GUIContent를 만들지 않는다
            var r = new Rect(p.x - w / 2, p.y - 12 * s, w, 22 * s);
            Hud.Box(r, 0.7f);
            Hud.KeyCap(r.x + 4 * s, r.y + 1 * s, PlayInput.KeyName("Interact"), text, ClickAction.Interact);
        }

        private void DrawMessages(Rect area, float s)
        {
            var list = ctrl.Messages;
            float y = area.yMax - 8 * s;
            float x = area.x + 8 * s, w = 430 * s, top = area.y;
            if (ctrl.Phase == HabitatPhase.Calm)
            {
                // 달래는 동안은 노트 길 왼쪽 세로 칸 아래에 좁게 쌓는다(넓게 두면 왼쪽 상태 칸과 겹친다).
                CalmHud.MessageColumn(area, s, out x, out w, out top, out y);
            }
            else if (ctrl.Phase == HabitatPhase.Probe) y = area.yMax - (CalmHud.ProbeHeight + 16) * s;
            else y -= 26 * s;
            var st = Hud.Style(11);
            for (int i = list.Count - 1; i >= 0; i--)
            {
                float age = ctrl.Elapsed - list[i].At;
                float a = Mathf.Clamp01(6f - age);
                measure.text = list[i].Text; // OnGUI는 프레임마다 여러 번 돌아서 GUIContent를 새로 만들지 않는다(작업 규칙 1번)
                float h = st.CalcHeight(measure, w - 10 * s) + 6 * s;
                // 쌓을 자리 위로 넘치는 옛 알림은 그리지 않는다(다른 칸과 겹치지 않게).
                if (y - h - 2 * s < top) break;
                y -= h + 2 * s;
                var r = new Rect(x, y, w, h);
                var c = GUI.color;
                GUI.color = new Color(1, 1, 1, a);
                Hud.Box(r, 0.6f);
                GUI.Label(new Rect(r.x + 5 * s, r.y + 3 * s, w - 10 * s, h), list[i].Text, st);
                GUI.color = c;
            }
        }

        /// <summary>동료와 합주: 막힌 자리 위에 동료가 부른 두 토막(키 이름)과 대답한 수를 그린다.</summary>
        private void DrawDuet(GameRoot root, float s)
        {
            var g = ctrl.DuetGate;
            if (g == null || ctrl.DuetCall == null) return;
            var p = root.View.WorldToGui(new Vector3(g.Pos.x, g.Pos.y + 2.4f, 0));
            int n = ctrl.DuetCall.Length;
            float cell = 26 * s, gap = 4 * s;
            float w = cell * n + gap * (n - 1);
            var box = new Rect(p.x - w / 2 - 6 * s, p.y - cell - 12 * s, w + 12 * s, cell + 12 * s);
            Hud.Box(box, 0.75f);
            bool listening = ctrl.Elapsed < ctrl.DuetListenUntil;
            for (int i = 0; i < n; i++)
            {
                var r = new Rect(box.x + 6 * s + i * (cell + gap), box.y + 6 * s, cell, cell);
                var c = i < ctrl.DuetAnswered ? new Color(0.62f, 0.86f, 0.78f) : listening ? new Color(0.95f, 0.85f, 0.5f) : new Color(0.3f, 0.29f, 0.32f);
                Hud.Fill(r, c);
                GUI.Label(r, HabitatEvents.PhraseKeyLabel(ctrl.DuetCall[i]), Hud.Style(11, TextAnchor.MiddleCenter, true));
            }
        }

        private void DrawKeys(Rect area, float s)
        {
            float y = area.yMax - 26 * s;
            float x = area.x + 8 * s;
            if (ctrl.Sound != null && ctrl.Sound.Raised)
            {
                // 연주 자세: 토막 네 칸(누르면 분다), 악기 바꾸기, 넣기. 방금 분 토막 칸 밑에 짧은 밑줄.
                for (int i = 0; i < 4; i++)
                {
                    var kind = (PhraseKind)i;
                    float x0 = x;
                    x = Hud.KeyCap(x, y, HabitatEvents.PhraseKeyLabel(kind), HabitatController.PhraseName(kind), ClickAction.Note0 + i);
                    if (ctrl.Sound.LastPhrase == kind && ctrl.Elapsed - ctrl.Sound.LastAt < 0.8f)
                        Hud.Fill(new Rect(x0, y + 21 * s, x - x0 - 10 * s, 2 * s), new Color(0.62f, 0.86f, 0.78f));
                }
                x = Hud.KeyCap(x, y, PlayInput.KeyName("SwitchInstrument"), HintText.InstrumentName(ctrl.Sound.Instrument), ClickAction.SwitchInstrument);
                Hud.KeyCap(x, y, PlayInput.KeyName("Interact"), Hud.Text("key.lower", "넣기"), ClickAction.Interact);
                return;
            }
            x = Hud.KeyCap(x, y, PlayInput.KeyName("Move"), Hud.Text("key.move", "이동"));
            x = Hud.KeyCap(x, y, PlayInput.KeyName("Sneak"), Hud.Text("key.sneak", "살금살금"));
            x = Hud.KeyCap(x, y, PlayInput.KeyName("Interact"), Hud.Text("key.play", "악기 꺼내기"), ClickAction.Interact);
            if (ctrl.Fierce != null && ctrl.Fierce.Aware && !ctrl.Fierce.Tired && !ctrl.Fierce.Tamed)
            {
                string cheer;
                if (ctrl.CheerCooldownLeft > 0)
                {
                    // {0:0}과 같은 반올림(정수 초)이 바뀔 때만 새로 만든다
                    int sec = Mathf.RoundToInt((float)ctrl.CheerCooldownLeft);
                    var lang = BrambleSong.Localization.Loc.Current;
                    if (cheerWaitText == null || sec != cheerWaitSeconds || lang != cheerWaitLang)
                    {
                        cheerWaitSeconds = sec;
                        cheerWaitLang = lang;
                        cheerWaitText = Hud.Format("key.cheer_wait", "응원 ({0:0}초)", sec);
                    }
                    cheer = cheerWaitText;
                }
                else cheer = Hud.Text("key.cheer", "응원");
                Hud.KeyCap(x, y, PlayInput.KeyName("Cheer"), cheer, ClickAction.Cheer);
            }
        }
    }
}
