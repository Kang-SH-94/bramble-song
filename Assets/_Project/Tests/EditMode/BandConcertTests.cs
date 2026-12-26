// 역할: 공연 리듬 놀이 테스트(악보 만들기: 키 수·간격·동시 누르기·홀드 겹침·리듬이 많으면 빽빽함, 판정: 완벽·좋아요·놓침·홀드·콤보·점수·랭크, 기록·보상 배율).
using System.Collections.Generic;
using BrambleSong.Logic;
using NUnit.Framework;

namespace BrambleSong.Tests
{
    public class BandConcertTests
    {
        private static MonsterInstance M(int id, string species, bool variant = false)
        {
            return new MonsterInstance { Id = id, SpeciesId = species, Hp = 8, Attack = 1, Speed = 4, IsVariant = variant };
        }

        private static readonly MonsterInstance[] FullBand = { M(1, "mole"), M(2, "bear"), M(3, "deer"), M(4, "fox"), M(5, "wisp") };

        private static List<BandChartNote> Chart(BandSongId id, IList<MonsterInstance> members, BandDifficulty d)
        {
            var song = BandSongBook.Get(id);
            var arranged = new List<BandNote>();
            BandArranger.Arrange(song, members, arranged);
            var chart = new List<BandChartNote>();
            BandChart.Build(song, arranged, members, d, chart);
            return chart;
        }

        [Test]
        public void ChartsAreValidForEverySongAndDifficulty()
        {
            foreach (var id in BandSongBook.Order)
                for (int di = 0; di < BandChart.DifficultyCount; di++)
                {
                    var d = (BandDifficulty)di;
                    var chart = Chart(id, FullBand, d);
                    string tag = id + " " + d;
                    Assert.Greater(chart.Count, 10, tag);
                    int keys = BandChart.KeyCount(d);
                    var perStep = new Dictionary<double, int>();
                    for (int i = 0; i < chart.Count; i++)
                    {
                        var n = chart[i];
                        Assert.That(n.Lane, Is.InRange(0, keys - 1), tag);
                        if (i > 0) Assert.LessOrEqual(chart[i - 1].Step, n.Step, tag + " 칸 순서");
                        double k = n.Step / BandChart.Grid(d);
                        Assert.AreEqual(System.Math.Round(k), k, 1e-6, tag + " 격자 위");
                        int c;
                        perStep.TryGetValue(n.Step, out c);
                        perStep[n.Step] = c + 1;
                        Assert.LessOrEqual(c + 1, BandChart.MaxChord(d), tag + " 동시 누르기 한도");
                        if (!BandChart.AllowsHolds(d)) Assert.AreEqual(0, n.HoldSteps, tag);
                        Assert.LessOrEqual(n.HoldSteps, 4, tag + " 홀드는 2박까지");
                        // 같은 길에서 홀드가 끝나기 전에 다음 노트가 오지 않는다.
                        for (int j = i + 1; j < chart.Count; j++)
                        {
                            if (chart[j].Lane != n.Lane) continue;
                            Assert.Greater(chart[j].Step, n.Step + n.HoldSteps, tag + " 길 겹침");
                            break;
                        }
                    }
                }
        }

        [Test]
        public void HarderMeansMoreNotesAndKeys()
        {
            int easy = Chart(BandSongId.Village, FullBand, BandDifficulty.Easy).Count;
            int normal = Chart(BandSongId.Village, FullBand, BandDifficulty.Normal).Count;
            int hard = Chart(BandSongId.Village, FullBand, BandDifficulty.Hard).Count;
            int master = Chart(BandSongId.Village, FullBand, BandDifficulty.Master).Count;
            Assert.Less(easy, normal);
            Assert.Less(normal, hard);
            Assert.Less(hard, master);
            Assert.AreEqual(4, BandChart.KeyCount(BandDifficulty.Normal));
            Assert.AreEqual(6, BandChart.KeyCount(BandDifficulty.Hard));
            Assert.AreEqual(8, BandChart.KeyCount(BandDifficulty.Master));
        }

        [Test]
        public void MoreRhythmLabiMakesDenserCharts()
        {
            // 편곡 도전: 리듬 라비를 더 세우면 같은 곡·난이도라도 노트가 늘어난다.
            var light = new[] { M(1, "fox"), M(2, "bear"), M(3, "deer") };
            var heavy = new[] { M(1, "fox"), M(2, "mole"), M(3, "crab"), M(4, "hedgehog") };
            Assert.Greater(Chart(BandSongId.Plenty, heavy, BandDifficulty.Master).Count, Chart(BandSongId.Plenty, light, BandDifficulty.Master).Count);
            Assert.Greater(Chart(BandSongId.Plenty, heavy, BandDifficulty.Hard).Count, Chart(BandSongId.Plenty, light, BandDifficulty.Hard).Count);
        }

