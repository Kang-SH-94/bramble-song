// 역할: 공연 기록(곡 × 난이도마다 최고 점수·랭크·풀콤보·올 퍼펙트·횟수)과 공연 보상 배율(랭크·난이도).
// 붙이는 곳: 없음 (엔진 없는 규칙 코드). 공연이 끝나면 BandConcert가 Submit을 부르고, 무대 창이 기록을 보여 준다.
// 기록은 날마다 몇 번이고 다시 도전할 수 있다(점수 경쟁). 멜 보상은 하루 한 번(BandRules.Perform)만.
using System;
using System.Collections.Generic;

namespace BrambleSong.Logic
{
    [Serializable]
    public sealed class BandRecord
    {
        /// <summary>BandSongId 숫자.</summary>
        public int Song;
        /// <summary>BandDifficulty 숫자.</summary>
        public int Difficulty;
        public int BestScore;
        /// <summary>BandRank 숫자.</summary>
        public int BestRank;
        public bool FullCombo;
        public bool AllPerfect;
        public int BestCombo;
        public int Plays;
        /// <summary>옛 저장 읽기용: 노래 빠르기 단계마다 기록을 나누던 때의 단계. MergeOldTempos가 0으로 모은다. 새로 쓰지 않는다.</summary>
        public int Tempo;
        /// <summary>짧은 버전으로 친 기록이면 true. 덧붙임 칸(옛 기록은 모두 전체 곡).</summary>
        public bool Short;
    }

    /// <summary>한 번 공연한 결과(기록·보상·순위표에 넘기는 값).</summary>
    public struct BandResult
    {
        public BandSongId Song;
        public BandDifficulty Difficulty;
        public int Score;
        public BandRank Rank;
        public int MaxCombo;
        public bool FullCombo;
        public bool AllPerfect;
        public bool Failed;
        /// <summary>챌린지 수식어(BandModifiers 비트). 수식어가 없으면 0.</summary>
        public int Modifiers;
        /// <summary>짧은 버전(BandShortSongs)으로 쳤으면 true.</summary>
        public bool Short;
    }

    public static class BandRecords
    {
        /// <summary>전체 곡 기록.</summary>
        public static BandRecord Find(SaveData save, BandSongId song, BandDifficulty d)
        {
            return Find(save, song, d, false);
        }

        /// <summary>짧은 버전과 전체 곡의 기록은 따로다: 짧으면 풀 콤보가 훨씬 쉬워 한 줄로 겨루면 전체 곡 기록이 뜻을 잃는다.</summary>
        public static BandRecord Find(SaveData save, BandSongId song, BandDifficulty d, bool shortSong)
        {
            foreach (var r in save.BandRecords)
                if (r.Song == (int)song && r.Difficulty == (int)d && r.Short == shortSong) return r;
            return null;
        }

        /// <summary>길이와 상관없이 등급이 더 높은 쪽(같으면 전체 곡). 곡 고르기 창·기록 표처럼 곡마다 한 칸만 있는 곳에 쓴다.</summary>
        public static BandRecord FindBest(SaveData save, BandSongId song, BandDifficulty d)
        {
            var full = Find(save, song, d, false);
            var cut = Find(save, song, d, true);
            if (full == null || full.BestScore <= 0) return cut ?? full;
            return cut != null && cut.BestScore > 0 && cut.BestRank > full.BestRank ? cut : full;
        }

        /// <summary>
        /// 옛 저장의 노래 빠르기별 기록을 곡 × 난이도 한 줄로 모은다(가장 좋은 값, 횟수는 더함). 여러 번 불러도 같다.
        /// 왜: 노래 빠르기를 없애서 단계별 기록을 볼 길이 사라졌다. 쳐 둔 기록이 없어진 것처럼 보이지 않게 합친다.
        /// </summary>
        public static void MergeOldTempos(List<BandRecord> records)
        {
            for (int i = records.Count - 1; i >= 0; i--)
            {
                var r = records[i];
                if (r == null || r.Tempo == 0) continue;
                r.Tempo = 0;
                BandRecord same = null;
                for (int k = 0; k < records.Count && same == null; k++)
                    if (k != i && records[k] != null && records[k].Song == r.Song && records[k].Difficulty == r.Difficulty && records[k].Short == r.Short) same = records[k];
                if (same == null) continue;
                same.BestScore = Math.Max(same.BestScore, r.BestScore);
                same.BestRank = Math.Max(same.BestRank, r.BestRank);
                same.BestCombo = Math.Max(same.BestCombo, r.BestCombo);
                same.FullCombo |= r.FullCombo;
                same.AllPerfect |= r.AllPerfect;
                same.Plays += r.Plays;
                records.RemoveAt(i);
            }
        }

