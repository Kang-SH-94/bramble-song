// 역할: 공연곡 "나무 피리 메들리"의 노트가 피리 소리와 맞고 난이도마다 알맞은지 확인하는 자동 테스트.
// 붙이는 곳: 없음 (EditMode 테스트).
using System.Collections.Generic;
using BrambleSong.Logic;
using NUnit.Framework;

namespace BrambleSong.Tests
{
    public class FluteMedleyTests
    {
        private static List<BandChartNote> Chart(BandDifficulty d)
        {
            var song = BandSongBook.Get(BandSongId.FluteMedley);
            var members = new List<MonsterInstance> { new MonsterInstance { SpeciesId = "fox" } };
            var chart = new List<BandChartNote>();
            BandConcertChart.Build(song, members, d, 4, 0, song.StepSeconds, 0, -1, -1, new List<BandNote>(), chart);
            return chart;
        }

        /// <summary>노트는 피리를 부는 순간에 놓이고, 시작 카운트 동안 보이는 것 말고는 하나도 빠지지 않는다.</summary>
        [Test]
        public void NotesLandWhereTheFluteBlows()
        {
            var song = BandSongBook.Get(BandSongId.FluteMedley);
            var guide = BandScoreBook.Get(BandSongId.FluteMedley).Guide;
            for (int d = 0; d < BandChart.DifficultyCount; d++)
            {
                int expected = 0;
                foreach (var g in guide) if (g.Level <= d && g.Seconds >= BandCountIn.ApproachSeconds) expected++;
                var chart = Chart((BandDifficulty)d);
                Assert.AreEqual(expected, chart.Count, "빠진 노트 없이 " + (BandDifficulty)d);
                foreach (var n in chart)
                {
                    double near = 99;
                    foreach (var g in guide) near = System.Math.Min(near, System.Math.Abs(g.Seconds - n.Step * song.StepSeconds));
                    Assert.Less(near, 0.002, (BandDifficulty)d + "");
                }
            }
        }

        /// <summary>어려울수록 노트가 늘지만 가장 어려워도 손이 따라갈 만큼이고(1초 평균), 칠 것 없이 멍하니 기다리는 곳이 없다.</summary>
        [Test]
        public void DifficultyGrowsGently()
        {
            double[] most = { 0.8, 1.6, 2.6, 3.3 }, gap = { 5, 4, 3.5, 3.5 };
            var song = BandSongBook.Get(BandSongId.FluteMedley);
            int before = 0;
            for (int d = 0; d < BandChart.DifficultyCount; d++)
            {
                var chart = Chart((BandDifficulty)d);
                Assert.Greater(chart.Count, before);
                before = chart.Count;
                Assert.Less(chart.Count / 158.0, most[d], (BandDifficulty)d + " 1초 노트 수");
                for (int i = 1; i < chart.Count; i++)
                    Assert.Less((chart[i].Step - chart[i - 1].Step) * song.StepSeconds, gap[d], (BandDifficulty)d + " 빈 곳 " + chart[i].Step * song.StepSeconds);
            }
        }

        /// <summary>마디는 거의 같은 길이이고 세 박짜리가 딱 하나 있다. 그 마디를 네 박으로 세면 뒤쪽 박 표시가 한 박씩 밀린다.</summary>
        [Test]
        public void ExactlyOneBarHasThreeBeats()
        {
            var tempo = BandScoreBook.Get(BandSongId.FluteMedley).Tempo;
            int shorter = 0;
            for (int bar = 0; bar < tempo.Bars; bar++)
            {
                double length = tempo.SecondsAt((bar + 1) * 8) - tempo.SecondsAt(bar * 8);
                if (length < 2.2) shorter++;
                else Assert.That(length, Is.InRange(2.4, 2.8), "마디 " + (bar + 1));
            }
            Assert.AreEqual(1, shorter);
        }
    }
}
