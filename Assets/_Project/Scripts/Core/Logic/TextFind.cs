// 역할: 찾기 칸에 친 글로 이름을 찾는 규칙. 부분만 쳐도, 한글은 첫소리만 쳐도(ㅍㅍㅊㄱ → 폭풍 추격) 맞는다.
// 붙이는 곳: 없음 (엔진 없는 규칙 코드). 곡 고르기·라비 고르기·노래 테스트 창(FinderScreen)이 부른다. EditMode 테스트 TextFindTests.
// 왜 글자마다 바로 찾나: 한글은 치는 도중에 "ㅍ → 포 → 폭" 으로 바뀐다. 덜 친 글자도 맞게 해야 목록이 깜빡 비지 않는다.
using System;

namespace BrambleSong.Logic
{
    public static class TextFind
    {
        private const string Leads = "ㄱㄲㄴㄷㄸㄹㅁㅂㅃㅅㅆㅇㅈㅉㅊㅋㅌㅍㅎ";
        private const char FirstSyllable = '가', LastSyllable = '힣';
        private const int TailCount = 28;      // 받침 가짓수(없음 포함)
        private const int PerLead = 21 * TailCount; // 첫소리 하나에 딸린 글자 수

        /// <summary>query가 비었으면 늘 true. 띄어쓰기와 대소문자는 보지 않는다. 새 메모리를 만들지 않는다.</summary>
        public static bool Matches(string text, string query)
        {
            if (IsBlank(query)) return true;
            if (string.IsNullOrEmpty(text)) return false;
            for (int start = 0; start < text.Length; start++)
                if (text[start] != ' ' && MatchesAt(text, start, query)) return true;
            return false;
        }

        public static bool IsBlank(string s)
        {
            if (s == null) return true;
            for (int i = 0; i < s.Length; i++) if (s[i] != ' ') return false;
            return true;
        }

        private static bool MatchesAt(string text, int t, string query)
        {
            for (int q = 0; q < query.Length; q++)
            {
                if (query[q] == ' ') continue;
                while (t < text.Length && text[t] == ' ') t++;
                if (t >= text.Length) return false;
                bool last = true;
                for (int k = q + 1; k < query.Length && last; k++) last = query[k] == ' ';
                char next = NextLetter(text, t + 1);
                if (!Same(text[t], query[q], last, next)) return false;
                t++;
            }
            return true;
        }

        private static char NextLetter(string text, int i)
        {
            while (i < text.Length && text[i] == ' ') i++;
            return i < text.Length ? text[i] : '\0';
        }

        /// <summary>글자 하나 비교. last = 지금 치고 있는 마지막 글자(받침이 덜 붙었거나, 다음 글자 첫소리가 받침으로 붙었을 수 있다).</summary>
        private static bool Same(char have, char typed, bool last, char next)
        {
            if (char.ToLowerInvariant(have) == char.ToLowerInvariant(typed)) return true;
            if (!IsSyllable(have)) return false;
            int h = have - FirstSyllable;
            int lead = Leads.IndexOf(typed);
            if (lead >= 0) return h / PerLead == lead;
            if (!last || !IsSyllable(typed)) return false;
            int q = typed - FirstSyllable;
            if (h / TailCount != q / TailCount) return false; // 첫소리+가운뎃소리가 다르다
            int tail = q % TailCount;
            if (tail == 0) return true; // 받침을 아직 안 쳤다: "포" → 폭
            // "하느"를 치는 도중의 "한": 받침이 사실은 다음 글자의 첫소리다.
            return h % TailCount == 0 && IsSyllable(next) && TailAsLead(tail) == (next - FirstSyllable) / PerLead;
        }

        private static bool IsSyllable(char c) { return c >= FirstSyllable && c <= LastSyllable; }

        // 받침 번호 → 첫소리 번호(겹받침은 -1). 받침 순서: 없음 ㄱㄲㄳㄴㄵㄶㄷㄹㄺㄻㄼㄽㄾㄿㅀㅁㅂㅄㅅㅆㅇㅈㅊㅋㅌㅍㅎ
        private static readonly int[] TailLead = { -1, 0, 1, -1, 2, -1, -1, 3, 5, -1, -1, -1, -1, -1, -1, -1, 6, 7, -1, 9, 10, 11, 12, 14, 15, 16, 17, 18 };

        private static int TailAsLead(int tail) { return TailLead[tail]; }
    }
}
