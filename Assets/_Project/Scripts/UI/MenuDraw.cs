// 역할: 메뉴 화면을 OnGUI로 그리는 도구. 위치는 논리 픽셀(MenuLayout)로 받고, 정수 UI 배율을 곱해 화면에 그린다.
// 붙이는 곳: 없음 (정적 도구). OnGUI 안에서만 부른다. 스타일은 한 번 만들고 다시 쓴다 (매 프레임 할당 줄이기).
// UI Toolkit 대신 OnGUI를 쓰는 이유: 세계 화면(LowResView)이 OnGUI로 그려져서, UI Toolkit 패널은 그 뒤에 깔려 안 보인다.
using BrambleSong.Localization;
using BrambleSong.Logic;
using UnityEngine;
using Unity.Scripting.LifecycleManagement;

namespace BrambleSong.UI
{
    public static class MenuDraw
    {
        // 색은 UiSkin 표를 그대로 쓴다(크림 종이 위 짙은 갈색 글자).
        public static readonly Color PanelColor = UiSkin.PanelFill;
        public static readonly Color BorderColor = UiSkin.Line;
        public static readonly Color TextColor = UiSkin.Text;
        public static readonly Color DimTextColor = UiSkin.Dim;
        public static readonly Color AccentText = UiSkin.Accent;
        public static readonly Color SelectedColor = UiSkin.Selected;
        public static readonly Color HoverColor = UiSkin.NoteFill;
        public static readonly Color KeyCapColor = new Color(0.90f, 0.86f, 0.74f);
        public static readonly Color KeyCapText = UiSkin.KeyText;
        public static readonly Color BackdropColor = new Color(0.03f, 0.05f, 0.04f, 0.6f);

        /// <summary>메뉴 배율(소수 가능, 세계 그림판·HUD와 같은 배율). 해상도가 달라도 메뉴가 화면에서 같은 비율로 보인다.</summary>
        public static float Scale { get { return ViewFit.UiScale(Screen.width, Screen.height); } }

        /// <summary>글자 배율(정수). 픽셀 글꼴이 12px 격자에 맞아 번지지 않는다. Scale보다 크지 않아 칸을 넘지 않는다.</summary>
        public static int FontScale { get { return ViewFit.FontScale(Screen.width, Screen.height); } }

        public static int LogicalWidth { get { return (int)(Screen.width / Scale); } }
        public static int LogicalHeight { get { return (int)(Screen.height / Scale); } }

        /// <summary>가장 큰 글자 단계. 5 = 60px(논리) — 타이틀 화면 게임 이름에 쓴다.</summary>
        public const int MaxSizeStep = 5;

        // 스타일 묶음: [크기 단계 1~5][정렬 0 왼쪽, 1 가운데, 2 오른쪽][글꼴 칸 0 지금 언어, 1 ja, 2 zh, 3 ko]
        private static readonly GUIStyle[,,] styles = new GUIStyle[MaxSizeStep + 1, 3, 4];
        [NoAutoStaticsCleanup] // 빠른 Play(도메인 다시 읽기 끔): 이 클래스의 ResetStatics가 Play마다 직접 되돌린다
        private static float stylesForScale;
        [NoAutoStaticsCleanup] // 빠른 Play(도메인 다시 읽기 끔): 이 클래스의 ResetStatics가 Play마다 직접 되돌린다
        private static Font stylesForFont;

        // 빠른 Play(도메인 다시 읽기 끔)라 정적 값이 지난 Play에서 남는다. Play마다 맨 먼저(씬보다 앞) 비운다.
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void ResetStatics()
        {
            stylesForScale = 0;
            stylesForFont = null; // 글자 모양 표를 다음에 그릴 때 새로 만든다
        }

        public static Rect ToScreen(UiRect r)
        {
            float s = Scale;
            // 논리 화면이 실제 화면보다 조금 작을 수 있어(나눗셈 나머지) 가운데로 민다.
            float ox = Mathf.Floor((Screen.width - LogicalWidth * s) / 2);
            float oy = Mathf.Floor((Screen.height - LogicalHeight * s) / 2);
            // 소수 배율이라 끝점을 정수 픽셀에 맞춘다(테·선이 번지지 않고 이웃 칸과 틈이 안 생긴다).
            float x = ox + r.X * s, y = oy + r.Y * s, w = r.W * s, h = r.H * s;
            ViewFit.Snap(ref x, ref y, ref w, ref h);
            return new Rect(x, y, w, h);
        }

