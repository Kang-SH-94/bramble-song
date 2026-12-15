// 역할: 공연 난이도에 맞춰 편곡에 꾸밈음(채움음·엇박·16분음표)을 더한다. 높은 난이도일수록 칠 거리가 많아진다.
// 붙이는 곳: 없음 (엔진 없는 규칙 코드). BandConcert가 BandArranger.Arrange 다음에 부르고, 그 뒤 BandChart.Build가 노트를 고른다.
// 왜: 편곡 음만으로는 라비 2~3마리일 때 어려움·마스터 악보가 같아졌다(고를 음이 모자라서). 같은 곡을 높은 난이도에서는
//     연주자가 꾸며서 치는 것처럼, 화음 안의 음으로만 채움음을 더해 음악은 그대로 두고 밀도만 올린다.
//     미리 듣기(난이도 없음)에는 쓰지 않는다.
using System.Collections.Generic;

namespace BrambleSong.Logic
{
    public static class BandEmbellisher
    {
        /// <summary>꾸밈 단계: 쉬움 0(없음), 보통 1(주선율 쉼 채움·리듬 엇박), 어려움 2(+다른 파트 엇박 8분), 마스터 3(+16분음표).</summary>
        public static int Level(BandDifficulty d)
        {
            return (int)d;
        }

        /// <summary>arranged(칸 순서)에 꾸밈음을 더하고 다시 칸 순서로 정렬한다.</summary>
        public static void Embellish(BandSong song, IList<MonsterInstance> members, BandDifficulty difficulty, List<BandNote> arranged)
        {
            int level = Level(difficulty);
            if (level <= 0) return;
            int count = arranged.Count; // 원래 음만 보고 꾸민다(더한 음을 다시 꾸미지 않게)
            for (int seat = 0; seat < members.Count; seat++)
            {
                var voice = BandRules.VoiceOf(MonsterCatalog.Get(members[seat].SpeciesId));
                switch (voice.Part)
                {
                    case BandPart.Melody: FillMelody(song, arranged, count, seat, voice, level); break;
                    case BandPart.Rhythm: RhythmFill(song, arranged, count, seat, level); break;
                    default: if (level >= 2) Pulse(song, arranged, seat, voice, level); break;
                }
            }
            arranged.Sort((a, b) => a.Step.CompareTo(b.Step));
        }

        // 주선율: 두 칸 이상 빈 곳(쉼)을 앞 음 근처 화음 음으로 채운다. 마스터는 박 위 음 앞에 16분음표 꾸밈(윗이웃음)을 단다.
        private static void FillMelody(BandSong song, List<BandNote> r, int count, int seat, BandVoice v, int level)
        {
            int prev = -1;
            for (int i = 0; i < count; i++)
            {
                var n = r[i];
                if (n.Seat != seat) continue;
                if (prev >= 0)
                {
                    var a = r[prev];
                    double from = System.Math.Ceiling(a.Step + a.Length);
                    int added = 0;
                    for (double s = from; s < n.Step && s < song.StepCount && added < 3; s += 1)
                    {
                        int bar = (int)(s / BandSongBook.StepsPerBar);
                        int chord = song.BarChords[bar];
                        // 앞 음에서 가장 가까운 화음 음을 번갈아(1·3·5도) 골라 가락이 크게 튀지 않게 한다.
                        int tone = Nearest(song, chord + (added % 3) * 2, a.Midi);
                        r.Add(new BandNote { Step = s, Length = 1, Tone = v.Tone, Midi = tone, Velocity = 0.45f, Seat = seat, Part = v.Part });
                        added++;
                    }
                }
                if (level >= 3 && n.Step % 2 == 0 && n.Step >= 1 && n.Step < song.StepCount)
                {
                    int up = n.Midi + (BandSongBook.DegreeToSemitones(1) - BandSongBook.DegreeToSemitones(0));
                    r.Add(new BandNote { Step = n.Step - 0.5, Length = 0.5, Tone = v.Tone, Midi = up, Velocity = 0.4f, Seat = seat, Part = v.Part });
                }
                prev = i;
            }
        }

        // 리듬: 보통부터 엇박 8분(가벼운 셰이커), 마스터는 마디 뒷부분에 16분음표 채움.
        private static void RhythmFill(BandSong song, List<BandNote> r, int count, int seat, int level)
        {
            var taken = new HashSet<double>();
            for (int i = 0; i < count; i++) if (r[i].Seat == seat) taken.Add(r[i].Step);
            for (int bar = 0; bar < song.Bars; bar++)
            {
                int start = bar * BandSongBook.StepsPerBar;
                for (int k = 1; k < BandSongBook.StepsPerBar; k += 2)
                    if (!taken.Contains(start + k)) Drum(r, seat, start + k, PhraseBook.DrumSlap, 0.36f);
                if (level >= 3)
                    for (double s = start + 4.5; s < start + BandSongBook.StepsPerBar; s += 1)
                        Drum(r, seat, s, PhraseBook.DrumSlap, 0.3f);
            }
        }

        // 베이스·화음·반짝이: 엇박 8분에 화음 음을 짧게 퉁긴다(베이스는 뿌리음, 화음은 펼침, 반짝이는 위 음).
        // 마스터는 마디 끝 반 박을 16분음표 두 개로 쪼갠다.
        private static void Pulse(BandSong song, List<BandNote> r, int seat, BandVoice v, int level)
        {
            int low, high;
            if (v.Part == BandPart.Bass) { low = BandArranger.BassLow; high = BandArranger.BassHigh; }
            else if (v.Part == BandPart.Harmony) { low = BandArranger.HarmonyLow; high = BandArranger.HarmonyHigh; }
            else { low = BandArranger.SparkleLow; high = BandArranger.SparkleHigh; }
            for (int bar = 0; bar < song.Bars; bar++)
            {
                int start = bar * BandSongBook.StepsPerBar;
                int chord = song.BarChords[bar];
                for (int k = 1, j = 0; k < BandSongBook.StepsPerBar; k += 2, j++)
                {
                    int degree = v.Part == BandPart.Bass ? chord : chord + (j % 3) * 2;
                    int midi = BandArranger.Fold(song.RootMidi + BandSongBook.DegreeToSemitones(degree), low, high);
                    r.Add(new BandNote { Step = start + k, Length = 1, Tone = v.Tone, Midi = midi, Velocity = 0.38f, Seat = seat, Part = v.Part });
                }
                if (level >= 3)
                {
                    int midi = BandArranger.Fold(song.RootMidi + BandSongBook.DegreeToSemitones(chord + 4), low, high);
                    r.Add(new BandNote { Step = start + 7.5, Length = 0.5, Tone = v.Tone, Midi = midi, Velocity = 0.34f, Seat = seat, Part = v.Part });
                }
            }
        }

        private static void Drum(List<BandNote> r, int seat, double step, int midi, float vel)
        {
            r.Add(new BandNote { Step = step, Length = 1, Tone = Instrument.Drum, Midi = midi, Velocity = vel, Seat = seat, Part = BandPart.Rhythm });
        }

        /// <summary>도수 degree의 음 가운데 near에 가장 가까운 옥타브.</summary>
        private static int Nearest(BandSong song, int degree, int near)
        {
            int m = song.RootMidi + BandSongBook.DegreeToSemitones(degree);
            while (m < near - 6) m += 12;
            while (m > near + 6) m -= 12;
            return m;
        }
    }
}
