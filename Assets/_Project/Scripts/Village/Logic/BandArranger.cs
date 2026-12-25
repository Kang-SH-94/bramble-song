// 역할: 악단 곡(BandSong)을 무대에 선 라비들의 파트·버릇에 맞춰 음 목록으로 풀어 쓴다(편곡).
// 붙이는 곳: 없음 (엔진 없는 규칙 코드). 공연 화면이 이 목록을 박에 맞춰 AudioService.ScheduleNote로 예약한다.
// 왜 미리 굽지 않고 코드로 풀어 쓰나: 라비 31종 × 자리 5개 조합마다 소리 파일을 만들 수 없다.
//     악기 음 하나하나(피리·북·하프, PhraseBook.NoteMin~NoteMax)는 이미 있어서, 그 음을 겹쳐 합주를 만든다.
// 음 범위: 베이스 45~57, 화음 57~72, 주선율은 곡의 도부터, 반짝이 76~88. 모두 PhraseBook.NoteMin~NoteMax 안이다.
using System.Collections.Generic;

namespace BrambleSong.Logic
{
    public struct BandNote
    {
        /// <summary>곡 시작부터 몇 칸 뒤(8분음표 칸, 소수 가능).</summary>
        public double Step;
        /// <summary>음 길이(칸).</summary>
        public double Length;
        public Instrument Tone;
        public int Midi;
        public float Velocity;
        /// <summary>이 음을 낸 무대 자리(0부터). 끝맺음 화음도 그 자리 라비 것.</summary>
        public int Seat;
        public BandPart Part;
        /// <summary>true면 악기 음이 아니라 장식 소리(CalmTone: 베이스·허밍)로 울린다. 무대 반주(BandHouseBand)가 쓴다.</summary>
        public bool IsCue;
        public CalmTone CueTone;
        /// <summary>노래를 따라가는 악보(BandScore.Guide)의 음이면 난이도 단계 + 1, 아니면 0.</summary>
        public int Guide;
    }

    public static class BandArranger
    {
        public const int BassLow = 45, BassHigh = 57;
        public const int HarmonyLow = 57, HarmonyHigh = 72;
        public const int SparkleLow = 76, SparkleHigh = 88;

        /// <summary>곡 끝 맺음 화음까지 포함한 총 칸 수(공연 길이).</summary>
        public static int TotalSteps(BandSong song)
        {
            return song.StepCount + BandSongBook.StepsPerBar;
        }

        /// <summary>
        /// 편곡한다. members는 자리 순서(빈 자리 없이), seats는 각 라비가 선 자리 번호(알림·불빛용, null이면 순서대로).
        /// result는 다시 쓰는 목록이며 칸 순서로 정렬해 돌려준다.
        /// </summary>
        public static void Arrange(BandSong song, IList<MonsterInstance> members, List<BandNote> result)
        {
            result.Clear();
            var partSeen = new int[BandRules.PartCount];
            for (int seat = 0; seat < members.Count; seat++)
            {
                var m = members[seat];
                var spec = MonsterCatalog.Get(m.SpeciesId);
                var voice = BandRules.VoiceOf(spec);
                int nth = partSeen[(int)voice.Part]++; // 같은 파트 몇 번째 라비인지(둘째 주선율은 3도 아래로 받쳐 준다)
                for (int bar = 0; bar < song.Bars; bar++)
                {
                    int start = bar * BandSongBook.StepsPerBar;
                    int chord = song.BarChords[bar];
                    switch (voice.Part)
                    {
                        case BandPart.Rhythm: Rhythm(result, seat, voice.Style, start, nth); break;
                        case BandPart.Bass: Bass(result, seat, voice, song, chord, start); break;
                        case BandPart.Harmony: Harmony(result, seat, voice, song, chord, start); break;
                        case BandPart.Melody: Melody(result, seat, voice, song, bar, nth, m.IsVariant); break;
                        default: Sparkle(result, seat, voice, song, chord, bar); break;
                    }
                }
                Ending(result, seat, voice, song);
            }
            BandHouseBand.Add(song, members, result); // 라비가 맡지 않은 파트를 무대 반주가 조용히 받친다(노래처럼 들리게)
            result.Sort((a, b) => a.Step.CompareTo(b.Step));
        }