        /// <summary>마우스 위치(화면 GUI 좌표)를 논리 좌표로.</summary>
        public static Vector2 ToLogical(Vector2 gui)
        {
            float s = Scale;
            float ox = Mathf.Floor((Screen.width - LogicalWidth * s) / 2);
            float oy = Mathf.Floor((Screen.height - LogicalHeight * s) / 2);
            return new Vector2((gui.x - ox) / s, (gui.y - oy) / s);
        }

        public static void Fill(UiRect r, Color c)
        {
            FillScreen(ToScreen(r), c);
        }

        public static void FillScreen(Rect r, Color c)
        {
            var old = GUI.color;
            GUI.color = c;
            GUI.DrawTexture(UiSkin.Snapped(r), Texture2D.whiteTexture); // 소수 배율에서 칸 끝이 번지지 않게
            GUI.color = old;
        }

        public static void Backdrop(Color c)
        {
            FillScreen(new Rect(0, 0, Screen.width, Screen.height), c);
            HudZones.NewLayer(); // 막 위에 뜬 창은 아래 깔린 창과 겹침을 따지지 않는다
        }

        /// <summary>판: 어두운 바탕 + 1픽셀(논리) 테두리 + 모서리 한 칸 깎기 (네모 그대로 두지 않는다, 작업 규칙 10번).</summary>
        public static void Panel(UiRect r)
        {
            // 모든 메뉴 창은 같은 나무 테 판 (UiSkin 한곳에서 모양을 정한다).
            var sr = ToScreen(r);
            HudZones.Mark(sr); // 판 자리를 적어 겹침을 잡는다(HudZones)
            UiSkin.Frame(sr, Scale);
        }

        /// <summary>예전 판(얇은 선). 새 판으로 바꾼 뒤 한 버전 남긴다 (작업 규칙 9번).</summary>
        [System.Obsolete("Panel(나무 테 판)을 쓴다")]
        public static void FlatPanel(UiRect r)
        {
            Fill(new UiRect(r.X + 1, r.Y, r.W - 2, r.H), PanelColor);
            Fill(new UiRect(r.X, r.Y + 1, 1, r.H - 2), PanelColor);
            Fill(new UiRect(r.Right - 1, r.Y + 1, 1, r.H - 2), PanelColor);
            Fill(new UiRect(r.X + 2, r.Y + 1, r.W - 4, 1), BorderColor);
            Fill(new UiRect(r.X + 2, r.Bottom - 2, r.W - 4, 1), BorderColor);
            Fill(new UiRect(r.X + 1, r.Y + 2, 1, r.H - 4), BorderColor);
            Fill(new UiRect(r.Right - 2, r.Y + 2, 1, r.H - 4), BorderColor);
        }

        public static GUIStyle Style(int sizeStep, TextAnchor anchor)
        {
            return StyleFor(sizeStep, anchor, 0, LocFonts.Current);
        }

        /// <summary>다른 언어 글꼴로 그리는 스타일 (언어 고르기 칸에서 각 언어 이름을 그 언어 글꼴로).</summary>
        public static GUIStyle StyleIn(Language language, int sizeStep, TextAnchor anchor)
        {
            int slot = language == Language.Japanese ? 1 : language == Language.ChineseSimplified ? 2 : 3;
            return StyleFor(sizeStep, anchor, slot, LocFonts.For(language));
        }

