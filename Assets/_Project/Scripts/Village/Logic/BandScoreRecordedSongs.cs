// 역할: 녹음으로 받은 완성곡(노래가 있는 곡)의 악보. 소리는 녹음 한 파일이 통째로 내고, 여기 적은 음은 칠 노트와 자리 불빛에만 쓴다.
// 붙이는 곳: 없음 (엔진 없는 악보 데이터). BandScoreBook.Get이 부른다. 녹음 원본은 Assets 밖 SongRecordings 폴더에 있다.
// 왜 한 파일인가: 노래가 있는 곡은 목소리와 반주를 나누면 느낌이 달라졌다(사용자 결정). 그래서 파트 갈래가 없고,
//     놓치면 곡 전체를 살짝만 줄인다(BandConcert). 음색·파트 꾸미기도 없다(BandSongStyleRules.CanCustomize).
// 악보 글: 한 줄 = 한 마디(16칸). 가락은 "칸=음/길이"(칸·길이는 16분음표), 북은 칸마다 한 글자(K 킥, S 스네어, h 작은 소리, . 쉼).
//     녹음에서 재어 만든 값이라 이상한 노트는 그 줄의 숫자만 고치면 된다.
using System;
using System.Globalization;
using BrambleSong.Logic.Sound;
using Unity.Scripting.LifecycleManagement;

namespace BrambleSong.Logic
{
    public static partial class BandScoreBook
    {
        /// <summary>기능 스위치(작업 규칙 9번). 끄면 새벽 질주·비 오는 찻집·벨벳 셔플·첫 무대·도토리 숨바꼭질·돌림노래·마을 축제·마을 배경음악이 예전 코드 연주곡으로 돌아가고, 폭풍 추격의 언어 버전이 사라진다.</summary>
        [NoAutoStaticsCleanup] // 상수 스위치
        public static readonly bool UseRecordedSongs = true;

        /// <summary>
        /// "새벽 질주" 노래판 (내림마장조, 150 BPM, 107마디 ≈ 172초). 한국어 노래가 있는 기타 밴드 록.
        /// 짜임: 도입 9 → 1절 10 → 쌓기 6 → 후렴 13 → 간주 2 → 2절·쌓기 13 → 후렴 14 → 간주 2 → 조용한 부분 11 → 마지막 후렴 20 → 마무리 7.
        /// </summary>
        public static BandScore DawnRushSong()
        {
            var sc = new BandScore { Id = "dawn_rush_song", TitleKo = "새벽 질주", RecordingFile = "dawn_rush_song.ogg" };
            sc.Song = new Song { Key = "band_dawn_rush_song", Bpm = 150, Loop = false, LengthBeats = DawnVoice.Length * 4 };
            // 음색·크기는 쓰지 않는다(소리는 녹음). 파트 이름만 맞춘다.
            var voice = sc.Add(BandPart.Melody, Voice.Flute, 1f);
            var drums = sc.Add(BandPart.Rhythm, Voice.Kick, 1f);
            var bass = sc.Add(BandPart.Bass, Voice.Bass, 1f);
            var chords = sc.Add(BandPart.Harmony, Voice.FolkHarp, 1f);
            var spark = sc.Add(BandPart.Sparkle, Voice.MusicBox, 1f);
            for (int bar = 0; bar < DawnVoice.Length; bar++)
            {
                ReadBar(voice, bar, DawnVoice[bar], 0.85f);
                ReadBar(bass, bar, DawnBass[bar], 0.7f);
                ReadBar(chords, bar, DawnChords[bar], 0.6f);
                ReadBar(spark, bar, DawnSparkle[bar], 0.6f);
                ReadDrumBar(drums, bar, DawnDrums[bar]);
                // 마디 화음: 베이스가 내는 첫 음의 장·단 화음(다 장음계로 옮기지 않고 뿌리만 쓴다).
                int root = SoundMath.NoteNameToMidi(DawnBass[bar].Substring(2, DawnBass[bar].IndexOf('/') - 2));
                sc.Chords.Add(new ChordSpan { Name = "", Root = root % 12, Intervals = Notation.ChordIntervals("5"), Beat = bar * 4, Length = 4 });
            }
            return sc;
        }

        /// <summary>
        /// "폭풍 추격"의 노래 언어 버전 하나(BandSongVersions). 네 곡은 가락·가사가 서로 다른 노래이고, 폭풍을 쫓는 새(폭풍매) 이야기만 같다.
        /// 빠르기는 녹음에서 잰 값 그대로다. 183과 182.37처럼 작은 차이도 3분이 지나면 반 박 넘게 벌어져 어림해 쓰면 안 된다.
        /// </summary>
        public static BandScore StormChaseSong(BandSongId id)
        {
            switch (id)
            {
                case BandSongId.StormChaseKorean: return RecordedSong("storm_chase_ko", "폭풍 추격(한국어)", 183.0, StormKoreanBars);
                case BandSongId.StormChaseJapanese: return RecordedSong("storm_chase_ja", "폭풍 추격(일본어)", 182.37, StormJapaneseBars);
                case BandSongId.StormChaseChinese: return RecordedSong("storm_chase_zh", "폭풍 추격(중국어)", 182.08, StormChineseBars);
                case BandSongId.StormChaseEnglish: return RecordedSong("storm_chase_en", "폭풍 추격(영어)", 181.0, StormEnglishBars);
                default: throw new ArgumentOutOfRangeException(nameof(id));
            }
        }

        /// <summary>
        /// "비 오는 찻집" 노래판 (약 84 BPM, 86마디 ≈ 244초). 한국어 노래가 있는 느긋한 재즈. 박을 셋으로 나눈 스윙이라 뒷박이 박의 2/3에 울린다.
        /// 녹음은 앞부분에서 빠르기가 조금 흔들려서, 박이 일정하도록 아주 조금(1% 안) 다듬은 것이다.
        /// </summary>
        public static BandScore RainyTeahouseSong()
        {
            var sc = RecordedSong("rainy_teahouse_song", "비 오는 찻집", 84.383, TeahouseBars);
            sc.Swing = 2.0 / 3;
            return sc;
        }

        /// <summary>
        /// "벨벳 셔플" (약 111 BPM, 97마디 ≈ 209초). 영어 노래가 있는 펑크. "장터 그루브"(그루브 궁합 곡) 자리를 이어받아 여는 법과 기록은 그대로다.
        /// 16분 뒷칸이 살짝 끌려(8분의 58% 자리) 노트도 그만큼 늦춘다. 녹음은 박이 일정하도록 아주 조금(1% 안팎) 다듬은 것이다.
        /// </summary>
        public static BandScore VelvetShuffleSong()
        {
            var sc = RecordedSong("velvet_shuffle_song", "벨벳 셔플", 111.405, VelvetShuffleBars);
            sc.SixteenthSwing = 0.585;
            return sc;
        }

        /// <summary>
        /// "별보다 크게" (약 127 BPM, 112마디 ≈ 211초). 한국어 노래가 있는 희망찬 K팝. 수줍던 아이가 라비와 친구가 되어 무대에 서는 퀘스트의 곡이다.
        /// 녹음은 126에서 127.3 BPM으로 아주 천천히 빨라져서, 박이 일정하도록 조금(0.6% 안) 다듬었다.
        /// 앞의 세 박은 비어 있다. 노래가 마디 둘째 박부터 시작하는 것처럼 어긋나지 않게 마디 첫 박을 맞춘 자리다.
        /// </summary>
        public static BandScore LouderStarsSong()
        {
            return RecordedSong("louder_stars_song", "별보다 크게", 126.64, LouderStarsBars);
        }

