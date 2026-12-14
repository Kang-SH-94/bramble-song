// 역할: 달래기 리듬게임의 악보(CalmChart)와 그 반주 곡을 한 곳에서 정한다. 악보와 반주가 같은 데이터에서 나와 박자가 어긋나지 않는다.
// 붙이는 곳: 없음 (엔진 없는 규칙 코드). 달래기 판정(CalmSession)이 Get으로 악보를 읽고, 소리 만들기 메뉴가 BuildBacking으로 반주를 굽는다.
//
// 박자 약속 (핵심 놀이 쪽과 맞춘 것):
//  - 칸 하나 = 8분음표 (StepsPerBeat = 2). 칸 i의 정박 시간 = 반주 시작 dspTime + i * 60 / Bpm / StepsPerBeat.
//  - 반주 클립 길이는 정확히 Steps.Length 칸이고, 0번 샘플이 0번 칸이다. 클립을 이어 붙이면 악보도 처음부터 되풀이된다.
//  - 반주에는 가락이 없다. 플레이어가 치는 음(LanePitches)이 가락을 채운다. 그래서 놓치면 그 음이 비어서 바로 들린다.
//  - 어울림(콤보 8부터)에는 같은 길이의 "어울림 겹"(HarmonyKey)을 반주와 같이 틀어 괴물이 3도 위로 따라 부른다.
//
// 난이도(Difficulty): 1 약한 괴물은 4분음표만 쓰고 반주도 깔린 소리와 박자 소리뿐이라 "음악"보다 신호에 가깝다.
// 난이도가 오를수록 8분음표, 엇박, 화음 진행, 베이스, 맞선율이 붙어 진짜 곡처럼 들린다 (사용자 요청).
using System;
using System.Collections.Generic;
using BrambleSong.Logic.Sound;
using Unity.Scripting.LifecycleManagement;

namespace BrambleSong.Logic
{
    public sealed class CalmChart
    {
        public string SpeciesId;
        public Mood Mood;
        public double Bpm;
        public int StepsPerBeat = 2;
        /// <summary>칸마다 -1 쉼표, 0~3 줄(키 1~4 = 도 레 미 솔).</summary>
        public int[] Steps;
        /// <summary>줄마다 내는 MIDI 음. 그 곡 조의 도·레·미·솔.</summary>
        public int[] LanePitches;
        /// <summary>1~5.</summary>
        public int Difficulty;
        public Instrument Instrument;
        /// <summary>화음 진행(박 단위). 반주와 어울림 겹을 만들 때 쓴다.</summary>
        public string Chords;

        public double StepSeconds { get { return 60.0 / Bpm / StepsPerBeat; } }
        public double LoopBeats { get { return (double)Steps.Length / StepsPerBeat; } }
        public double LoopSeconds { get { return LoopBeats * 60.0 / Bpm; } }
        public string BackingKey { get { return "calm." + SpeciesId + "." + Mood.ToString().ToLowerInvariant(); } }
        public string HarmonyKey { get { return BackingKey + ".harmony"; } }

        /// <summary>음이 있는 칸 수(한 바퀴).</summary>
        public int NoteCount
        {
            get
            {
                int n = 0;
                foreach (int s in Steps) if (s >= 0) n++;
                return n;
            }
        }
    }

    public static class CalmSongBook
    {
        [NoAutoStaticsCleanup] // 한 번 만들면 바뀌지 않는 표라 빠른 Play(도메인 다시 읽기 끔)에서 남아도 된다
        private static Dictionary<string, CalmChart> all;

        public static IReadOnlyDictionary<string, CalmChart> All
        {
            get
            {
                if (all == null) all = Build();
                return all;
            }
        }

        /// <summary>
        /// 괴물 종과 기분의 악보. 그 기분 악보가 없으면(예: 사나운 괴물의 불안) 그 종의 다른 기분 악보를,
        /// 종이 없으면 쥐 악보를 준다. 그래서 null을 주지 않는다 (부르는 쪽이 null 검사로 멈추지 않게).
        /// </summary>
        public static CalmChart Get(string speciesId, Mood mood)
        {
            CalmChart chart;
            if (All.TryGetValue(Key(speciesId, mood), out chart)) return chart;
            foreach (Mood m in new[] { Mood.Angry, Mood.Anxious, Mood.Curious })
            {
                if (All.TryGetValue(Key(speciesId, m), out chart)) return chart;
            }
            return All[Key("mouse", Mood.Anxious)];
        }