        // ---------- 리듬 ----------

        private static void Rhythm(List<BandNote> r, int seat, int style, int start, int nth)
        {
            // 둘째 리듬 라비는 조금 작게: 두 북이 같은 박을 치면 너무 커진다.
            float v = nth == 0 ? 1f : 0.7f;
            switch (style)
            {
                case 0: // 쿵짝: 1·3박 큰북, 2·4박 작은북
                    Drum(r, seat, start + 0, PhraseBook.DrumLow, 0.9f * v);
                    Drum(r, seat, start + 2, PhraseBook.DrumHigh, 0.7f * v);
                    Drum(r, seat, start + 4, PhraseBook.DrumLow, 0.85f * v);
                    Drum(r, seat, start + 6, PhraseBook.DrumHigh, 0.7f * v);
                    break;
                case 1: // 셰이커: 8분음표마다 가볍게, 마디 처음만 큰북
                    Drum(r, seat, start, PhraseBook.DrumLow, 0.7f * v);
                    for (int i = 0; i < 8; i++) Drum(r, seat, start + i, PhraseBook.DrumSlap, (i % 2 == 0 ? 0.4f : 0.28f) * v);
                    break;
                default: // 엇박: 쿵 . . 쿵 딱 . 덩 덩
                    Drum(r, seat, start + 0, PhraseBook.DrumLow, 0.9f * v);
                    Drum(r, seat, start + 3, PhraseBook.DrumLow, 0.75f * v);
                    Drum(r, seat, start + 4, PhraseBook.DrumHigh, 0.7f * v);
                    Drum(r, seat, start + 6, PhraseBook.DrumMid, 0.55f * v);
                    Drum(r, seat, start + 7, PhraseBook.DrumMid, 0.5f * v);
                    break;
            }
        }

        private static void Drum(List<BandNote> r, int seat, double step, int midi, float vel)
        {
            r.Add(new BandNote { Step = step, Length = 1, Tone = Instrument.Drum, Midi = midi, Velocity = vel, Seat = seat, Part = BandPart.Rhythm });
        }

        // ---------- 베이스 ----------

        private static void Bass(List<BandNote> r, int seat, BandVoice v, BandSong song, int chord, int start)
        {
            int root = Fold(Pitch(song, chord), BassLow, BassHigh);
            int third = Fold(Pitch(song, chord + 2), BassLow, BassHigh);
            int fifth = Fold(Pitch(song, chord + 4), BassLow, BassHigh);
            switch (v.Style)
            {
                case 0: // 길게: 1·3박에 뿌리음
                    Add(r, seat, v, start, 3, root, 0.8f);
                    Add(r, seat, v, start + 4, 3, root, 0.7f);
                    break;
                case 1: // 걷는 베이스: 뿌리 - 3음 - 5음 - 3음
                    Add(r, seat, v, start, 2, root, 0.8f);
                    Add(r, seat, v, start + 2, 2, third, 0.6f);
                    Add(r, seat, v, start + 4, 2, fifth, 0.7f);
                    Add(r, seat, v, start + 6, 2, third, 0.6f);
                    break;
                default: // 옥타브 튕김: 뿌리와 한 옥타브 위를 번갈아
                    int up = root + 12 <= BassHigh + 12 ? root + 12 : root;
                    for (int i = 0; i < 4; i++) Add(r, seat, v, start + i * 2, 1, i % 2 == 0 ? root : up, i % 2 == 0 ? 0.8f : 0.55f);
                    break;
            }
        }

        // ---------- 화음 ----------

