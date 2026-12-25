// 역할: 공연곡 "나무 하프 메들리"의 노트가 하프 소리와 맞고 난이도마다 알맞은지 확인하는 자동 테스트.
// 붙이는 곳: 없음 (EditMode 테스트).
using System.Collections.Generic;
using BrambleSong.Logic;
using NUnit.Framework;

namespace BrambleSong.Tests
{
    public class HarpMedleyTests
    {
        private const double SongSeconds = 167;

        private static List<BandChartNote> Chart(BandDifficulty d)
        {
            var song = BandSongBook.Get(BandSongId.HarpMedley);
            var members = new List<MonsterInstance> { new MonsterInstance { SpeciesId = "fox" } };
            var chart = new List<BandChartNote>();
            BandConcertChart.Build(song, members, d, 4, 0, song.StepSeconds, 0, -1, -1, new List<BandNote>(), chart);
            return chart;
        }

        /// <summary>마디는 처음부터 끝까지 100 BPM(2.4초)에 가깝다. 박을 하나라도 빠뜨리고 재면 여기서 걸린다.</summary>
        [Test]
        public void EveryBarIsAboutTheSameLength()
        {
            var tempo = BandScoreBook.Get(BandSongId.HarpMedley).Tempo;
            for (int bar = 0; bar < tempo.Bars; bar++)
                Assert.That(tempo.SecondsAt((bar + 1) * 8) - tempo.SecondsAt(bar * 8), Is.InRange(2.36, 2.46), "마디 " + (bar + 1));
        }

        /// <summary>노트는 모두 하프를 튕기는 순간(악보의 음이 시작하는 때)에 놓인다.</summary>
        [Test]
        public void NotesLandWhereTheHarpIsPlucked()
        {
            var song = BandSongBook.Get(BandSongId.HarpMedley);
            var score = BandScoreBook.Get(BandSongId.HarpMedley);
            var plucks = new List<double>();
            foreach (var part in score.Parts.Values)
                foreach (var line in part)
                    foreach (var n in line.Notes) plucks.Add(score.Tempo.SecondsAt(n.Beat * 2));
            for (int d = 0; d < BandChart.DifficultyCount; d++)
                foreach (var n in Chart((BandDifficulty)d))
                {
                    double at = n.Step * song.StepSeconds, near = 99;
                    foreach (var p in plucks) near = System.Math.Min(near, System.Math.Abs(p - at));
                    Assert.Less(near, 0.01, (BandDifficulty)d + " " + at);
                }
        }

        /// <summary>어려울수록 노트가 늘지만 손이 따라갈 만큼이고, 칠 것 없이 멍하니 기다리는 곳이 없다.</summary>
        [Test]
        public void DifficultyGrowsGently()
        {
            double[] most = { 1.1, 2, 3.4, 4.8 }, gap = { 5, 4, 3.5, 3.5 };
            var song = BandSongBook.Get(BandSongId.HarpMedley);
            int before = 0;
            for (int d = 0; d < BandChart.DifficultyCount; d++)
            {
                var chart = Chart((BandDifficulty)d);
                TestContext.WriteLine((BandDifficulty)d + " " + chart.Count);
                Assert.Greater(chart.Count, before);
                before = chart.Count;
                Assert.Less(chart.Count / SongSeconds, most[d], (BandDifficulty)d + " 1초 노트 수");
                for (int i = 1; i < chart.Count; i++)
                    Assert.Less((chart[i].Step - chart[i - 1].Step) * song.StepSeconds, gap[d], (BandDifficulty)d + " 빈 곳 " + chart[i].Step * song.StepSeconds);
            }
        }
    }
}
