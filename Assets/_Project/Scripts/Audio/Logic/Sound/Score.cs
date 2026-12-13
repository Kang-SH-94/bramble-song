// 역할: 곡 데이터(음, 파트, 곡)와 사람이 읽을 수 있는 음 적기("E5:1 D5:.5 r:1")를 읽는 곳.
// 붙이는 곳: 없음 (엔진 없는 코드). 작곡 데이터(MusicBook, CalmSongBook)가 이걸로 곡을 적는다.
using System;
using System.Collections.Generic;
using System.Globalization;

namespace BrambleSong.Logic.Sound
{
    public struct NoteEvent
    {
        /// <summary>곡 시작부터 몇 박째에 시작하는지.</summary>
        public double Beat;
        /// <summary>몇 박 동안 누르고 있는지.</summary>
        public double Length;
        public double Midi;
        public float Velocity;
    }

    public sealed class Part
    {
        public Voice Voice;
        public float Gain = 1f;
        /// <summary>-1 왼쪽 ~ 1 오른쪽.</summary>
        public float Pan;
        /// <summary>울림(리버브)으로 보내는 양 0~1.</summary>
        public float Reverb = 0.25f;
        /// <summary>음마다 박자를 아주 조금 흔들어(초) 기계처럼 딱딱하게 들리지 않게 한다. 달래기 반주는 0.</summary>
        public double Humanize;
        public readonly List<NoteEvent> Notes = new List<NoteEvent>();

        public Part(Voice voice, float gain, float pan = 0f, float reverb = 0.25f)
        {
            Voice = voice;
            Gain = gain;
            Pan = pan;
            Reverb = reverb;
        }

        public Part Add(double beat, double length, double midi, float velocity = 0.8f)
        {
            Notes.Add(new NoteEvent { Beat = beat, Length = length, Midi = midi, Velocity = velocity });
            return this;
        }
    }

    public sealed class Song
    {
        public string Key;
        public double Bpm;
        /// <summary>곡 길이(박). 되풀이하는 곡은 정확히 이 길이에서 처음으로 이어진다.</summary>
        public double LengthBeats;
        public bool Loop = true;
        /// <summary>곡 전체 울림 크기(방 크기 느낌) 0~1. 동굴은 크게.</summary>
        public float RoomSize = 0.6f;
        /// <summary>마지막에 맞출 소리 크기(RMS, dB). 배경음은 작게 둔다(작게 시작 규칙).</summary>
        public double TargetRmsDb = -22;
        /// <summary>0보다 크면 평균 크기 대신 최고 크기를 이 값에 맞춘다. 아주 짧은 효과음은 평균 크기가 잘 안 맞아서 쓴다.</summary>
        public double TargetPeak;
        public readonly List<Part> Parts = new List<Part>();

        public double SecondsPerBeat { get { return 60.0 / Bpm; } }

        public Part NewPart(Voice voice, float gain, float pan = 0f, float reverb = 0.25f)
        {
            var p = new Part(voice, gain, pan, reverb);
            Parts.Add(p);
            return p;
        }
    }

    /// <summary>
    /// 음 적기 읽기. 형식: 빈칸으로 나눈 "음이름:박" 묶음. 예) "E5:1 D5:.5 C5:.5 r:2"
    /// r은 쉼표. 박을 안 적으면 바로 앞 길이를 쓴다. 끝에 !를 붙이면 세게(악센트).
    /// 화음 이름(예: "Am7")도 읽는다.
    /// </summary>
    public static class Notation
    {
        /// <summary>가락을 파트에 넣고, 끝난 박 위치를 돌려준다.</summary>
        public static double Melody(Part part, double startBeat, string text, float velocity = 0.8f, int transpose = 0, double legato = 0.92)
        {
            double beat = startBeat;
            double last = 1;
            foreach (var raw in text.Split(new[] { ' ', '\n', '\r', '\t', '|' }, StringSplitOptions.RemoveEmptyEntries))
            {
                string token = raw;
                float vel = velocity;
                if (token.EndsWith("!", StringComparison.Ordinal))
                {
                    vel = Math.Min(1f, velocity * 1.25f);
                    token = token.Substring(0, token.Length - 1);
                }
                string name = token;
                int colon = token.IndexOf(':');
                if (colon >= 0)
                {
                    name = token.Substring(0, colon);
                    last = double.Parse(token.Substring(colon + 1), CultureInfo.InvariantCulture);
                }
                if (name != "r") part.Add(beat, last * legato, SoundMath.NoteNameToMidi(name) + transpose, vel);
                beat += last;
            }
            return beat;
        }

