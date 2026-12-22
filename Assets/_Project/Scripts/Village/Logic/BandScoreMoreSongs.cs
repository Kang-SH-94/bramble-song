// 역할: 하모니 밴드 완성곡 둘째~넷째(마을 축제와 분위기가 다른 곡 셋). BandScoreBook의 나머지 조각.
// 붙이는 곳: 없음 (엔진 없는 작곡 데이터). BandScoreBook.Get이 부르고, 미리듣기 도구("bandscore")가 WAV로 뽑는다.
// 왜: 사용자가 "분위기가 다른 곡 3곡 정도 더"를 요청(12-16). 다섯 파트(리듬·베이스·화음·주선율·반짝이)를 모두 갖춰
//     어떤 라비 편성이든 자기 파트가 있고, 라비가 없는 파트는 갈래 소리로 그대로 울린다.
// 음은 모두 C장조/가단조 음계 안(무대 곡 표 BandSong이 장음계 도수로 적기 때문). 화음에 딸림음(E, G7)만 쓴다.
using System.Collections.Generic;
using BrambleSong.Logic.Sound;

namespace BrambleSong.Logic
{
    public static partial class BandScoreBook
    {
        /// <summary>
        /// "달빛 자장가" (가단조, 76 BPM, 28마디 ≈ 90초). 잔잔하고 포근한 밤 노래.
        /// 짜임: 도입 4 → 가 8 → 나 8(조금 밝게, 현악이 깔림) → 가' 8. 북은 심장 소리처럼 1·3박만, 하프가 8분음표로 흔들어 준다.
        /// </summary>
        public static BandScore MoonLullaby()
        {
            var sc = new BandScore { Id = "moon_lullaby", TitleKo = "달빛 자장가", Song = new Song { Key = "band_moon_lullaby", Bpm = 76, Loop = false, RoomSize = 0.6f, TargetRmsDb = -19f } };
            const int Intro = 0, A1 = 16, B = 48, A2 = 80, End = 112;
            sc.Song.LengthBeats = End + 4;

            string aCh = "Am:4 F:4 C:4 G:4 Am:4 F:4 Dm:2 E:2 Am:4";
            var chords = sc.Chords;
            chords.AddRange(Notation.Progression("Am:4 F:4 C:4 E:4", Intro));
            chords.AddRange(Notation.Progression(aCh, A1));
            chords.AddRange(Notation.Progression("F:4 G:4 C:4 Am:4 Dm:4 G:4 Esus4:2 E:2 Am:4", B));
            chords.AddRange(Notation.Progression(aCh, A2));

            // ---- 주선율: 오카리나(부드럽게, 4분·2분음표 위주) ----
            var mel = sc.Add(BandPart.Melody, Voice.Ocarina, 0.6f, 0.05f, 0.4f);
            string aMel = "E5:2 D5:1 C5:1 | C5:1.5 B4:.5 A4:2 | G4:1 A4:1 C5:1 E5:1 | D5:3 r:1 | "
                        + "E5:2 G5:1 E5:1 | F5:1.5 E5:.5 C5:2 | D5:1 C5:1 B4:2 | A4:3 r:1";
            Notation.Melody(mel, A1, aMel, 0.72f);
            Notation.Melody(mel, B, "A5:2 G5:1 F5:1 | G5:1.5 F5:.5 D5:2 | E5:1 G5:1 C6:1.5 B5:.5 | A5:3 r:1 | "
                                  + "F5:2 A5:1 F5:1 | D5:1.5 E5:.5 G5:2 | A5:2 B5:2 | A5:3 r:1", 0.76f);
            Notation.Melody(mel, A2, "E5:2 D5:1 C5:1 | C5:1.5 B4:.5 A4:2 | G4:1 A4:1 C5:1 E5:1 | D5:3 r:1 | "
                                   + "E5:2 G5:1 E5:1 | F5:1.5 E5:.5 C5:2 | D5:1 C5:1 B4:2 | A4:4", 0.7f);
            mel.Add(End, 3.5, 69, 0.55f);

            // ---- 반짝이: 오르골 — 도입 자장 가락, 가락이 쉬는 4박째에 별빛 메아리, 나에서 셋째 박마다 반짝 ----
            var spark = sc.Add(BandPart.Sparkle, Voice.MusicBox, 0.36f, 0.35f, 0.5f);
            Notation.Melody(spark, Intro, "A5:.5 C6:.5 E6:1 C6:1 A5:1 | A5:.5 C6:.5 F6:1 C6:1 A5:1 | G5:.5 C6:.5 E6:1 C6:1 G5:1 | B5:.5 E6:.5 D6:1 B5:2", 0.55f);
            foreach (int bar in new[] { A1 + 12, A1 + 28, A2 + 12 })
                Notation.Melody(spark, bar + 3, "E6:.5 C6:.5", 0.45f);
            for (int k = 0; k < 8; k++)
            {
                var c = ChordAt(chords, B + k * 4 + 2);
                spark.Add(B + k * 4 + 2, 1, c.RootNear(84) + c.Intervals[c.Intervals.Length - 1] % 12, 0.3f);
            }
            Notation.Melody(spark, End, "A5:.5 C6:.5 E6:.5 A6:2.5", 0.45f);

            // ---- 화음: 민속 하프 8분음표 흔들기 + 나에서 현악 깔림 ----
            var harp = sc.Add(BandPart.Harmony, Voice.FolkHarp, 0.34f, -0.25f, 0.45f);
            var pad = sc.Add(BandPart.Harmony, Voice.Strings, 0.16f, -0.2f, 0.45f);
            foreach (var c in chords)
            {
                Arpeggio(harp, c, 45, 0.42f);
                if (c.Beat >= B && c.Beat < A2)
                    foreach (var m in c.Voicing(57)) pad.Add(c.Beat, c.Length - 0.05, m, 0.45f);
            }
            foreach (var m in new[] { 45, 52, 57, 60, 64 }) harp.Add(End, 3.5, m, 0.4f);

            // ---- 베이스: 길게 뿌리음, 셋째 박에 5음 ----
            var bass = sc.Add(BandPart.Bass, Voice.Bass, 0.62f, 0f, 0.15f);
            foreach (var c in chords)
            {
                int root = c.RootNear(33);
                if (c.Beat < A1 || c.Length < 4) { bass.Add(c.Beat, c.Length - 0.1, root, 0.6f); continue; }
                bass.Add(c.Beat, 1.9, root, 0.66f);
                bass.Add(c.Beat + 2, 1.9, root + 7, 0.5f);
            }
            bass.Add(End, 3.5, 33, 0.65f);

            // ---- 리듬: 테 북 심장 소리(1·3박), 셰이커는 뒷박에 숨소리처럼 ----
            var frame = sc.Add(BandPart.Rhythm, Voice.FrameDrum, 0.5f, -0.1f, 0.3f);
            var shaker = sc.Add(BandPart.Rhythm, Voice.Shaker, 0.2f, 0.35f, 0.2f);
            for (int bar = 2; bar < End / 4; bar++)
            {
                double b0 = bar * 4;
                frame.Add(b0, 0.5, 45, 0.6f);
                frame.Add(b0 + 2, 0.5, 45, 0.42f);
                if (b0 >= A1) for (int k = 1; k < 8; k += 2) shaker.Add(b0 + k * 0.5, 0.25, 72, 0.4f);
            }
            frame.Add(End, 1, 45, 0.5f);
            return sc;
        }

