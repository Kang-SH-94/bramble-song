// 역할: 서식지에서 돌아오면 지도 위에 뜨는 "다녀왔어요!" 결과 창. 데려온 라비(큰 수채 그림), 가지고 온 것(아이콘 카드), 소식 줄을 차례로 보여 준다.
// 붙이는 곳: 없음 (MapScreen이 하나 들고 Open/Draw/Skip을 부른다).
// 왜: 예전 창은 글 줄만 있어 밋밋했고, 가져온 것에 보람이 느껴지지 않았다(사용자 소감). 하나씩 나타나기·숫자 올라가기·반짝임·큰 라비 그림.
//     시간표(순서·숫자)는 VisitResultRules(엔진 없음, 테스트)에 있고 여기는 그리기만 한다.
//     번쩍임은 넣지 않는다(작업 규칙 10번): 반짝이는 천천히 은은하게 밝아졌다 흐려진다.
using System.Collections.Generic;
using BrambleSong.Localization;
using BrambleSong.Logic;
using UnityEngine;

namespace BrambleSong
{
    public sealed class VisitResultWindow
    {
        // ---- 크기(설계 픽셀) ----
        private const float WindowW = 620f, LeftW = 230f, CardH = 56f, CardGapY = 10f, NewsH = 18f, TitleBandH = 66f, BottomH = 44f;
        private const float LeftMinH = 228f, BigPortrait = 200f, MultiPortrait = 170f;
        /// <summary>여러 마리를 데려오면 큰 그림이 이 간격(초)으로 한 마리씩 바뀐다.</summary>
        private const float CycleSeconds = 2.2f;
        private const int MaxRowLabi = 8;

        private struct Card
        {
            public Sprite Icon;
            public string Label;
            public int Target;
            public bool Gold;
            public int Shown;
            public string ShownText;
        }

        private VisitSummary v;
        private float openedAt;
        private bool skipped;
        /// <summary>아래 줄에서 누른 라비(-1이면 2.2초마다 번갈아 보여 준다). 누르면 번갈아 보기를 멈추고 그 라비를 크게 본다(사용자 요청).</summary>
        private int pinnedLabi = -1;
        private readonly List<Card> cards = new List<Card>();
        private readonly List<string> news = new List<string>();
        private readonly List<string> labiNames = new List<string>();
        private readonly List<bool> labiRoundOk = new List<bool>();
        private readonly List<Sprite> labiSprites = new List<Sprite>();
        private readonly List<string> companionKeys = new List<string>();
        private string title, sub, labiTitle, gotTitle, newBadge, nothing, compTitle, noLabi, noLabiTip, cont;
        private bool titleRoundOk;
        private Texture2D glow;

        public bool IsOpen { get { return v != null; } }

        private float Now { get { return skipped || !VisitResultRules.Animate ? 999f : Time.unscaledTime - openedAt; } }

        /// <summary>모든 카드·숫자가 끝났는지. 끝나기 전 E는 연출을 건너뛰고, 끝난 뒤 E는 창을 닫는다.</summary>
        public bool Done { get { return v == null || Now >= VisitResultRules.DoneAt(cards.Count, v.CaughtIds.Count > 0); } }

        public void Skip() { skipped = true; }

        public void Close() { v = null; }

