// 역할: 달래기를 "곡처럼" 들리게 하는 짧은 소리들을 곡의 화음에서 고른다.
//       판정 종소리, 놓쳤을 때의 막힌 음, 준비 박 대신 곡 도입, 성공 끝 화음 + 라비 노래, 실패 때 줄어드는 한숨,
//       기분이 바뀔 때 넘어가는 장식, 어울림 때 라비 허밍 화음, 북을 화음 높이에 맞추기.
// 붙이는 곳: 없음 (엔진 없는 코드). HabitatController·AudioCalmBackend가 부르고 AudioService.ScheduleCues로 예약한다.
// 왜: 곡과 상관없는 효과음(삑, 딱딱, 징글)은 반주 위에 다른 조로 끼어들어 곡이 깨져 들린다.
//     모든 소리를 그 순간 반주 화음의 음으로 고르고 박에 맞춰 내면, 맞히든 놓치든 곡의 한 부분으로 들린다.
// 메모리: 모든 함수는 부르는 쪽이 한 번 만든 CueNote[MaxCues] 배열을 채운다(매 프레임 새 메모리를 쓰지 않는다).
using System;
using System.Collections.Generic;
using BrambleSong.Logic.Sound;

namespace BrambleSong.Logic
{
    /// <summary>달래기 장식 소리의 음색. 소리 파일 종류이기도 하다(저장되지 않음, 숫자는 소리 키에만 쓰인다).</summary>
    public enum CalmTone
    {
        Chime = 0, // 작은 종: 판정, 도입, 끝 화음
        Hum = 1,   // 라비 허밍: 어울림 화음, 끝 노래, 실패 한숨
        Mute = 2,  // 막힌 음(줄을 손으로 누른 채 뜯은 소리): 놓침
        Bass = 3,  // 낮은 베이스: 도입·끝 화음의 바닥, 북 토막의 바닥음
        Tom = 4,   // 음 높이가 있는 손북: 북 토막의 가운데·높은 북을 화음 음으로
    }

    /// <summary>장식 소리 하나. Offset은 시작 시각부터 초.</summary>
    public struct CueNote
    {
        public double Offset;
        public CalmTone Tone;
        public int Midi;
        public float Velocity;
    }

    public static class CalmCueBook
    {
        /// <summary>한 번에 채우는 소리 수의 최대. 부르는 쪽은 이 길이의 배열을 한 번만 만든다.</summary>
        public const int MaxCues = 16;

        /// <summary>소리 파일은 이 간격(반음)마다 하나만 만들고 사이 높이는 재생 속도로 옮긴다(용량 절약, 최대 ±2반음).</summary>
        public const int AnchorStep = 4;

        public static readonly CalmTone[] AllTones = { CalmTone.Chime, CalmTone.Hum, CalmTone.Mute, CalmTone.Bass, CalmTone.Tom };

        public static int MinMidi(CalmTone t)
        {
            switch (t)
            {
                case CalmTone.Chime: return 67;
                case CalmTone.Hum: return 55;
                case CalmTone.Bass: return 31;
                default: return 40; // Mute, Tom
            }
        }

        public static int MaxMidi(CalmTone t)
        {
            return MinMidi(t) + AnchorStep * 7;
        }

        /// <summary>그 음색이 있는 높이 안으로 옥타브를 옮긴다.</summary>
        public static int Fit(CalmTone t, int midi)
        {
            int lo = MinMidi(t), hi = MaxMidi(t);
            while (midi < lo) midi += 12;
            while (midi > hi) midi -= 12;
            return midi;
        }

        /// <summary>그 높이를 낼 소리 파일의 높이(가장 가까운 기준음). pitch에 재생 속도를 돌려준다.</summary>
        public static int Anchor(CalmTone t, int midi, out float pitch)
        {
            midi = Fit(t, midi);
            int lo = MinMidi(t);
            int k = (int)Math.Round((midi - lo) / (double)AnchorStep);
            k = Math.Max(0, Math.Min(7, k));
            int anchor = lo + k * AnchorStep;
            pitch = (float)Math.Pow(2.0, (midi - anchor) / 12.0);
            return anchor;
        }

