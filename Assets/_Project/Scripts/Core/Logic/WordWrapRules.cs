// 역할: 긴 글을 낱말(띄어쓰기) 자리에서만 줄바꿈해 칸 너비에 맞춘다. 엔진 없는 규칙 코드.
// 붙이는 곳: 없음(화면 코드가 글자 너비 재는 함수를 넘겨 부른다).
// 왜: Unity 글 칸의 자동 줄바꿈은 한글을 글자 단위로 끊어 "불어 보/세요"처럼 낱말 가운데가 잘렸다(달래기 "알아낸 취향" 칸 소감).
using System;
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
                    sb.Append(line).Append('\n');
                    line = w;
                }
                else line = tryLine;
            }
            sb.Append(line);
            return sb.ToString();
        }
    }
}
