// 역할: 노래에 맞춰 지금 부르는 가사를 그린다. 노래가 게임 언어와 다르면 아래에 게임 언어로 옮긴 줄을 흐린 색으로 덧붙인다.
//       옵션 "노래 가사"를 끄면 아무것도, "가사 번역"을 끄면 번역 줄만 그리지 않는다.
// 붙이는 곳: 없음 (보통 C# 클래스). 공연 화면(BandConcertHud)과 무대 창(StagePanel)이 하나씩 들고 OnGUI에서 Draw를 부른다.
// 왜 Hud.Label을 바로 안 쓰나: 게임 언어가 한국어여도 일본어·중국어 노래의 가사를 보여 준다. 그 노래 말의 글꼴로 그려야 글자가 안 깨진다.
// 곡 고르기 창(SongPickerScreen)은 칸이 좁아 긴 줄을 나눠 그린다(WrappedHeight·DrawWrapped).
// 공연창 새 화면은 무대 그림 위라 부른 쪽이 종이 칸을 깐다: 칸 없이 작은 글만 띄우니 화려한 그림에 묻혀 자막이 없는 줄 알았다(테스트 소감).
// 성능: 글자 모양은 배율·언어·맞춤이 바뀔 때만 만들고, 글은 읽어 둔 것을 그대로 쓴다(매 프레임 새 메모리 없음).
using BrambleSong.Core;
using BrambleSong.Localization;
using BrambleSong.Logic;
using BrambleSong.Settings;
using UnityEngine;

namespace BrambleSong.Village
{
    public sealed class SongLyricLine
    {
        /// <summary>번역 줄이 붙을 때 더 필요한 높이(논리 픽셀). 12px 글꼴 한 줄 16 + 틈 2.</summary>
        public const float TranslationHeight = 18;
        /// <summary>두 줄이 들어가는 가장 낮은 칸(논리 픽셀) = 한 줄 16 둘.</summary>
        public const float TwoLineHeight = 32;
        private const float FadeSeconds = 0.2f; // 줄이 바뀔 때 부드럽게 나타나는 시간(번쩍이지 않게)

        private readonly TextAnchor anchor;
        private GUIStyle original, translated;
        private int styleSize;
        private Language originalLanguage, translatedLanguage;

        public SongLyricLine(TextAnchor anchor = TextAnchor.MiddleCenter)
        {
            this.anchor = anchor;
        }

        /// <summary>이 노래에 번역 줄까지 두 줄을 보여 주는지. 칸 높이를 정하는 화면이 미리 묻는다(줄마다 칸이 들썩이지 않게 곡 전체로 정한다).</summary>
        public static bool TwoLines(SongLyrics lyrics)
        {
            return lyrics != null && GameSettings.ShowLyrics && GameSettings.ShowLyricTranslation && lyrics.NeedsTranslation(Loc.Current);
        }

        /// <summary>지금 보여 줄 가사가 있는지. 가사 뒤에 칸을 까는 화면이 Draw 전에 묻는다.</summary>
        public static bool Showing(SongLyrics lyrics, double seconds)
        {
            return lyrics != null && GameSettings.ShowLyrics && lyrics.IndexAt(seconds) >= 0;
        }

        /// <summary>
        /// seconds = 곡 처음부터 흐른 시간. 지금 보여 줄 가사가 있으면 true(없으면 부른 쪽이 그 자리에 원래 글을 그려도 된다).
        /// box는 한 줄이면 가운데, 두 줄이면 위아래 반씩 쓴다.
        /// </summary>
        public bool Draw(Rect box, SongLyrics lyrics, double seconds)
        {
            if (lyrics == null || !GameSettings.ShowLyrics) return false;
            int i = lyrics.IndexAt(seconds);
            if (i < 0) return false;
            if (Event.current.type != EventType.Repaint) return true;
            RefreshStyles(lyrics.Language);
            float alpha = Mathf.Clamp01((float)(seconds - lyrics.Start(i) + SongLyrics.LeadSeconds) / FadeSeconds);
            var ink = UiSkin.Text;
            ink.a *= alpha;
            if (!TwoLines(lyrics))
            {
                Line(box, lyrics.Text(i), original, ink);
                return true;
            }
            float line = TwoLineHeight / 2 * Hud.UiScale, top = box.center.y - line;
            var dim = UiSkin.Dim;
            dim.a *= alpha;
            Line(new Rect(box.x, top, box.width, line), lyrics.Text(i), original, ink);
            Line(new Rect(box.x, top + line, box.width, line), lyrics.TextIn(i, Loc.Current), translated, dim);
            return true;
        }