        /// <summary>
        /// "부치지 못한 편지" (132마디 ≈ 237초). 떠난 사람에게 끝내 보내지 못한 편지를 부르는 느린 한국어 노래. 퀘스트로 여는 곡이다.
        /// 귀에는 약 67 BPM으로 들리지만 노래가 8분·16분으로 잘게 움직여서 두 배(약 135)로 적었다.
        /// 사람이 부르듯 빠르기가 조금씩 느려지고 쉬어 가서, 소리는 받은 그대로 두고 마디 시각 표(BandTempoMap)로 노트가 노래를 따라간다.
        /// </summary>
        public static BandScore UnsentLetterSong()
        {
            var tempo = new BandTempoMap(UnsentLetterBarSeconds);
            var sc = RecordedSong("unsent_letter_song", "부치지 못한 편지", tempo.AverageBpm, UnsentLetterBars);
            sc.Tempo = tempo;
            sc.HalfTime = true;
            sc.FineSound = true; // 앞부분·다리·끝이 조용한 발라드
            sc.FollowsMelody = true; // 노트의 길이 음의 오르내림을 따라간다
            sc.Guide = BandGuideChart.Read(UnsentLetterGuide);
            FillMelodyFromGuide(sc);
            return sc;
        }

        /// <summary>
        /// "나무 피리 메들리" (63마디 ≈ 158초, 약 95 BPM). 라비를 부르는 세 가락(포근한·통통·밤)이 한 곡에 이어지는 나무 피리와 기타 연주곡.
        /// 사람이 부는 것처럼 피리가 박을 조금씩 밀고 당기고 중간에 세 박짜리 마디가 있어, 노트는 피리를 부는 순간의 시각(FluteMedleyGuide)을 따라간다.
        /// </summary>
        public static BandScore FluteMedleySong()
        {
            var tempo = new BandTempoMap(FluteMedleyBarSeconds);
            var sc = RecordedSong("flute_medley_song", "나무 피리 메들리", tempo.AverageBpm, FluteMedleyBars);
            sc.Tempo = tempo;
            sc.FineSound = true; // 피리와 기타뿐인 조용한 곡
            sc.FollowsMelody = true; // 노트의 길이 음의 오르내림을 따라간다
            sc.Guide = BandGuideChart.Read(FluteMedleyGuide);
            FillMelodyFromGuide(sc);
            return sc;
        }

        /// <summary>
        /// "나무 하프 메들리" (69마디 ≈ 167초, 100 BPM). 라비를 부르는 세 가락(포근한·통통·밤)이 한 곡에 이어지는 하프 독주곡.
        /// 끝에서만 아주 조금 느려져 마디 시각 표로 맞춘다. 하프가 16분 칸에 또렷이 떨어져(어긋남 가운데값 5ms 안) 연주 시각 표(Guide)는 없어도 된다.
        /// </summary>
        public static BandScore HarpMedleySong()
        {
            var tempo = new BandTempoMap(HarpMedleyBarSeconds);
            var sc = RecordedSong("harp_medley_song", "나무 하프 메들리", tempo.AverageBpm, HarpMedleyBars);
            sc.Tempo = tempo;
            sc.FineSound = true; // 하프 하나뿐인 조용한 곡
            sc.FollowsMelody = true;
            return sc;
        }

        /// <summary>
        /// "새벽별" (144마디 ≈ 195초, 약 177 BPM). 다 지는 밤에도 끝까지 남아 너를 부르는 별의 노래. 참다가 후렴에서 터지는 한국어 피아노 록이다.
        /// 빠르기는 거의 일정하지만(176~178) 처음과 끝이 조금 달라 3분 동안 쌓이면 어긋난다. 소리는 받은 그대로 두고 마디 시각 표로 맞춘다.
        /// 노래가 길게 끌거나 살짝 밀어 불러, 치는 노트는 글자를 부르는 순간(MorningStarGuide)을 따라간다.
        /// </summary>
        public static BandScore MorningStarSong()
        {
            var tempo = new BandTempoMap(MorningStarBarSeconds);
            var sc = RecordedSong("morning_star_song", "새벽별", tempo.AverageBpm, MorningStarBars);
            sc.Tempo = tempo;
            sc.Guide = BandGuideChart.Read(MorningStarGuide);
            sc.FollowsMelody = true; // 사용자 소감: 노트가 노래의 음을 더 따라가야 한다
            FillMelodyFromGuide(sc);
            return sc;
        }

        /// <summary>
        /// "첫 무대" 노래판 (약 120 BPM, 87마디 ≈ 174초). 떨리는 첫 공연에서 틀려도 같이 웃는 두 사람의 노래. 곡과 어울림 궁합으로 여는 초반 곡이라 여는 법과 기록은 그대로다.
        /// 빠르기는 고르지만 딱 120으로 적으면 끝에서 0.03초 어긋나 120.02로 적는다. 노래가 첫 마디 둘째 박부터 시작해, 마디 첫 박이 맞도록 앞을 두 박쯤 비웠다.
        /// </summary>
        public static BandScore FirstStageSong()
        {
            var sc = RecordedSong("first_stage_song", "첫 무대", 120.02, FirstStageBars);
            sc.FollowsMelody = true; // 노트의 길이 음의 오르내림을 따라간다
            return sc;
        }

        /// <summary>
        /// "도토리 숨바꼭질" 노래판 (114 BPM, 76마디 ≈ 160초). 숲에서 쫓고 쫓기며 노는 두 친구의 장난스러운 펑크 팝. 특별 궁합(토끼 + 다람쥐)으로 여는 법과 기록은 그대로다.
        /// 빠르기는 고르고, 16분 뒷칸만 살짝 끌려(0.015초쯤) 노트도 그만큼 늦춘다. 마디 첫 박이 맞도록 앞을 두 박쯤 비웠다.
        /// </summary>
        public static BandScore AcornHideSeekSong()
        {
            var sc = RecordedSong("acorn_hide_seek_song", "도토리 숨바꼭질", 114, AcornHideSeekBars);
            sc.SixteenthSwing = 0.555;
            sc.FollowsMelody = true; // 노트의 길이 음의 오르내림을 따라간다
            return sc;
        }

        /// <summary>
        /// "돌림노래" 노래판 (113마디 ≈ 209초, 약 130 BPM). 혼자 흥얼거린 노래가 옆 사람, 옆 마을로 번져 끝에는 모두가 부르는 포크 록. 한목소리 궁합으로 여는 법과 기록은 그대로다.
        /// 녹음이 128에서 131까지 조금씩 빨라져서, 소리는 받은 그대로 두고 마디 시각 표(BandTempoMap)로 노트가 노래를 따라간다.
        /// </summary>
        public static BandScore RoundSinging()
        {
            var tempo = new BandTempoMap(RoundSingingBarSeconds);
            var sc = RecordedSong("round_singing", "돌림노래", tempo.AverageBpm, RoundSingingBars);
            sc.Tempo = tempo;
            sc.FollowsMelody = true; // 노트의 길이 음의 오르내림을 따라간다
            return sc;
        }

        /// <summary>곡 표(ToBandSong)가 읽는 가락도 따라 치는 노트와 같은 음으로 채운다.</summary>
        private static void FillMelodyFromGuide(BandScore sc)
        {
            var voice = sc.Parts[BandPart.Melody][0];
            foreach (var n in sc.Guide)
                if (n.Part == BandPart.Melody) voice.Add(sc.Tempo.BeatAt(n.Seconds), n.LengthSeconds / sc.Tempo.StepSeconds / BandSongBook.StepsPerBeat, n.Midi, 0.85f);
        }

        /// <summary>한 줄에 한 마디씩 "가락|북|베이스|화음|반짝임"으로 적은 표로 녹음 곡 악보를 만든다. 녹음 파일 이름은 id + ".ogg".</summary>
        private static BandScore RecordedSong(string id, string title, double bpm, string[] bars)
        {
            var sc = new BandScore { Id = id, TitleKo = title, RecordingFile = id + ".ogg" };
            sc.Song = new Song { Key = "band_" + id, Bpm = bpm, Loop = false, LengthBeats = bars.Length * 4 };
            // 음색·크기는 쓰지 않는다(소리는 녹음). 파트 이름만 맞춘다.
            var voice = sc.Add(BandPart.Melody, Voice.Flute, 1f);
            var drums = sc.Add(BandPart.Rhythm, Voice.Kick, 1f);
            var bass = sc.Add(BandPart.Bass, Voice.Bass, 1f);
            var chords = sc.Add(BandPart.Harmony, Voice.FolkHarp, 1f);
            var spark = sc.Add(BandPart.Sparkle, Voice.MusicBox, 1f);
            for (int bar = 0; bar < bars.Length; bar++)
            {
                var row = bars[bar].Split('|');
                ReadBar(voice, bar, row[0], 0.85f);
                ReadDrumBar(drums, bar, row[1]);
                ReadBar(bass, bar, row[2], 0.7f);
                ReadBar(chords, bar, row[3], 0.6f);
                ReadBar(spark, bar, row[4], 0.6f);
                // 마디 화음: 베이스 첫 음을 뿌리로만 쓴다(장·단은 가리지 않는다).
                int root = SoundMath.NoteNameToMidi(row[2].Substring(2, row[2].IndexOf('/') - 2));
                sc.Chords.Add(new ChordSpan { Name = "", Root = root % 12, Intervals = Notation.ChordIntervals("5"), Beat = bar * 4, Length = 4 });
            }
            return sc;
        }

