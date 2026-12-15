// 역할: 공연 자동 연주 테스트. 프레임마다 불러 주면 모든 노트를 완벽으로 치고 홀드도 끝까지 가는지 본다.
using System.Collections.Generic;
using BrambleSong.Logic;
using NUnit.Framework;

namespace BrambleSong.Tests
{
    public class BandAutoPlayTests
    {
        [Test]
        public void AutoPlayHitsEveryNotePerfectly()
        {
            var song = BandSongBook.Get(BandSongId.Village);
            var members = new List<MonsterInstance>
            {
                new MonsterInstance { Id = 1, SpeciesId = "mole" }, new MonsterInstance { Id = 2, SpeciesId = "bear" },
                new MonsterInstance { Id = 3, SpeciesId = "mouse" },
            };
            foreach (var d in new[] { BandDifficulty.Easy, BandDifficulty.Normal, BandDifficulty.Hard, BandDifficulty.Master })
            {
                var arranged = new List<BandNote>();
                BandArranger.Arrange(song, members, arranged);
                BandEmbellisher.Embellish(song, members, d, arranged);
                var chart = new List<BandChartNote>();
                BandChart.Build(song, arranged, members, d, chart);
                var ses = new BandPlaySession(chart, song.StepSeconds);
                var lanes = new List<int>();
                double end = BandArranger.TotalSteps(song) * song.StepSeconds + 2;
                for (double t = 0; t < end; t += 1 / 60.0) // 60프레임처럼
                {
                    BandAutoPlay.Step(ses, t, lanes);
                    ses.Tick(t);
                }
                Assert.IsTrue(ses.Finished, d + ": 끝까지 간다");
                Assert.AreEqual(0, ses.Miss, d + ": 놓침 없음");
                Assert.IsTrue(ses.AllPerfect, d + ": 모두 완벽");
            }
        }
    }
}
