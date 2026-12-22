// 역할: 하모니 밴드 완성곡 다섯째~아홉째 — 기본 궁합을 처음 찾으면 열리는 곡(BandSongUnlocks). BandScoreBook의 나머지 조각.
// 붙이는 곳: 없음 (엔진 없는 작곡 데이터). BandScoreBook.Get이 부르고, 미리듣기 도구("bandscore:<id>")가 WAV로 뽑는다.
// 왜: 사용자 결정 — 궁합 발견 = 새 곡 열림, 완성곡은 많이 필요. 곡마다 그 궁합의 성격을 소리로 들려준다
//     (그루브 = 리듬·베이스가 주인공, 풀 편성 = 다섯 파트가 다 바쁜 행진, 고향 = 민요, 한목소리 = 돌림노래, 금빛 독주 = 화려한 솔로).
// 음은 모두 C장조/가단조 음계 안(무대 곡 표 BandSong이 장음계 도수로 적기 때문). 화음에 딸림음(E)만 쓴다.
using System.Collections.Generic;
using BrambleSong.Logic.Sound;

namespace BrambleSong.Logic
{
    public static partial class BandScoreBook
    {
        /// <summary>
        /// "장터 그루브" (D 도리아, 104 BPM, 40마디 ≈ 95초). 리듬과 베이스가 이끄는 펑크 장단.
        /// 짜임: 도입 4(북·베이스만) → 가 8 → 나 8(패드가 깔리고 가락이 높게) → 가' 8 → 숨 4 → 절정 8.
        /// 베이스는 16분 엇박 줄, 전자 피아노는 2박 뒤·4박 뒤 반 박에 짧게 찍는다.
        /// </summary>
        public static BandScore MarketGroove()
        {
            var sc = new BandScore { Id = "market_groove", TitleKo = "장터 그루브", Song = new Song { Key = "band_market_groove", Bpm = 104, Loop = false, RoomSize = 0.3f, TargetRmsDb = -17f } };
            const int Intro = 0, A1 = 16, B = 48, A2 = 80, End = 112;
            sc.Song.LengthBeats = End + 4;

            string aCh = "Dm7:4 G7:4 Dm7:4 G7:4 Fmaj7:4 Em7:4 Dm7:4 G7:4";
            var chords = sc.Chords;
            chords.AddRange(Notation.Progression("Dm7:4 G7:4 Dm7:4 G7:4", Intro));
            chords.AddRange(Notation.Progression(aCh, A1));
            chords.AddRange(Notation.Progression("Fmaj7:4 G7:4 Em7:4 Am7:4 Fmaj7:4 G7:4 Em7:4 G7:4", B));
            chords.AddRange(Notation.Progression(aCh, A2));

            // ---- 주선율: 리드(색소폰처럼 굵게), 짧게 끊어 부른다 ----
            var mel = sc.Add(BandPart.Melody, Voice.Reed, 0.56f, 0.05f, 0.22f);
            string aMel = "r:.5 D5:.5 F5:.5 G5:.5 A5:1 r:1 | C6:.5 A5:.5 G5:1 F5:.5 G5:1.5 | r:.5 D5:.5 F5:.5 G5:.5 A5:.5 C6:.5 D6:1 | C6:.5 A5:.5 G5:.5 F5:.5 D5:2 | "
                        + "E5:1 F5:.5 A5:1 C6:1.5 | B5:1 G5:.5 E5:1 D5:1.5 | F5:.5 A5:.5 C6:.5 A5:.5 D6:1 C6:1 | ";
            Notation.Melody(mel, A1, aMel + "B5:.5 G5:.5 F5:.5 D5:.5 r:2", 0.8f);
            Notation.Melody(mel, B, "A5:2 C6:1 E6:1 | D6:1.5 B5:.5 G5:2 | G5:1 B5:1 D6:1 E6:1 | C6:3 r:1 | "
                                  + "A5:.5 C6:.5 F6:1 E6:1 C6:1 | D6:1 B5:.5 G5:.5 F5:2 | E5:.5 G5:.5 B5:.5 D6:.5 E6:2 | D6:1 B5:1 G5:1 F5:1", 0.82f);
            Notation.Melody(mel, A2, aMel + "D5:3 r:1", 0.82f);
            mel.Add(End, 1.5, 74, 0.7f);

            // ---- 반짝이: 마림바 — 가락이 쉬는 두 박에 대답, 나에서는 마디 끝 굴림 ----
            var spark = sc.Add(BandPart.Sparkle, Voice.Marimba, 0.4f, 0.35f, 0.2f);
            foreach (int a in new[] { A1, A2 })
            {
                Notation.Melody(spark, a + 2, "D6:.25 C6:.25 A5:.5", 0.5f);
                Notation.Melody(spark, a + 14, "A5:.5 G5:.25 F5:.25 D5:1", 0.5f);
                if (a == A1) Notation.Melody(spark, a + 30, "D6:.25 C6:.25 A5:.25 G5:.25 F5:.5 D5:.5", 0.5f);
            }
            for (int k = 1; k < 8; k += 2) Notation.Melody(spark, B + k * 4 + 3, "G5:.25 A5:.25 C6:.5", 0.42f);
            Notation.Melody(spark, End, "D6:.5 A5:.5 D5:1", 0.5f);

            // ---- 화음: 전자 피아노 짧게 찍기(2박 뒤·4박 뒤 반 박) + 나에서 패드 ----
            var keys = sc.Add(BandPart.Harmony, Voice.EPiano, 0.3f, -0.25f, 0.2f);
            var pad = sc.Add(BandPart.Harmony, Voice.Pad, 0.16f, -0.2f, 0.35f);
            foreach (var c in chords)
            {
                var v = c.Voicing(55);
                if (c.Beat >= Intro + 8)
                    for (double b = c.Beat + 1.5; b < c.Beat + c.Length; b += 2)
                        foreach (var m in v) keys.Add(b, 0.28, m, 0.5f);
                if (c.Beat >= B && c.Beat < A2)
                    foreach (var m in v) pad.Add(c.Beat, c.Length - 0.05, m + 12, 0.42f);
            }
            foreach (var m in new[] { 50, 57, 60, 65, 69 }) keys.Add(End, 1.5, m, 0.5f);

            // ---- 베이스: 16분 엇박 줄(뿌리 · 옥타브 · 5음 · 7음), 마디마다 같은 꼴이라 몸이 기억한다 ----
            var bass = sc.Add(BandPart.Bass, Voice.Bass, 0.74f, 0f, 0.08f);
            foreach (var c in chords)
            {
                int root = c.RootNear(38);
                int seventh = c.Intervals.Length > 3 ? c.Intervals[3] : 12;
                for (double b0 = c.Beat; b0 < c.Beat + c.Length - 1e-6; b0 += 4)
                {
                    bass.Add(b0, 0.4, root, 0.85f);
                    bass.Add(b0 + 0.75, 0.2, root + 12, 0.55f);
                    bass.Add(b0 + 1.5, 0.3, root, 0.62f);
                    bass.Add(b0 + 2.5, 0.4, root + 7, 0.7f);
                    bass.Add(b0 + 3, 0.3, root + seventh, 0.58f);
                    bass.Add(b0 + 3.5, 0.3, root + 7, 0.55f);
                }
            }
            bass.Add(End, 1.5, 38, 0.85f);

            // ---- 리듬: 킥 1·2박 뒤 반·3박 뒤 반, 테두리 2·4박, 째깍 16분(강약), 손북 4박 뒤 장식 ----
            var kick = sc.Add(BandPart.Rhythm, Voice.Kick, 0.8f, 0f, 0.05f);
            var rim = sc.Add(BandPart.Rhythm, Voice.Rim, 0.45f, 0.15f, 0.12f);
            var tick = sc.Add(BandPart.Rhythm, Voice.Tick, 0.24f, 0.35f, 0.1f);
            var hand = sc.Add(BandPart.Rhythm, Voice.HandDrum, 0.4f, -0.2f, 0.12f);
            for (int bar = 0; bar < End / 4; bar++)
            {
                double b0 = bar * 4;
                for (int k = 0; k < 16; k++) tick.Add(b0 + k * 0.25, 0.1, 84, k % 4 == 2 ? 0.55f : k % 2 == 0 ? 0.38f : 0.2f);
                kick.Add(b0, 0.5, 36, 0.9f);
                kick.Add(b0 + 1.5, 0.4, 36, 0.6f);
                kick.Add(b0 + 2.5, 0.4, 36, 0.72f);
                rim.Add(b0 + 1, 0.3, 60, 0.75f);
                rim.Add(b0 + 3, 0.3, 60, 0.78f);
                if (bar % 2 == 1) Notation.Melody(hand, b0 + 3.5, "D3:.25 A2:.25", 0.6f);
            }
            kick.Add(End, 1, 36, 0.95f);
            // ---- 숨 4 + 절정 8: 새 가락으로 한 번 더 크게(마을 축제만큼 길게, 사용자 12-22) ----
            AddClimax(sc, End, "Am7:4 Em7:4 Fmaj7:4 G7:4", "C6:1 A5:.5 G5:.5 E5:2 | B5:1 G5:.5 D5:.5 E5:2 | F5:.5 A5:.5 C6:1 A5:2 | B5:.5 D6:.5 F6:1 D6:1 r:1",
                "Fmaj7:4 G7:4 Em7:4 Am7:4 Fmaj7:4 G7:4 Dm7:4 Dm7:4",
                "C6:.5 r:.5 C6:.5 A5:.5 C6:.5 E6:.5 F6:1 | D6:.5 r:.5 D6:.5 B5:.5 D6:.5 F6:.5 G6:1 | E6:.5 r:.5 E6:.5 D6:.5 B5:.5 D6:.5 E6:1 | C6:.5 E6:.5 A6:1 G6:.5 E6:.5 C6:1 | "
                + "C6:.5 r:.5 C6:.5 A5:.5 C6:.5 E6:.5 F6:1 | D6:.5 r:.5 D6:.5 F6:.5 G6:.5 F6:.5 D6:1 | F6:1 D6:.5 C6:.5 A5:.5 C6:.5 D6:1 | D6:3 r:1", true);
            return sc;
        }

