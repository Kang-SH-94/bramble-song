// 역할: 둥근 글꼴(RoundFont-ko|ja|zh.ttf)에 실제로 들어 있는 글자 표를 읽고, 어떤 글을 그 글꼴로 다 그릴 수 있는지 알려 준다.
// 붙이는 곳: 없음 (엔진 없는 규칙 코드). LocFonts.CanRound가 부른다. 표는 Fonts/RoundFontChars.txt이고 tools/fonts/build_round_fonts.py가 글꼴과 함께 만든다.
// 왜 Font.HasCharacter에 묻지 않나: Unity는 글꼴에 없는 글자도 컴퓨터의 다른 글꼴로 대신 그릴 수 있으면 "있다"고 답한다.
//   그래서 "완벽"의 "완"만 다른 글꼴로 그려졌다. 표로 물으면 한 글자라도 없을 때 글 전체를 본문 글꼴로 그려 한 낱말에 두 글꼴이 섞이지 않는다.
using System.Collections.Generic;

namespace BrambleSong.Logic
{
    public sealed class RoundFontTable
    {
        // 글꼴 칸 번호는 LocFonts와 같다: 0 한국어·영어, 1 일본어, 2 중국어
        private static readonly string[] codes = { "ko", "ja", "zh" };
        private readonly HashSet<char>[] glyphs = { new HashSet<char>(), new HashSet<char>(), new HashSet<char>() };

        /// <summary>표 글을 읽는다. 한 줄 = 언어, 탭, 들어 있는 글자들, 탭, 원래 글꼴에 없어 못 넣은 글자들(검사 도구만 쓴다).</summary>
        public static RoundFontTable Parse(string text)
        {
            var table = new RoundFontTable();
            if (string.IsNullOrEmpty(text)) return table;
            foreach (string raw in text.Split('\n'))
            {
                string[] cells = raw.TrimEnd('\r').Split('\t');
                if (cells.Length < 2) continue;
                for (int slot = 0; slot < codes.Length; slot++)
                    if (cells[0] == codes[slot]) table.glyphs[slot].UnionWith(cells[1]);
            }
            return table;
        }

        /// <summary>slot 글꼴에 그 글의 모든 글자가 있는지. 빈칸은 따지지 않는다.</summary>
        public bool Covers(int slot, string text)
        {
            if (string.IsNullOrEmpty(text) || slot < 0 || slot >= glyphs.Length) return false;
            for (int i = 0; i < text.Length; i++)
                if (text[i] != ' ' && !glyphs[slot].Contains(text[i])) return false;
            return true;
        }
    }
}
