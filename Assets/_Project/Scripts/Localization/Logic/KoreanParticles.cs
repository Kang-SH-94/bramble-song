// 역할: 한국어 글에 "이(가)", "을(를)", "은(는)", "과(와)", "(으)로", "(이)나"로 적어 둔 조사를 바로 앞 글자의 받침에 맞춰 하나로 고른다("나무이(가)" → "나무가").
// 붙이는 곳: 없음 (정적 도구). 값을 끼운 글을 만드는 창구(Hud.Format, Loc.Format)가 부른다. 번역표에는 지금처럼 괄호 꼴로 적으면 된다.
using System.Text;

namespace BrambleSong.Logic
{
    public static class KoreanParticles
    {
        private const int HangulFirst = 0xAC00, HangulLast = 0xD7A3, FinalCount = 28, FinalRieul = 8;

        // 괄호 꼴, 받침이 있을 때, 없을 때. 다른 언어 글에는 이 꼴이 없어 언어를 따로 보지 않는다.
        private static readonly string[,] pairs =
        {
            { "이(가)", "이", "가" }, { "을(를)", "을", "를" }, { "은(는)", "은", "는" }, { "과(와)", "과", "와" }, { "(으)로", "으로", "로" }, { "(이)나", "이나", "나" },
        };

        /// <summary>괄호 꼴 조사를 고른 글. 괄호 꼴이 없으면 받은 글을 그대로 돌려준다(새 문자열을 만들지 않는다).</summary>
        public static string Resolve(string text)
        {
            if (string.IsNullOrEmpty(text) || text.IndexOf('(') < 0) return text;
            StringBuilder sb = null;
            int copied = 0;
            for (int i = 1; i < text.Length; i++)
                for (int k = 0; k < pairs.GetLength(0); k++)
                {
                    string mark = pairs[k, 0];
                    if (string.CompareOrdinal(text, i, mark, 0, mark.Length) != 0) continue;
                    int final = FinalOf(text, i - 1);
                    if (final < 0) break; // 읽는 소리를 모르는 글자(영어, 기호)면 괄호 꼴 그대로 둔다
                    // "로"만 ㄹ 받침 뒤에도 받침 없는 꼴을 쓴다("마을로").
                    bool closed = final > 0 && !(final == FinalRieul && mark == "(으)로");
                    if (sb == null) sb = new StringBuilder(text.Length);
                    sb.Append(text, copied, i - copied).Append(closed ? pairs[k, 1] : pairs[k, 2]);
                    copied = i + mark.Length;
                    i = copied - 1;
                    break;
                }
            return sb == null ? text : sb.Append(text, copied, text.Length - copied).ToString();
        }

        /// <summary>그 글자의 받침 번호(0 = 없음). 숫자는 한국어로 읽은 소리(3 = 삼)로 본다. 알 수 없으면 -1.</summary>
        private static int FinalOf(string text, int at)
        {
            char c = text[at];
            if (c >= HangulFirst && c <= HangulLast) return (c - HangulFirst) % FinalCount;
            switch (c)
            {
                case '2': case '4': case '5': case '9': return 0;
                case '1': case '7': case '8': return FinalRieul;
                case '0': case '3': case '6': return 1; // 영·삼·육: ㄹ이 아닌 받침이면 어느 것이든 같다
                default: return -1;
            }
        }
    }
}