        /// <summary>
        /// "언덕 위 행진" (C장조, 116 BPM, 44마디 ≈ 93초). 다섯 파트가 모두 바쁜 씩씩한 행진.
        /// 짜임: 도입 4(마림바 나팔 신호) → 가 8 → 나 8(현악이 넓게) → 가' 8(종이 대선율) → 숨 4 → 절정 8 → 마무리 4.
        /// 쿵(1·3박) 짝(2·4박) 행진 장단, 악구 끝은 작은북 굴림.
        /// </summary>
        public static BandScore HillMarch()
        {
            var sc = new BandScore { Id = "hill_march", TitleKo = "언덕 위 행진", Song = new Song { Key = "band_hill_march", Bpm = 116, Loop = false, RoomSize = 0.45f, TargetRmsDb = -17f } };
            const int Intro = 0, A1 = 16, B = 48, A2 = 80, Outro = 112, End = 128;
            sc.Song.LengthBeats = End + 4;

            var chords = sc.Chords;
            chords.AddRange(Notation.Progression("C:4 F:4 G:4 G7:4", Intro));
            chords.AddRange(Notation.Progression("C:4 G:4 Am:4 F:4 C:4 F:2 G:2 C:4 G:4", A1));
            chords.AddRange(Notation.Progression("F:4 C:4 G:4 Am:4 F:4 C:4 Dm:4 G:4", B));
            chords.AddRange(Notation.Progression("C:4 G:4 Am:4 F:4 C:4 F:2 G:2 C:4 C:4", A2));
            chords.AddRange(Notation.Progression("F:4 G:4 G7:4 C:4", Outro));

            // ---- 주선율: 피리(점음표로 씩씩하게) ----
            var mel = sc.Add(BandPart.Melody, Voice.Flute, 0.58f, 0.05f, 0.3f);
            string aMel = "C5:1.5 D5:.5 E5:1 G5:1 | G5:1.5 F5:.5 E5:1 D5:1 | C5:1 E5:1 A5:1.5 G5:.5 | F5:2 A5:2 | "
                        + "G5:1.5 E5:.5 C6:1 G5:1 | A5:1 F5:1 D5:1 B4:1 | C5:1 E5:1 G5:1 C6:1 | ";
            Notation.Melody(mel, A1, aMel + "B5:3 r:1", 0.8f);
            Notation.Melody(mel, B, "A5:2 C6:2 | G5:1.5 E5:.5 C5:2 | D5:1 G5:1 B5:1 D6:1 | C6:3 r:1 | "
                                  + "A5:1.5 C6:.5 F6:1 E6:1 | E6:1.5 D6:.5 C6:2 | D6:1 F6:1 E6:1 D6:1 | B5:2 G5:1 r:1", 0.84f);
            Notation.Melody(mel, A2, aMel + "C6:3 r:1", 0.84f);
            Notation.Melody(mel, Outro, "A5:1 C6:1 F6:2 | G5:1 B5:1 D6:2 | F6:2 D6:1 B5:1 | C6:3 r:1", 0.82f);
            mel.Add(End, 2, 84, 0.72f);

            // ---- 반짝이: 마림바 나팔 신호(도입) + 가'에서 종 대선율(긴 음, 화음 3음) ----
            var spark = sc.Add(BandPart.Sparkle, Voice.Marimba, 0.42f, 0.35f, 0.25f);
            Notation.Melody(spark, Intro, "G5:.5 G5:.5 C6:1 E6:1 G5:1 | F5:1 A5:1 C6:2 | D6:.5 D6:.5 D6:1 B5:1 G5:1 | D6:3 r:1", 0.62f);
            var bell = sc.Add(BandPart.Sparkle, Voice.Bell, 0.2f, 0.4f, 0.4f);
            for (int k = 0; k < 8; k++)
            {
                var c = ChordAt(chords, A2 + k * 4);
                bell.Add(A2 + k * 4, 3.6, c.RootNear(76) + c.Intervals[1], 0.4f);
            }
            Notation.Melody(spark, Outro + 12, "C6:.5 G5:.5 E5:.5 G5:.5 C6:2", 0.55f);

            // ---- 화음: 현악 깔림(가부터) + 뜯는 현이 2·4박 "짝" ----
            var strings = sc.Add(BandPart.Harmony, Voice.Strings, 0.18f, -0.2f, 0.4f);
            var pluck = sc.Add(BandPart.Harmony, Voice.Pluck, 0.28f, -0.3f, 0.2f);
            foreach (var c in chords)
            {
                var v = c.Voicing(55);
                if (c.Beat >= A1) foreach (var m in v) strings.Add(c.Beat, c.Length - 0.05, m + (c.Beat >= B && c.Beat < A2 ? 12 : 0), 0.42f);
                if (c.Beat >= Intro + 8)
                    for (double b = c.Beat + 1; b < c.Beat + c.Length; b += 2)
                        foreach (var m in v) pluck.Add(b, 0.35, m, 0.48f);
            }
            foreach (var m in new[] { 48, 55, 60, 64, 67 }) strings.Add(End, 2, m, 0.5f);

            // ---- 베이스: 행진 "쿵" — 1박 뿌리, 3박 5음, 마디 끝 4박에 다음 뿌리로 걸어감 ----
            var bass = sc.Add(BandPart.Bass, Voice.Bass, 0.68f, 0f, 0.1f);
            foreach (var c in chords)
            {
                int root = c.RootNear(36);
                if (c.Length < 4) { bass.Add(c.Beat, 1.8, root, 0.72f); continue; }
                bass.Add(c.Beat, 0.9, root, 0.78f);
                bass.Add(c.Beat + 2, 0.9, root + 7 > 47 ? root - 5 : root + 7, 0.62f);
                if (c.Beat >= A1)
                {
                    var next = ChordAt(chords, c.Beat + c.Length);
                    int t = next.RootNear(36);
                    bass.Add(c.Beat + 3, 0.9, WalkTo(root, t), 0.5f); // 흰 건반으로만 걷는다(반음 떨어진 검은 건반이 끼어 어긋나 들리던 것 고침)
                }
            }
            bass.Add(End, 2, 36, 0.8f);

            // ---- 리듬: 킥 1·3박, 테 북(작은북 대신) 2·4박, 째깍 8분, 악구 끝 굴림 ----
            var kick = sc.Add(BandPart.Rhythm, Voice.Kick, 0.75f, 0f, 0.06f);
            var snare = sc.Add(BandPart.Rhythm, Voice.FrameDrum, 0.5f, 0.1f, 0.18f);
            var tick = sc.Add(BandPart.Rhythm, Voice.Tick, 0.22f, 0.3f, 0.12f);
            for (int bar = 0; bar < End / 4; bar++)
            {
                double b0 = bar * 4;
                bool phraseEnd = b0 + 4 == A1 || b0 + 4 == B || b0 + 4 == A2 || b0 + 4 == Outro;
                kick.Add(b0, 0.5, 36, 0.85f);
                kick.Add(b0 + 2, 0.5, 36, 0.7f);
                for (int k = 0; k < 8; k++) tick.Add(b0 + k * 0.5, 0.12, 84, k % 2 == 0 ? 0.42f : 0.26f);
                if (phraseEnd)
                {
                    snare.Add(b0 + 1, 0.3, 57, 0.7f);
                    for (int k = 0; k < 8; k++) snare.Add(b0 + 2 + k * 0.25, 0.15, 57, 0.4f + k * 0.05f);
                }
                else
                {
                    snare.Add(b0 + 1, 0.3, 57, 0.72f);
                    snare.Add(b0 + 3, 0.3, 57, 0.75f);
                    snare.Add(b0 + 3.5, 0.2, 57, 0.35f); // 행진 꾸밈("짝-짜")
                }
            }
            kick.Add(End, 1, 36, 0.95f);
            snare.Add(End, 1, 57, 0.8f);
            // ---- 숨 4 + 절정 8: 새 가락으로 한 번 더 크게(마을 축제만큼 길게, 사용자 12-22) ----
            AddClimax(sc, Outro, "Am:4 F:4 C:4 G:4", "A5:2 E5:2 | F5:2 A5:2 | G5:2 C6:2 | D6:2 B5:1 r:1",
                "F:4 G:4 C:4 Am:4 F:4 G:4 C:4 C:4",
                "F6:1.5 E6:.5 C6:1 A5:1 | G6:1.5 F6:.5 D6:1 B5:1 | E6:1 G6:1 E6:1 C6:1 | A5:1.5 B5:.5 C6:2 | "
                + "F6:1.5 E6:.5 C6:1 F6:1 | G6:1.5 F6:.5 D6:1 G6:1 | E6:1 D6:1 C6:1 G5:1 | C6:3 r:1", true);
            return sc;
        }

