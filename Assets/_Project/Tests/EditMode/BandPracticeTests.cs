// 역할: 공연 연습실 규칙 테스트(구간 밖 노트 거르기, 준비 박 자리, 라비 없이 연습하기). 구간 고르기는 BandPracticeRangeTests.
using System.Collections.Generic;
using BrambleSong.Logic;
using NUnit.Framework;

namespace BrambleSong.Tests
{
    public class BandPracticeTests
    {
        private static readonly double[] Froms = { 0, 0.4, 1.7, 5.3, 12.9, 31.1 };

        [Test]
        public void NoPickedNoteIsLostAndNoneShowsDuringCountIn()
        {
            // 0.1초 단위로 아무 데나 골라도: 준비 박 동안 노트가 안 보이고, 고른 부분의 노트가 하나도 빠지지 않는다(곡 첫머리만 예외: 앞에 들려줄 노래가 없다).
            var members = StandIns();
            var notes = new List<BandNote>();
            var chart = new List<BandChartNote>();
            var full = new List<BandChartNote>();
            foreach (var id in BandSongBook.Order)
            {
                var song = BandSongBook.Get(id);
                var score = BandScoreBook.Get(id);
                double stepSec = song.StepSeconds, length = BandPracticeRange.SecondsOf(song);
                // 같은 곡에서 준비 박 때문에 빼는 일 없이 모두 뽑은 악보(시작을 아주 앞으로 둔다)
                BandConcertChart.BuildPractice(song, members, BandDifficulty.Hard, 4, 0, -100, 2, 0, length, notes, full);
                foreach (double approach in new[] { BandNoteSpeed.ApproachSeconds(85), BandNoteSpeed.ApproachSeconds(300) })
                    foreach (double from in Froms)
                    {
                        double to = System.Math.Min(length, from + 8);
                        if (to - from < 3) continue;
                        var start = BandPractice.StartFor(song, score, from, approach);
                        BandConcertChart.BuildPractice(song, members, BandDifficulty.Hard, 4, 0, start.Seconds, approach, from, to, notes, chart);
                        double firstVisible = double.MaxValue;
                        foreach (var n in chart)
                        {
                            Assert.That(n.Step * stepSec, Is.InRange(from - 1e-6, to), id + " " + from);
                            Assert.LessOrEqual((n.Step + n.HoldSteps) * stepSec, to + 1e-6, id + ": 긴 노트가 고른 끝을 넘는다");
                            firstVisible = System.Math.Min(firstVisible, n.Step * stepSec - approach);
                        }
                        Assert.GreaterOrEqual(firstVisible, start.Seconds - 1e-6, id + " " + from + ": 준비 박을 세는 동안 노트가 보인다");
                        double first = BandPractice.BeatTime(song, score, 0);
                        if (from < first + System.Math.Max(2, approach)) continue; // 곡 첫머리
                        int want = 0;
                        foreach (var n in full) if (n.Step * stepSec >= from - 1e-9 && n.Step * stepSec < to - 1e-9) want++;
                        Assert.AreEqual(want, chart.Count, id + " " + from + ": 고른 부분의 노트가 빠졌다");
                    }
            }
        }

        [Test]
        public void CountInEndsOnABeatOfTheSong()
        {
            // 준비 박이 노래의 박 머리에서 끝나고, 한 박 길이도 그 자리의 빠르기와 같다(빠르기가 흔들리는 "부치지 못한 편지" 포함).
            bool sawTempoMap = false;
            foreach (var id in BandSongBook.Order)
            {
                var song = BandSongBook.Get(id);
                var score = BandScoreBook.Get(id);
                sawTempoMap |= score != null && score.Tempo != null;
                foreach (double from in Froms)
                {
                    if (from > BandPracticeRange.SecondsOf(song) - 3) continue; // 짧은 곡에는 없는 자리
                    var start = BandPractice.StartFor(song, score, from, 2);
                    long beat = 0;
                    while (BandPractice.BeatTime(song, score, beat) < start.Seconds - 1e-6) beat++;
                    Assert.AreEqual(BandPractice.BeatTime(song, score, beat), start.Seconds, 1e-6, id + " " + from);
                    Assert.AreEqual(BandPractice.BeatTime(song, score, beat + 1) - start.Seconds, start.BeatSeconds, 1e-6, id + " " + from);
                    if (beat == 0) { Assert.AreEqual(0, start.SoundFrom); continue; }
                    Assert.AreEqual(start.Seconds, start.SoundFrom, 1e-9, "노래도 준비 박이 끝나는 자리부터");
                    Assert.LessOrEqual(start.Seconds, from - 2 + 1e-6);
                    Assert.Greater(start.Seconds + start.BeatSeconds, from - 2 - 1e-6, id + ": 필요한 것보다 한 박 넘게 앞에서 시작한다");
                }
            }
            Assert.IsTrue(sawTempoMap, "빠르기가 흔들리는 곡도 봤다");
        }

        [Test]
        public void PracticeNeedsNoLabiButStillNeedsTheStageAndTheSong()
        {
            // 버그: "무대에 라비를 세워요" 때문에 라비 없이는 연습을 시작할 수 없었다.
            var save = new SaveData();
            Assert.AreEqual(ConcertResult.NoStage, BandRules.CanPractice(save, BandSongId.Festival));
            save.SetLevel(BuildingId.Stage, 1);
            Assert.AreEqual(ConcertResult.NoMembers, BandRules.CanPlay(save, BandSongId.Festival), "공연은 그대로 라비가 있어야 한다");
            Assert.AreEqual(ConcertResult.Played, BandRules.CanPractice(save, BandSongId.Festival));
            foreach (var id in BandSongBook.Order)
                if (!BandSongBook.IsUnlocked(save, id)) { Assert.AreEqual(ConcertResult.SongLocked, BandRules.CanPractice(save, id)); return; }
        }

        [Test]
        public void StandInsCoverEveryPart()
        {
            var parts = new HashSet<BandPart>();
            foreach (var m in StandIns()) parts.Add(BandRules.VoiceOf(MonsterCatalog.Get(m.SpeciesId)).Part);
            Assert.AreEqual(BandRules.PartCount, parts.Count);
        }

        [Test]
        public void HoldPastTheEndIsCutOrBecomesATap()
        {
            var chart = new List<BandChartNote>
            {
                new BandChartNote { Step = 0, HoldSteps = 4 }, new BandChartNote { Step = 6, HoldSteps = 8 }, new BandChartNote { Step = 9.5, HoldSteps = 8 },
            };
            BandPractice.CutHolds(chart, 10, 0.25);
            Assert.AreEqual(4, chart[0].HoldSteps);
            Assert.AreEqual(4, chart[1].HoldSteps, 1e-9, "끝에 맞춰 줄인다");
            Assert.AreEqual(0, chart[2].HoldSteps, "너무 짧아지면 한 번 누르기");
        }

        private static List<MonsterInstance> StandIns()
        {
            var list = new List<MonsterInstance>();
            BandPractice.StandIns(list);
            return list;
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
    }
}
