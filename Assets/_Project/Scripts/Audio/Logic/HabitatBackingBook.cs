// 역할: 서식지 연주 놀이용 조용한 반주 루프(서식지마다 하나)와 그 화음 흐름. 플레이어가 치는 가락 토막(PhraseBook)이
//       이 화음을 따라가서, 아무 때나 쳐도 반주와 어울린다.
// 붙이는 곳: 없음 (엔진 없는 코드). 서식지 쪽이 Get(habitat)으로 키·빠르기·화음을 읽고,
//       AudioService.PlayMusicScheduled(backing.Key, dspStart)로 틀고, PhraseBook.ChordsPerBeat(backing.Chords)로 화음표를 만든다.
// 반주에는 가락이 없다(플레이어 토막이 가락). 배경음악(MusicBook)보다 작고 성기게 둔다.
using System.Collections.Generic;
using BrambleSong.Logic.Sound;
using Unity.Scripting.LifecycleManagement;

namespace BrambleSong.Logic
{
    public sealed class HabitatBacking
    {
        public HabitatId Habitat;
        public string Key;
        public double Bpm;
        /// <summary>화음 진행(박 단위), 길이 = 한 바퀴. PhraseBook.ChordsPerBeat에 그대로 넘긴다.</summary>
        public string Chords;
        /// <summary>가락 토막의 높이 기준(PhraseBook.Render의 baseMidi).</summary>
        public int BaseMidi;
        public double LoopBeats;

        /// <summary>8분음표 한 칸의 초(PhraseBook.Render의 stepSeconds).</summary>
        public double StepSeconds { get { return 60.0 / Bpm / 2; } }
        public double LoopSeconds { get { return LoopBeats * 60.0 / Bpm; } }
    }

    public static class HabitatBackingBook
    {
        [NoAutoStaticsCleanup] // 한 번 만들면 바뀌지 않는 표라 빠른 Play(도메인 다시 읽기 끔)에서 남아도 된다
        private static Dictionary<HabitatId, HabitatBacking> all;

        public static IEnumerable<HabitatBacking> All
        {
            get
            {
                if (all == null) all = Build();
                return all.Values;
            }
        }

        /// <summary>서식지의 반주. 없는 서식지는 빈터 반주를 준다(null을 주지 않는다).</summary>
        public static HabitatBacking Get(HabitatId habitat)
        {
            if (all == null) all = Build();
            HabitatBacking b;
            return all.TryGetValue(habitat, out b) ? b : all[HabitatId.Glade];
        }

        private static Dictionary<HabitatId, HabitatBacking> Build()
        {
            // 서식지 배경음악과 같은 조·빠르기·분위기로, 8마디(빈터·샘가·늪) 또는 느린 8마디(동굴).
            var map = new Dictionary<HabitatId, HabitatBacking>();
            Add(map, HabitatId.Glade, 84, "C:4 F:4 Am:4 G:4 C:4 F:4 Dm:4 G:4", 72);
            Add(map, HabitatId.Spring, 72, "D:4 Gmaj7:4 Bm:4 A:4 G:4 A:4 Bm:4 A:4", 74);
            Add(map, HabitatId.Swamp, 70, "Dm:4 C:4 Dm:4 Am:4 Bb:4 C:4 Dm:4 Dm:4", 62);
            Add(map, HabitatId.Cave, 60, "Am:8 F:8 Dm:8 E:8", 69);
            return map;
        }

        private static void Add(Dictionary<HabitatId, HabitatBacking> map, HabitatId id, double bpm, string chords, int baseMidi)
        {
            double beats = 0;
            foreach (var c in Notation.Progression(chords)) beats += c.Length;
            map[id] = new HabitatBacking
            {
                Habitat = id,
                Key = SoundKeys.HabitatBacking(id),
                Bpm = bpm,
                Chords = chords,
                BaseMidi = baseMidi,
                LoopBeats = beats,
            };
        }

        // ---------------- 곡 만들기 (소리 만들기 메뉴에서만 부른다) ----------------