        public void Open(VisitSummary summary)
        {
            v = summary;
            openedAt = Time.unscaledTime;
            skipped = false;
            pinnedLabi = -1;
            // 글·카드는 열 때 한 번만 만든다 (매 프레임 새로 만들지 않게, 작업 규칙 1번)
            title = Hud.Text("visit.result.title", "다녀왔어요!");
            sub = Hud.Format("visit.result.sub", "{0} · {1}", HintText.HabitatName(v.Habitat), HintText.TimeName(v.Time));
            labiTitle = v.CaughtIds.Count > 1
                ? Hud.Text("visit.result.labi", "데려온 라비") + "  " + v.CaughtIds.Count
                : Hud.Text("visit.result.labi", "데려온 라비");
            gotTitle = Hud.Text("visit.result.got", "가지고 온 것");
            newBadge = Hud.Text("visit.result.new", "새 친구");
            nothing = Hud.Text("visit.result.nothing", "이번에는 가지고 온 것이 없어요");
            compTitle = Hud.Text("visit.result.companions", "함께 다녀온 동료");
            noLabi = Hud.Text("visit.result.no_labi", "이번에는 데려온 라비가 없어요");
            noLabiTip = Hud.Text("visit.result.no_labi_tip", "다음에는 덤불 속 노래를 찾아봐요");
            cont = Hud.Text("result.continue", "계속");
            var round = LocFonts.RoundCurrent;
            titleRoundOk = CanRound(round, title);

            cards.Clear();
            for (int i = 0; i < v.Materials.Length; i++)
                if (v.Materials[i] > 0)
                    cards.Add(new Card { Icon = SpriteRegistry.Get(VillageRules.MaterialHudIconKey((CraftMaterial)i)), Label = HintText.MaterialName((CraftMaterial)i), Target = v.Materials[i], Shown = -1 });
            if (v.Coins > 0) cards.Add(new Card { Icon = SpriteRegistry.Get("icon.coin"), Label = Hud.Text("visit.result.coins", "멜"), Target = v.Coins, Gold = true, Shown = -1 });
            if (v.Hints > 0) cards.Add(new Card { Icon = SpriteRegistry.Get(VillageRules.HudDexIconKey), Label = Hud.Text("visit.result.hints", "도감 단서"), Target = v.Hints, Shown = -1 });

            news.Clear();
            if (v.NewSongs > 0) news.Add(Hud.Format("map.visit.new_songs", "새 가락 {0}개: 마을 악기 공방에서 악보로 만들면 서식지에서 불 수 있어요", v.NewSongs));
            news.AddRange(v.LevelUps);
            if (v.Downed.Count > 0) news.Add(Hud.Format("map.visit.downed", "쓰러진 동료: {0} (오늘은 쉬어요)", string.Join(", ", v.Downed.ToArray())));
            if (v.ChasedOut) news.Add(Hud.Text("habitat.player_fled", "사나운 라비에게 쫓겨 서식지를 빠져나왔어요."));
            // 알처럼 그림 없이 이름만 있는 것도 소식 줄에 남긴다(빠뜨리지 않게)
            if (v.Caught.Count > v.CaughtIds.Count)
                for (int i = 0; i < v.Caught.Count; i++)
                    if (v.Caught[i].IndexOf('(') >= 0 || v.Caught[i].IndexOf('（') >= 0) news.Add(v.Caught[i]);

            labiNames.Clear(); labiRoundOk.Clear(); labiSprites.Clear();
            for (int i = 0; i < v.CaughtIds.Count; i++)
            {
                string n = HintText.MonsterName(v.CaughtIds[i]);
                labiNames.Add(n);
                labiRoundOk.Add(CanRound(round, n));
                labiSprites.Add(SpriteRegistry.Get("monster." + v.CaughtIds[i] + (v.CaughtVariant[i] ? ".variant" : "") + ".idle.0"));
            }
            companionKeys.Clear();
            companionKeys.Add("player");
            for (int i = 0; i < v.CompanionIds.Count && i < 3; i++) companionKeys.Add("monster." + v.CompanionIds[i]);
        }

        /// <summary>둥근 글꼴에 그 글의 모든 글자가 있는지(없으면 픽셀 글꼴로 그린다: 중국어 鸮처럼 원래 글꼴에 없는 글자).</summary>
        private static bool CanRound(Font f, string text)
        {
            if (f == null || string.IsNullOrEmpty(text)) return false;
            for (int i = 0; i < text.Length; i++)
                if (text[i] != ' ' && !f.HasCharacter(text[i])) return false;
            return true;
        }

        public void Dispose()
        {
            if (glow != null) Object.Destroy(glow);
            glow = null;
        }

