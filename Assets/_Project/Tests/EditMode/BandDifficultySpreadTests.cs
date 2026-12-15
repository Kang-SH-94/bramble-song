// 역할: 공연 난이도 차이 테스트. 난이도가 오를수록 노트가 확실히 많아지고(꾸밈음), 어느 난이도도 긴 쉼이 없는지 본다.
// 왜: 라비 2~3마리일 때 어려움과 마스터 악보가 같고, 쉬움과 보통도 거의 같았다(사용자 지적 "난이도 차이가 거의 없다").
using System.Collections.Generic;
using BrambleSong.Logic;
using NUnit.Framework;

namespace BrambleSong.Tests
{
    public class BandDifficultySpreadTests
    {
        private static List<BandChartNote> Chart(BandSongId id, BandDifficulty d, params string[] species)
        {
            var song = BandSongBook.Get(id);
            var members = new List<MonsterInstance>();
            for (int i = 0; i < species.Length; i++) members.Add(new MonsterInstance { Id = i + 1, SpeciesId = species[i] });
            var arranged = new List<BandNote>();
            BandArranger.Arrange(song, members, arranged);
            BandEmbellisher.Embellish(song, members, d, arranged);
            var chart = new List<BandChartNote>();
            BandChart.Build(song, arranged, members, d, chart);
            return chart;
        }

        [Test]
        public void EachDifficultyIsClearlyDenser()
        {
            foreach (var id in BandSongBook.Order)
            {
                int prev = 0;
                for (int d = 0; d < BandChart.DifficultyCount; d++)
                {
                    int n = Chart(id, (BandDifficulty)d, "mole", "mouse").Count;
                    if (d > 0) Assert.GreaterOrEqual(n, prev * 1.35, id + " " + (BandDifficulty)d + ": 앞 난이도보다 35% 이상 많아야 한다");
                    prev = n;
                }
            }
        }

        [Test]
        public void NoLongRestsInAnyDifficulty()
        {
            foreach (var id in BandSongBook.Order)
                for (int d = 0; d < BandChart.DifficultyCount; d++)
                {
                    var chart = Chart(id, (BandDifficulty)d, "mole", "mouse");
                    for (int i = 1; i < chart.Count; i++)
                        Assert.LessOrEqual(chart[i].Step - chart[i - 1].Step, 4, id + " " + (BandDifficulty)d + ": 두 박 넘게 비면 지루하다");
                }
        }

        [Test]
        public void EasyIsNotEmbellished()
        {
            var song = BandSongBook.Get(BandSongId.Village);
            var members = new List<MonsterInstance> { new MonsterInstance { Id = 1, SpeciesId = "mole" } };
            var arranged = new List<BandNote>();
            BandArranger.Arrange(song, members, arranged);
            int before = arranged.Count;
            BandEmbellisher.Embellish(song, members, BandDifficulty.Easy, arranged);
            Assert.AreEqual(before, arranged.Count);
            BandEmbellisher.Embellish(song, members, BandDifficulty.Master, arranged);
            Assert.Greater(arranged.Count, before);
            for (int i = 1; i < arranged.Count; i++) Assert.LessOrEqual(arranged[i - 1].Step, arranged[i].Step, "칸 순서로 정렬");
        }
    }
}
