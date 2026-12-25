// 역할: 하모니 밴드 완성곡 악보(손으로 작곡한 곡). 라비 편성(파트 다섯)에 맞춰 처음부터 끝까지 만든 곡을 적는다.
// 붙이는 곳: 없음 (엔진 없는 작곡 데이터). 미리듣기 도구(tools/AudioPreview, "bandscore")가 WAV로 뽑는다.
// 왜: 작업 방식이 바뀌었다 — 먼저 라비에 맞춘 완성곡을 만들고(완성도 우선), 그 곡을 바탕으로 공연 악보·놀이를 만든다.
//     조합식 편곡(BandArranger)은 이 완성곡들에서 규칙을 배워 다듬는다.
// 공연에서: 곡은 파트마다 갈래 소리(stem)로 미리 만들어 함께 튼다(SoundBank). 무대에 선 라비의 파트만 악보가 되고,
//     놓치면 그 파트 갈래만 작아진다. 라비가 없는 파트는 그대로 울려서 언제나 완성곡 느낌이 난다.
using System;
using System.Collections.Generic;
using BrambleSong.Logic.Sound;
using Unity.Scripting.LifecycleManagement;

namespace BrambleSong.Logic
{
    /// <summary>완성곡 하나: 소리 곡(Song)과 파트별 악보(어느 라비 파트가 어느 음을 내는지).</summary>
    public sealed class BandScore
    {
        public string Id;
        public string TitleKo;
        public Song Song;
        public readonly Dictionary<BandPart, List<Part>> Parts = new Dictionary<BandPart, List<Part>>();
        /// <summary>박 위치별 화음(무대 곡 표 BandSong을 만들 때 마디 화음으로 쓴다).</summary>
        public readonly List<ChordSpan> Chords = new List<ChordSpan>();
        /// <summary>파트별 갈래 소리 키(BandPart 번호 순). 공연 중 글자를 합치지 않게 미리 만든다(성능 규칙).</summary>
        public string[] StemKeys;
        /// <summary>녹음 한 파일로 트는 곡이면 그 파일 이름(SongRecordings 폴더), 아니면 null. 녹음 곡은 파트 갈래가 없다.</summary>
        public string RecordingFile;
        public bool IsRecording { get { return RecordingFile != null; } }
        /// <summary>
        /// 조용한 부분이 긴 녹음 곡이면 true: 음질을 더 높여 가져온다(SoundCategory.BandRecordingFine, 용량은 두 배쯤).
        /// 켜는 곡의 SongRecordings 파일도 아주 높은 음질(ffmpeg -q:a 10)로 만들어 둔다.
        /// </summary>
        public bool FineSound;
        /// <summary>
        /// 노트를 놓치면 그 파트 소리를 줄일지. 녹음 곡은 한 파일이라 노래까지 통째로 작아져 먹먹하게 들린다(친구 테스트 소감). 놓침 소리로만 알린다.
        /// </summary>
        public bool DucksOnMiss { get { return !IsRecording; } }
        /// <summary>박의 어디에서 뒷박이 울리는지(BandSwing). 0.5 = 고르게, 2/3 = 재즈처럼 끄는 박.</summary>
        public double Swing = BandSwing.Straight;
        /// <summary>8분(한 칸)의 어디에서 16분 뒷칸이 울리는지. 0.5 = 고르게, 0.585 = 펑크처럼 살짝 끄는 16분. Swing과 함께 쓰지 않는다.</summary>
        public double SixteenthSwing = BandSwing.Straight;
        /// <summary>빠르기가 흔들리는 녹음 곡이면 마디 시각 표, 고른 곡이면 null.</summary>
        public BandTempoMap Tempo;
        /// <summary>노래를 부르는 순간에 맞춘 치는 음(BandGuideChart). 없으면 null이고 마디 표에서 고른다. Tempo가 있는 곡에만 쓴다.</summary>
        public List<BandGuideNote> Guide;
        /// <summary>
        /// Guide로 만든 노트의 길을 가락의 오르내림에 맞춘다(BandMelodyLanes): 음이 오르면 오른쪽, 내리면 왼쪽, 같은 음은 같은 길.
        /// 짧게 끄는 음도 홀드가 된다. 곡마다 켜는 까닭은 이미 쳐 본 곡의 악보를 말없이 바꾸지 않기 위해서다.
        /// </summary>
        public bool FollowsMelody;
        /// <summary>BandSong.HalfTime으로 넘어간다.</summary>
        public bool HalfTime;
        /// <summary>그 파트의 소리를 내는 갈래 자리. 녹음 곡은 어느 파트든 0번 하나.</summary>
        public int StemIndex(int part) { return IsRecording ? 0 : part; }