        public void Draw(Rect area, float s)
        {
            if (v == null) return;
            float t = Now;
            bool hasLabi = v.CaughtIds.Count > 0;
            bool hasLeft = hasLabi || companionKeys.Count > 1;
            int cols = hasLeft ? 2 : 3;
            int rows = Mathf.Max(1, (cards.Count + cols - 1) / cols);
            // 소식 줄은 길면 줄을 바꾸므로 높이를 잰다(잘리지 않게, 작업 규칙 2번). 오른쪽 칸 너비는 창 너비에서 왼쪽 칸을 뺀 값.
            float newsW = (hasLeft ? WindowW - 36f - LeftW - 14f : WindowW - 36f) - 24f - 20f;
            float newsTotal = 0f;
            for (int i = 0; i < news.Count; i++) newsTotal += NewsHeight(i, newsW * s, s) / s + 2f;
            float rightH = 16f + rows * (CardH + CardGapY) + newsTotal + 6f;
            float bodyH = Mathf.Max(hasLeft ? LeftMinH : 0f, rightH);
            float h = TitleBandH + bodyH + BottomH;
            float topLimit = area.y + (MapHeader.Bottom + 18f) * s;
            var r = new Rect(Mathf.Round(area.center.x - WindowW / 2 * s), 0, WindowW * s, h * s);
            r.y = Mathf.Round(Mathf.Max(topLimit, area.center.y - r.height / 2 + 10 * s));

            // 창이 살짝 커지며 나타난다
            double open = VisitResultRules.Progress(t, 0, VisitResultRules.OpenSeconds);
            if (open < 1)
            {
                float k = 0.85f + 0.15f * (float)VisitResultRules.Pop(open);
                var rr = new Rect(r.center.x - r.width * k / 2, r.center.y - r.height * k / 2, r.width * k, r.height * k);
                UiSkin.Frame(rr, s);
                return;
            }
            UiSkin.Frame(r, s);
            DrawTitle(r, s, t);

            float bodyY = r.y + TitleBandH * s;
            float gx = r.x + 18 * s, gw = r.width - 36 * s;
            if (hasLeft)
            {
                var left = new Rect(r.x + 18 * s, bodyY, LeftW * s, bodyH * s);
                if (hasLabi) DrawLabi(left, s, t);
                else DrawCompanions(left, s, t);
                gx = left.xMax + 14 * s;
                gw = r.xMax - 18 * s - gx;
            }
            DrawCards(new Rect(gx, bodyY, gw, bodyH * s), s, t, cols, hasLabi);

            if (Done)
                Hud.KeyCap(r.center.x - 40 * s, r.yMax - 32 * s, PlayInput.KeyName("Interact"), cont, ClickAction.Interact);
            else
            {
                // 연출 중 화면 아무 곳이나 누르면 다 나온 결과 창을 바로 보여 준다(사용자 요청). 닫기는 다 나온 뒤 "계속".
                var e = Event.current;
                if (e.type == EventType.MouseDown && e.button == 0)
                {
                    Skip();
                    e.Use();
                }
            }
        }

        private void DrawTitle(Rect r, float s, float t)
        {
            // 나무 판 리본(창 위 테에 걸쳐) + 둥근 글꼴 큰 제목. 리본은 글 너비에 맞춘다.
            var st = RoundStyle(26, TextAnchor.MiddleCenter, titleRoundOk);
            float tw = Hud.TextWidth(title, st);
            float rw = Mathf.Max(300 * s, tw + 60 * s);
            var band = new Rect(Mathf.Round(r.center.x - rw / 2), r.y - 14 * s, rw, 46 * s);
            UiSkin.Frame(band, s, UiSkin.WoodDark);
            float drop = (float)(1 - VisitResultRules.Progress(t, VisitResultRules.OpenSeconds, 0.25)) * 8 * s;
            UiSkin.OutlinedLabel(new Rect(band.x, band.y + 1 * s - drop, band.width, band.height), title, st, UiSkin.Text, s * 0.5f);
            Sparkle(band.x - 10 * s, band.y + 8 * s, s, t, 0f);
            Sparkle(band.xMax + 10 * s, band.y + 30 * s, s, t, 1.3f);
            Sparkle(band.xMax - 8 * s, band.y - 6 * s, s, t, 2.1f);
            UiSkin.Label(new Rect(r.x, r.y + 38 * s, r.width, 16 * s), sub, Hud.Style(11, TextAnchor.MiddleCenter), UiSkin.Dim);
        }

