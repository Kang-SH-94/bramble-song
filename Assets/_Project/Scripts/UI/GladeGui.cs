// 역할: 숲속 빈터 메인 화면에서 여는 창(곡 고르기·라비 고르기·공연 테스트·노래 테스트)이 같이 쓰는 그리기 도구.
//       숲 배경, 담쟁이 얹은 나무 액자, 천 간판 제목, 종이 단추, 난이도 단추, 켜고 끄는 스위치.
// 붙이는 곳: 없음 (정적 도구). OnGUI 안에서만 부른다. 그림은 UiParts(종이·나무 부품)를 쓰고, 색은 UiSkin에서 가져온다.
// 테두리 옷(오페라 등)은 공연·테이밍 화면에만 쓴다. 여기는 늘 종이와 나무다(사용자 결정).
using System.Collections.Generic;
using BrambleSong.Localization;
using BrambleSong.Logic;
using BrambleSong.Village;
using UnityEngine;
using Unity.Scripting.LifecycleManagement;

namespace BrambleSong.UI
{
    public static class GladeGui
    {
        private const float FrameOut = 10f, FrameThick = 0.6f; // 액자가 칸 밖으로 나가는 폭(논리), 나무 테 굵기

        // 둥근 글꼴에 없는 글자(중국어 일부)가 있는 글은 본문 글꼴로 그린다. 글마다 한 번만 찾아 둔다.
        [NoAutoStaticsCleanup] // 빠른 Play(도메인 다시 읽기 끔): 이 클래스의 ResetStatics가 Play마다 직접 되돌린다
        private static readonly Dictionary<string, bool> roundOk = new Dictionary<string, bool>();
        [NoAutoStaticsCleanup] // 빠른 Play(도메인 다시 읽기 끔): 이 클래스의 ResetStatics가 Play마다 직접 되돌린다
        private static int roundFor = -1;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void ResetStatics()
        {
            roundOk.Clear();
            roundFor = -1;
        }

        private static bool Repaint { get { return Event.current.type == EventType.Repaint; } }
        private static bool Hover(UiRect r) { return MenuDraw.ToScreen(r).Contains(Event.current.mousePosition); }

        /// <summary>창 뒤 배경. 메인 화면에서 열었으면 같은 숲을(bright로 어둡게), 마을에서 열었으면 마을 위에 어두운 막을 깐다.</summary>
        public static void Back(float bright)
        {
            if (!TitleGlade.BackLoaded) { MenuDraw.Backdrop(MenuDraw.BackdropColor); return; }
            TitleGlade.DrawBack(bright);
            HudZones.NewLayer(); // 배경 위 창은 새 겹이라 아래 깔린 메뉴와 겹침을 따지지 않는다
        }

        /// <summary>메인 화면을 가리고 혼자 그리는 창의 배경. 숲 그림이 없으면 예전 타이틀 배경 위에 막을 깐다.</summary>
        public static void BackAlone(float bright)
        {
            if (!TitleGlade.BackLoaded) TitleBackdrop.Draw(MenuDraw.LogicalWidth, MenuDraw.LogicalHeight);
            Back(bright);
        }

        /// <summary>종이를 끼운 나무 액자. 왼쪽 위에 담쟁이가 걸쳐 있다.</summary>
        public static void Frame(UiRect r)
        {
            var sr = MenuDraw.ToScreen(r);
            HudZones.Mark(sr);
            if (!Repaint) return;
            float s = MenuDraw.Scale, o = FrameOut * s;
            if (UiParts.Texture(UiPart.Frame) == null) { UiSkin.Frame(sr, s); return; }
            UiSkin.Fill(new Rect(sr.x + 4 * s, sr.y + 4 * s, sr.width - 8 * s, sr.height - 8 * s), UiSkin.PanelFill);
            UiParts.Draw(UiPart.Frame, new Rect(sr.x - o, sr.y - o, sr.width + 2 * o, sr.height + 2 * o), s, FrameThick);
            var vine = UiParts.Texture(UiPart.Vine);
            if (vine != null) UiParts.Draw(UiPart.Vine, new Rect(sr.x + 15 * s, sr.y - 13 * s, 125 * s, 125 * s * vine.height / vine.width), s);
        }

