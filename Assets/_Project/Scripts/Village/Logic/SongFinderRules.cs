// 역할: 곡 고르기 창의 규칙. 곡 분위기·빠르기 이름표, 묶음(전체·하트·최근·아직 안 깬 곡·안 열린 곡), 순서, 하트와 최근 곡 적기.
// 붙이는 곳: 없음 (엔진 없는 규칙 코드). SongPickerScreen·StagePanel·BandTestScreen이 부른다. EditMode 테스트 SongFinderTests.
// 왜: 곡이 스물을 넘어 한꺼번에 늘어놓으면 자리만 차지하고 원하는 곡을 찾기 힘들다(사용자 지적). 글자로 찾고 묶어서 줄인다.
using System;
using System.Collections.Generic;

namespace BrambleSong.Logic
{
    public enum SongMood { Lively = 0, Merry = 1, Calm = 2 }

    public enum SongSpeed { Slow = 0, Medium = 1, Fast = 2, VeryFast = 3 }

    public enum SongGroup { All = 0, Favorite = 1, Recent = 2, NotCleared = 3, New = 4 }

    public enum SongOrder { Basic = 0, Name = 1, SlowFirst = 2 }

    public static class SongFinderRules
    {
        public const int GroupCount = 4, OrderCount = 3;
        /// <summary>적어 두는 최근 곡 수.</summary>
        public const int RecentKeep = 8;

        // 빠르기 이름표 경계(BPM). 이 값보다 느리면 앞 이름표.
        private const double SlowBelow = 95, MediumBelow = 125, FastBelow = 150;

        /// <summary>곡 분위기. 새 곡을 더하면 여기에도 적는다(SongFinderTests가 빠진 곡을 잡는다).</summary>
        public static SongMood? MoodOf(BandSongId song)
        {
            switch (BandSongVersions.BaseOf(song))
            {
                case BandSongId.ForestRun:
                case BandSongId.StarSolo:
                case BandSongId.StormChase:
                case BandSongId.DawnRush:
                case BandSongId.NeonFirefly:
                case BandSongId.LouderStars:
                case BandSongId.MorningStar:
                case BandSongId.SkyHigh: return SongMood.Lively;
                case BandSongId.Festival:
                case BandSongId.MarketGroove:
                case BandSongId.HillMarch:
                case BandSongId.FirstStage:
                case BandSongId.AcornHideSeek:
                case BandSongId.RoundSong: // 노래판은 손뼉 치는 신나는 포크 록
                case BandSongId.BrambleTheme:
                case BandSongId.Village:
                case BandSongId.Plenty: return SongMood.Merry;
                case BandSongId.MoonLullaby:
                case BandSongId.RainyTeahouse:
                case BandSongId.HomeFields:
                case BandSongId.UnsentLetter:
                case BandSongId.FluteMedley:
                case BandSongId.HarpMedley:
                case BandSongId.FireflyPath:
                case BandSongId.CaveOath:
                case BandSongId.Wind:
                case BandSongId.Moon:
                case BandSongId.Echo: return SongMood.Calm;
                default: return null;
            }
        }

        public static SongSpeed SpeedOf(double bpm)
        {
            return bpm < SlowBelow ? SongSpeed.Slow : bpm < MediumBelow ? SongSpeed.Medium : bpm < FastBelow ? SongSpeed.Fast : SongSpeed.VeryFast;
        }

        // ---------- 하트·최근 ----------

        /// <summary>하트를 켜고 끈다. 언어 버전도 바탕 곡 하나로 적는다. 켜졌으면 true.</summary>
        public static bool ToggleFavorite(List<int> favorites, BandSongId song)
        {
            int id = (int)BandSongVersions.BaseOf(song);
            if (favorites.Remove(id)) return false;
            favorites.Add(id);
            return true;
        }

        /// <summary>방금 친 곡을 맨 앞에 적는다(같은 곡은 한 번만, 오래된 것부터 지운다).</summary>
        public static void AddRecent(List<int> recents, BandSongId song)
        {
            int id = (int)BandSongVersions.BaseOf(song);
            recents.Remove(id);
            recents.Insert(0, id);
            while (recents.Count > RecentKeep) recents.RemoveAt(recents.Count - 1);
        }

        /// <summary>어느 난이도든, 어느 언어 버전이든 끝까지 친 적이 있는지.</summary>
        public static bool IsCleared(SaveData save, BandSongId song)
        {
            var root = BandSongVersions.BaseOf(song);
            for (int i = 0; i < save.BandRecords.Count; i++)
            {
                var r = save.BandRecords[i];
                if (r != null && r.BestScore > 0 && BandSongVersions.BaseOf((BandSongId)r.Song) == root) return true;
            }
            return false;
        }

        // ---------- 목록 ----------

        /// <summary>
        /// 보일 곡을 result에 담는다. words는 곡마다 찾을 말(이름·분위기·빠르기), names는 가나다순에 쓸 이름. 둘 다 BandSongBook.Order 차례.
        /// 안 열린 곡은 어느 묶음에도, 글자로 찾아도 나오지 않는다(사용자 결정: 아직 안 열린 곡은 보여 주지 않는다).
        /// </summary>
        public static void Filter(SaveData save, List<int> favorites, List<int> recents, SongGroup group, SongOrder order,
            string query, string[][] words, string[] names, List<BandSongId> result)
        {
            result.Clear();
            var all = BandSongBook.Order;
            for (int i = 0; i < all.Length; i++)
            {
                if (!BandSongBook.IsUnlocked(save, all[i])) continue;
                if (group == SongGroup.Favorite && !favorites.Contains((int)all[i])) continue;
                if (group == SongGroup.Recent && !recents.Contains((int)all[i])) continue;
                if (group == SongGroup.New && !NewSongRules.IsNew(save, all[i])) continue;
                if (group == SongGroup.NotCleared && IsCleared(save, all[i])) continue;
                if (MatchesAny(words[i], query)) result.Add(all[i]);
            }
            if (order == SongOrder.Name)
                result.Sort((a, b) => string.CompareOrdinal(names[Array.IndexOf(all, a)], names[Array.IndexOf(all, b)]));
            else if (order == SongOrder.SlowFirst)
                result.Sort((a, b) =>
                {
                    int c = BandSongBook.Get(a).FeltBpm.CompareTo(BandSongBook.Get(b).FeltBpm);
                    return c != 0 ? c : Array.IndexOf(all, a).CompareTo(Array.IndexOf(all, b)); // 빠르기가 같으면 늘 같은 차례로
                });
            else if (group == SongGroup.Recent)
                result.Sort((a, b) => recents.IndexOf((int)a).CompareTo(recents.IndexOf((int)b))); // 방금 친 곡이 앞
            if (group == SongGroup.Recent || order != SongOrder.Basic) return;
            // 새로 열린 곡은 맨 앞에: 스크롤 아래에 숨으면 열린 줄도 모른다(사용자 지적).
            int front = 0;
            for (int i = 0; i < result.Count; i++)
            {
                var id = result[i];
                if (!NewSongRules.IsNew(save, id)) continue;
                result.RemoveAt(i);
                result.Insert(front++, id);
            }
        }

        public static bool MatchesAny(string[] words, string query)
        {
            if (TextFind.IsBlank(query)) return true;
            for (int i = 0; i < words.Length; i++) if (TextFind.Matches(words[i], query)) return true;
            return false;
        }
    }
}