        private static GUIStyle StyleFor(int sizeStep, TextAnchor anchor, int fontSlot, Font font)
        {
            float s = Scale; // 부드러운 글꼴이라 칸과 같은 소수 배율로 키운다
            if (stylesForScale != s || stylesForFont != LocFonts.Current)
            {
                // 배율·언어가 바뀌면 스타일을 새로 만든다 (드문 일).
                System.Array.Clear(styles, 0, styles.Length);
                stylesForScale = s;
                stylesForFont = LocFonts.Current;
            }
            int a = anchor == TextAnchor.MiddleCenter || anchor == TextAnchor.UpperCenter ? 1
                : anchor == TextAnchor.MiddleRight || anchor == TextAnchor.UpperRight ? 2 : 0;
            int step = Mathf.Clamp(sizeStep, 1, MaxSizeStep);
            var st = styles[step, a, fontSlot];
            if (st == null)
            {
                st = new GUIStyle(GUI.skin.label)
                {
                    font = font,
                    fontSize = LocFonts.SizeFor(step * s),
                    alignment = anchor,
                    wordWrap = false,
                    clipping = TextClipping.Overflow,
                    padding = new RectOffset(0, 0, 0, 0),
                    margin = new RectOffset(0, 0, 0, 0),
                };
                st.normal.textColor = TextColor;
                styles[step, a, fontSlot] = st;
            }
            // 위 맞춤과 가운데 맞춤이 한 벌을 같이 쓴다. 먼저 만든 쪽 맞춤이 남으면 메뉴 줄 글이 위로 붙어 보여서(서식지 멈춤 메뉴), 부를 때마다 맞춘다.
            if (st.alignment != anchor) st.alignment = anchor;
            return st;
        }

        /// <summary>글자. 색은 잠깐 바꿨다 되돌린다. 칸보다 길면 에디터에서 알린다 (화면 글자 잘림 규칙).</summary>
        public static void Text(UiRect r, string text, GUIStyle style, Color color)
        {
            var rect = ToScreen(r);
            var old = style.normal.textColor;
            style.normal.textColor = color;
            DrawPlain(rect, text, style);
            style.normal.textColor = old;
        }

        public static void Text(UiRect r, string text, Color color)
        {
            Text(r, text, Style(1, TextAnchor.MiddleLeft), color);
        }

        /// <summary>여러 줄 글 (안내 칸). 칸 너비에서 줄을 바꾼다.</summary>
        public static void Wrapped(UiRect r, string text, Color color)
        {
            var st = Style(1, TextAnchor.UpperLeft);
            // 한 줄용(가운데 맞춤)과 스타일을 같이 쓴다: 맞춤을 여기서 정하지 않으면 여러 줄 글이 칸 가운데로 내려온다.
            var anchor = st.alignment;
            st.alignment = TextAnchor.UpperLeft;
            st.wordWrap = true;
            var old = st.normal.textColor;
            st.normal.textColor = color;
            DrawPlain(ToScreen(r), text, st);
            st.normal.textColor = old;
            st.alignment = anchor;
            st.wordWrap = false;
        }

        /// <summary>
        /// 메뉴 줄(row) 옆에 뜨는 확인 안내 칸("한 번 더 누르면 새로 시작해요" 등). 판 옆 빈자리에 테 두른 칸으로 그려
        /// 아래 키 안내 띠·판에 가리지 않는다(MenuLayout.SideNote). 글 너비에 맞춰 줄을 바꾸고 칸 높이를 늘린다.
        /// </summary>
        public static void SideNote(UiRect panel, UiRect row, string text, Color color)
        {
            if (string.IsNullOrEmpty(text)) return;
            int w = LogicalWidth, h = LogicalHeight;
            var bar = MenuLayout.BottomBar(w, h);
            int noteW = System.Math.Min(240, System.Math.Max(140, System.Math.Max(panel.X, w - panel.Right) - 10 - MenuLayout.Margin)); // 넓은 쪽 옆자리에 맞춘다
            float s = Scale;
            var st = Style(1, TextAnchor.UpperLeft);
            int textW = noteW - 30;
            st.wordWrap = true; // 스타일은 한 줄 글과 같이 쓴다: 켜지 않고 재면 한 줄 높이가 나와 글이 칸 아래로 삐져나왔다
            int textH = Mathf.CeilToInt(Hud.TextHeight(text, st, textW * s) / s);
            st.wordWrap = false;
            int noteH = textH + 16;
            var r = MenuLayout.SideNote(panel, row, noteW, noteH, w, bar.Y - 5);
            Panel(r);
            UiSkin.Icon(ToScreen(new UiRect(r.X + 8, r.Y + 8, 12, 12)), UiIcon.Info, UiSkin.Accent);
            Wrapped(new UiRect(r.X + 24, r.Y + 8, textW, textH), text, color);
        }

