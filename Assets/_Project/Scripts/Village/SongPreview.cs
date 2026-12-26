// 역할: 곡 고르기 창의 "미리 듣기". 무대 편성과 상관없이 곡 전체 소리를 그대로 들려준다.
// 붙이는 곳: 없음 (일반 C# 클래스). 무대 창과 공연 테스트가 자기 BandConcertPlayer를 넘겨 하나씩 만든다.
// 왜 편성을 안 따르나: 고르는 동안에는 "이 곡이 어떤 노래인지"가 궁금하다. 편성 소리는 무대 창의 미리 듣기가 들려준다.
using System.Collections.Generic;
using BrambleSong.Audio;
using BrambleSong.Logic;

namespace BrambleSong.Village
{
    public sealed class SongPreview
    {

        private readonly BandConcertPlayer player;
        private readonly List<BandNote> notes = new List<BandNote>();
        private BandSongId song;

        public SongPreview(BandConcertPlayer player) { this.player = player; }

        public bool IsPlaying(BandSongId id) { return player != null && player.Playing && song == id; }

        /// <summary>지금 들려주는 곡의 가사(없으면 null)와 흐른 시간. 고르기 창이 그림 아래쪽에 자막으로 보여 준다.</summary>
        public SongLyrics Lyrics { get { return player != null ? player.Lyrics : null; } }
        public double Seconds { get { return player.SongSeconds; } }

        public void Toggle(BandSongId id)
        {
            if (player == null) return;
            bool same = IsPlaying(id);
            player.Stop();
            if (same) return;
            song = id;
            var data = BandSongBook.Get(id);
            var score = BandScoreBook.Get(id);
            notes.Clear();
            // 완성곡은 갈래 소리를 모두 크게, 조합식 곡(달빛)은 무대 반주(BandHouseBand)가 모든 파트를 맡는다.
            if (score == null) BandArranger.Arrange(data, System.Array.Empty<MonsterInstance>(), notes);
            player.Begin(data, notes, score, 1f);
        }

        public void Stop()
        {
            if (player != null) player.Stop();
        }

        /// <summary>메뉴가 떠서 게임이 멈춘 동안에도 미리 듣기 소리가 나게 한다. 열 때 true, 닫을 때 false로 짝을 맞춘다.</summary>
        public static void AllowWhilePaused(bool on) { AudioService.SetCalmPlaysWhilePaused(on); }
    }
}