        public static bool Has(string speciesId, Mood mood)
        {
            return All.ContainsKey(Key(speciesId, mood));
        }

        private static string Key(string id, Mood mood)
        {
            return id + "." + (int)mood;
        }

        /// <summary>"1-2-|3---" 같은 글을 칸 배열로. 1~4는 줄, -는 쉼표, |와 빈칸은 읽기 편하라고 넣는 마디 줄.</summary>
        public static int[] ParseSteps(string text)
        {
            var list = new List<int>();
            foreach (char c in text)
            {
                if (c >= '1' && c <= '4') list.Add(c - '1');
                else if (c == '-') list.Add(-1);
                else if (c == '|' || c == ' ') continue;
                else throw new ArgumentException("악보에 알 수 없는 글자: " + c);
            }
            return list.ToArray();
        }

        private static Dictionary<string, CalmChart> Build()
        {
            var map = new Dictionary<string, CalmChart>();
            // 숫자 뜻: 종, 기분, 난이도, 빠르기(BPM), 도의 MIDI 음, 악보, 화음 진행.
            // 불안: 낮고 느린 자장가. 궁금: 높고 통통 튀는 가락. 화남(사나운 괴물): 빠르고 엇박이 많은 북 가락.

            // 난이도 1: 쥐. 4분음표만, 반주는 깔린 소리 + 박자 소리.
            Add(map, "mouse", Mood.Anxious, 1, 72, 65, "1---3---|2---1---", "F:8");
            Add(map, "mouse", Mood.Curious, 1, 100, 72, "1-3-1-3-|2-4-1---", "C:8");

            // 난이도 2: 새, 여우, 박쥐, 두꺼비. 8분음표 조금, 화음 둘~넷, 가벼운 셰이커.
            Add(map, "bird", Mood.Anxious, 2, 76, 62, "3-2-1---|2-3-4---|3-2-1-2-|1-------", "D:4 Em7:4 Bm:4 D:4");
            Add(map, "bird", Mood.Curious, 2, 108, 74, "1-3-4-3-|2-4-3---|1-3-4-34|2-1-----", "D:4 A:4 D:4 A:4");
            Add(map, "fox", Mood.Anxious, 2, 74, 63, "4---3-2-|1---2---|3---2-1-|2-------", "Eb:4 Ab:4 Cm:4 Bb:4");
            Add(map, "fox", Mood.Curious, 2, 104, 75, "1-2-3-1-|4-3-2---|1-2-3-4-|3-------", "Eb:4 Bb:4 Ab:4 Eb:4");
            Add(map, "bat", Mood.Anxious, 2, 70, 64, "1--2--3-|2-------|1--2--4-|3-------", "E:4 B:4 C#m:4 A:4");
            Add(map, "bat", Mood.Curious, 2, 100, 76, "3-3-4-3-|2-1-2---|3-3-4-3-|1-------", "E:4 B:4 A:4 E:4");
            Add(map, "toad", Mood.Anxious, 2, 78, 48, "1-1-3---|2-2-1---|1-1-3-4-|2-------", "C:4 Dm:4 C:4 G:4");
            Add(map, "toad", Mood.Curious, 2, 104, 48, "1-31-3-4|3-2-1---|1-31-3-4|2-1-1---", "C:4 F:4 C:4 G:4");

            // 난이도 3: 곰, 이끼거북. 3+3+2 엇박 리듬, 베이스, 북.
            Add(map, "bear", Mood.Anxious, 3, 80, 50, "1--1--3-|2--2--1-|3--3--4-|3-2-1---", "D:4 Em:4 G:4 A:2 D:2");
            Add(map, "bear", Mood.Curious, 3, 108, 50, "1-3-4-3-|2-34-2-1|1-3-4-3-|2-3-1---", "D:4 A:4 D:4 G:2 D:2");
            Add(map, "turtle", Mood.Anxious, 3, 68, 56, "3-4-3-2-|1---2---|3-4-3-2-|2---1---", "Ab:4 Db:4 Fm:4 Eb:2 Ab:2");
            Add(map, "turtle", Mood.Curious, 3, 96, 68, "1-3-4-3-|2-3-2-1-|1-3-4-34|3-2-1---", "Ab:4 Eb:4 Db:4 Eb:2 Ab:2");

            // 난이도 4: 반딧불사슴, 늑대(드문 괴물). 8마디 곡, 엇박, 화음 진행, 펼침화음, 맞선율.
            Add(map, "deer", Mood.Anxious, 4, 72, 62,
                "3--4--3-|2---1---|2--3--2-|1-----4-|3--4--3-|2--1--2-|3---2---|1-------",
                "D:4 Bm:4 Gmaj7:4 Asus4:2 A:2 D:4 Bm:4 Em7:2 A7:2 D:4");
            Add(map, "deer", Mood.Curious, 4, 112, 74,
                "1-3-4-3-|4-3-2---|1-2-3-1-|-2--3-2-|1-3-4-3-|4-34-3-2|1-2-3-2-|1-------",
                "D:4 A:4 Bm:4 Em:4 D:4 A:4 G:2 A:2 D:4");
            Add(map, "wolf", Mood.Anxious, 4, 84, 48,
                "1-1-3--1|3-4-3---|2-2-1--2|1-------|1-1-3--1|3-4-4-3-|2-3-2-1-|1-------",
                "Am:4 F:4 G:4 Am:4 Am:4 F:4 Dm:2 G:2 Am:4");
            Add(map, "wolf", Mood.Curious, 4, 112, 48,
                "1-31-3-4|3-1-2---|1-31-3-4|-4-3-2--|1-31-3-4|3-1-2-3-|4-3-2-1-|2---1---",
                "C:4 G:4 Am:4 F:4 C:4 G:4 F:4 G:2 C:2");

            // 난이도 5: 사나운 괴물(멧돼지, 뱀). 빠르고 엇박이 많고, 단조 진행과 몰아치는 북.
            Add(map, "boar", Mood.Angry, 5, 126, 45,
                "11-3-1-4|-3-1-2--|11-3-1-4|-4-3-2--|11-3-1-4|-3-1-2-3|4-4-3-3-|2-2-1---",
                "F#m:4 D:4 F#m:4 E:4 F#m:4 D:4 Bm:4 E:2 A:2");
            Add(map, "snake", Mood.Angry, 5, 120, 70,
                "3-2-1-2-|3-4-3---|-3-2-1-2|1-------|3-2-1-2-|3-44-3-4|-2-3-2-1|2-------",
                "Gm:4 Eb:4 F:4 Gm:4 Gm:4 Eb:4 Cm:4 D7:4");
            return map;
        }