        /// <summary>청록 천 간판에 쓴 창 제목. cx = 가운데, y = 간판 위 끝.</summary>
        public static void Sign(int cx, int y, string text)
        {
            var st = Round(text, 22, TextAnchor.MiddleCenter);
            float s = MenuDraw.Scale;
            int w = Mathf.Max(280, Mathf.CeilToInt(Hud.TextWidth(text, st) / s) + 130);
            var r = MenuDraw.ToScreen(new UiRect(cx - w / 2, y, w, SignH));
            HudZones.BeginAllowEdge(); // 간판은 액자 위에 일부러 걸친다
            if (!UiParts.Draw(UiPart.Banner, r, s, 1.33f)) UiSkin.Frame(r, s, UiSkin.WoodDark);
            UiSkin.OutlinedLabel(new Rect(r.x, r.y + 3 * s, r.width, r.height), text, st, UiSkin.TextOnDark, s * 0.4f);
            HudZones.EndAllowEdge();
        }

        public const int SignH = 64;

        /// <summary>둥근 글꼴 글 모양(size = 논리 크기).</summary>
        public static GUIStyle Round(string text, int size, TextAnchor anchor)
        {
            if (roundFor != (int)Loc.Current || roundOk.Count > 400) { roundOk.Clear(); roundFor = (int)Loc.Current; }
            bool ok;
            if (!roundOk.TryGetValue(text, out ok)) roundOk[text] = ok = ResultFx.CanRound(text);
            return ResultFx.RoundStyle(size, anchor, ok);
        }

        /// <summary>둥근 글꼴 글 한 줄. 칸보다 길면 한 단계씩 줄인다(잘리지 않게).</summary>
        public static void Big(UiRect r, string text, int size, Color color, TextAnchor anchor = TextAnchor.MiddleLeft)
        {
            if (string.IsNullOrEmpty(text)) return;
            var sr = MenuDraw.ToScreen(r);
            var st = Round(text, size, anchor);
            while (size > 10 && Hud.TextWidth(text, st) > sr.width) st = Round(text, --size, anchor);
            UiSkin.Label(sr, text, st, color);
        }

        /// <summary>본문 글 한 줄. 칸보다 길면 조금 작은 글씨로 그린다(언어마다 길이가 다르다).</summary>
        public static void Fit(UiRect r, string text, Color color, TextAnchor anchor = TextAnchor.MiddleCenter)
        {
            if (string.IsNullOrEmpty(text) || !Repaint) return;
            var st = MenuDraw.Style(1, anchor);
            var sr = MenuDraw.ToScreen(r);
            int full = st.fontSize, least = Mathf.FloorToInt(full * 0.6f);
            float tw = Hud.TextWidth(text, st);
            if (tw > sr.width) st.fontSize = Mathf.Max(least, Mathf.FloorToInt(full * sr.width / tw));
            while (st.fontSize > least && st.fontSize < full && Hud.TextWidth(text, st) > sr.width) st.fontSize--; // 글자 너비는 크기에 딱 비례하지 않는다
            UiSkin.Label(sr, text, st, color);
            st.fontSize = full; // 스타일은 다른 글과 같이 쓴다
        }

        /// <summary>가운데 맞춤 글. 한 줄이 넘치면 두 줄까지 나눈다(곡 이름표).</summary>
        public static void TwoLines(UiRect r, string text, Color color)
        {
            if (string.IsNullOrEmpty(text) || !Repaint) return;
            var st = MenuDraw.Style(1, TextAnchor.UpperCenter);
            var old = st.alignment;
            st.alignment = TextAnchor.UpperCenter; // 가운데 맞춤 글과 스타일을 같이 쓴다
            st.wordWrap = true;
            UiSkin.Label(MenuDraw.ToScreen(r), text, st, color);
            st.wordWrap = false;
            st.alignment = old;
        }