        /// <summary>
        /// "고향 들판" (C장조 5음 음계 가락, 92 BPM, 28마디 ≈ 73초). 같은 들에서 자란 라비들이 부르는 민요.
        /// 짜임: 도입 4(칼림바가 가락을 미리) → 가 8 → 나 8(가단조 쪽으로, 허밍이 깔림) → 가' 8.
        /// 손북 "덩 · 따덩 · 따" 장단, 하프가 8분음표로 오르내린다.
        /// </summary>
        public static BandScore HomeFields()
        {
            var sc = new BandScore { Id = "home_fields", TitleKo = "고향 들판", Song = new Song { Key = "band_home_fields", Bpm = 92, Loop = false, RoomSize = 0.5f, TargetRmsDb = -18f } };
            const int Intro = 0, A1 = 16, B = 48, A2 = 80, End = 112;
            sc.Song.LengthBeats = End + 4;

            string aCh = "C:4 F:4 C:4 G:4 Am:4 F:4 C:2 G:2 C:4";
            var chords = sc.Chords;
            chords.AddRange(Notation.Progression("C:4 F:4 C:4 G:4", Intro));
            chords.AddRange(Notation.Progression(aCh, A1));
            chords.AddRange(Notation.Progression("Am:4 Em:4 F:4 C:4 Am:4 Em:4 F:4 G:4", B));
            chords.AddRange(Notation.Progression(aCh, A2));

            // ---- 주선율: 리드(들판 피리처럼), 5음 음계(도레미솔라) ----
            var mel = sc.Add(BandPart.Melody, Voice.Reed, 0.54f, 0.05f, 0.35f);
            string aMel = "E5:1.5 D5:.5 C5:1 D5:1 | E5:1 G5:1 A5:2 | G5:1.5 E5:.5 D5:1 C5:1 | D5:3 r:1 | "
                        + "E5:1.5 G5:.5 A5:1 C6:1 | A5:1 G5:1 E5:2 | D5:1 E5:1 G5:1 D5:1 | ";
            Notation.Melody(mel, A1, aMel + "C5:3 r:1", 0.78f);
            Notation.Melody(mel, B, "A5:1.5 C6:.5 D6:1 C6:1 | B5:1 G5:1 E5:2 | A5:1 C6:1 A5:1 G5:1 | E5:3 r:1 | "
                                  + "A5:1.5 C6:.5 E6:1 D6:1 | C6:1 B5:1 G5:2 | A5:1 G5:1 E5:1 D5:1 | D5:2 G5:2", 0.8f);
            Notation.Melody(mel, A2, aMel + "C5:4", 0.8f);
            mel.Add(End, 3, 72, 0.6f);

            // ---- 반짝이: 칼림바 — 도입에서 가락 첫 줄을 미리, 가락이 쉬는 박에 메아리 ----
            var spark = sc.Add(BandPart.Sparkle, Voice.Kalimba, 0.4f, 0.4f, 0.4f);
            Notation.Melody(spark, Intro, "E6:1.5 D6:.5 C6:1 D6:1 | E6:1 G6:1 A6:2 | G6:1.5 E6:.5 D6:1 C6:1 | D6:3 r:1", 0.5f);
            foreach (int a in new[] { A1, A2 })
            {
                Notation.Melody(spark, a + 15, "G5:.5 A5:.5", 0.45f);
                Notation.Melody(spark, a + 31 - (a == A2 ? 32 : 0), "E6:.5 D6:.5", 0.42f);
            }
            Notation.Melody(spark, B + 15, "E6:.5 G6:.5", 0.4f);
            Notation.Melody(spark, B + 31, "G5:.5 B5:.5", 0.4f);
            Notation.Melody(spark, End, "C6:.5 E6:.5 G6:1 C7:1.5", 0.4f);

            // ---- 화음: 민속 하프 8분 오르내림 + 나에서 허밍 ----
            var harp = sc.Add(BandPart.Harmony, Voice.FolkHarp, 0.32f, -0.25f, 0.45f);
            var hum = sc.Add(BandPart.Harmony, Voice.Hum, 0.14f, -0.15f, 0.45f);
            foreach (var c in chords)
            {
                if (c.Beat >= Intro + 8) Arpeggio(harp, c, 48, 0.42f);
                else foreach (var m in c.Voicing(55)) harp.Add(c.Beat, c.Length - 0.1, m, 0.4f);
                if (c.Beat >= B && c.Beat < A2) foreach (var m in c.Voicing(55)) hum.Add(c.Beat, c.Length - 0.05, m, 0.45f);
            }
            foreach (var m in new[] { 48, 55, 60, 64, 67 }) harp.Add(End, 3, m, 0.42f);

            // ---- 베이스: 1박 뿌리 길게, 3박 5음 ----
            var bass = sc.Add(BandPart.Bass, Voice.Bass, 0.62f, 0f, 0.12f);
            foreach (var c in chords)
            {
                int root = c.RootNear(36);
                if (c.Length < 4 || c.Beat < A1) { bass.Add(c.Beat, c.Length - 0.1, root, 0.62f); continue; }
                bass.Add(c.Beat, 1.8, root, 0.68f);
                bass.Add(c.Beat + 2, 1.8, root + 7 > 47 ? root - 5 : root + 7, 0.55f);
            }
            bass.Add(End, 3, 36, 0.65f);

            // ---- 리듬: 손북 "덩(1) · 따(2박 뒤 반) 덩(3) 따(4) 따(4박 뒤 반)", 셰이커 뒷박 ----
            var hand = sc.Add(BandPart.Rhythm, Voice.HandDrum, 0.55f, -0.1f, 0.2f);
            var shaker = sc.Add(BandPart.Rhythm, Voice.Shaker, 0.2f, 0.35f, 0.15f);
            for (int bar = 2; bar < End / 4; bar++)
            {
                double b0 = bar * 4;
                hand.Add(b0, 0.4, 45, 0.75f);
                hand.Add(b0 + 1.5, 0.25, 50, 0.45f);
                hand.Add(b0 + 2, 0.4, 45, 0.62f);
                hand.Add(b0 + 3, 0.25, 50, 0.5f);
                hand.Add(b0 + 3.5, 0.25, 50, 0.4f);
                if (b0 >= A1) for (int k = 1; k < 8; k += 2) shaker.Add(b0 + k * 0.5, 0.2, 72, 0.45f);
            }
            hand.Add(End, 1, 45, 0.7f);
            return sc;
        }