        /// <summary>마을 배경음악 되풀이 녹음(SongRecordings). 마을 축제 연주곡의 5~36마디(9~83초)를 잘라 이은 것.</summary>
        public const string VillageLoopFile = "village_loop.ogg";

        /// <summary>
        /// "마을 축제" 연주곡 녹음판 (C장조, 104 BPM, 48마디 + 끝맺음 ≈ 113초).
        /// 짜임: 도입 4 → 가 8 → 나 8 → 가 8 → 나 8 → 가' 8 → 마무리 4. 녹음은 우리 악보(VillageFair)를 올려 만든 연주라 마디와 박이 같다.
        /// 그래서 악보를 새로 재지 않고, 원래 악보에서 가·나를 한 번 더 이어 붙여 쓴다.
        /// </summary>
        public static BandScore VillageFairRecorded()
        {
            const double From = 16, To = 80, Shift = To - From; // 되풀이하는 가·나(박 16~80)
            var src = VillageFair();
            var sc = new BandScore { Id = "village_festival", TitleKo = src.TitleKo, RecordingFile = "village_festival.ogg" };
            sc.Song = new Song { Key = "band_village_festival", Bpm = src.Song.Bpm, Loop = false, LengthBeats = src.Song.LengthBeats + Shift };
            foreach (var kv in src.Parts)
                foreach (var part in kv.Value)
                {
                    var p = sc.Add(kv.Key, part.Voice, part.Gain, part.Pan, part.Reverb);
                    foreach (var n in part.Notes)
                        if (n.Beat < To) p.Add(n.Beat, n.Length, n.Midi, n.Velocity);
                    foreach (var n in part.Notes)
                        if (n.Beat >= From) p.Add(n.Beat + Shift, n.Length, n.Midi, n.Velocity);
                }
            foreach (var c in src.Chords)
                if (c.Beat < To) sc.Chords.Add(c);
            foreach (var c in src.Chords)
                if (c.Beat >= From) sc.Chords.Add(new ChordSpan { Name = c.Name, Root = c.Root, Intervals = c.Intervals, Beat = c.Beat + Shift, Length = c.Length });
            return sc;
        }

        /// <summary>가락 한 마디를 읽는다: "0=G4/2 6=F4/1" (칸=음/길이, 16분음표).</summary>
        private static void ReadBar(Part part, int bar, string text, float velocity)
        {
            foreach (var token in text.Split(new[] { ' ' }, StringSplitOptions.RemoveEmptyEntries))
            {
                int eq = token.IndexOf('='), slash = token.IndexOf('/');
                int slot = int.Parse(token.Substring(0, eq), CultureInfo.InvariantCulture);
                int length = int.Parse(token.Substring(slash + 1), CultureInfo.InvariantCulture);
                part.Add(bar * 4 + slot / 4.0, length / 4.0, SoundMath.NoteNameToMidi(token.Substring(eq + 1, slash - eq - 1)), velocity);
            }
        }

        /// <summary>북 한 마디를 읽는다(16글자). 작은 소리(h)는 세기를 낮춰 쉬움·보통에서는 치지 않게 한다(BandChart의 0.3 규칙).</summary>
        private static void ReadDrumBar(Part part, int bar, string grid)
        {
            for (int i = 0; i < grid.Length; i++)
            {
                char c = grid[i];
                if (c == '.') continue;
                part.Add(bar * 4 + i / 4.0, 0.25, c == 'K' ? 36 : c == 'S' ? 38 : 42, c == 'K' ? 0.8f : c == 'S' ? 0.85f : 0.25f);
            }
        }