        /// <summary>종이쪽지 한 장에 쓴 글. 한 줄이면 종이도 한 줄 높이로 줄인다.</summary>
        public static void Note(UiRect r, string text)
        {
            if (!Repaint) return;
            float s = MenuDraw.Scale;
            bool one = Hud.TextWidth(text, MenuDraw.Style(1, TextAnchor.MiddleCenter)) <= (r.W - 16) * s;
            if (one) r = new UiRect(r.X, r.Y, r.W, 22);
            Paper(r, false);
            if (one) Fit(new UiRect(r.X + 8, r.Y, r.W - 16, r.H), text, UiSkin.Text);
            else TwoLines(new UiRect(r.X + 8, r.Y + 4, r.W - 16, r.H - 6), text, UiSkin.Text);
        }

        /// <summary>글 길이에 맞춰 높이가 정해지는 종이쪽지(언어마다 줄 수가 다르다). left만큼 왼쪽을 비워 둔다. 쪽지 아래 끝 y를 돌려준다.</summary>
        public static int WrappedNote(int x, int y, int w, string text, int left)
        {
            float s = MenuDraw.Scale;
            int tw = w - 20 - left;
            var st = MenuDraw.Style(1, TextAnchor.UpperCenter);
            st.wordWrap = true; // 꺼진 채 재면 늘 한 줄 높이가 나와 둘째 줄부터 종이 밖으로 나간다
            int h = Mathf.CeilToInt(Hud.TextHeight(text, st, tw * s) / s);
            st.wordWrap = false;
            var r = new UiRect(x, y, w, h + 12);
            Paper(r, false);
            TwoLines(new UiRect(x + 10 + left, y + 6, tw, h + 2), text, UiSkin.Text);
            return r.Bottom;
        }

        /// <summary>빈 자리: 풀밭 그림자 위에 + 쪽지.</summary>
        public static void EmptySeat(UiRect r)
        {
            var sr = MenuDraw.ToScreen(r);
            TitleGlade.DrawShade(new Rect(sr.x + sr.width * 0.12f, sr.yMax - sr.width * 0.1f, sr.width * 0.76f, sr.width * 0.18f));
            var p = new UiRect(r.X + r.W / 2 - 13, r.Bottom - 34, 26, 26);
            Chip(p, null, false);
            MenuDraw.Fill(new UiRect(p.X + 7, p.Y + 12, 12, 2), UiSkin.Accent);
            MenuDraw.Fill(new UiRect(p.X + 12, p.Y + 7, 2, 12), UiSkin.Accent);
        }

        /// <summary>구역 제목: 둥근 글 + 오른쪽으로 가는 선. number를 주면 앞에 차례 번호를 붙인다.</summary>
        public static void Head(int x, int y, int w, string text, string number = null)
        {
            if (number != null)
            {
                // 할 차례 번호: 주홍 둥근 표
                var b = new UiRect(x, y, HeadH, HeadH);
                Round(b, UiSkin.RoleGo);
                Fit(b, number, UiSkin.TextOnDark);
                x += HeadH + 5;
                w -= HeadH + 5;
            }
            var st = Round(text, 14, TextAnchor.MiddleLeft);
            int tw = Mathf.CeilToInt(Hud.TextWidth(text, st) / MenuDraw.Scale);
            UiSkin.Label(MenuDraw.ToScreen(new UiRect(x, y, Mathf.Min(tw + 2, w), HeadH)), text, st, UiSkin.Accent);
            if (tw + 14 < w) MenuDraw.Fill(new UiRect(x + tw + 7, y + HeadH / 2, w - tw - 7, 1), UiSkin.Line);
        }

        public const int HeadH = 17;

        /// <summary>종이 칸(카드·이름표). 고르면 금빛 종이에 짙은 테.</summary>
        public static void Paper(UiRect r, bool on)
        {
            if (on) Focus(r);
            var sr = MenuDraw.ToScreen(r);
            if (!UiParts.Draw(on ? UiPart.NoteOn : UiPart.Note, sr, MenuDraw.Scale, 0.6f)) StageGui.Card(sr, on ? UiSkin.Selected : UiSkin.NoteFill, UiSkin.Line);
        }