        /// <summary>
        /// "돌림노래" (C장조, 100 BPM, 40마디 ≈ 98초). 같은 가락을 둘째 목소리가 넉 마디 늦게 따라 부르는 돌림노래.
        /// 화음은 넉 마디마다 같은 길(C G Am Em F C F G)이라 어느 줄이 겹쳐도 어울린다.
        /// 짜임: 도입 4(하프) → 가 8(첫 목소리 가락 1·2) → 나 8(첫 목소리 3·4, 둘째 목소리가 1·2) → 다 8(첫 목소리 1·2를 다시, 둘째가 3·4) → 숨 4 → 절정 8.
        /// </summary>
        public static BandScore RoundSong()
        {
            var sc = new BandScore { Id = "round_song", TitleKo = "돌림노래", Song = new Song { Key = "band_round_song", Bpm = 100, Loop = false, RoomSize = 0.55f, TargetRmsDb = -18f } };
            const int Intro = 0, A = 16, B = 48, C = 80, End = 112;
            sc.Song.LengthBeats = End + 4;

            const string loop = "C:2 G:2 Am:2 Em:2 F:2 C:2 F:2 G:2 ";
            var chords = sc.Chords;
            chords.AddRange(Notation.Progression(loop + loop + loop + loop + loop + loop + loop, Intro));

            // 가락 넷(넉 마디씩). 같은 화음 길 위에 있어서 서로 겹쳐 불러도 맞는다.
            const string T1 = "G5:1.5 E5:.5 D5:1 G5:1 | C5:1 E5:1 G5:1 B4:1 | A4:1.5 C5:.5 F5:1 E5:1 | D5:1 C5:1 D5:2 | ";
            const string T2 = "E5:1 G5:1 B5:1 G5:1 | A5:1.5 G5:.5 E5:1 B4:1 | C5:1 F5:1 G5:1 E5:1 | D5:3 r:1 | ";
            const string T3 = "C6:.5 B5:.5 C6:.5 G5:.5 B5:1 D6:1 | C6:.5 B5:.5 A5:.5 E5:.5 G5:1 B5:1 | A5:.5 G5:.5 F5:.5 A5:.5 G5:1 C6:1 | A5:1 B5:1 D6:2 | ";
            const string T4 = "E6:1 D6:.5 C6:.5 D6:1 B5:1 | C6:1 A5:.5 B5:.5 B5:1 G5:1 | A5:1 C6:1 C6:.5 B5:.5 G5:1 | A5:1 B5:1 D6:2 | ";

            // ---- 주선율: 피리(첫 목소리) ----
            var mel = sc.Add(BandPart.Melody, Voice.Flute, 0.56f, -0.1f, 0.35f);
            Notation.Melody(mel, A, T1 + T2, 0.78f);
            Notation.Melody(mel, B, T3 + T4, 0.8f);
            Notation.Melody(mel, C, T1 + T2, 0.8f);
            mel.Add(End, 3, 72, 0.65f);

            // ---- 반짝이: 오카리나(둘째 목소리) — 같은 가락을 넉 마디 늦게, 한 옥타브 아래 쪽 부드러운 소리 ----
            var echo = sc.Add(BandPart.Sparkle, Voice.Ocarina, 0.46f, 0.3f, 0.45f);
            Notation.Melody(echo, B, T1 + T2, 0.62f);
            Notation.Melody(echo, C, T3 + T4, 0.64f);
            echo.Add(End, 3, 76, 0.5f);

            // ---- 화음: 하프가 2박마다 화음을 8분으로 짚고, 다에서 현악이 넓게 ----
            var harp = sc.Add(BandPart.Harmony, Voice.Harp, 0.3f, -0.25f, 0.45f);
            var strings = sc.Add(BandPart.Harmony, Voice.Strings, 0.15f, -0.15f, 0.45f);
            int[] up = { 0, 7, 12, 16 };
            foreach (var ch in chords)
            {
                if (ch.Beat >= End) break;
                int r0 = ch.RootNear(48);
                int third = ch.Intervals[1];
                for (int i = 0; i < 4; i++) harp.Add(ch.Beat + i * 0.5, 0.9, r0 + (i == 3 ? 12 + third : up[i]), i == 0 ? 0.45f : 0.36f);
                if (ch.Beat >= C) foreach (var m in ch.Voicing(55)) strings.Add(ch.Beat, ch.Length - 0.05, m, 0.4f);
            }
            foreach (var m in new[] { 48, 55, 60, 64, 67 }) harp.Add(End, 3, m, 0.42f);

            // ---- 베이스: 2박마다 뿌리, 넉 마디 끝에 걸어 올라감 ----
            var bass = sc.Add(BandPart.Bass, Voice.Bass, 0.6f, 0f, 0.12f);
            foreach (var ch in chords)
            {
                if (ch.Beat >= End || ch.Beat < Intro + 8) continue;
                int root = ch.RootNear(36);
                bool loopEnd = (int)(ch.Beat + 2) % 16 == 0;
                if (loopEnd) { bass.Add(ch.Beat, 0.45, root, 0.62f); bass.Add(ch.Beat + 0.5, 0.45, root + 2, 0.5f); bass.Add(ch.Beat + 1, 0.45, root + 4, 0.52f); bass.Add(ch.Beat + 1.5, 0.45, root + 5, 0.55f); }
                else bass.Add(ch.Beat, 1.8, root, 0.62f);
            }
            bass.Add(End, 3, 36, 0.65f);

            // ---- 리듬: 부드럽게 — 킥 1박, 째깍 8분, 셰이커 뒷박. 다에서 테두리 2·4박이 더해진다 ----
            var kick = sc.Add(BandPart.Rhythm, Voice.Kick, 0.6f, 0f, 0.06f);
            var tick = sc.Add(BandPart.Rhythm, Voice.Tick, 0.2f, 0.3f, 0.12f);
            var shaker = sc.Add(BandPart.Rhythm, Voice.Shaker, 0.18f, 0.4f, 0.15f);
            var rim = sc.Add(BandPart.Rhythm, Voice.Rim, 0.36f, 0.15f, 0.15f);
            for (int bar = 4; bar < End / 4; bar++)
            {
                double b0 = bar * 4;
                kick.Add(b0, 0.5, 36, 0.75f);
                kick.Add(b0 + 2, 0.5, 36, 0.5f);
                for (int k = 0; k < 8; k++) tick.Add(b0 + k * 0.5, 0.12, 84, k % 2 == 0 ? 0.38f : 0.24f);
                if (b0 >= B) for (int k = 1; k < 8; k += 2) shaker.Add(b0 + k * 0.5, 0.2, 72, 0.42f);
                if (b0 >= C) { rim.Add(b0 + 1, 0.3, 60, 0.65f); rim.Add(b0 + 3, 0.3, 60, 0.68f); }
            }
            kick.Add(End, 1, 36, 0.8f);
            // ---- 숨 4 + 절정 8: 새 가락으로 한 번 더 크게(마을 축제만큼 길게, 사용자 12-22) ----
            AddClimax(sc, End, "C:2 G:2 Am:2 Em:2 F:2 C:2 F:2 G:2", "G5:2 D5:2 | E5:2 B4:2 | F5:2 E5:2 | A5:2 B5:1 r:1",
                "C:2 G:2 Am:2 Em:2 F:2 C:2 F:2 G:2 C:2 G:2 Am:2 Em:2 F:2 C:2 F:2 G:2",
                "E6:1 C6:1 D6:1 G6:1 | E6:1 C6:1 B5:1 E6:1 | F6:1 C6:1 E6:1 G6:1 | F6:1 A5:1 D6:2 | "
                + "E6:1 G5:.5 C6:.5 D6:1 B5:1 | C6:1 E6:1 E6:1 B5:1 | A5:1 C6:1 E6:1 C6:1 | F6:1 C6:1 D6:1 r:1", false);
            Notation.Melody(echo, End + ClimaxBreak, T1 + T2, 0.66f); // 절정에도 둘째 목소리가 처음 가락을 부른다(돌림노래답게)
            return sc;
        }

