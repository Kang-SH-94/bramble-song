// 역할: 공연창 가사 자막을 옵션 "자막 자리"에 맞춰 그린다: 화면 맨 아래, 누르는 자리 바로 아래, 노트 길 오른쪽 옆.
//       맨 위 자리는 곡 이름·점수와 한 줄이라 BandSceneHud가 SongLyricLine으로 그린다.
// 붙이는 곳: 없음 (보통 C# 클래스). BandSceneHud가 하나 들고 OnGUI에서 Draw를 부른다. 자리 숫자는 LyricPlaceRules.
// 왜 글이 큰가: 노트를 보면서 곁눈으로 읽어야 해서 16px로 그리고, 칸에 안 들어가는 긴 줄만 줄인다.
// 성능: 글자 모양은 배율·언어가 바뀔 때만, 크기는 줄이 바뀔 때만 정한다(매 프레임 새 메모리 없음).
using BrambleSong.Core;
using BrambleSong.Localization;
using BrambleSong.Logic;
using BrambleSong.Settings;
using UnityEngine;

namespace BrambleSong.Village
{
    public sealed class StageLyricLine
    {
        private const float FadeSeconds = 0.2f; // 줄이 바뀔 때 부드럽게 나타나는 시간(번쩍이지 않게)
        private const float SidePadding = 10, SideGap = 4;
        private static readonly int[] Sizes = { 16, 14, 12 };
        // 어두운 노트 길 위라 밝은 글씨. 칸은 길보다 조금 더 어둡게만 깔아 노트보다 튀지 않는다
        private static readonly Color StripFill = new Color(0.05f, 0.04f, 0.1f, 0.72f), StripInk = new Color(1f, 0.95f, 0.84f), StripDim = new Color(0.85f, 0.8f, 0.9f);

        private readonly GUIStyle[] styles = new GUIStyle[Sizes.Length];
        private GUIStyle wrapped, translated, translatedWrapped;
        private int styleSize;
        private Language songLanguage, gameLanguage;
        private SongLyrics fitLyrics;
        private int fitLine;
        private float fitWidth;
        private GUIStyle fit; // 지금 줄에 맞는 글자 모양

        /// <summary>이 곡에서 키 판이 놓일 높이(디자인 픽셀).</summary>
        public static float KeyY(SongLyrics lyrics)
        {
            return LyricPlaceRules.KeyY(GameSettings.LyricPlace, lyrics != null && GameSettings.ShowLyrics, SongLyricLine.TwoLines(lyrics));
        }

        /// <param name="u">디자인 픽셀 하나의 화면 크기.</param>
        /// <param name="s">글 칸 배율.</param>
        public void Draw(SongLyrics lyrics, int keys, Rect view, float centerX, float u, float s, double seconds)
        {
            if (Event.current.type != EventType.Repaint || !SongLyricLine.Showing(lyrics, seconds)) return;
            int i = lyrics.IndexAt(seconds);
            RefreshStyles(lyrics.Language);
            bool two = SongLyricLine.TwoLines(lyrics);
            float alpha = Mathf.Clamp01((float)(seconds - lyrics.Start(i) + SongLyrics.LeadSeconds) / FadeSeconds);
            if (GameSettings.LyricPlace == LyricPlace.Side) DrawSide(lyrics, i, two, keys, view, u, s, alpha);
            else DrawStrip(lyrics, i, two, view, centerX, u, s, alpha);
        }

        private void DrawStrip(SongLyrics lyrics, int i, bool two, Rect view, float centerX, float u, float s, float alpha)
        {
            float top, height, width;
            LyricPlaceRules.Strip(GameSettings.LyricPlace, two, out top, out height, out width);
            var box = new Rect(centerX - width * u / 2, view.y + top * u, width * u, height * u);
            HudZones.Mark(box);
            RhythmPaint.Bar(box, StripFill);
            var style = Fit(lyrics, i, box.width - 2 * SidePadding * s, styles[Sizes.Length - 1]);
            var first = two ? new Rect(box.x, box.y + 2 * s, box.width, 20 * s) : box;
            UiSkin.Label(first, lyrics.Text(i), style, Fade(StripInk, alpha));
            if (two) UiSkin.Label(new Rect(box.x, first.yMax, box.width, 16 * s), lyrics.TextIn(i, Loc.Current), translated, Fade(StripDim, alpha));
        }

        private void DrawSide(SongLyrics lyrics, int i, bool two, int keys, Rect view, float u, float s, float alpha)
        {
            float left, width;
            LyricPlaceRules.Side(keys, out left, out width);
            float inner = width * u - 2 * SidePadding * s;
            // 길 옆은 좁다: 큰 글씨로 한 줄에 안 들어가면 작은 글씨로 줄을 나누고, 칸을 위로 늘린다
            var style = Fit(lyrics, i, inner, wrapped);
            string text = lyrics.Text(i), other = two ? lyrics.TextIn(i, Loc.Current) : null;
            float h = Mathf.Max(18 * s, Hud.TextHeight(text, style, inner)), h2 = two ? Mathf.Max(16 * s, Hud.TextHeight(other, translatedWrapped, inner)) : 0;
            float height = h + h2 + 2 * SideGap * s;
            var box = new Rect(view.x + left * u, view.y + LyricPlaceRules.SideBottom * u - height, width * u, height);
            HudZones.Mark(box);
            UiSkin.ThinFrame(box, s, UiSkin.PanelFill);
            UiSkin.Label(new Rect(box.x + SidePadding * s, box.y + SideGap * s, inner, h), text, style, Fade(UiSkin.Text, alpha));
            if (two) UiSkin.Label(new Rect(box.x + SidePadding * s, box.y + SideGap * s + h, inner, h2), other, translatedWrapped, Fade(UiSkin.Dim, alpha));
        }

        /// <summary>이 줄이 한 줄에 들어가는 가장 큰 글자 모양. 가장 작은 것도 안 들어가면 last.</summary>
        private GUIStyle Fit(SongLyrics lyrics, int line, float width, GUIStyle last)
        {
            if (fit != null && ReferenceEquals(fitLyrics, lyrics) && fitLine == line && fitWidth == width) return fit;
            fitLyrics = lyrics;
            fitLine = line;
            fitWidth = width;
            fit = last;
            for (int n = 0; n < styles.Length; n++)
                if (Hud.TextWidth(lyrics.Text(line), styles[n]) <= width) { fit = styles[n]; break; }
            return fit;
        }

        private static Color Fade(Color c, float alpha)
        {
            c.a *= alpha;
            return c;
        }

        private void RefreshStyles(Language song)
        {
            int size = Hud.Style(Sizes[0], TextAnchor.MiddleCenter).fontSize;
            if (translated != null && styleSize == size && songLanguage == song && gameLanguage == Loc.Current) return;
            styleSize = size;
            songLanguage = song;
            gameLanguage = Loc.Current;
            fit = null;
            // 게임 언어가 한국어여도 일본어·중국어 노래는 그 노래 말의 글꼴로 그려야 글자가 안 깨진다
            var font = LocFonts.For(song);
            for (int n = 0; n < Sizes.Length; n++) styles[n] = new GUIStyle(Hud.Style(Sizes[n], TextAnchor.MiddleCenter)) { font = font, wordWrap = false };
            wrapped = new GUIStyle(styles[Sizes.Length - 1]) { wordWrap = true };
            translated = new GUIStyle(Hud.Style(12, TextAnchor.MiddleCenter)) { wordWrap = false };
            translatedWrapped = new GUIStyle(translated) { wordWrap = true };
        }
    }
}