        [NoAutoStaticsCleanup] // 바뀌지 않는 악보 표
        private static readonly string[] DawnVoice =
        {
            "0=Eb5/2 4=Eb5/2 8=Eb5/2 12=G5/2", // 1
            "0=F5/2 4=Eb5/2 8=Bb4/2 10=Bb4/2 12=G4/2 14=Bb5/2", // 2
            "0=Eb6/2 4=Bb4/2 6=Eb6/2 8=D5/2 12=Eb5/2", // 3
            "0=F5/2 4=F4/2 6=G5/2 8=Ab5/2 10=G5/2 12=F5/2 14=Eb5/2", // 4
            "0=F4/2 4=Bb4/2 6=Eb6/2 8=D6/2 12=Eb6/2", // 5
            "0=F4/2 2=F4/2 4=F4/2 6=G5/2 8=Ab5/2 10=G5/2 12=F5/2 14=Eb5/2", // 6
            "0=Eb5/2 4=G4/2 8=D6/2 12=Eb6/2", // 7
            "0=F4/2 4=F4/2 8=D6/2 12=Bb5/2 14=Eb5/2", // 8
            "0=Ab5/2 4=Ab4/2 6=G5/2 8=G5/2 10=G5/2 12=Eb5/2", // 9
            "10=Bb3/2 12=Eb4/2 14=Bb3/2", // 10
            "0=Eb4/2 2=F4/2 4=Eb4/2 6=F4/4 10=F4/2 12=G4/2 14=G4/2", // 11
            "0=G4/2 2=F4/1 6=Eb4/2 8=F4/2 10=Eb4/2 12=D4/2 14=Eb4/2", // 12
            "0=C4/3 3=D4/7 10=Bb3/10", // 13
            "4=Bb3/3 10=C#4/2 12=Eb4/2 14=Eb4/4", // 14
            "2=D4/4 6=Eb4/4 10=D4/4 14=Eb4/6", // 15
            "7=Eb4/2 9=Bb3/2 11=Bb3/7", // 16
            "2=C4/10 12=Bb3/8", // 17
            "4=Bb3/2 6=Bb3/2 8=Eb4/2 10=Bb4/2 12=Bb4/2 14=Bb4/2", // 18
            "0=G4/3 8=Eb4/2 10=Bb4/4 14=Bb4/2", // 19
            "0=Bb4/2 3=F4/1 6=Bb4/2 8=Eb4/2 10=F4/2 12=G4/4", // 20
            "0=G4/2 2=Ab4/4 6=G4/2 8=G4/6 14=Eb4/2", // 21
            "0=Eb4/6 6=Eb4/2 8=Eb4/2 10=F4/4 14=F4/2", // 22
            "0=F4/2 2=F4/2 4=F4/3 7=F4/2 9=F4/2 11=F4/2 13=F4/2 15=F#4/2", // 23
            "3=Bb3/3 8=F#4/2 10=Ab4/4 14=Ab4/2", // 24
            "0=G4/6 6=F4/2 10=Eb4/3 14=C5/2", // 25
            "0=Eb5/4 4=Eb5/2 6=Eb5/4 10=Eb5/2 12=Bb4/2 14=Bb4/2", // 26
            "0=Bb4/2 2=Bb4/2 4=G4/2 8=G4/3 14=C5/2", // 27
            "0=D4/6 6=D5/4 10=D5/2 12=Eb4/2 14=Eb4/3", // 28
            "1=Eb4/3 6=F4/2 8=G4/2 14=G4/2", // 29
            "0=Eb4/6 6=F4/2 8=F4/2 10=F#4/4 14=G4/2", // 30
            "0=Ab4/8 8=Bb4/7", // 31
            "0=C5/4 4=C5/4 8=C5/4 12=Bb4/2 14=Bb4/7", // 32
            "14=Ab4/2", // 33
            "0=Bb4/3 4=Bb4/2 6=Bb4/2 8=Bb4/3 12=Bb4/2 14=Bb4/2", // 34
            "0=Bb4/2 2=C5/2 8=A3/1 12=C4/1 14=F4/4", // 35
            "2=Eb4/2 4=D4/2 6=D4/4 10=D4/2 12=Eb4/2 14=Eb4/2", // 36
            "0=Eb4/7", // 37
            "0=Eb5/2 2=E5/2 4=C5/2 6=Eb5/2 8=A5/2 10=G4/2 12=Eb5/2", // 38
            "0=Eb5/2 2=F#5/2 4=Ab4/2 6=Eb5/2 8=Eb5/2 10=F#4/2 12=Eb5/2 14=Eb5/2", // 39
            "10=Bb3/2 12=Bb3/2 14=Bb3/2", // 40
            "0=Eb4/3 3=D4/3 6=Eb4/3 10=Bb3/2 12=Eb4/2 14=Eb4/2", // 41
            "2=Eb4/2 4=Eb4/4 8=Eb4/3 11=F4/2 14=G4/2", // 42
            "0=G4/4 4=F4/2 6=F4/2 8=F4/3 12=D4/3", // 43
            "6=Eb4/2 8=Eb4/4 12=Eb4/2 14=Ab4/2", // 44
            "0=Bb4/1 2=Ab4/4 6=G4/2 8=Eb4/4 12=Eb4/2 14=Eb4/2", // 45
            "0=Ab4/2 2=Ab4/4 6=G4/2 8=Eb4/2 10=Eb4/2 12=Eb4/2 14=Eb4/2", // 46
            "0=Eb4/2 2=F4/3", // 47
            "6=Bb3/2 8=Eb4/2 10=Bb4/2 12=Bb4/2 14=Bb4/2", // 48
            "0=G4/2 2=G4/2 6=Bb4/2 8=Eb4/2 10=Bb4/4 14=Bb4/2", // 49
            "0=Bb4/2 2=F4/2 6=Eb4/4 10=F4/2 12=G4/4", // 50
            "0=G4/2 2=Ab4/4 6=G4/2 8=G4/6 14=Eb4/2", // 51
            "0=Eb4/8 8=Ab4/2 10=Bb4/11", // 52
            "5=Bb4/2 7=Bb4/3 10=Bb4/2 12=Bb4/2 14=Bb4/8", // 53
            "6=Bb4/2 8=G4/2 10=Ab4/2 14=Ab4/2", // 54
            "0=G4/6 6=F4/2 10=Eb4/3 14=C#5/2", // 55
            "0=Eb5/4 4=Eb5/2 6=Eb5/2 8=Eb5/2 10=F5/1 12=Bb4/2 14=Bb4/4", // 56
            "2=Bb4/2 4=G4/2 8=G4/2 14=C5/2", // 57
            "0=D5/4 4=D5/2 6=D5/8 14=Eb5/2", // 58
            "14=Bb3/2", // 59
            "0=Eb4/6 6=F4/2 8=F4/2 10=F4/2 12=G4/2 14=Ab4/10", // 60
            "8=Bb4/6 14=Bb4/1", // 61
            "0=C5/4 4=C5/3 8=C5/4 12=Bb4/2 14=Bb4/6", // 62
            "4=Eb4/2 14=Bb4/4", // 63
            "2=Ab4/2 4=Bb4/2 6=Bb4/2 8=Bb4/3 12=Bb4/2 14=Bb4/4", // 64
            "2=C5/2 4=Eb4/2", // 65
            "0=F#4/4 4=D4/2 6=D4/3 10=D4/2 12=Eb4/2 14=Eb4/8", // 66
            "", // 67
            "0=Eb5/2 2=G4/2 4=G4/2 6=Eb5/2 8=G4/2 10=G4/2 12=Eb5/2 14=G4/2", // 68
            "0=Eb5/2 4=Eb5/2 6=A5/2 8=D5/2 10=A5/2 12=Eb5/2 14=Eb5/2", // 69
            "7=A3/2 9=Eb4/2 11=D4/2 13=Eb4/3", // 70
            "0=Ab4/2 2=Bb4/3 7=Eb4/3 10=Eb4/2 12=D4/4", // 71
            "0=Eb4/2 2=D4/4 6=Eb4/2 8=Eb4/2 10=Eb4/2 12=F4/2 14=Eb4/2", // 72
            "0=Ab4/2 2=Bb4/2 4=D4/7 12=C4/4", // 73
            "0=D4/2 2=C4/2 4=D4/2 6=C4/2 8=D4/2 10=Eb4/2 12=Eb4/2 14=Eb4/2", // 74
            "0=Bb4/1 2=Bb4/4 10=Eb4/2 12=Eb4/2 14=Eb4/2", // 75
            "0=Eb4/2 2=Eb4/2 4=Eb4/2 6=Eb4/2 8=D4/2 10=Eb4/4 14=Eb4/2", // 76
            "0=Ab4/6 6=G4/4 10=Eb4/2 12=Eb4/2 14=Eb4/2", // 77
            "0=G4/2 2=Ab4/8 10=Bb4/4 14=A4/2", // 78
            "2=Eb5/2 4=Eb5/2 6=Eb5/2 8=Eb5/2 10=Bb5/2 12=Eb5/2 14=Eb5/2", // 79
            "8=Eb4/3 12=Eb4/2 14=Ab3/1", // 80
            "4=D4/2 6=Eb4/1 12=Eb4/1 15=Eb4/4", // 81
            "3=C4/3 6=Eb4/4 10=Bb4/2 12=C#4/2 14=Bb4/2", // 82
            "0=Eb4/5 6=Eb4/5 11=F4/2 15=F4/5", // 83
            "4=D4/2 6=C5/2 8=D5/2 10=Bb4/2 12=Eb4/2 14=Bb4/2", // 84
            "0=C5/2 2=D4/2 4=D4/2 6=D4/4 10=D4/2 12=Eb4/2 14=Eb4/3", // 85
            "1=Eb4/5 6=F4/2 8=G4/2 10=F4/2 12=Eb4/2 14=E4/1", // 86
            "0=B4/2 2=C5/2 4=Bb4/2 6=Bb4/2 8=Ab4/6 14=Ab4/4", // 87
            "2=Bb4/3 10=Eb4/1 13=Bb4/1", // 88
            "1=B4/3 4=C5/4 8=C5/4 12=Bb4/2 14=Bb4/2", // 89
            "0=Bb4/2 2=F#4/2 4=G4/2 6=F4/2 10=Eb4/6", // 90
            "0=Bb4/4 4=Bb4/2 6=Bb4/3 9=Bb4/3 12=Bb4/6", // 91
            "2=C5/2 4=Eb4/2", // 92
            "0=G4/3 4=D4/2 6=D4/4 10=D4/2 12=Eb4/2 14=Eb4/2", // 93
            "0=Eb4/9", // 94
            "8=Ab4/4 12=G4/2 14=Ab4/2", // 95
            "0=G4/6 6=F4/1 10=F4/2 14=D4/3", // 96
            "1=Eb4/3 4=Eb4/3 7=Eb4/5 12=Eb4/4", // 97
            "0=Ab4/8 8=G4/6 14=Eb4/2", // 98
            "0=Eb4/11 12=D4/2 14=Eb4/6", // 99
            "", // 100
            "0=F5/2 2=G4/2 4=G4/2 6=G5/2 8=Ab5/2 10=G4/2 12=F5/2 14=F4/2", // 101
            "0=Eb5/2 2=F4/2 4=D5/2 6=F4/2 8=F4/2 10=F4/2 12=F4/2 14=F4/2", // 102
            "0=F4/2 2=D5/2 4=F4/2 6=F4/2 8=F4/2 10=F4/2 12=F4/2 14=F4/2", // 103
            "0=Eb5/2 2=G4/2 4=G4/2 6=G4/2 8=G4/2 10=G4/2 12=Eb5/2 14=G4/2", // 104
            "0=F5/2 2=G4/2 4=G4/2 6=G5/2 8=Ab5/2 10=G5/2 12=F5/2 14=Eb5/2", // 105
            "0=Eb5/2 2=Eb5/2 4=Eb5/2 6=Eb5/2 8=Eb5/2 10=Eb5/2 12=Eb5/2 14=Eb5/2", // 106
            "0=D5/2 2=D5/2 4=D5/2 6=D5/2 8=D5/2 10=D5/2 12=Bb4/2 14=Bb4/2", // 107
        };

