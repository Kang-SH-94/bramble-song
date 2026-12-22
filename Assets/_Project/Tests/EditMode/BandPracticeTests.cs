// 역할: 공연 연습실 규칙 테스트(구간 맞추기, 구간 밖 노트 거르기, 빠르기).
using System.Collections.Generic;
using BrambleSong.Logic;
using NUnit.Framework;

namespace BrambleSong.Tests
{
    public class BandPracticeTests
    {
        [Test]
        public void RangeIsClampedInsideTheSong()
        {
            var song = ShortSong(); // 마을 노래가 긴 완성곡이 되어(12-22) 짧은 곡은 테스트가 직접 만든다
            int bars = BandPractice.BarCount(song);
            Assert.AreEqual(9, bars, "8마디 + 끝 맺음 마디");
            int from = 0, to = 99;
            BandPractice.ClampRange(song, ref from, ref to);
            Assert.AreEqual(1, from);
            Assert.AreEqual(bars, to);
            from = 6; to = 3;
            BandPractice.ClampRange(song, ref from, ref to);
            Assert.AreEqual(6, from);
            Assert.AreEqual(6, to, "끝은 시작보다 앞일 수 없다");
            Assert.AreEqual(40, BandPractice.FirstStep(6));
            Assert.AreEqual(48, BandPractice.EndStep(6));
        }

        [Test]
        public void PickBarSelectsOneThenSpansToTheSecond()
        {
            // 연습 탭 칸 한 줄: 한 칸 누르면 그 칸만, 다른 칸을 또 누르면 그 사이 전부, 그 뒤 누르면 다시 한 칸.
            int from = 1, to = 9;
            BandPractice.PickBar(5, ref from, ref to);
            Assert.AreEqual(5, from); Assert.AreEqual(5, to);
            BandPractice.PickBar(3, ref from, ref to);
            Assert.AreEqual(3, from); Assert.AreEqual(5, to, "뒤에서 앞으로 눌러도 구간이 뒤집히지 않는다");
            BandPractice.PickBar(7, ref from, ref to);
            Assert.AreEqual(7, from); Assert.AreEqual(7, to);
            BandPractice.PickBar(7, ref from, ref to);
            Assert.AreEqual(7, from); Assert.AreEqual(7, to, "같은 칸을 다시 누르면 그대로 한 칸");
            BandPractice.PickBar(9, ref from, ref to);
            Assert.AreEqual(7, from); Assert.AreEqual(9, to);
        }

        private static BandSong ShortSong()
        {
            return new BandSong { Id = BandSongId.Village, Bpm = 100, RootMidi = 72, BarChords = new int[8], Melody = new int[8 * BandSongBook.StepsPerBar] };
        }

        [Test]
        public void EveryPartOfLongSongsCanBePicked()
        {
            // 버그: 칸이 16마디까지만 나와 긴 완성곡의 뒷부분을 연습할 수 없었다.
            foreach (var id in BandSongBook.Order)
            {
                var song = BandSongBook.Get(id);
                int cells = BandPractice.CellCount(song);
                Assert.LessOrEqual(cells, 20, id + ": 무대 창 한 줄에 들어가는 칸 수(StagePanel.MaxCells)");
                int from = 1, to = BandPractice.BarCount(song), covered = 0;
                for (int c = 1; c <= cells; c++)
                {
                    from = 1; to = BandPractice.BarCount(song); // 전체에서 한 칸을 누르면 그 칸만
                    BandPractice.PickCell(song, c, ref from, ref to);
                    Assert.AreEqual(covered + 1, from, id + " 칸 " + c);
                    covered = to;
                    int f = from, t = to;
                    BandPractice.ClampRange(song, ref f, ref t);
                    Assert.AreEqual(from, f); Assert.AreEqual(to, t);
                }
                Assert.AreEqual(BandPractice.BarCount(song), covered, id + ": 끝 마디까지 고를 수 있다");
            }
        }

        [Test]
        public void TrimKeepsOnlyNotesInRange()
        {
            var chart = new List<BandChartNote>();
            for (int step = 0; step < 72; step += 4) chart.Add(new BandChartNote { Step = step, Lane = step % 4 });
            BandPractice.Trim(chart, BandPractice.FirstStep(3), BandPractice.EndStep(4));
            Assert.AreEqual(4, chart.Count);
            foreach (var n in chart) Assert.That(n.Step, Is.InRange(16, 31));
        }

        [Test]
        public void RealChartTrimmedStillHasNotes()
        {
            var song = BandSongBook.Get(BandSongId.Village);
            var members = new List<MonsterInstance> { new MonsterInstance { Id = 1, SpeciesId = "mole" }, new MonsterInstance { Id = 2, SpeciesId = "mouse" } };
            var arranged = new List<BandNote>();
            BandArranger.Arrange(song, members, arranged);
            var chart = new List<BandChartNote>();
            BandChart.Build(song, arranged, members, BandDifficulty.Hard, chart);
            int all = chart.Count;
            BandPractice.Trim(chart, BandPractice.FirstStep(2), BandPractice.EndStep(3));
            Assert.Greater(chart.Count, 0);
            Assert.Less(chart.Count, all);
        }

        [Test]
        public void SpeedsAreSlowerOrEqual()
        {
            Assert.AreEqual(0.5, BandPractice.Speed(0), 1e-9);
            Assert.AreEqual(1.0, BandPractice.Speed(BandPractice.DefaultSpeedIndex), 1e-9);
            Assert.AreEqual(1.0, BandPractice.Speed(-1), 1e-9, "범위 밖은 보통 빠르기");
            Assert.AreEqual(1.0, BandPractice.Speed(99), 1e-9);
        }
    }
}