        public static Song BuildSong(HabitatBacking b)
        {
            var song = new Song
            {
                Key = b.Key,
                Bpm = b.Bpm,
                LengthBeats = b.LoopBeats,
                Loop = true,
                RoomSize = 0.65f,
                // 플레이어 토막과 환경음이 위에 얹히므로 달래기 반주보다도 작게.
                TargetRmsDb = -28,
            };
            var chords = Notation.Progression(b.Chords);
            double len = b.LoopBeats;
            int padBase = b.BaseMidi - 24 < 45 ? b.BaseMidi - 12 : b.BaseMidi - 24;
            switch (b.Habitat)
            {
                case HabitatId.Spring:
                    // 샘가: 현이 넓게 깔리고, 칼림바가 물방울처럼 한 박 걸러 떨어진다. 북 없이 흐른다.
                    Arrange.Pad(song.NewPart(Voice.Strings, 0.3f, 0, 0.6f), chords, padBase, 0.5f);
                    Arrange.Bass(song.NewPart(Voice.Bass, 0.38f), chords, 36, 2, "R5", 0.5f);
                    Arrange.Arpeggio(song.NewPart(Voice.Kalimba, 0.12f, 0.35f, 0.6f), chords, b.BaseMidi, 1, new[] { 0, -1, 2, -1 }, 0.45f, 1.5);
                    Arrange.Drum(song.NewPart(Voice.Shaker, 0.07f, -0.3f, 0.2f), 0, len, 0.5, "--o-", 80, 0.4f);
                    break;
                case HabitatId.Swamp:
                    // 늪: 낮은 테 북이 느린 심장처럼, 마림바가 낮게 개굴개굴 굴러간다.
                    Arrange.Pad(song.NewPart(Voice.Pad, 0.3f, 0, 0.5f), chords, padBase, 0.5f);
                    Arrange.Bass(song.NewPart(Voice.Bass, 0.42f), chords, 36, 1, "R--5", 0.55f);
                    Arrange.Drum(song.NewPart(Voice.FrameDrum, 0.22f, -0.1f, 0.4f), 0, len, 1, "x--o", 43, 0.5f);
                    Arrange.Arpeggio(song.NewPart(Voice.Marimba, 0.12f, 0.3f, 0.4f), chords, padBase + 12, 0.5, new[] { 0, -1, -1, 2, -1, 1, -1, -1 }, 0.45f, 0.5);
                    break;
                case HabitatId.Cave:
                    // 동굴: 아주 느린 현과 종이 메아리처럼 드문드문. 박은 거의 느껴지지 않게(두 박마다 손가락 튕기기 하나).
                    Arrange.Pad(song.NewPart(Voice.Strings, 0.3f, 0, 0.75f), chords, padBase, 0.45f);
                    Arrange.Bass(song.NewPart(Voice.Bass, 0.35f), chords, 33, 4, "R", 0.5f);
                    Arrange.Arpeggio(song.NewPart(Voice.Bell, 0.07f, 0.4f, 0.8f), chords, b.BaseMidi, 2, new[] { 2, -1, 0, -1 }, 0.4f, 2);
                    Arrange.Drum(song.NewPart(Voice.Rim, 0.06f, -0.4f, 0.7f), 0, len, 2, "x", 60, 0.35f);
                    break;
                default:
                    // 빈터: 따뜻한 깔린 화음, 근음·오도 베이스, 하프가 4분음표로 화음을 펼치고 셰이커가 가볍게 걷는다.
                    Arrange.Pad(song.NewPart(Voice.Pad, 0.3f, 0, 0.5f), chords, padBase, 0.5f);
                    Arrange.Bass(song.NewPart(Voice.Bass, 0.42f), chords, 36, 1, "R-5-", 0.55f);
                    Arrange.Arpeggio(song.NewPart(Voice.Harp, 0.14f, -0.3f, 0.45f), chords, padBase + 12, 1, new[] { 0, 1, 2, 1 }, 0.45f, 1.5);
                    Arrange.Drum(song.NewPart(Voice.Shaker, 0.08f, 0.3f, 0.15f), 0, len, 0.5, "-o-o", 80, 0.45f);
                    break;
            }
            return song;
        }
    }
}
