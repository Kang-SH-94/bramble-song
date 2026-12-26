// 역할: 긴 글을 낱말(띄어쓰기) 자리에서만 줄바꿈해 칸 너비에 맞춘다. 엔진 없는 규칙 코드.
// 붙이는 곳: 없음(화면 코드가 글자 너비 재는 함수를 넘겨 부른다).
// 왜: Unity 글 칸의 자동 줄바꿈은 한글을 글자 단위로 끊어 "불어 보/세요"처럼 낱말 가운데가 잘렸다(달래기 "알아낸 취향" 칸 소감).
using System;
using System.Collections.Generic;
using System.Text;

namespace BrambleSong.Core.Logic
{
    public static class WordWrapRules
    {
        /// <summary>
        /// text를 띄어쓰기 자리에서 끊어 각 줄이 maxWidth를 넘지 않게 "\n"을 넣어 돌려준다.
        /// 낱말 하나가 혼자서도 넘치면 그 낱말은 한 줄에 그대로 둔다(글자 단위로 쪼개지 않는다).
        /// 띄어쓰기가 없는 글(일본어·중국어)은 그대로 돌려주어 Unity 줄바꿈에 맡긴다.
        /// </summary>
        public static string Wrap(string text, float maxWidth, Func<string, float> measure)
        {
            if (string.IsNullOrEmpty(text) || text.IndexOf(' ') < 0 || measure(text) <= maxWidth) return text;
            var words = text.Split(' ');
            var sb = new StringBuilder(text.Length + 4);
            string line = "";
            for (int i = 0; i < words.Length; i++)
            {
                string w = words[i];
                if (w.Length == 0) continue;
                string tryLine = line.Length == 0 ? w : line + " " + w;
                if (line.Length > 0 && measure(tryLine) > maxWidth)
                {
                    AppendRow(sb, line);
                    line = IsDot(w) ? "" : w;
                }
                else line = tryLine;
            }
            sb.Append(line);
            return sb.ToString();
        }

        /// <summary>
        /// 꺾인 줄 하나를 붙인다. 줄 끝에 걸린 가운데 점은 뺀다: 점은 한 줄 안에서 두 말을 나누는 표시라,
        /// 줄이 바뀌면 할 일이 없고 끝에 덩그러니 남아 이상해 보인다(구역 이동 안내 지적). 다음 줄 맨 앞에 올 점도 같은 까닭으로 뺀다(IsDot).
        /// </summary>
        private static void AppendRow(StringBuilder sb, string row)
        {
            sb.Append(row.TrimEnd(' ', '·', '・')).Append('\n');
        }

        private static bool IsDot(string piece) { return piece == "·" || piece == "・"; }

        // 줄 맨 앞에 오면 안 되는 글자(닫는 괄호·마침표·작은 가나·장음). 일본어·중국어 줄바꿈 금칙.
        private const string NoLineStart = "、。，．・：；？！ー…‥）〕］｝〉》」』】〙〗〟’”ゝゞヽヾぁぃぅぇぉっゃゅょゎァィゥェォッャュョヮヵヶ々〻,.!?:;)]}%";
        // 줄 맨 끝에 오면 안 되는 글자(여는 괄호·따옴표).
        private const string NoLineEnd = "（〔［｛〈《「『【〘〖〝‘“([{";

        /// <summary>낱자 사이에서 줄을 바꿀 수 있는 글자(한자·가나·전각 문장부호). 한글은 띄어쓰기로만 나눈다.</summary>
        private static bool IsCjk(char c)
        {
            return (c >= 0x3000 && c <= 0x30FF) || (c >= 0x3400 && c <= 0x4DBF) || (c >= 0x4E00 && c <= 0x9FFF)
                || (c >= 0xF900 && c <= 0xFAFF) || (c >= 0xFF00 && c <= 0xFFEF) || c == '“' || c == '”' || c == '‘' || c == '’';
        }

        private static bool CanBreakBetween(char prev, char next)
        {
            if (!IsCjk(prev) && !IsCjk(next)) return false; // 한글·영어는 띄어쓰기 자리에서만
            return NoLineStart.IndexOf(next) < 0 && NoLineEnd.IndexOf(prev) < 0;
        }