        [NoAutoStaticsCleanup] // 바뀌지 않는 악보 표
        private static readonly string[] DawnDrums =
        {
            "................", // 1
            "..........KKS...", // 2
            "h...S.K.h...S...", // 3
            "K..hS.K.K.K.S.h.", // 4
            "K..hS.h.KK..S.K.", // 5
            "K..hS.K.K.K.S.h.", // 6
            "K...S...K.K.S...", // 7
            "K...S...K.K.S...", // 8
            "h.K.S.h.K.K.S.K.", // 9
            "K.h.S.h.h.K.S...", // 10
            "K...S...K...S...", // 11
            "K...S...K...S.h.", // 12
            "K...S...K...S...", // 13
            "K...S...K...S...", // 14
            "K...S...K...S...", // 15
            "K...S...K...S...", // 16
            "K...S...K...S...", // 17
            "K...S.h.K...S...", // 18
            "K...S...K.K.S.K.", // 19
            "..K.S.h.K.K.S...", // 20
            "K...S...K...S.K.", // 21
            "K.h.S.K.h.h.S.h.", // 22
            "h...S.h.K.K.S.K.", // 23
            "h...S.h.........", // 24
            "K...S...K...S...", // 25
            "K...S.h.K.h.S...", // 26
            "K...S.K.K...S.h.", // 27
            "K.K.S.h.K.K.S.K.", // 28
            "K...S.K.K.K.S.K.", // 29
            "K.K.S.K.K.K.S.K.", // 30
            "K.K.S.K.K.K.S.K.", // 31
            "K.K.S.K.K.K.S...", // 32
            "K...S.K.K.K.S.h.", // 33
            "K.K.SKh.K...S...", // 34
            "K.h.S...K.h.S...", // 35
            "K...S.h.K.K.S.K.", // 36
            "K...S.K.K.K.S.K.", // 37
            "K..hS.K.K.K.S...", // 38
            "K.K.S.K.K.K.S.K.", // 39
            "K.K.S.K.K.K.S.K.", // 40
            "KK..S.K.K...SKh.", // 41
            "K.K.S...K.K.S...", // 42
            "K...S.h.K...S.h.", // 43
            "K.h.S...K.K.S.h.", // 44
            "K.h.S.h.K.h.S.h.", // 45
            "K.h.S...K.h.S...", // 46
            "K.K.S.K.K.K.S.K.", // 47
            "K.K.S.K.K.K.S.K.", // 48
            "K..KK.K.h.....K.", // 49
            "K..K..K.h.K.S.K.", // 50
            "K.K.S.K.K...S.h.", // 51
            "K.h.S.h.K.h.S.h.", // 52
            "K.h.S...K.h.S.h.", // 53
            "K.h.S...........", // 54
            "K.K.S.K.K.K.S...", // 55
            "K.K.S.h.K.h.S...", // 56
            "K.K.S.K.K.h.S.h.", // 57
            "K.K.S.K.K.K.S.K.", // 58
            "K.K.S.K.K.K.S.K.", // 59
            "K.K.S.K.K.K.S.K.", // 60
            "K.K.S.K.K.K.S.K.", // 61
            "K.K.S.K.K.h.S.K.", // 62
            "K...S...K...S.h.", // 63
            "K.h.S.h.K.K.S...", // 64
            "K.K.S.K.K.K.S.K.", // 65
            "K.K.S.K.K.K.S.K.", // 66
            "K..KS.K.K.K.S.K.", // 67
            "K..KS.K.K.K.S.K.", // 68
            "K.K.S.K.K.K.S.h.", // 69
            "K.K.S...K...S.h.", // 70
            "K...S...K...S...", // 71
            "K...S...K...S...", // 72
            "K...S...K...S...", // 73
            "K...S...K...S...", // 74
            "K...S...K...S...", // 75
            "K...S...K...S...", // 76
            "K...S...K...S...", // 77
            "K...S...K...S.h.", // 78
            "K...S...K...S.h.", // 79
            "K...S.h.K.h.S.h.", // 80
            "K.......h.......", // 81
            "K.K.S.K.K.K.S.K.", // 82
            "K.K.S.K.K.K.S.K.", // 83
            "K.K.S.h.K.h.S.K.", // 84
            "K.K.S.K.K.K.S.K.", // 85
            "K.K.S.K.K.K.S.K.", // 86
            "K.K.S.K.K.K.S.K.", // 87
            "K.K.S.K.K.K.S.K.", // 88
            "K.K.S.K.K.K.S.K.", // 89
            "K.K.S.K.K.K.S.K.", // 90
            "K.K.S.K.K.K.S.K.", // 91
            "K.K.S.K.K.K.S.K.", // 92
            "K.K.S.K.K.K.S.K.", // 93
            "K...S.h.K...S...", // 94
            "K...S.hhK...S.h.", // 95
            "K...S...K...S...", // 96
            "K...S...K...S...", // 97
            "................", // 98
            "..............h.", // 99
            "K.K.S.K.K.K.S.K.", // 100
            "K.K.S.K.K.K.S.K.", // 101
            "K.K.S.K.K.K.S.K.", // 102
            "K.K.S.K.K.K.S.K.", // 103
            "K.K.S.K.K.K.S.K.", // 104
            "K.K.S.K.K.K.S.K.", // 105
            "K...S.......S...", // 106
            "....S...h...S.h.", // 107
        };