        private void DrawLabi(Rect sec, float s, float t)
        {
            UiSkin.Section(sec, s, labiTitle, Hud.Style(11, TextAnchor.MiddleLeft));
            double pop = VisitResultRules.Progress(t, VisitResultRules.LabiAt, VisitResultRules.PopSeconds);
            if (pop <= 0) return;
            int n = v.CaughtIds.Count;
            int idx = 0;
            float settled = t - (float)(VisitResultRules.LabiAt + VisitResultRules.PopSeconds);
            if (pinnedLabi >= 0 && pinnedLabi < n) idx = pinnedLabi;
            else if (n > 1 && settled > 0) idx = (int)(settled / CycleSeconds) % n;
            float baseY = sec.y + (n == 1 ? 150 : 128) * s;
            // 그림은 칸 안에만: 칸 윗선(제목) 아래 여백 ~ 받침까지 높이에 맞춘다. 튀어나올 때도 1배를 넘지 않는다(창 밖으로 나간 지적).
            float maxH = baseY - (sec.y + 12 * s);
            float size = Mathf.Min((n == 1 ? BigPortrait : MultiPortrait) * s, maxH / 0.8f, sec.width - 16 * s);

            // 뒤의 은은한 금빛 둥근 빛 + 받침 풀밭
            DrawGlow(new Rect(sec.x + 10 * s, sec.y + 6 * s, sec.width - 20 * s, baseY - sec.y), (float)pop);
            UiSkin.Fill(new Rect(sec.x + 50 * s, baseY - 3 * s, sec.width - 100 * s, 8 * s), new Color32(63, 110, 74, 255));
            UiSkin.Fill(new Rect(sec.x + 58 * s, baseY - 5 * s, sec.width - 116 * s, 2 * s), new Color32(63, 110, 74, 255));

            float k = Mathf.Min(1f, (float)VisitResultRules.Pop(pop));
            float w = size * k, hh = size * 0.8f * k;
            var box = new Rect(sec.center.x - w / 2, baseY - hh, w, hh);
            RabiPortrait.Draw(box, v.CaughtIds[idx], t, PortraitReaction.None, 0f, false, PortraitMotion.SeedOf(v.CaughtIds[idx]), PortraitPoseKind.Happy);
            if (pop < 1) return;

            float ny = baseY + (n == 1 ? 14 : 8) * s;
            string name = labiNames[idx] + (v.CaughtVariant[idx] ? " ★" : "");
            var ns = RoundStyle(20, TextAnchor.MiddleCenter, labiRoundOk[idx] && !v.CaughtVariant[idx]);
            UiSkin.OutlinedLabel(new Rect(sec.x, ny, sec.width, 24 * s), name, ns, v.CaughtVariant[idx] ? UiSkin.Accent : UiSkin.Text, s * 0.5f);
            float by = ny + 26 * s;
            if (v.CaughtNew[idx])
            {
                var bs = Hud.Style(11, TextAnchor.MiddleCenter);
                float bw = Hud.TextWidth(newBadge, bs) + 12 * s;
                var br = new Rect(Mathf.Round(sec.center.x - bw / 2), by, bw, 16 * s);
                UiSkin.Fill(br, UiSkin.Accent);
                UiSkin.Label(br, newBadge, bs, UiSkin.KeyText); // 밝은 칸에는 어두운 글씨(작업 규칙 10번 UI)
            }
            if (n > 1)
            {
                // 데려온 라비 모두를 작은 그림으로 한 줄에. 지금 큰 그림으로 소개 중인 라비는 금빛 테.
                int shown = Mathf.Min(n, MaxRowLabi);
                float cell = 26 * s;
                float rx = Mathf.Round(sec.center.x - shown * cell / 2), ry = by + 22 * s;
                var e = Event.current;
                for (int i = 0; i < shown; i++)
                {
                    var c = new Rect(rx + i * cell, ry, cell - 2 * s, cell - 2 * s);
                    // 누르면 그 라비를 다시 크게 보고, 번갈아 보기는 멈춘다
                    bool hover = c.Contains(e.mousePosition);
                    if (hover && e.type == EventType.MouseDown && e.button == 0)
                    {
                        pinnedLabi = i;
                        e.Use();
                    }
                    if (hover && i != idx) UiSkin.Fill(c, UiSkin.Selected);
                    if (i == idx)
                    {
                        UiSkin.Fill(c, UiSkin.Accent);
                        UiSkin.Fill(new Rect(c.x + s, c.y + s, c.width - 2 * s, c.height - 2 * s), UiSkin.SectionFill);
                    }
                    DrawSpriteBottom(new Rect(c.x + 2 * s, c.y + 2 * s, c.width - 4 * s, c.height - 4 * s), labiSprites[i]);
                }
                if (n > shown)
                    UiSkin.Label(new Rect(rx + shown * cell, ry, 40 * s, cell), "+" + (n - shown), Hud.Style(11, TextAnchor.MiddleLeft), UiSkin.Text);
            }
            Sparkle(sec.x + 40 * s, sec.y + 30 * s, s, t, 0.4f);
            Sparkle(sec.xMax - 36 * s, sec.y + 52 * s, s, t, 1.7f);
            Sparkle(sec.x + 110 * s, sec.y + 18 * s, s, t, 2.6f);
        }