        /// <summary>
        /// 모든 언어용 줄바꿈. 넣어 둔 "\n"은 그대로 두고, 줄마다
        /// 한국어·영어는 띄어쓰기 자리에서, 일본어·중국어는 낱자 사이에서(금칙: 。、」 같은 글자는 줄 앞에, 「 같은 글자는 줄 끝에 두지 않음) 나눈다.
        /// 왜: Unity 자동 줄바꿈은 한글 낱말 가운데를 끊고, 일본어·중국어 문장부호를 줄 맨 앞에 보낸다(도움말·이야기 창 소감).
        /// 낱말 하나가 혼자서도 넘치면 그 낱말은 한 줄에 그대로 둔다.
        /// fitWidth: 줄 전체가 이 너비 안에 들면 나누지 않는다(글 너비에 꼭 맞춘 칸에서 여유 몫 때문에 괜히 꺾이지 않게).
        /// 넘칠 때만 maxWidth(여유를 뺀 너비)로 나눈다. 주지 않으면 maxWidth와 같다.
        /// </summary>
        public static string WrapText(string text, float maxWidth, Func<string, float> measure, float fitWidth = -1f)
        {
            if (string.IsNullOrEmpty(text)) return text;
            if (fitWidth < maxWidth) fitWidth = maxWidth;
            if (text.IndexOf('\n') < 0) return WrapOneLine(text, maxWidth, fitWidth, measure);
            var lines = text.Split('\n');
            var sb = new StringBuilder(text.Length + 8);
            for (int i = 0; i < lines.Length; i++)
            {
                if (i > 0) sb.Append('\n');
                sb.Append(WrapOneLine(lines[i], maxWidth, fitWidth, measure));
            }
            return sb.ToString();
        }

        private static string WrapOneLine(string line, float maxWidth, float fitWidth, Func<string, float> measure)
        {
            if (line.Length == 0 || measure(line) <= fitWidth) return line;
            // 조각으로 나눈다: 띄어쓰기로, 그리고 일본어·중국어 낱자 사이(금칙 지킴)로.
            var pieces = new List<string>();
            var spaceBefore = new List<bool>();
            var cur = new StringBuilder();
            bool space = false;
            for (int i = 0; i < line.Length; i++)
            {
                char c = line[i];
                if (c == ' ')
                {
                    if (cur.Length > 0) { pieces.Add(cur.ToString()); spaceBefore.Add(space); cur.Length = 0; }
                    space = pieces.Count > 0;
                    continue;
                }
                if (cur.Length > 0 && CanBreakBetween(cur[cur.Length - 1], c))
                {
                    pieces.Add(cur.ToString()); spaceBefore.Add(space); cur.Length = 0;
                    space = false;
                }
                cur.Append(c);
            }
            if (cur.Length > 0) { pieces.Add(cur.ToString()); spaceBefore.Add(space); }

            var sb = new StringBuilder(line.Length + 8);
            string row = "";
            for (int i = 0; i < pieces.Count; i++)
            {
                string tryRow = row.Length == 0 ? pieces[i] : row + (spaceBefore[i] ? " " : "") + pieces[i];
                if (row.Length > 0 && measure(tryRow) > maxWidth)
                {
                    AppendRow(sb, row);
                    row = IsDot(pieces[i]) ? "" : pieces[i];
                }
                else row = tryRow;
            }
            sb.Append(row);
            return sb.ToString();
        }

        /// <summary>
        /// 글 안에 이미 넣어 둔 줄바꿈("\n", 문장·문단 나눔)은 그대로 두고, 줄마다 Wrap을 해서 이어 붙인다.
        /// 왜: Wrap은 띄어쓰기로만 나누어, "\n"이 들어 있는 글을 넘기면 줄 너비를 잘못 잰다(이야기 창 문장 나눔).
        /// </summary>
        public static string WrapLines(string text, float maxWidth, Func<string, float> measure)
        {
            if (string.IsNullOrEmpty(text) || text.IndexOf('\n') < 0) return Wrap(text, maxWidth, measure);
            var lines = text.Split('\n');
            var sb = new StringBuilder(text.Length + 8);
            for (int i = 0; i < lines.Length; i++)
            {
                if (i > 0) sb.Append('\n');
                sb.Append(Wrap(lines[i], maxWidth, measure));
            }
            return sb.ToString();
        }
    }
}