        [NoAutoStaticsCleanup] // 바뀌지 않는 악보 표
        private static readonly string[] DawnBass =
        {
            "0=Eb2/4 8=Eb2/4", // 1
            "0=Eb2/4 8=E1/4 12=E1/2", // 2
            "0=Eb1/4 4=Eb1/2 6=Eb1/2 8=Eb1/4 12=Eb1/2", // 3
            "0=Eb1/4 4=Eb1/2 6=Eb1/2 8=Eb1/4 14=Eb1/2", // 4
            "0=D2/4 4=D2/2 8=D2/4 12=D2/2 14=D2/2", // 5
            "0=D2/4 4=D2/2 6=D2/2 8=D2/4 12=D2/2", // 6
            "0=C2/4 4=C2/2 8=C2/4 12=C2/2", // 7
            "0=Bb1/4 4=Bb1/2 8=Bb1/4", // 8
            "0=Ab2/4 4=Ab2/2 8=Ab2/4 14=Ab2/2", // 9
            "0=Ab2/4 4=Ab2/2 8=Ab2/4", // 10
            "0=Eb2/4 4=Eb2/2 8=Eb2/4 12=Eb2/2", // 11
            "0=Eb2/4 4=Eb2/2 8=Eb2/4 12=Eb2/2", // 12
            "0=Bb1/4 4=Bb1/2 8=Bb1/4 12=Bb1/2", // 13
            "0=Bb1/4 4=Bb1/2 8=Bb1/4 12=Bb1/2", // 14
            "0=C2/4 4=C2/2 8=C2/4 12=C2/2", // 15
            "0=C2/4 4=C2/2 8=C2/4 12=C2/2", // 16
            "0=Ab2/4 4=Ab2/2 8=Ab1/4 12=Ab1/2", // 17
            "0=Ab2/4 4=Ab2/2 8=Ab2/4 12=Ab2/2", // 18
            "0=C2/4 8=C2/4 14=C2/2", // 19
            "0=Bb1/4 8=Bb1/4", // 20
            "0=Ab2/4 4=Ab2/2 8=Ab2/4 14=Ab2/2", // 21
            "0=Ab2/4 4=Ab2/2 6=Ab2/2 8=Ab2/4 12=Ab2/2", // 22
            "0=C#2/4 8=Eb2/4 14=Eb2/2", // 23
            "0=A2/4 8=B1/4", // 24
            "0=Eb2/4 4=Eb2/2 8=Eb2/4 12=Eb2/2", // 25
            "0=Eb2/4 4=Eb2/2 8=Eb2/4 12=Eb2/2", // 26
            "0=Bb1/4 4=Bb1/2 6=Bb1/2 8=Bb1/4 12=Bb1/2", // 27
            "0=Bb1/4 4=Bb1/2 8=Bb1/4 12=Bb1/2 14=Bb1/2", // 28
            "0=C2/4 4=C2/2 6=C2/2 8=C2/4 12=C2/2 14=C2/2", // 29
            "0=C2/4 4=C2/2 6=C2/2 8=C2/4 12=C2/2 14=C2/2", // 30
            "0=Ab1/4 6=Ab1/2 8=Ab2/4 12=Ab2/2 14=Ab2/2", // 31
            "0=Ab1/4 6=Ab1/2 8=Ab1/4 14=Ab1/2", // 32
            "0=Eb2/4 4=Eb2/2 6=Eb2/2 8=Eb2/4", // 33
            "0=Eb2/4 8=Eb2/4", // 34
            "0=Bb1/4 4=Bb1/2 8=Bb1/4 12=Bb1/2", // 35
            "0=Bb1/4 4=Bb1/2 8=Bb1/4 14=Bb1/2", // 36
            "0=C2/4 4=C2/2 6=C2/2 8=C2/4 14=C2/2", // 37
            "0=C2/4 4=C2/2 6=C2/2 8=C2/4", // 38
            "0=Ab1/4 4=Ab1/2 6=Ab1/2 8=Ab2/4 14=Ab2/2", // 39
            "0=Ab1/4 6=Ab1/2 8=Ab1/4 14=Ab1/2", // 40
            "0=Eb2/4 6=Eb2/2 8=Eb2/4", // 41
            "0=Eb2/4 4=Eb2/2 8=Eb2/4 12=Eb2/2", // 42
            "0=Bb1/4 4=Bb1/2 8=Bb1/4 12=Bb1/2", // 43
            "0=Bb1/4 4=Bb1/2 8=Bb1/4", // 44
            "0=C2/4 4=C2/2 8=C2/4 12=C2/2", // 45
            "0=C2/4 4=C2/2 8=C2/4 12=C2/2", // 46
            "0=Ab1/4 4=Ab1/2 6=Ab1/2 8=Ab1/4 12=Ab1/2 14=Ab1/2", // 47
            "0=Ab1/4 4=Ab1/2 6=Ab1/2 8=Ab1/4 14=Ab1/2", // 48
            "0=C2/4 6=C2/2 8=D2/4 14=D2/2", // 49
            "0=Eb1/4 6=Eb1/2 8=C2/4 14=C2/2", // 50
            "0=Ab2/4 4=Ab2/2 6=Ab2/2 8=Ab2/4 12=Ab2/2", // 51
            "0=Ab2/4 4=Ab2/2 8=Ab2/4 12=Ab2/2", // 52
            "0=Ab2/4 4=Ab2/2 8=Ab2/4 12=Ab2/2", // 53
            "0=Ab2/4 4=Ab2/2 6=Ab2/2 8=Ab2/4", // 54
            "0=Eb2/4 6=Eb2/2 8=Eb2/4", // 55
            "0=Eb2/4 8=Eb2/4 12=Eb2/2", // 56
            "0=Bb1/4 4=Bb1/2 6=Bb1/2 8=Bb1/4 12=Bb1/2 14=Bb1/2", // 57
            "0=Bb1/4 6=Bb1/2 8=Bb1/4 14=Bb1/2", // 58
            "0=C2/4 4=C2/2 6=C2/2 8=C2/4 12=C2/2 14=C2/2", // 59
            "0=C2/4 4=C2/2 6=C2/2 8=C2/4 12=C2/2 14=C2/2", // 60
            "0=Ab2/4 6=Ab2/2 8=Ab2/4 14=Ab2/2", // 61
            "0=Ab2/4 6=Ab2/2 8=Ab2/4 12=Ab2/2 14=Ab2/2", // 62
            "0=Eb2/4 4=Eb2/2 6=Eb2/2 8=Eb2/4", // 63
            "0=Eb2/4 4=Eb2/2 8=Eb2/4", // 64
            "0=Bb1/4 4=Bb1/2 6=Bb1/2 8=Bb1/4 12=Bb1/2 14=Bb1/2", // 65
            "0=Bb1/4 4=Bb1/2 6=Bb1/2 8=Eb1/4 12=Eb1/2 14=Eb1/2", // 66
            "0=C2/4 4=C2/2 6=C2/2 8=C2/4 12=C2/2 14=C2/2", // 67
            "0=C2/4 6=C2/2 8=C2/4 14=C2/2", // 68
            "0=Ab2/4 4=Ab2/2 6=Ab2/2 8=Ab1/4", // 69
            "0=Ab1/4 8=Ab1/4", // 70
            "0=Eb2/4 4=Eb2/2 8=C2/4 12=C2/2", // 71
            "0=E1/4 4=E1/2 8=C2/4 12=C2/2", // 72
            "0=Eb1/4 4=Eb1/2 8=E1/4 12=E1/2", // 73
            "0=E1/4 4=E1/2 8=Eb2/4 12=Eb2/2", // 74
            "0=F2/4 4=F2/2 8=F2/4 12=F2/2", // 75
            "0=F2/4 4=F2/2 8=F1/4 12=F1/2", // 76
            "0=Ab2/4 4=Ab2/2 8=Ab2/4 12=Ab2/2", // 77
            "0=Ab2/4 4=Ab2/2 8=Ab2/4 12=Ab2/2", // 78
            "0=Ab2/4 4=Ab2/2 8=Ab2/4 12=Ab2/2", // 79
            "0=Ab2/4 4=Ab2/2 8=Ab2/4 12=Ab2/2", // 80
            "0=Ab1/4 8=D2/4", // 81
            "0=Eb1/4 6=Eb1/2 8=Eb1/4 14=Eb1/2", // 82
            "0=Eb1/4 6=Eb1/2 8=Eb1/4 14=Eb1/2", // 83
            "0=Bb1/4 4=Bb1/2 8=Bb1/4 12=Bb1/2 14=Bb1/2", // 84
            "0=Bb1/4 4=Bb1/2 6=Bb1/2 8=Bb1/4 12=Bb1/2 14=Bb1/2", // 85
            "0=C2/4 4=C2/2 6=C2/2 8=C2/4 12=C2/2 14=C2/2", // 86
            "0=C2/4 4=C2/2 6=C2/2 8=C2/4 12=C2/2 14=C2/2", // 87
            "0=Ab1/4 6=Ab1/2 8=Ab1/4 14=Ab1/2", // 88
            "0=Ab1/4 6=Ab1/2 8=Ab2/4 12=Ab2/2 14=Ab2/2", // 89
            "0=Eb1/4 6=Eb1/2 8=Eb2/4 14=Eb2/2", // 90
            "0=Eb2/4 6=Eb2/2 8=Eb2/4 14=Eb2/2", // 91
            "0=Bb1/4 6=Bb1/2 8=Bb1/4 14=Bb1/2", // 92
            "0=Bb1/4 6=Bb1/2 8=Bb1/4 14=Bb1/2", // 93
            "0=F1/4 4=F1/2 8=F1/4 12=F1/2", // 94
            "0=F1/4 4=F1/2 8=F1/4 12=F1/2", // 95
            "0=Ab2/4 4=Ab2/2 8=Ab2/4 12=Ab2/2", // 96
            "0=Ab2/4 4=Ab2/2 8=Ab2/4 12=Ab2/2", // 97
            "0=Ab2/4 8=Ab2/4", // 98
            "0=Ab2/4 8=Eb2/4", // 99
            "0=Eb1/4 6=Eb1/2 8=Eb1/4 14=Eb1/2", // 100
            "0=Eb1/4 6=Eb1/2 8=Eb1/4 14=Eb1/2", // 101
            "0=Bb1/4 6=Bb1/2 8=Bb1/4 14=Bb1/2", // 102
            "0=Bb1/4 6=Bb1/2 8=Bb1/4 14=Bb1/2", // 103
            "0=C2/4 6=C2/2 8=C2/4 14=C2/2", // 104
            "0=C2/4 6=C2/2 8=C2/4 12=C2/2 14=C2/2", // 105
            "0=Ab2/4 8=Ab2/4", // 106
            "0=Ab2/4 8=Ab2/4", // 107
        };

