// 역할: 핵심 놀이 화면의 글자·상자 그리기 도구(OnGUI). 글꼴, 번역, 상자 모양을 한곳에 둔다.
// 붙이는 곳: 없음 (정적 도구). UI·옵션 스레드가 Localizer(번역표)와 Font(4개 언어 픽셀 글꼴)를 꽂는다.
// OnGUI 안에서만 부른다. 스타일은 한 번 만들고 다시 쓴다(매 프레임 할당 줄이기).
using System;
using System.Collections.Generic;
using BrambleSong.Logic;
using UnityEngine;
using Unity.Scripting.LifecycleManagement;

namespace BrambleSong
{
    public static class Hud
    {
        /// <summary>번역표에서 글자를 찾는다. 없으면 null. UI 스레드의 Loc.Get을 꽂는다.</summary>
        [NoAutoStaticsCleanup] // 빠른 Play(도메인 다시 읽기 끔): 이 클래스의 ResetStatics가 Play마다 직접 되돌린다
        public static Func<string, string> Localizer;

        /// <summary>UI 스레드가 꽂는 글꼴. 없으면 OS 한글 글꼴을 쓴다.</summary>
        [NoAutoStaticsCleanup] // 빠른 Play(도메인 다시 읽기 끔): 이 클래스의 ResetStatics가 Play마다 직접 되돌린다
        public static Font CustomFont;

        [NoAutoStaticsCleanup] // 빠른 Play(도메인 다시 읽기 끔): 이 클래스의 ResetStatics가 Play마다 직접 되돌린다
        private static Font fallbackFont;
        [NoAutoStaticsCleanup] // 빠른 Play(도메인 다시 읽기 끔): 이 클래스의 ResetStatics가 Play마다 직접 되돌린다
        private static readonly Dictionary<int, GUIStyle> styles = new Dictionary<int, GUIStyle>();

        // 빠른 Play(도메인 다시 읽기 끔)라 정적 값이 지난 Play에서 남는다. Play마다 맨 먼저(씬보다 앞) 비운다.
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void ResetStatics()
        {
            fallbackFont = null;
            styles.Clear(); // 지난 Play의 글꼴을 쥔 글자 모양을 버린다
            measureContent.text = null;
            drawContent.text = null;
            // Localizer·CustomFont는 LocHookup이 BeforeSceneLoad에서 다시 꽂는다.
        }

        /// <summary>번역 키로 글자를 받는다. 번역표에 없으면 한국어 기본 글자를 쓴다.</summary>
        public static string Text(string key, string koreanFallback)
        {
            if (Localizer != null)
            {
                var t = Localizer(key);
                if (!string.IsNullOrEmpty(t) && t != key) return t;
            }
            return koreanFallback;
        }

        /// <summary>{0} 자리에 값을 넣는 번역 글자.</summary>
        public static string Format(string key, string koreanFallback, params object[] args)
        {
            return KoreanParticles.Resolve(string.Format(Text(key, koreanFallback), args));
        }

        public static GUIStyle Style(int size, TextAnchor anchor = TextAnchor.UpperLeft, bool bold = false)
        {
            // size는 예전 픽셀 글꼴 때의 기준 크기(11~24)다. 화면마다 정한 칸이 그 글자 크기(12·18·24)에 맞춰져 있어 단계는 그대로 두고,
            // 부드러운 글꼴이라 소수 배율에서도 칸과 같은 배율로 키운다(해상도가 달라도 글과 칸 비율이 같다).
            int px = FontPixels(size);
            int id = px * 100 + (int)anchor * 2 + (bold ? 1 : 0);
            GUIStyle st;
            if (styles.TryGetValue(id, out st))
            {
                st.font = CurrentFont();
                return st;
            }
            st = new GUIStyle(GUI.skin.label)
            {
                fontSize = px,
                alignment = anchor,
                wordWrap = true,
                richText = true,
                fontStyle = bold ? FontStyle.Bold : FontStyle.Normal,
                font = CurrentFont(),
            };
            st.clipping = TextClipping.Overflow; // 칸 높이가 한 줄보다 조금 낮아도 한자 위아래가 잘리지 않게
            st.normal.textColor = UiSkin.Text;
            styles[id] = st;
            return st;
        }

        /// <summary>기준 크기(11~24)를 화면 글자 크기로: 논리 12·18·24픽셀 단계 × 화면 배율.</summary>
        private static int FontPixels(int size)
        {
            int steps = Mathf.Max(2, Mathf.RoundToInt(size * 2 / 12f));
            return Mathf.Max(8, Mathf.RoundToInt(steps * 6 * UiScale));
        }