        public Part Add(BandPart part, Voice voice, float gain, float pan = 0f, float reverb = 0.25f)
        {
            var p = Song.NewPart(voice, gain, pan, reverb);
            p.Humanize = 0.006; // 기계처럼 딱딱하지 않게 아주 조금
            List<Part> list;
            if (!Parts.TryGetValue(part, out list)) Parts[part] = list = new List<Part>();
            list.Add(p);
            return p;
        }
    }

    public static partial class BandScoreBook
    {
        /// <summary>갈래 소리 순서(BandPart 번호 순).</summary>
        public static readonly BandPart[] StemParts = { BandPart.Rhythm, BandPart.Bass, BandPart.Harmony, BandPart.Melody, BandPart.Sparkle };

        [NoAutoStaticsCleanup] // 한 번 만들면 바뀌지 않는 곡 표라 빠른 Play(도메인 다시 읽기 끔)에서 남아도 된다
        private static Dictionary<BandSongId, BandScore> all;

        /// <summary>완성곡이 있는 무대 곡이면 그 악보, 아니면 null(옛 조합식 곡).</summary>
        public static BandScore Get(BandSongId id)
        {
            if (all == null)
            {
                all = new Dictionary<BandSongId, BandScore>();
                all[BandSongId.Festival] = Finish(UseRecordedSongs ? VillageFairRecorded() : VillageFair());
                all[BandSongId.MoonLullaby] = Finish(MoonLullaby());
                all[BandSongId.ForestRun] = Finish(ForestRun());
                all[BandSongId.RainyTeahouse] = Finish(UseRecordedSongs ? RainyTeahouseSong() : RainyTeahouse());
                all[BandSongId.MarketGroove] = Finish(UseRecordedSongs ? VelvetShuffleSong() : MarketGroove());
                all[BandSongId.HillMarch] = Finish(HillMarch());
                all[BandSongId.HomeFields] = Finish(HomeFields());
                all[BandSongId.RoundSong] = Finish(UseRecordedSongs ? RoundSinging() : RoundSong());
                all[BandSongId.StarSolo] = Finish(StarSolo());
                all[BandSongId.FirstStage] = Finish(UseRecordedSongs ? FirstStageSong() : FirstStage());
                all[BandSongId.FireflyPath] = Finish(FireflyPath());
                all[BandSongId.CaveOath] = Finish(CaveOath());
                all[BandSongId.AcornHideSeek] = Finish(UseRecordedSongs ? AcornHideSeekSong() : AcornHideSeek());
                all[BandSongId.StormChase] = Finish(StormChase());
                all[BandSongId.BrambleTheme] = Finish(BrambleTheme());
                all[BandSongId.Village] = Finish(VillageSong());
                all[BandSongId.Wind] = Finish(WindSong());
                all[BandSongId.Echo] = Finish(EchoSong());
                all[BandSongId.Plenty] = Finish(PlentyRock());
                all[BandSongId.DawnRush] = Finish(UseRecordedSongs ? DawnRushSong() : DawnRush());
                all[BandSongId.NeonFirefly] = Finish(NeonFirefly());
                all[BandSongId.SkyHigh] = Finish(SkyHigh());
                all[BandSongId.LouderStars] = Finish(LouderStarsSong());
                all[BandSongId.UnsentLetter] = Finish(UnsentLetterSong());
                all[BandSongId.FluteMedley] = Finish(FluteMedleySong());
                all[BandSongId.HarpMedley] = Finish(HarpMedleySong());
                all[BandSongId.MorningStar] = Finish(MorningStarSong());
                if (UseRecordedSongs)
                    foreach (var v in BandSongVersions.Table) all[v.Id] = Finish(StormChaseSong(v.Id));
            }
            BandScore sc;
            return all.TryGetValue(id, out sc) ? sc : null;
        }

