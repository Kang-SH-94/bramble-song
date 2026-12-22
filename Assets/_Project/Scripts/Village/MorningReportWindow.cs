// 역할: 오두막에서 자고 일어나면 마을에 뜨는 "N일째 아침이에요" 창. 왼쪽에 새로 태어난 라비(큰 수채 그림) 또는 목장 친구들,
//       오른쪽에 목장 수입·물어 온 재료·훈련 레벨 업 카드를 차례로 보여 준다.
// 붙이는 곳: 없음 (VillageScreen이 하나 들고 Open/Draw/Skip/Close를 부른다).
// 왜: 예전에는 아침 소식이 위쪽 알림 글 몇 줄로 지나가 버려 밤사이 얻은 것이 눈에 안 들어왔다(사용자: 글만 있는 창 고치기).
//     다녀왔어요·길들였어요 창과 같은 모양(ResultFx)과 시간표(VisitResultRules)를 쓴다.
using System.Collections.Generic;
using BrambleSong.Logic;
using UnityEngine;

namespace BrambleSong.Village
{
    public sealed class MorningReportWindow
    {
        private const float WindowW = 560f, LeftW = 210f, TitleBandH = 48f, CardH = 56f, CardGapY = 10f, BottomH = 44f, LeftMinH = 220f;
        /// <summary>밤→아침 하늘 연출을 먼저 보이고 창을 띄우기까지 기다리는 시간(초).</summary>
        private const float OpenDelay = 1.0f;
        private const float CycleSeconds = 2.2f;

        private struct Card
        {
            public Sprite Icon;
            public string Label, ShownText, Prefix;
            public int Target, Shown;
            public bool Gold;
        }

        private bool open;
        private float openedAt;
        private bool skipped;
        private string title, cont, leftTitle;
        private bool titleRoundOk;
        private bool hatched;
        private readonly List<Card> cards = new List<Card>();
        private readonly List<string> labiIds = new List<string>();
        private readonly List<string> labiKeys = new List<string>();
        private readonly List<string> labiNames = new List<string>();
        private readonly List<bool> labiRoundOk = new List<bool>();
        private readonly List<bool> labiVariant = new List<bool>();

        public bool IsOpen { get { return open; } }

        /// <summary>창이 보이기 시작한 뒤 지난 시간(초). 하늘 연출을 기다리는 동안은 음수.</summary>
        private float Now { get { return skipped || !VisitResultRules.Animate ? 999f : Time.unscaledTime - openedAt - OpenDelay; } }

        /// <summary>모든 카드·숫자가 다 나왔는지. 다 나오기 전 키는 연출을 건너뛰고, 다 나온 뒤 키는 창을 닫는다.</summary>
        public bool Done { get { return !open || Now >= VisitResultRules.DoneAt(cards.Count, true); } }

        public void Skip() { skipped = true; }

        public void Close() { open = false; }

        public void Open(DayEndReport report, SaveData save)
        {
            open = true;
            openedAt = Time.unscaledTime;
            skipped = false;
            title = VillageText.Format("village.report.morning", "{0}일째 아침이에요", save.Day);
            titleRoundOk = ResultFx.CanRound(title);
            cont = Hud.Text("result.continue", "계속");

            cards.Clear();
            // 목장은 멜 대신 재료를 낸다(RanchProduceRules): 밤사이 만든 재료를 종류마다 한 칸씩.
            for (int i = 0; i < report.Produce.Length; i++)
                if (report.Produce[i] > 0)
                    cards.Add(new Card { Icon = SpriteRegistry.Get(VillageRules.MaterialHudIconKey((CraftMaterial)i)), Label = VillageText.MaterialName((CraftMaterial)i), Prefix = "+", Target = report.Produce[i], Shown = -1, Gold = CraftMaterials.IsRanchOnly((CraftMaterial)i) });
            if (report.TrainedLevelUps > 0)
                cards.Add(new Card { Icon = SpriteRegistry.Get(TameResultRules.IconPower), Label = Hud.Text("village.report.card_trained", "훈련 레벨 업"), Prefix = "", Target = report.TrainedLevelUps, Shown = -1 });

            // 왼쪽 칸: 새로 태어난 라비가 있으면 그 라비(큰 수채 그림), 없으면 목장 친구들(픽셀 그림)이 아침 햇살에 서 있다
            labiIds.Clear(); labiKeys.Clear(); labiNames.Clear(); labiRoundOk.Clear(); labiVariant.Clear();
            hatched = report.Hatched.Count > 0;
            var list = hatched ? report.Hatched : save.Ranch;
            int max = hatched ? 8 : 5;
            for (int i = 0; i < list.Count && labiIds.Count < max; i++)
            {
                var m = list[i];
                string n = VillageText.MonsterName(m.SpeciesId);
                labiIds.Add(m.SpeciesId);
                labiKeys.Add("monster." + m.SpeciesId + (m.IsVariant ? ".variant" : ""));
                labiNames.Add(n);
                labiRoundOk.Add(ResultFx.CanRound(n));
                labiVariant.Add(m.IsVariant);
            }
            leftTitle = hatched ? Hud.Text("village.report.hatched_title", "알에서 나온 라비") : labiIds.Count > 0 ? Hud.Text("village.report.ranch_title", "목장 친구들") : null;
        }

