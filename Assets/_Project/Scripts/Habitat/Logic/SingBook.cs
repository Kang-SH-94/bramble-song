// 역할: "오늘의 노래"로 부르는 네 곡의 가락, 빠르기, 숨 자리, 반주 화음 표.
// 붙이는 곳: 없음(엔진 없는 표). 소리 만들기(SingVoiceBook)와 부르기 놀이(SingGame)가 같은 표를 읽어 소리와 화면이 어긋나지 않는다.
// 가락은 공연곡 앞 네 마디(풍요는 여덟 마디)와 같다. 공연에서 듣던 노래를 목소리로 부르는 느낌을 준다.
using System.Collections.Generic;
using Unity.Scripting.LifecycleManagement;

namespace BrambleSong.Logic
{
    /// <summary>부르는 방식. 노래마다 하나로 정해 둔다.</summary>
    public enum SingStyle
    {
        Pitch = 1,  // 음높이 따라가기: 위·아래 키로 길을 따라간다
        Breath = 2, // 숨 이어 부르기: 칸이 있는 동안 누르고 끊긴 곳에서 뗀다
    }

    public struct SingNote
    {
        public int Midi;
        public double At, End; // 박
    }

    public struct SingBreath
    {
        public double At, End; // 박
        public double Length { get { return End - At; } }
    }

    public sealed class SingSong
    {
        public SongId Id;
        public SingStyle Style;
        public double Bpm;
        public double Beats;
        public SingNote[] Notes;
        public SingBreath[] Breaths;
        /// <summary>네 박마다 하프가 뜯는 화음(낮은 음부터 셋). 모자라면 처음부터 되풀이한다.</summary>
        public int[][] Chords;
        /// <summary>마지막 두 박에 함께 울리는 음.</summary>
        public int[] Final;

        public double SecondsPerBeat { get { return 60.0 / Bpm; } }

        /// <summary>그 박에 부르는 음. 쉼표에서는 바로 앞 음.</summary>
        public int MidiAt(double beat)
        {
            int m = Notes[0].Midi;
            for (int i = 0; i < Notes.Length && Notes[i].At <= beat; i++) m = Notes[i].Midi;
            return m;
        }
    }

    public static class SingBook
    {
        /// <summary>시작 전 숫자와 박 소리로 세는 박 수.</summary>
        public const int CountBeats = 4;

        [NoAutoStaticsCleanup] // 한 번 만들면 바뀌지 않는 표라 빠른 Play에서 남아도 된다
        private static readonly Dictionary<SongId, SingSong> table = Build();

        public static SingSong Of(SongId id) { return table[id]; }

        private static Dictionary<SongId, SingSong> Build()
        {
            int[] c = { 48, 55, 64 }, f = { 53, 60, 69 }, g = { 55, 62, 71 }, a = { 57, 60, 64 };
            var d = new Dictionary<SongId, SingSong>();
            Add(d, SongId.Wind, SingStyle.Pitch, 104,
                "72:.5 76:.5 79:1 84:1 79:.5 76:.5 77:1 81:1 84:1 81:1 79:.5 76:.5 72:.5 76:.5 79:2 74:1 79:1 83:1 79:1 84:2",
                null, new[] { c, f, c, g }, new[] { 48, 64 });
            Add(d, SongId.Plenty, SingStyle.Breath, 144,
                "72:1 72:.5 76:.5 79:1 79:1 81:1 81:.5 79:.5 76:2 77:1 77:.5 81:.5 84:1 81:1 79:1 74:1 79:1 83:1 84:1 84:.5 83:.5 79:1 76:1 72:1 76:.5 79:.5 81:2 83:1 79:1 74:1 76:1 72:4",
                new double[] { 0, 7, 8, 15, 16, 23, 24, 30 }, new[] { c, a, f, g, c, a, g, c }, new[] { 48, 64 });
            Add(d, SongId.Moon, SingStyle.Breath, 84,
                "69:1 72:1 76:2 72:1 69:1 65:2 67:1 64:1 67:.5 72:1.5 71:1.5 67:.5 62:2 69:2",
                new double[] { 0, 3.25, 4, 7.25, 8, 11.25, 12, 17.5 }, new[] { a, new[] { 53, 57, 60 }, c, new[] { 55, 59, 62 } }, new[] { 57, 60 });
            Add(d, SongId.Echo, SingStyle.Pitch, 100,
                "72:.5 76:.5 79:1 72:.5 76:.5 79:1 81:1 77:3 79:.5 76:.5 84:1 79:.5 76:.5 84:1 83:1 79:3 84:2",
                null, new[] { c, f, c, g }, new[] { 48, 64 });
            return d;
        }

        /// <summary>가락은 "음높이:박 길이"를 빈칸으로 이어 적는다.</summary>
        private static void Add(Dictionary<SongId, SingSong> d, SongId id, SingStyle style, double bpm, string melody, double[] breaths, int[][] chords, int[] final)
        {
            var parts = melody.Split(' ');
            var notes = new SingNote[parts.Length];
            double at = 0;
            for (int i = 0; i < parts.Length; i++)
            {
                int cut = parts[i].IndexOf(':');
                double len = double.Parse(parts[i].Substring(cut + 1), System.Globalization.CultureInfo.InvariantCulture);
                notes[i] = new SingNote { Midi = int.Parse(parts[i].Substring(0, cut), System.Globalization.CultureInfo.InvariantCulture), At = at, End = at + len };
                at += len;
            }
            var br = new SingBreath[breaths == null ? 0 : breaths.Length / 2];
            for (int i = 0; i < br.Length; i++) br[i] = new SingBreath { At = breaths[i * 2], End = breaths[i * 2 + 1] };
            d[id] = new SingSong { Id = id, Style = style, Bpm = bpm, Beats = at, Notes = notes, Breaths = br, Chords = chords, Final = final };
        }

        private static readonly int[] scale = { 0, 2, 4, 5, 7, 9, 11 };

        /// <summary>다장조 음계에서 steps칸 옮긴 음. 길을 벗어나도 어울리는 음으로 불러지게 한다.</summary>
        public static int ShiftInScale(int midi, int steps)
        {
            int octave = midi / 12, tone = midi % 12, i = 0;
            while (i < 6 && scale[i + 1] <= tone) i++;
            int j = i + steps, up = j >= 0 ? j / 7 : -((6 - j) / 7);
            return (octave + up) * 12 + scale[j - up * 7];
        }

        /// <summary>음계 칸 사이까지 이어지는 높이(0.5칸이면 두 음의 가운데). 목소리가 미끄러지는 동안 쓴다.</summary>
        public static double SlideInScale(int midi, double steps)
        {
            int low = (int)System.Math.Floor(steps);
            double part = steps - low;
            int from = ShiftInScale(midi, low);
            return part <= 0 ? from : from + (ShiftInScale(midi, low + 1) - from) * part;
        }
    }
}