        private static void Add(Dictionary<string, CalmChart> map, string id, Mood mood, int difficulty, double bpm, int doMidi, string steps, string chords)
        {
            var spec = MonsterCatalog.Get(id);
            var chart = new CalmChart
            {
                SpeciesId = id,
                Mood = mood,
                Difficulty = difficulty,
                Bpm = bpm,
                Steps = ParseSteps(steps),
                // 도 레 미 솔 = 도에서 0, 2, 4, 7 반음 위. 키 1~4의 이름(도 레 미 솔)과 맞춘다.
                LanePitches = new[] { doMidi, doMidi + 2, doMidi + 4, doMidi + 7 },
                Instrument = spec != null ? spec.LikedInstrument : Instrument.Flute,
                Chords = chords,
            };
            map[Key(id, mood)] = chart;
        }

        // ---------------- 반주 만들기 (소리 만들기 메뉴에서만 부른다) ----------------

        /// <summary>플레이어 악기를 소리 음색으로.</summary>
        public static Voice VoiceFor(Instrument instrument)
        {
            switch (instrument)
            {
                case Instrument.Drum: return Voice.HandDrum;
                case Instrument.Harp: return Voice.Harp;
                default: return Voice.Flute;
            }
        }

        /// <summary>반주 곡. 길이는 악보 한 바퀴와 정확히 같다.</summary>
        public static Song BuildBacking(CalmChart chart)
        {
            var song = new Song
            {
                Key = chart.BackingKey,
                Bpm = chart.Bpm,
                LengthBeats = chart.LoopBeats,
                Loop = true,
                RoomSize = 0.55f,
                // 반주는 플레이어 음이 위에 얹히므로 배경음보다 조금 작게 둔다.
                TargetRmsDb = -25,
            };
            var chords = Notation.Progression(chart.Chords);
            double len = chart.LoopBeats;
            int doMidi = chart.LanePitches[0];
            // 반주 화음은 플레이어 음보다 아래에 두어 가락을 가리지 않는다.
            int padBase = Math.Max(45, Math.Min(57, doMidi - 12));
            // 베이스는 C2~B2 사이에서 근음을 잡는다.
            const int bassBase = 36;
            bool anxious = chart.Mood == Mood.Anxious;
            bool angry = chart.Mood == Mood.Angry;

            switch (chart.Difficulty)
            {
                case 1:
                {
                    // 근음과 오도만 길게 깔고 4분음표마다 박자 소리. "음악"이라기보다 박자 신호다.
                    var drone = song.NewPart(Voice.Pad, 0.5f, 0, 0.4f);
                    foreach (var c in chords)
                    {
                        int r = c.RootNear(padBase - 12);
                        drone.Add(c.Beat, c.Length, r, 0.7f).Add(c.Beat, c.Length, r + 7, 0.5f);
                    }
                    var tick = song.NewPart(Voice.Tick, 0.25f, 0, 0.1f);
                    Arrange.Drum(tick, 0, len, 1, "Xxxx", 84, 0.6f);
                    break;
                }
                case 2:
                {
                    Arrange.Pad(song.NewPart(Voice.Pad, 0.38f, 0, 0.45f), chords, padBase, 0.6f);
                    if (anxious)
                    {
                        Arrange.Drum(song.NewPart(Voice.Tick, 0.18f, 0, 0.1f), 0, len, 1, "Xxxx", 84, 0.6f);
                        Arrange.Bass(song.NewPart(Voice.Bass, 0.45f), chords, bassBase, 2, "R5", 0.6f);
                    }
                    else
                    {
                        Arrange.Drum(song.NewPart(Voice.Kick, 0.5f), 0, len, 1, "x-x-", 40, 0.6f);
                        Arrange.Drum(song.NewPart(Voice.Shaker, 0.22f, 0.3f, 0.1f), 0, len, 0.5, "oxox", 80, 0.6f);
                        Arrange.Bass(song.NewPart(Voice.Bass, 0.45f), chords, bassBase, 1, "R-5-", 0.6f);
                    }
                    break;
                }
                case 3:
                {
                    Arrange.Pad(song.NewPart(Voice.Pad, 0.32f, 0, 0.45f), chords, padBase, 0.6f);
                    if (anxious)
                    {
                        Arrange.Bass(song.NewPart(Voice.Bass, 0.55f), chords, bassBase, 1, "R--5", 0.7f);
                        Arrange.Drum(song.NewPart(Voice.FrameDrum, 0.45f, -0.2f, 0.25f), 0, len, 0.5, "X-----x-", 45, 0.7f);
                        Arrange.Drum(song.NewPart(Voice.Rim, 0.18f, 0.3f, 0.2f), 0, len, 1, "--x-", 70, 0.5f);
                        Arrange.Arpeggio(song.NewPart(Voice.Kalimba, 0.18f, 0.35f, 0.4f), chords, padBase + 12, 1, new[] { 0, 2, 1, 2 }, 0.5f, 1);
                    }
                    else
                    {
                        Arrange.Bass(song.NewPart(Voice.Bass, 0.55f), chords, bassBase, 0.5, "R--5-RO-", 0.7f);
                        Arrange.Drum(song.NewPart(Voice.Kick, 0.55f), 0, len, 0.5, "X---x-x-", 40, 0.7f);
                        Arrange.Drum(song.NewPart(Voice.Snap, 0.25f, 0.2f, 0.2f), 0, len, 1, "-x-x", 70, 0.6f);
                        Arrange.Drum(song.NewPart(Voice.Shaker, 0.2f, 0.35f, 0.1f), 0, len, 0.5, "oxox", 80, 0.6f);
                    }
                    break;
                }
                case 4:
                {
                    Arrange.Pad(song.NewPart(Voice.Strings, 0.26f, 0, 0.5f), chords, padBase, 0.55f);
                    var arpVoice = chart.Instrument == Instrument.Harp ? Voice.Marimba : Voice.Harp;
                    if (anxious)
                    {
                        Arrange.Arpeggio(song.NewPart(arpVoice, 0.22f, -0.3f, 0.45f), chords, padBase, 0.5, new[] { 0, 1, 2, 3, 2, 1, 2, 1 }, 0.5f, 1);
                        Arrange.Bass(song.NewPart(Voice.Bass, 0.55f), chords, bassBase, 1, "R-5-", 0.7f);
                        Arrange.Drum(song.NewPart(Voice.FrameDrum, 0.4f, -0.1f, 0.3f), 0, len, 0.5, "X--x--x-", 45, 0.65f);
                        Arrange.Drum(song.NewPart(Voice.Shaker, 0.14f, 0.35f, 0.1f), 0, len, 0.5, "-o-x-o-x", 80, 0.5f);
                    }
                    else
                    {
                        Arrange.Arpeggio(song.NewPart(Voice.Pluck, 0.2f, -0.3f, 0.35f), chords, padBase + 12, 0.5, new[] { 0, 2, 1, 2, 0, 2, 3, 2 }, 0.55f);
                        Arrange.Bass(song.NewPart(Voice.Bass, 0.55f), chords, bassBase, 0.5, "R-5-O-5R", 0.7f);
                        Arrange.Drum(song.NewPart(Voice.Kick, 0.55f), 0, len, 0.5, "X--x-x--", 40, 0.7f);
                        Arrange.Drum(song.NewPart(Voice.Snap, 0.25f, 0.2f, 0.2f), 0, len, 1, "-x-x", 70, 0.6f);
                        Arrange.Drum(song.NewPart(Voice.Shaker, 0.18f, 0.35f, 0.1f), 0, len, 0.5, "oxox", 80, 0.6f);
                    }
                    // 맞선율: 마디 둘마다 화음의 3도를 종소리로 길게. 플레이어 가락 사이 빈 곳을 채워 곡처럼 들리게 한다.
                    var counter = song.NewPart(Voice.Bell, 0.12f, 0.4f, 0.6f);
                    foreach (var c in chords)
                    {
                        if (((int)(c.Beat / 4)) % 2 == 1) counter.Add(c.Beat + 2, 2, c.Voicing(doMidi + 12)[1], 0.5f);
                    }
                    break;
                }
                default:
                {
                    // 화남: 낮은 현 끊어 치기 + 몰아치는 테 북 + 8분음표 베이스.
                    Arrange.Arpeggio(song.NewPart(Voice.Strings, 0.24f, 0, 0.35f), chords, padBase, 1, new[] { 0, -1, 0, 0 }, 0.6f, 0.4);
                    Arrange.Arpeggio(song.NewPart(Voice.Strings, 0.16f, 0.2f, 0.35f), chords, padBase, 1, new[] { 2, -1, 2, 1 }, 0.55f, 0.4);
                    Arrange.Bass(song.NewPart(Voice.Bass, 0.6f), chords, bassBase, 0.5, "RRRRRR5R", 0.7f);
                    Arrange.Drum(song.NewPart(Voice.Kick, 0.6f), 0, len, 0.5, "X--x-xX-", 40, 0.75f);
                    Arrange.Drum(song.NewPart(Voice.FrameDrum, 0.4f, -0.25f, 0.25f), 0, len, 0.5, "--x---xx", 52, 0.65f);
                    Arrange.Drum(song.NewPart(Voice.FrameDrum, 0.35f, 0.25f, 0.25f), 0, len, 0.5, "----X---", 47, 0.7f);
                    Arrange.Drum(song.NewPart(Voice.Shaker, 0.18f, 0.4f, 0.1f), 0, len, 0.25, "xoxo", 80, 0.5f);
                    if (angry)
                    {
                        // 두 마디마다 끝에 북을 몰아쳐 긴장을 올린다.
                        var fill = song.NewPart(Voice.FrameDrum, 0.4f, 0, 0.3f);
                        for (double b = 6; b < len; b += 8)
                        {
                            for (int k = 0; k < 4; k++) fill.Add(b + 1 + k * 0.25, 0.25, 50 - k * 2, 0.55f + k * 0.08f);
                        }
                    }
                    break;
                }
            }
            return song;
        }

