// 역할: 공연 기본 반주("무대 반주"). 무대에 선 라비가 맡지 않은 파트를 조용히 받쳐 곡이 늘 노래처럼 들리게 한다.
// 붙이는 곳: 없음 (엔진 없는 규칙 코드). BandArranger.Arrange가 라비 편곡 뒤에 더한다. 자리 번호는 -1이라 악보(BandChart)에는 안 들어간다.
// 왜: 라비 둘(리듬+주선율)만 세우면 베이스·화음이 비어 북과 가락만 들려 노래 같지 않았다(테스트 소감).
//     사용자가 좋아한 달래기 첫 곡 느낌(밝은 그루브: 킥·셰이커·베이스, 쉼표에 메아리 가락)과
//     "모든 소리는 반주 화음의 음으로 박에 맞춰" 원칙을 공연에도 쓴다. 베이스·허밍은 달래기와 같은 장식 소리(CalmTone)다.
// 라비가 그 파트를 맡으면 무대 반주는 그 파트를 비켜 준다(라비 소리가 주인공).
using System.Collections.Generic;

namespace BrambleSong.Logic
{
    public static class BandHouseBand
    {
        /// <summary>기능 스위치. 문제가 생기면 false로 끈다(작업 규칙 9번).</summary>
        public static readonly bool Enabled = true;

        /// <summary>무대 반주 음의 자리 번호(라비 자리가 아님).</summary>
        public const int Seat = -1;

        public static void Add(BandSong song, IList<MonsterInstance> members, List<BandNote> r)
        {
            if (!Enabled) return;
            var has = new bool[BandRules.PartCount];
            foreach (var m in members) has[(int)BandRules.VoiceOf(MonsterCatalog.Get(m.SpeciesId)).Part] = true;
            for (int bar = 0; bar < song.Bars; bar++)
            {
                int start = bar * BandSongBook.StepsPerBar;
                int chord = song.BarChords[bar];
                int root = song.RootMidi + BandSongBook.DegreeToSemitones(chord);
                if (!has[(int)BandPart.Rhythm]) Groove(r, start);
                if (!has[(int)BandPart.Bass]) Bass(r, song, chord, start);
                if (!has[(int)BandPart.Harmony])
                {
                    // 허밍 화음: 마디 첫 박에 3음·5음을 옅게(라비들이 뒤에서 흥얼거리는 느낌).
                    Cue(r, start, 8, CalmTone.Hum, song.RootMidi + BandSongBook.DegreeToSemitones(chord + 2), 0.16f, BandPart.Harmony);
                    Cue(r, start, 8, CalmTone.Hum, song.RootMidi + BandSongBook.DegreeToSemitones(chord + 4), 0.14f, BandPart.Harmony);
                }
                if (!has[(int)BandPart.Melody]) Melody(r, song, bar);
            }
            if (!has[(int)BandPart.Sparkle]) Echo(r, song);
            // 끝맺음: 마지막 마디 다음 첫 박에 뿌리음 베이스(라비 끝맺음 화음의 바닥).
            if (!has[(int)BandPart.Bass])
                Cue(r, song.StepCount, 8, CalmTone.Bass, song.RootMidi + BandSongBook.DegreeToSemitones(song.BarChords[song.Bars - 1]), 0.45f, BandPart.Bass);
        }

        // 킥(1·3박) + 가벼운 뒷박(2·4박) + 셰이커(엇박 8분): 달래기 첫 곡 같은 밝은 그루브.
        private static void Groove(List<BandNote> r, int start)
        {
            Drum(r, start, PhraseBook.DrumLow, 0.42f);
            Drum(r, start + 4, PhraseBook.DrumLow, 0.36f);
            Drum(r, start + 2, PhraseBook.DrumMid, 0.2f);
            Drum(r, start + 6, PhraseBook.DrumMid, 0.2f);
            for (int k = 1; k < BandSongBook.StepsPerBar; k += 2) Drum(r, start + k, PhraseBook.DrumSlap, 0.13f);
        }