        /// <summary>
        /// 키 그림 칸 + 짧은 동작 글 (작업 규칙 10번). x부터 그리고, 다음 칸이 시작할 논리 x를 돌려준다.
        /// </summary>
        public static int KeyHint(int x, int y, string key, string action, float fill = 0f)
        {
            var ks = Style(1, TextAnchor.MiddleCenter);
            float s = Scale;
            int keyW = Mathf.Max(16, Mathf.CeilToInt(ks.CalcSize(TempContent(key)).x / s) + 8);
            var keyRect = new UiRect(x, y + 2, keyW, MenuLayout.FooterHeight - 4);
            var ls = Style(1, TextAnchor.MiddleLeft);
            int labelW = Mathf.CeilToInt(ls.CalcSize(TempContent(action)).x / s);
            if (labelW > 0) UiSkin.HintPlate(ToScreen(new UiRect(x, y, keyW + 4 + labelW, MenuLayout.FooterHeight)), s);
            // 꾹 누르는 키: 누른 만큼 왼쪽부터 금빛으로 찬다(글이 어두운 색이라 위에 얹힌 글이 그대로 읽힌다).
            if (fill > 0f) Fill(new UiRect(x - 2, y, Mathf.RoundToInt((keyW + 8 + labelW) * Mathf.Clamp01(fill)), MenuLayout.FooterHeight), UiSkin.RoleGold);
            UiSkin.KeyFaceRect(ToScreen(keyRect), Scale, false);
            Text(new UiRect(keyRect.X, keyRect.Y - 1, keyRect.W, keyRect.H), key, ks, KeyCapText); // 아래 그림자만큼 글을 위로
            Text(new UiRect(keyRect.Right + 4, y, labelW + 2, MenuLayout.FooterHeight), action, ls, TextColor);
            return keyRect.Right + 4 + labelW + 12;
        }

        /// <summary>키 안내 줄의 전체 너비(가운데 맞춤용). KeyHint와 같은 계산.</summary>
        public static int KeyHintWidth(string key, string action)
        {
            float s = Scale;
            int keyW = Mathf.Max(16, Mathf.CeilToInt(Style(1, TextAnchor.MiddleCenter).CalcSize(TempContent(key)).x / s) + 8);
            int labelW = Mathf.CeilToInt(Style(1, TextAnchor.MiddleLeft).CalcSize(TempContent(action)).x / s);
            return keyW + 4 + labelW + 12;
        }

        private static readonly GUIContent tempContent = new GUIContent();

        /// <summary>
        /// 글자만 그린다. GUI.Label 대신 쓰는 이유: Label은 마우스가 올라가면 hover(올림) 상태 색으로 바뀔 수 있어
        /// 제목 같은 그멜 글이 버튼처럼 반응해 보였다. 칸이 골라졌는지는 Item이 바탕색으로 따로 보여 준다.
        /// </summary>
        private static void DrawPlain(Rect rect, string text, GUIStyle style)
        {
            if (Event.current.type != EventType.Repaint) return;
            rect = UiSkin.Snapped(rect); // 소수 배율에서 글이 반 픽셀에 놓이지 않게
            style.Draw(rect, TempContent(TextWrap.For(text, style, rect.width)), false, false, false, false); // 줄바꿈 글은 미리 나눈다
            HudZones.CheckText(rect, text, style); // 테스터 버전: 창 밖으로 나간 글을 일지에 적는다
        }

        private static GUIContent TempContent(string text)
        {
            tempContent.text = text;
            return tempContent;
        }

        /// <summary>누르면 목록이 펼쳐진다는 ▼ 표시. 글꼴에 없는 글자라 줄로 그린다.</summary>
        public static void DownArrow(int cx, int cy, Color c)
        {
            for (int i = 0; i < 5; i++) Fill(new UiRect(cx - 4 + i, cy - 2 + i, 9 - 2 * i, 1), c);
        }

