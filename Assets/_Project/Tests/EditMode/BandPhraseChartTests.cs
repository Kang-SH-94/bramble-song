// 역할: 완성곡 노트 규칙(BandPhraseChart) 테스트. 곡끼리 난이도가 비슷한지, 가락의 음을 따라가는지, 낮은 난이도 노트가 높은 난이도에도 있는지 본다.
// 붙이는 곳: 없음 (EditMode 테스트).
// 왜: 같은 마스터인데 어떤 곡은 1초에 9개, 어떤 빠른 곡은 2개뿐이었다("노래는 빠른데 노트가 너무 적다", "난이도 재확인" 사용자 요청).
using System;
using System.Collections.Generic;
using BrambleSong.Logic;
using NUnit.Framework;

namespace BrambleSong.Tests
{
    public class BandPhraseChartTests
    {
        private static readonly int[] KeyPicks = { 4, 6, 8 };

        private static List<MonsterInstance> FullBand()
        {
            var members = new List<MonsterInstance>();
            foreach (var part in BandScoreBook.StemParts)
                foreach (var m in MonsterCatalog.All.Values)
                    if (BandRules.VoiceOf(m).Part == part) { members.Add(new MonsterInstance { SpeciesId = m.Id }); break; }
            return members;
        }

        /// <summary>완성곡 모두(언어 버전 포함).</summary>
        private static IEnumerable<BandSongId> FinishedSongs()
        {
            foreach (BandSongId id in Enum.GetValues(typeof(BandSongId)))
                if (BandScoreBook.Get(id) != null) yield return id;
        }

        private static List<BandChartNote> Chart(BandSongId id, BandDifficulty d, int keys, List<BandNote> notes)
        {
            var song = BandSongBook.Get(id);
            var chart = new List<BandChartNote>();
            BandConcertChart.Build(song, FullBand(), d, keys, 0, song.StepSeconds, 0, -1, -1, notes, chart);
            return chart;
        }

        /// <summary>
        /// 같은 난이도면 어느 곡이든 1초에 칠 노트 수가 한 범위 안이다(곡 빠르기만큼만 다르다). 조용한 노래 "부치지 못한 편지"는
        /// 어려움·마스터가 너무 어렵다는 소감으로 일부러 줄여 두어 아래쪽을 넓게 본다.
        /// </summary>
        [Test]
        public void SameDifficultyFeelsAlikeInEverySong()
        {
            double[] low = { 0.75, 0.75, 0.6, 0.6 };
            double high = 1.25;
            foreach (var id in FinishedSongs())
            {
                var song = BandSongBook.Get(id);
                double seconds = song.Bars * BandSongBook.StepsPerBar * song.StepSeconds;
                for (int d = 0; d < BandChart.DifficultyCount; d++)
                {
                    double target = BandPhraseChart.TargetPerSecond((BandDifficulty)d, BandPhraseChart.FeltBpm(song));
                    double share = Chart(id, (BandDifficulty)d, 4, new List<BandNote>()).Count / seconds / target;
                    Assert.That(share, Is.InRange(low[d], high), id + " " + (BandDifficulty)d);
                }
            }
        }

        /// <summary>쉬움은 처음 하는 사람도 친다: 어떤 빠른 곡도 0.5초 안에 두 번 누르지 않고 롱노트·동시 노트가 없다.</summary>
        [Test]
        public void EasyLeavesTimeBetweenNotes()
        {
            foreach (var id in FinishedSongs())
            {
                double step = BandSongBook.Get(id).StepSeconds;
                var chart = Chart(id, BandDifficulty.Easy, 4, new List<BandNote>());
                for (int i = 0; i < chart.Count; i++)
                {
                    Assert.AreEqual(0, chart[i].HoldSteps, id + " " + chart[i].Step);
                    if (i > 0) Assert.Greater((chart[i].Step - chart[i - 1].Step) * step, 0.5, id + " " + chart[i].Step * step + "초");
                }
            }
        }

        /// <summary>가락의 음이 오르면 노트도 오른쪽, 내리면 왼쪽으로 간다(열 번 중 여덟 번 넘게).
        /// 마스터의 아주 빠른 가락(0.13초 간격)은 같은 길을 0.3초 안에 다시 치지 않는 규칙이 먼저라 길 넷으로는 다 따라가지 못한다.</summary>
        [Test]
        public void LanesFollowTheMelodyInEverySong()
        {
            foreach (var id in FinishedSongs())
                foreach (int keys in KeyPicks)
                    for (int d = 0; d < BandChart.DifficultyCount; d++)
                    {
                        var notes = new List<BandNote>();
                        double step = BandSongBook.Get(id).StepSeconds;
                        int moved = 0, sameWay = 0;
                        BandChartNote before = default(BandChartNote);
                        bool any = false;
                        foreach (var n in Chart(id, (BandDifficulty)d, keys, notes))
                        {
                            if (n.Part != BandPart.Melody) continue;
                            if (any && (n.Step - before.Step) * step < BandMelodyLanes.PhraseRestSeconds)
                            {
                                int rise = notes[n.Source].Midi - notes[before.Source].Midi;
                                if (rise != 0) { moved++; if (rise * (n.Lane - before.Lane) > 0) sameWay++; }
                            }
                            before = n;
                            any = true;
                        }
                        Assert.Greater(sameWay, moved * (d == (int)BandDifficulty.Master ? 0.65 : 0.8), id + " " + (BandDifficulty)d + " " + keys + "키");
                    }
        }

        /// <summary>난이도를 올리면 치던 노트가 그대로 있고 그 사이가 채워진다. 롱노트를 누르는 손으로 다른 칸을 치게 하지 않는다.</summary>
        [Test]
        public void HarderKeepsTheEasierNotesAndHoldsStayPlayable()
        {
            foreach (var id in FinishedSongs())
            {
                if (BandScoreBook.Get(id).Guide != null) continue; // 노래 시각표 곡은 표에 난이도가 적혀 있다
                var easier = new HashSet<double>();
                for (int d = 0; d < BandChart.DifficultyCount; d++)
                {
                    var chart = Chart(id, (BandDifficulty)d, 4, new List<BandNote>());
                    var steps = new HashSet<double>();
                    foreach (var n in chart) steps.Add(Math.Round(n.Step, 3));
                    int lost = 0;
                    foreach (double s in easier) if (!steps.Contains(s)) lost++;
                    Assert.LessOrEqual(lost, easier.Count * 0.03, id + " " + (BandDifficulty)d);
                    Assert.Greater(steps.Count, easier.Count * 1.15, id + " " + (BandDifficulty)d);
                    easier = steps;
                    for (int i = 0; i < chart.Count; i++)
                        for (int j = i + 1; chart[i].HoldSteps > 0 && j < chart.Count && chart[j].Step < chart[i].Step + chart[i].HoldSteps; j++)
                            Assert.AreNotEqual(chart[i].Lane < 2, chart[j].Lane < 2, id + " " + (BandDifficulty)d + " 칸 " + chart[j].Step);
                }
            }
        }
    }
}
