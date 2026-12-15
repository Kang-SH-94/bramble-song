// 역할: 하모니 밴드 완성곡 악보(손으로 작곡한 곡). 라비 편성(파트 다섯)에 맞춰 처음부터 끝까지 만든 곡을 적는다.
// 붙이는 곳: 없음 (엔진 없는 작곡 데이터). 미리듣기 도구(tools/AudioPreview, "bandscore")가 WAV로 뽑는다.
// 왜: 작업 방식이 바뀌었다 — 먼저 라비에 맞춘 완성곡을 만들고(완성도 우선), 그 곡을 바탕으로 공연 악보·놀이를 만든다.
//     조합식 편곡(BandArranger)은 이 완성곡들에서 규칙을 배워 다듬는다.
// 파트와 라비: 리듬 = 두더지(땅을 두드림), 베이스 = 곰, 화음 = 사슴, 주선율 = 쥐(피리), 반짝이 = 나비.
using System.Collections.Generic;
using BrambleSong.Logic.Sound;

namespace BrambleSong.Logic
{
    /// <summary>완성곡 하나: 소리 곡(Song)과 파트별 악보(어느 라비 파트가 어느 음을 내는지).</summary>
    public sealed class BandScore
    {
        public string Id;
        public string TitleKo;
        public Song Song;
        public readonly Dictionary<BandPart, List<Part>> Parts = new Dictionary<BandPart, List<Part>>();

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

    public static class BandScoreBook
    {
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
            var chords = new List<ChordSpan>();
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