        /// <summary>NEW 주홍 표. textW = 글 너비.</summary>
        public static void NewTag(int x, int y, string label, int textW)
        {
            var r = new UiRect(x, y, textW + 12, 16);
            MenuDraw.Fill(r, UiSkin.RoleGo);
            Fit(r, label, Color.white);
        }

        /// <summary>지금 고른 칸 둘레의 짙은 주황 테(키보드로 어디에 있는지 보인다).</summary>
        public static void Focus(UiRect r)
        {
            MenuDraw.Fill(new UiRect(r.X - 1, r.Y - 2, r.W + 2, r.H + 4), UiSkin.Accent);
            MenuDraw.Fill(new UiRect(r.X - 2, r.Y - 1, r.W + 4, r.H + 2), UiSkin.Accent);
        }

        /// <summary>종이 단추. on = 지금 고른 값. 마우스를 올리면 조금 밝아진다.</summary>
        public static void Chip(UiRect r, string label, bool on)
        {
            Paper(r, on);
            if (!on && Hover(r)) MenuDraw.Fill(new UiRect(r.X + 3, r.Y + 3, r.W - 6, r.H - 6), HoverGlow);
            Fit(new UiRect(r.X + 3, r.Y, r.W - 6, r.H), label, UiSkin.Text);
        }

        private static readonly Color HoverGlow = new Color(1f, 1f, 1f, 0.35f);

        /// <summary>지금은 누를 수 없는 종이 단추: 자리는 그대로 두고 흐리게.</summary>
        public static void ChipOff(UiRect r, string label)
        {
            var before = GUI.color;
            GUI.color = new Color(before.r, before.g, before.b, before.a * 0.45f);
            Paper(r, false);
            Fit(new UiRect(r.X + 5, r.Y, r.W - 10, r.H), label, UiSkin.Text);
            GUI.color = before;
        }

        /// <summary>난이도 단추: 고르면 그 난이도 색으로 채우고, 아니면 종이 아래에 색 줄. sub는 작은 둘째 줄(최고 등급). levels를 주면 이름 아래에 악보 단계 숫자를 크게 쓴다.</summary>
        public static void Difficulty(UiRect r, string label, string sub, int level, bool on, SongLevelGui levels = null, int levelNumber = 0)
        {
            var col = UiSkin.DifficultyPaper[level];
            if (on)
            {
                Focus(r);
                MenuDraw.Fill(r, col);
            }
            else
            {
                Chip(r, null, false);
                MenuDraw.Fill(new UiRect(r.X + 3, r.Bottom - 3, r.W - 6, 3), col);
            }
            if (levels == null)
            {
                int h = sub != null ? r.H / 2 : r.H;
                Fit(new UiRect(r.X + 2, r.Y + (sub != null ? 1 : 0), r.W - 4, h), label, UiSkin.Text);
                if (sub != null) Fit(new UiRect(r.X + 2, r.Y + h - 1, r.W - 4, h - 1), sub, on ? UiSkin.Text : UiSkin.Dim);
                return;
            }
            // 이름, 단계 숫자, (높은 단추면) 최고 등급을 한 줄씩. 등급이 없어도 숫자는 같은 자리·같은 크기다: 단추마다 숫자 크기가 다르면 큰 쪽이 고른 것처럼 튄다
            Fit(new UiRect(r.X + 2, r.Y + 1, r.W - 4, 16), label, UiSkin.Text);
            levels.Number(new UiRect(r.X + 2, r.Y + 15, r.W - 4, 16), levelNumber, on);
            if (r.H < RankedH) return;
            if (sub != null) Fit(new UiRect(r.X + 2, r.Y + 29, r.W - 4, 16), sub, on ? UiSkin.Text : UiSkin.Dim);
            else MenuDraw.Fill(new UiRect(r.X + r.W / 2 - 4, r.Y + 37, 8, 1), UiSkin.Line); // 아직 등급 없음
        }

