// 역할: 주제곡 "첫 자장가"의 가락·가사·반주(초안). 가사 한 글자마다 음 하나를 같이 적어 자막과 부르는 자리가 늘 맞는다.
// 붙이는 곳: 없음 (엔진 없는 작곡 데이터). 지금은 미리듣기 도구만 부른다. 게임 곡 표(BandScoreBook.Get)에는 승인 뒤 넣는다.
// 짜임: 조용한 이야기(1절) → 다짐(쌓기) → 한 박 멈춤 → 후렴에서 모두 터짐 → 라비 합창(악보 곡 네 조각이 차례로) →
//       다시 조용히 → 온음 올린 마지막 후렴 → 잘 자요. 이야기의 "흩어진 노래가 이어진다"를 소리로 들려준다.
using System;
using System.Collections.Generic;
using System.Globalization;
using BrambleSong.Logic.Sound;

namespace BrambleSong.Logic
{
    /// <summary>노래 한 글자: 언제, 얼마 동안, 어느 높이로 부르는지.</summary>
    public struct LyricNote
    {
        public string Text;
        public double Beat, Length;
        public int Midi;
        /// <summary>몇 번째 가사 줄인지.</summary>
        public int Line;
    }

    public static class FirstLullaby
    {
        public const double Bpm = 88;
        /// <summary>마지막 후렴부터 온음 올린다. 같은 후렴이 더 벅차게 들린다.</summary>
        public const int Lift = 2;
        public const int Verse = 16, Pre = 48, Chorus = 64, Scatter = 96, Bridge = 112, Final = 128, Tag = 160, Outro = 176, End = 192;

        private const string VerseText =
            "아=E4:.5 주=G4:.5 먼=G4:1 옛=E4:.5 날=D4:1.5 밤=D4:.5 하=E4:.5 늘=G4:1 아=D4:.5 래=D4:1.5 / " +
            "노=C4:.5 래=E4:.5 하=A4:1 나=G4:.5 가=E4:1.5 세=G4:.5 상=G4:.5 을=B4:.5 재=A4:.5 웠=G4:1 죠=E4:1 / " +
            "바=A4:.5 람=A4:.5 에=C5:.5 흩=A4:.5 어=G4:.5 진=F4:1.5 작=E4:.5 은=G4:.5 소=G4:1 리=E4:.5 들=C4:1.5 / " +
            "숲=D4:.5 속=F4:.5 어=A4:1 딘=G4:.5 가=F4:1.5 숨=G4:.5 을=A4:.5 쉬=B4:1 어=A4:.5 요=G4:1.5";
        // 마지막 한 박은 모두 멈춘다: 숨을 들이켜는 틈이 있어야 후렴이 터지는 것처럼 들린다.
        private const string PreText =
            "잊=A4:.5 은=A4:.5 게=B4:.5 아=C5:1 냐=A4:1.5 잠=A4:.5 든=A4:.5 거=C5:1 야=A4:2 / " +
            "내=A4:.5 가=A4:.5 먼=D5:1 저=C5:2 불=B4:.5 러=C5:.5 볼=D5:1 게=D5:1 r:1";
        private const string ChorusText =
            "라=A4:.5 비=C5:.5 야=E5:3 노=D5:1 래=C5:.5 해=D5:.5 줘=B4:2 / " +
            "흩=G4:.5 어=B4:.5 진=D5:3 별=C5:.5 을=D5:.5 이=E5:1 어=D5:.5 줘=C5:1.5 / " +
            "작=A4:.5 은=C5:.5 목=F5:1 소=E5:.5 리=C5:1.5 모=D5:1 여=E5:1 서=D5:2 / " +
            "아=E5:1 침=D5:.5 이=C5:2.5 올=C5:.5 때=D5:.5 까=B4:1 지=C5:2";
        private const string BridgeText =
            "혼=A4:.5 자=A4:.5 였=C5:.5 던=B4:.5 밤=A4:.5 은=E4:1.5 이=G4:.5 제=G4:.5 끝=B4:1 났=A4:.5 어=G4:1.5 / " +
            "들=A4:.5 리=A4:.5 니=C5:1 우=C5:.5 리=D5:.5 의=E5:1 첫=D5:1 자=D5:.5 장=E5:.5 가=E5:1 r:1";
        private const string FinalText =
            "라=A4:.5 비=C5:.5 야=E5:3 노=D5:1 래=C5:.5 해=D5:.5 줘=B4:2 / " +
            "온=G4:.5 세=B4:.5 상=D5:.5 이=D5:2.5 듣=C5:.5 고=D5:.5 있=E5:1 어=C5:2 / " +
            "작=A4:.5 은=C5:.5 목=F5:1 소=E5:.5 리=C5:1.5 모=D5:1 여=E5:1 서=D5:2 / " +
            "첫=E5:.5 자=E5:.5 장=D5:1 가=C5:.5 가=C5:1.5 되=D5:2 어=C5:2";
        private const string OutroText = "잘=A4:1 자=A4:.5 요=C5:2.5 내=B4:.5 일=B4:.5 또=A4:1 만=B4:1 나=C5:5";