        [NoAutoStaticsCleanup] // 바뀌지 않는 악보 표
        private static readonly string[] DawnChords =
        {
            "0=Eb4/2 8=Eb4/2", // 1
            "0=Eb4/2 12=E4/2", // 2
            "0=Eb4/2 6=Eb4/2 8=Eb4/2 12=Eb4/2", // 3
            "0=Eb4/2 6=Eb4/2 8=Eb4/2 10=Eb4/2 12=Eb4/2", // 4
            "0=D4/2 6=D4/2 8=D4/2 12=D4/2", // 5
            "0=D4/2 4=D4/2 8=D4/2 12=D4/2 14=D4/2", // 6
            "0=C4/2 8=C4/2 12=C4/2", // 7
            "12=Bb4/2", // 8
            "0=Ab4/2 12=Ab4/2", // 9
            "2=Ab4/2 6=Ab4/2 8=Ab4/2 12=Ab4/2", // 10
            "4=Eb4/2 8=Eb4/2 12=Eb4/2", // 11
            "0=Eb4/2 4=Eb4/2 8=Eb4/2 12=Eb4/2", // 12
            "0=Bb4/2 4=Bb4/2 8=Bb4/2 12=Bb4/2", // 13
            "0=Bb4/2 4=Bb4/2 8=Bb4/2 12=Bb4/2", // 14
            "0=C4/2 4=C4/2 8=C4/2 12=C4/2", // 15
            "0=C4/2 4=C4/2 8=C4/2 12=C4/2", // 16
            "0=Ab4/2 4=Ab4/2 8=Ab4/2 12=Ab4/2", // 17
            "0=Ab4/2 4=Ab4/2 8=Ab4/2 12=Ab4/2", // 18
            "0=C4/2 4=C4/2 8=C4/2 10=C4/2 12=C4/2 14=C4/2", // 19
            "4=Bb4/2 8=Bb4/2 12=Bb4/2", // 20
            "0=Ab4/2 4=Ab4/2 8=Ab4/2 10=Ab4/2 12=Ab4/2", // 21
            "0=Ab4/2 2=Ab4/2 4=Ab4/2 6=Ab4/2 8=Ab4/2 10=Ab4/2 12=Ab4/2 14=Ab4/2", // 22
            "0=C#4/2 4=C#4/2 6=C#4/2 8=Eb4/2 12=Eb4/2", // 23
            "0=A4/2 2=A4/2 4=A4/2 6=A4/2", // 24
            "0=Eb4/2 4=Eb4/2 8=Eb4/2 12=Eb4/2", // 25
            "4=Eb4/2 8=Eb4/2 12=Eb4/2", // 26
            "0=Bb4/2 4=Bb4/2 8=Bb4/2 12=Bb4/2", // 27
            "0=Bb4/2 4=Bb4/2 8=Bb4/2 12=Bb4/2", // 28
            "0=C4/2 4=C4/2 8=C4/2 12=C4/2", // 29
            "0=C4/2 4=C4/2 8=C4/2 12=C4/2", // 30
            "0=Ab4/2 4=Ab4/2 8=Ab4/2 12=Ab4/2", // 31
            "0=Ab4/2 4=Ab4/2 12=Ab4/2", // 32
            "0=Eb4/2 4=Eb4/2 8=Eb4/2 12=Eb4/2", // 33
            "0=Eb4/2 4=Eb4/2 8=Eb4/2 12=Eb4/2", // 34
            "0=Bb4/2 4=Bb4/2 8=Bb4/2 12=Bb4/2", // 35
            "0=Bb4/2 4=Bb4/2 8=Bb4/2 12=Bb4/2", // 36
            "0=C4/2 4=C4/2 6=C4/2 10=C4/2 12=C4/2", // 37
            "0=C4/2 4=C4/2 6=C4/2 10=C4/2 12=C4/2", // 38
            "0=Ab4/2 4=Ab4/2 6=Ab4/2 8=Ab4/2 12=Ab4/2 14=Ab4/2", // 39
            "0=Ab4/2 2=Ab4/2 4=Ab4/2 6=Ab4/2 8=Ab4/2 12=Ab4/2", // 40
            "0=Eb4/2 4=Eb4/2 8=Eb4/2 10=Eb4/2 12=Eb4/2", // 41
            "0=Eb4/2 4=Eb4/2 6=Eb4/2 8=Eb4/2 12=Eb4/2 14=Eb4/2", // 42
            "0=Bb4/2 4=Bb4/2 8=Bb4/2 12=Bb4/2", // 43
            "0=Bb4/2 4=Bb4/2 8=Bb4/2 12=Bb4/2", // 44
            "0=C4/2 4=C4/2 8=C4/2 12=C4/2", // 45
            "0=C4/2 4=C4/2 8=C4/2 12=C4/2", // 46
            "0=Ab4/2 4=Ab4/2 8=Ab4/2 12=Ab4/2", // 47
            "0=Ab4/2 4=Ab4/2 8=Ab4/2 12=Ab4/2", // 48
            "0=C4/2 6=C4/2 8=D4/2 14=D4/2", // 49
            "0=Eb4/2 6=Eb4/2 8=C4/2 10=C4/2 12=C4/2 14=C4/2", // 50
            "0=Ab4/2 4=Ab4/2 6=Ab4/2 8=Ab4/2 10=Ab4/2 12=Ab4/2 14=Ab4/2", // 51
            "0=Ab4/2 2=Ab4/2 4=Ab4/2 6=Ab4/2 8=Ab4/2 10=Ab4/2 12=Ab4/2 14=Ab4/2", // 52
            "0=Ab4/2 4=Ab4/2 6=Ab4/2 8=Ab4/2 10=Ab4/2 12=Ab4/2 14=Ab4/2", // 53
            "0=Ab4/2 2=Ab4/2 4=Ab4/2 6=Ab4/2", // 54
            "0=Eb4/2 4=Eb4/2 8=Eb4/2 12=Eb4/2", // 55
            "0=Eb4/2 4=Eb4/2 8=Eb4/2 12=Eb4/2", // 56
            "0=Bb4/2 4=Bb4/2 8=Bb4/2 12=Bb4/2", // 57
            "0=Bb4/2 4=Bb4/2 8=Bb4/2 12=Bb4/2", // 58
            "0=C4/2 4=C4/2 8=C4/2 12=C4/2", // 59
            "0=C4/2 4=C4/2 8=C4/2 12=C4/2", // 60
            "0=Ab4/2 4=Ab4/2 8=Ab4/2 12=Ab4/2", // 61
            "0=Ab4/2 4=Ab4/2 8=Ab4/2 12=Ab4/2", // 62
            "0=Eb4/2 4=Eb4/2 8=Eb4/2 12=Eb4/2", // 63
            "0=Eb4/2 4=Eb4/2 12=Eb4/2", // 64
            "0=Bb4/2 4=Bb4/2 8=Bb4/2 12=Bb4/2", // 65
            "0=Bb4/2 4=Bb4/2 8=Eb4/2 12=Eb4/2", // 66
            "0=C4/2 4=C4/2 6=C4/2 8=C4/2 10=C4/2 12=C4/2", // 67
            "0=C4/2 4=C4/2 6=C4/2 8=C4/2 10=C4/2 12=C4/2", // 68
            "0=Ab4/2 4=Ab4/2 8=Ab4/2 10=Ab4/2 12=Ab4/2 14=Ab4/2", // 69
            "0=Ab4/2 2=Ab4/2 4=Ab4/2 6=Ab4/2 8=Ab4/2 10=Ab4/2 12=Ab4/2 14=Ab4/2", // 70
            "0=Eb4/2 4=Eb4/2 8=C4/2 12=C4/2", // 71
            "0=E4/2 4=E4/2 8=C4/2 12=C4/2", // 72
            "0=Eb4/2 4=Eb4/2 8=E4/2 12=E4/2", // 73
            "0=E4/2 4=E4/2 8=Eb4/2 12=Eb4/2", // 74
            "0=F4/2 4=F4/2 8=F4/2 12=F4/2", // 75
            "0=F4/2 4=F4/2 8=F4/2 12=F4/2", // 76
            "0=Ab4/2 4=Ab4/2 8=Ab4/2 12=Ab4/2", // 77
            "0=Ab4/2 4=Ab4/2 8=Ab4/2 12=Ab4/2", // 78
            "0=Ab4/2 2=Ab4/2 4=Ab4/2 8=Ab4/2 10=Ab4/2 12=Ab4/2", // 79
            "0=Ab4/2 2=Ab4/2 4=Ab4/2 6=Ab4/2 8=Ab4/2 10=Ab4/2 12=Ab4/2 14=Ab4/2", // 80
            "0=Ab4/2", // 81
            "0=Eb4/2 4=Eb4/2 8=Eb4/2 12=Eb4/2", // 82
            "0=Eb4/2 4=Eb4/2 8=Eb4/2 12=Eb4/2", // 83
            "0=Bb4/2 4=Bb4/2 8=Bb4/2 12=Bb4/2", // 84
            "0=Bb4/2 4=Bb4/2 8=Bb4/2 12=Bb4/2", // 85
            "0=C4/2 4=C4/2 8=C4/2 12=C4/2", // 86
            "0=C4/2 4=C4/2 8=C4/2 12=C4/2", // 87
            "0=Ab4/2 4=Ab4/2 8=Ab4/2 12=Ab4/2", // 88
            "0=Ab4/2 4=Ab4/2 8=Ab4/2 10=Ab4/2 12=Ab4/2 14=Ab4/2", // 89
            "0=Eb4/2 4=Eb4/2 8=Eb4/2 12=Eb4/2", // 90
            "0=Eb4/2 4=Eb4/2 8=Eb4/2 12=Eb4/2", // 91
            "0=Bb4/2 4=Bb4/2 8=Bb4/2 12=Bb4/2", // 92
            "0=Bb4/2 4=Bb4/2 8=Bb4/2 10=Bb4/2 12=Bb4/2 14=Bb4/2", // 93
            "0=F4/2 4=F4/2 6=F4/2 8=F4/2 12=F4/2", // 94
            "0=F4/2 4=F4/2 6=F4/2 8=F4/2 12=F4/2", // 95
            "0=Ab4/2 4=Ab4/2 8=Ab4/2 10=Ab4/2 12=Ab4/2 14=Ab4/2", // 96
            "0=Ab4/2 2=Ab4/2 4=Ab4/2 6=Ab4/2 8=Ab4/2 10=Ab4/2 12=Ab4/2", // 97
            "", // 98
            "", // 99
            "0=Eb4/2 4=Eb4/2 8=Eb4/2 12=Eb4/2", // 100
            "0=Eb4/2 4=Eb4/2 8=Eb4/2 12=Eb4/2", // 101
            "0=Bb4/2 4=Bb4/2 8=Bb4/2 12=Bb4/2", // 102
            "0=Bb4/2 4=Bb4/2 8=Bb4/2 12=Bb4/2", // 103
            "0=C4/2 4=C4/2 8=C4/2 12=C4/2", // 104
            "0=C4/2 4=C4/2 8=C4/2 10=C4/2 12=C4/2 14=C4/2", // 105
            "0=Ab4/2 4=Ab4/2 6=Ab4/2 8=Ab4/2 10=Ab4/2 12=Ab4/2 14=Ab4/2", // 106
            "0=Ab4/2 2=Ab4/2 4=Ab4/2 6=Ab4/2 8=Ab4/2 10=Ab4/2 12=Ab4/2 14=Ab4/2", // 107
        };