        /// <summary>
        /// "별빛 독주" (가단조, 120 BPM, 44마디 ≈ 90초). 금빛 라비가 주인공인 화려한 전자 솔로.
        /// 짜임: 도입 4(종 아르페지오) → 가 8 → 나 8(16분음표로 내달리는 솔로) → 가' 8 → 숨 4 → 절정 8 → 마무리 4.
        /// 킥 박마다, 손가락 2·4박, 베이스는 옥타브를 오가는 8분음표.
        /// </summary>
        public static BandScore StarSolo()
        {
            var sc = new BandScore { Id = "star_solo", TitleKo = "별빛 독주", Song = new Song { Key = "band_star_solo", Bpm = 120, Loop = false, RoomSize = 0.4f, TargetRmsDb = -17f } };
            const int Intro = 0, A1 = 16, B = 48, A2 = 80, Outro = 112, End = 128;
            sc.Song.LengthBeats = End + 4;

            string aCh = "Am:4 F:4 C:4 G:4 Am:4 F:4 Dm:2 E:2 Am:4";
            var chords = sc.Chords;
            chords.AddRange(Notation.Progression("Am:4 F:4 C:4 G:4", Intro));
            chords.AddRange(Notation.Progression(aCh, A1));
            chords.AddRange(Notation.Progression("F:4 G:4 Em:4 Am:4 Dm:4 G:4 Esus4:2 E:2 E:4", B));
            chords.AddRange(Notation.Progression(aCh, A2));
            chords.AddRange(Notation.Progression("F:4 G:4 E:4 Am:4", Outro));

            // ---- 주선율: 신시사이저 리드 ----
            var mel = sc.Add(BandPart.Melody, Voice.SynthLead, 0.5f, 0.05f, 0.25f);
            string aMel = "A4:.5 C5:.5 E5:1 A5:1 G5:1 | F5:.5 E5:.5 C5:1 A4:2 | E5:.5 G5:.5 C6:1 B5:1 G5:1 | D5:2 B4:1 r:1 | "
                        + "A4:.5 C5:.5 E5:1 A5:1 C6:1 | B5:.5 A5:.5 F5:1 C5:2 | D5:1 F5:1 E5:1 B4:1 | ";
            Notation.Melody(mel, A1, aMel + "A4:3 r:1", 0.78f);
            // 나: 16분음표로 오르내리는 솔로(높은 음은 A5까지 — 귀가 피로하지 않게).
            Notation.Melody(mel, B, "A4:.25 C5:.25 F5:.25 C5:.25 A4:.25 C5:.25 F5:.25 A5:.25 G5:1 F5:1 | "
                                  + "D5:.25 G5:.25 B5:.25 G5:.25 D5:.25 B4:.25 G4:.25 B4:.25 D5:2 | "
                                  + "E5:.5 D5:.5 B4:.5 G4:.5 E4:.5 G4:.5 B4:.5 D5:.5 | "
                                  + "C5:.25 B4:.25 A4:.25 E4:.25 A4:.5 C5:.5 E5:2 | "
                                  + "F5:.25 E5:.25 D5:.25 A4:.25 F4:.5 A4:.5 D5:1 F5:1 | "
                                  + "G5:.25 F5:.25 D5:.25 B4:.25 G4:.5 B4:.5 D5:1 G5:1 | "
                                  + "A5:1 E5:1 D5:.5 B4:.5 E5:1 | E5:3 r:1", 0.82f);
            Notation.Melody(mel, A2, aMel + "A4:3 r:1", 0.82f);
            Notation.Melody(mel, Outro, "A5:1 C6:1 F5:2 | G5:1 B5:1 D6:2 | B5:1.5 A5:.5 E5:2 | A5:3 r:1", 0.8f);
            mel.Add(End, 2, 69, 0.7f);

            // ---- 반짝이: 종 아르페지오(도입·가'), 나에서는 긴 음으로 솔로를 받친다 ----
            var spark = sc.Add(BandPart.Sparkle, Voice.Bell, 0.24f, 0.4f, 0.35f);
            foreach (var c in chords)
            {
                bool arps = c.Beat < A1 || (c.Beat >= A2 && c.Beat < Outro);
                if (arps)
                {
                    var v = c.Voicing(69);
                    int steps = (int)(c.Length * 2);
                    for (int i = 0; i < steps; i++) spark.Add(c.Beat + i * 0.5, 0.4, v[i % v.Length] + (i % 8 >= 4 ? 12 : 0), 0.34f);
                }
                else if (c.Beat >= B && c.Beat < A2) spark.Add(c.Beat, c.Length - 0.1, c.RootNear(76), 0.3f);
            }
            Notation.Melody(spark, End, "A5:.5 C6:.5 E6:.5 A6:1.5", 0.36f);

            // ---- 화음: 패드 깔림 + 전자 오르간 엇박(8분 뒷박) ----
            var pad = sc.Add(BandPart.Harmony, Voice.Pad, 0.2f, -0.2f, 0.35f);
            var organ = sc.Add(BandPart.Harmony, Voice.ElectricOrgan, 0.2f, -0.3f, 0.2f);
            foreach (var c in chords)
            {
                var v = c.Voicing(55);
                foreach (var m in v) pad.Add(c.Beat, c.Length - 0.05, m, 0.4f);
                if (c.Beat >= A1)
                    for (double b = c.Beat + 0.5; b < c.Beat + c.Length; b += 1)
                        foreach (var m in v) organ.Add(b, 0.25, m + 12, 0.38f);
            }
            foreach (var m in new[] { 45, 52, 57, 60, 64 }) pad.Add(End, 2, m, 0.5f);

            // ---- 베이스: 옥타브를 오가는 8분음표 ----
            var bass = sc.Add(BandPart.Bass, Voice.Bass, 0.7f, 0f, 0.08f);
            foreach (var c in chords)
            {
                int root = c.RootNear(33);
                if (c.Beat < Intro + 8) { bass.Add(c.Beat, c.Length - 0.1, root, 0.62f); continue; }
                int steps = (int)(c.Length * 2);
                for (int i = 0; i < steps; i++) bass.Add(c.Beat + i * 0.5, 0.4, root + (i % 2 == 1 ? 12 : 0), i % 2 == 0 ? 0.78f : 0.55f);
            }
            bass.Add(End, 2, 33, 0.8f);

            // ---- 리듬: 킥 박마다, 손가락 2·4박, 째깍 8분 뒷박 크게(열린 소리처럼), 셰이커 16분 ----
            var kick = sc.Add(BandPart.Rhythm, Voice.Kick, 0.8f, 0f, 0.05f);
            var snap = sc.Add(BandPart.Rhythm, Voice.Snap, 0.42f, 0.2f, 0.2f);
            var tick = sc.Add(BandPart.Rhythm, Voice.Tick, 0.26f, 0.35f, 0.12f);
            var shaker = sc.Add(BandPart.Rhythm, Voice.Shaker, 0.14f, -0.3f, 0.1f);
            for (int bar = 2; bar < End / 4; bar++)
            {
                double b0 = bar * 4;
                bool phraseEnd = b0 + 4 == A1 || b0 + 4 == B || b0 + 4 == A2 || b0 + 4 == Outro;
                for (int k = 0; k < 4; k++)
                {
                    if (!(phraseEnd && k == 3)) kick.Add(b0 + k, 0.45, 36, k == 0 ? 0.9f : 0.72f);
                    tick.Add(b0 + k + 0.5, 0.15, 84, 0.55f);
                }
                if (b0 >= A1)
                {
                    snap.Add(b0 + 1, 0.3, 60, 0.72f);
                    snap.Add(b0 + 3, 0.3, 60, 0.75f);
                    for (int k = 0; k < 16; k++) shaker.Add(b0 + k * 0.25, 0.1, 72, k % 2 == 0 ? 0.4f : 0.25f);
                }
                if (phraseEnd) Notation.Melody(snap, b0 + 3, "C4:.25 C4:.25 C4:.5", 0.6f);
            }
            kick.Add(End, 1, 36, 0.95f);
            // ---- 숨 4 + 절정 8: 새 가락으로 한 번 더 크게(마을 축제만큼 길게, 사용자 12-22) ----
            AddClimax(sc, Outro, "F:4 C:4 Dm:4 E:4", "A4:2 C5:2 | E5:2 G5:2 | F5:2 A5:2 | B5:2 E5:1 r:1",
                "F:4 C:4 G:4 Am:4 F:4 C:4 E:4 Am:4",
                "A5:.5 C6:.5 F5:.5 A5:.5 C6:1 D6:.5 C6:.5 | E6:1.5 C6:.5 G5:1 C6:1 | B5:.5 D6:.5 G5:.5 B5:.5 D6:1 E6:.5 D6:.5 | C6:1.5 B5:.5 A5:2 | "
                + "A5:.5 C6:.5 F6:1 E6:.5 C6:.5 A5:1 | G5:.5 C6:.5 E6:1 D6:.5 C6:.5 G5:1 | B5:.5 E6:.5 D6:.5 B5:.5 E5:1 B5:1 | A5:3 r:1", true);
            return sc;
        }
    }
}