        private void DrawCompanions(Rect sec, float s, float t)
        {
            // 데려온 라비가 없으면 함께 다녀온 목동·동료를 크게 세운다(칸이 비어 허전하지 않게).
            UiSkin.Section(sec, s, compTitle, Hud.Style(11, TextAnchor.MiddleLeft));
            float baseY = sec.y + 138 * s;
            UiSkin.Fill(new Rect(sec.x + 24 * s, baseY - 4 * s, sec.width - 48 * s, 10 * s), new Color32(63, 110, 74, 255));
            int n = companionKeys.Count;
            float step = Mathf.Min(66f, (LeftW - 40f) / Mathf.Max(1, n)) * s;
            float x0 = sec.center.x - step * (n - 1) / 2;
            int frame = (int)(t / 0.5f) % 2;
            for (int i = 0; i < n; i++)
            {
                double p = VisitResultRules.Progress(t, VisitResultRules.LabiAt + i * 0.12, 0.35);
                if (p <= 0) continue;
                float k = (float)VisitResultRules.Pop(p);
                var sp = SpriteRegistry.Frame(companionKeys[i], "idle", frame);
                float hgt = (i == 0 ? 60f : 54f) * s * k;
                DrawSpriteBottom(new Rect(x0 + i * step - 40 * s, baseY - hgt, 80 * s, hgt), sp);
            }
            if (t < VisitResultRules.LabiAt + 0.4) return;
            var st = Hud.Style(11, TextAnchor.MiddleCenter);
            UiSkin.Label(new Rect(sec.x + 6 * s, baseY + 16 * s, sec.width - 12 * s, 16 * s), noLabi, st, UiSkin.Dim);
            UiSkin.Label(new Rect(sec.x + 6 * s, baseY + 34 * s, sec.width - 12 * s, 16 * s), noLabiTip, st, UiSkin.Dim);
        }