        [NoAutoStaticsCleanup] // 바뀌지 않는 악보 표
        private static readonly string[] DawnSparkle =
        {
            "", // 1
            "10=Bb5/2 14=Bb5/2", // 2
            "6=Eb6/2", // 3
            "6=G5/2 10=G5/2 14=Eb6/2", // 4
            "6=Eb6/2", // 5
            "2=F5/2 6=G5/2 10=G5/2 14=Eb6/2", // 6
            "", // 7
            "14=Eb6/2", // 8
            "6=G5/2 10=G5/2", // 9
            "0=Bb5/2 2=Eb6/2 4=Eb6/2 6=Eb6/2 8=Eb6/2", // 10
            "", // 11
            "4=F6/2", // 12
            "", // 13
            "8=F5/2", // 14
            "", // 15
            "", // 16
            "", // 17
            "", // 18
            "4=C6/2", // 19
            "", // 20
            "", // 21
            "", // 22
            "", // 23
            "", // 24
            "", // 25
            "", // 26
            "12=F5/2", // 27
            "", // 28
            "12=G5/2", // 29
            "", // 30
            "", // 31
            "", // 32
            "6=Ab5/2 8=Bb5/2 10=G5/2 12=Eb6/2", // 33
            "", // 34
            "10=G5/2", // 35
            "", // 36
            "8=G5/2 10=G5/2 12=Eb6/2", // 37
            "2=E6/2 6=Eb6/2 10=G5/2", // 38
            "2=F#6/2 6=Eb6/2 10=F#5/2 14=Eb6/2", // 39
            "0=Ab5/2 2=Ab5/2 4=G5/2 6=G5/2 8=Bb5/2", // 40
            "", // 41
            "", // 42
            "", // 43
            "0=F5/2 2=F5/2 4=F5/2", // 44
            "", // 45
            "", // 46
            "6=Eb6/2 8=Eb6/2 10=F5/2 12=Eb6/2 14=F6/2", // 47
            "0=Eb6/2 2=Eb6/2 4=Eb6/2", // 48
            "", // 49
            "", // 50
            "", // 51
            "", // 52
            "", // 53
            "", // 54
            "", // 55
            "", // 56
            "12=F5/2", // 57
            "", // 58
            "4=G5/2 6=G5/2 8=D6/2 10=G5/2 12=G5/2", // 59
            "", // 60
            "", // 61
            "", // 62
            "8=F6/2 10=G5/2 12=G5/2", // 63
            "", // 64
            "8=F5/2 10=G5/2 12=F5/2 14=F5/2", // 65
            "", // 66
            "8=G5/2 10=G5/2 12=G5/2", // 67
            "2=G5/2 6=Eb6/2 10=G5/2 14=G5/2", // 68
            "6=A5/2 10=A5/2 14=Eb6/2", // 69
            "0=Eb6/2 2=A5/2 4=A5/2", // 70
            "", // 71
            "", // 72
            "", // 73
            "", // 74
            "8=G5/2", // 75
            "", // 76
            "", // 77
            "", // 78
            "2=Eb6/2 6=Eb6/2 10=Bb5/2 14=Eb6/2", // 79
            "0=Eb6/2 2=Eb6/2 4=Eb6/2 6=Eb6/2", // 80
            "0=D6/2 8=D6/2", // 81
            "", // 82
            "", // 83
            "", // 84
            "", // 85
            "", // 86
            "", // 87
            "6=Ab5/2 8=Eb6/2", // 88
            "", // 89
            "", // 90
            "", // 91
            "8=F5/2 10=F5/2 12=F5/2 14=F5/2", // 92
            "", // 93
            "12=Eb6/2 14=Eb6/2", // 94
            "0=Eb6/2 4=Eb6/2 6=Eb6/2", // 95
            "8=Eb6/2", // 96
            "", // 97
            "", // 98
            "", // 99
            "6=G5/2 8=G5/2 10=G5/2 12=Eb6/2 14=G5/2", // 100
            "2=G5/2 6=G5/2 10=G5/2 14=F5/2", // 101
            "2=F5/2 6=F5/2 10=F5/2 14=F5/2", // 102
            "2=D6/2 6=F5/2 10=F5/2 14=F5/2", // 103
            "2=G5/2 6=G5/2 10=G5/2 14=G5/2", // 104
            "2=G5/2 6=G5/2 10=G5/2 14=Eb6/2", // 105
            "2=Eb6/2 6=Eb6/2 10=Eb6/2 14=Eb6/2", // 106
            "2=D6/2 6=D6/2 10=D6/2 14=Bb5/2", // 107
        };
    }
}