        /// <summary>폭이 좁은 자리에 그릴 때 지금 줄에 필요한 높이(화면 픽셀). 보여 줄 가사가 없으면 0.</summary>
        public float WrappedHeight(SongLyrics lyrics, double seconds, float width)
        {
            if (!Showing(lyrics, seconds)) return 0;
            RefreshStyles(lyrics.Language);
            int i = lyrics.IndexAt(seconds);
            return LineHeight(lyrics.Text(i), original, width) + (TwoLines(lyrics) ? LineHeight(lyrics.TextIn(i, Loc.Current), translated, width) : 0);
        }

        /// <summary>긴 줄(대부분 영어)은 띄어쓰기 자리에서 나눠 그린다. 칸 높이는 WrappedHeight로 미리 잡는다.</summary>
        public void DrawWrapped(Rect box, SongLyrics lyrics, double seconds)
        {
            if (Event.current.type != EventType.Repaint || !Showing(lyrics, seconds)) return;
            RefreshStyles(lyrics.Language);
            int i = lyrics.IndexAt(seconds);
            float alpha = Mathf.Clamp01((float)(seconds - lyrics.Start(i) + SongLyrics.LeadSeconds) / FadeSeconds);
            Color ink = UiSkin.Text, dim = UiSkin.Dim;
            ink.a *= alpha;
            dim.a *= alpha;
            float h = LineHeight(lyrics.Text(i), original, box.width);
            Wrapped(new Rect(box.x, box.y, box.width, h), lyrics.Text(i), original, ink);
            if (TwoLines(lyrics)) Wrapped(new Rect(box.x, box.y + h, box.width, box.height - h), lyrics.TextIn(i, Loc.Current), translated, dim);
        }

        private static float LineHeight(string text, GUIStyle style, float width)
        {
            float line = TwoLineHeight / 2 * Hud.UiScale;
            return Hud.TextWidth(text, style) <= width ? line : line * 2; // 가장 긴 줄도 고르기 창 폭의 두 배보다 짧다(tools/fonts/check_text_widths.py의 LYRIC)
        }

        private static void Wrapped(Rect r, string text, GUIStyle style, Color ink)
        {
            float full = Hud.TextWidth(text, style);
            style.wordWrap = full > r.width;
            if (style.wordWrap)
            {
                float w = Mathf.Min(r.width, full * 0.7f); // 마지막 낱말 하나만 아랫줄에 남지 않게 두 줄 길이를 비슷하게
                r = new Rect(r.center.x - w / 2, r.y, w, r.height);
            }
            UiSkin.Label(r, text, style, ink);
            style.wordWrap = false;
        }

        private void Line(Rect r, string text, GUIStyle style, Color ink)
        {
            UiSkin.Label(r, text, style, ink);
        }

        private void RefreshStyles(Language song)
        {
            int size = Hud.Style(12, anchor).fontSize;
            if (original != null && styleSize == size && originalLanguage == song && translatedLanguage == Loc.Current) return;
            styleSize = size;
            originalLanguage = song;
            translatedLanguage = Loc.Current;
            original = new GUIStyle(Hud.Style(12, anchor)) { font = LocFonts.For(song), wordWrap = false };
            translated = new GUIStyle(Hud.Style(12, anchor)) { wordWrap = false };
        }
    }
}
