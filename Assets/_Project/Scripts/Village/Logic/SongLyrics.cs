// 역할: 노래에 맞춰 띄우는 가사의 규칙. 가사 파일을 읽고, 줄마다 부르는 시각과 네 언어 글을 들고, 지금 보여 줄 줄을 찾는다.
// 붙이는 곳: 없음 (엔진 없는 규칙 코드). 파일은 Localization/Resources/SongLyrics.txt, 불러오기는 SongLyricSource, 그리기는 SongLyricLine. EditMode 테스트 SongLyricsTests.
// 왜 번역표(Strings.txt)에 넣지 않나: 가사는 노래가 부르는 말을 늘 그대로 보여 주고, 게임 언어 글은 그 아래 번역으로만 쓴다. 부르는 시각도 줄마다 붙어 있어야 한다.
using System;
using System.Collections.Generic;
using System.Globalization;

namespace BrambleSong.Logic
{
    public sealed class SongLyrics
    {
        /// <summary>부르기 조금 전에 미리 띄운다(초). 읽을 틈을 준다.</summary>
        public const double LeadSeconds = 0.3;
        /// <summary>다 부른 뒤 남겨 두는 시간(초). 다음 줄이 먼저 오면 바로 바뀐다.</summary>
        public const double HoldSeconds = 1.2;

        private struct Line
        {
            public double Start, End;
            public string Korean, English, Japanese, Chinese;
        }

        /// <summary>노래가 부르는 말. 게임 언어와 다를 수 있어서 글꼴을 이것으로 고른다.</summary>
        public readonly Language Language;
        private readonly List<Line> lines = new List<Line>();

        private SongLyrics(Language language) { Language = language; }

        public int Count { get { return lines.Count; } }
        public double Start(int i) { return lines[i].Start; }
        public double End(int i) { return lines[i].End; }
        /// <summary>노래가 부르는 말 그대로의 가사.</summary>
        public string Text(int i) { return TextIn(i, Language); }

        /// <summary>그 언어로 옮긴 가사.</summary>
        public string TextIn(int i, Language language)
        {
            switch (language)
            {
                case Language.English: return lines[i].English;
                case Language.Japanese: return lines[i].Japanese;
                case Language.ChineseSimplified: return lines[i].Chinese;
                default: return lines[i].Korean;
            }
        }

        /// <summary>번역 줄이 필요한지: 노래가 게임 언어와 다른 말일 때만.</summary>
        public bool NeedsTranslation(Language gameLanguage) { return Language != gameLanguage; }

        /// <summary>
        /// 그 시각(초)에 보여 줄 줄 번호, 없으면 -1. 매 프레임 불러도 새 메모리를 쓰지 않는다.
        /// 앞 줄이 아직 안 끝났어도 다음 줄을 부를 때가 되면 다음 줄로 바꾼다.
        /// </summary>
        public int IndexAt(double seconds)
        {
            int found = -1;
            for (int i = 0; i < lines.Count && lines[i].Start - LeadSeconds <= seconds; i++) found = i;
            return found >= 0 && seconds < lines[found].End + HoldSeconds ? found : -1;
        }

        /// <summary>가사 파일 전체를 읽는다. 열쇠 = 악보 Id. 형식이 틀리면 몇 번째 줄인지 알리고 멈춘다(테스트가 잡는다).</summary>
        public static Dictionary<string, SongLyrics> ParseAll(string file)
        {
            var all = new Dictionary<string, SongLyrics>();
            SongLyrics song = null;
            var rows = file.Split('\n');
            for (int n = 0; n < rows.Length; n++)
            {
                var row = rows[n].TrimEnd('\r');
                if (row.Length == 0 || row[0] == '#') continue;
                var cells = row.Split('\t');
                if (row[0] == '@')
                {
                    if (cells.Length != 2) throw new FormatException("가사 파일 " + (n + 1) + "번째 줄: 곡 줄은 '@악보 Id<탭>말'이어야 함");
                    song = new SongLyrics(ParseLanguage(cells[1], n));
                    all.Add(cells[0].Substring(1), song);
                    continue;
                }
                int wave = cells[0].IndexOf('~');
                if (song == null || cells.Length != 5 || wave < 0) throw new FormatException("가사 파일 " + (n + 1) + "번째 줄: '시작~끝<탭>네 언어'가 아님");
                song.lines.Add(new Line
                {
                    Start = double.Parse(cells[0].Substring(0, wave), CultureInfo.InvariantCulture),
                    End = double.Parse(cells[0].Substring(wave + 1), CultureInfo.InvariantCulture),
                    Korean = cells[1], English = cells[2], Japanese = cells[3], Chinese = cells[4],
                });
            }
            return all;
        }

        private static Language ParseLanguage(string code, int row)
        {
            switch (code)
            {
                case "ko": return Language.Korean;
                case "en": return Language.English;
                case "ja": return Language.Japanese;
                case "zh": return Language.ChineseSimplified;
                default: throw new FormatException("가사 파일 " + (row + 1) + "번째 줄: 모르는 말 " + code);
            }
        }
    }
}