        private void DrawCards(Rect sec, float s, float t, int cols, bool hasLabi)
        {
            UiSkin.Section(sec, s, gotTitle, Hud.Style(11, TextAnchor.MiddleLeft));
            if (cards.Count == 0 && t >= VisitResultRules.CardAt(0, hasLabi))
                UiSkin.Label(new Rect(sec.x + 12 * s, sec.y + 16 * s, sec.width - 24 * s, 20 * s), nothing, Hud.Style(11, TextAnchor.MiddleLeft), UiSkin.Dim);
            float cw = (sec.width - 24 * s - (cols - 1) * 10 * s) / cols;
            var labelStyle = Hud.Style(11, TextAnchor.MiddleLeft);
            var numStyle = RoundStyle(20, TextAnchor.MiddleLeft, true);
            for (int i = 0; i < cards.Count; i++)
            {
                double at = VisitResultRules.CardAt(i, hasLabi);
                double p = VisitResultRules.Progress(t, at, VisitResultRules.PopSeconds);
                if (p <= 0) continue;
                int col = i % cols, row = i / cols;
                var full = new Rect(sec.x + 12 * s + col * (cw + 10 * s), sec.y + 16 * s + row * (CardH + CardGapY) * s, cw, CardH * s);
                float k = (float)VisitResultRules.Pop(p);
                if (p < 1)
                {
                    // 카드가 톡 튀어나온다(안의 글은 다 커진 뒤에)
                    var rr = new Rect(full.center.x - full.width * k / 2, full.center.y - full.height * k / 2, full.width * k, full.height * k);
                    if (k > 0.3f) UiSkin.Frame(rr, s, UiSkin.NoteFill);
                    continue;
                }
                UiSkin.Frame(full, s, UiSkin.NoteFill);
                var c = cards[i];
                DrawSpriteBottom(new Rect(full.x + 12 * s, full.y + 16 * s, 24 * s, 24 * s), c.Icon);
                UiSkin.Label(new Rect(full.x + 46 * s, full.y + 10 * s, full.width - 52 * s, 16 * s), c.Label, labelStyle, UiSkin.Dim);
                int shown = VisitResultRules.CountValue(c.Target, t, at);
                if (shown != c.Shown) { c.Shown = shown; c.ShownText = "+" + shown; cards[i] = c; } // 숫자가 바뀔 때만 글을 만든다
                UiSkin.OutlinedLabel(new Rect(full.x + 46 * s, full.y + 26 * s, full.width - 52 * s, 24 * s), c.ShownText, numStyle, c.Gold ? UiSkin.Accent : UiSkin.Text, s * 0.5f);
                double since = t - (at + VisitResultRules.PopSeconds);
                if (since < 0.6) Sparkle(full.xMax - 14 * s, full.y + 12 * s, s, t, 0f, (float)(1 - since / 0.6));
            }
            // 소식 줄(레벨 업·쓰러진 동료 등): 카드가 다 나온 뒤
            if (news.Count == 0 || t < VisitResultRules.CardAt(cards.Count, hasLabi)) return;
            int cardRows = Mathf.Max(1, (cards.Count + cols - 1) / cols);
            float ny = sec.y + 16 * s + cardRows * (CardH + CardGapY) * s;
            var ns = Hud.Style(11);
            for (int i = 0; i < news.Count; i++)
            {
                float nh = NewsHeight(i, sec.width - 24 * s - 20 * s, s);
                var nr = new Rect(sec.x + 12 * s, ny, sec.width - 24 * s, nh);
                UiSkin.Fill(nr, UiSkin.NoteFill);
                UiSkin.Icon(new Rect(nr.x + 5 * s, nr.y + 5 * s, 8 * s, 8 * s), UiIcon.Heart, UiSkin.Accent);
                Hud.Label(new Rect(nr.x + 18 * s, nr.y + 1 * s, nr.width - 20 * s, nh), news[i], ns);
                ny += nh + 2f * s;
            }
        }

        private float NewsHeight(int i, float width, float s)
        {
            return Mathf.Max(NewsH * s, Hud.TextHeight(news[i], Hud.Style(11), width) + 2 * s);
        }

        // ---- 작은 그리기 도구 ----