        /// <summary>
        /// "숲길 달리기" (가단조, 136 BPM, 44마디 ≈ 79초). 숲속을 달리는 신나는 모험 곡.
        /// 짜임: 도입 4(마림바 리프) → 가 8 → 나 8(가락이 높이 날고 현악이 받친다) → 가' 8 → 숨 4 → 절정 8 → 마무리 4.
        /// 킥은 박마다, 베이스는 8분음표로 달린다. 악구 끝은 손북 채움.
        /// </summary>
        public static BandScore ForestRun()
        {
            var sc = new BandScore { Id = "forest_run", TitleKo = "숲길 달리기", Song = new Song { Key = "band_forest_run", Bpm = 136, Loop = false, RoomSize = 0.35f, TargetRmsDb = -17f } };
            const int Intro = 0, A1 = 16, B = 48, A2 = 80, Outro = 112, End = 128;
            sc.Song.LengthBeats = End + 4;

            var chords = sc.Chords;
            chords.AddRange(Notation.Progression("Am:4 Am:4 F:4 G:4", Intro));
            chords.AddRange(Notation.Progression("Am:4 F:4 G:4 Em:4 Am:4 F:4 G:4 E:4", A1));
            chords.AddRange(Notation.Progression("Dm:4 Em:4 F:4 G:4 Dm:4 Em:4 F:2 G:2 E:4", B));
            chords.AddRange(Notation.Progression("Am:4 F:4 G:4 Em:4 Am:4 F:4 G:4 Am:4", A2));
            chords.AddRange(Notation.Progression("F:4 G:4 E:4 Am:4", Outro));

            // ---- 주선율: 피리(통통 튀는 8분음표) ----
            var mel = sc.Add(BandPart.Melody, Voice.Flute, 0.58f, 0.05f, 0.25f);
            string aMel = "A4:.5 C5:.5 E5:.5 A5:.5 G5:1 E5:1 | F5:.5 E5:.5 D5:.5 C5:.5 A4:2 | B4:.5 D5:.5 G5:.5 B5:.5 A5:1 G5:1 | E5:3 r:1 | "
                        + "A4:.5 C5:.5 E5:.5 A5:.5 C6:1 B5:1 | A5:.5 G5:.5 F5:.5 E5:.5 C5:2 | D5:.5 E5:.5 G5:.5 B5:.5 A5:1 G5:1 | ";
            Notation.Melody(mel, A1, aMel + "B4:3 r:1", 0.8f);
            Notation.Melody(mel, B, "F5:1.5 A5:.5 D6:2 | B5:1.5 G5:.5 E5:2 | A5:1 C6:1 A5:1 F5:1 | G5:3 r:1 | "
                                  + "D6:1 C6:.5 A5:.5 F5:1 A5:1 | B5:1 A5:.5 G5:.5 E5:2 | A5:1 C6:1 B5:1 D6:1 | E6:2 B5:1 r:1", 0.84f);
            Notation.Melody(mel, A2, aMel + "A5:3 r:1", 0.84f);
            Notation.Melody(mel, Outro, "A5:2 C6:2 | B5:2 D6:2 | B5:4 | A5:3 r:1", 0.78f);
            mel.Add(End, 2, 81, 0.7f);

            // ---- 반짝이: 마림바 — 도입 리프, 가락이 쉬는 박에 내리닫이, 나 앞 두 박은 화음 굴리기 ----
            var spark = sc.Add(BandPart.Sparkle, Voice.Marimba, 0.42f, 0.35f, 0.2f);
            string riffAm = "A5:.5 E5:.5 A5:.5 B5:.5 C6:.5 B5:.5 A5:.5 E5:.5";
            Notation.Melody(spark, Intro, riffAm + " " + riffAm + " A5:.5 F5:.5 A5:.5 B5:.5 C6:.5 B5:.5 A5:.5 F5:.5 G5:.5 D5:.5 G5:.5 A5:.5 B5:.5 A5:.5 G5:.5 D5:.5", 0.6f);
            foreach (int a in new[] { A1, A2 })
            {
                Notation.Melody(spark, a + 15, "E6:.25 D6:.25 B5:.25 G5:.25", 0.5f);
                if (a == A1) Notation.Melody(spark, a + 31, "B5:.25 A5:.25 E5:.5", 0.5f);
            }
            for (int k = 0; k < 8; k++)
            {
                var c = ChordAt(chords, B + k * 4);
                var v = c.Voicing(69);
                for (int i = 0; i < 4; i++) spark.Add(B + k * 4 + i * 0.5, 0.4, v[i % v.Length] + (i == 3 ? 12 : 0), 0.38f);
            }
            Notation.Melody(spark, Outro + 12, "E6:.5 C6:.5 A5:.5 E5:.5", 0.5f);

            // ---- 화음: 뜯는 현 뒷박 찍기(8분 뒷박마다) + 나에서 현악 ----
            var chop = sc.Add(BandPart.Harmony, Voice.Pluck, 0.26f, -0.3f, 0.2f);
            var pad = sc.Add(BandPart.Harmony, Voice.Strings, 0.18f, -0.2f, 0.35f);
            foreach (var c in chords)
            {
                var v = c.Voicing(57);
                bool inB = c.Beat >= B && c.Beat < A2;
                if (c.Beat >= Intro + 8)
                    for (double b = c.Beat + 0.5; b < c.Beat + c.Length; b += 1)
                        foreach (var m in v) chop.Add(b, 0.3, m, (b - c.Beat) % 2 > 1 ? 0.5f : 0.38f);
                if (inB || c.Beat >= Outro)
                    foreach (var m in v) pad.Add(c.Beat, c.Length - 0.05, m + 12, 0.45f);
            }
            foreach (var m in new[] { 57, 60, 64, 69 }) pad.Add(End, 2, m, 0.5f);

            // ---- 베이스: 8분음표로 달린다(뿌리·옥타브), 도입 앞 두 마디는 길게 ----
            var bass = sc.Add(BandPart.Bass, Voice.Bass, 0.72f, 0f, 0.1f);
            int[] drive = { 0, 0, 12, 0, 0, 0, 12, 7 };
            foreach (var c in chords)
            {
                int root = c.RootNear(33);
                if (c.Beat < Intro + 8) { bass.Add(c.Beat, c.Length - 0.1, root, 0.65f); continue; }
                int steps = (int)(c.Length * 2);
                for (int i = 0; i < steps; i++)
                    bass.Add(c.Beat + i * 0.5, 0.42, root + drive[i % drive.Length], i % 4 == 0 ? 0.78f : 0.55f);
            }
            bass.Add(End, 2, 33, 0.8f);

            // ---- 리듬: 킥 박마다, 테두리 2·4박, 셰이커 8분, 악구 끝 손북 채움 ----
            var kick = sc.Add(BandPart.Rhythm, Voice.Kick, 0.8f, 0f, 0.05f);
            var rim = sc.Add(BandPart.Rhythm, Voice.Rim, 0.42f, 0.15f, 0.12f);
            var shaker = sc.Add(BandPart.Rhythm, Voice.Shaker, 0.28f, 0.4f, 0.1f);
            var hand = sc.Add(BandPart.Rhythm, Voice.HandDrum, 0.5f, -0.15f, 0.15f);
            for (int bar = 0; bar < End / 4; bar++)
            {
                double b0 = bar * 4;
                bool phraseEnd = b0 + 4 == A1 || b0 + 4 == B || b0 + 4 == A2 || b0 + 4 == Outro;
                for (int k = 0; k < 8; k++) shaker.Add(b0 + k * 0.5, 0.2, 72, k % 2 == 1 ? 0.55f : 0.3f);
                if (bar < 2) continue;
                for (int k = 0; k < 4; k++)
                    if (!(phraseEnd && k == 3)) kick.Add(b0 + k, 0.5, 36, k == 0 ? 0.9f : 0.7f);
                if (b0 >= A1) { rim.Add(b0 + 1, 0.3, 60, 0.7f); rim.Add(b0 + 3, 0.3, 60, 0.75f); }
                if (phraseEnd) Notation.Melody(hand, b0 + 3, "D3:.25 D3:.25 A2:.25 A2:.25", 0.75f);
            }
            kick.Add(End, 1, 36, 0.95f);
            // ---- 숨 4 + 절정 8: 새 가락으로 한 번 더 크게(마을 축제만큼 길게, 사용자 12-22) ----
            AddClimax(sc, Outro, "Dm:4 Am:4 F:4 E:4", "F5:2 A5:2 | E5:3 r:1 | A5:1 C6:1 F5:2 | E5:2 B5:1 r:1",
                "F:4 G:4 Em:4 Am:4 F:4 G:4 E:4 Am:4",
                "C6:.5 C6:.5 A5:.5 C6:.5 F6:1 E6:1 | D6:.5 D6:.5 B5:.5 D6:.5 G6:1 D6:1 | E6:1.5 D6:.5 B5:1 G5:1 | C6:1 B5:.5 A5:.5 E5:1 A5:1 | "
                + "C6:.5 C6:.5 A5:.5 C6:.5 F6:1 A6:1 | G6:1 F6:.5 D6:.5 B5:1 D6:1 | E6:1.5 D6:.5 B5:1 E6:1 | A5:3 r:1", true);
            return sc;
        }

