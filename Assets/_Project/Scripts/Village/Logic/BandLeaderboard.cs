// 역할: 공연 순위표 구조. 곡 × 난이도마다 점수 상위 몇 개를 남기는 창구(IBandLeaderboard)와, 저장 파일에 남기는 내 순위표(LocalBandLeaderboard).
// 붙이는 곳: 없음 (엔진 없는 규칙 코드). BandConcert가 공연이 끝나면 Submit을 부르고, 무대 창 기록 탭이 Top으로 읽는다.
// 왜: 출시 때 스팀 순위표를 붙일 자리다. 스팀 쪽은 같은 창구를 구현해 끼우기만 하면 되고(BandLeaderboardNames로 순위표 이름을 정함),
//     그 전까지는 내 기록 상위 5개를 보여 준다. 스팀이 안 될 때(오프라인)도 내 순위표는 그대로 남는다.
using System;
using System.Collections.Generic;

namespace BrambleSong.Logic
{
    /// <summary>순위표 한 줄.</summary>
    [Serializable]
    public sealed class BandBoardEntry
    {
        /// <summary>BandSongId 숫자.</summary>
        public int Song;
        /// <summary>BandDifficulty 숫자.</summary>
        public int Difficulty;
        public int Score;
        /// <summary>BandRank 숫자.</summary>
        public int Rank;
        public bool FullCombo;
        /// <summary>BandModifier 비트(어떤 도전을 켜고 냈는지).</summary>
        public int Modifiers;
        /// <summary>게임 안 날짜(Day).</summary>
        public int Day;
        /// <summary>이름(스팀이면 친구 이름). 내 순위표는 비워 둔다.</summary>
        public string Name;
        /// <summary>짧은 버전으로 낸 점수면 true. 덧붙임 칸.</summary>
        public bool Short;
    }

    /// <summary>순위표 창구. 내 순위표와 (출시 때) 스팀 순위표가 같은 모양을 쓴다.</summary>
    public interface IBandLeaderboard
    {
        /// <summary>온라인 순위표면 true(이름 칸을 보여 준다).</summary>
        bool Online { get; }
        /// <summary>끝난 공연 결과를 올린다. 실패한 판·연습은 부르는 쪽이 거른다.</summary>
        void Submit(SaveData save, BandResult result);
        /// <summary>곡 × 난이도 × 길이(짧게·전체) 상위 count개를 점수 순으로 result에 채운다(다시 쓰는 목록).</summary>
        void Top(SaveData save, BandSongId song, BandDifficulty difficulty, int count, List<BandBoardEntry> result, bool shortSong = false);
    }

    /// <summary>스팀 순위표 이름. 스팀 파트너 사이트에 같은 이름으로 순위표를 만든다(곡·난이도마다, 주간 의뢰는 주마다).</summary>
    public static class BandLeaderboardNames
    {
        private static readonly string[] SongKeys = { "village", "wind", "plenty", "moon", "echo" };
        private static readonly string[] DifficultyKeys = { "easy", "normal", "hard", "master" };

        public static string For(BandSongId song, BandDifficulty difficulty)
        {
            int s = (int)song, d = (int)difficulty;
            string sk = s >= 0 && s < SongKeys.Length ? SongKeys[s] : "song" + s;
            string dk = d >= 0 && d < DifficultyKeys.Length ? DifficultyKeys[d] : "d" + d;
            return "band_" + sk + "_" + dk;
        }

        public static string Weekly(int week)
        {
            return "band_weekly_" + week;
        }
    }

    /// <summary>저장 파일(SaveData.BandBoard)에 남기는 내 순위표. 곡 × 난이도마다 상위 Keep개.</summary>
    public sealed class LocalBandLeaderboard : IBandLeaderboard
    {
        public const int Keep = 5;

        public bool Online { get { return false; } }

        public void Submit(SaveData save, BandResult result)
        {
            if (result.Failed) return;
            var list = save.BandBoard;
            int count = 0, worst = -1;
            for (int i = 0; i < list.Count; i++)
            {
                var e = list[i];
                if (e.Song != (int)result.Song || e.Difficulty != (int)result.Difficulty || e.Short != result.Short) continue;
                count++;
                if (worst < 0 || e.Score < list[worst].Score) worst = i;
            }
            if (count >= Keep)
            {
                if (result.Score <= list[worst].Score) return; // 상위 5개에 못 든다
                list.RemoveAt(worst);
            }
            list.Add(new BandBoardEntry
            {
                Song = (int)result.Song, Difficulty = (int)result.Difficulty, Score = result.Score, Rank = (int)result.Rank,
                FullCombo = result.FullCombo, Modifiers = result.Modifiers, Day = save.Day, Short = result.Short,
            });
        }

        public void Top(SaveData save, BandSongId song, BandDifficulty difficulty, int count, List<BandBoardEntry> result, bool shortSong = false)
        {
            result.Clear();
            foreach (var e in save.BandBoard)
                if (e.Song == (int)song && e.Difficulty == (int)difficulty && e.Short == shortSong) result.Add(e);
            // 점수 높은 순, 같으면 먼저 낸 순(날짜 이른 순). 많아야 5개라 단순 삽입 정렬.
            for (int i = 1; i < result.Count; i++)
            {
                var cur = result[i];
                int j = i - 1;
                while (j >= 0 && (result[j].Score < cur.Score || (result[j].Score == cur.Score && result[j].Day > cur.Day)))
                {
                    result[j + 1] = result[j];
                    j--;
                }
                result[j + 1] = cur;
            }
            if (result.Count > count) result.RemoveRange(count, result.Count - count);
        }
    }
}
