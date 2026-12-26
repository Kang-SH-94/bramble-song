// 역할: 악기와 그 악기 메들리를 잇는 표 한곳. 악기를 가지면 그 악기의 공연곡이 함께 열린다.
// 붙이는 곳: 없음 (엔진 없는 규칙 코드). BandSongUnlocks가 열림을 묻고, WorkshopPanel이 새 곡 알림에 쓴다. EditMode 테스트 BandSongUnlocksTests.
// 왜: 처음에 칠 곡이 너무 적다는 소감. 악기를 얻은 것이 곧 새 곡이 되게 한다.
// 방식: 열린 것을 따로 저장하지 않고 가진 악기를 그때그때 본다. 그래서 이미 악기를 가진 저장도 옮기는 일 없이 바로 열린다.
using Unity.Scripting.LifecycleManagement;

namespace BrambleSong.Logic
{
    /// <summary>악기 하나와 그 메들리. OpenId는 FoundSpecialCombos에 있으면 악기가 없어도 연 것으로 치는 번호(예전 특별 궁합으로 연 저장, 시험용 모두 열기).</summary>
    public sealed class BandInstrumentSong
    {
        public Instrument Instrument;
        public BandSongId Song;
        public int OpenId;
    }

    public static class BandInstrumentSongs
    {
        /// <summary>새 악기 메들리가 생기면 한 줄 더한다. OpenId는 특별 궁합·퀘스트와 겹치지 않는 새 번호(11·13은 예전 특별 궁합이 쓰던 번호를 이어 쓴다).</summary>
        [NoAutoStaticsCleanup] // 바뀌지 않는 표라 빠른 Play에서 남아도 된다
        public static readonly BandInstrumentSong[] All =
        {
            new BandInstrumentSong { Instrument = Instrument.Flute, Song = BandSongId.FluteMedley, OpenId = 11 }, // 피리는 처음부터 가지고 있어 이 곡도 처음부터 열린다
            new BandInstrumentSong { Instrument = Instrument.Harp, Song = BandSongId.HarpMedley, OpenId = 13 },
        };

        /// <summary>이 곡이 악기 메들리면 그 줄, 아니면 null.</summary>
        public static BandInstrumentSong ForSong(BandSongId song)
        {
            for (int i = 0; i < All.Length; i++) if (All[i].Song == song) return All[i];
            return null;
        }

        public static BandInstrumentSong ForInstrument(Instrument instrument)
        {
            for (int i = 0; i < All.Length; i++) if (All[i].Instrument == instrument) return All[i];
            return null;
        }

        public static bool IsOpen(SaveData save, BandInstrumentSong entry)
        {
            return save.OwnedInstruments.Contains(entry.Instrument) || (save.FoundSpecialCombos != null && save.FoundSpecialCombos.Contains(entry.OpenId));
        }

        /// <summary>이 악기를 지금 얻으면 새로 열릴 곡. 없거나 이미 열렸으면 null. 악기를 주기 전에 묻는다.</summary>
        public static BandSongId? SongOpenedBy(SaveData save, Instrument instrument)
        {
            var entry = ForInstrument(instrument);
            if (entry == null || BandSongBook.IsUnlocked(save, entry.Song)) return null;
            return entry.Song;
        }
    }
}
