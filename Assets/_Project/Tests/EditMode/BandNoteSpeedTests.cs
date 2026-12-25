// 역할: 노트 내려오는 속도(BandNoteSpeed)가 노래 빠르기·악보를 건드리지 않고, 어느 속도에서도 카운트 중에 노트가 안 보이는지 검사한다.
// 붙이는 곳: 없음 (EditMode 테스트).
// 왜: 사용자 결정 — 노래의 빠르기는 바꾸면 안 되고, 빠르기 조절은 노트가 내려오는 속도다. 예전에는 노래를 느리게·빠르게 바꿨다.
using System.Collections.Generic;
using BrambleSong.Logic;
using NUnit.Framework;

namespace BrambleSong.Tests
{
    public class BandNoteSpeedTests
    {
        private static List<MonsterInstance> OnePerPart()
        {
            var members = new List<MonsterInstance>();
            foreach (var part in BandScoreBook.StemParts)
                foreach (var spec in MonsterCatalog.All.Values)
                    if (BandRules.VoiceOf(spec).Part == part) { members.Add(new MonsterInstance { SpeciesId = spec.Id }); break; }
            return members;
        }

        [Test]
        public void FasterMeansShorterFall()
        {
            Assert.AreEqual(BandCountIn.ApproachSeconds, BandNoteSpeed.ApproachSeconds(BandNoteSpeed.Normal), 1e-9);
            Assert.AreEqual(BandCountIn.ApproachSeconds / 3, BandNoteSpeed.ApproachSeconds(300), 1e-9);
            for (int i = 1; i < BandNoteSpeed.Steps.Length; i++)
                Assert.Less(BandNoteSpeed.ApproachSeconds(BandNoteSpeed.Steps[i]), BandNoteSpeed.ApproachSeconds(BandNoteSpeed.Steps[i - 1]));
        }

        [Test]
        public void StepsStopAtTheEndsAndUnknownIsNormal()
        {
            int first = BandNoteSpeed.Steps[0], last = BandNoteSpeed.Steps[BandNoteSpeed.Steps.Length - 1];
            Assert.AreEqual(first, BandNoteSpeed.Next(first, -1));
            Assert.AreEqual(last, BandNoteSpeed.Next(last, 1));
            Assert.AreEqual(115, BandNoteSpeed.Next(100, 1));
            Assert.AreEqual(BandNoteSpeed.Normal, BandNoteSpeed.Clamp(0));
            Assert.AreEqual(BandNoteSpeed.Normal, new SaveData().BandNoteSpeed);
        }

        /// <summary>모든 곡 × 모든 속도: 카운트(4·3·2·1) 중에 노트가 안 보이고, 보통보다 빠른 속도는 악보가 보통과 똑같다.</summary>
        [Test]
        public void EverySpeedKeepsCountInClearAndTheSameChart()
        {
            var members = OnePerPart();
            var notes = new List<BandNote>();
            var normal = new List<BandChartNote>();
            var chart = new List<BandChartNote>();
            foreach (var id in BandSongBook.Order)
            {
                var song = BandSongBook.Get(id);
                double stepSec = song.StepSeconds;
                BandConcertChart.Build(song, members, BandDifficulty.Master, 0, 0, stepSec, 0,
                    BandNoteSpeed.ApproachSeconds(BandNoteSpeed.Normal), -1, -1, notes, normal);
                foreach (int speed in BandNoteSpeed.Steps)
                {
                    double approach = BandNoteSpeed.ApproachSeconds(speed);
                    BandConcertChart.Build(song, members, BandDifficulty.Master, 0, 0, stepSec, 0, approach, -1, -1, notes, chart);
                    Assert.Greater(chart.Count, 0, id + " " + speed);
                    if (speed >= BandNoteSpeed.Normal)
                    {
                        Assert.AreEqual(normal.Count, chart.Count, id + " " + speed + ": 속도를 올리면 노트 수가 달라진다");
                        for (int i = 0; i < chart.Count; i++)
                        {
                            Assert.AreEqual(normal[i].Step, chart[i].Step, id + " " + speed);
                            Assert.AreEqual(normal[i].Lane, chart[i].Lane, id + " " + speed);
                        }
                    }
                    // 노트는 칸 순서라 첫 노트가 카운트가 끝나는 순간에도 안 보이면 나머지도 안 보인다.
                    Assert.IsFalse(BandCountIn.IsOnScreen(chart[0].Step * stepSec, -0.001, approach), id + " " + speed + ": 카운트 중 노트가 보인다");
                }
            }
        }

        /// <summary>옛 저장: 노래 빠르기 단계마다 나뉜 기록을 한 기록으로 모으고(가장 좋은 값), 없앤 도전 "빠르게"를 끈다.</summary>
        [Test]
        public void OldTempoRecordsAndFastModAreMigrated()
        {
            var s = new SaveData { BandModifierPick = (int)(BandModifier.Fast | BandModifier.Mirror) };
            int song = (int)BandSongId.Festival;
            s.BandRecords.Add(new BandRecord { Song = song, BestScore = 500000, BestRank = (int)BandRank.B, BestCombo = 80, Plays = 2, FullCombo = true });
            s.BandRecords.Add(new BandRecord { Song = song, Tempo = 2, BestScore = 900000, BestRank = (int)BandRank.S, BestCombo = 60, Plays = 3 });
            s.BandRecords.Add(new BandRecord { Song = song, Difficulty = 1, Tempo = 7, BestScore = 700000, BestRank = (int)BandRank.A, Plays = 1 });
            s.BandWeekly = new BandWeeklyData { Week = 0, Condition = (int)BandWeeklyCondition.WithModifier, Param = (int)BandModifier.Fast };
            Assert.IsTrue(SaveMigrator.Migrate(s));
            Assert.IsTrue(SaveMigrator.Migrate(s), "두 번 옮겨도 같다");
            Assert.AreEqual(2, s.BandRecords.Count);
            var easy = BandRecords.Find(s, BandSongId.Festival, BandDifficulty.Easy);
            Assert.AreEqual(900000, easy.BestScore);
            Assert.AreEqual((int)BandRank.S, easy.BestRank);
            Assert.AreEqual(80, easy.BestCombo);
            Assert.AreEqual(5, easy.Plays);
            Assert.IsTrue(easy.FullCombo);
            Assert.AreEqual(700000, BandRecords.Find(s, BandSongId.Festival, BandDifficulty.Normal).BestScore);
            Assert.AreEqual((int)BandModifier.Mirror, s.BandModifierPick);
            CollectionAssert.Contains(BandModifiers.All, (BandModifier)s.BandWeekly.Param, "이번 주 의뢰가 없앤 도전을 요구하면 깰 수 없다");
        }
    }
}