        /// <summary>소리 목록(SoundBank)에 넣을 완성곡 전부.</summary>
        public static IEnumerable<BandScore> All()
        {
            Get(BandSongId.Festival);
            return all.Values;
        }

        public static string StemKey(string scoreId, BandPart part)
        {
            return "band." + scoreId + "." + part.ToString().ToLowerInvariant();
        }

        private static BandScore Finish(BandScore sc)
        {
            sc.StemKeys = new string[StemParts.Length];
            if (sc.IsRecording)
            {
                sc.StemKeys[0] = "band." + sc.Id; // 나머지 자리는 비워 둔다(소리 없음)
                return sc;
            }
            for (int i = 0; i < StemParts.Length; i++) sc.StemKeys[(int)StemParts[i]] = StemKey(sc.Id, StemParts[i]);
            return sc;
        }

        /// <summary>
        /// 마을 배경음악: 마을 축제에서 클라이맥스(나 8마디)와 도입·마무리를 빼고 가(8마디) + 가'(8마디)를 이어 되풀이한다(사용자 요청).
        /// 주선율만은 가를 두 번 쓴다(가' 끝의 높은 두 음을 뺀다, 사용자 요청).
        /// 마을이 자라면(stage 1~3) 파트가 늘어난다: 1 주선율·베이스·하프 찍기·셰이커, 2 + 킥·테두리, 3 + 오르골 메아리·테 북 채움.
        /// 왜 완성곡에서 잘라 쓰나: 공연에서 듣는 곡과 마을 곡이 같은 노래라 마을이 "축제 준비 중"처럼 이어져 들린다.
        /// </summary>
        public static Song VillageLoop(string key, int stage)
        {
            var src = VillageFair();
            var s = new Song { Key = key, Bpm = src.Song.Bpm, LengthBeats = 64, Loop = true, RoomSize = src.Song.RoomSize, TargetRmsDb = -22f };
            foreach (var kv in src.Parts)
            {
                foreach (var part in kv.Value)
                {
                    if (!InVillageStage(part.Voice, stage)) continue;
                    if (part.Voice == Voice.Strings) continue; // 현악 깔림은 도입·나·마무리에만 있다
                    var p = s.NewPart(part.Voice, part.Gain, part.Pan, part.Reverb);
                    p.Humanize = part.Humanize;
                    if (part.Voice == Voice.Flute)
                    {
                        // 주선율은 가를 두 번 쓴다. 왜: 가'의 끝(B4 → G5 → C6)은 공연 마무리로 가는 높은 도약이라
                        // 마을 곡이 되풀이될 때마다 두 음이 확 튀어 올라 귀에 거슬렸다(사용자 소감). 가의 끝(D5 → C5)은 낮게 닫힌다.
                        foreach (var n in part.Notes)
                        {
                            if (n.Beat < 16 || n.Beat >= 48) continue;
                            p.Add(n.Beat - 16, n.Length, n.Midi, n.Velocity);
                            p.Add(n.Beat + 16, n.Length, n.Midi, n.Velocity);
                        }
                        continue;
                    }
                    foreach (var n in part.Notes)
                    {
                        // 가 = 박 16~48 → 0~32, 가' = 박 80~112 → 32~64.
                        double at = n.Beat >= 16 && n.Beat < 48 ? n.Beat - 16 : n.Beat >= 80 && n.Beat < 112 ? n.Beat - 48 : -1;
                        if (at < 0) continue;
                        p.Add(at, n.Length, n.Midi, n.Velocity);
                    }
                }
            }
            return s;
        }

        private static bool InVillageStage(Voice v, int stage)
        {
            switch (v)
            {
                case Voice.Kick:
                case Voice.Rim: return stage >= 2;
                case Voice.MusicBox:
                case Voice.FrameDrum: return stage >= 3;
                default: return true;
            }
        }