        /// <summary>
        /// 어울림 겹: 괴물이 플레이어 가락을 3도 위(그 조의 음계 안에서)로 따라 부르는 소리. 반주와 같은 길이.
        /// 핵심 놀이 쪽이 콤보 8부터 이 겹을 반주와 함께 틀어 준다.
        /// </summary>
        public static Song BuildHarmony(CalmChart chart)
        {
            var song = new Song
            {
                Key = chart.HarmonyKey,
                Bpm = chart.Bpm,
                LengthBeats = chart.LoopBeats,
                Loop = true,
                RoomSize = 0.6f,
                TargetRmsDb = -27,
            };
            var hum = song.NewPart(Voice.Hum, 1f, 0.25f, 0.5f);
            // 도→미, 레→파, 미→솔, 솔→시: 장음계 3도 위(반음 수).
            int[] thirdAbove = { 4, 3, 3, 4 };
            int doMidi = chart.LanePitches[0];
            // 낮은 악기(북)의 가락은 괴물 목소리로 부르기엔 너무 낮아 한 옥타브 올린다.
            int octave = doMidi < 55 ? 24 : doMidi < 62 ? 12 : 0;
            for (int i = 0; i < chart.Steps.Length; i++)
            {
                int lane = chart.Steps[i];
                if (lane < 0) continue;
                int hold = 1;
                while (i + hold < chart.Steps.Length && chart.Steps[i + hold] < 0 && hold < 4) hold++;
                double beat = (double)i / chart.StepsPerBeat;
                hum.Add(beat, hold / (double)chart.StepsPerBeat * 0.9, chart.LanePitches[lane] + thirdAbove[lane] + octave, 0.7f);
            }
            return song;
        }

