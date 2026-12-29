// 역할: 달래기 리듬게임의 악보(CalmChart)와 그 반주 곡을 한 곳에서 정한다. 악보와 반주가 같은 데이터에서 나와 박자가 어긋나지 않는다.
// 붙이는 곳: 없음 (엔진 없는 규칙 코드). 달래기 판정(CalmSession)이 Get으로 악보를 읽고, 소리 만들기 메뉴가 BuildBacking으로 반주를 굽는다.
//
// 박자 약속 (핵심 놀이 쪽과 맞춘 것):
//  - 칸 하나 = 8분음표 (StepsPerBeat = 2). 칸 i의 정박 시간 = 반주 시작 dspTime + i * 60 / Bpm / StepsPerBeat.
//  - 반주 클립 길이는 정확히 Steps.Length 칸이고, 0번 샘플이 0번 칸이다. 클립을 이어 붙이면 악보도 처음부터 되풀이된다.
//  - 피리·하프 곡: 반주에는 가락이 없다. 플레이어가 치는 음(LanePitches)이 가락을 채운다. 그래서 놓치면 그 음이 비어서 바로 들린다.
//  - 북 곡: 플레이어가 박자(둥·덩·딱·탁 북 네 종류)를 이끌고, 가락(LeadSteps)은 반주가 노래한다.
//    북으로 가락을 치면 높이만 다른 북소리라 곡이 밋밋해졌다(사용자 의견). 악기마다 맡는 역할을 바꿔 곡의 느낌을 살린다.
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
        /// <summary>북 곡에서 반주가 부르는 가락(Steps와 같은 형식·길이). 피리·하프 곡은 null(플레이어가 가락).</summary>
        public int[] LeadSteps;
        /// <summary>LeadSteps 줄마다의 MIDI 음(그 조의 도 레 미 솔). LeadSteps가 없으면 null.</summary>
        public int[] LeadPitches;

        /// <summary>곡의 가락: 북 곡은 반주가 부르는 가락, 그 밖에는 플레이어 악보.</summary>
        public int[] MelodySteps { get { return LeadSteps ?? Steps; } }
        public int[] MelodyPitches { get { return LeadPitches ?? LanePitches; } }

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
            // 모든 곡은 가시여우(궁금) 첫 부분의 느낌을 바탕으로 한다(사용자 요청): 2마디씩 묻고 답하는 가락,
            // 4분음표로 계단처럼 오르다 솔로 뛰고 내려와 긴 음(쉼)으로 숨 쉬기, 1·3박 큰북 + 8분 셰이커 + 근음·오도 베이스,
            // 마디마다 바뀌는 화음. 괴물마다 조(키)와 빠르기를 달리해 구별되게 한다.
            // 불안은 궁금보다 조금만 느리게(88~96 BPM) 둔다. 너무 느리면 박자를 놓치기 쉽고 곡이 성겨진다.

            // 난이도 1: 쥐. 4분음표만.
            Add(map, "mouse", Mood.Anxious, 1, 88, 65, "1-2-3---|2-1-----|1-2-3-4-|3-------", "F:4 C:4 Bb:4 F:4");
            Add(map, "mouse", Mood.Curious, 1, 104, 72, "1-2-3-1-|4-3-2---|3-4-3-2-|1-------", "C:4 G:4 F:4 C:4");

            // 난이도 2: 새, 여우, 박쥐, 두꺼비. 4분음표 중심에 8분음표 조금.
            Add(map, "fox", Mood.Curious, 2, 104, 75, "1-2-3-1-|4-3-2---|3-4-3-1-|2-1-----", "Eb:4 Bb:4 Ab:4 Bb:1 Eb:3");
            Add(map, "fox", Mood.Anxious, 2, 90, 63, "1-2-3---|4-3-2---|1-2-3-1-|2-------", "Eb:4 Bb:4 Ab:4 Bb:4");
            Add(map, "bird", Mood.Curious, 2, 108, 74, "3-4-3-1-|2-3-4---|3-4-3-1-|2-1-----", "D:4 A:4 Bm:4 A:1 D:3");
            Add(map, "bird", Mood.Anxious, 2, 92, 62, "3-2-1---|2-3-4---|3-2-1-2-|1-------", "D:4 Em7:4 Bm:4 D:4");
            Add(map, "bat", Mood.Curious, 2, 104, 76, "1-1-2-3-|4-3-2---|1-1-2-3-|2-1-----", "E:4 B:4 A:4 B:1 E:3");
            Add(map, "bat", Mood.Anxious, 2, 88, 64, "1-2-1---|3-2-1---|1-2-3-4-|3-2-----", "E:4 C#m:4 A:4 B:4");
            // 북 곡: 앞 글은 플레이어가 치는 박자(1 낮은 북 둥, 2 가운데 북 덩, 3 높은 북 딱, 4 테 탁), 뒤 글은 반주가 부르는 가락.
            AddDrum(map, "toad", Mood.Curious, 2, 104, 60, "1-3-1-3-|1-3-113-|1-3-1-3-|1-2-3---", "1-1-3-1-|4-3-1---|1-1-3-4-|3-2-1---", "C:4 G:4 F:4 G:2 C:2");
            AddDrum(map, "toad", Mood.Anxious, 2, 90, 60, "1---3---|1-1-3---|1---3---|1-2-3---", "1-3-1---|2-4-2---|1-3-4-3-|2-------", "C:4 G:4 C:4 G:4");

            // 난이도 3: 곰, 이끼거북. 8분음표 짝과 엇박이 조금.
            AddDrum(map, "bear", Mood.Anxious, 3, 92, 62, "1---3---|1-1-3---|1---3-2-|1-2-34--", "1-2-3---|4-3-2-1-|1-2-3-4-|3--2--1-", "D:4 A:4 G:4 D:4");
            AddDrum(map, "bear", Mood.Curious, 3, 108, 62, "1-3-1-3-|1-3-1-34|1-3-1-3-|1-2-3-4-", "1-2-3-1-|4-34-2--|1-2-3-1-|2-1-1---", "D:4 A:4 G:4 A:2 D:2");
            Add(map, "turtle", Mood.Anxious, 3, 86, 56, "3-4-3-1-|2---1---|3-4-3-2-|1--2--1-", "Ab:4 Db:4 Fm:4 Eb:2 Ab:2");
            Add(map, "turtle", Mood.Curious, 3, 100, 68, "1-2-3-1-|4-3-2-34|3-2-1-2-|1-------", "Ab:4 Eb:4 Db:4 Ab:4");

            // 난이도 4: 반딧불사슴, 그림자늑대(드문 괴물). 8마디, 앞 4마디가 묻고 뒤 4마디가 답한다. 엇박과 화음 진행.
            Add(map, "deer", Mood.Anxious, 4, 88, 62,
                "3-2-1---|2-3-4---|3-2-1-2-|3-------|4-3-2-1-|2--3--4-|3-2-1-2-|1-------",
                "D:4 Em7:4 Bm:4 F#m:4 G:4 Em7:4 A:4 D:4");
            Add(map, "deer", Mood.Curious, 4, 108, 74,
                "1-2-3-1-|4-3-2---|1-2-3-4-|3-------|3-4-3-1-|2-34-2-1|2-3-2-1-|1-------",
                "D:4 A:4 Bm:4 G:4 D:4 A:4 G:2 A:2 D:4");
            AddDrum(map, "wolf", Mood.Anxious, 4, 92, 60,
                "1---3---|1-1-3---|1---3-2-|1-2-3-4-|1---3---|1-1-3--4|1---3-2-|1-2-3---",
                "3-2-1---|3-4-3---|2-1-2---|1-------|3-2-1-3-|4-34-3-2|1-2-3-2-|1-------",
                "Am:4 F:4 G:4 Am:4 Am:4 F:4 Dm:2 G:2 Am:4");
            AddDrum(map, "wolf", Mood.Curious, 4, 112, 60,
                "1-3-1-3-|1-3-113-|1-3-1-3-|1-2-3-4-|1-3-1-3-|1-3-1134|1-3-1-3-|1234-1--",
                "1-1-3-1-|4-3-1---|2-2-4-2-|3-------|1-1-3-1-|4-34-3-1|2-3-2-1-|1-------",
                "C:4 G:4 Dm:4 C:4 Am:4 F:4 G:4 C:4");

            // 난이도 5: 사나운 괴물(멧돼지, 뱀). 같은 묻고 답하기를 빠르게, 엇박과 몰아치는 북.
            AddDrum(map, "boar", Mood.Angry, 5, 124, 57,
                "1-3-1-3-|1-3-1134|1-3-1-3-|1-2-3-44|1-3-1-3-|1-3-1134|1-3-1-3-|1234-1--",
                "1-2-3-1-|4-3-2---|11-3-1-4|-3-2----|1-2-3-1-|4-3-2-34|-3-2-1-2|1-------",
                "F#m:4 D:4 F#m:4 E:4 F#m:4 D:4 Bm:4 E:2 A:2");
            Add(map, "snake", Mood.Angry, 5, 120, 70,
                "3-2-1-3-|4-3-2---|-3-2-1-2|1-------|3-2-1-3-|4-44-3-4|-2-3-2-1|2-------",
                "Gm:4 Eb:4 F:4 Gm:4 Gm:4 Eb:4 Cm:4 D7:4");

            // ---- 새 괴물 20종 (괴물 표 monster-roster). 같은 묻고 답하기 틀, 조·빠르기·악기 역할로 구별한다. ----
            // 난이도 1
            Add(map, "squirrel", Mood.Curious, 1, 100, 74, "1-2-3-4-|3-2-1---|2-3-4-3-|1-------", "D:4 G:4 A:4 D:4", Instrument.Flute);
            Add(map, "squirrel", Mood.Anxious, 1, 88, 74, "1-2-3---|2-1-----|3-2-1-2-|1-------", "D:4 A:4 G:4 D:4", Instrument.Flute);
            Add(map, "snail", Mood.Anxious, 1, 86, 65, "1-3-4---|3-1-----|1-3-4-3-|2-------", "F:4 Dm:4 F:4 C:4", Instrument.Harp);
            Add(map, "snail", Mood.Curious, 1, 98, 65, "1-3-4-3-|1-3-4---|4-3-2-3-|1-------", "F:4 Dm:4 C:4 F:4", Instrument.Harp);
            Add(map, "moth", Mood.Curious, 1, 100, 69, "3-4-3-1-|2-3-4---|3-1-2-3-|1-------", "A:4 E:4 F#m:4 A:4", Instrument.Flute);
            Add(map, "moth", Mood.Anxious, 1, 88, 69, "3-2-1---|2-3-4---|3-2-1-2-|1-------", "A:4 E:4 F#m:4 A:4", Instrument.Flute);
            AddDrum(map, "mole", Mood.Anxious, 1, 88, 60, "1---3---|1---3---|1-1-3---|1---3-4-", "1-2-3---|2-1-----|1-2-3-4-|3-------", "C:4 G:4 Am:4 C:4");
            AddDrum(map, "mole", Mood.Curious, 1, 100, 60, "1-3-1-3-|1-3-1-3-|1-3-1-3-|1-2-3---", "1-2-3-1-|4-3-2---|1-2-3-4-|3-------", "C:4 G:4 Am:4 C:4");
            Add(map, "butterfly", Mood.Curious, 1, 104, 72, "1-3-4-3-|4-3-1---|2-4-2-4-|1-------", "C:4 Am:4 G:4 C:4", Instrument.Harp);
            Add(map, "butterfly", Mood.Anxious, 1, 90, 72, "1-3-4---|3-1-----|2-4-2---|1-------", "C:4 Am:4 G:4 C:4", Instrument.Harp);

            // 난이도 2
            Add(map, "otter", Mood.Curious, 2, 106, 67, "1-3-4-3-|1-3-4---|4-34-2-1|2-1-----", "G:4 Em:4 D:4 G:4", Instrument.Harp);
            Add(map, "otter", Mood.Anxious, 2, 92, 67, "1-3-4---|3-2-1---|1-3-4-3-|2-------", "G:4 Em:4 G:4 D:4", Instrument.Harp);
            AddDrum(map, "hedgehog", Mood.Anxious, 2, 90, 62, "1---3---|1-1-3---|1---3---|1-2-3--4", "3-2-1---|3-4-3---|2-1-2---|1-------", "D:4 A:4 G:4 D:4");
            AddDrum(map, "hedgehog", Mood.Curious, 2, 104, 62, "1-3-1-34|1-3-1-3-|1-3-1-34|1-2-3---", "1-1-3-1-|4-3-1---|2-2-4-2-|3-------", "D:4 D:4 A:4 D:4");
            AddDrum(map, "newt", Mood.Anxious, 2, 88, 63, "1---3-2-|1---3---|1---3-2-|1-2-3---", "1-2-1---|3-2-1---|1-2-3-4-|3-2-----", "Eb:4 Cm:4 Eb:4 Bb:4");
            AddDrum(map, "newt", Mood.Curious, 2, 102, 63, "1-3-1-3-|1-1-3-3-|1-3-1-3-|1-3-1234", "1-2-3-1-|4-3-2---|1-2-3-4-|3-2-1---", "Eb:4 Bb:4 Cm:4 Eb:4");
            Add(map, "carp", Mood.Anxious, 2, 84, 64, "3-4-3-1-|2-------|3-4-3-2-|1-------", "E:4 B:4 E:4 B:2 E:2", Instrument.Harp);
            Add(map, "carp", Mood.Curious, 2, 98, 64, "1-3-4-3-|4-34-3-1|2-4-2-4-|1-------", "E:4 C#m:4 B:4 E:4", Instrument.Harp);

            // 난이도 3
            Add(map, "owl", Mood.Curious, 3, 96, 70, "1-2-3-1-|4-34-2--|3-4-3-1-|2-1-----", "Bb:4 F:4 Gm:4 F:2 Bb:2", Instrument.Flute);
            Add(map, "owl", Mood.Anxious, 3, 86, 70, "3-2-1---|3--4--3-|2-1-2---|1-------", "Bb:4 Gm:4 F:4 Bb:4", Instrument.Flute);
            Add(map, "sheep", Mood.Curious, 3, 100, 67, "1-3-4-3-|1-3-4-34|3-1-2-3-|1-------", "G:4 Em:4 D:4 G:4", Instrument.Harp);
            Add(map, "sheep", Mood.Anxious, 3, 88, 67, "1-3-4---|3-2-1-2-|3-4-3---|2--1----", "G:4 D:4 Em:4 D:2 G:2", Instrument.Harp);
            AddDrum(map, "crab", Mood.Anxious, 3, 90, 57, "1--13---|1-1-3-2-|1--13---|1-2-3-4-", "1-2-3---|4-3-2-1-|3-2-1---|2--1----", "A:4 E:4 F#m:4 E:2 A:2");
            AddDrum(map, "crab", Mood.Curious, 3, 106, 57, "1-3-1-34|1-3-1-3-|1-3-1-34|1-2-3-4-", "1-1-3-1-|4-3-1---|2-2-4-2-|3-------", "A:4 A:4 E:4 A:4");
            Add(map, "raccoon", Mood.Curious, 3, 110, 72, "1-1-2-3-|4-3-2---|3-3-4-3-|2-1-----", "C:4 G:4 Am:4 G:2 C:2", Instrument.Flute);
            Add(map, "raccoon", Mood.Anxious, 3, 92, 72, "1-2-1---|3-2-1---|1-2-3-4-|3-2-----", "C:4 Am:4 C:4 G:4", Instrument.Flute);

            // 난이도 4 (드문 괴물): 8마디
            Add(map, "rabbit", Mood.Curious, 4, 104, 74,
                "1-3-4-3-|1-3-4---|2-4-2-4-|3-------|1-3-4-3-|4-34-3-1|2-3-2-1-|1-------",
                "D:4 Bm:4 A:4 F#m:4 D:4 Bm:4 Em7:2 A:2 D:4", Instrument.Harp);
            Add(map, "rabbit", Mood.Anxious, 4, 90, 74,
                "3-2-1---|2-3-4---|3-2-1-2-|3-------|4-3-2-1-|2--3--4-|3-2-1-2-|1-------",
                "D:4 Em7:4 Bm:4 F#m:4 G:4 Em7:4 A:4 D:4", Instrument.Harp);
            AddDrum(map, "lizard", Mood.Anxious, 4, 94, 64,
                "1---3-2-|1-1-3---|1---3-2-|1-2-3-4-|1--13-2-|1-1-3--4|1---3-2-|1-2-3---",
                "3-2-1---|2-3-4---|3-2-1-2-|3-------|4-3-2-1-|2--3--4-|3-2-1-2-|1-------",
                "E:4 F#m7:4 C#m:4 G#m:4 A:4 F#m7:4 B:4 E:4");
            AddDrum(map, "lizard", Mood.Curious, 4, 110, 64,
                "1-3-1-3-|1-3-113-|1-3-1-3-|1-2-3-4-|1-3-1-34|1-3-1134|1-3-1-3-|1234-1--",
                "1-2-3-1-|4-3-2---|1-2-3-4-|3-------|3-4-3-1-|2-34-2-1|2-3-2-1-|1-------",
                "E:4 B:4 C#m:4 A:4 E:4 B:4 A:2 B:2 E:4");
            Add(map, "wisp", Mood.Anxious, 4, 84, 69,
                "3-4-3-1-|2---1---|3-4-3-2-|2-------|4-3-2-1-|4--1--4-|2-1-2-3-|1-------",
                "F#m:4 D:4 A:4 E:4 F#m:4 D:4 Bm:2 E:2 A:4", Instrument.Harp);
            Add(map, "wisp", Mood.Curious, 4, 100, 69,
                "1-3-4-3-|2-1-----|3-4-3-1-|2-------|4-34-3-1|2-3-4---|3-2-1-2-|1-------",
                "A:4 D:4 F#m:4 E:4 F#m:4 D:4 E:4 A:4", Instrument.Harp);

            // 난이도 5 (사나운 괴물): 화남 한 곡
            Add(map, "hawk", Mood.Angry, 5, 128, 65,
                "1-3-4-3-|2-1-----|-1-3-4-3|2-------|4-4-3-1-|2-3-4-34|-3-2-1-2|2-------",
                "Dm:4 Bb:4 F:4 C:4 Dm:4 Bb:4 Gm:4 A7:4", Instrument.Flute);
            // 돌개바람들소: 발굽이 달리는 "따-다닥" 꼴이 되풀이되는 피리 가락. 폭풍매보다 낮고 묵직하게.
            Add(map, "bison", Mood.Angry, 5, 118, 67,
                "3-34-3-1|2-1-2---|3-34-3-1|2-------|4-44-3-1|2-23-4-3|-3-2-1-2|1-------",
                "Em:4 C:4 G:4 D:4 Em:4 G:4 Am:2 D:2 Em:4", Instrument.Flute);
            AddDrum(map, "panther", Mood.Angry, 5, 126, 62,
                "1-3-1-3-|1-3-1134|1-3-1-3-|1-2-3-44|1-1-3-1-|1-3-1134|1-1-3-1-|12341234",
                "3-2-1-3-|4-3-2---|1-1-2-1-|2-------|3-2-1-3-|4-34-3-2|1-2-3-2-|3-------",
                "Bm:4 D:4 G:4 A:4 Bm:4 D:4 Em:4 F#:4");
            AddDrum(map, "croc", Mood.Angry, 5, 118, 60,
                "1--1--3-|1--1--34|1--1--3-|1-2-3-44|1--1--3-|1--1--34|1-2-1-3-|1234-34-",
                "3-3-2-1-|1-------|2-2-3-4-|3-------|3-3-2-1-|1-34-3-1|-2-1-2-3|2-------",
                "Am:4 F:4 G:4 Am:4 Am:4 F:4 Dm:4 E7:4");

            // 전설: 덤불노래새. 다른 30종을 모두 길들인 뒤 한 번 나오는 곡이라 16마디, 하프가 숲 전체를 노래한다.
            Add(map, "songbird", Mood.Curious, 5, 100, 67,
                "1-3-4-3-|1-3-4---|3-4-3-1-|2-------|4-34-3-1|2-3-4---|3-4-3-2-|1-------|" +
                "1-3-4-34|3-1-2-3-|4-34-3-1|2-------|3-4-3-1-|2-34-2-1|2-3-2-1-|1-------",
                "G:4 Em:4 Bm:4 D:4 Cmaj7:4 Am7:4 D:4 G:4 Cmaj7:4 D:4 Bm:4 Em:4 Am7:4 D:4 Cmaj7:2 D:2 G:4", Instrument.Harp);

            // 흔적 우두머리: 보스전으로만 만나므로 전설처럼 시작 기분 한 곡만 둔다. 등급(=곡 난이도)은 그 서식지보다 한 단계 위.
            // ★3 꽃갈기오소리(빈터, 북): 곰보다 묵직하게 땅을 구르는 박.
            AddDrum(map, "flowerbadger", Mood.Curious, 3, 104, 65,
                "1-3-1-3-|1-1-3-34|1-3-1-3-|1-2-3-4-|1-3-1-3-|1-1-3-34|1-3-113-|1-2-3---",
                "1-2-3-1-|4-3-2---|1-2-3-4-|3-------|1-2-3-1-|4-34-3-2|1-2-3-2-|1-------",
                "F:4 C:4 Bb:4 C:4 F:4 C:4 Bb:2 C:2 F:4");
            // ★4 물안개왜가리(샘가, 피리): 안개 속에서 길게 서 있다가 한 번에 내리꽂는 가락.
            Add(map, "mistheron", Mood.Anxious, 4, 92, 67,
                "3---4-3-|2-------|3-4-3-1-|2-------|4-3-2-1-|2--3--4-|3-2-1-2-|1-------",
                "Em:4 C:4 G:4 D:4 Em:4 C:4 Am:2 B7:2 Em:4", Instrument.Flute);
            // ★5 달수염메기(늪, 하프): 진흙 바닥을 느릿하게 휘젓는 수염처럼 엇박이 많은 가락.
            Add(map, "mooncatfish", Mood.Curious, 5, 98, 65,
                "1-3-4-3-|-2-1-2--|3-4-3-1-|2-------|4-34-3-1|-2-3-4--|3-2-1-2-|1-------",
                "Dm:4 Bb:4 F:4 C:4 Dm:4 Gm:4 Bb:2 A7:2 Dm:4", Instrument.Harp);
            // ★6 수정비늘천산갑(동굴, 하프): 수정 굴에 울리는 16마디. 주인 등급이라 엇박과 반 박이 가장 많다.
            Add(map, "crystalpangolin", Mood.Anxious, 6, 104, 60,
                "1-3-4-3-|-2-1-2-3|4-34-3-1|2-------|3-4-3-1-|-2-34-2-|1-2-3-4-|3-------|" +
                "4-34-3-1|-2-3-4-3|2-1-2-3-|4-------|3-4-34-1|-2-1-2-3|4-3-2-1-|1-------",
                "Am:4 F:4 C:4 G:4 Am:4 F:4 Dm:4 E7:4 F:4 G:4 Em:4 Am:4 Dm:4 G:4 E7:4 Am:4", Instrument.Harp);

            // ---- 별빛 숲 라비 13종(12-20): 밤하늘 아래라 대부분 단조·느린 하프와 피리, 별가루처럼 높은 음에서 내려오는 가락. ----
            // ★2 별가루무당벌레(하프), 별고양이(피리)
            Add(map, "ladybug", Mood.Curious, 2, 100, 72, "3-4-3-1-|2-3-4---|3-4-3-2-|1-------", "C:4 Am:4 F:4 G:2 C:2", Instrument.Harp);
            Add(map, "ladybug", Mood.Anxious, 2, 88, 72, "3-2-1---|2-3-4---|3-2-1-2-|1-------", "C:4 F:4 Am:4 C:4", Instrument.Harp);
            Add(map, "starcat", Mood.Anxious, 2, 90, 69, "4-3-2---|3-2-1---|2-3-4-3-|1-------", "A:4 F#m:4 D:4 E:2 A:2", Instrument.Flute);
            Add(map, "starcat", Mood.Curious, 2, 104, 69, "1-3-4-3-|2-1-----|3-4-3-4-|1-------", "A:4 E:4 F#m:4 A:4", Instrument.Flute);
            // ★3 별털키위(피리), 망원경카멜레온(북), 꿈나무늘보(하프)
            Add(map, "kiwi", Mood.Anxious, 3, 88, 71, "3-2-1---|3--4--3-|2-1-2---|1-------", "B:4 G#m:4 E:4 B:4", Instrument.Flute);
            Add(map, "kiwi", Mood.Curious, 3, 100, 71, "1-2-3-4-|3-34-2--|1-2-3-1-|2-1-----", "B:4 F#:4 G#m:4 F#:2 B:2", Instrument.Flute);
            AddDrum(map, "chameleon", Mood.Curious, 3, 104, 61, "1-3-1-34|1-3-1-3-|1-3-1-34|1-2-3---", "1-2-3-1-|4-3-1---|2-3-4-2-|1-------", "Db:4 Ab:4 Bbm:4 Db:4");
            AddDrum(map, "chameleon", Mood.Anxious, 3, 90, 61, "1---3-2-|1-1-3---|1---3-2-|1-2-34--", "3-2-1---|2-3-4---|3-2-1-2-|1-------", "Db:4 Bbm:4 Gb:4 Db:4");
            Add(map, "sloth", Mood.Anxious, 3, 82, 63, "1-3-4---|3-2-1-2-|3-4-3---|2--1----", "Eb:4 Bb:4 Cm:4 Bb:2 Eb:2", Instrument.Harp);
            Add(map, "sloth", Mood.Curious, 3, 94, 63, "1-3-4-3-|1-3-4-34|3-1-2-3-|1-------", "Eb:4 Cm:4 Ab:4 Eb:4", Instrument.Harp);
            // ★4 혜성꼬리새(피리), 꿈먹는맥(하프): 8마디 묻고 답하기
            Add(map, "cometbird", Mood.Curious, 4, 110, 72,
                "4-3-2-1-|2-3-4---|3-4-3-1-|2-------|4-34-3-1|2-3-4-3-|2-1-2-3-|1-------",
                "C:4 G:4 Am:4 Em:4 F:4 C:4 Dm:2 G:2 C:4", Instrument.Flute);
            Add(map, "cometbird", Mood.Anxious, 4, 92, 72,
                "3-2-1---|2-3-4---|3-2-1-2-|3-------|4-3-2-1-|2--3--4-|3-2-1-2-|1-------",
                "Am:4 F:4 C:4 G:4 Am:4 Dm:4 E7:4 Am:4", Instrument.Flute);
            Add(map, "tapir", Mood.Anxious, 4, 84, 65,
                "1-3-4---|3-2-1---|1-3-4-3-|2-------|3-4-3-1-|2--3--4-|3-2-1-2-|1-------",
                "F:4 Dm:4 Bb:4 C:4 F:4 Dm:4 Gm:2 C:2 F:4", Instrument.Harp);
            Add(map, "tapir", Mood.Curious, 4, 100, 65,
                "1-3-4-3-|2-1-----|3-4-3-1-|2-------|4-34-3-1|2-3-4---|3-2-1-2-|1-------",
                "F:4 C:4 Dm:4 Bb:4 F:4 C:4 Bb:4 F:4", Instrument.Harp);
            // ★5 사나운 별빛 숲 라비: 화남 한 곡. 운석코뿔소는 땅을 울리는 북, 전갈자리전갈은 빠르게 찌르는 북.
            AddDrum(map, "rhino", Mood.Angry, 5, 116, 55,
                "1--13---|1--13-34|1--13---|1-2-3-44|1--13---|1--13-34|1-1-3-1-|1234-1--",
                "1-1-2-1-|3-------|2-2-3-4-|3-------|1-1-2-1-|3-34-3-1|-2-1-2-3|1-------",
                "Em:4 C:4 D:4 Em:4 Em:4 C:4 Am:4 B7:4");
            AddDrum(map, "scorpion", Mood.Angry, 5, 128, 63,
                "1-3-1-3-|1-3-1134|-3-1-3-1|1-2-3-44|1-3-1-3-|1-3-1134|-3-1-3-1|12341234",
                "3-4-3-1-|2-------|-1-3-4-3|2-------|4-3-2-1-|2-34-3-1|-2-1-2-3|1-------",
                "Cm:4 Ab:4 Bb:4 G7:4 Cm:4 Ab:4 Fm:4 G7:4");
            // ★6 전설 별라비 4종: 별빛 숲 2구역 깊이에서 만나는 16마디 한 곡(우두머리 ★6과 같은 틀, 시작 기분만).
            Add(map, "elk", Mood.Curious, 6, 98, 62,
                "1-3-4-3-|1-3-4---|3-4-3-1-|2-------|4-34-3-1|-2-3-4--|3-4-3-2-|1-------|" +
                "1-3-4-34|3-1-2-3-|4-34-3-1|2-------|3-4-34-1|-2-1-2-3|4-3-2-1-|1-------",
                "D:4 Bm:4 G:4 A:4 D:4 Bm:4 Em:4 A:4 G:4 A:4 F#m:4 Bm:4 Em:4 A:4 G:2 A:2 D:4", Instrument.Harp);
            Add(map, "skymanta", Mood.Curious, 6, 92, 64,
                "3---4-3-|2-1-2---|3-4-3-1-|2-------|4-3-2-1-|-2-3-4--|3-2-1-2-|3-------|" +
                "4-34-3-1|-2-3-4-3|2-1-2-3-|4-------|3-4-34-1|-2-1-2-3|4-3-2-1-|1-------",
                "E:4 C#m:4 A:4 B:4 E:4 C#m:4 F#m:4 B:4 A:4 B:4 G#m:4 C#m:4 F#m:4 B:4 A:2 B:2 E:4", Instrument.Harp);
            AddDrum(map, "ursa", Mood.Anxious, 6, 96, 58,
                "1---3-2-|1-1-3--4|1--13-2-|1-2-3-4-|1-3-1-34|-3-1-3-1|1--13-2-|1-2-3---|" +
                "1-3-1-34|1-3-1134|-3-1-3-1|1-2-3-44|1--13-2-|1-3-1134|-3-1-3-1|1234-1--",
                "3-2-1---|2-3-4---|3-2-1-2-|3-------|4-3-2-1-|-2-3-4--|3-2-1-2-|1-------|" +
                "1-3-4-3-|2-34-2-1|-2-3-4-3|2-------|3-4-3-1-|-2-34-2-|1-2-3-2-|1-------",
                "Gm:4 Eb:4 Bb:4 F:4 Gm:4 Eb:4 Cm:4 D7:4 Eb:4 F:4 Dm:4 Gm:4 Cm:4 F:4 D7:4 Gm:4");
            Add(map, "galaxyturtle", Mood.Anxious, 6, 88, 60,
                "3-4-3-1-|2---1---|3-4-3-2-|-2-1-2--|4-3-2-1-|4--1--4-|2-1-2-3-|1-------|" +
                "1-3-4-34|3-1-2-3-|-4-3-2-1|2-------|3-4-34-1|-2-1-2-3|4-3-2-1-|1-------",
                "C:4 Am:4 F:4 G:4 C:4 Am:4 Dm:4 G:4 F:4 G:4 Em:4 Am:4 Dm:4 G:4 F:2 G:2 C:4", Instrument.Harp);

            // ---- 동물이 아닌 라비 6종(12-28) ----
            // ★1 홀씨뭉치(피리): 바람에 떠올랐다 내려앉는 가락. 버들강아지(피리): 물결처럼 가만가만 오르내린다. 4분음표만.
            Add(map, "dandelion", Mood.Curious, 1, 100, 67, "1-3-4---|3-2-----|1-3-4-3-|1-------", "G:4 D:4 C:4 G:4", Instrument.Flute);
            Add(map, "dandelion", Mood.Anxious, 1, 88, 67, "3-2-1---|2-3-----|3-2-1-2-|1-------", "Em:4 C:4 D:4 G:4", Instrument.Flute);
            Add(map, "catkin", Mood.Anxious, 1, 90, 70, "1-2-1---|2-3-----|3-2-1-2-|1-------", "Bb:4 F:4 Gm:4 Bb:4", Instrument.Flute);
            Add(map, "catkin", Mood.Curious, 1, 104, 70, "2-3-2---|1-2-----|3-4-3-2-|1-------", "Bb:4 Eb:4 F:4 Bb:4", Instrument.Flute);
            // ★2 별사탕(하프): 또르르 굴러 내려오는 가락.
            Add(map, "konpeito", Mood.Curious, 2, 106, 74, "4-3-2-1-|3-4-----|4-3-2-3-|1-------", "D:4 A:4 G:4 D:4", Instrument.Harp);
            Add(map, "konpeito", Mood.Anxious, 2, 92, 74, "4-3-2---|3-2-----|2-3-2-1-|1-------", "Bm:4 G:4 A:4 D:4", Instrument.Harp);
            // ★3 화음버섯(하프): 셋이 차례로 들어오듯 도 미 솔을 쌓는다. 수정알(하프): 쉬었다 울리는 돌 속 종소리.
            Add(map, "mushtrio", Mood.Curious, 3, 98, 65, "1-3-4---|1-34-3--|2-3-4-3-|1-------", "F:4 Dm:4 Bb:2 C:2 F:4", Instrument.Harp);
            Add(map, "mushtrio", Mood.Anxious, 3, 86, 65, "1-3-4---|3--2--1-|1-3-4-3-|1-------", "Dm:4 Bb:4 C:4 F:4", Instrument.Harp);
            Add(map, "geode", Mood.Anxious, 3, 84, 64, "4---3---|1-2--3--|4-3-1-2-|1-------", "E:4 C#m:4 A:2 B:2 E:4", Instrument.Harp);
            Add(map, "geode", Mood.Curious, 3, 96, 64, "1-4-3---|2-34-3--|1-4-3-2-|1-------", "E:4 A:4 B:4 E:4", Instrument.Harp);
            // ★4 메아리꼬마(피리): 한 마디를 부르면 다음 마디가 끝을 되받는 8마디.
            Add(map, "echoling", Mood.Curious, 4, 104, 69,
                "1-3-4-3-|--4-3---|2-3-4-2-|--4-2---|3-34-3-1|--3-1---|4-3-2-3-|1-------",
                "A:4 F#m:4 D:4 E:4 A:4 F#m:4 D:2 E:2 A:4", Instrument.Flute);
            Add(map, "echoling", Mood.Anxious, 4, 90, 69,
                "3-2-1---|--2-1---|4-3-2---|--3-2---|1-2-3-4-|--3--4--|3-2-1-2-|1-------",
                "F#m:4 D:4 A:4 E:4 F#m:4 D:4 E:4 A:4", Instrument.Flute);
            // ★3 지지직(북): 라디오 시보처럼 또박또박 치다가 끝에 작은 신호 음악이 흘러나온다.
            AddDrum(map, "crackle", Mood.Curious, 3, 100, 65, "1-1-3-1-|1-2-34--|1-1-3-1-|2-3-4---", "3-4-3-1-|2-3-1---|4-3-2-3-|1-------", "F:4 Dm:4 Bb:4 F:4");
            AddDrum(map, "crackle", Mood.Anxious, 3, 88, 65, "1---2-1-|1-34----|1---2-1-|3-2-1---", "3-2-1---|3-4-3---|2-1-2-3-|1-------", "Dm:4 Bb:4 C:4 F:4");
            return map;
        }

        /// <summary>
        /// 북 곡: 플레이어는 북 네 종류로 박자를, 반주는 leadSteps 가락을 leadDoMidi 조로 부른다.
        /// </summary>
        private static void AddDrum(Dictionary<string, CalmChart> map, string id, Mood mood, int difficulty, double bpm, int leadDoMidi, string groove, string leadSteps, string chords)
        {
            Add(map, id, mood, difficulty, bpm, leadDoMidi, groove, chords, Instrument.Drum);
            var chart = map[Key(id, mood)];
            chart.LanePitches = new[] { PhraseBook.DrumLow, PhraseBook.DrumMid, PhraseBook.DrumHigh, PhraseBook.DrumSlap };
            chart.LeadSteps = ParseSteps(leadSteps);
            chart.LeadPitches = new[] { leadDoMidi, leadDoMidi + 2, leadDoMidi + 4, leadDoMidi + 7 };
            if (chart.LeadSteps.Length != chart.Steps.Length) throw new ArgumentException(id + ": 가락과 북 악보 길이가 달라요");
        }

        private static void Add(Dictionary<string, CalmChart> map, string id, Mood mood, int difficulty, double bpm, int doMidi, string steps, string chords, Instrument? instrument = null)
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
                // 괴물 표에 있으면 그 악기, 아직 없는 종(다른 작업이 추가 중)은 곡 표에 적은 악기.
                Instrument = spec != null ? spec.LikedInstrument : instrument ?? Instrument.Flute,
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

        /// <summary>
        /// 기능 스위치: 플레이어 악기 음을 무료 녹음(CC0)으로 낸다(피리 = 녹음 오카리나, 하프 = 녹음 민속 하프).
        /// 왜: 코드로 만든 피리가 트럼펫처럼 들린다는 시험 소감 → 미리듣기 후보 중 사용자가 골랐다. 끄면 예전 코드 음색.
        /// 북은 지금 게임 손북을 그대로 쓴다(사용자가 고름).
        /// </summary>
        public static readonly bool RecordedInstruments = true;

        /// <summary>2·3버전(전자·신시사이저) 음색이 따로 있는지. 12-17부터 북도 전자 드럼·신스 드럼이 있어 모든 악기가 그렇다.</summary>
        public static bool HasElectricTone(Instrument instrument) { return true; }

        /// <summary>악기 버전(1 나무, 2 전자, 3 신시사이저, InstrumentVersionRules)을 음색 단계로. 범위 밖 값은 1·3으로 붙인다.</summary>
        public static int ToneTier(int grade) { return grade >= 3 ? 3 : grade == 2 ? 2 : 1; }

        /// <summary>
        /// 버전별 플레이어 음색(12-17 시안 승인). 나무 = 녹음 오카리나·민속 하프·손북,
        /// 전자 = 전자 오르간·녹음 전자 피아노·전자 드럼, 신시사이저 = 부드러운 신스·뜯는 신스·신스 드럼.
        /// </summary>
        public static Voice PlayerVoice(Instrument instrument, int midi, int tier)
        {
            tier = ToneTier(tier);
            if (tier == 1 || !HasElectricTone(instrument)) return PlayerVoice(instrument, midi);
            if (instrument == Instrument.Drum) return tier == 3 ? Voice.SynthDrum : Voice.DrumMachine;
            if (tier == 3) return instrument == Instrument.Harp ? Voice.SynthPluck : Voice.SynthLead;
            return instrument == Instrument.Harp ? Voice.EPiano : Voice.ElectricOrgan;
        }

        /// <summary>그 음색이 숨처럼 이어지는 소리인지(긴 음 파일이 필요). 뜯는 하프·건반 피아노·북은 저절로 잦아든다.</summary>
        public static bool HasLongNotes(Instrument instrument, int tier)
        {
            var v = PlayerVoice(instrument, 60, tier);
            return v == Voice.Ocarina || v == Voice.Flute || v == Voice.ElectricOrgan || v == Voice.SynthLead;
        }

        /// <summary>플레이어 악기(피리·하프)의 음색. 녹음 스위치가 꺼지면 반주와 같은 코드 음색.</summary>
        public static Voice RecordedVoice(Instrument instrument)
        {
            if (!RecordedInstruments) return VoiceFor(instrument);
            switch (instrument)
            {
                case Instrument.Harp: return Voice.FolkHarp;
                case Instrument.Drum: return VoiceFor(instrument);
                default: return Voice.Ocarina;
            }
        }

        /// <summary>
        /// 플레이어 음 하나의 음색. 북은 높이에 따라 다른 북을 친다: 낮은 음은 큰 테 북(둥), 가운데는 손북(덩·딱), 높은 음은 테 치기(탁).
        /// 그래서 북 곡의 네 줄(PhraseBook.DrumLow/Mid/High/Slap)이 서로 다른 북으로 들린다.
        /// </summary>
        public static Voice PlayerVoice(Instrument instrument, int midi)
        {
            if (instrument != Instrument.Drum) return RecordedVoice(instrument);
            if (midi < 49) return Voice.FrameDrum;
            if (midi >= 63) return Voice.Rim;
            return Voice.HandDrum;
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
            // 북 곡은 LanePitches가 북 종류라, 조의 높이는 가락(MelodyPitches)에서 읽는다.
            int doMidi = chart.MelodyPitches[0];
            // 반주 화음은 플레이어 음보다 아래에 두어 가락을 가리지 않는다.
            int padBase = Math.Max(45, Math.Min(57, doMidi - 12));
            // 베이스는 C2~B2 사이에서 근음을 잡는다.
            const int bassBase = 36;
            bool anxious = chart.Mood == Mood.Anxious;
            bool angry = chart.Mood == Mood.Angry;

            bool drum = chart.Instrument == Instrument.Drum && chart.LeadSteps != null;
            bool harp = chart.Instrument == Instrument.Harp;
            if (drum) AddLead(song, chart, angry);

            if (chart.Difficulty <= 4 && drum)
            {
                // 북 곡: 플레이어가 박을 치므로 반주에는 큰북·손뼉을 넣지 않는다(겹치면 플레이어 북이 묻힌다).
                // 대신 가락(AddLead)과 걷는 베이스, 화음이 곡을 끌고, 셰이커만 아주 작게 박을 잡아 준다(놓쳐도 박을 잃지 않게).
                Arrange.Pad(song.NewPart(chart.Difficulty >= 4 ? Voice.Strings : Voice.Pad, 0.3f, 0, 0.45f), chords, padBase, 0.55f);
                Arrange.Bass(song.NewPart(Voice.Bass, 0.5f), chords, bassBase, 0.5, anxious ? "R---5---" : "R-R-5-3-", 0.65f);
                Arrange.Drum(song.NewPart(Voice.Shaker, 0.12f, 0.35f, 0.1f), 0, len, 0.5, "oxox", 80, 0.5f);
                if (chart.Difficulty >= 3)
                {
                    // 마림바 펼침화음이 북 사이 빈자리를 채워 춤곡처럼 굴러간다.
                    Arrange.Arpeggio(song.NewPart(Voice.Marimba, 0.15f, -0.3f, 0.35f), chords, padBase + 12, 0.5,
                        anxious ? new[] { 0, -1, 2, -1, 1, -1, 2, -1 } : new[] { 0, 2, 1, 2, 0, 2, 3, 2 }, 0.5f, 0.5);
                }
                AddCallAndResponse(song, chart, chords);
                return song;
            }

            // 하프 곡은 난이도 5(전설 덤불노래새)도 같은 짜임에 더 풍성한 겹을 얹는다. 화남 곡만 아래 거친 반주.
            if (harp && !angry)
            {
                // 하프 곡: 하프가 화음을 펼치므로 반주는 넓고 느리게 숨 쉰다. 큰북 대신 테 북이 마디 첫 박만 심장처럼 짚고,
                // 현이 길게 깔리고, 피리(리드)가 화음의 3·5음을 길게 노래하는 맞선율을 맡는다. 긴 쉼마다 하프 훑기(글리산도).
                Arrange.Pad(song.NewPart(Voice.Strings, 0.32f, 0, 0.55f), chords, padBase, 0.55f);
                Arrange.Bass(song.NewPart(Voice.Bass, 0.42f), chords, bassBase, 1, "R--5", 0.6f);
                Arrange.Drum(song.NewPart(Voice.FrameDrum, 0.3f, -0.1f, 0.35f), 0, len, 1, anxious ? "x---" : "x-o-", 45, 0.55f);
                Arrange.Drum(song.NewPart(Voice.Shaker, anxious ? 0.08f : 0.12f, 0.3f, 0.1f), 0, len, 0.5, "-o-x", 80, 0.5f);
                var line = song.NewPart(chart.Difficulty >= 3 ? Voice.Flute : Voice.Reed, 0.16f, -0.25f, 0.55f);
                foreach (var c in chords)
                {
                    int[] v = c.Voicing(doMidi + 12);
                    // 화음 하나에 두 음: 3음을 먼저 길게, 화음 끝에서 5음으로 넘어가며 다음 화음을 부른다.
                    double half = Math.Max(1, c.Length / 2);
                    line.Add(c.Beat, half * 0.95, v[1], 0.55f);
                    if (c.Length > half) line.Add(c.Beat + half, (c.Length - half) * 0.95, v[2], 0.5f);
                }
                if (chart.Difficulty >= 3)
                {
                    // 오르골 펼침화음이 한 옥타브 위에서 반짝인다.
                    Arrange.Arpeggio(song.NewPart(Voice.MusicBox, 0.1f, 0.4f, 0.5f), chords, doMidi + 12, 0.5,
                        new[] { 0, -1, 1, -1, 2, -1, 1, -1 }, 0.45f, 1);
                }
                if (chart.Difficulty >= 4)
                {
                    // 드문·전설 괴물: 두 마디마다 종이 화음의 맨 위 음을 길게 울려 곡이 넓어진다.
                    var bell = song.NewPart(Voice.Bell, 0.08f, 0.45f, 0.65f);
                    foreach (var c in chords)
                        if (((int)(c.Beat / 4)) % 2 == 1) bell.Add(c.Beat, 2, c.Voicing(doMidi + 12)[c.Intervals.Length - 1], 0.45f);
                }
                if (chart.Difficulty >= 5)
                {
                    // 전설: 숲 전체가 노래하듯 낮은 첼로풍 현과 칼림바 반짝임을 더한다.
                    Arrange.Pad(song.NewPart(Voice.Strings, 0.18f, -0.2f, 0.6f), chords, padBase - 12, 0.5f);
                    Arrange.Arpeggio(song.NewPart(Voice.Kalimba, 0.08f, -0.45f, 0.55f), chords, doMidi + 12, 0.5,
                        new[] { -1, 2, -1, 1, -1, 3, -1, 2 }, 0.4f, 1);
                }
                AddGlissandoFills(song, chart, chords);
                return song;
            }

            if (chart.Difficulty <= 4)
            {
                // 가시여우 첫 부분의 반주 짜임을 모든 곡의 바탕으로 쓴다: 마디마다 화음, 근음·오도 베이스, 1·3박 큰북, 8분 셰이커.
                // 불안한 괴물은 같은 짜임을 더 부드럽게(큰북을 약하게, 셰이커를 4분음표로).
                Arrange.Pad(song.NewPart(chart.Difficulty >= 4 ? Voice.Strings : Voice.Pad, 0.34f, 0, 0.45f), chords, padBase, 0.6f);
                Arrange.Bass(song.NewPart(Voice.Bass, 0.5f), chords, bassBase, 1, chart.Difficulty >= 3 && !anxious ? "R-5R" : "R-5-", 0.65f);
                Arrange.Drum(song.NewPart(Voice.Kick, anxious ? 0.38f : 0.5f), 0, len, 1, "x-x-", 40, 0.6f);
                Arrange.Drum(song.NewPart(Voice.Shaker, anxious ? 0.16f : 0.22f, 0.3f, 0.1f), 0, len, 0.5, anxious ? "x-o-" : "oxox", 80, 0.6f);
                if (chart.Difficulty >= 2 && !anxious)
                    Arrange.Drum(song.NewPart(Voice.Snap, 0.2f, 0.2f, 0.2f), 0, len, 1, "-x-x", 70, 0.55f);
                if (chart.Difficulty >= 3)
                {
                    // 펼침화음: 가락보다 한 옥타브 아래에서 8분음표로 굴러 곡이 앞으로 가는 느낌을 준다.
                    var arpVoice = chart.Instrument == Instrument.Harp ? Voice.Marimba : Voice.Harp;
                    Arrange.Arpeggio(song.NewPart(arpVoice, 0.17f, -0.3f, 0.4f), chords, padBase, 0.5,
                        anxious ? new[] { 0, 1, 2, 1, 3, 2, 1, 2 } : new[] { 0, 2, 1, 2, 0, 2, 3, 2 }, 0.5f, 1);
                }
                if (chart.Difficulty >= 4)
                {
                    // 맞선율: 두 마디마다 화음의 3도를 종으로 길게.
                    var counter = song.NewPart(Voice.Bell, 0.1f, 0.4f, 0.6f);
                    foreach (var c in chords)
                    {
                        if (((int)(c.Beat / 4)) % 2 == 1) counter.Add(c.Beat + 2, 2, c.Voicing(doMidi + 12)[1], 0.5f);
                    }
                }
                AddCallAndResponse(song, chart, chords);
                return song;
            }

            switch (chart.Difficulty)
            {
                default:
                {
                    // 화남: 낮은 현 끊어 치기 + 몰아치는 테 북 + 8분음표 베이스.
                    Arrange.Arpeggio(song.NewPart(Voice.Strings, 0.24f, 0, 0.35f), chords, padBase, 1, new[] { 0, -1, 0, 0 }, 0.6f, 0.4);
                    Arrange.Arpeggio(song.NewPart(Voice.Strings, 0.16f, 0.2f, 0.35f), chords, padBase, 1, new[] { 2, -1, 2, 1 }, 0.55f, 0.4);
                    Arrange.Bass(song.NewPart(Voice.Bass, 0.6f), chords, bassBase, 0.5, "RRRRRR5R", 0.7f);
                    if (drum)
                    {
                        // 북 곡은 플레이어가 북을 몰아친다. 반주는 큰북을 마디 첫 박만 작게, 나머지 북은 빼서 플레이어 북이 들리게 한다.
                        Arrange.Drum(song.NewPart(Voice.Kick, 0.4f), 0, len, 1, "x---", 40, 0.6f);
                        Arrange.Drum(song.NewPart(Voice.Shaker, 0.14f, 0.4f, 0.1f), 0, len, 0.25, "xoxo", 80, 0.5f);
                        break;
                    }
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
        /// 묻고 답하기: 가락이 반 마디 넘게 쉬는 곳(긴 음 뒤)에 반주가 짧은 대답(화음 음 두세 개)을 넣는다.
        /// 그래서 어울림 겹이 꺼져도 곡이 비지 않고 이어진다(사용자 의견: 어울림이 깨지면 음악 느낌이 사라짐).
        /// </summary>
        private static void AddCallAndResponse(Song song, CalmChart chart, List<ChordSpan> chords)
        {
            var voice = chart.Instrument == Instrument.Flute ? Voice.Kalimba : chart.Instrument == Instrument.Harp ? Voice.MusicBox : Voice.Pluck;
            var fill = song.NewPart(voice, 0.16f, 0.35f, 0.45f);
            int[] steps = chart.MelodySteps;
            int n = steps.Length;
            int doMidi = chart.MelodyPitches[0];
            // 대답은 가락과 같은 높이대(낮은 악기는 한 옥타브 위)에 둔다.
            int fillBase = doMidi < 60 ? doMidi + 12 : doMidi;
            for (int i = 0; i < n; i++)
            {
                if (steps[i] < 0) continue;
                int rest = 0;
                while (i + 1 + rest < n && steps[i + 1 + rest] < 0) rest++;
                if (rest < 4) continue;
                // 긴 음 하나 뒤 한 박 쉬고, 남은 쉼 동안 8분음표로 화음을 내려온다.
                double start = (double)(i + 2) / chart.StepsPerBeat;
                var chord = ChordAt(chords, start);
                int[] v = chord.Voicing(fillBase);
                int count = Math.Min(3, (rest - 1) / 1);
                for (int k = 0; k < count && k < v.Length; k++)
                {
                    double beat = start + k * 0.5;
                    if (beat >= chart.LoopBeats) break;
                    fill.Add(beat, 0.45, v[v.Length - 1 - k], k == 0 ? 0.6f : 0.5f);
                }
            }
        }

        /// <summary>
        /// 북 곡의 가락: 반주가 LeadSteps를 노래한다. 궁금=마림바+칼림바(통통 튀는 춤곡), 불안=리드(따뜻한 갈대 피리),
        /// 화남=리드+현(거칠고 굵게). 긴 음은 다음 음까지 끈다.
        /// </summary>
        private static void AddLead(Song song, CalmChart chart, bool angry)
        {
            bool anxious = chart.Mood == Mood.Anxious;
            var main = song.NewPart(angry ? Voice.Reed : anxious ? Voice.Reed : Voice.Marimba, angry ? 0.36f : 0.4f, 0.1f, 0.4f);
            var twin = song.NewPart(angry ? Voice.Strings : anxious ? Voice.Flute : Voice.Kalimba, 0.16f, -0.2f, 0.5f);
            int[] steps = chart.LeadSteps;
            for (int i = 0; i < steps.Length; i++)
            {
                if (steps[i] < 0) continue;
                int hold = 1;
                while (i + hold < steps.Length && steps[i + hold] < 0 && hold < 6) hold++;
                double beat = (double)i / chart.StepsPerBeat;
                double length = hold / (double)chart.StepsPerBeat * 0.92;
                int midi = chart.LeadPitches[steps[i]];
                main.Add(beat, length, midi, 0.8f);
                // 두 번째 소리는 한 옥타브 위(화남은 아래)에서 겹쳐 가락을 굵게 한다.
                twin.Add(beat, length, midi + (angry ? -12 : 12), 0.6f);
            }
        }

        /// <summary>하프 곡: 가락이 반 마디 넘게 쉬는 곳에 반주 하프가 화음을 위로 훑는다(글리산도).</summary>
        private static void AddGlissandoFills(Song song, CalmChart chart, List<ChordSpan> chords)
        {
            var gliss = song.NewPart(Voice.Harp, 0.18f, 0.35f, 0.55f);
            int[] steps = chart.Steps;
            int n = steps.Length;
            int doMidi = chart.LanePitches[0];
            for (int i = 0; i < n; i++)
            {
                if (steps[i] < 0) continue;
                int rest = 0;
                while (i + 1 + rest < n && steps[i + 1 + rest] < 0) rest++;
                if (rest < 4) continue;
                double start = (double)(i + 2) / chart.StepsPerBeat;
                var chord = ChordAt(chords, start);
                int r = chord.RootNear(doMidi - 12);
                int[] tones = { r, r + chord.Intervals[1], r + chord.Intervals[2], r + 12, r + 12 + chord.Intervals[1], r + 12 + chord.Intervals[2] };
                // 한 박 안에 여섯 음을 쓸어 올린다. 음이 길게 남아 하나의 화음으로 번진다.
                for (int k = 0; k < tones.Length; k++)
                {
                    double beat = start + k / 6.0;
                    if (beat >= chart.LoopBeats) break;
                    gliss.Add(beat, 1.5, tones[k], 0.45f + k * 0.04f);
                }
            }
        }

        private static ChordSpan ChordAt(List<ChordSpan> chords, double beat)
        {
            foreach (var c in chords) if (beat >= c.Beat && beat < c.Beat + c.Length) return c;
            return chords[chords.Count - 1];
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
            // 북 곡은 플레이어 북이 아니라 반주 가락(MelodySteps)에 화음을 얹는다(북 높이에 3도를 얹으면 노래가 안 된다).
            int[] steps = chart.MelodySteps;
            int[] pitches = chart.MelodyPitches;
            int doMidi = pitches[0];
            // 낮은 가락은 괴물 목소리로 부르기엔 너무 낮아 한 옥타브 올린다.
            int octave = doMidi < 55 ? 24 : doMidi < 62 ? 12 : 0;
            for (int i = 0; i < steps.Length; i++)
            {
                int lane = steps[i];
                if (lane < 0) continue;
                int hold = 1;
                while (i + hold < steps.Length && steps[i + hold] < 0 && hold < 4) hold++;
                double beat = (double)i / chart.StepsPerBeat;
                hum.Add(beat, hold / (double)chart.StepsPerBeat * 0.9, pitches[lane] + thirdAbove[lane] + octave, 0.7f);
            }
            return song;
        }

        /// <summary>플레이어가 키를 눌렀을 때 내는 악기 음 하나. 소리 키는 NoteKey와 같다.</summary>
        public static Song BuildPlayerNote(Instrument instrument, int midi) { return BuildPlayerNote(instrument, midi, 1); }

        /// <summary>단계별 플레이어 음 하나. 소리 키는 NoteKey(악기, 음, 단계)와 같다.</summary>
        public static Song BuildPlayerNote(Instrument instrument, int midi, int tier)
        {
            tier = ToneTier(tier);
            var voice = PlayerVoice(instrument, midi, tier);
            // 건반 피아노는 손을 떼도 울림이 남아 조금 길게, 이어지는 음색은 피리와 같게, 하프·북은 짧게.
            double length = voice == Voice.EPiano ? 0.6 : HasLongNotes(instrument, tier) ? 0.45 : 0.3;
            var song = new Song
            {
                Key = NoteKey(instrument, midi, tier),
                Bpm = 60,
                LengthBeats = length,
                Loop = false,
                RoomSize = 0.4f,
                TargetRmsDb = -19,
            };
            song.NewPart(voice, 1f, 0, 0.18f).Add(0, song.LengthBeats, midi, 0.85f);
            return song;
        }

        /// <summary>
        /// 길게 이어지는 피리 음 파일의 길이(초). 토막의 긴 끝음·홀드(길게 누르기)는 이 파일을 틀고 정한 길이에서 부드럽게 줄인다.
        /// 피리만 만든다: 하프는 뜯은 줄이 2초 넘게 울리고(TailSeconds), 북은 이어지는 음이 없다.
        /// </summary>
        public const double LongNoteSeconds = 2.4;
        /// <summary>긴 음 파일은 이 간격(반음)마다 하나, 사이 높이는 재생 속도로 옮긴다(최대 ±1반음, 피리 음색이 안 변하는 폭).</summary>
        public const int LongNoteStep = 3;
        /// <summary>짧은 악기 음 파일로 충분한 길이(초). 이보다 긴 피리 음은 긴 파일을 쓴다.</summary>
        public const double ShortFluteSeconds = 0.45;

        public static bool HasLongNotes(Instrument instrument) { return HasLongNotes(instrument, 1); }

        /// <summary>그 높이를 낼 긴 음 파일의 높이. pitch에 재생 속도를 돌려준다.</summary>
        public static int LongNoteAnchor(int midi, out float pitch)
        {
            midi = PhraseBook.FitRange(midi);
            int k = (int)System.Math.Round((midi - PhraseBook.NoteMin) / (double)LongNoteStep);
            int anchor = PhraseBook.NoteMin + k * LongNoteStep;
            if (anchor > PhraseBook.NoteMax + 1) anchor -= LongNoteStep;
            pitch = (float)System.Math.Pow(2.0, (midi - anchor) / 12.0);
            return anchor;
        }

        public static IEnumerable<int> LongNoteAnchors()
        {
            for (int m = PhraseBook.NoteMin; m <= PhraseBook.NoteMax + 1; m += LongNoteStep) yield return m;
        }

        public static string LongNoteKey(Instrument instrument, int anchorMidi)
        {
            return "note." + instrument.ToString().ToLowerInvariant() + ".long." + anchorMidi;
        }

        /// <summary>단계별 긴 음 파일 키. 1단계는 예전 키 그대로(이미 만든 파일을 다시 쓰게).</summary>
        public static string LongNoteKey(Instrument instrument, int anchorMidi, int tier)
        {
            tier = ToneTier(tier);
            if (tier == 1) return LongNoteKey(instrument, anchorMidi);
            return "note." + instrument.ToString().ToLowerInvariant() + TierSuffix(tier) + ".long." + anchorMidi;
        }

        private static string TierSuffix(int tier) { return tier == 3 ? ".s" : ".e"; }

        /// <summary>길게 부는 피리 음: 떨림이 천천히 들어오고, 끝은 AudioService가 정한 길이에서 줄인다.</summary>
        public static Song BuildLongNote(Instrument instrument, int midi) { return BuildLongNote(instrument, midi, 1); }

        public static Song BuildLongNote(Instrument instrument, int midi, int tier)
        {
            var song = new Song
            {
                Key = LongNoteKey(instrument, midi, tier),
                Bpm = 60,
                LengthBeats = LongNoteSeconds,
                Loop = false,
                RoomSize = 0.4f,
                TargetRmsDb = -19,
            };
            song.NewPart(PlayerVoice(instrument, midi, tier), 1f, 0, 0.18f).Add(0, LongNoteSeconds, midi, 0.85f);
            return song;
        }

        public static string NoteKey(Instrument instrument, int midi)
        {
            return "note." + instrument.ToString().ToLowerInvariant() + "." + midi;
        }

        /// <summary>단계별 악기 음 파일 키. 1단계와 북은 보통 키, 2단계는 ".e", 3단계는 ".s"가 붙는다.</summary>
        public static string NoteKey(Instrument instrument, int midi, int tier)
        {
            tier = ToneTier(tier);
            if (tier == 1 || !HasElectricTone(instrument)) return NoteKey(instrument, midi);
            return "note." + instrument.ToString().ToLowerInvariant() + TierSuffix(tier) + "." + midi;
        }

        /// <summary>
        /// 만들 (악기, 음) 묶음. 가락 토막(PhraseBook)이 화음에서 아무 높이나 고를 수 있어 NoteMin~NoteMax를 빠짐없이 만든다.
        /// 악기를 알아볼 때 다른 악기로도 치므로 세 악기 모두 만든다.
        /// </summary>
        public static IEnumerable<KeyValuePair<Instrument, int>> AllPlayerNotes()
        {
            var seen = new SortedSet<int>();
            for (int p = PhraseBook.NoteMin; p <= PhraseBook.NoteMax; p++) seen.Add(p);
            foreach (var chart in All.Values)
            {
                foreach (int p in chart.LanePitches) seen.Add(p);
            }
            foreach (Instrument inst in new[] { Instrument.Flute, Instrument.Drum, Instrument.Harp })
            {
                foreach (int p in seen) yield return new KeyValuePair<Instrument, int>(inst, p);
            }
        }
    }
}