        /// <summary>메뉴 칸 하나 (고른 칸은 밝게, 흐린 칸은 흐린 글자).</summary>
        /// <summary>아이콘 + 글 메뉴 줄 (타이틀·일시정지). 아이콘은 2배 크기, 고르면 금색.</summary>
        public static void IconItem(UiRect r, UiIcon icon, string text, bool selected, bool enabled)
        {
            float s = Scale;
            if (selected) UiSkin.SelectBar(ToScreen(r), s);
            var col = !enabled ? DimTextColor : TextColor;
            var ir = ToScreen(new UiRect(r.X + 12, r.Y + (r.H - 16) / 2, 16, 16));
            UiSkin.Icon(ir, icon, enabled ? (selected ? UiSkin.Accent : UiSkin.Dim) : DimTextColor);
            Text(new UiRect(r.X + 36, r.Y, r.W - 40, r.H), text, Style(1, TextAnchor.MiddleLeft), col);
        }

        /// <summary>화면 아래 조작 안내 띠. 키 안내 줄(bar) 뒤에 깔아 배경 그림과 나눈다.</summary>
        public static void KeyStrip(UiRect bar)
        {
            float s = Scale;
            var r = ToScreen(new UiRect(0, bar.Y - 5, LogicalWidth, bar.H + 10));
            r.x = 0; r.width = Screen.width;
            UiSkin.Strip(r, s);
        }

        /// <summary>판 안의 가는 나눔 선(메뉴 묶음 사이).</summary>
        public static void Divider(int x, int y, int w)
        {
            Fill(new UiRect(x, y, w, 1), UiSkin.Line);
        }

        /// <summary>제목 글에 어두운 테를 둘러 그린다(배경 그림 위에서도 또렷하게).</summary>
        public static void OutlinedText(UiRect r, string text, GUIStyle style, Color color)
        {
            UiSkin.OutlinedLabel(ToScreen(r), text, style, color, Scale);
        }

        /// <summary>
        /// Item으로 그린 줄에서 누른 자리가 ◀이면 -1, ▶이면 +1, 아니면 0. 그릴 때와 같은 글꼴·정렬로 글자 자리를 잰다.
        /// 누를 때 한 번만 부르므로(매 프레임 아님) 글을 잘라 재도 괜찮다.
        /// </summary>
        public static int ArrowClick(UiRect r, string text, TextAnchor anchor, float logicalX)
        {
            if (string.IsNullOrEmpty(text)) return 0;
            int left = text.IndexOf('◀'), right = text.LastIndexOf('▶');
            if (left < 0 && right < 0) return 0;
            var st = Style(1, anchor);
            float s = Scale;
            float full = st.CalcSize(TempContent(text)).x / s;
            float x0 = anchor == TextAnchor.MiddleLeft ? r.X + 8 : anchor == TextAnchor.MiddleRight ? r.X + r.W - full : r.X + (r.W - full) * 0.5f;
            float arrowW = st.CalcSize(TempContent("◀")).x / s;
            float leftX = left < 0 ? float.NaN : x0 + st.CalcSize(TempContent(text.Substring(0, left))).x / s + arrowW * 0.5f;
            float rightX = right < 0 ? float.NaN : x0 + st.CalcSize(TempContent(text.Substring(0, right))).x / s + arrowW * 0.5f;
            return ArrowClickRules.Direction(logicalX, leftX, rightX, arrowW);
        }

        public static void Item(UiRect r, string text, bool selected, bool enabled, TextAnchor anchor)
        {
            if (selected) UiSkin.SelectBar(ToScreen(r), Scale); // 왼쪽 표시 막대: 고른 칸이 색만으로 구분되지 않게
            var st = Style(1, anchor);
            var pad = anchor == TextAnchor.MiddleLeft ? new UiRect(r.X + 8, r.Y, r.W - 8, r.H) : r;
            Text(pad, text, st, !enabled ? DimTextColor : TextColor);
        }

    }
}