        /// <summary>플레이어가 키를 눌렀을 때 내는 악기 음 하나. 소리 키는 NoteKey와 같다.</summary>
        public static Song BuildPlayerNote(Instrument instrument, int midi)
        {
            var song = new Song
            {
                Key = NoteKey(instrument, midi),
                Bpm = 60,
                LengthBeats = instrument == Instrument.Flute ? 0.45 : 0.3,
                Loop = false,
                RoomSize = 0.4f,
                TargetRmsDb = -19,
            };
            song.NewPart(VoiceFor(instrument), 1f, 0, 0.18f).Add(0, song.LengthBeats, midi, 0.85f);
            return song;
        }

        public static string NoteKey(Instrument instrument, int midi)
        {
            return "note." + instrument.ToString().ToLowerInvariant() + "." + midi;
        }

        /// <summary>모든 악보에서 쓰는 (악기, 음) 묶음. 악기를 알아볼 때 다른 악기로도 치므로 세 악기 모두 만든다.</summary>
        public static IEnumerable<KeyValuePair<Instrument, int>> AllPlayerNotes()
        {
            var seen = new HashSet<int>();
            foreach (var chart in All.Values)
            {
                foreach (int p in chart.LanePitches) seen.Add(p);
            }
            var sorted = new List<int>(seen);
            sorted.Sort();
            foreach (Instrument inst in new[] { Instrument.Flute, Instrument.Drum, Instrument.Harp })
            {
                foreach (int p in sorted) yield return new KeyValuePair<Instrument, int>(inst, p);
            }
        }
    }
}
