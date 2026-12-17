// 역할: 여러 줄 글을 그리기 전에 우리 규칙(WordWrapRules.WrapText)으로 줄을 미리 나눠 주는 도구. 결과를 기억해 다시 쓴다.
// 붙이는 곳: 없음 (정적 도구). Hud.Label·Hud.TextHeight·UiSkin.Label·MenuDraw가 wordWrap 글을 그리거나 잴 때 부른다.
// 왜: Unity 자동 줄바꿈은 한글 낱말 가운데("불어 보/세요")를 끊고 일본어·중국어 문장부호(。、」)를 줄 맨 앞에 보낸다.
// 그리는 곳마다 고치면 빠뜨리므로, 글을 그리는 공용 함수 한곳에서 모든 화면(도움말·안내·알림·대화·도감·메뉴)에 적용한다.
// 성능: 같은 글·글꼴·너비면 지난 결과를 돌려준다(매 프레임 새 문자열·글자 재기를 하지 않게). 너무 많이 쌓이면 비운다.
using System;
using System.Collections.Generic;
using BrambleSong.Core.Logic;
using UnityEngine;
using Unity.Scripting.LifecycleManagement;

namespace BrambleSong
{
    public static class TextWrap
    {
        private const int MaxCached = 1024;

        private struct Key : IEquatable<Key>
        {
            public string Text;
            public Font Font;
            public int FontSize;
            public FontStyle Style;
            public int Width;

            public bool Equals(Key o)
            {
                return Width == o.Width && FontSize == o.FontSize && Style == o.Style
                    && ReferenceEquals(Font, o.Font) && string.Equals(Text, o.Text);
            }

            public override bool Equals(object obj) { return obj is Key && Equals((Key)obj); }

            public override int GetHashCode()
            {
                unchecked
                {
                    int h = Text.GetHashCode();
                    h = h * 31 + Width;
                    h = h * 31 + FontSize;
                    h = h * 31 + (int)Style;
                    // GetInstanceID는 Unity 6.7에서 폐기(오류). 글꼴 객체 해시로 충분하다(같은 글꼴이면 같은 값).
                    h = h * 31 + (Font != null ? System.Runtime.CompilerServices.RuntimeHelpers.GetHashCode(Font) : 0);
                    return h;
                }
            }
        }

        [NoAutoStaticsCleanup] // 빠른 Play(도메인 다시 읽기 끔): 이 클래스의 ResetStatics가 Play마다 직접 되돌린다
        private static readonly Dictionary<Key, string> cache = new Dictionary<Key, string>();
        [NoAutoStaticsCleanup] // 빠른 Play(도메인 다시 읽기 끔): 이 클래스의 ResetStatics가 Play마다 직접 되돌린다
        private static readonly GUIContent measureContent = new GUIContent();
        [NoAutoStaticsCleanup] // 빠른 Play(도메인 다시 읽기 끔): 이 클래스의 ResetStatics가 Play마다 직접 되돌린다
        private static GUIStyle measureStyle;
        [NoAutoStaticsCleanup] // 빠른 Play(도메인 다시 읽기 끔): 이 클래스의 ResetStatics가 Play마다 직접 되돌린다
        private static Func<string, float> measureWidth;

        // 빠른 Play라 지난 Play의 글꼴을 쥔 기억이 남는다. Play마다 맨 먼저 비운다.
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void ResetStatics()
        {
            cache.Clear();
            measureContent.text = null;
            measureStyle = null;
        }

        /// <summary>
        /// style로 rectWidth(화면 픽셀) 칸에 그릴 글을 줄 나눔한 글로 돌려준다.
        /// 줄바꿈하지 않는 글자 모양(wordWrap 꺼짐)이나 서식 글(&lt;color&gt; 등)은 그대로 돌려준다.
        /// </summary>
        public static string For(string text, GUIStyle style, float rectWidth)
        {
            if (string.IsNullOrEmpty(text) || style == null || !style.wordWrap) return text;
            if (style.richText && text.IndexOf('<') >= 0) return text; // 서식 꼬리표 글자는 잴 수 없어 Unity에 맡긴다
            var key = new Key { Text = text, Font = style.font, FontSize = style.fontSize, Style = style.fontStyle, Width = Mathf.FloorToInt(rectWidth) };
            string wrapped;
            if (cache.TryGetValue(key, out wrapped)) return wrapped;

            // 안쪽 여백을 빼고, 재는 값과 그리는 값의 반올림 차이만큼 조금 더 남긴다(Unity가 다시 끊지 않게).
            // 한 줄에 다 들어가는 글은 그대로 둔다(fitWidth): 글 너비에 꼭 맞춘 칸이 여유 몫 때문에 꺾이지 않게.
            float fitWidth = rectWidth - style.padding.horizontal;
            float slack = Mathf.Max(2f, style.fontSize / 6f);
            float maxWidth = fitWidth - slack;
            if (maxWidth <= 0) return text;
            measureStyle = style;
            if (measureWidth == null) measureWidth = MeasureWidth; // 람다를 한 번만 만든다
            wrapped = WordWrapRules.WrapText(text, maxWidth, measureWidth, fitWidth);
            measureStyle = null;
            if (cache.Count >= MaxCached) cache.Clear();
            cache[key] = wrapped;
            return wrapped;
        }

        private static float MeasureWidth(string s)
        {
            measureContent.text = s;
            float w = measureStyle.CalcSize(measureContent).x - measureStyle.padding.horizontal;
            measureContent.text = null;
            return w;
        }
    }
}
