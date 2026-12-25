// 역할: 빠르기가 흔들리는 노래(BandTempoMap)의 노트·연습 구간·박 표시가 모두 같은 시각을 쓰는지 검사한다.
// 붙이는 곳: 없음 (EditMode 테스트).
using System.Collections.Generic;
using BrambleSong.Logic;
using NUnit.Framework;

namespace BrambleSong.Tests
{
    public class BandTempoMapTests
    {
        private static readonly double[] Bars = { 0.1, 1.9, 4.1, 5.9 }; // 가운데 마디만 느리다

        [Test]
        public void StepsFollowTheBarTimes()
        {
            var map = new BandTempoMap(Bars);
            for (int bar = 0; bar < Bars.Length; bar++) Assert.AreEqual(Bars[bar], map.SecondsAt(bar * 8), 1e-9, "마디 " + bar);
            Assert.AreEqual(3.0, map.SecondsAt(12), 1e-9, "마디 안은 고르게");
            Assert.AreEqual(6.8, map.SecondsAt(28), 1e-9, "곡 밖은 끝 마디 빠르기로 잇는다");
            Assert.AreEqual(map.SecondsAt(12), map.Map(12) * map.StepSeconds, 1e-9, "칸 × 칸 길이 = 초");
        }

        [Test]
        public void BeatIsTheInverseOfTime()
        {
            var map = new BandTempoMap(Bars);
            for (double step = -4; step < 32; step += 0.5) Assert.AreEqual(step / 2, map.BeatAt(map.SecondsAt(step)), 1e-9, "칸 " + step);
        }

        [Test]
        public void UnsentLetterTimesOnlyMoveForward()
        {
            var tempo = BandScoreBook.Get(BandSongId.UnsentLetter).Tempo;
            Assert.AreEqual(BandSongBook.Get(BandSongId.UnsentLetter).StepSeconds, tempo.StepSeconds, 1e-9);
            for (int bar = 0; bar < tempo.Bars; bar++)
            {
                double length = tempo.SecondsAt((bar + 1) * 8) - tempo.SecondsAt(bar * 8);
                Assert.That(length, Is.InRange(1.6, 2.25), "마디 " + (bar + 1) + " 길이(초)");
            }
        }

        /// <summary>연습 구간의 노트가 전체 공연에서 그 마디에 오는 노트와 같다. 구간 끝을 악보 칸 그대로 견주면 앞뒤 노트가 빠지거나 섞인다.</summary>
        [Test]
        public void PracticeKeepsExactlyTheNotesOfItsBars()
        {
            var song = BandSongBook.Get(BandSongId.UnsentLetter);
            var score = BandScoreBook.Get(BandSongId.UnsentLetter);
            var members = new List<MonsterInstance>();
            foreach (var p in BandScoreBook.StemParts)
                foreach (var m in MonsterCatalog.All.Values)
                    if (BandRules.VoiceOf(m).Part == p) { members.Add(new MonsterInstance { SpeciesId = m.Id }); break; }
            var notes = new List<BandNote>();
            var whole = new List<BandChartNote>();
            var part = new List<BandChartNote>();
            BandConcertChart.Build(song, members, BandDifficulty.Hard, 0, song.StepSeconds, 0, -1, -1, notes, whole);
            int from = 96 * 8, to = 104 * 8;
            double start = score.Tempo.SecondsAt(from), end = score.Tempo.SecondsAt(to);
            // 구간 앞 카운트 때문에 빠지는 노트가 없게 시작 시각만 충분히 앞으로 준다
            BandConcertChart.Build(song, members, BandDifficulty.Hard, 0, song.StepSeconds, start - 10, from, to, notes, part);
            int expected = 0;
            foreach (var n in whole)
            {
                double at = n.Step * song.StepSeconds;
                if (at >= start - 1e-6 && at < end - 1e-6) expected++;
            }
            Assert.Greater(expected, 10);
            Assert.AreEqual(expected, part.Count);
        }

        private static List<BandChartNote> LetterChart(BandDifficulty d, int keyPick)
        {
            var song = BandSongBook.Get(BandSongId.UnsentLetter);
            var members = new List<MonsterInstance> { new MonsterInstance { SpeciesId = "fox" } };
            var chart = new List<BandChartNote>();
            BandConcertChart.Build(song, members, d, keyPick, 0, song.StepSeconds, 0, -1, -1, new List<BandNote>(), chart);
            return chart;
        }

        /// <summary>노트는 고른 칸이 아니라 노래를 부르는 순간에 놓인다. 칸에 맞추면 엇박·변주에서 노래와 어긋난다(사용자 소감).</summary>
        [Test]
        public void LetterNotesLandExactlyWhereTheVoiceSings()
        {
            var song = BandSongBook.Get(BandSongId.UnsentLetter);
            var guide = BandScoreBook.Get(BandSongId.UnsentLetter).Guide;
            for (int d = 0; d < BandChart.DifficultyCount; d++)
            {
                int expected = 0;
                foreach (var g in guide) if (g.Level <= d && g.Seconds >= BandCountIn.ApproachSeconds) expected++;
                var chart = LetterChart((BandDifficulty)d, 4);
                Assert.AreEqual(expected, chart.Count, "빠진 노트 없이 " + (BandDifficulty)d);
                foreach (var n in chart)
                {
                    double at = n.Step * song.StepSeconds, near = 99;
                    foreach (var g in guide) near = System.Math.Min(near, System.Math.Abs(g.Seconds - at));
                    Assert.Less(near, 0.002, (BandDifficulty)d + " " + at);
                }
            }
        }

        /// <summary>조용히 시작하는 앞부분은 노트가 드물고(사용자 소감), 가장 어려운 난이도도 손이 쉴 만큼만 나온다.</summary>
        [Test]
        public void LetterStaysSparseInTheQuietOpening()
        {
            var song = BandSongBook.Get(BandSongId.UnsentLetter);
            double[] opening = { 0.8, 1.2, 1.6, 2.0 }, whole = { 0.8, 1.3, 2.1, 2.5 }; // 1초에 노트 몇 개까지
            for (int d = 0; d < BandChart.DifficultyCount; d++)
            {
                var chart = LetterChart((BandDifficulty)d, 4);
                int early = 0;
                foreach (var n in chart) if (n.Step * song.StepSeconds < 40) early++;
                Assert.LessOrEqual(early / 40.0, opening[d], "앞부분 " + (BandDifficulty)d);
                Assert.LessOrEqual(chart.Count / 232.0, whole[d], "전체 " + (BandDifficulty)d);
            }
        }
    }
}