        /// <summary>한 파트 갈래 소리를 만든다(크기·길이는 전체 곡과 같다).</summary>
        public static RenderedSound RenderStem(BandScore sc, BandPart part)
        {
            List<Part> mine;
            sc.Parts.TryGetValue(part, out mine);
            return Mixer.RenderStem(sc.Song, p => mine != null && mine.Contains(p));
        }

        /// <summary>
        /// 무대 곡 표(BandSong)를 완성곡에서 만든다: 마디 화음(장음계 도수)과 주선율 칸.
        /// 왜: 무대 창 미리듣기·목장 합주·연습 구간처럼 옛 조합식 편곡(BandArranger)을 쓰는 곳도 이 곡을 알아듣게.
        /// </summary>
        public static BandSong ToBandSong(BandScore sc, BandSongId id, BandPart featured)
        {
            int bars = (int)Math.Round((sc.Song.LengthBeats - 4) / 4); // 마지막 4박은 끝맺음 마디
            var chords = new int[bars];
            for (int b = 0; b < bars; b++)
            {
                var c = ChordAt(sc.Chords, b * 4);
                chords[b] = DegreeOf(c.RootNear(60) % 12);
            }
            var melody = new int[bars * BandSongBook.StepsPerBar];
            for (int i = 0; i < melody.Length; i++) melody[i] = BandSongBook.Rest;
            List<Part> parts;
            if (sc.Parts.TryGetValue(BandPart.Melody, out parts) && parts.Count > 0)
            {
                foreach (var n in parts[0].Notes)
                {
                    double st = n.Beat * BandSongBook.StepsPerBeat;
                    int step = (int)Math.Round(st);
                    if (Math.Abs(st - step) > 1e-6 || step < 0 || step >= melody.Length) continue; // 8분음표보다 잘게 쪼갠 음은 뺀다
                    int semis = (int)Math.Round(n.Midi) - 72;
                    int oct = semis >= 0 ? semis / 12 : -((-semis + 11) / 12);
                    melody[step] = oct * 7 + DegreeOf(semis - oct * 12);
                    int len = (int)Math.Round(n.Length / 0.92 * BandSongBook.StepsPerBeat); // 악보 길이(소리 길이는 92%)
                    for (int k = 1; k < len && step + k < melody.Length; k++) melody[step + k] = BandSongBook.Hold;
                }
            }
            return new BandSong { Id = id, Bpm = sc.Song.Bpm, RootMidi = 72, BarChords = chords, Melody = melody, FeaturedPart = featured, HalfTime = sc.HalfTime };
        }

        /// <summary>반음 수(0~11) → C장조 도수(음계 밖 음은 바로 아래 음계 음).</summary>
        private static int DegreeOf(int pitchClass)
        {
            int[] major = { 0, 2, 4, 5, 7, 9, 11 };
            int d = 0;
            for (int i = 0; i < major.Length; i++) if (major[i] <= pitchClass) d = i;
            return d;
        }

