// 역할: 핵심 놀이 화면의 글자·상자 그리기 도구(OnGUI). 글꼴, 번역, 상자 모양을 한곳에 둔다.
// 붙이는 곳: 없음 (정적 도구). UI·옵션 스레드가 Localizer(번역표)와 Font(4개 언어 픽셀 글꼴)를 꽂는다.
// OnGUI 안에서만 부른다. 스타일은 한 번 만들고 다시 쓴다(매 프레임 할당 줄이기).
using System;
using System.Collections.Generic;
using UnityEngine;

namespace BrambleSong
{
    public static class Hud
    {
        /// <summary>번역표에서 글자를 찾는다. 없으면 null. UI 스레드의 Loc.Get을 꽂는다.</summary>
        public static Func<string, string> Localizer;

        /// <summary>UI 스레드가 꽂는 글꼴. 없으면 OS 한글 글꼴을 쓴다.</summary>
        public static Font CustomFont;

        private static Font fallbackFont;
        private static readonly Dictionary<int, GUIStyle> styles = new Dictionary<int, GUIStyle>();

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
            return string.Format(Text(key, koreanFallback), args);
        }

        public static GUIStyle Style(int size, TextAnchor anchor = TextAnchor.UpperLeft, bool bold = false)
        {
            // 화면이 클수록 글자도 키운다(480×270 기준 크기 × 화면 배율의 절반 정도).
            float k = Mathf.Max(1f, Screen.height / 540f);
            int px = Mathf.RoundToInt(size * k);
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
            st.normal.textColor = new Color(0.95f, 0.92f, 0.84f);
            styles[id] = st;
            return st;
        }

        public static float UiScale { get { return Mathf.Max(1f, Screen.height / 540f); } }

        public static void Box(Rect r, float alpha = 0.78f)
        {
            var c = GUI.color;
            GUI.color = new Color(0.07f, 0.1f, 0.08f, alpha);
            GUI.DrawTexture(r, Texture2D.whiteTexture);
            GUI.color = new Color(0.95f, 0.92f, 0.84f, 0.25f);
            float t = Mathf.Max(1, UiScale);
            GUI.DrawTexture(new Rect(r.x, r.y, r.width, t), Texture2D.whiteTexture);
            GUI.DrawTexture(new Rect(r.x, r.yMax - t, r.width, t), Texture2D.whiteTexture);
            GUI.DrawTexture(new Rect(r.x, r.y, t, r.height), Texture2D.whiteTexture);
            GUI.DrawTexture(new Rect(r.xMax - t, r.y, t, r.height), Texture2D.whiteTexture);
            GUI.color = c;
        }

        public static void Fill(Rect r, Color color)
        {
            var c = GUI.color;
            GUI.color = color;
            GUI.DrawTexture(r, Texture2D.whiteTexture);
            GUI.color = c;
        }

        /// <summary>막대(0~1).</summary>
        public static void Bar(Rect r, float value, Color fill)
        {
            Fill(r, new Color(0.14f, 0.22f, 0.17f));
            Fill(new Rect(r.x, r.y, r.width * Mathf.Clamp01(value), r.height), fill);
        }

        /// <summary>키 그림 칸(작업 규칙 10번: 조작 안내는 키 판 + 짧은 동작 글).</summary>
        public static float KeyCap(float x, float y, string key, string action)
        {
            float s = UiScale;
            var ks = Style(11, TextAnchor.MiddleCenter, true);
            float kw = Mathf.Max(22 * s, ks.CalcSize(new GUIContent(key)).x + 10 * s);
            var kr = new Rect(x, y, kw, 20 * s);
            Fill(kr, new Color(0.93f, 0.89f, 0.78f));
            var c = ks.normal.textColor;
            ks.normal.textColor = new Color(0.16f, 0.1f, 0.05f);
            GUI.Label(kr, key, ks);
            ks.normal.textColor = c;
            var ls = Style(11, TextAnchor.MiddleLeft);
            float lw = ls.CalcSize(new GUIContent(action)).x;
            GUI.Label(new Rect(kr.xMax + 5 * s, y, lw + 4, 20 * s), action, ls);
            return kr.xMax + 5 * s + lw + 14 * s;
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