        // 라비 합창: 서식지에서 찾는 악보 곡 넷(바람·풍요·달빛·메아리)의 첫 마디를 차례로 부른다(BandSongBook의 가락과 같다).
        private const string ScatterMelody = "C4:.5 E4:.5 G4:1 C5:1 G4:.5 E4:.5 | C4:.5 r:.5 C4:.5 E4:.5 G4:.5 r:.5 G4:1 | A4:1 C5:1 E5:2 | C4:.5 E4:.5 G4:1 C4:.5 E4:.5 G4:1";
        private const string TagMelody = "A4:.5 C5:.5 E5:3 | D5:1 C5:.5 D5:.5 B4:2 | G4:.5 B4:.5 D5:3 | C5:.5 D5:.5 E5:1 C5:2";

        /// <summary>가사 전체를 부르는 순서대로 돌려준다(자막·반주 도구·목소리 안내가 함께 쓴다).</summary>
        public static List<LyricNote> Lyrics()
        {
            var list = new List<LyricNote>();
            int line = 0;
            Read(list, Verse, VerseText, 0, ref line);
            Read(list, Pre, PreText, 0, ref line);
            Read(list, Chorus, ChorusText, 0, ref line);
            Read(list, Bridge, BridgeText, 0, ref line);
            Read(list, Final, FinalText, Lift, ref line);
            Read(list, Outro, OutroText, Lift, ref line);
            return list;
        }

        private static void Read(List<LyricNote> into, double beat, string text, int transpose, ref int line)
        {
            foreach (var token in text.Split(new[] { ' ' }, StringSplitOptions.RemoveEmptyEntries))
            {
                if (token == "/") { line++; continue; }
                int colon = token.IndexOf(':'), eq = token.IndexOf('=');
                double length = double.Parse(token.Substring(colon + 1), CultureInfo.InvariantCulture);
                if (eq > 0)
                    into.Add(new LyricNote { Text = token.Substring(0, eq), Beat = beat, Length = length, Line = line, Midi = SoundMath.NoteNameToMidi(token.Substring(eq + 1, colon - eq - 1)) + transpose });
                beat += length;
            }
            line++;
        }

