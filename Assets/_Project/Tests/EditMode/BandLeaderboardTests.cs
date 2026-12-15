// 역할: 공연 순위표 구조 테스트(내 순위표 상위 5개 유지, 점수 순, 실패 판 제외, 스팀 순위표 이름).
using System.Collections.Generic;
using BrambleSong.Logic;
using NUnit.Framework;

namespace BrambleSong.Tests
{
    public class BandLeaderboardTests
    {
        private static BandResult Run(int score, BandDifficulty d = BandDifficulty.Hard, bool failed = false)
        {
            return new BandResult { Song = BandSongId.Wind, Difficulty = d, Score = score, Rank = BandRank.A, Failed = failed };
        }

        [Test]
        public void KeepsTopFivePerSongAndDifficulty()
        {
            var save = new SaveData { Day = 4 };
            var board = new LocalBandLeaderboard();
            int[] scores = { 500000, 910000, 700000, 990000, 300000, 820000, 100000 };
            foreach (var sc in scores) board.Submit(save, Run(sc));
            board.Submit(save, Run(999999, BandDifficulty.Easy));
            board.Submit(save, Run(999999, failed: true));
            var top = new List<BandBoardEntry>();
            board.Top(save, BandSongId.Wind, BandDifficulty.Hard, 5, top);
            Assert.AreEqual(5, top.Count);
            int[] want = { 990000, 910000, 820000, 700000, 500000 };
            for (int i = 0; i < 5; i++) Assert.AreEqual(want[i], top[i].Score, "점수 높은 순");
            Assert.AreEqual(6, save.BandBoard.Count, "어려움 5개 + 쉬움 1개, 실패 판은 없다");
            board.Top(save, BandSongId.Wind, BandDifficulty.Hard, 3, top);
            Assert.AreEqual(3, top.Count);
        }

        [Test]
        public void TiesKeepTheEarlierRunFirst()
        {
            var save = new SaveData { Day = 2 };
            var board = new LocalBandLeaderboard();
            board.Submit(save, Run(800000));
            save.Day = 5;
            board.Submit(save, Run(800000));
            var top = new List<BandBoardEntry>();
            board.Top(save, BandSongId.Wind, BandDifficulty.Hard, 5, top);
            Assert.AreEqual(2, top[0].Day);
        }

        [Test]
        public void SteamBoardNamesAreStable()
        {
            // 스팀 파트너 사이트에 만든 순위표 이름과 맞아야 하므로 바뀌면 안 된다.
            Assert.AreEqual("band_village_easy", BandLeaderboardNames.For(BandSongId.Village, BandDifficulty.Easy));
            Assert.AreEqual("band_echo_master", BandLeaderboardNames.For(BandSongId.Echo, BandDifficulty.Master));
            Assert.AreEqual("band_weekly_12", BandLeaderboardNames.Weekly(12));
        }
    }
}