        [Test]
        public void SameLineupSameChart()
        {
            var a = Chart(BandSongId.Moon, FullBand, BandDifficulty.Master);
            var b = Chart(BandSongId.Moon, FullBand, BandDifficulty.Master);
            Assert.AreEqual(a.Count, b.Count);
            for (int i = 0; i < a.Count; i++) { Assert.AreEqual(a[i].Step, b[i].Step); Assert.AreEqual(a[i].Lane, b[i].Lane); }
        }

        [Test]
        public void MasterHasChordsAndHolds()
        {
            var chart = Chart(BandSongId.Village, FullBand, BandDifficulty.Master);
            bool chord = false, hold = false;
            for (int i = 1; i < chart.Count; i++) if (chart[i].Step == chart[i - 1].Step) chord = true;
            foreach (var n in chart) if (n.HoldSteps > 0) hold = true;
            Assert.IsTrue(chord, "마스터는 동시 누르기가 있다");
            Assert.IsTrue(hold, "마스터는 홀드가 있다");
        }

        // ---------- 판정 ----------

        private static List<BandChartNote> Notes(params double[] steps)
        {
            var list = new List<BandChartNote>();
            foreach (var s in steps) list.Add(new BandChartNote { Step = s, Lane = 0 });
            return list;
        }

        [Test]
        public void JudgesPerfectGoodMiss()
        {
            var ses = new BandPlaySession(Notes(2, 4, 6), 0.25); // 칸 = 0.25초: 노트 0.5, 1.0, 1.5초
            Assert.AreEqual(BandJudge.Perfect, ses.Press(0, 0.5 + 0.03));
            Assert.AreEqual(BandJudge.Good, ses.Press(0, 1.0 - 0.1));
            Assert.AreEqual(BandJudge.Miss, ses.Press(0, 1.2), "칠 노트가 없는데 누르면 놓침");
            Assert.AreEqual(0, ses.Combo);
            ses.Tick(2.0);
            Assert.AreEqual(1, ses.Miss);
            Assert.AreEqual(2, ses.Fails);
            Assert.AreEqual(2, ses.MaxCombo);
            Assert.AreEqual(0, ses.Combo);
            Assert.IsTrue(ses.Finished);
            Assert.IsFalse(ses.FullCombo);
        }

        [Test]
        public void WrongLaneDoesNotHit()
        {
            var ses = new BandPlaySession(Notes(2), 0.25);
            Assert.AreEqual(BandJudge.Miss, ses.Press(1, 0.5));
            Assert.AreEqual(BandJudge.Perfect, ses.Press(0, 0.5));
        }

        [Test]
        public void HoldsNeedToBeHeld()
        {
            var notes = new List<BandChartNote> { new BandChartNote { Step = 2, Lane = 0, HoldSteps = 4 }, new BandChartNote { Step = 2, Lane = 1, HoldSteps = 4 } };
            var ses = new BandPlaySession(notes, 0.25); // 0.5초에 시작, 1.5초에 끝
            Assert.AreEqual(2 * 2, ses.Units, "홀드는 머리·꼬리 두 번 센다");
            ses.Press(0, 0.5);
            ses.Press(1, 0.5);
            Assert.AreEqual(BandJudge.HoldDone, ses.Release(0, 1.45), "끝 1/4박 전부터는 끝까지 누른 것");
            Assert.AreEqual(BandJudge.HoldBroken, ses.Release(1, 0.9));
            Assert.AreEqual(1, ses.BrokenHolds.Count, "일찍 뗀 홀드의 긴 음을 줄인다");
            Assert.AreEqual(0, ses.Combo);
            ses.Tick(3);
            Assert.IsTrue(ses.Finished);
        }

        [Test]
        public void MouseHoldCompletesOnItsOwn()
        {
            var notes = new List<BandChartNote> { new BandChartNote { Step = 2, Lane = 0, HoldSteps = 4 } };
            var ses = new BandPlaySession(notes, 0.25);
            ses.Press(0, 0.5);
            ses.Tick(1.6); // 떼지 않았다(마우스로 누름)
            Assert.AreEqual(1, ses.HoldDone);
            Assert.IsTrue(ses.AllPerfect);
            Assert.AreEqual(BandPlaySession.MaxScore, ses.Score);
            Assert.AreEqual(BandRank.SSS, ses.Rank);
        }

        [Test]
        public void MissedHoldCountsTwice()
        {
            var notes = new List<BandChartNote> { new BandChartNote { Step = 2, Lane = 0, HoldSteps = 4 } };
            var ses = new BandPlaySession(notes, 0.25);
            ses.Tick(1.0);
            Assert.AreEqual(2, ses.Miss);
            Assert.IsTrue(ses.Finished);
            Assert.AreEqual(0, ses.Score);
        }

        [Test]
        public void RanksFollowScore()
        {
            Assert.AreEqual(BandRank.SSS, BandPlaySession.RankFor(995000));
            Assert.AreEqual(BandRank.SS, BandPlaySession.RankFor(975000));
            Assert.AreEqual(BandRank.S, BandPlaySession.RankFor(940000));
            Assert.AreEqual(BandRank.A, BandPlaySession.RankFor(860000));
            Assert.AreEqual(BandRank.B, BandPlaySession.RankFor(760000));
            Assert.AreEqual(BandRank.C, BandPlaySession.RankFor(10));
        }