        public void Draw(Rect view, float s)
        {
            if (!open) return;
            float t = Now;
            if (t < 0) return; // 하늘이 밝아지는 동안은 기다린다
            bool hasLeft = labiIds.Count > 0;
            int cols = hasLeft ? 2 : 3;
            int rows = Mathf.Max(1, (cards.Count + cols - 1) / cols);
            float bodyH = Mathf.Max(hasLeft ? LeftMinH : 0f, 16f + rows * (CardH + CardGapY) + 6f);
            float h = TitleBandH + bodyH + BottomH;
            var win = new Rect(Mathf.Round(view.center.x - WindowW / 2 * s), 0, WindowW * s, h * s);
            win.y = Mathf.Round(Mathf.Max(view.y + 48 * s, view.center.y - win.height / 2));
            HudZones.Mark(win);

            double op = VisitResultRules.Progress(t, 0, VisitResultRules.OpenSeconds);
            if (op < 1)
            {
                float k = 0.85f + 0.15f * (float)VisitResultRules.Pop(op);
                UiSkin.ScrollFrame(new Rect(win.center.x - win.width * k / 2, win.center.y - win.height * k / 2, win.width * k, win.height * k), s);
                return;
            }
            // 아침 소식은 밤사이 온 편지처럼 두루마리에 적혀 온다(다른 결과 창은 나무 액자).
            UiSkin.ScrollFrame(win, s);
            ResultFx.TitleRibbon(win, title, titleRoundOk, s, t, (float)VisitResultRules.OpenSeconds);

            float bodyY = win.y + TitleBandH * s;
            float gx = win.x + 18 * s, gw = win.width - 36 * s;
            if (hasLeft)
            {
                var left = new Rect(win.x + 18 * s, bodyY, LeftW * s, bodyH * s);
                if (hatched) DrawHatched(left, s, t);
                else DrawRanch(left, s, t);
                gx = left.xMax + 14 * s;
                gw = win.xMax - 18 * s - gx;
            }
            DrawCards(new Rect(gx, bodyY, gw, bodyH * s), s, t, cols);

            if (Done)
                Hud.KeyCap(win.center.x - 34 * s, win.yMax - 32 * s, PlayInput.KeyName("Interact"), cont, ClickAction.Interact);
            else
            {
                // 연출 중 화면 아무 곳이나 누르면 다 나온 창을 바로 보여 준다(다른 결과 창과 같은 방식).
                var e = Event.current;
                if (e.type == EventType.MouseDown && e.button == 0)
                {
                    Skip();
                    e.Use();
                }
            }
        }

        private void DrawHatched(Rect sec, float s, float t)
        {
            UiSkin.Section(sec, s, leftTitle, Hud.Style(11, TextAnchor.MiddleLeft));
            double pop = VisitResultRules.Progress(t, VisitResultRules.LabiAt, VisitResultRules.PopSeconds);
            if (pop <= 0) return;
            int n = labiIds.Count;
            float settled = t - (float)(VisitResultRules.LabiAt + VisitResultRules.PopSeconds);
            int idx = n > 1 && settled > 0 ? (int)(settled / CycleSeconds) % n : 0;
            float baseY = sec.y + 140 * s;
            ResultFx.Glow(new Rect(sec.x + 10 * s, sec.y + 6 * s, sec.width - 20 * s, baseY - sec.y), UiSkin.Accent, (float)pop);
            UiSkin.Fill(new Rect(sec.x + 46 * s, baseY - 3 * s, sec.width - 92 * s, 8 * s), ResultFx.Ground);
            float maxH = baseY - (sec.y + 14 * s);
            float size = Mathf.Min(180 * s, maxH / 0.8f, sec.width - 20 * s);
            float k = Mathf.Min(1f, (float)VisitResultRules.Pop(pop));
            float w = size * k, hh = size * 0.8f * k;
            RabiPortrait.Draw(new Rect(sec.center.x - w / 2, baseY - hh, w, hh), labiIds[idx], t, PortraitReaction.None, 0f, false, PortraitMotion.SeedOf(labiIds[idx]), PortraitPoseKind.Happy);
            if (pop < 1) return;
            string name = labiNames[idx] + (labiVariant[idx] ? " ★" : "");
            var ns = ResultFx.RoundStyle(20, TextAnchor.MiddleCenter, labiRoundOk[idx] && !labiVariant[idx]);
            UiSkin.OutlinedLabel(new Rect(sec.x, baseY + 12 * s, sec.width, 24 * s), name, ns, labiVariant[idx] ? UiSkin.Accent : UiSkin.Text, s * 0.5f);
            if (n > 1)
            {
                // 함께 태어난 라비들을 작은 그림으로(지금 소개 중인 라비는 금빛 테)
                float cell = 24 * s, rx = Mathf.Round(sec.center.x - n * cell / 2), ry = baseY + 40 * s;
                for (int i = 0; i < n; i++)
                {
                    var c = new Rect(rx + i * cell, ry, cell - 2 * s, cell - 2 * s);
                    if (i == idx)
                    {
                        UiSkin.Fill(c, UiSkin.Accent);
                        UiSkin.Fill(new Rect(c.x + s, c.y + s, c.width - 2 * s, c.height - 2 * s), UiSkin.SectionFill);
                    }
                    ResultFx.SpriteBottom(new Rect(c.x + 2 * s, c.y + 2 * s, c.width - 4 * s, c.height - 4 * s), SpriteRegistry.Frame(labiKeys[i], "idle", 0));
                }
            }
            ResultFx.Sparkle(sec.x + 36 * s, sec.y + 30 * s, s, t, 0.4f);
            ResultFx.Sparkle(sec.xMax - 34 * s, sec.y + 56 * s, s, t, 1.7f);
        }

