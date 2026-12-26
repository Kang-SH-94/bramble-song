// 역할: 공연창·테이밍창의 큰 글(완벽, 좋아요, 콤보…)이 한 낱말 안에서 두 글꼴로 섞이지 않는지 검사한다. 어디에 쓰나: EditMode 테스트(Unity 없이 dotnet에서도 돈다).
// 왜: 둥근 글꼴은 쓰는 글자만 남긴 글꼴이라, 글자 표에 없는 "완·좋·콤"만 다른 글꼴로 그려졌다.
using System.IO;
using System.Runtime.CompilerServices;
using BrambleSong.Logic;
using NUnit.Framework;

namespace BrambleSong.Tests
{
    public class RoundFontTableTests
    {
        private static string ReadResource(string name, [CallerFilePath] string here = "")
        {
            return File.ReadAllText(Path.Combine(Path.GetDirectoryName(here), "..", "..", "Localization", "Resources", name));
        }

        [Test]
        public void RhythmWordsAreDrawnWithOneRoundFont()
        {
            var table = RoundFontTable.Parse(ReadResource("Fonts/RoundFontChars.txt"));
            int found = 0;
            foreach (string line in ReadResource("Strings.txt").Split('\n'))
            {
                string[] cells = line.TrimEnd('\r').Split('\t');
                if (cells.Length < 3) continue;
                string key = cells[0];
                if (!key.StartsWith("band.judge.") && key != "band.hud.combo" && key != "band.hud.harmony" && key != "calm.combo_label"
                    && key != "calm.j.perfect" && key != "calm.j.good" && key != "calm.j.miss" && !key.StartsWith("calm.g.part.")) continue;
                found++;
                Assert.IsTrue(table.Covers(0, cells[1].Replace("{0}", "100")), key + " 한국어 '" + cells[1] + "'에 둥근 글꼴에 없는 글자가 있다. python3 tools/fonts/build_round_fonts.py를 다시 돌린다");
                Assert.IsTrue(table.Covers(0, cells[2].Replace("{0}", "100")), key + " 영어 '" + cells[2] + "'에 둥근 글꼴에 없는 글자가 있다");
            }
            Assert.Greater(found, 10, "번역표에서 판정·콤보 글을 찾지 못했다");
        }

        [Test]
        public void OneMissingLetterSendsWholeWordToBodyFont()
        {
            var table = RoundFontTable.Parse("ko\t벽보\t\nja\t完\t璧");
            Assert.IsFalse(table.Covers(0, "완벽"));
            Assert.IsTrue(table.Covers(0, "보 벽"));
            Assert.IsFalse(table.Covers(1, "完璧"), "못 넣은 글자 칸은 있는 글자로 치지 않는다");
        }
    }
}