        /// <summary>글자 배율(정수). 칸 배율 이하 가장 큰 정수: 720p는 1, 1080p는 2, 1440p는 2, 2160p는 4.</summary>
        public static int IntScale { get { return BrambleSong.Logic.ViewFit.FontScale(Screen.width, Screen.height); } }

        /// <summary>칸 배율(소수 가능, 세계 그림판과 같은 배율). 글자 크기만 IntScale(정수)로 정한다.</summary>
        public static float UiScale { get { return BrambleSong.Logic.ViewFit.UiScale(Screen.width, Screen.height); } }

        /// <summary>
        /// 놀이 화면의 상자. 모든 창이 같은 나무 테 판(UiSkin.Frame)을 쓴다 (사용자 요청: 칸이 나뉘어 보이게).
        /// alpha는 판 안쪽이 비치는 정도(세계 그림 위 작은 안내는 조금 더 비치게).
        /// </summary>
        public static void Box(Rect r, float alpha = 0.78f)
        {
            var fill = UiSkin.PanelFill;
            fill.a = Mathf.Clamp01(alpha + 0.16f); // 테가 생겨 글이 판 안에 갇히므로 판을 조금 더 진하게
            float s = UiScale;
            HudZones.Mark(r); // 판 자리를 적어 겹침을 잡는다(HudZones)
            // 한 줄짜리 작은 칸은 얇은 테 (두꺼운 테가 안쪽 글·키 판을 가리지 않게)
            if (r.height < UiSkin.ThinFrameBelow * s) UiSkin.ThinFrame(r, s, fill);
            else UiSkin.Frame(r, s, fill);
        }

        /// <summary>테 없이 판만(작은 말풍선·목록 줄처럼 테가 겹쳐 보이면 안 되는 곳).</summary>
        public static void PlainBox(Rect r, float alpha = 0.78f)
        {
            // 테 없는 판(말풍선·얻은 것 알림)도 판 자리를 적는다(HudZones). 안 적으면 그 안의 글이 주변 다른 판과 견주어져
            // "칸넘침"으로 잘못 적히고(12-17 일지 "나무 +1"), 말풍선끼리 겹쳐도 "화면겹침"으로 잡히지 않았다.
            HudZones.Mark(r);
            var fill = UiSkin.SectionFill;
            fill.a = alpha;
            UiSkin.Fill(r, fill);
        }

        public static void Fill(Rect r, Color color)
        {
            var c = GUI.color;
            GUI.color = color;
            GUI.DrawTexture(UiSkin.Snapped(r), Texture2D.whiteTexture); // 소수 배율에서 칸 끝이 번지지 않게
            GUI.color = c;
        }

        /// <summary>막대(0~1).</summary>
        public static void Bar(Rect r, float value, Color fill)
        {
            // 바깥 어두운 선을 둘러 배경(풀밭) 위에서도 막대 경계가 보이게 한다.
            float px = UiScale;
            Fill(new Rect(r.x - px, r.y - px, r.width + 2 * px, r.height + 2 * px), UiSkin.Outline);
            Fill(r, UiSkin.BarEmpty);
            Fill(new Rect(r.x, r.y, r.width * Mathf.Clamp01(value), r.height), fill);
        }

        /// <summary>키 그림 칸(작업 규칙 10번: 조작 안내는 키 판 + 짧은 동작 글).</summary>
        // 글 크기를 잴 때 쓰는 그릇. OnGUI는 한 프레임에 여러 번 불려서 new GUIContent를 하면 가비지가 쌓인다.
        [NoAutoStaticsCleanup] // 빠른 Play(도메인 다시 읽기 끔): 이 클래스의 ResetStatics가 Play마다 직접 되돌린다
        private static readonly GUIContent measureContent = new GUIContent();

        [NoAutoStaticsCleanup] // 빠른 Play(도메인 다시 읽기 끔): 이 클래스의 ResetStatics가 Play마다 직접 되돌린다
        private static readonly GUIContent drawContent = new GUIContent();

        /// <summary>그리기용 글 그릇(매번 new GUIContent를 하지 않게). 다음 부름에서 덮어쓰니 바로 쓴다.</summary>
        public static GUIContent Content(string text)
        {
            drawContent.text = text;
            return drawContent;
        }

        /// <summary>
        /// 글만 그린다. GUI.Label 대신 쓴다: GUI.Label은 마우스가 올라가면 글자 모양의 hover(올림) 상태로 그려서
        /// 버튼이 아닌 글이 버튼처럼 색이 바뀌어 보였다(사용자 지적). 여기서는 늘 보통 상태로만 그린다.
        /// </summary>
        public static void Label(Rect r, string text, GUIStyle style)
        {
            if (Event.current == null || Event.current.type != EventType.Repaint || string.IsNullOrEmpty(text)) return;
            r = UiSkin.Snapped(r); // 소수 배율에서 글이 반 픽셀에 놓여 획이 뭉개지지 않게
            // 줄바꿈 글은 낱말·금칙 규칙으로 미리 나눈다(TextWrap 설명 참고).
            style.Draw(r, Content(TextWrap.For(text, style, r.width)), false, false, false, false);
            HudZones.CheckText(r, text, style); // 에디터·개발 빌드: 창 밖으로 나간 글을 일지에 적는다
        }

