// 역할: 새로 열렸지만 아직 들어 보지 않은 공연 곡을 가려낸다("새 곡" 표시). 언어 버전도 하나씩 따로 센다.
// 붙이는 곳: 없음 (엔진 없는 규칙 코드). 곡 고르기 창(SongPickerScreen)·무대 창(StagePanel)·공연(BandConcert)이 부른다. EditMode 테스트 NewSongTests.
// 왜: 곡이 많아서 새로 열린 곡이 어디 있는지 알아채기 힘들다(사용자 지적).
// 방식: "들어 본 곡"만 저장에 적는다. 열린 곡 가운데 거기 없는 것이 새 곡이라, 곡을 여는 코드(궁합·공방·퀘스트)는 고치지 않아도 된다.
using System.Collections.Generic;

namespace BrambleSong.Logic
{
    public static class NewSongRules
    {
        /// <summary>
        /// 처음 한 번, 그때 이미 열려 있던 곡은 모두 들어 본 것으로 적는다. 안 그러면 옛 저장에서 모든 곡이 "새 곡"으로 뜬다.
        /// 바뀐 것이 있으면 true(부른 쪽이 저장한다).
        /// </summary>
        public static bool Prepare(SaveData save)
        {
            if (save.SongsHeardReady) return false;
            save.SongsHeardReady = true;
            foreach (var id in BandSongBook.Order)
                if (BandSongBook.IsUnlocked(save, id)) Add(save, id);
            foreach (var v in BandSongVersions.Ready)
                if (BandSongBook.IsUnlocked(save, v.Id)) Add(save, v.Id);
            return true;
        }

        /// <summary>곡을 들었거나(미리 듣기) 골랐거나 공연했다. 새로 적었으면 true.</summary>
        public static bool Hear(SaveData save, BandSongId song)
        {
            bool added = Add(save, song);
            return Add(save, BandSongVersions.BaseOf(song)) || added; // 한 언어라도 들으면 곡 카드의 "새 곡"은 떨어진다
        }

        /// <summary>열렸지만 아직 안 들어 본 곡(또는 언어 버전)인지.</summary>
        public static bool IsNew(SaveData save, BandSongId song)
        {
            return save.SongsHeardReady && !save.SongsHeard.Contains((int)song) && BandSongBook.IsUnlocked(save, song);
        }

        public static int Count(SaveData save)
        {
            int n = 0;
            foreach (var id in BandSongBook.Order) if (IsNew(save, id)) n++;
            return n;
        }

        private static bool Add(SaveData save, BandSongId song)
        {
            if (save.SongsHeard.Contains((int)song)) return false;
            save.SongsHeard.Add((int)song);
            return true;
        }
    }
}