        private static void Harmony(List<BandNote> r, int seat, BandVoice v, BandSong song, int chord, int start)
        {
            int a = Fold(Pitch(song, chord), HarmonyLow, HarmonyHigh);
            int b = Fold(Pitch(song, chord + 2), HarmonyLow, HarmonyHigh);
            int c = Fold(Pitch(song, chord + 4), HarmonyLow, HarmonyHigh);
            switch (v.Style)
            {
                case 0: // 긴 화음: 마디 처음에 세 음을 함께, 한 마디 내내
                    Add(r, seat, v, start, 7, a, 0.35f);
                    Add(r, seat, v, start, 7, b, 0.32f);
                    Add(r, seat, v, start, 7, c, 0.32f);
                    break;
                case 1: // 펼침화음: 세 음을 차례로 굴린다
                    int[] order = { a, b, c, b, a, c, b, c };
                    for (int i = 0; i < 8; i++) Add(r, seat, v, start + i, 1, order[i], i == 0 ? 0.45f : 0.32f);
                    break;
                default: // 뒷박 찍기: 2·4박에 짧게
                    for (int k = 2; k < 8; k += 4)
                    {
                        Add(r, seat, v, start + k, 1, a, 0.35f);
                        Add(r, seat, v, start + k, 1, b, 0.32f);
                        Add(r, seat, v, start + k, 1, c, 0.32f);
                    }
                    break;
            }
        }

        // ---------- 주선율 ----------

        private static void Melody(List<BandNote> r, int seat, BandVoice v, BandSong song, int bar, int nth, bool variant)
        {
            int start = bar * BandSongBook.StepsPerBar;
            int end = start + BandSongBook.StepsPerBar;
            for (int i = start; i < end; i++)
            {
                int d = song.Melody[i];
                if (d == BandSongBook.Rest || d == BandSongBook.Hold) continue;
                int len = 1;
                while (i + len < song.StepCount && song.Melody[i + len] == BandSongBook.Hold && len < 4) len++;
                // 둘째 주선율은 3도 아래(도수 -2)로 받쳐 이중창이 되고, 셋째부터는 한 옥타브 아래로 겹친다.
                int degree = nth == 1 ? d - 2 : nth >= 2 ? d - 7 : d;
                int midi = song.RootMidi + BandSongBook.DegreeToSemitones(degree);
                if (v.Style == 1 && nth == 0 && midi + 12 <= PhraseBook.NoteMax) midi += 12; // 한 옥타브 위
                midi = FitMelody(midi);
                float vel = nth == 0 ? 0.75f : 0.5f;
                Add(r, seat, v, i, len, midi, vel);
                // 꾸밈음: 긴 음 앞 반 칸에 윗이웃음을 살짝
                if (v.Style == 2 && nth == 0 && len >= 2 && i > 0)
                    Add(r, seat, v, i - 0.5, 0.5, FitMelody(song.RootMidi + BandSongBook.DegreeToSemitones(degree + 1)), 0.4f);
            }
            // 금빛 라비 솔로: 곡 마지막 마디의 쉼표 자리를 빠른 오름 가락으로 채운다.
            if (variant && nth == 0 && bar == song.Bars - 1)
            {
                int[] run = { 4, 6, 7, 9 };
                for (int k = 0; k < run.Length; k++)
                    Add(r, seat, v, start + 4 + k, 1, FitMelody(song.RootMidi + BandSongBook.DegreeToSemitones(run[k])), 0.6f);
            }
        }

        // ---------- 반짝이 ----------

