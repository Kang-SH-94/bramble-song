// 역할: 공연곡 짧은 버전(BandShortSongs)의 끝 자리·노트·기록이 규칙대로인지 자동 테스트.
using System.Collections.Generic;
using System.IO;
using BrambleSong.Logic;
using NUnit.Framework;

namespace BrambleSong.Tests
{
    public class BandShortSongsTests
    {
        private static IEnumerable<BandSongId> Playable()
        {
            foreach (var id in BandSongBook.Order)
                if (id != BandSongId.StormChase) yield return id;
            yield return BandSongId.StormChaseKorean;
            yield return BandSongId.StormChaseJapanese;
            yield return BandSongId.StormChaseChinese;
            yield return BandSongId.StormChaseEnglish;
        }

        private static void Charts(BandSongId id, BandDifficulty d, List<BandChartNote> full, List<BandChartNote> cut, double end)
        {
            var song = BandSongBook.Get(id);
            var members = new List<MonsterInstance>();
            BandPractice.StandIns(members);
            var notes = new List<BandNote>();
            double start = BandSwing.Map(0, BandScoreBook.Get(id)) * song.StepSeconds;
            BandConcertChart.Build(song, members, d, 4, 0, song.StepSeconds, start, BandCountIn.ApproachSeconds, -1, -1, notes, full);
            BandConcertChart.BuildShort(song, members, d, 4, 0, start, BandCountIn.ApproachSeconds, end, notes, cut);
        }

        [Test]
        public void EveryLongRecordingHasAShortVersion()
        {
            foreach (var id in Playable())
            {
                double whole = BandShortSongs.SecondsOf(id, false);
                BandShortCut cut;
                if (!BandShortSongs.Find(id, out cut))
                {
                    Assert.Less(whole, 100, id + ": 긴 곡인데 짧은 버전이 없다. BandShortSongs 표에 넣는다");
                    continue;
                }
                Assert.That(cut.Length, Is.InRange(45, 105), id + ": 짧은 버전의 길이");
                Assert.Less(cut.Length, whole * 0.6, id + ": 전체 곡과 길이가 비슷하다");
            }
        }

        [Test]
        public void ShortVersionEndsBetweenLyricLines()
        {
            var songs = SongLyrics.ParseAll(File.ReadAllText(LyricFile()));
            int seen = 0;
            foreach (var id in Playable())
            {
                BandShortCut cut;
                SongLyrics lyrics;
                if (!BandShortSongs.Find(id, out cut) || !songs.TryGetValue(BandScoreBook.Get(id).Id, out lyrics)) continue;
                seen++;
                for (int i = 0; i < lyrics.Count; i++)
                {
                    double from = lyrics.Start(i), to = lyrics.End(i);
                    Assert.IsFalse(from < cut.EndSeconds && to > cut.Length - 0.3, id + ": 부르는 중에 끊긴다 " + from);
                    Assert.IsFalse(from >= cut.EndSeconds && from < cut.Length, id + ": 잦아드는 동안 다음 절이 시작된다 " + from);
                }
            }
            Assert.GreaterOrEqual(seen, 13);
        }

        // 가사표에 없는 소리(이끄는 음, 숨소리)가 시작되는 시각. 짧은 곡 끝에 다음 부분이 살짝 들린다는 지적에서 녹음을 재어 적었다.
        [TestCase(BandSongId.Festival, 63.6)]
        [TestCase(BandSongId.LouderStars, 91.9)]
        [TestCase(BandSongId.FluteMedley, 49.5)]
        public void ShortVersionIsSilentBeforeTheNextPhraseLeadsIn(BandSongId id, double nextPhrase)
        {
            BandShortCut cut;
            Assert.IsTrue(BandShortSongs.Find(id, out cut));
            Assert.LessOrEqual(cut.Length, nextPhrase, id + ": 다음 부분으로 이끄는 소리가 들린다");
        }

        [Test]
        public void ShortVersionPlaysTheSameNotesUpToTheEnd([Values] BandDifficulty d)
        {
            var full = new List<BandChartNote>();
            var cut = new List<BandChartNote>();
            foreach (var id in Playable())
            {
                BandShortCut end;
                if (!BandShortSongs.Find(id, out end)) continue;
                double step = BandSongBook.Get(id).StepSeconds;
                Charts(id, d, full, cut, end.EndSeconds);
                Assert.Greater(cut.Count, 20, id + ": 칠 노트가 너무 적다");
                for (int i = 0; i < cut.Count; i++)
                {
                    Assert.AreEqual(full[i].Step, cut[i].Step, 1e-9, id + " " + i);
                    Assert.AreEqual(full[i].Lane, cut[i].Lane, id + " " + i);
                    Assert.LessOrEqual((cut[i].Step + cut[i].HoldSteps) * step, end.EndSeconds + 1e-6, id + ": 소리가 끝난 뒤까지 누른다");
                }
                Assert.GreaterOrEqual(full[cut.Count].Step * step, end.EndSeconds - 1e-6, id + ": 끝나기 전의 노트가 빠졌다");
            }
        }