        /// <summary>
        /// 공연 악보 재료: 무대에 선 라비 파트의 음만 칸 단위 음 목록으로 바꾼다. 같은 파트 라비가 둘이면 첫째 자리가 맡는다.
        /// 라비가 없는 파트는 넣지 않는다(갈래 소리가 그대로 울린다). result는 칸 순서로 정렬된다.
        /// </summary>
        public static void ToNotes(BandScore sc, IList<MonsterInstance> members, List<BandNote> result)
        {
            result.Clear();
            var seatOf = new int[BandRules.PartCount];
            var toneOf = new Instrument[BandRules.PartCount];
            for (int i = 0; i < seatOf.Length; i++) seatOf[i] = -1;
            for (int seat = 0; seat < members.Count; seat++)
            {
                var v = BandRules.VoiceOf(MonsterCatalog.Get(members[seat].SpeciesId));
                if (seatOf[(int)v.Part] >= 0) continue;
                seatOf[(int)v.Part] = seat;
                toneOf[(int)v.Part] = v.Tone;
            }
            foreach (var kv in sc.Parts)
            {
                int seat = seatOf[(int)kv.Key];
                if (seat < 0) continue;
                if (sc.Guide != null && kv.Key == BandPart.Melody) continue; // 아래에서 Guide로 싣는다
                foreach (var part in kv.Value)
                    foreach (var n in part.Notes)
                        result.Add(new BandNote
                        {
                            Step = n.Beat * BandSongBook.StepsPerBeat,
                            Length = n.Length * BandSongBook.StepsPerBeat,
                            Tone = toneOf[(int)kv.Key],
                            Midi = (int)Math.Round(n.Midi),
                            Velocity = n.Velocity,
                            Seat = seat,
                            Part = kv.Key,
                        });
            }
            if (sc.Guide != null)
                foreach (var n in sc.Guide)
                {
                    // 그 파트 라비가 없어도 첫 자리가 맡는다: 노래 노트가 빠지면 따라 칠 가락이 없어진다.
                    int seat = seatOf[(int)n.Part];
                    double step = sc.Tempo.BeatAt(n.Seconds) * BandSongBook.StepsPerBeat;
                    result.Add(new BandNote
                    {
                        Step = step,
                        Length = sc.Tempo.BeatAt(n.Seconds + n.LengthSeconds) * BandSongBook.StepsPerBeat - step,
                        Tone = toneOf[(int)n.Part],
                        Midi = n.Midi,
                        Velocity = 0.85f,
                        Seat = Math.Max(seat, 0),
                        Part = n.Part,
                        Guide = n.Level + 1,
                    });
                }
            result.Sort((a, b) => a.Step.CompareTo(b.Step));
        }