        private void DrawRanch(Rect sec, float s, float t)
        {
            // 목장 친구들이 아침 햇살을 받으며 하나씩 나와 선다
            UiSkin.Section(sec, s, leftTitle, Hud.Style(11, TextAnchor.MiddleLeft));
            float baseY = sec.y + 150 * s;
            ResultFx.Glow(new Rect(sec.x + 8 * s, sec.y + 10 * s, sec.width - 16 * s, baseY - sec.y), new Color32(255, 214, 140, 255), 1f);
            UiSkin.Fill(new Rect(sec.x + 16 * s, baseY - 4 * s, sec.width - 32 * s, 10 * s), ResultFx.Ground);
            int n = labiKeys.Count;
            float step = Mathf.Min(40f, (LeftW - 40f) / Mathf.Max(1, n)) * s;
            float x0 = sec.center.x - step * (n - 1) / 2;
            int frame = (int)(t / 0.5f) % 2;
            for (int i = 0; i < n; i++)
            {
                double p = VisitResultRules.Progress(t, VisitResultRules.LabiAt + i * 0.12, 0.35);
                if (p <= 0) continue;
                float k = (float)VisitResultRules.Pop(p);
                float hgt = 44f * s * k;
                ResultFx.SpriteBottom(new Rect(x0 + i * step - 30 * s, baseY - hgt, 60 * s, hgt), SpriteRegistry.Frame(labiKeys[i], "idle", frame));
            }
            ResultFx.Sparkle(sec.x + 30 * s, sec.y + 30 * s, s, t, 0.4f);
            ResultFx.Sparkle(sec.xMax - 30 * s, sec.y + 50 * s, s, t, 1.7f);
        }

        private void DrawCards(Rect sec, float s, float t, int cols)
        {
            UiSkin.Section(sec, s, null, null);
            float cw = (sec.width - 24 * s - (cols - 1) * 10 * s) / cols;
            var labelStyle = Hud.Style(11, TextAnchor.MiddleLeft);
            var numStyle = ResultFx.RoundStyle(20, TextAnchor.MiddleLeft, true);
            for (int i = 0; i < cards.Count; i++)
            {
                double at = VisitResultRules.CardAt(i, true);
                double p = VisitResultRules.Progress(t, at, VisitResultRules.PopSeconds);
                if (p <= 0) continue;
                var full = new Rect(sec.x + 12 * s + (i % cols) * (cw + 10 * s), sec.y + 14 * s + (i / cols) * (CardH + CardGapY) * s, cw, CardH * s);
                float k = (float)VisitResultRules.Pop(p);
                if (p < 1)
                {
                    if (k > 0.3f) UiSkin.Frame(new Rect(full.center.x - full.width * k / 2, full.center.y - full.height * k / 2, full.width * k, full.height * k), s, UiSkin.NoteFill);
                    continue;
                }
                UiSkin.Frame(full, s, UiSkin.NoteFill);
                var c = cards[i];
                ResultFx.SpriteBottom(new Rect(full.x + 12 * s, full.y + 16 * s, 24 * s, 24 * s), c.Icon);
                UiSkin.Label(new Rect(full.x + 46 * s, full.y + 10 * s, full.width - 52 * s, 16 * s), c.Label, labelStyle, UiSkin.Dim);
                int shown = VisitResultRules.CountValue(c.Target, t, at);
                if (shown != c.Shown) { c.Shown = shown; c.ShownText = c.Prefix + shown; cards[i] = c; } // 숫자가 바뀔 때만 글을 만든다
                UiSkin.OutlinedLabel(new Rect(full.x + 46 * s, full.y + 26 * s, full.width - 52 * s, 24 * s), c.ShownText, numStyle, c.Gold ? UiSkin.Accent : UiSkin.Text, s * 0.5f);
                double since = t - (at + VisitResultRules.PopSeconds);
                if (since < 0.6) ResultFx.Sparkle(full.xMax - 14 * s, full.y + 12 * s, s, t, 0f, (float)(1 - since / 0.6));
            }
        }
    }
}