        private static void Sparkle(List<BandNote> r, int seat, BandVoice v, BandSong song, int chord, int bar)
        {
            int start = bar * BandSongBook.StepsPerBar;
            int top = Fold(Pitch(song, chord + 4), SparkleLow, SparkleHigh);
            int mid = Fold(Pitch(song, chord + 2), SparkleLow, SparkleHigh);
            int low = Fold(Pitch(song, chord), SparkleLow, SparkleHigh);
            switch (v.Style)
            {
                case 0: // 마디 끝 반짝: 화음 위 음을 내려온다
                    Add(r, seat, v, start + 6, 0.5, Max3(top, mid, low), 0.3f);
                    Add(r, seat, v, start + 6.5, 0.5, Mid3(top, mid, low), 0.26f);
                    Add(r, seat, v, start + 7, 1, Min3(top, mid, low), 0.24f);
                    break;
                case 1: // 메아리: 주선율을 두 칸 늦게 높고 작게 따라 한다
                    for (int i = start; i < start + BandSongBook.StepsPerBar; i++)
                    {
                        int d = song.Melody[i];
                        if (d == BandSongBook.Rest || d == BandSongBook.Hold) continue;
                        if (i + 2 >= song.StepCount) continue;
                        Add(r, seat, v, i + 2, 1, Fold(song.RootMidi + BandSongBook.DegreeToSemitones(d), SparkleLow, SparkleHigh), 0.22f);
                    }
                    break;
                default: // 쉼표 채우기: 주선율이 쉬는 칸에 화음 음을 번갈아
                    bool flip = false;
                    for (int i = start; i < start + BandSongBook.StepsPerBar; i++)
                    {
                        if (song.Melody[i] != BandSongBook.Rest) continue;
                        Add(r, seat, v, i, 1, flip ? mid : top, 0.25f);
                        flip = !flip;
                    }
                    break;
            }
        }

        // ---------- 끝맺음 ----------

        /// <summary>곡이 끝나면 모두 함께 으뜸 화음 한 번(마지막 마디 화음 = 곡의 으뜸).</summary>
        private static void Ending(List<BandNote> r, int seat, BandVoice v, BandSong song)
        {
            int at = song.StepCount;
            int chord = song.BarChords[song.Bars - 1];
            switch (v.Part)
            {
                case BandPart.Rhythm:
                    Drum(r, seat, at, PhraseBook.DrumLow, 0.9f);
                    Drum(r, seat, at, PhraseBook.DrumHigh, 0.6f);
                    break;
                case BandPart.Bass: Add(r, seat, v, at, 6, Fold(Pitch(song, chord), BassLow, BassHigh), 0.8f); break;
                case BandPart.Harmony:
                    Add(r, seat, v, at, 8, Fold(Pitch(song, chord), HarmonyLow, HarmonyHigh), 0.35f);
                    Add(r, seat, v, at, 8, Fold(Pitch(song, chord + 2), HarmonyLow, HarmonyHigh), 0.32f);
                    Add(r, seat, v, at, 8, Fold(Pitch(song, chord + 4), HarmonyLow, HarmonyHigh), 0.32f);
                    break;
                case BandPart.Melody: Add(r, seat, v, at, 6, FitMelody(song.RootMidi + BandSongBook.DegreeToSemitones(chord)), 0.6f); break;
                default: Add(r, seat, v, at + 1, 2, Fold(Pitch(song, chord + 4), SparkleLow, SparkleHigh), 0.25f); break;
            }
        }

        // ---------- 도구 ----------

        private static void Add(List<BandNote> r, int seat, BandVoice v, double step, double len, int midi, float vel)
        {
            r.Add(new BandNote { Step = step, Length = len, Tone = v.Tone, Midi = midi, Velocity = vel, Seat = seat, Part = v.Part });
        }

        /// <summary>곡 조에서 도수의 음(옥타브는 Fold가 맞춘다).</summary>
        private static int Pitch(BandSong song, int degree)
        {
            return song.RootMidi + BandSongBook.DegreeToSemitones(degree);
        }

        /// <summary>음을 옥타브 단위로 옮겨 low~high 안에 넣는다.</summary>
        public static int Fold(int midi, int low, int high)
        {
            while (midi < low) midi += 12;
            while (midi > high) midi -= 12;
            return midi;
        }

        public static int FitMelody(int midi)
        {
            return Fold(midi, PhraseBook.NoteMin + 12, PhraseBook.NoteMax);
        }

        private static int Max3(int a, int b, int c) { return a > b ? (a > c ? a : c) : (b > c ? b : c); }
        private static int Min3(int a, int b, int c) { return a < b ? (a < c ? a : c) : (b < c ? b : c); }
        private static int Mid3(int a, int b, int c) { return a + b + c - Max3(a, b, c) - Min3(a, b, c); }
    }
}
