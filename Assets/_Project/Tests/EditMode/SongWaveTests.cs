// 역할: 연습 탭 곡 막대의 소리 모양 표(SongWaves.txt)를 검사한다. 새 곡을 넣고 표를 다시 안 만들면 여기서 걸린다.
// 붙이는 곳: 없음 (EditMode 테스트). 고치는 법: dotnet run --project tools/AudioPreview -- . waves
using System.Collections.Generic;
using System.IO;
using BrambleSong.Logic;
using NUnit.Framework;

namespace BrambleSong.Tests
{
    public class SongWaveTests
    {
        [Test]
        public void EverySongHasItsShape()
        {
            string text = ReadTable();
            foreach (var score in BandScoreBook.All())
            {
                var bins = SongWave.Find(text, score.Id);
                Assert.IsNotNull(bins, score.Id + ": 소리 모양 표에 없다(tools/AudioPreview waves)");
                float max = 0;
                foreach (float v in bins) max = System.Math.Max(max, v);
                Assert.AreEqual(1f, max, 0.01f, score.Id + ": 가장 큰 칸이 1");
            }
        }

        [Test]
        public void IdThatStartsLikeAnotherIsNotMixedUp()
        {
            var a = new float[SongWave.Bins];
            var b = new float[SongWave.Bins];
            a[0] = 1; b[SongWave.Bins - 1] = 1;
            string text = "storm_chase_ko\t" + SongWave.Encode(a) + "\nstorm_chase\t" + SongWave.Encode(b) + "\n";
            Assert.AreEqual(1f, SongWave.Find(text, "storm_chase")[SongWave.Bins - 1]);
            Assert.AreEqual(1f, SongWave.Find(text, "storm_chase_ko")[0]);
            Assert.IsNull(SongWave.Find(text, "storm"));
        }

        [Test]
        public void LoudPlaceLandsOnItsTime()
        {
            // 10초 곡에서 7.5초 자리만 소리가 난다 → 막대의 3/4 자리. 파일이 곡보다 길어도 자리가 밀리지 않는다.
            var samples = new float[2 * 1000 * 12];
            for (int i = 7500; i < 7600; i++) samples[i * 2] = samples[i * 2 + 1] = 0.5f;
            var bins = SongWave.Measure(samples, 2, 1000, 10);
            Assert.AreEqual(1f, bins[SongWave.Bins * 3 / 4]);
            Assert.AreEqual(0f, bins[SongWave.Bins / 2]);
        }

        [Test]
        public void SongWithoutATableStillShowsAShape()
        {
            var song = BandSongBook.Get(BandSongId.Moon);
            var members = new List<MonsterInstance>();
            BandPractice.StandIns(members);
            var notes = new List<BandNote>();
            BandArranger.Arrange(song, members, notes);
            int filled = 0;
            foreach (float v in SongWave.FromNotes(notes, BandArranger.TotalSteps(song))) if (v > 0) filled++;
            Assert.Greater(filled, SongWave.Bins / 2);
        }

        private static string ReadTable()
        {
            for (var dir = new DirectoryInfo(TestContext.CurrentContext.TestDirectory); dir != null; dir = dir.Parent)
            {
                string path = Path.Combine(dir.FullName, "Assets", "_Project", "Art", "Songs", "Resources", "SongWaves.txt");
                if (File.Exists(path)) return File.ReadAllText(path);
            }
            throw new FileNotFoundException("SongWaves.txt");
        }
    }
}
