// 역할: 공연 키 수를 난이도와 따로 고르는 규칙 테스트(BandChart.KeyCount(d, pick), BandConcertChart.Build keyPick).
// 붙이는 곳: 없음 (EditMode 테스트).
// 왜: 예전엔 난이도를 올리면 키 수(4→6→8)와 노트 양이 같이 올랐다. 4키만 하고 싶은 사람도 노트 양은 올릴 수 있게 나눴다(사용자 요청).
//     "난이도대로"(0)는 예전 악보와 똑같아야 하고, 고른 키 수 밖의 길에 노트가 놓이면 안 된다.
using System.Collections.Generic;
using BrambleSong.Logic;
using NUnit.Framework;

namespace BrambleSong.Tests
{
    public class BandKeyPickTests
    {
        private static List<MonsterInstance> FullBand()
        {
            var members = new List<MonsterInstance>();
            foreach (var part in BandScoreBook.StemParts)
                foreach (var spec in MonsterCatalog.All.Values)
                    if (BandRules.VoiceOf(spec).Part == part) { members.Add(new MonsterInstance { Id = members.Count + 1, SpeciesId = spec.Id }); break; }
            return members;
        }

        private static List<BandChartNote> Chart(BandSongId id, BandDifficulty d, int keyPick, List<MonsterInstance> members)
        {
            var song = BandSongBook.Get(id);
            var notes = new List<BandNote>();
            var chart = new List<BandChartNote>();
            BandConcertChart.Build(song, members, d, keyPick, 0, song.StepSeconds, 0, -1, -1, notes, chart);
            return chart;
        }

        [Test]
        public void KeyCountFollowsPickOrDifficulty()
        {
            Assert.AreEqual(4, BandChart.KeyCount(BandDifficulty.Master, 4));
            Assert.AreEqual(8, BandChart.KeyCount(BandDifficulty.Easy, 8));
            Assert.AreEqual(6, BandChart.KeyCount(BandDifficulty.Normal, 6));
            for (int d = 0; d < BandChart.DifficultyCount; d++)
            {
                Assert.AreEqual(BandChart.KeyCount((BandDifficulty)d), BandChart.KeyCount((BandDifficulty)d, 0), "0 = 난이도대로");
                Assert.AreEqual(BandChart.KeyCount((BandDifficulty)d), BandChart.KeyCount((BandDifficulty)d, 5), "모르는 값도 난이도대로");
            }
        }

        [Test]
        public void ByDifficultyPickKeepsOldCharts()
        {
            var members = FullBand();
            foreach (var id in BandSongBook.Order)
                for (int d = 0; d < BandChart.DifficultyCount; d++)
                {
                    var song = BandSongBook.Get(id);
                    var notes = new List<BandNote>();
                    var old = new List<BandChartNote>();
                    BandConcertChart.Build(song, members, (BandDifficulty)d, 0, song.StepSeconds, 0, -1, -1, notes, old);
                    var picked = Chart(id, (BandDifficulty)d, 0, members);
                    var explicitKeys = Chart(id, (BandDifficulty)d, BandChart.KeyCount((BandDifficulty)d), members);
                    Assert.AreEqual(old.Count, picked.Count, id + " " + (BandDifficulty)d);
                    Assert.AreEqual(old.Count, explicitKeys.Count, id + " " + (BandDifficulty)d + ": 기본 키 수를 직접 골라도 같은 악보");
                    for (int i = 0; i < old.Count; i++)
                    {
                        Assert.AreEqual(old[i].Step, picked[i].Step);
                        Assert.AreEqual(old[i].Lane, picked[i].Lane);
                        Assert.AreEqual(old[i].HoldSteps, picked[i].HoldSteps);
                        Assert.AreEqual(old[i].Lane, explicitKeys[i].Lane);
                        Assert.AreEqual(old[i].HoldSteps, explicitKeys[i].HoldSteps);
                    }
                }
        }

        [Test]
        public void NotesStayInsidePickedKeysAndHandsAreNotOverloaded()
        {
            var members = FullBand();
            foreach (int pick in new[] { 4, 6, 8 })
                foreach (var id in BandSongBook.Order)
                    for (int d = 0; d < BandChart.DifficultyCount; d++)
                    {
                        var diff = (BandDifficulty)d;
                        var chart = Chart(id, diff, pick, members);
                        Assert.Greater(chart.Count, 0, id + " " + diff + " " + pick + "키");
                        int maxChord = BandChart.MaxChord(diff, pick);
                        Assert.LessOrEqual(maxChord, pick / 2, "한 손에 둘을 넘지 않게");
                        var perStep = new Dictionary<double, int>();
                        var laneAtStep = new HashSet<long>();
                        foreach (var n in chart)
                        {
                            Assert.That(n.Lane >= 0 && n.Lane < pick, id + " " + diff + " " + pick + "키: 길 " + n.Lane + "은 키 밖");
                            int c;
                            perStep.TryGetValue(n.Step, out c);
                            perStep[n.Step] = c + 1;
                            Assert.LessOrEqual(c + 1, maxChord, id + " " + diff + " " + pick + "키: 동시 노트가 너무 많다");
                            Assert.IsTrue(laneAtStep.Add((long)(n.Step * 4) * 16 + n.Lane), "같은 칸 같은 길에 노트 둘");
                        }
                    }
        }

        [Test]
        public void FourKeysStillGetDenserWithDifficulty()
        {
            // 4키로 고정해도 난이도를 올리면 노트가 확실히 늘어야 한다(요청의 핵심).
            var members = FullBand();
            foreach (var id in BandSongBook.Order)
            {
                int prev = 0;
                for (int d = 0; d < BandChart.DifficultyCount; d++)
                {
                    int n = Chart(id, (BandDifficulty)d, 4, members).Count;
                    if (d > 0) Assert.Greater(n, prev, id + " 4키 " + (BandDifficulty)d + ": 앞 난이도보다 노트가 많아야 한다");
                    prev = n;
                }
            }
        }
    }
}