        /// <summary>
        /// "마을 축제" (C장조, 104 BPM, 4/4, 32마디 ≈ 74초).
        /// 짜임: 도입 4 → 가 8 → 나 8 → 가' 8 → 마무리 4. 가는 밝게 통통, 나는 가락이 올라가며 화음이 넓게 깔린다.
        /// 달래기 첫 곡이 좋았던 점(밝은 그루브: 킥·셰이커·베이스, 쉼표에 메아리 가락)을 다섯 파트로 나눠 맡긴다.
        /// </summary>
        public static BandScore VillageFair()
        {
            var sc = new BandScore { Id = "village_fair", TitleKo = "마을 축제", Song = new Song { Key = "band_village_fair", Bpm = 104, Loop = false, RoomSize = 0.45f, TargetRmsDb = -18f } };
            const int Intro = 0, A1 = 16, B = 48, A2 = 80, Outro = 112, End = 128; // 박 위치(마디 × 4)
            sc.Song.LengthBeats = End + 4;

            // ---- 화음 진행 ----
            string introCh = "C:4 F:4 C:4 G:4";
            string aCh = "C:4 Am:4 F:4 G:4 C:4 Am:4 Dm7:2 G:2 C:4";
            string bCh = "F:4 G:4 Em:4 Am:4 F:4 G:4 Am:4 Gsus4:2 G:2";
            string a2Ch = "C:4 Am:4 F:4 G:4 C:4 Am:4 Dm7:2 G:2 C:4";
            string outroCh = "F:4 G:4 C:4 C:4";
            var chords = sc.Chords;
            chords.AddRange(Notation.Progression(introCh, Intro));
            chords.AddRange(Notation.Progression(aCh, A1));
            chords.AddRange(Notation.Progression(bCh, B));
            chords.AddRange(Notation.Progression(a2Ch, A2));
            chords.AddRange(Notation.Progression(outroCh, Outro));

            // ---- 주선율: 쥐(피리) ----
            var mel = sc.Add(BandPart.Melody, Voice.Flute, 0.62f, 0.05f, 0.3f);
            string aMel = "E5:1 G5:.5 E5:.5 D5:1 C5:1 | A4:1.5 C5:.5 E5:2 | F5:.5 E5:.5 D5:.5 C5:.5 A4:1 C5:1 | D5:3 r:1 | "
                        + "E5:1 G5:.5 E5:.5 D5:1 C5:1 | A4:1 C5:.5 D5:.5 E5:1 G5:1 | F5:1 E5:.5 D5:.5 B4:1 D5:1 | C5:3 r:1";
            string bMel = "A5:2 G5:1 F5:1 | G5:1.5 F5:.5 E5:1 D5:1 | E5:2 G5:1 E5:1 | C5:3 r:1 | "
                        + "A5:1 C6:1 A5:1 F5:1 | G5:1.5 A5:.5 B5:1 D6:1 | C6:1 B5:.5 A5:.5 G5:1 E5:1 | D5:3 r:1";
            string a2End = "E5:1 G5:.5 E5:.5 D5:1 C5:1 | A4:1.5 C5:.5 E5:2 | F5:.5 E5:.5 D5:.5 C5:.5 A4:1 C5:1 | D5:3 r:1 | "
                         + "E5:1 G5:.5 E5:.5 D5:1 C5:1 | A4:1 C5:.5 D5:.5 E5:1 G5:1 | F5:1 E5:.5 D5:.5 B4:1 G5:1 | C6:3 r:1";
            Notation.Melody(mel, A1, aMel, 0.8f);
            Notation.Melody(mel, B, bMel, 0.82f);
            Notation.Melody(mel, A2, a2End, 0.84f);
            Notation.Melody(mel, Outro, "A5:2 G5:2 | B5:2 D6:2 | C6:4 | r:4", 0.7f);

            // ---- 반짝이: 나비(오르골) — 도입 가락, 가락이 쉬는 마디에 메아리, 나에서 위로 반짝 ----
            var spark = sc.Add(BandPart.Sparkle, Voice.MusicBox, 0.4f, 0.35f, 0.45f);
            Notation.Melody(spark, Intro, "G5:.5 C6:.5 E6:.5 G6:.5 E6:1 r:1 | A5:.5 C6:.5 F6:.5 A6:.5 F6:1 r:1 | G5:.5 C6:.5 E6:.5 G6:.5 E6:1 r:1 | B5:.5 D6:.5 G6:.5 D6:.5 B5:1 r:1", 0.6f);
            foreach (int bar in new[] { A1 + 12, A2 + 12 }) // 가락이 쉬는 4박째에 앞 가락을 되받는다
                Notation.Melody(spark, bar + 3, "D6:.25 B5:.25 G5:.5", 0.5f);
            Notation.Melody(spark, A1 + 31, "C6:.25 G5:.25 E5:.5", 0.5f);
            Notation.Melody(spark, B + 12, r(3) + "E6:.25 C6:.25 A5:.5", 0.5f);
            Notation.Melody(spark, B + 28, r(3) + "D6:.25 B5:.25 G5:.5", 0.55f);
            for (int k = 0; k < 8; k++) // 나: 마디 첫 박에 화음 꼭대기를 반짝
            {
                var c = ChordAt(chords, B + k * 4);
                spark.Add(B + k * 4 + 0.5, 0.5, c.RootNear(84) + c.Intervals[c.Intervals.Length - 1] % 12, 0.32f);
            }
            Notation.Melody(spark, Outro + 8, "C6:.5 E6:.5 G6:.5 C7:2.5", 0.5f);

            // ---- 화음: 사슴(현악 깔림 + 뒷박 하프 찍기) ----
            var pad = sc.Add(BandPart.Harmony, Voice.Strings, 0.2f, -0.25f, 0.4f);
            var chop = sc.Add(BandPart.Harmony, Voice.Pluck, 0.28f, -0.3f, 0.25f);
            foreach (var c in chords)
            {
                bool inB = c.Beat >= B && c.Beat < A2;
                var v = c.Voicing(55); // 사슴은 가운데 음역(G3~)
                if (c.Beat < A1 || inB || c.Beat >= Outro)
                    foreach (var m in v) pad.Add(c.Beat, c.Length - 0.05, m, inB ? 0.55f : 0.42f);
                if (c.Beat >= A1 && c.Beat < Outro)
                    for (double b = c.Beat + 1; b < c.Beat + c.Length; b += 2) // 2·4박 뒷박
                        foreach (var m in v) chop.Add(b, 0.4, m + 12, 0.45f);
            }

            // ---- 베이스: 곰 ----
            var bass = sc.Add(BandPart.Bass, Voice.Bass, 0.75f, 0f, 0.12f);
            foreach (var c in chords)
            {
                int root = c.RootNear(36);
                int fifth = root + 7;
                if (c.Beat < A1)
                {
                    bass.Add(c.Beat, c.Length - 0.1, root, 0.7f); // 도입은 길게
                    continue;
                }
                if (c.Length >= 4)
                {
                    // 한 마디 = 뿌리(1.5박) + 뿌리(반 박, 당김) + 5음(1박) + 다음 화음으로 가는 길음(1박)
                    var next = ChordAt(chords, c.Beat + c.Length);
                    int target = next.RootNear(36);
                    bass.Add(c.Beat, 1.4, root, 0.8f);
                    bass.Add(c.Beat + 1.5, 0.45, root, 0.55f);
                    bass.Add(c.Beat + 2, 0.9, fifth, 0.65f);
                    int walk = target == root ? fifth - 2 : (target > root ? target - 1 : target + 2); // 반음·온음 길잡이
                    bass.Add(c.Beat + 3, 0.9, walk, 0.5f);
                }
                else
                {
                    // 두 박짜리 화음: 뿌리 + 당김 뿌리
                    bass.Add(c.Beat, 1.4, root, 0.8f);
                    bass.Add(c.Beat + 1.5, 0.45, root, 0.55f);
                }
            }
            bass.Add(End, 3.5, 36, 0.8f);

            // ---- 리듬: 두더지(킥·테두리·셰이커, 악구 끝에 테 북 채움) ----
            var kick = sc.Add(BandPart.Rhythm, Voice.Kick, 0.85f, 0f, 0.05f);
            var rim = sc.Add(BandPart.Rhythm, Voice.Rim, 0.42f, 0.15f, 0.15f);
            var shaker = sc.Add(BandPart.Rhythm, Voice.Shaker, 0.3f, 0.4f, 0.1f);
            var frame = sc.Add(BandPart.Rhythm, Voice.FrameDrum, 0.55f, -0.15f, 0.2f);
            for (int bar = 0; bar < 32; bar++)
            {
                double b0 = bar * 4;
                bool intro = b0 < A1, outroEnd = b0 >= Outro + 8;
                if (outroEnd) continue;
                kick.Add(b0, 0.5, 36, 0.9f);
                if (!intro) { kick.Add(b0 + 2, 0.5, 36, 0.75f); kick.Add(b0 + 2.5, 0.5, 36, 0.5f); }
                else if (bar >= 2) kick.Add(b0 + 2, 0.5, 36, 0.7f);
                if (!intro || bar >= 2) { rim.Add(b0 + 1, 0.3, 60, 0.7f); rim.Add(b0 + 3, 0.3, 60, 0.75f); }
                for (int k = 0; k < 8; k++)
                    if (!intro || k % 2 == 1) shaker.Add(b0 + k * 0.5, 0.25, 72, k % 2 == 1 ? 0.6f : 0.35f);
                bool phraseEnd = (b0 + 4 == B) || (b0 + 4 == A2) || (b0 + 4 == Outro) || (b0 + 4 == A1);
                if (phraseEnd) Notation.Melody(frame, b0 + 2, "D3:.5 D3:.5 A2:.5 A2:.5", 0.7f);
            }
            kick.Add(End, 1, 36, 0.9f);
            // 마지막 화음: 모두 함께(사슴 현악 + 나비 종).
            foreach (var m in new[] { 60, 64, 67, 72 }) pad.Add(End, 3.5, m, 0.55f);
            return sc;
        }

        private static string r(int beats)
        {
            return "r:" + beats + " ";
        }

        private static ChordSpan ChordAt(List<ChordSpan> chords, double beat)
        {
            foreach (var c in chords) if (beat >= c.Beat - 1e-6 && beat < c.Beat + c.Length - 1e-6) return c;
            return chords[chords.Count - 1];
        }
    }
}
