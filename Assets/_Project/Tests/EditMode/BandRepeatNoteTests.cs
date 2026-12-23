// 역할: 같은 길 노트를 이어 칠 때 누름이 사라지거나 노트가 엉뚱하게 놓침이 되지 않는지 검사한다.
// 붙이는 곳: 없음 (EditMode 테스트). 버그(12-22 사용자 "같은 노트를 연속으로 치는 부분에서 인식 문제"):
//       가장 가까운 노트를 맞히는 방식이라, 조금 늦게 누르면 다음 노트가 먼저 맞고 지금 노트는 놓침, 다음 누름은 무시됐다.
using System.Collections.Generic;
using BrambleSong.Logic;
using NUnit.Framework;

namespace BrambleSong.Tests
{
    public class BandRepeatNoteTests
    {
        /// <summary>같은 길에 gap초 간격으로 count개. 첫 노트는 1초.</summary>
        private static BandPlaySession Repeat(double gap, int count)
        {
            var chart = new List<BandChartNote>();
            int first = (int)System.Math.Round(1.0 / gap);
            for (int i = 0; i < count; i++) chart.Add(new BandChartNote { Step = first + i, Lane = 1 });
            return new BandPlaySession(chart, gap);
        }

        /// <summary>노트마다 한 번씩 눌렀으면 판정 폭 안에서 얼마나 치우쳐도 모두 맞는다.</summary>
        [TestCase(0.2, 0.11)]   // 새벽 질주 8분: 다음 노트가 더 가까울 만큼 늦음
        [TestCase(0.2, -0.11)]
        [TestCase(0.1, 0.06)]   // 새벽 질주 16분
        [TestCase(0.1, 0.09)]
        [TestCase(0.1, -0.06)]
        public void OnePressPerNoteHitsEveryNote(double gap, double late)
        {
            const int count = 8;
            var s = Repeat(gap, count);
            double start = System.Math.Round(1.0 / gap) * gap;
            for (int i = 0; i < count; i++)
            {
                double now = start + i * gap + late;
                s.Tick(now - 0.001);
                Assert.AreNotEqual(BandJudge.None, s.Press(1, now), "누른 키가 무시됨: " + i);
            }
            s.Tick(10);
            Assert.AreEqual(0, s.Miss);
            Assert.IsTrue(s.FullCombo);
        }

        /// <summary>한 번만 늦게 눌러도 그 노트가 맞고, 다음 노트는 제때 누르면 완벽이다.</summary>
        [Test]
        public void OneLatePressDoesNotStealNextNote()
        {
            var s = Repeat(0.2, 3);
            Assert.AreEqual(BandJudge.Perfect, s.Press(1, 1.0));
            Assert.AreEqual(BandJudge.Good, s.Press(1, 1.31));
            Assert.AreEqual(BandJudge.Perfect, s.Press(1, 1.4));
            s.Tick(10);
            Assert.AreEqual(0, s.Miss);
        }

        /// <summary>노트를 하나 건너뛰면 그 노트만 놓침이고 다음 것은 제대로 맞는다.</summary>
        [Test]
        public void SkippedNoteDoesNotBreakTheRest()
        {
            var s = Repeat(0.2, 4);
            s.Press(1, 1.0);
            s.Tick(1.39);
            Assert.AreEqual(BandJudge.Perfect, s.Press(1, 1.4));
            Assert.AreEqual(BandJudge.Perfect, s.Press(1, 1.6));
            s.Tick(10);
            Assert.AreEqual(1, s.Miss);
        }

        /// <summary>
        /// 어느 곡·난이도·키 수에서도 같은 길 노트가 한 손가락으로 못 따라갈 만큼 빠르게 줄지어 나오지 않는다.
        /// 예전엔 음이 같으면 같은 길에 0.1~0.2초 간격으로 15개까지 이어졌다(12-23 사용자 "한 노트만 연속으로 칠 때 인식이 잘 안 된다").
        /// </summary>
        [Test]
        public void FastNotesDoNotPileUpOnOneLane()
        {
            var members = new List<MonsterInstance>();
            foreach (var p in BandScoreBook.StemParts)
                foreach (var m in MonsterCatalog.All.Values)
                    if (BandRules.VoiceOf(m).Part == p) { members.Add(new MonsterInstance { SpeciesId = m.Id }); break; }
            var notes = new List<BandNote>();
            var chart = new List<BandChartNote>();
            foreach (var id in BandSongBook.Order)
                for (int d = 0; d < BandChart.DifficultyCount; d++)
                    foreach (int pick in new[] { 0, 4 })
                    {
                        var song = BandSongBook.Get(id);
                        BandConcertChart.Build(song, members, (BandDifficulty)d, pick, 0, song.StepSeconds, 0, -1, -1, notes, chart);
                        var last = new double[8];
                        var run = new int[8];
                        for (int i = 0; i < 8; i++) last[i] = -10;
                        foreach (var n in chart)
                        {
                            double at = n.Step * song.StepSeconds;
                            run[n.Lane] = at - last[n.Lane] < 0.25 ? run[n.Lane] + 1 : 1;
                            last[n.Lane] = at;
                            Assert.LessOrEqual(run[n.Lane], 4, id + " " + (BandDifficulty)d + " 키 " + pick + ": " + at.ToString("0.0") + "초, 길 " + n.Lane);
                        }
                    }
        }

        /// <summary>한 프레임에 떼고 다시 누르면 뗌이 먼저(새 홀드가 안 끊김), 눌렀다 바로 떼면 누름이 먼저(누른 채로 안 남음).</summary>
        [Test]
        public void ReleaseOrderFollowsWhetherKeyWasHeld()
        {
            const int key = 1 << 2;
            Assert.AreEqual(key, RhythmKeyMask.ReleaseBeforePress(key, key));
            Assert.AreEqual(0, RhythmKeyMask.ReleaseAfterPress(key, key));
            Assert.AreEqual(0, RhythmKeyMask.ReleaseBeforePress(key, 0));
            Assert.AreEqual(key, RhythmKeyMask.ReleaseAfterPress(key, 0));
        }
    }
}
