// 역할: 공연곡 "새벽별"의 노트가 노래와 맞고 난이도마다 알맞은지, 별고양이와 이끼양을 함께 세우면 열리는지 확인하는 자동 테스트.
// 붙이는 곳: 없음 (EditMode 테스트).
using System;
using System.Collections.Generic;
using BrambleSong.Logic;
using NUnit.Framework;

namespace BrambleSong.Tests
{
    public class MorningStarTests
    {
        private const double SongSeconds = 194.6;

        private static List<BandChartNote> Chart(BandDifficulty d)
        {
            var song = BandSongBook.Get(BandSongId.MorningStar);
            var members = new List<MonsterInstance> { new MonsterInstance { SpeciesId = "fox" } };
            var chart = new List<BandChartNote>();
            BandConcertChart.Build(song, members, d, 4, 0, song.StepSeconds, 0, -1, -1, new List<BandNote>(), chart);
            return chart;
        }

        /// <summary>노트는 글자를 부르는 순간에 놓이고, 시작 카운트 동안 보이는 것 말고는 하나도 빠지지 않는다.</summary>
        [Test]
        public void NotesLandWhereTheVoiceSings()
        {
            var song = BandSongBook.Get(BandSongId.MorningStar);
            var guide = BandScoreBook.Get(BandSongId.MorningStar).Guide;
            for (int d = 0; d < BandChart.DifficultyCount; d++)
            {
                int expected = 0;
                foreach (var g in guide) if (g.Level <= d && g.Seconds >= BandCountIn.ApproachSeconds) expected++;
                var chart = Chart((BandDifficulty)d);
                Assert.AreEqual(expected, chart.Count, "빠진 노트 없이 " + (BandDifficulty)d);
                foreach (var n in chart)
                {
                    double near = 99;
                    foreach (var g in guide) near = Math.Min(near, Math.Abs(g.Seconds - n.Step * song.StepSeconds));
                    Assert.Less(near, 0.002, (BandDifficulty)d + "");
                }
            }
        }

        /// <summary>빠른 곡이지만 가장 어려워도 손이 따라갈 만큼이고, 노래 사이에 칠 것 없이 오래 기다리지 않는다.</summary>
        [Test]
        public void DifficultyGrowsGently()
        {
            double[] most = { 1.0, 1.5, 2.2, 2.8 }, gap = { 5, 4, 4, 4 }; // 1초 노트 수, 빈 곳(초)
            var song = BandSongBook.Get(BandSongId.MorningStar);
            int before = 0;
            for (int d = 0; d < BandChart.DifficultyCount; d++)
            {
                var chart = Chart((BandDifficulty)d);
                Assert.Greater(chart.Count, before);
                before = chart.Count;
                Assert.Less(chart.Count / SongSeconds, most[d], (BandDifficulty)d + " 1초 노트 수");
                for (int i = 1; i < chart.Count; i++)
                    Assert.Less((chart[i].Step - chart[i - 1].Step) * song.StepSeconds, gap[d], (BandDifficulty)d + " 빈 곳 " + chart[i].Step * song.StepSeconds);
            }
        }

        /// <summary>별고양이(밤)와 이끼양(맑은 아침)이 함께 무대에 서면 열린다. 하나만으로는 안 열린다.</summary>
        [Test]
        public void OpensWhenNightAndMorningShareTheStage()
        {
            var save = new SaveData();
            var members = new List<MonsterInstance> { new MonsterInstance { SpeciesId = "starcat" } };
            var news = new List<BandSpecialCombo>();
            BandSongUnlocks.Record(save, members, BandSongUnlocks.Special, news);
            Assert.IsFalse(BandSongBook.IsUnlocked(save, BandSongId.MorningStar));
            members.Add(new MonsterInstance { SpeciesId = "sheep" });
            BandSongUnlocks.Record(save, members, BandSongUnlocks.Special, news);
            Assert.AreEqual(1, news.Count);
            Assert.IsTrue(BandSongBook.IsUnlocked(save, BandSongId.MorningStar));
        }

        /// <summary>공연 테스트 메뉴에서는 조합 없이 칠 수 있다.</summary>
        [Test]
        public void TestMenuOpensIt()
        {
            var save = new SaveData();
            BandSongUnlocks.OpenAllForTest(save);
            Assert.IsTrue(BandSongUnlocks.IsOpenByCombos(save, BandSongId.MorningStar));
        }
    }
}
