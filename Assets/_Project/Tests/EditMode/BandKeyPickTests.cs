// 역할: 공연 키 수를 난이도와 따로 고르는 규칙 테스트(BandChart.KeyCount(d, pick), BandConcertChart.Build keyPick).
// 붙이는 곳: 없음 (EditMode 테스트).
// 왜: 예전엔 난이도를 올리면 키 수(4→6→8)와 노트 양이 같이 올랐다. 4키만 하고 싶은 사람도 노트 양은 올릴 수 있게 나눴다(사용자 요청).
//     "난이도대로"도 둘이 묶여 보인다는 지적으로 없앴다(처음은 4키). 악보 함수에 0을 넘기면 예전 기본 악보가 나오는 것은 비교용으로 남긴다.
//     고른 키 수 밖의 길에 노트가 놓이면 안 된다.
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
        public void PlayerKeysNeverFollowDifficulty()
        {
            // 난이도를 바꾸면 키 수가 같이 바뀌던 것("난이도대로")이 다시 생기지 않게: 고르기 칸은 4·6·8뿐이고, 고른 적이 없으면 4키.
            CollectionAssert.AreEqual(new[] { 4, 6, 8 }, BandChart.KeyPicks);
            Assert.AreEqual(4, BandChart.PickedKeys(new SaveData().BandKeyPick), "처음은 4키");
            Assert.AreEqual(4, BandChart.PickedKeys(5), "모르는 값도 4키");
            foreach (int keys in BandChart.KeyPicks) Assert.AreEqual(keys, BandChart.PickedKeys(keys), "고른 키 수는 그대로");
        }

        [Test]
        public void RecordsAreKeptPerSongAndDifficultyWhateverTheKeys()
        {
            // 기록은 곡과 난이도로만 찾는다. 키 수를 바꿔도 예전 기록이 사라지지 않는다.
            var save = new SaveData();
            save.BandRecords.Add(new BandRecord { Song = (int)BandSongId.Festival, Difficulty = (int)BandDifficulty.Hard, BestScore = 700000, Plays = 1 });
            foreach (int keys in BandChart.KeyPicks)
            {
                save.BandKeyPick = keys;
                Assert.AreEqual(700000, BandRecords.Find(save, BandSongId.Festival, BandDifficulty.Hard).BestScore);
            }
        }

        [Test]
        public void FourKeyMasterIsPlayableByHand()
        {
            // 난이도와 키 수를 나누면 4키로 마스터를 치는 사람이 생긴다: 같은 길을 0.2초보다 빠르게 이어 치게 하지 않는다.
            var members = FullBand();
            foreach (var id in BandSongBook.Order)
            {
                double step = BandSongBook.Get(id).StepSeconds;
                var last = new Dictionary<int, double>();
                foreach (var n in Chart(id, BandDifficulty.Master, 4, members))
                {
                    double at = n.Step * step, before;
                    if (last.TryGetValue(n.Lane, out before)) Assert.GreaterOrEqual(at - before, 0.2, id + ": 같은 길이 너무 빠르다 " + at);
                    last[n.Lane] = at;
                }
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