        public static void Label(Rect r, string text)
        {
            Label(r, text, GUI.skin.label);
        }

        /// <summary>글이 칸 너비에서 줄바꿈된 높이. 길이가 바뀌는 글은 이걸로 칸 높이를 정한다(작업 규칙 2번).</summary>
        public static float TextHeight(string text, GUIStyle style, float width)
        {
            measureContent.text = TextWrap.For(text, style, width); // 그릴 때와 같은 줄 나눔으로 잰다
            return style.CalcHeight(measureContent, width);
        }

        /// <summary>글이 한 줄일 때의 너비.</summary>
        public static float TextWidth(string text, GUIStyle style)
        {
            measureContent.text = text;
            return style.CalcSize(measureContent).x;
        }

        /// <summary>키 안내 칸 하나(키 판 + 동작 글)의 너비. 오른쪽 끝에 맞춰 놓을 때 먼저 잰다.</summary>
        public static float KeyCapWidth(string key, string action)
        {
            float s = UiScale;
            float kw = Mathf.Max(22 * s, TextWidth(key, Style(11, TextAnchor.MiddleCenter, true)) + 10 * s);
            return kw + 5 * s + TextWidth(action, Style(11, TextAnchor.MiddleLeft)) + 4;
        }

        public static float KeyCap(float x, float y, string key, string action)
        {
            return KeyCap(x, y, key, action, ClickAction.None);
        }

        /// <summary>
        /// 키 안내 칸. click을 주면 마우스로 칸(키+글)을 눌러도 그 행동을 한 것으로 친다(사용자 요청: 되도록 클릭으로).
        /// 마우스를 올리면 키 판이 밝아져 누를 수 있다는 것을 보여 준다.
        /// </summary>
        public static float KeyCap(float x, float y, string key, string action, ClickAction click)
        {
            float s = UiScale;
            var ks = Style(11, TextAnchor.MiddleCenter, true);
            float kw = Mathf.Max(22 * s, TextWidth(key, ks) + 10 * s);
            var kr = new Rect(x, y, kw, 20 * s);
            var ls0 = Style(11, TextAnchor.MiddleLeft);
            float totalW = kw + 5 * s + TextWidth(action, ls0) + 4;
            bool hover = click != ClickAction.None && ClickArea(new Rect(x, y, totalW, 20 * s), click);
            HudZones.CheckInside(new Rect(x, y, totalW, 20 * s), key + " " + action); // 키 안내 칸이 창 밖으로 나가면 적는다
            if (!string.IsNullOrEmpty(action)) UiSkin.HintPlate(new Rect(x, y, totalW, 20 * s), s);
            UiSkin.KeyFaceRect(kr, s, hover);
            var c = ks.normal.textColor;
            ks.normal.textColor = UiSkin.KeyText;
            Hud.Label(new Rect(kr.x, kr.y - s, kr.width, kr.height), key, ks); // 아래 그림자만큼 글을 위로
            ks.normal.textColor = c;
            var ls = Style(11, TextAnchor.MiddleLeft);
            float lw = TextWidth(action, ls);
            Hud.Label(new Rect(kr.xMax + 5 * s, y, lw + 4, 20 * s), action, ls);
            return kr.xMax + 5 * s + lw + 14 * s;
        }

        /// <summary>
        /// 마우스가 칸 위에 있는지 알려 주고, 왼쪽 단추로 누르면 행동을 넣는다. 일시정지 중에는 누르지 않는다.
        /// 고르기 칸(악기, 도감 줄 등)도 이걸로 누를 수 있게 한다.
        /// </summary>
        public static bool ClickArea(Rect r, ClickAction click)
        {
            var e = Event.current;
            if (e == null || BrambleSong.UI.PauseService.IsPaused) return false;
            bool inside = r.Contains(e.mousePosition);
            if (inside && e.type == EventType.MouseDown && e.button == 0)
            {
                PlayInput.Click(click);
                e.Use();
            }
            return inside;
        }

        private static Font CurrentFont()
        {
            if (CustomFont != null) return CustomFont;
            if (fallbackFont == null)
                fallbackFont = UnityEngine.Font.CreateDynamicFontFromOSFont(new[] { "Malgun Gothic", "Apple SD Gothic Neo", "Noto Sans CJK KR", "NanumGothic", "Arial" }, 16);
            return fallbackFont;
        }
    }
}