        public static string Key(CalmTone t, int anchorMidi)
        {
            return "tone." + t.ToString().ToLowerInvariant() + "." + anchorMidi;
        }

        /// <summary>소리 목록(SoundBank가 돈다). 음색마다 기준음 8개.</summary>
        public static IEnumerable<SoundEntry> Entries()
        {
            foreach (var tone in AllTones)
            {
                for (int k = 0; k < 8; k++)
                {
                    var t = tone;
                    int midi = MinMidi(t) + k * AnchorStep;
                    yield return new SoundEntry { Key = Key(t, midi), Category = SoundCategory.Note, Render = () => Mixer.Render(Build(t, midi), true) };
                }
            }
        }

        /// <summary>장식 소리 한 음. 플레이어 가락을 가리지 않게 모두 작고 짧다.</summary>
        public static Song Build(CalmTone t, int midi)
        {
            var song = new Song { Key = Key(t, midi), Bpm = 60, Loop = false };
            switch (t)
            {
                case CalmTone.Chime:
                    song.LengthBeats = 0.35; song.RoomSize = 0.5f; song.TargetRmsDb = -25;
                    song.NewPart(Voice.Bell, 1f, 0, 0.3f).Add(0, 0.35, midi, 0.7f);
                    break;
                case CalmTone.Hum:
                    song.LengthBeats = 0.8; song.RoomSize = 0.5f; song.TargetRmsDb = -23;
                    song.NewPart(Voice.Hum, 1f, 0, 0.3f).Add(0, 0.8, midi, 0.8f);
                    break;
                case CalmTone.Mute:
                    // 막힌 음: 아주 짧게 뜯고 울림을 거의 안 둔다. 박에 맞춘 "툭" 소리라 곡이 끊기지 않는다.
                    song.LengthBeats = 0.06; song.RoomSize = 0.15f; song.TargetRmsDb = -24;
                    song.NewPart(Voice.Pluck, 1f, 0, 0.05f).Add(0, 0.06, midi, 0.6f);
                    song.NewPart(Voice.HandDrum, 0.5f, 0, 0.05f).Add(0, 0.06, midi, 0.5f);
                    break;
                case CalmTone.Bass:
                    song.LengthBeats = 0.6; song.RoomSize = 0.3f; song.TargetRmsDb = -21;
                    song.NewPart(Voice.Bass, 1f, 0, 0.1f).Add(0, 0.6, midi, 0.8f);
                    break;
                default: // Tom
                    song.LengthBeats = 0.3; song.RoomSize = 0.35f; song.TargetRmsDb = -19;
                    song.NewPart(Voice.HandDrum, 1f, 0, 0.15f).Add(0, 0.3, midi, 0.85f);
                    break;
            }
            return song;
        }

        // ---------------- 화음 도우미 ----------------

        private static int Interval(ChordSpan c, int i, int fallback)
        {
            return c.Intervals != null && c.Intervals.Length > i ? c.Intervals[i] : fallback;
        }

        /// <summary>화음의 i번째 음(0 근음, 1 셋째, 2 다섯째, 3 위 근음...)을 near 이상 가장 가까운 높이로.</summary>
        public static int ChordTone(ChordSpan c, int i, int near)
        {
            int count = c.Intervals != null && c.Intervals.Length > 0 ? Math.Min(3, c.Intervals.Length) : 3;
            int oct = i / count;
            int idx = i % count;
            int fallback = idx == 1 ? 4 : idx == 2 ? 7 : 0;
            return c.RootNear(near) + Interval(c, idx, fallback) + 12 * oct;
        }