        /// <summary>결과를 기록한다. 최고 점수가 바뀌었으면 true.</summary>
        public static bool Submit(SaveData save, BandResult result)
        {
            var r = Find(save, result.Song, result.Difficulty, result.Short);
            if (r == null)
            {
                r = new BandRecord { Song = (int)result.Song, Difficulty = (int)result.Difficulty, Short = result.Short };
                save.BandRecords.Add(r);
            }
            r.Plays++;
            if (result.Failed) return false;
            bool best = result.Score > r.BestScore;
            if (best) r.BestScore = result.Score;
            if ((int)result.Rank > r.BestRank) r.BestRank = (int)result.Rank;
            if (result.MaxCombo > r.BestCombo) r.BestCombo = result.MaxCombo;
            if (result.FullCombo) r.FullCombo = true;
            if (result.AllPerfect) r.AllPerfect = true;
            return best;
        }

        /// <summary>랭크별 멜 배율. C도 0이 아니다(못 해도 마을 사람들은 박수 친다).</summary>
        public static double RankMultiplier(BandRank r)
        {
            switch (r)
            {
                case BandRank.SSS: return 1.5;
                case BandRank.SS: return 1.3;
                case BandRank.S: return 1.15;
                case BandRank.A: return 1.0;
                case BandRank.B: return 0.8;
                default: return 0.6;
            }
        }

        public static double DifficultyMultiplier(BandDifficulty d)
        {
            switch (d)
            {
                case BandDifficulty.Master: return 1.4;
                case BandDifficulty.Hard: return 1.2;
                case BandDifficulty.Normal: return 1.0;
                default: return 0.8;
            }
        }

        /// <summary>공연 보상에 곱하는 배율 = 랭크 × 난이도 × 켠 도전. 실제 보상과 무대 창 미리 보기가 같은 셈을 쓴다.</summary>
        public static double RewardMultiplier(BandRank rank, BandDifficulty difficulty, int modifiers)
        {
            return RankMultiplier(rank) * DifficultyMultiplier(difficulty) * BandModifiers.Multiplier(modifiers);
        }

        /// <summary>미리 보기의 기준 랭크. 배율이 1이라 "보통으로 치면 이만큼"이 된다.</summary>
        public const BandRank PreviewRank = BandRank.A;

        /// <summary>
        /// 무대 창에 보일 오늘 보상(기준 랭크로 쳤을 때). BandRules.Perform과 같은 순서로 반올림해 실제로 받는 값과 같게 한다.
        /// 전에는 난이도·도전을 빼고 셈해서, 도전을 켜도 보상이 그대로인 것처럼 보였다.
        /// </summary>
        public static int ExpectedCoins(SaveData save, IList<MonsterInstance> members, IList<BandCombo> combos, BandDifficulty difficulty, int modifiers)
        {
            int coins = (int)System.Math.Round(BandRules.PreviewCoins(members, combos) * RewardMultiplier(PreviewRank, difficulty, modifiers));
            return ShepherdLevelRules.ScaleIncome(coins, ShepherdLevelRules.Level(save));
        }

        /// <summary>이 곡에서 깬 난이도 수(B 이상). 무대 창 곡 버튼 옆 별.</summary>
        public static int ClearedDifficulties(SaveData save, BandSongId song)
        {
            int n = 0;
            for (int d = 0; d < BandChart.DifficultyCount; d++)
            {
                var r = FindBest(save, song, (BandDifficulty)d); // 짧게 깨도 깬 것이다. 두 길이를 다 깨도 난이도 하나로 센다
                if (r != null && r.BestRank >= (int)BandRank.B) n++;
            }
            return n;
        }
    }
}