        /// <summary>최고 등급 줄까지 들어가는 난이도 단추 높이.</summary>
        public const int RankedH = BandTestLayout.RankedChipH;

        /// <summary>한 줄 스위치: 왼쪽 글, 오른쪽 둥근 스위치(켜면 초록에 손잡이가 오른쪽).</summary>
        public static void Switch(UiRect r, string label, bool on, bool selected)
        {
            if (selected) MenuDraw.Fill(new UiRect(r.X - 4, r.Y, r.W + 8, r.H), UiSkin.Selected);
            const int w = 36, h = 16;
            Fit(new UiRect(r.X, r.Y, r.W - w - 6, r.H), label, UiSkin.Text, TextAnchor.MiddleLeft);
            var t = new UiRect(r.Right - w, r.Y + (r.H - h) / 2, w, h);
            Round(t, on ? UiSkin.SwitchOnEdge : UiSkin.SwitchOffEdge);
            Round(new UiRect(t.X + 1, t.Y + 1, w - 2, h - 2), on ? UiSkin.SwitchOn : UiSkin.SwitchOff);
            Round(new UiRect(on ? t.Right - h + 2 : t.X + 2, t.Y + 2, h - 4, h - 4), on ? UiSkin.TextOnDark : UiSkin.SwitchOffEdge);
        }

        // 양 끝을 두 단계로 깎은 둥근 막대. 작은 크기라 이 정도면 둥글게 보인다.
        private static void Round(UiRect r, Color c)
        {
            MenuDraw.Fill(new UiRect(r.X + 4, r.Y, r.W - 8, r.H), c);
            MenuDraw.Fill(new UiRect(r.X + 2, r.Y + 1, r.W - 4, r.H - 2), c);
            MenuDraw.Fill(new UiRect(r.X + 1, r.Y + 2, r.W - 2, r.H - 4), c);
            MenuDraw.Fill(new UiRect(r.X, r.Y + 4, r.W, r.H - 8), c);
        }

        /// <summary>창에 하나뿐인 주홍 실행 단추. arrow면 글 앞에 ▶. 못 누르면 회색.</summary>
        public static void Go(UiRect r, string label, bool arrow, bool enabled = true)
        {
            var sr = MenuDraw.ToScreen(r);
            float s = MenuDraw.Scale;
            if (!UiSkin.Plank(sr, s, enabled ? UiPart.ButtonGo : UiPart.ButtonLock)) StageGui.Card(sr, enabled ? UiSkin.RoleGo : UiSkin.RoleLock, enabled ? UiSkin.RoleGoRim : UiSkin.RoleLockEdge);
            var ink = enabled ? UiSkin.TextOnDark : UiSkin.RoleLockText;
            if (enabled && Hover(r)) MenuDraw.Fill(new UiRect(r.X + 5, r.Y + 5, r.W - 10, r.H - 11), GoGlow);
            int size = 18, lead = arrow ? 18 : 0;
            var st = Round(label, size, TextAnchor.MiddleLeft);
            while (size > 10 && Hud.TextWidth(label, st) > sr.width - (lead + 36) * s) st = Round(label, --size, TextAnchor.MiddleLeft);
            float tw = Hud.TextWidth(label, st), x = sr.center.x - (tw + lead * s) / 2, cy = sr.center.y - s;
            if (arrow) for (int i = 0; i < 6; i++) UiSkin.Fill(new Rect(x + i * 2 * s, cy - (6 - i) * s, 2 * s, (12 - 2 * i) * s), ink);
            UiSkin.Label(new Rect(x + lead * s, sr.y - s, tw + 4 * s, sr.height), label, st, ink);
        }

        private static readonly Color GoGlow = new Color(1f, 1f, 1f, 0.12f);

        /// <summary>◀ ▶ 종이 단추 하나.</summary>
        public static void Arrow(UiRect r, bool right)
        {
            Chip(r, null, false);
            for (int i = 0; i < 5; i++) MenuDraw.Fill(new UiRect(r.X + r.W / 2 - 3 + i, r.Y + r.H / 2 - (right ? 5 - i : i + 1), 1, 2 * (right ? 5 - i : i + 1)), UiSkin.Accent);
        }