        /// <summary>midi보다 높은 화음 음 중 가장 가까운 것(어울림 허밍이 3도쯤 위에서 같이 부르게).</summary>
        public static int HarmonyAbove(ChordSpan c, int midi)
        {
            int best = midi + 4;
            int bestGap = int.MaxValue;
            int count = c.Intervals != null && c.Intervals.Length > 0 ? c.Intervals.Length : 0;
            int root = ((c.Root % 12) + 12) % 12;
            for (int up = 3; up <= 9; up++)
            {
                int pc = (((midi + up) % 12) + 12) % 12;
                bool inChord = count == 0 ? (pc == root || pc == (root + 4) % 12 || pc == (root + 7) % 12) : false;
                for (int i = 0; i < count && !inChord; i++) if ((root + c.Intervals[i]) % 12 == pc) inChord = true;
                if (inChord && up < bestGap) { bestGap = up; best = midi + up; }
            }
            return best;
        }

        private static int Put(CueNote[] b, int n, double offset, CalmTone t, int midi, float vel)
        {
            if (n >= b.Length) return n;
            b[n].Offset = offset;
            b[n].Tone = t;
            b[n].Midi = Fit(t, midi);
            b[n].Velocity = vel;
            return n + 1;
        }

        private static void Check(CueNote[] b)
        {
            if (b == null || b.Length < MaxCues) throw new ArgumentException("buffer는 CalmCueBook.MaxCues 칸 이상이어야 해요");
        }

        // ---------------- 장면별 소리 ----------------

        /// <summary>
        /// 판정 종소리: 그 박 화음의 음 하나. 완벽은 높은 근음(밝게 닫힘), 좋음은 셋째음(조금 작게).
        /// 반 박에 맞춰 내므로 리듬도 곡에 얹힌다.
        /// </summary>
        public static int JudgeChime(ChordSpan chord, bool perfect, CueNote[] b)
        {
            Check(b);
            return perfect ? Put(b, 0, 0, CalmTone.Chime, ChordTone(chord, 3, 72), 0.55f)
                           : Put(b, 0, 0, CalmTone.Chime, ChordTone(chord, 1, 72), 0.35f);
        }

        /// <summary>놓침·틀린 음: "삑" 대신 그 박 화음 근음의 막힌 음. 틀려도 박은 살아 있게.</summary>
        public static int MissNote(ChordSpan chord, CueNote[] b)
        {
            Check(b);
            return Put(b, 0, 0, CalmTone.Mute, ChordTone(chord, 0, 45), 0.8f);
        }

        /// <summary>
        /// 준비 박 대신 곡 도입: 박마다 종소리가 그 곡 첫 화음을 하나씩 올라가고(셀 수 있게), 두 박마다 베이스가 바닥을 잡는다.
        /// 마지막 두 박은 곡 마지막 화음(보통 딸림화음)으로 바꿔 첫 마디로 자연스럽게 넘어간다.
        /// </summary>
        public static int Intro(ChordSpan[] chords, int beats, double secondsPerBeat, CueNote[] b)
        {
            Check(b);
            if (chords == null || chords.Length == 0) return 0;
            beats = Math.Max(1, Math.Min(8, beats));
            var home = chords[0];
            var turn = chords[chords.Length - 1];
            int n = 0;
            for (int i = 0; i < beats; i++)
            {
                var c = beats >= 4 && i >= beats - 2 ? turn : home;
                double t = i * secondsPerBeat;
                // 첫 박은 조금 세게(박을 세기 쉽게). 종소리는 근음·셋째·다섯째·위 근음으로 올라간다.
                n = Put(b, n, t, CalmTone.Chime, ChordTone(c, i % 4, 72), i == 0 ? 0.6f : 0.42f);
                if (i % 2 == 0) n = Put(b, n, t, CalmTone.Bass, ChordTone(c, 0, 36), i == 0 ? 0.7f : 0.5f);
            }
            return n;
        }