        [Test]
        public void ShortAndFullRecordsStaySeparate()
        {
            var save = new SaveData();
            var song = BandSongId.DawnRush;
            BandRecords.Submit(save, new BandResult { Song = song, Difficulty = BandDifficulty.Easy, Score = 700000, Rank = BandRank.A });
            BandRecords.Submit(save, new BandResult { Song = song, Difficulty = BandDifficulty.Easy, Score = 950000, Rank = BandRank.SS, FullCombo = true, Short = true });
            Assert.AreEqual(700000, BandRecords.Find(save, song, BandDifficulty.Easy).BestScore, "짧게 친 점수가 전체 곡 기록을 덮으면 안 된다");
            Assert.IsFalse(BandRecords.Find(save, song, BandDifficulty.Easy).FullCombo);
            Assert.AreEqual(950000, BandRecords.Find(save, song, BandDifficulty.Easy, true).BestScore);
            Assert.AreEqual(950000, BandRecords.FindBest(save, song, BandDifficulty.Easy).BestScore);
            Assert.AreEqual(1, BandRecords.ClearedDifficulties(save, song), "두 길이로 깨도 난이도 하나다");

            var board = new LocalBandLeaderboard();
            board.Submit(save, new BandResult { Song = song, Difficulty = BandDifficulty.Easy, Score = 700000 });
            board.Submit(save, new BandResult { Song = song, Difficulty = BandDifficulty.Easy, Score = 950000, Short = true });
            var top = new List<BandBoardEntry>();
            board.Top(save, song, BandDifficulty.Easy, 5, top);
            Assert.AreEqual(1, top.Count);
            Assert.AreEqual(700000, top[0].Score);
            board.Top(save, song, BandDifficulty.Easy, 5, top, true);
            Assert.AreEqual(950000, top[0].Score);
        }

        /// <summary>모든 노트를 제때 치고 긴 노트를 끝까지 누른 판.</summary>
        private static BandPlaySession PlayPerfectly(List<BandChartNote> chart, double stepSeconds)
        {
            var session = new BandPlaySession(chart, stepSeconds);
            var keys = new List<KeyValuePair<double, int>>(); // 시각, 길(떼기는 -1 - 길)
            foreach (var n in chart)
            {
                keys.Add(new KeyValuePair<double, int>(session.TimeOf(n), n.Lane));
                keys.Add(new KeyValuePair<double, int>(session.EndTimeOf(n), -1 - n.Lane));
            }
            // 같은 시각이면 떼기(음수)를 먼저: 게임도 뗌 먼저, 누름 다음으로 읽는다
            keys.Sort((x, y) => x.Key != y.Key ? x.Key.CompareTo(y.Key) : x.Value.CompareTo(y.Value));
            foreach (var k in keys)
            {
                session.Tick(k.Key);
                if (k.Value >= 0) session.Press(k.Value, k.Key);
                else session.Release(-1 - k.Value, k.Key);
            }
            session.Tick(keys[keys.Count - 1].Key + 5);
            return session;
        }

        // 사용자 결정(12-26): 짧게 쳐도 보상은 전체와 같다. 보상 셈은 모두 점수·등급(비율)에서 나오므로,
        // 노트 수가 적어도 똑같이 잘 치면 점수와 등급이 같고 멜·경험치·노래 기운·주간 의뢰도 같아야 한다.
        [Test]
        public void ShortVersionPaysTheSameAsTheFullSong()
        {
            var full = new List<BandChartNote>();
            var cut = new List<BandChartNote>();
            foreach (var id in Playable())
            {
                BandShortCut end;
                if (!BandShortSongs.Find(id, out end)) continue;
                double step = BandSongBook.Get(id).StepSeconds;
                Charts(id, BandDifficulty.Normal, full, cut, end.EndSeconds);
                var whole = PlayPerfectly(full, step);
                var part = PlayPerfectly(cut, step);
                Assert.AreEqual(BandPlaySession.MaxScore, part.Score, id + ": 짧은 곡도 다 맞히면 만점이다");
                Assert.AreEqual(whole.Score, part.Score, id.ToString());
                Assert.AreEqual(whole.Rank, part.Rank, id.ToString());
                Assert.IsTrue(part.AllPerfect, id.ToString());
            }

            foreach (BandWeeklyCondition c in System.Enum.GetValues(typeof(BandWeeklyCondition)))
            {
                var weekly = new BandWeeklyData { Song = (int)BandSongId.DawnRush, Difficulty = (int)BandDifficulty.Normal, Condition = (int)c, Param = c == BandWeeklyCondition.RankAtLeast ? (int)BandRank.S : (int)BandModifier.Hidden };
                var result = new BandResult { Song = BandSongId.DawnRush, Difficulty = BandDifficulty.Normal, Score = 1000000, Rank = BandRank.SSS, FullCombo = true, Modifiers = (int)BandModifier.Hidden };
                bool byFull = BandWeeklyRules.Satisfies(weekly, result, new List<MonsterInstance>(), new List<BandCombo>());
                result.Short = true;
                Assert.AreEqual(byFull, BandWeeklyRules.Satisfies(weekly, result, new List<MonsterInstance>(), new List<BandCombo>()), "주간 의뢰는 길이를 가리지 않는다: " + c);
            }
        }

        [Test]
        public void PickedLengthOnlyMattersForSongsWithAShortVersion()
        {
            var save = new SaveData();
            Assert.IsFalse(BandShortSongs.Picked(save, BandSongId.DawnRush), "처음에는 전체");
            save.BandShortPick = true;
            Assert.AreEqual(BandShortSongs.Enabled, BandShortSongs.Picked(save, BandSongId.DawnRush), "켜져 있으면 짧게, 꺼져 있으면 늘 전체");
            Assert.IsFalse(BandShortSongs.Picked(save, BandSongId.Village));
        }

        private static string LyricFile()
        {
            for (var dir = new DirectoryInfo(TestContext.CurrentContext.TestDirectory); dir != null; dir = dir.Parent)
            {
                string path = Path.Combine(dir.FullName, "Assets", "_Project", "Localization", "Resources", "SongLyrics.txt");
                if (File.Exists(path)) return path;
            }
            throw new FileNotFoundException("SongLyrics.txt");
        }
    }
}