        /// <summary>"C", "Am", "G7", "Fmaj7", "Dm7", "Esus4", "Bbadd9", "Bdim" 같은 화음 이름을 음(근음 기준 반음 수)으로 바꾼다.</summary>
        public static int[] ChordIntervals(string quality)
        {
            switch (quality)
            {
                case "": return new[] { 0, 4, 7 };
                case "m": return new[] { 0, 3, 7 };
                case "7": return new[] { 0, 4, 7, 10 };
                case "m7": return new[] { 0, 3, 7, 10 };
                case "maj7": return new[] { 0, 4, 7, 11 };
                case "sus2": return new[] { 0, 2, 7 };
                case "sus4": return new[] { 0, 5, 7 };
                case "add9": return new[] { 0, 4, 7, 14 };
                case "madd9": return new[] { 0, 3, 7, 14 };
                case "6": return new[] { 0, 4, 7, 9 };
                case "m6": return new[] { 0, 3, 7, 9 };
                case "dim": return new[] { 0, 3, 6 };
                case "5": return new[] { 0, 7 };
                default: throw new ArgumentException("알 수 없는 화음: " + quality);
            }
        }

        /// <summary>화음 이름을 근음 음높이 반음(0~11)과 구성음 간격으로 나눈다.</summary>
        public static void ParseChord(string chord, out int rootPitchClass, out int[] intervals)
        {
            int len = 1;
            if (chord.Length > 1 && (chord[1] == '#' || chord[1] == 'b')) len = 2;
            int midi = SoundMath.NoteNameToMidi(chord.Substring(0, len) + "0");
            rootPitchClass = ((midi % 12) + 12) % 12;
            intervals = ChordIntervals(chord.Substring(len));
        }

        /// <summary>
        /// 화음 진행 읽기: "Am:4 F:4 C:2 G:2" (박을 안 적으면 앞 길이). 화음 이름, 시작 박, 길이를 돌려준다.
        /// </summary>
        public static List<ChordSpan> Progression(string text, double startBeat = 0)
        {
            var list = new List<ChordSpan>();
            double beat = startBeat;
            double last = 4;
            foreach (var raw in text.Split(new[] { ' ', '\n', '\r', '\t', '|' }, StringSplitOptions.RemoveEmptyEntries))
            {
                string name = raw;
                int colon = raw.IndexOf(':');
                if (colon >= 0)
                {
                    name = raw.Substring(0, colon);
                    last = double.Parse(raw.Substring(colon + 1), CultureInfo.InvariantCulture);
                }
                int root;
                int[] intervals;
                ParseChord(name, out root, out intervals);
                list.Add(new ChordSpan { Name = name, Root = root, Intervals = intervals, Beat = beat, Length = last });
                beat += last;
            }
            return list;
        }
    }

    public struct ChordSpan
    {
        public string Name;
        /// <summary>근음 높이 반음 0~11 (C=0).</summary>
        public int Root;
        public int[] Intervals;
        public double Beat;
        public double Length;

        /// <summary>근음을 baseMidi 근처(그 이상 가장 가까운 음)에 둔 MIDI 번호.</summary>
        public int RootNear(int baseMidi)
        {
            int m = baseMidi - ((baseMidi % 12) + 12) % 12 + Root;
            if (m < baseMidi) m += 12;
            return m;
        }

        /// <summary>근음을 baseMidi 위로 두고 구성음을 쌓은 MIDI 번호들.</summary>
        public int[] Voicing(int baseMidi)
        {
            int r = RootNear(baseMidi);
            var notes = new int[Intervals.Length];
            for (int i = 0; i < notes.Length; i++) notes[i] = r + Intervals[i];
            return notes;
        }
    }
}