        [Test]
        public void SuddenDeathFailsOnFirstMiss()
        {
            var ses = new BandPlaySession(Notes(2, 4), 0.25) { SuddenDeath = true };
            ses.Tick(1.0);
            Assert.IsTrue(ses.Failed);
            Assert.IsTrue(ses.Finished);
            Assert.AreEqual(BandRank.C, ses.Rank);
            Assert.AreEqual(BandJudge.None, ses.Press(0, 1.0));
        }

        [Test]
        public void PerfectRunOnRealChartIsSSS()
        {
            var song = BandSongBook.Get(BandSongId.Echo);
            var chart = Chart(BandSongId.Echo, FullBand, BandDifficulty.Master);
            var ses = new BandPlaySession(chart, song.StepSeconds);
            // 시간 순서대로: 노트마다 정확히 누르고, 홀드는 끝에서 뗀다(뗌은 그 시각이 된 뒤에).
            var releases = new List<KeyValuePair<double, int>>();
            for (int i = 0; i < chart.Count; i++)
            {
                double t = ses.TimeOf(chart[i]);
                releases.Sort((x, y) => x.Key.CompareTo(y.Key));
                while (releases.Count > 0 && releases[0].Key <= t)
                {
                    ses.Release(releases[0].Value, releases[0].Key);
                    releases.RemoveAt(0);
                }
                ses.Tick(t);
                Assert.AreEqual(BandJudge.Perfect, ses.Press(chart[i].Lane, t), "노트 " + i);
                if (chart[i].HoldSteps > 0) releases.Add(new KeyValuePair<double, int>(ses.EndTimeOf(chart[i]), chart[i].Lane));
            }
            foreach (var r in releases) ses.Release(r.Value, r.Key);
            ses.Tick(1000);
            Assert.IsTrue(ses.AllPerfect);
            Assert.AreEqual(BandRank.SSS, ses.Rank);
        }

        // ---------- 기록 ----------

        [Test]
        public void RecordsKeepBest()
        {
            var save = new SaveData();
            var r = new BandResult { Song = BandSongId.Wind, Difficulty = BandDifficulty.Hard, Score = 800000, Rank = BandRank.B, MaxCombo = 30 };
            Assert.IsTrue(BandRecords.Submit(save, r));
            r.Score = 700000; r.Rank = BandRank.C; r.FullCombo = true;
            Assert.IsFalse(BandRecords.Submit(save, r));
            var rec = BandRecords.Find(save, BandSongId.Wind, BandDifficulty.Hard);
            Assert.AreEqual(800000, rec.BestScore);
            Assert.AreEqual((int)BandRank.B, rec.BestRank);
            Assert.IsTrue(rec.FullCombo);
            Assert.AreEqual(2, rec.Plays);
            r.Failed = true; r.Score = 999999;
            Assert.IsFalse(BandRecords.Submit(save, r), "놓치면 끝으로 실패한 판은 기록하지 않는다");
            Assert.AreEqual(3, rec.Plays);
            Assert.IsNull(BandRecords.Find(save, BandSongId.Wind, BandDifficulty.Easy));
        }

        [Test]
        public void HigherRankAndDifficultyPayMore()
        {
            for (int i = 1; i <= (int)BandRank.SSS; i++)
                Assert.Greater(BandRecords.RankMultiplier((BandRank)i), BandRecords.RankMultiplier((BandRank)(i - 1)));
            for (int i = 1; i < BandChart.DifficultyCount; i++)
                Assert.Greater(BandRecords.DifficultyMultiplier((BandDifficulty)i), BandRecords.DifficultyMultiplier((BandDifficulty)(i - 1)));
        }

        [Test]
        public void RewardOncePerDayButPlayAnytime()
        {
            var s = new SaveData { Day = 2 };
            s.SetLevel(BuildingId.Stage, 1);
            s.Ranch.Add(M(1, "mole"));
            BandRules.Toggle(s, 1);
            var members = new List<MonsterInstance>();
            var combos = new List<BandCombo>();
            var fresh = new List<BandCombo>();
            int c1, c2, ups;
            BandRules.Perform(s, BandSongId.Village, new FixedRandom(0.5), members, combos, fresh, 1.0, out c1, out ups);
            Assert.AreEqual(ConcertResult.AlreadyPlayed, BandRules.Check(s, BandSongId.Village));
            Assert.AreEqual(ConcertResult.Played, BandRules.CanPlay(s, BandSongId.Village), "보상을 받아도 기록 도전은 된다");
            var t = new SaveData { Day = 2 };
            t.SetLevel(BuildingId.Stage, 1);
            t.Ranch.Add(M(1, "mole"));
            BandRules.Toggle(t, 1);
            BandRules.Perform(t, BandSongId.Village, new FixedRandom(0.5), members, combos, fresh, 1.5, out c2, out ups);
            Assert.Greater(c2, c1, "배율이 크면 멜이 많다");
        }
    }
}