        /// <summary>
        /// 기분이 바뀌어 새 곡으로 넘어갈 때: 앞 바퀴 마지막 박에 새 곡 첫 화음으로 올라가는 세 음,
        /// 새 바퀴 첫 박에 그 화음 종소리와 베이스. 시작 시각 = 새 바퀴 시작 - 한 박.
        /// </summary>
        public static int Pickup(ChordSpan next, double secondsPerBeat, CueNote[] b)
        {
            Check(b);
            int n = 0;
            for (int i = 0; i < 3; i++) n = Put(b, n, i * secondsPerBeat / 3, CalmTone.Chime, ChordTone(next, i, 72), 0.3f + i * 0.08f);
            double land = secondsPerBeat;
            n = Put(b, n, land, CalmTone.Chime, ChordTone(next, 3, 72), 0.5f);
            n = Put(b, n, land, CalmTone.Bass, ChordTone(next, 0, 36), 0.65f);
            return n;
        }

        /// <summary>
        /// 성공 끝맺음: 곡 마지막 화음 한 박 → 첫 화음(으뜸화음)으로 닫는다. 종소리를 펼쳐 치고,
        /// 라비가 다섯째 → 셋째 → 근음으로 따라 불러 "같이 끝낸" 느낌을 준다.
        /// </summary>
        public static int Cadence(ChordSpan[] chords, double secondsPerBeat, CueNote[] b)
        {
            Check(b);
            if (chords == null || chords.Length == 0) return 0;
            var home = chords[0];
            var turn = chords[chords.Length - 1];
            double s = secondsPerBeat;
            int n = 0;
            n = Put(b, n, 0, CalmTone.Bass, ChordTone(turn, 0, 36), 0.6f);
            for (int i = 0; i < 3; i++) n = Put(b, n, i * 0.05, CalmTone.Chime, ChordTone(turn, i, 72), 0.35f);
            n = Put(b, n, 0, CalmTone.Hum, ChordTone(home, 2, 60), 0.5f);
            n = Put(b, n, s, CalmTone.Bass, ChordTone(home, 0, 36), 0.75f);
            for (int i = 0; i < 4; i++) n = Put(b, n, s + i * 0.06, CalmTone.Chime, ChordTone(home, i, 72), 0.5f - i * 0.04f);
            n = Put(b, n, s, CalmTone.Hum, ChordTone(home, 1, 60), 0.55f);
            n = Put(b, n, s * 2, CalmTone.Hum, ChordTone(home, 0, 60), 0.6f);
            n = Put(b, n, s * 2, CalmTone.Chime, ChordTone(home, 3, 79), 0.3f);
            return n;
        }

        /// <summary>실패: 라비가 힘없이 내려가는 세 음(다섯째 → 셋째 → 근음), 점점 작게. 반주는 천천히 줄어든다.</summary>
        public static int Sigh(ChordSpan chord, double secondsPerBeat, CueNote[] b)
        {
            Check(b);
            int n = 0;
            n = Put(b, n, 0, CalmTone.Hum, ChordTone(chord, 2, 60), 0.4f);
            n = Put(b, n, secondsPerBeat, CalmTone.Hum, ChordTone(chord, 1, 60), 0.3f);
            n = Put(b, n, secondsPerBeat * 2, CalmTone.Hum, ChordTone(chord, 0, 60), 0.2f);
            return n;
        }

        /// <summary>
        /// 북 토막 음을 화음 높이에 싣는다. 북은 높이가 없어 반주 위에서 "소리만 다르게" 들렸다(시험 소감).
        /// 가운데 북 = 그 박 화음 근음, 높은 북 = 다섯째음인 손북으로 바꾸고, 낮은 북·테 치기는 그대로 둔다(박의 뼈대).
        /// 반환: 바꾼 음색(Tom이면 midi를 화음 음으로 바꿈). 바꾸지 않으면 false.
        /// </summary>
        public static bool TuneDrum(ChordSpan chord, ref int midi)
        {
            if (midi == PhraseBook.DrumMid) { midi = Fit(CalmTone.Tom, ChordTone(chord, 0, 48)); return true; }
            if (midi == PhraseBook.DrumHigh) { midi = Fit(CalmTone.Tom, ChordTone(chord, 2, 52)); return true; }
            return false;
        }
    }
}