        private static void Sparkle(float x, float y, float s, float t, float phase, float strength = -1f)
        {
            if (Event.current.type != EventType.Repaint) return;
            // 네 갈래 작은 반짝이. 1.6초에 한 번 천천히 밝아졌다 흐려진다(깜빡임 없이 은은하게).
            float a = strength >= 0 ? strength : 0.35f + 0.45f * (0.5f + 0.5f * Mathf.Sin((t + phase) * 3.9f));
            var c = new Color(1f, 0.95f, 0.78f, a);
            float r = 3 * s;
            x = Mathf.Round(x); y = Mathf.Round(y);
            UiSkin.Fill(new Rect(x - r, y, 2 * r + s, s), c);
            UiSkin.Fill(new Rect(x, y - r, s, 2 * r + s), c);
        }

        private void DrawGlow(Rect r, float a)
        {
            if (Event.current.type != EventType.Repaint) return;
            if (glow == null) glow = MakeGlow();
            var old = GUI.color;
            GUI.color = new Color(UiSkin.Accent.r, UiSkin.Accent.g, UiSkin.Accent.b, 0.32f * a);
            GUI.DrawTexture(r, glow);
            GUI.color = old;
        }

        /// <summary>가운데가 밝고 가장자리로 흐려지는 둥근 빛 그림(한 번만 만든다).</summary>
        private static Texture2D MakeGlow()
        {
            const int N = 64;
            var tex = new Texture2D(N, N, TextureFormat.RGBA32, false) { wrapMode = TextureWrapMode.Clamp, hideFlags = HideFlags.DontSave };
            var px = new Color32[N * N];
            for (int y = 0; y < N; y++)
                for (int x = 0; x < N; x++)
                {
                    float dx = (x + 0.5f) / N * 2 - 1, dy = (y + 0.5f) / N * 2 - 1;
                    float d = Mathf.Sqrt(dx * dx + dy * dy);
                    byte al = (byte)(255 * Mathf.Clamp01(1 - d) * Mathf.Clamp01(1 - d));
                    px[y * N + x] = new Color32(255, 255, 255, al);
                }
            tex.SetPixels32(px);
            tex.Apply(false, true);
            return tex;
        }

        /// <summary>그림을 칸 안에 비율대로 넣고 발밑을 칸 바닥에 맞춘다.</summary>
        private static void DrawSpriteBottom(Rect box, Sprite sp)
        {
            if (sp == null || sp.texture == null || Event.current.type != EventType.Repaint) return;
            var tr = sp.textureRect;
            float k = Mathf.Min(box.width / tr.width, box.height / tr.height);
            float design = Units.FitScale(sp, box.width, box.height);
            if (design > 0 && design <= k) k = design; // 정수배로 맞출 수 있으면 픽셀이 고르게
            float w = tr.width * k, h = tr.height * k;
            var dst = new Rect(Mathf.Round(box.center.x - w / 2), Mathf.Round(box.yMax - h), w, h);
            var tex = sp.texture;
            GUI.DrawTextureWithTexCoords(dst, tex, new Rect(tr.x / tex.width, tr.y / tex.height, tr.width / tex.width, tr.height / tex.height));
        }

        // 둥근 글꼴 글 모양 (크기·정렬별로 한 번 만든다)
        private readonly Dictionary<int, GUIStyle> roundStyles = new Dictionary<int, GUIStyle>();

        private GUIStyle RoundStyle(int designSize, TextAnchor anchor, bool roundOk)
        {
            var font = LocFonts.RoundCurrent;
            if (!roundOk || font == null) return Hud.Style(designSize <= 20 ? 16 : 20, anchor, true); // 둥근 글꼴에 없는 글자는 픽셀 글꼴로
            int px = designSize * Hud.IntScale;
            int id = px * 100 + (int)anchor;
            GUIStyle st;
            if (!roundStyles.TryGetValue(id, out st))
            {
                st = new GUIStyle(GUI.skin.label) { fontSize = px, alignment = anchor, wordWrap = false, richText = false, clipping = TextClipping.Overflow };
                roundStyles[id] = st;
            }
            st.font = font;
            return st;
        }
    }
}
