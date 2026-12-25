// 역할: 번역표(탭으로 나눈 글: key, ko, en, ja, zh)를 읽어 키로 글자를 찾아 준다.
// 붙이는 곳: 없음 (엔진 없는 규칙 코드). 파일을 불러오는 일은 Unity 쪽 Loc이 맡는다.
// 왜 Unity Localization 패키지 대신 직접 만든 표인가: 표 하나(글 파일)라 사람·Claude가 바로 고치고,
// Unity 없이 자동 검사에서 빠진 번역·틀린 자리표시({0})를 잡을 수 있기 때문이다.
using System;
using System.Collections.Generic;
using System.Globalization;

namespace BrambleSong.Logic
{
    public sealed class LocalizationTable
    {
        // 키 -> 언어별 글자 (Language 숫자 순서). 찾기가 잦아 Dictionary 하나로 둔다.
        private readonly Dictionary<string, string[]> rows = new Dictionary<string, string[]>(StringComparer.Ordinal);

        /// <summary>읽다가 발견한 문제(겹친 키, 칸 수 틀림 등). 자동 검사가 비어 있는지 확인한다.</summary>
        public readonly List<string> Errors = new List<string>();

        public int Count { get { return rows.Count; } }
        public IEnumerable<string> Keys { get { return rows.Keys; } }

        /// <summary>
        /// 표 글을 읽는다. 규칙: 빈 줄과 '#'으로 시작하는 줄은 건너뛴다. 첫 번째 남은 줄은 머리글(key, ko, en, ja, zh 순서 자유).
        /// 칸 안의 "\n" 두 글자는 줄바꿈으로 바꾼다 (표 한 줄에 여러 줄 글을 넣기 위해).
        /// </summary>
        public static LocalizationTable Parse(string text)
        {
            var table = new LocalizationTable();
            if (string.IsNullOrEmpty(text)) { table.Errors.Add("표가 비어 있음"); return table; }

            // 열 번호 -> Language 숫자. -1이면 key 열, -2면 모르는 열.
            int[] columnMap = null;
            int keyColumn = -1;
            string[] lines = text.Split('\n');
            for (int lineIndex = 0; lineIndex < lines.Length; lineIndex++)
            {
                string line = lines[lineIndex].TrimEnd('\r');
                if (line.Length == 0 || line[0] == '#') continue;
                string[] cells = line.Split('\t');
                int lineNumber = lineIndex + 1;

                if (columnMap == null)
                {
                    columnMap = new int[cells.Length];
                    for (int c = 0; c < cells.Length; c++)
                    {
                        string name = cells[c].Trim();
                        if (name == "key") { keyColumn = c; columnMap[c] = -1; continue; }
                        Language lang;
                        if (LanguageCodes.TryParse(name, out lang)) columnMap[c] = (int)lang;
                        else { columnMap[c] = -2; table.Errors.Add("모르는 열: " + name); }
                    }
                    if (keyColumn < 0) table.Errors.Add("머리글에 key 열이 없음");
                    continue;
                }

                if (cells.Length > columnMap.Length)
                {
                    table.Errors.Add(lineNumber + "줄: 칸이 머리글보다 많음 (글 안에 탭이 들어감?)");
                    continue;
                }
                if (keyColumn < 0 || keyColumn >= cells.Length) continue;
                string key = cells[keyColumn].Trim();
                if (key.Length == 0) { table.Errors.Add(lineNumber + "줄: 키가 비어 있음"); continue; }
                if (table.rows.ContainsKey(key)) { table.Errors.Add(lineNumber + "줄: 겹친 키 " + key); continue; }

                var values = new string[LanguageCodes.All.Length];
                for (int c = 0; c < cells.Length; c++)
                {
                    int lang = columnMap[c];
                    if (lang < 0) continue;
                    values[lang] = Unescape(cells[c].Trim());
                }
                table.rows.Add(key, values);
            }
            if (columnMap == null) table.Errors.Add("머리글이 없음");
            return table;
        }

        public bool Has(string key)
        {
            return key != null && rows.ContainsKey(key);
        }

        /// <summary>
        /// 키의 글자를 준다. 그 언어 칸이 비었으면 영어, 영어도 비었거나 키가 없으면 키 그대로 준다
        /// (화면에 키가 보이면 표에 빠진 줄이 있다는 뜻이라 바로 눈에 띈다).
        /// </summary>
        public string Get(string key, Language language)
        {
            string[] values;
            if (key == null || !rows.TryGetValue(key, out values)) return key ?? string.Empty;
            string v = values[(int)language];
            if (!string.IsNullOrEmpty(v)) return v;
            v = values[(int)LanguageCodes.Fallback];
            return string.IsNullOrEmpty(v) ? key : v;
        }

        /// <summary>그 언어 칸에 실제로 글이 있는지 (영어로 대신 채운 것인지 확인용).</summary>
        public bool HasOwnText(string key, Language language)
        {
            string[] values;
            return key != null && rows.TryGetValue(key, out values) && !string.IsNullOrEmpty(values[(int)language]);
        }

        /// <summary>
        /// {0}, {1} 자리에 값을 넣는다. 새 문자열을 만들므로 매 프레임 부르지 않는다 (값이 바뀔 때만).
        /// 자리표시가 틀려도 게임이 멈추지 않게 원문을 돌려준다.
        /// </summary>
        public string Format(string key, Language language, params object[] args)
        {
            string pattern = Get(key, language);
            try { return string.Format(CultureInfo.InvariantCulture, pattern, args); }
            catch (FormatException) { return pattern; }
        }

        /// <summary>글 안의 {0}, {1} 번호 목록 (언어마다 같은지 검사할 때 쓴다).</summary>
        public static SortedSet<int> PlaceholderIndexes(string text)
        {
            var result = new SortedSet<int>();
            if (string.IsNullOrEmpty(text)) return result;
            for (int i = 0; i < text.Length; i++)
            {
                if (text[i] != '{') continue;
                if (i + 1 < text.Length && text[i + 1] == '{') { i++; continue; } // "{{"는 글자 '{'
                int end = text.IndexOf('}', i);
                if (end < 0) break;
                string inner = text.Substring(i + 1, end - i - 1);
                int colon = inner.IndexOfAny(new[] { ':', ',' });
                if (colon >= 0) inner = inner.Substring(0, colon);
                int n;
                if (int.TryParse(inner, NumberStyles.None, CultureInfo.InvariantCulture, out n)) result.Add(n);
                i = end;
            }
            return result;
        }

        private static string Unescape(string s)
        {
            // "\s"는 빈칸: 칸 앞뒤 빈칸은 읽을 때 잘려 나가서(Trim), 꼭 있어야 하는 빈칸은 이렇게 적는다
            // ("이나 "의 빈칸이 잘려 도감 힌트가 "아침이나낮에"로 붙어 보인 버그).
            return s.IndexOf('\\') < 0 ? s : s.Replace("\\n", "\n").Replace("\\s", " ");
        }
    }
}