        /// <summary>종이쪽지에 올린 키 안내 한 칸. 다음 칸 x를 돌려준다.</summary>
        public static int Key(int x, int y, string key, string action)
        {
            int w = KeyWidth(key, action);
            var r = new UiRect(x, y - 3, w - KeyGap, MenuLayout.FooterHeight + 6);
            HudZones.Mark(MenuDraw.ToScreen(r)); // 자기 종이가 판이다: KeyHint가 또 바탕을 깔지 않는다
            Paper(r, false);
            MenuDraw.KeyHint(x + KeyPad, y, key, action);
            return x + w;
        }

        public static int KeyWidth(string key, string action) { return MenuDraw.KeyHintWidth(key, action) - 12 + 2 * KeyPad + KeyGap; }

        private const int KeyPad = 9, KeyGap = 7;

        /// <summary>그림을 끼운 자리의 테(흰 종이 테 + 갈색 선). 안쪽 그림 칸을 돌려준다.</summary>
        public static UiRect Mount(UiRect r, int border = 2)
        {
            MenuDraw.Fill(new UiRect(r.X, r.Y, r.W, r.H), UiSkin.WoodDark);
            MenuDraw.Fill(new UiRect(r.X + 1, r.Y + 1, r.W - 2, r.H - 2), UiSkin.KeyFaceHover);
            return new UiRect(r.X + 1 + border, r.Y + 1 + border, r.W - 2 - 2 * border, r.H - 2 - 2 * border);
        }

        /// <summary>라비가 사는 곳 풍경 앞에 선 라비(카드·자세히 칸). sing이면 노래하는 자세로 숨 쉬듯 움직인다.</summary>
        public static void LabiScene(UiRect r, string species, bool sing)
        {
            var sr = MenuDraw.ToScreen(r);
            UiSkin.Fill(sr, UiSkin.BarEmpty);
            PictureCache.DrawCover(sr, PictureCache.Get(TamingSceneRules.FileOf(TamingSceneRules.SceneOf(species), true)), Color.white);
            float pad = sr.height * 0.07f;
            Labi(new Rect(sr.x + pad, sr.y + pad, sr.width - 2 * pad, sr.height - 2 * pad), species, sing, 0f);
        }

        /// <summary>라비 한 마리. 발이 칸 아래에 닿는다. 그림자는 숨쉬기를 따라 움직이지 않는다.</summary>
        public static void Labi(Rect r, string species, bool sing, float phase, bool variant = false)
        {
            if (variant)
            {
                // 루미(색 다른 라비)는 색이 다르니 게임 속 변종 그림을 쓴다
                if (!Repaint) return;
                TitleGlade.DrawShade(new Rect(r.center.x - r.width * 0.36f, r.yMax - r.width * 0.07f, r.width * 0.72f, r.width * 0.13f));
                VillageGui.IconBottom(r, LabiPickerScreen.VariantIcon(species), 3);
                return;
            }
            var tex = sing ? PictureCache.Get(LabiPickerScreen.SingPath(species), LabiPickerScreen.FrontPath(species)) : PictureCache.Get(LabiPickerScreen.FrontPath(species), LabiPickerScreen.AlertPath(species));
            if (tex == null || !Repaint) return;
            float k = Mathf.Min(r.width / tex.width, r.height / tex.height), w = tex.width * k;
            TitleGlade.DrawShade(new Rect(r.center.x - w * 0.43f, r.yMax - w * 0.09f, w * 0.86f, w * 0.15f));
            float wave = sing ? Mathf.Sin(Time.realtimeSinceStartup * 3.7f + phase) * 0.014f : 0f;
            float h = tex.height * k * (1f + wave);
            w *= 1f - wave * 0.6f;
            GUI.DrawTexture(new Rect(r.center.x - w / 2, r.yMax - h, w, h), tex);
        }
    }
}