        /// <summary>
        /// "비 오는 찻집" (C장조, 88 BPM, 28마디 ≈ 79초). 빗소리 들리는 찻집의 느긋한 재즈풍.
        /// 짜임: 도입 4(빗방울 칼림바) → 가 8 → 나 8 → 가' 8. 7화음(maj7·m7·7), 걷는 베이스, 손가락 튕기기 2·4박.
        /// 가락은 박 앞에서 반 박 늦게 들어가 느긋하게 끈다.
        /// </summary>
        public static BandScore RainyTeahouse()
        {
            var sc = new BandScore { Id = "rainy_teahouse", TitleKo = "비 오는 찻집", Song = new Song { Key = "band_rainy_teahouse", Bpm = 88, Loop = false, RoomSize = 0.5f, TargetRmsDb = -19f } };
            const int Intro = 0, A1 = 16, B = 48, A2 = 80, End = 112;
            sc.Song.LengthBeats = End + 4;

            string aCh = "Cmaj7:4 Am7:4 Dm7:4 G7:4 Cmaj7:4 Am7:4 Dm7:2 G7:2 Cmaj7:4";
            var chords = sc.Chords;
            chords.AddRange(Notation.Progression("Fmaj7:4 Em7:4 Dm7:4 G7:4", Intro));
            chords.AddRange(Notation.Progression(aCh, A1));
            chords.AddRange(Notation.Progression("Fmaj7:4 Em7:4 Dm7:4 Cmaj7:4 Fmaj7:4 Em7:4 Dm7:2 Em7:2 G7:4", B));
            chords.AddRange(Notation.Progression(aCh, A2));

            // ---- 주선율: 전자 피아노 ----
            var mel = sc.Add(BandPart.Melody, Voice.EPiano, 0.6f, 0.05f, 0.3f);
            string aMel = "r:.5 E5:.5 G5:.5 B5:1.5 A5:1 | G5:1 E5:1 C5:2 | r:.5 F5:.5 A5:.5 C6:1.5 B5:1 | A5:1 F5:1 D5:2 | "
                        + "r:.5 E5:.5 G5:.5 B5:1 D6:1.5 | C6:1 B5:.5 A5:.5 G5:2 | F5:1 A5:1 G5:1 F5:1 | ";
            Notation.Melody(mel, A1, aMel + "E5:3 r:1", 0.74f);
            Notation.Melody(mel, B, "A5:1.5 C6:.5 E6:2 | D6:1 B5:1 G5:2 | F5:1.5 A5:.5 C6:1 A5:1 | B5:1 G5:1 E5:2 | "
                                  + "A5:.5 C6:.5 E6:.5 D6:.5 C6:1 A5:1 | B5:1 G5:1 E5:2 | F5:1 A5:1 G5:1 B5:1 | D6:2 B5:1 G5:1", 0.78f);
            Notation.Melody(mel, A2, aMel + "C6:3 r:1", 0.76f);
            foreach (var m in new[] { 64, 67, 71, 74 }) mel.Add(End, 3.5, m, 0.5f);

            // ---- 반짝이: 칼림바 빗방울 — 도입은 뒷박마다 똑똑, 가락이 쉬는 박에 대답 ----
            var spark = sc.Add(BandPart.Sparkle, Voice.Kalimba, 0.38f, 0.4f, 0.4f);
            for (int bar = 0; bar < 4; bar++)
            {
                var c = ChordAt(chords, bar * 4);
                var v = c.Voicing(79);
                spark.Add(bar * 4 + 0.5, 0.4, v[0], 0.45f);
                spark.Add(bar * 4 + 1.5, 0.4, v[2 % v.Length], 0.4f);
                spark.Add(bar * 4 + 2.5, 0.4, v[v.Length - 1], 0.42f);
                spark.Add(bar * 4 + 3, 0.4, v[1], 0.35f);
            }
            foreach (int a in new[] { A1, A2 })
            {
                Notation.Melody(spark, a + 7, "D6:.5", 0.4f); // 둘째 마디 끝(가락이 길게 끄는 자리)
                Notation.Melody(spark, a + 15, "A5:.5", 0.4f);
                Notation.Melody(spark, a + 23, "C6:.5", 0.4f);
            }
            Notation.Melody(spark, A1 + 31, "G5:.25 B5:.25 D6:.5", 0.42f);
            for (int k = 0; k < 8; k += 2) Notation.Melody(spark, B + k * 4 + 3.5, "E6:.5", 0.32f);
            Notation.Melody(spark, End + 1, "G6:.5 E6:.5 C7:2", 0.38f);

            // ---- 화음: 부드러운 패드 깔림 + 뜯는 현 엇박 찍기(2박 뒤·4박 뒤 반 박) ----
            var pad = sc.Add(BandPart.Harmony, Voice.Pad, 0.2f, -0.25f, 0.4f);
            var comp = sc.Add(BandPart.Harmony, Voice.Pluck, 0.24f, -0.3f, 0.3f);
            foreach (var c in chords)
            {
                var v = c.Voicing(52);
                foreach (var m in v) pad.Add(c.Beat, c.Length - 0.05, m, c.Beat < A1 ? 0.5f : 0.38f);
                if (c.Beat < A1) continue;
                for (double b = c.Beat + 1.5; b < c.Beat + c.Length; b += 2)
                    foreach (var m in v) comp.Add(b, 0.35, m + 12, 0.42f);
            }
            foreach (var m in new[] { 48, 55, 59, 62, 64 }) pad.Add(End, 3.5, m, 0.5f);

            // ---- 베이스: 걷는 4분음표(뿌리 → 3음/5음 → 다음 뿌리로 반음 다가가기) ----
            var bass = sc.Add(BandPart.Bass, Voice.Bass, 0.68f, 0f, 0.12f);
            foreach (var c in chords)
            {
                int root = c.RootNear(36);
                var next = ChordAt(chords, c.Beat + c.Length);
                int target = c.Beat + c.Length >= End ? 36 : next.RootNear(36);
                int approach = target > root ? target - 1 : target + 1;
                if (c.Beat < A1) { bass.Add(c.Beat, 1.9, root, 0.6f); bass.Add(c.Beat + 2, 1.9, root + 7, 0.5f); continue; }
                if (c.Length >= 4)
                {
                    bass.Add(c.Beat, 0.9, root, 0.72f);
                    bass.Add(c.Beat + 1, 0.9, root + c.Intervals[1], 0.55f);
                    bass.Add(c.Beat + 2, 0.9, root + 7, 0.6f);
                    bass.Add(c.Beat + 3, 0.9, approach, 0.5f);
                }
                else
                {
                    bass.Add(c.Beat, 0.9, root, 0.72f);
                    bass.Add(c.Beat + 1, 0.9, approach, 0.5f);
                }
            }
            bass.Add(End, 3.5, 36, 0.7f);

            // ---- 리듬: 손가락 튕기기 2·4박, 째깍(빗소리처럼) 8분, 킥은 1박과 3박 앞 반 박 ----
            var snap = sc.Add(BandPart.Rhythm, Voice.Snap, 0.4f, 0.2f, 0.25f);
            var tick = sc.Add(BandPart.Rhythm, Voice.Tick, 0.22f, 0.35f, 0.15f);
            var kick = sc.Add(BandPart.Rhythm, Voice.Kick, 0.55f, 0f, 0.08f);
            for (int bar = 0; bar < End / 4; bar++)
            {
                double b0 = bar * 4;
                for (int k = 0; k < 8; k++) tick.Add(b0 + k * 0.5, 0.15, 84, k % 2 == 0 ? 0.45f : 0.3f);
                if (b0 < A1) continue;
                snap.Add(b0 + 1, 0.3, 60, 0.7f);
                snap.Add(b0 + 3, 0.3, 60, 0.72f);
                kick.Add(b0, 0.5, 36, 0.75f);
                kick.Add(b0 + 2.5, 0.5, 36, 0.5f);
            }
            kick.Add(End, 1, 36, 0.7f);
            return sc;
        }

        /// <summary>화음을 8분음표로 오르내리며 짚는다(뿌리·5음·옥타브·3음…). 2박 화음은 앞 네 음만.</summary>
        private static void Arpeggio(Part p, ChordSpan c, int baseMidi, float vel)
        {
            int r0 = c.RootNear(baseMidi);
            int third = c.Intervals.Length > 1 ? c.Intervals[1] : 7;
            int fifth = c.Intervals.Length > 2 ? c.Intervals[2] : 7;
            int[] seq = { 0, fifth, 12, 12 + third, 12 + fifth, 12 + third, 12, fifth };
            int steps = (int)(c.Length * 2);
            for (int i = 0; i < steps; i++)
                p.Add(c.Beat + i * 0.5, 0.9, r0 + seq[i % seq.Length], i % 4 == 0 ? vel : vel * 0.8f);
        }
    }
}