        // 베이스: 1박 뿌리음, 3박 5음, 4박 뒤 3음으로 다음 마디에 이어 준다.
        private static void Bass(List<BandNote> r, BandSong song, int chord, int start)
        {
            Cue(r, start, 3, CalmTone.Bass, song.RootMidi + BandSongBook.DegreeToSemitones(chord), 0.42f, BandPart.Bass);
            Cue(r, start + 4, 2, CalmTone.Bass, song.RootMidi + BandSongBook.DegreeToSemitones(chord + 4), 0.34f, BandPart.Bass);
            Cue(r, start + 7, 1, CalmTone.Bass, song.RootMidi + BandSongBook.DegreeToSemitones(chord + 2), 0.26f, BandPart.Bass);
        }

        // 주선율 라비가 없으면 피리가 곡 가락을 조용히 분다(무슨 곡인지 들리게).
        private static void Melody(List<BandNote> r, BandSong song, int bar)
        {
            int start = bar * BandSongBook.StepsPerBar;
            for (int i = start; i < start + BandSongBook.StepsPerBar; i++)
            {
                int d = song.Melody[i];
                if (d == BandSongBook.Rest || d == BandSongBook.Hold) continue;
                int len = 1;
                while (i + len < song.StepCount && song.Melody[i + len] == BandSongBook.Hold && len < 4) len++;
                int midi = BandArranger.FitMelody(song.RootMidi + BandSongBook.DegreeToSemitones(d));
                r.Add(new BandNote { Step = i, Length = len, Tone = Instrument.Flute, Midi = midi, Velocity = 0.42f, Seat = Seat, Part = BandPart.Melody });
            }
        }

        // 메아리: 가락이 두 칸 넘게 쉬면 바로 앞 음을 한 옥타브 위에서 하프로 작게 되받는다(쉼표가 비어 들리지 않게).
        private static void Echo(List<BandNote> r, BandSong song)
        {
            int last = -1, lastEnd = 0;
            for (int i = 0; i < song.StepCount; i++)
            {
                int d = song.Melody[i];
                if (d == BandSongBook.Hold) continue;
                if (d == BandSongBook.Rest)
                {
                    if (last >= 0 && i - lastEnd == 1 && RestLength(song, i) >= 2)
                    {
                        int midi = BandArranger.Fold(song.RootMidi + BandSongBook.DegreeToSemitones(last) + 12, BandArranger.SparkleLow - 12, BandArranger.SparkleHigh);
                        r.Add(new BandNote { Step = i + 0.0, Length = 1, Tone = Instrument.Harp, Midi = midi, Velocity = 0.2f, Seat = Seat, Part = BandPart.Sparkle });
                        r.Add(new BandNote { Step = i + 1.0, Length = 1, Tone = Instrument.Harp, Midi = midi, Velocity = 0.12f, Seat = Seat, Part = BandPart.Sparkle });
                    }
                    continue;
                }
                last = d;
                int len = 1;
                while (i + len < song.StepCount && song.Melody[i + len] == BandSongBook.Hold) len++;
                lastEnd = i + len;
                i += len - 1;
            }
        }

        private static int RestLength(BandSong song, int from)
        {
            int n = 0;
            while (from + n < song.StepCount && song.Melody[from + n] == BandSongBook.Rest) n++;
            return n;
        }

        private static void Drum(List<BandNote> r, double step, int midi, float vel)
        {
            r.Add(new BandNote { Step = step, Length = 1, Tone = Instrument.Drum, Midi = midi, Velocity = vel, Seat = Seat, Part = BandPart.Rhythm });
        }

        private static void Cue(List<BandNote> r, double step, double len, CalmTone tone, int midi, float vel, BandPart part)
        {
            // 뿌리가 시(B)인 마디는 5음이 소리 파일 범위를 넘는다. 넘칠 때만 한 옥타브 내린다.
            midi = BandArranger.Fold(midi, PhraseBook.NoteMin, PhraseBook.NoteMax);
            r.Add(new BandNote { Step = step, Length = len, Midi = midi, Velocity = vel, Seat = Seat, Part = part, IsCue = true, CueTone = tone });
        }
    }
}