        /// <param name="guide">true면 라비 목소리가 가사 자리를 "라"로 불러 준다. false면 반주만(노래를 얹을 바탕).</param>
        public static BandScore Build(bool guide)
        {
            var sc = new BandScore { Id = "first_lullaby", TitleKo = "첫 자장가", Song = new Song { Key = "band_first_lullaby", Bpm = Bpm, LengthBeats = End + 4, Loop = false, RoomSize = 0.6f, TargetRmsDb = -18f } };
            const string chorus = "F:4 G:4 Em:4 Am:4 F:4 G:4 Am:4 G:2 C:2";
            Chords(sc, "C:4 Am:4 F:4 G:4", 0, 0);
            Chords(sc, "C:4 G:4 Am:4 Em:4 F:4 C:4 Dm:4 G:4", Verse, 0);
            Chords(sc, "Am:4 F:4 Dm:4 G:4", Pre, 0);
            Chords(sc, chorus, Chorus, 0);
            Chords(sc, "C:4 Am:4 F:4 C:4", Scatter, 0);
            Chords(sc, "Am:4 Em:4 F:4 G:2 A:2", Bridge, 0);
            Chords(sc, chorus, Final, Lift);
            Chords(sc, "F:4 G:4 Em:4 Am:4", Tag, Lift);
            Chords(sc, "F:4 G:4 C:4 C:4", Outro, Lift);

            // ---- 노래 자리(안내 목소리) ----
            if (guide)
            {
                var la = sc.Add(BandPart.Melody, Voice.LabiLa, 0.72f, 0f, 0.32f);
                var lu = sc.Add(BandPart.Melody, Voice.LabiLu, 0.72f, 0f, 0.32f);
                foreach (var n in Lyrics())
                {
                    bool quiet = n.Beat < Pre || (n.Beat >= Bridge && n.Beat < Final) || n.Beat >= Outro;
                    (quiet && n.Length < 1 ? lu : la).Add(n.Beat, n.Length * 0.97, n.Midi, quiet ? 0.5f : 0.92f);
                }
            }

            // ---- 라비 합창: 가운데 조각 잇기, 마지막 후렴 뒤 함께 부르기, 후렴 뒤 화음 ----
            for (int k = 0; k < 3; k++)
            {
                var choir = sc.Add(BandPart.Sparkle, k == 1 ? Voice.LabiLu : Voice.LabiLa, 0.3f, (k - 1) * 0.45f, 0.45f);
                choir.Humanize = 0.014;
                double beat = Scatter;
                int bar = 0;
                // 조각마다 라비가 한 마리씩 늘어 넷째 조각에서는 모두 부른다.
                foreach (var piece in ScatterMelody.Split('|')) { if (k <= bar) Notation.Melody(choir, beat, piece, 0.75f); beat += 4; bar++; }
                Notation.Melody(choir, Tag, TagMelody, 0.9f, Lift);
            }
            var hum = sc.Add(BandPart.Harmony, Voice.LabiHum, 0.15f, 0.2f, 0.5f);
            var aah = sc.Add(BandPart.Harmony, Voice.LabiLa, 0.085f, -0.3f, 0.55f);

            var box = sc.Add(BandPart.Sparkle, Voice.MusicBox, 0.32f, 0.35f, 0.5f);
            Notation.Melody(box, 0, "A5:.5 C6:.5 E6:3 | D6:1 C6:.5 D6:.5 C6:2 | A5:.5 C6:.5 F6:1 E6:.5 C6:1.5 | D6:1 E6:1 D6:2", 0.55f);
            Notation.Melody(box, End - 8, "G5:.5 C6:.5 E6:1 G6:2 | A5:.5 C6:.5 E6:3", 0.42f, Lift);
            var harp = sc.Add(BandPart.Harmony, Voice.FolkHarp, 0.3f, -0.25f, 0.45f);
            var strings = sc.Add(BandPart.Harmony, Voice.Strings, 0.2f, -0.1f, 0.5f);
            var high = sc.Add(BandPart.Harmony, Voice.Strings, 0.13f, 0.3f, 0.55f);
            var bell = sc.Add(BandPart.Sparkle, Voice.Bell, 0.16f, 0.4f, 0.5f);
            var bass = sc.Add(BandPart.Bass, Voice.Bass, 0.66f, 0f, 0.1f);
            foreach (var c in sc.Chords)
            {
                bool big = Big(c.Beat), build = c.Beat >= Pre && c.Beat < Chorus;
                bool lastPre = c.Beat == Chorus - 4;
                double len = lastPre ? 3 : c.Length;                   // 멈춤 박에서는 모두 쉰다
                if (c.Beat == Final - 2) len = 1;
                if (c.Beat >= Verse || c.Beat >= 8)
                    for (int i = 0; i * 0.5 < len - 1e-6; i++)
                    {
                        int[] up = { 0, 1, 2, 3, 2, 1, 2, 1 };
                        int step = up[i % 8];
                        int m = c.RootNear(48) + (step == 3 ? 12 : c.Intervals[step]);
                        harp.Add(c.Beat + i * 0.5, 0.9, m, i % 4 == 0 ? 0.5f : 0.38f);
                    }
                if (big || build)
                    foreach (var m in c.Voicing(55)) strings.Add(c.Beat, len - 0.05, m, big ? 0.62f : 0.4f);
                if (big)
                {
                    foreach (var m in c.Voicing(67)) high.Add(c.Beat, len - 0.05, m, 0.55f);
                    foreach (var m in c.Voicing(60)) aah.Add(c.Beat, len - 0.05, m, c.Beat >= Final ? 0.9f : 0.6f);
                    bell.Add(c.Beat, len, c.RootNear(72) + 12, 0.5f);
                }
                if (c.Beat >= Scatter && c.Beat < Final || c.Beat >= Outro) foreach (var m in c.Voicing(55)) hum.Add(c.Beat, len - 0.05, m, 0.55f);
                if (c.Beat >= Bridge && c.Beat < Final) continue;      // 다리는 베이스도 비운다(다음 후렴이 더 크게 들리게)
                if (c.Beat < Verse + 16) { if (c.Beat >= Verse) bass.Add(c.Beat, len - 0.1, c.RootNear(36), 0.5f); continue; }
                int root = c.RootNear(36);
                if (big || build) for (int i = 0; i * 0.5 < len - 1e-6; i++) bass.Add(c.Beat + i * 0.5, 0.45, i % 4 == 3 && big ? root + 12 : root, i % 2 == 0 ? 0.85f : 0.6f);
                else { bass.Add(c.Beat, len * 0.5 - 0.1, root, 0.66f); bass.Add(c.Beat + len * 0.5, len * 0.5 - 0.1, root + 7, 0.5f); }
            }
            foreach (var m in new[] { 50, 57, 62, 66, 69, 74 }) harp.Add(End, 3.5, m, 0.4f);
            bass.Add(End, 3.5, 38, 0.5f);

            // ---- 받쳐 오르는 대선율: 후렴의 긴 음 사이를 현악이 올라가며 채운다 ----
            var rise = sc.Add(BandPart.Harmony, Voice.Strings, 0.3f, -0.35f, 0.45f);
            const string riseText = "r:1 A5:1 G5:1 F5:1 | G5:2 B5:2 | r:1 G5:1 A5:1 B5:1 | C6:3 B5:1 | A5:2 C6:2 | B5:2 D6:2 | C6:3 A5:1 | B5:2 C6:2";
            Notation.Melody(rise, Chorus, riseText, 0.5f);
            Notation.Melody(rise, Final, riseText, 0.66f, Lift);

            // ---- 리듬 ----
            var kick = sc.Add(BandPart.Rhythm, Voice.Kick, 0.85f, 0f, 0.06f);
            var frame = sc.Add(BandPart.Rhythm, Voice.FrameDrum, 0.6f, -0.1f, 0.3f);
            var rim = sc.Add(BandPart.Rhythm, Voice.Rim, 0.45f, 0.1f, 0.25f);
            var snap = sc.Add(BandPart.Rhythm, Voice.Snap, 0.3f, -0.1f, 0.3f);
            var shaker = sc.Add(BandPart.Rhythm, Voice.Shaker, 0.26f, 0.35f, 0.12f);
            for (double b = Verse + 16; b < Outro; b += 4)
            {
                if (b >= Bridge && b < Final) continue;
                if (Big(b))
                {
                    kick.Add(b, 0.5, 36, 0.95f); kick.Add(b + 1.5, 0.5, 36, 0.55f); kick.Add(b + 2, 0.5, 36, 0.85f);
                    for (int k = 1; k < 4; k += 2) { rim.Add(b + k, 0.3, 60, 0.85f); snap.Add(b + k, 0.3, 60, 0.8f); }
                    for (int k = 0; k < 8; k++) shaker.Add(b + k * 0.5, 0.2, 72, k % 2 == 1 ? 0.62f : 0.36f);
                    if (b == Chorus + 12 || b == Final + 12 || b == Final + 28) Notation.Melody(frame, b + 3, "D3:.25 D3:.25 A2:.25 A2:.25", 0.75f);
                }
                else if (b >= Pre && b < Chorus)
                {
                    // 쌓기: 박마다 북 → 셋째 마디 반 박 → 넷째 마디 점점 촘촘히, 그리고 멈춤.
                    int bar = (int)(b - Pre) / 4;
                    double step = bar < 2 ? 1 : bar == 2 ? 0.5 : 0.25, until = bar == 3 ? 3 : 4;
                    for (double k = 0; k < until - 1e-6; k += step) frame.Add(b + k, 0.4, 45, (float)(0.35 + 0.12 * bar + (bar == 3 ? 0.08 * k : 0)));
                    if (bar < 3) kick.Add(b, 0.5, 36, 0.7f);
                }
                else { frame.Add(b, 0.5, 45, 0.55f); frame.Add(b + 2, 0.5, 45, 0.4f); }
            }
            Notation.Melody(frame, Final - 2, "D3:.25 D3:.25 D3:.25 D3:.25", 0.7f);
            return sc;
        }

        private static bool Big(double beat) { return (beat >= Chorus && beat < Scatter) || (beat >= Final && beat < Outro); }

        private static void Chords(BandScore sc, string text, double beat, int transpose)
        {
            foreach (var c in Notation.Progression(text, beat))
            {
                var moved = c;
                moved.Root = (c.Root + transpose) % 12;
                sc.Chords.Add(moved);
            }
        }
    }
}
