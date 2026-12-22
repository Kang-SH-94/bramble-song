// 역할: 노래 가사 자막 규칙(SongLyrics)과 실제 가사 파일(SongLyrics.txt)을 검사한다. 시각 순서, 네 언어 빈 칸, 악보 Id와 말이 맞는지 본다.
using System;
using System.IO;
using BrambleSong.Logic;
using NUnit.Framework;

namespace BrambleSong.Tests
{
    public class SongLyricsTests
    {
        private const string Sample = "# 설명\n@song\tja\n10.0~12.0\t가\tA\tあ\t甲\n12.5~14.0\t나\tB\tい\t乙\n30.0~31.0\t다\tC\tう\t丙\n";
        private static readonly Language[] AllLanguages = { Language.Korean, Language.English, Language.Japanese, Language.ChineseSimplified };

        [Test]
        public void ShowsTheLineBeingSung()
        {
            var s = SongLyrics.ParseAll(Sample)["song"];
            Assert.AreEqual(-1, s.IndexAt(0));
            Assert.AreEqual(0, s.IndexAt(10.0 - SongLyrics.LeadSeconds + 0.01)); // 조금 먼저
            Assert.AreEqual(1, s.IndexAt(12.3)); // 앞 줄이 남아 있어도 다음 줄로
            Assert.AreEqual(1, s.IndexAt(14.0 + SongLyrics.HoldSeconds - 0.01));
            Assert.AreEqual(-1, s.IndexAt(20)); // 간주에는 비운다
            Assert.AreEqual(2, s.IndexAt(30.5));
        }

        [Test]
        public void TranslationOnlyWhenSongIsInAnotherLanguage()
        {
            var s = SongLyrics.ParseAll(Sample)["song"];
            Assert.AreEqual("あ", s.Text(0));
            Assert.AreEqual("가", s.TextIn(0, Language.Korean));
            Assert.AreEqual("甲", s.TextIn(0, Language.ChineseSimplified));
            Assert.IsFalse(s.NeedsTranslation(Language.Japanese));
            Assert.IsTrue(s.NeedsTranslation(Language.Korean));
        }

        [Test]
        public void BrokenRowsAreReported()
        {
            Assert.Throws<FormatException>(() => SongLyrics.ParseAll("@song\tko\n1.0~2.0\t가\tA\n"));
            Assert.Throws<FormatException>(() => SongLyrics.ParseAll("1.0~2.0\t가\tA\tあ\t甲\n"));
        }

        [Test]
        public void RealFileIsCompleteAndInOrder()
        {
            var all = SongLyrics.ParseAll(ReadFile());
            Assert.Greater(all.Count, 0);
            foreach (var pair in all)
            {
                var s = pair.Value;
                Assert.Greater(s.Count, 0, pair.Key);
                for (int i = 0; i < s.Count; i++)
                {
                    string where = pair.Key + " " + i + "번째 줄";
                    Assert.Greater(s.End(i), s.Start(i), where);
                    if (i > 0) Assert.Greater(s.Start(i), s.Start(i - 1), where);
                    foreach (var l in AllLanguages) Assert.IsNotEmpty(s.TextIn(i, l).Trim(), where + " " + l);
                }
            }
        }

        [Test]
        public void EverySongIdIsARealScore()
        {
            // 악보 Id가 바뀌면 자막이 말없이 사라지므로 여기서 잡는다. 언어 버전이 있는 곡은 부르는 말도 같아야 한다.
            foreach (var pair in SongLyrics.ParseAll(ReadFile()))
            {
                bool found = false;
                foreach (BandSongId id in Enum.GetValues(typeof(BandSongId)))
                {
                    var score = BandScoreBook.Get(id);
                    if (score == null || score.Id != pair.Key) continue;
                    found = true;
                    var version = BandSongVersions.LanguageOf(id);
                    if (version.HasValue) Assert.AreEqual(version.Value, pair.Value.Language, pair.Key);
                }
                Assert.IsTrue(found, "악보에 없는 가사: " + pair.Key);
            }
        }

        private static string ReadFile()
        {
            for (var dir = new DirectoryInfo(Directory.GetCurrentDirectory()); dir != null; dir = dir.Parent)
            {
                string path = Path.Combine(dir.FullName, "Assets", "_Project", "Localization", "Resources", "SongLyrics.txt");
                if (File.Exists(path)) return File.ReadAllText(path);
            }
            throw new FileNotFoundException("SongLyrics.txt");
        }
    }
}
