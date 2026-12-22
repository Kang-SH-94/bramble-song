// 역할: 하모니 밴드 완성곡 열째~열다섯째 — "곡 맞춤" 궁합 곡 하나 + 특별 궁합(정해진 라비 2종을 함께 세우면 열림) 테마곡 다섯.
// 붙이는 곳: 없음 (엔진 없는 작곡 데이터). BandScoreBook.Get이 부르고, 미리듣기 도구("bandscore:<id>")가 WAV로 뽑는다.
// 왜: 사용자 결정 — 궁합 발견 = 새 곡 열림, 라비 수집에 묶이는 곡도 목적이 된다, 완성곡은 많이 필요.
//     테마곡은 그 라비들의 이름·사는 곳·성격을 소리로 들려준다(반딧불 = 오르골 반짝임, 동굴 = 낮은 북과 물방울 종,
//     숨바꼭질 = 짧게 끊는 가락, 폭풍 = 빠른 16분 장단, 덤불노래새 = 게임 제목 곡처럼 모든 파트가 함께).
// 음은 모두 C장조/가단조 음계 안(무대 곡 표 BandSong이 장음계 도수로 적기 때문). 화음에 딸림음(E)만 쓴다.
// 가락 글은 마디마다 '|'로 나누고 마디 합은 늘 4박이다(BandScoreTests가 곡 길이를 확인).
using BrambleSong.Logic.Sound;

namespace BrambleSong.Logic
{
    public static partial class BandScoreBook
    {
        /// <summary>
        /// "첫 무대" (C장조, 100 BPM, 40마디 ≈ 98초). 곡 맞춤 궁합 곡 — 대부분 처음 여는 곡이라 가장 쉽고 밝게.
        /// 짜임: 도입 4(하프·셰이커) → 가 8 → 나 8(패드가 깔림) → 가' 8 → 숨 4 → 절정 8. 가락은 4분음표 위주, 쉼표에 칼림바가 대답한다.
        /// </summary>
        public static BandScore FirstStage()
        {
            var sc = new BandScore { Id = "first_stage", TitleKo = "첫 무대", Song = new Song { Key = "band_first_stage", Bpm = 100, Loop = false, RoomSize = 0.4f, TargetRmsDb = -17f } };
            const int Intro = 0, A1 = 16, B = 48, A2 = 80, End = 112;
            sc.Song.LengthBeats = End + 4;

            var chords = sc.Chords;
            chords.AddRange(Notation.Progression("C:4 F:4 C:4 G:4", Intro));
            chords.AddRange(Notation.Progression("C:4 Am:4 F:4 G:4 C:4 Am:4 F:2 G:2 C:4", A1));
            chords.AddRange(Notation.Progression("F:4 G:4 Em:4 Am:4 F:4 G:4 C:4 G:4", B));
            chords.AddRange(Notation.Progression("C:4 Am:4 F:4 G:4 C:4 Am:4 F:2 G:2 C:4", A2));

            // ---- 주선율: 오카리나, 4분음표 위주(처음 치는 사람도 따라 부를 수 있게) ----
            var mel = sc.Add(BandPart.Melody, Voice.Ocarina, 0.58f, 0.05f, 0.3f);
            string aMel = "E5:1 G5:1 C6:1.5 G5:.5 | A5:1 G5:1 E5:2 | F5:1 A5:1 C6:1 A5:1 | G5:3 r:1 | "
                        + "E5:1 G5:1 C6:1 E6:1 | D6:1.5 C6:.5 A5:2 | A5:1 C6:1 B5:1 D6:1 | ";
            Notation.Melody(mel, A1, aMel + "G5:3 r:1", 0.8f);
            Notation.Melody(mel, B, "A5:1.5 G5:.5 F5:1 A5:1 | B5:1.5 A5:.5 G5:1 D5:1 | E5:1 G5:1 B5:2 | A5:3 r:1 | "
                                  + "C6:1.5 A5:.5 F5:1 C6:1 | D6:1.5 C6:.5 B5:1 G5:1 | E6:2 D6:1 C6:1 | D6:3 r:1", 0.82f);
            Notation.Melody(mel, A2, aMel + "C6:3 r:1", 0.84f);
            mel.Add(End, 2, 84, 0.72f);

            // ---- 반짝이: 칼림바 — 가락이 쉬는 마지막 박에 짧게 대답 ----
            var spark = sc.Add(BandPart.Sparkle, Voice.Kalimba, 0.42f, 0.35f, 0.25f);
            foreach (int a in new[] { A1, A2 })
            {
                Notation.Melody(spark, a + 15, "B5:.5 D6:.5", 0.55f);
                Notation.Melody(spark, a + 27, "A5:.5 C6:.5", 0.5f);
            }
            Notation.Melody(spark, A1 + 31, "G5:.5 B5:.5", 0.5f);
            Notation.Melody(spark, B + 15, "C6:.5 E6:.5", 0.5f);
            Notation.Melody(spark, B + 31, "B5:.25 D6:.25 G6:.5", 0.5f);
            Notation.Melody(spark, End, "C6:.5 E6:.5 G6:1", 0.5f);

            // ---- 화음: 민속 하프 8분 오르내림(처음부터) + 나에서 패드 ----
            var harp = sc.Add(BandPart.Harmony, Voice.FolkHarp, 0.32f, -0.25f, 0.3f);
            var pad = sc.Add(BandPart.Harmony, Voice.Pad, 0.14f, -0.2f, 0.35f);
            foreach (var c in chords)
            {
                Arpeggio(harp, c, 48, 0.5f);
                if (c.Beat >= B && c.Beat < A2)
                    foreach (var m in c.Voicing(60)) pad.Add(c.Beat, c.Length - 0.05, m, 0.4f);
            }
            foreach (var m in new[] { 48, 55, 60, 64, 67 }) harp.Add(End, 2, m, 0.55f);

            // ---- 베이스: 1박 뿌리, 3박 5음, 4박 뒤 반 박에 다음 뿌리로 건너가는 음 ----
            var bass = sc.Add(BandPart.Bass, Voice.Bass, 0.7f, 0f, 0.1f);
            foreach (var c in chords)
            {
                int root = c.RootNear(36);
                for (double b0 = c.Beat; b0 < c.Beat + c.Length - 1e-6; b0 += 4)
                {
                    bass.Add(b0, 1.6, root, 0.82f);
                    if (c.Length >= 4)
                    {
                        bass.Add(b0 + 2, 1.2, root + 7, 0.66f);
                        bass.Add(b0 + 3.5, 0.4, root + 12, 0.5f);
                    }
                }
            }
            bass.Add(End, 2, 36, 0.85f);

            // ---- 리듬: 도입은 셰이커만, 가부터 킥 1·3박 + 테두리 2·4박, 나에서 킥 3박 앞 반 박 더 ----
            var kick = sc.Add(BandPart.Rhythm, Voice.Kick, 0.76f, 0f, 0.05f);
            var rim = sc.Add(BandPart.Rhythm, Voice.Rim, 0.42f, 0.15f, 0.12f);
            var shaker = sc.Add(BandPart.Rhythm, Voice.Shaker, 0.3f, 0.35f, 0.1f);
            for (int bar = 0; bar < End / 4; bar++)
            {
                double b0 = bar * 4;
                for (int k = 0; k < 8; k++) shaker.Add(b0 + k * 0.5, 0.2, 80, k % 2 == 1 ? 0.55f : 0.32f);
                if (b0 < A1) continue;
                kick.Add(b0, 0.5, 36, 0.88f);
                kick.Add(b0 + 2, 0.5, 36, 0.72f);
                if (b0 >= B && b0 < A2) kick.Add(b0 + 1.5, 0.4, 36, 0.5f);
                rim.Add(b0 + 1, 0.3, 60, 0.7f);
                rim.Add(b0 + 3, 0.3, 60, 0.74f);
            }
            kick.Add(End, 1, 36, 0.9f);
            // ---- 숨 4 + 절정 8: 새 가락으로 한 번 더 크게(마을 축제만큼 길게, 사용자 12-22) ----
            AddClimax(sc, End, "Am:4 F:4 C:4 G:4", "A5:2 E5:2 | A5:2 F5:2 | G5:2 E5:2 | D5:2 G5:1 r:1",
                "F:4 G:4 Em:4 Am:4 F:4 G:4 C:4 C:4",
                "C6:1 A5:1 C6:1 F6:1 | D6:1 B5:1 D6:1 G6:1 | E6:1.5 D6:.5 B5:1 G5:1 | C6:1 B5:1 A5:2 | "
                + "C6:1 A5:1 C6:1 F6:1 | G6:1 D6:1 B5:1 D6:1 | E6:1 G6:1 E6:1 D6:1 | C6:3 r:1", true);
            return sc;
        }

        /// <summary>
        /// "반딧불 밤길" (가단조, 84 BPM, 28마디 ≈ 80초). 반딧불사슴 + 반딧불나방 테마.
        /// 짜임: 도입 4(오르골 혼자) → 가 8(피리가 숨 쉬듯) → 나 8(현악이 넓게) → 가' 8. 북은 테 북과 셰이커만 살짝.
        /// 오르골이 처음부터 끝까지 8분음표로 반짝이며 밤길의 불빛을 그린다.
        /// </summary>
        public static BandScore FireflyPath()
        {
            var sc = new BandScore { Id = "firefly_path", TitleKo = "반딧불 밤길", Song = new Song { Key = "band_firefly_path", Bpm = 84, Loop = false, RoomSize = 0.7f, TargetRmsDb = -18f } };
            const int Intro = 0, A1 = 16, B = 48, A2 = 80, End = 112;
            sc.Song.LengthBeats = End + 4;

            var chords = sc.Chords;
            chords.AddRange(Notation.Progression("Am:4 F:4 C:4 G:4", Intro));
            chords.AddRange(Notation.Progression("Am:4 F:4 C:4 G:4 Am:4 F:4 Dm:4 E:4", A1));
            chords.AddRange(Notation.Progression("F:4 G:4 Em:4 Am:4 Dm:4 G:4 C:4 E:4", B));
            chords.AddRange(Notation.Progression("Am:4 F:4 C:4 G:4 Am:4 F:4 Dm:2 E:2 Am:4", A2));

            // ---- 주선율: 피리, 길게 숨 쉬는 가락 ----
            var mel = sc.Add(BandPart.Melody, Voice.Flute, 0.56f, 0.05f, 0.4f);
            string aMel = "E5:2 A5:1 B5:1 | C6:3 A5:1 | G5:2 E5:1 G5:1 | D5:3 r:1 | E5:2 A5:1 C6:1 | C6:1.5 B5:.5 A5:2 | ";
            Notation.Melody(mel, A1, aMel + "F5:1 A5:1 D6:1 C6:1 | B5:3 r:1", 0.76f);
            Notation.Melody(mel, B, "A5:1 C6:1 F6:2 | D6:1 B5:1 G5:2 | B5:1.5 A5:.5 G5:1 E5:1 | A5:3 r:1 | "
                                  + "F5:1 A5:1 D6:1.5 C6:.5 | B5:1 D6:1 G6:2 | E6:2 D6:1 C6:1 | B5:2 E5:1 r:1", 0.8f);
            Notation.Melody(mel, A2, aMel + "F5:1 A5:1 B5:1 E5:1 | A5:3 r:1", 0.8f);
            mel.Add(End, 2.5, 69, 0.66f);

            // ---- 반짝이: 오르골 8분 오르내림(가에서는 여리게, 도입·나·가'은 또렷이) ----
            var box = sc.Add(BandPart.Sparkle, Voice.MusicBox, 0.34f, 0.4f, 0.45f);
            foreach (var c in chords)
                Arpeggio(box, c, 69, c.Beat >= A1 && c.Beat < B ? 0.32f : 0.46f);
            Notation.Melody(box, End, "A5:.5 C6:.5 E6:.5 A6:1.5", 0.45f);

            // ---- 화음: 패드가 내내 깔리고, 나·가'에서 현악이 한 옥타브 위로 ----
            var pad = sc.Add(BandPart.Harmony, Voice.Pad, 0.2f, -0.2f, 0.45f);
            var strings = sc.Add(BandPart.Harmony, Voice.Strings, 0.16f, -0.3f, 0.5f);
            foreach (var c in chords)
            {
                foreach (var m in c.Voicing(57)) pad.Add(c.Beat, c.Length - 0.05, m, 0.42f);
                if (c.Beat >= B) foreach (var m in c.Voicing(64)) strings.Add(c.Beat, c.Length - 0.05, m, 0.38f);
            }
            foreach (var m in new[] { 57, 60, 64, 69 }) pad.Add(End, 3, m, 0.42f);

            // ---- 베이스: 2분음표(뿌리 → 5음), 밤길 걸음처럼 느긋하게 ----
            var bass = sc.Add(BandPart.Bass, Voice.Bass, 0.62f, 0f, 0.12f);
            foreach (var c in chords)
            {
                if (c.Beat < A1) continue;
                int root = c.RootNear(33);
                for (double b0 = c.Beat; b0 < c.Beat + c.Length - 1e-6; b0 += 4)
                {
                    bass.Add(b0, 1.9, root, 0.76f);
                    if (c.Length >= 4) bass.Add(b0 + 2, 1.9, root + 7, 0.6f);
                }
            }
            bass.Add(End, 2.5, 33, 0.8f);

            // ---- 리듬: 테 북 1박·3박 뒤 반, 셰이커 8분(가부터), 나에서 테두리 3박 ----
            var frame = sc.Add(BandPart.Rhythm, Voice.FrameDrum, 0.5f, -0.1f, 0.2f);
            var shaker = sc.Add(BandPart.Rhythm, Voice.Shaker, 0.22f, 0.35f, 0.15f);
            var rim = sc.Add(BandPart.Rhythm, Voice.Rim, 0.3f, 0.2f, 0.2f);
            for (int bar = A1 / 4; bar < End / 4; bar++)
            {
                double b0 = bar * 4;
                frame.Add(b0, 0.6, 45, 0.7f);
                frame.Add(b0 + 2.5, 0.5, 45, 0.45f);
                for (int k = 0; k < 8; k++) shaker.Add(b0 + k * 0.5, 0.2, 80, k % 2 == 1 ? 0.45f : 0.25f);
                if (b0 >= B) rim.Add(b0 + 2, 0.3, 60, 0.55f);
            }
            frame.Add(End, 1, 45, 0.7f);
            return sc;
        }

        /// <summary>
        /// "동굴의 맹세" (가단조, 92 BPM, 32마디 ≈ 83초). 그림자늑대 + 꿀곰 테마 — 늑대는 곰이 곁에 있어야 마음을 연다.
        /// 짜임: 도입 4(낮은 북과 물방울 종) → 가 8(낮은 오카리나) → 나 8(현악이 받쳐 높아짐) → 가' 8(베이스가 8분으로 힘차게) → 마무리 4.
        /// </summary>
        public static BandScore CaveOath()
        {
            var sc = new BandScore { Id = "cave_oath", TitleKo = "동굴의 맹세", Song = new Song { Key = "band_cave_oath", Bpm = 92, Loop = false, RoomSize = 0.75f, TargetRmsDb = -17f } };
            const int Intro = 0, A1 = 16, B = 48, A2 = 80, Outro = 112, End = 128;
            sc.Song.LengthBeats = End + 4;

            string aCh = "Am:4 G:4 F:4 E:4 Am:4 G:4 F:4 E:4";
            var chords = sc.Chords;
            chords.AddRange(Notation.Progression("Am:4 Am:4 F:4 E:4", Intro));
            chords.AddRange(Notation.Progression(aCh, A1));
            chords.AddRange(Notation.Progression("Dm:4 Am:4 Dm:4 E:4 F:4 C:4 Dm:4 E:4", B));
            chords.AddRange(Notation.Progression(aCh, A2));
            chords.AddRange(Notation.Progression("F:4 G:4 E:4 Am:4", Outro));

            // ---- 주선율: 오카리나, 낮은 음역(A4~E5)에서 굳게 ----
            var mel = sc.Add(BandPart.Melody, Voice.Ocarina, 0.6f, 0.05f, 0.4f);
            string aMel = "A4:1.5 C5:.5 E5:2 | D5:1.5 B4:.5 G4:2 | A4:1 C5:1 F5:1 E5:1 | E5:3 r:1 | "
                        + "A4:1.5 C5:.5 E5:1 A5:1 | G5:1.5 F5:.5 D5:2 | C5:1 D5:1 E5:1 F5:1 | E5:2 B4:1 r:1";
            Notation.Melody(mel, A1, aMel, 0.8f);
            Notation.Melody(mel, B, "F5:2 A5:2 | E5:1.5 D5:.5 C5:2 | D5:1 F5:1 A5:1 D6:1 | B5:3 r:1 | "
                                  + "C6:2 A5:1 F5:1 | G5:1.5 E5:.5 C5:2 | D5:1 F5:1 A5:1 C6:1 | B5:2 E5:1 r:1", 0.84f);
            Notation.Melody(mel, A2, aMel, 0.84f);
            Notation.Melody(mel, Outro, "A5:2 C6:2 | B5:2 D6:2 | E6:3 r:1 | A5:3 r:1", 0.84f);
            mel.Add(End, 2.5, 57, 0.72f);

            // ---- 반짝이: 종 — 동굴 물방울처럼 두 마디마다 화음 5음, 나에서 칼림바가 대답 ----
            var bell = sc.Add(BandPart.Sparkle, Voice.Bell, 0.22f, 0.4f, 0.55f);
            var kal = sc.Add(BandPart.Sparkle, Voice.Kalimba, 0.36f, 0.35f, 0.35f);
            for (int b = Intro; b < End; b += 8)
            {
                var c = ChordAt(sc.Chords, b + 2);
                bell.Add(b + 2, 2.5, c.RootNear(76) + (c.Intervals.Length > 2 ? c.Intervals[2] : 7), 0.42f);
            }
            for (int k = 0; k < 8; k += 2) Notation.Melody(kal, B + k * 4 + 15, "A5:.25 C6:.25 E6:.5", 0.5f);
            Notation.Melody(kal, Outro + 11, "B5:.25 D6:.25 E6:.5", 0.5f);
            bell.Add(End, 3, 81, 0.42f);

            // ---- 화음: 현악(가부터, 나에서 한 옥타브 위) + 패드가 동굴 울림처럼 ----
            var strings = sc.Add(BandPart.Harmony, Voice.Strings, 0.2f, -0.25f, 0.45f);
            var pad = sc.Add(BandPart.Harmony, Voice.Pad, 0.16f, -0.15f, 0.5f);
            foreach (var c in chords)
            {
                foreach (var m in c.Voicing(52)) pad.Add(c.Beat, c.Length - 0.05, m, 0.4f);
                if (c.Beat >= A1)
                    foreach (var m in c.Voicing(c.Beat >= B && c.Beat < A2 ? 64 : 57)) strings.Add(c.Beat, c.Length - 0.05, m, 0.4f);
            }
            foreach (var m in new[] { 45, 52, 57, 60, 64 }) strings.Add(End, 3, m, 0.42f);

            // ---- 베이스: 도입 온음, 가·나 4분음표, 가'·마무리 8분음표로 힘차게(곰의 걸음) ----
            var bass = sc.Add(BandPart.Bass, Voice.Bass, 0.76f, 0f, 0.1f);
            foreach (var c in chords)
            {
                int root = c.RootNear(33);
                if (c.Beat < A1) { bass.Add(c.Beat, c.Length - 0.1, root, 0.8f); continue; }
                double step = c.Beat >= A2 ? 0.5 : 1;
                for (double b = c.Beat; b < c.Beat + c.Length - 1e-6; b += step)
                {
                    double inBar = b - c.Beat;
                    int m = step < 1 && inBar >= 3 ? root + 12 : root;
                    bass.Add(b, step * 0.85, m, inBar == 0 ? 0.9f : 0.6f);
                }
            }
            bass.Add(End, 2.5, 33, 0.9f);

            // ---- 리듬: 킥 1·2박 뒤 반·3박, 테 북 2·4박(낮은 쿵), 손북 네 마디마다 채움 ----
            var kick = sc.Add(BandPart.Rhythm, Voice.Kick, 0.8f, 0f, 0.08f);
            var frame = sc.Add(BandPart.Rhythm, Voice.FrameDrum, 0.55f, -0.15f, 0.3f);
            var hand = sc.Add(BandPart.Rhythm, Voice.HandDrum, 0.42f, 0.2f, 0.2f);
            for (int bar = 0; bar < End / 4; bar++)
            {
                double b0 = bar * 4;
                kick.Add(b0, 0.6, 33, 0.9f);
                frame.Add(b0 + 1, 0.5, 43, 0.6f);
                frame.Add(b0 + 3, 0.5, 43, 0.66f);
                if (b0 < A1) continue;
                kick.Add(b0 + 1.5, 0.4, 33, 0.55f);
                kick.Add(b0 + 2, 0.5, 33, 0.75f);
                if (bar % 4 == 3) Notation.Melody(hand, b0 + 3, "E3:.25 D3:.25 C3:.25 A2:.25", 0.62f);
            }
            kick.Add(End, 1, 33, 0.95f);
            frame.Add(End, 1, 43, 0.7f);
            return sc;
        }

        /// <summary>
        /// "도토리 숨바꼭질" (C장조, 126 BPM, 44마디 ≈ 86초). 달빛토끼 + 솔방울다람쥐 테마 — 토끼는 다람쥐가 있어야 나온다.
        /// 짜임: 도입 4 → 가 8(짧게 끊는 가락, "찾았다!") → 나 8(살금살금 이어지는 가락) → 가' 8 → 숨 4 → 절정 8 → 마무리 4.
        /// 손가락 튕기기와 뜯는 현이 엇박에서 숨었다 나왔다 한다.
        /// </summary>
        public static BandScore AcornHideSeek()
        {
            var sc = new BandScore { Id = "acorn_hide_seek", TitleKo = "도토리 숨바꼭질", Song = new Song { Key = "band_acorn_hide_seek", Bpm = 126, Loop = false, RoomSize = 0.3f, TargetRmsDb = -17f } };
            const int Intro = 0, A1 = 16, B = 48, A2 = 80, Outro = 112, End = 128;
            sc.Song.LengthBeats = End + 4;

            string aCh = "C:4 G:4 C:4 G:4 F:4 C:4 G:4 C:4";
            var chords = sc.Chords;
            chords.AddRange(Notation.Progression("C:4 G:4 C:4 G7:4", Intro));
            chords.AddRange(Notation.Progression(aCh, A1));
            chords.AddRange(Notation.Progression("Am:4 Em:4 F:4 C:4 Am:4 Em:4 F:4 G:4", B));
            chords.AddRange(Notation.Progression(aCh, A2));
            chords.AddRange(Notation.Progression("F:4 G:4 C:2 G:2 C:4", Outro));

            // ---- 주선율: 피리, 가는 짧게 끊고 나는 이어서 ----
            var mel = sc.Add(BandPart.Melody, Voice.Flute, 0.56f, 0.05f, 0.22f);
            string aMel = "C5:.5 r:.5 E5:.5 r:.5 G5:.5 G5:.5 E5:1 | D5:.5 r:.5 F5:.5 r:.5 B4:.5 B4:.5 D5:1 | "
                        + "E5:.5 G5:.5 C6:.5 G5:.5 E5:.5 G5:.5 C6:1 | B5:.5 A5:.5 G5:.5 F5:.5 D5:2 | "
                        + "A5:.5 r:.5 A5:.5 C6:.5 A5:.5 F5:.5 C5:1 | G5:.5 r:.5 G5:.5 E5:.5 C5:.5 E5:.5 G5:1 | "
                        + "F5:.5 E5:.5 D5:.5 E5:.5 F5:.5 G5:.5 A5:.5 B5:.5 | C6:1 r:1 G5:.5 r:1.5";
            Notation.Melody(mel, A1, aMel, 0.8f);
            Notation.Melody(mel, B, "A5:1.5 B5:.5 C6:1 A5:1 | G5:1.5 A5:.5 B5:1 G5:1 | F5:1 A5:1 C6:1 A5:1 | G5:3 r:1 | "
                                  + "C6:.5 B5:.5 A5:.5 B5:.5 C6:1 E6:1 | B5:.5 A5:.5 G5:.5 A5:.5 B5:1 E5:1 | "
                                  + "F5:.5 G5:.5 A5:.5 C6:.5 F6:1 E6:1 | D6:1 B5:1 G5:.5 r:1.5", 0.8f);
            Notation.Melody(mel, A2, aMel, 0.84f);
            Notation.Melody(mel, Outro, "A5:.5 r:.5 C6:.5 r:.5 F6:1 r:1 | B5:.5 r:.5 D6:.5 r:.5 G6:1 r:1 | "
                                      + "E6:1 D6:.5 C6:.5 B5:1 D6:1 | C6:.5 G5:.5 C6:1 r:2", 0.82f);
            mel.Add(End, 1, 84, 0.75f);

            // ---- 반짝이: 마림바 — 가에서 쉼표마다 "여기!" 대답, 나에서 낮게 8분 오르내림 ----
            var spark = sc.Add(BandPart.Sparkle, Voice.Marimba, 0.4f, 0.35f, 0.2f);
            foreach (int a in new[] { A1, A2 })
            {
                Notation.Melody(spark, a + 14, "G5:.25 A5:.25 B5:.5", 0.55f);
                Notation.Melody(spark, a + 29, "C6:.5 E6:.5", 0.55f);
                Notation.Melody(spark, a + 30.5, "D6:.5 C6:.5", 0.5f);
            }
            foreach (var c in chords)
                if (c.Beat >= B && c.Beat < A2) Arpeggio(spark, c, 60, 0.34f);
            Notation.Melody(spark, Outro + 2, "C6:.5 A5:.5", 0.5f);
            Notation.Melody(spark, Outro + 6, "D6:.5 B5:.5", 0.5f);
            Notation.Melody(spark, End, "C6:.25 E6:.25 G6:.5", 0.55f);

            // ---- 화음: 뜯는 현이 엇박(반 박 뒤)마다 짧게, 나에서 패드 ----
            var pluck = sc.Add(BandPart.Harmony, Voice.Pluck, 0.28f, -0.3f, 0.2f);
            var pad = sc.Add(BandPart.Harmony, Voice.Pad, 0.13f, -0.2f, 0.35f);
            foreach (var c in chords)
            {
                var v = c.Voicing(55);
                if (c.Beat >= A1)
                    for (double b = c.Beat + 0.5; b < c.Beat + c.Length; b += 1)
                        foreach (var m in v) pluck.Add(b, 0.22, m, 0.5f);
                if (c.Beat >= B && c.Beat < A2) foreach (var m in c.Voicing(60)) pad.Add(c.Beat, c.Length - 0.05, m, 0.38f);
            }
            foreach (var m in new[] { 55, 60, 64, 67 }) pluck.Add(End, 0.5, m, 0.6f);

            // ---- 베이스: 짧게 통통(1박 뿌리, 2박 5음, 3박 뿌리, 4박 건너가는 음) ----
            var bass = sc.Add(BandPart.Bass, Voice.Bass, 0.7f, 0f, 0.08f);
            foreach (var c in chords)
            {
                int root = c.RootNear(36);
                for (double b = c.Beat; b < c.Beat + c.Length - 1e-6; b += 1)
                {
                    int k = (int)(b - c.Beat) % 4;
                    int m = k == 1 ? root + 7 : k == 3 ? root + 4 + (c.Intervals.Length > 1 && c.Intervals[1] == 3 ? -1 : 0) : root;
                    bass.Add(b, 0.35, m, k == 0 ? 0.85f : 0.6f);
                }
            }
            bass.Add(End, 1, 36, 0.85f);

            // ---- 리듬: 킥 1·3박, 손가락 튕기기 2·4박, 째깍 8분, 테두리는 두 마디에 한 번 엇박 ----
            var kick = sc.Add(BandPart.Rhythm, Voice.Kick, 0.76f, 0f, 0.05f);
            var snap = sc.Add(BandPart.Rhythm, Voice.Snap, 0.45f, 0.2f, 0.15f);
            var tick = sc.Add(BandPart.Rhythm, Voice.Tick, 0.22f, 0.35f, 0.1f);
            var rim = sc.Add(BandPart.Rhythm, Voice.Rim, 0.38f, -0.2f, 0.12f);
            for (int bar = 0; bar < End / 4; bar++)
            {
                double b0 = bar * 4;
                for (int k = 0; k < 8; k++) tick.Add(b0 + k * 0.5, 0.1, 84, k % 2 == 0 ? 0.4f : 0.24f);
                snap.Add(b0 + 1, 0.2, 72, 0.7f);
                snap.Add(b0 + 3, 0.2, 72, 0.74f);
                if (b0 < A1) continue;
                kick.Add(b0, 0.5, 36, 0.88f);
                kick.Add(b0 + 2, 0.5, 36, 0.72f);
                if (bar % 2 == 1) rim.Add(b0 + 3.5, 0.2, 60, 0.6f);
            }
            kick.Add(End, 1, 36, 0.9f);
            // ---- 숨 4 + 절정 8: 새 가락으로 한 번 더 크게(마을 축제만큼 길게, 사용자 12-22) ----
            AddClimax(sc, Outro, "Am:4 F:4 C:4 G:4", "E5:.5 r:.5 A5:.5 r:.5 C6:1 r:1 | F5:.5 r:.5 A5:.5 r:.5 C6:1 r:1 | G5:.5 r:.5 C6:.5 r:.5 E6:1 C6:1 | D6:1 B5:1 G5:1 r:1",
                "F:4 G:4 Em:4 Am:4 F:4 G:4 C:4 C:4",
                "A5:.5 C6:.5 F6:1 C6:.5 A5:.5 C6:1 | B5:.5 D6:.5 G6:1 D6:.5 B5:.5 D6:1 | E6:1 B5:.5 E6:.5 G6:1 E6:1 | E6:.5 D6:.5 C6:1 A5:2 | "
                + "A5:.5 C6:.5 F6:1 C6:.5 A5:.5 F6:1 | G6:.5 F6:.5 D6:1 B5:.5 D6:.5 G6:1 | E6:.5 G6:.5 E6:.5 C6:.5 G5:1 E6:1 | C6:3 r:1", true);
            return sc;
        }

        /// <summary>
        /// "폭풍 추격" (가단조, 144 BPM, 48마디 ≈ 82초). 폭풍매 + 그림자표범 테마 — 하늘과 땅에서 쫓는 사냥꾼 둘.
        /// 짜임: 도입 4(테 북이 몰아침) → 가 8(빠른 8분 가락) → 나 8(길게 솟는 가락, 현악) → 가' 8 → 다 4(북이 멎고 숨죽임) → 절정 8(새 가락) → 나' 8(끝은 가단조로 닫음).
        /// 킥이 매 박, 째깍이 16분으로 달린다.
        /// </summary>
        public static BandScore StormChase()
        {
            var sc = new BandScore { Id = "storm_chase", TitleKo = "폭풍 추격", Song = new Song { Key = "band_storm_chase", Bpm = 144, Loop = false, RoomSize = 0.35f, TargetRmsDb = -16f } };
            const int Intro = 0, A1 = 16, B1 = 48, A2 = 80, Break = 112, Top = 128, B2 = 160, End = 192;
            sc.Song.LengthBeats = End + 4;

            string aCh = "Am:4 F:4 G:4 Am:4 Am:4 F:4 G:4 E:4";
            var chords = sc.Chords;
            chords.AddRange(Notation.Progression("Am:4 Am:4 F:4 E:4", Intro));
            chords.AddRange(Notation.Progression(aCh, A1));
            chords.AddRange(Notation.Progression("F:4 G:4 Am:4 Am:4 F:4 G:4 E:4 E:4", B1));
            chords.AddRange(Notation.Progression(aCh, A2));
            chords.AddRange(Notation.Progression("Dm:4 Am:4 F:4 E:4", Break));
            chords.AddRange(Notation.Progression("Am:4 C:4 G:4 F:4 Am:4 C:4 F:2 G:2 E:4", Top));
            chords.AddRange(Notation.Progression("F:4 G:4 Am:4 Am:4 F:4 G:4 E:4 Am:4", B2));

            // ---- 주선율: 부드러운 신스, 가는 빠른 8분, 나는 길게 솟는다 ----
            var mel = sc.Add(BandPart.Melody, Voice.SynthLead, 0.52f, 0.05f, 0.22f);
            string aMel = "A5:.5 A5:.5 C6:.5 A5:.5 E6:1 D6:1 | C6:.5 A5:.5 F5:.5 A5:.5 C6:2 | "
                        + "B5:.5 G5:.5 D5:.5 G5:.5 B5:1 D6:1 | E6:3 r:1 | "
                        + "A5:.5 A5:.5 C6:.5 E6:.5 A6:1 G6:1 | F6:.5 E6:.5 C6:.5 A5:.5 F6:2 | "
                        + "D6:.5 B5:.5 G5:.5 B5:.5 D6:1 G6:1 | E6:2 B5:1 r:1";
            string bMel = "C6:2 F6:2 | D6:2 G6:2 | E6:3 C6:1 | A5:3 r:1 | C6:1 F6:1 A6:2 | B6:2 G6:1 D6:1 | E6:4 | ";
            Notation.Melody(mel, A1, aMel, 0.8f);
            Notation.Melody(mel, B1, bMel + "B5:2 E6:1 r:1", 0.82f);
            Notation.Melody(mel, A2, aMel, 0.84f);
            // 다: 낮게 숨죽여 노려보다가, 절정: 둘이 함께 내달리는 새 가락(마을 축제만큼 길게 늘림, 사용자 소감 12-22)
            Notation.Melody(mel, Break, "D5:2 F5:2 | E5:3 r:1 | A5:2 F5:2 | E5:2 B5:1 r:1", 0.62f);
            Notation.Melody(mel, Top, "E6:1 A5:.5 B5:.5 C6:1 E6:1 | G6:1 E6:.5 D6:.5 C6:1 E6:1 | D6:1 B5:.5 C6:.5 D6:1 G6:1 | F6:1 E6:.5 C6:.5 A5:2 | "
                                    + "E6:1 A5:.5 B5:.5 C6:1 E6:1 | G6:1 E6:.5 G6:.5 A6:1 G6:1 | F6:1 C6:1 D6:1 G6:1 | E6:3 r:1", 0.86f);
            Notation.Melody(mel, B2, bMel + "A5:3 r:1", 0.86f);
            mel.Add(End, 1.5, 81, 0.8f);

            // ---- 반짝이: 칼림바 16분 몰아치기(네 마디 끝) + 나에서 종이 화음 3음을 길게 ----
            var kal = sc.Add(BandPart.Sparkle, Voice.Kalimba, 0.38f, 0.35f, 0.2f);
            var bell = sc.Add(BandPart.Sparkle, Voice.Bell, 0.18f, 0.4f, 0.4f);
            foreach (int a in new[] { A1, A2 })
            {
                Notation.Melody(kal, a + 15, "E6:.25 C6:.25 A5:.25 E5:.25", 0.5f);
                Notation.Melody(kal, a + 31, "B5:.25 G5:.25 E5:.25 B4:.25", 0.5f);
            }
            Notation.Melody(kal, Top + 15, "C6:.25 A5:.25 F5:.25 C5:.25", 0.5f);
            Notation.Melody(kal, Top + 31, "B5:.25 G5:.25 E5:.25 B4:.25", 0.5f);
            for (int k = 0; k < 7; k++) // 절정: 마디 앞 절반에 화음을 쓸어 올린다(번개)
                if (k != 3) Gust(kal, ChordAt(chords, Top + k * 4), Top + k * 4 + (k == 6 ? 0 : 2), 0.4f);
            for (int k = 0; k < 4; k++) // 다: 먼 천둥 뒤 빗방울처럼 종 하나씩
                bell.Add(Break + k * 4 + 2, 2, ChordAt(chords, Break + k * 4).RootNear(76), 0.36f);
            foreach (var c in chords)
                if (c.Beat >= B1 && c.Beat < A2 || c.Beat >= B2)
                    bell.Add(c.Beat, 3.5, c.RootNear(72) + c.Intervals[1], 0.4f);
            Notation.Melody(kal, End, "A5:.25 C6:.25 E6:.5", 0.55f);

            // ---- 화음: 가는 전자 피아노 찌르기(1박·2박 뒤 반), 나는 현악 깔림 ----
            var keys = sc.Add(BandPart.Harmony, Voice.EPiano, 0.3f, -0.25f, 0.2f);
            var strings = sc.Add(BandPart.Harmony, Voice.Strings, 0.2f, -0.2f, 0.4f);
            foreach (var c in chords)
            {
                bool bSection = c.Beat >= B1 && c.Beat < A2 || c.Beat >= B2;
                if (c.Beat >= Break && c.Beat < Top) { foreach (var m in c.Voicing(52)) strings.Add(c.Beat, c.Length - 0.05, m, 0.36f); continue; }
                if (c.Beat >= Top && c.Beat < B2) foreach (var m in c.Voicing(60)) strings.Add(c.Beat, c.Length - 0.05, m, 0.42f); // 절정은 찌르기와 현악이 함께
                if (bSection) { foreach (var m in c.Voicing(60)) strings.Add(c.Beat, c.Length - 0.05, m, 0.42f); continue; }
                if (c.Beat < A1) continue;
                foreach (var m in c.Voicing(57))
                {
                    keys.Add(c.Beat, 0.35, m, 0.55f);
                    if (c.Length < 4) continue; // 두 박 화음은 첫 박만(다음 화음과 겹치지 않게)
                    keys.Add(c.Beat + 1.5, 0.35, m, 0.48f);
                    keys.Add(c.Beat + 3, 0.3, m, 0.42f);
                }
            }
            Unison(strings, mel, Top, B2, 0.48f);
            foreach (var m in new[] { 57, 60, 64, 69 }) strings.Add(End, 1.5, m, 0.45f);

            // ---- 베이스: 8분음표로 쉼 없이(뿌리, 4박에서 옥타브 뛰기) ----
            var bass = sc.Add(BandPart.Bass, Voice.Bass, 0.72f, 0f, 0.06f);
            foreach (var c in chords)
            {
                int root = c.RootNear(33);
                if (c.Beat >= Break && c.Beat < Top) { bass.Add(c.Beat, c.Length - 0.1, root, 0.7f); continue; } // 다: 길게 깔고 기다린다
                for (double b = c.Beat; b < c.Beat + c.Length - 1e-6; b += 0.5)
                {
                    double inBar = (b - c.Beat) % 4;
                    int m = inBar >= 3 ? root + 12 : root;
                    bass.Add(b, 0.4, m, inBar == 0 ? 0.88f : 0.6f);
                }
            }
            bass.Add(End, 1.5, 33, 0.9f);

            // ---- 리듬: 킥 매 박(가부터), 테두리 2·4박, 째깍 16분, 테 북 몰아치기(도입·네 마디 끝) ----
            var kick = sc.Add(BandPart.Rhythm, Voice.Kick, 0.78f, 0f, 0.04f);
            var rim = sc.Add(BandPart.Rhythm, Voice.Rim, 0.45f, 0.15f, 0.1f);
            var tick = sc.Add(BandPart.Rhythm, Voice.Tick, 0.2f, 0.35f, 0.08f);
            var frame = sc.Add(BandPart.Rhythm, Voice.FrameDrum, 0.5f, -0.2f, 0.2f);
            for (int bar = 0; bar < End / 4; bar++)
            {
                double b0 = bar * 4;
                if (b0 < A1)
                {
                    // 도입: 테 북이 점점 촘촘해진다(4분 → 8분 → 16분)
                    double step = bar < 2 ? 1 : bar == 2 ? 0.5 : 0.25;
                    for (double b = b0; b < b0 + 4 - 1e-6; b += step) frame.Add(b, 0.3, 43, 0.45f + 0.1f * bar);
                    continue;
                }
                if (b0 >= Break && b0 < Top)
                {
                    // 다: 심장 소리 → 마지막 마디에 16분으로 몰았다가 한 박 멈추고 절정이 터진다
                    if (b0 + 4 < Top) { frame.Add(b0, 0.5, 43, 0.6f); frame.Add(b0 + 0.5, 0.4, 43, 0.4f); frame.Add(b0 + 2, 0.5, 43, 0.5f); }
                    else for (int k = 0; k < 12; k++) frame.Add(b0 + k * 0.25, 0.2, 43, 0.35f + 0.038f * k); // 마지막 한 박은 숨을 멈춘다
                    continue;
                }
                for (int k = 0; k < 16; k++) tick.Add(b0 + k * 0.25, 0.08, 84, k % 4 == 2 ? 0.5f : k % 2 == 0 ? 0.34f : 0.18f);
                for (int k = 0; k < 4; k++) kick.Add(b0 + k, 0.4, 36, k == 0 ? 0.9f : 0.7f);
                rim.Add(b0 + 1, 0.3, 60, 0.74f);
                rim.Add(b0 + 3, 0.3, 60, 0.78f);
                if (bar % 4 == 3) Notation.Melody(frame, b0 + 3, "E3:.25 D3:.25 C3:.25 A2:.25", 0.62f);
            }
            kick.Add(End, 1, 36, 0.95f);
            return sc;
        }

        /// <summary>
        /// "덤불의 노래" (C장조, 108 BPM, 44마디 ≈ 100초). 덤불노래새 + 늪불 정령 테마 — 전설 라비의 곡이라 게임 제목 곡처럼.
        /// 짜임: 도입 4(오르골과 패드, 늪불 빛) → 가 8(피리 혼자 노래) → 나 8(현악·하프가 넓게) → 가' 8(모든 파트, 종 대선율) → 숨 4 → 절정 8 → 마무리 4.
        /// 화음은 캐논처럼 내려가는 진행(C G Am Em F C Dm G)이라 오래 들어도 편하다.
        /// </summary>
        public static BandScore BrambleTheme()
        {
            var sc = new BandScore { Id = "bramble_theme", TitleKo = "덤불의 노래", Song = new Song { Key = "band_bramble_theme", Bpm = 108, Loop = false, RoomSize = 0.6f, TargetRmsDb = -17f } };
            const int Intro = 0, A1 = 16, B = 48, A2 = 80, Outro = 112, End = 128;
            sc.Song.LengthBeats = End + 4;

            var chords = sc.Chords;
            chords.AddRange(Notation.Progression("C:4 Am:4 F:4 G:4", Intro));
            chords.AddRange(Notation.Progression("C:4 G:4 Am:4 Em:4 F:4 C:4 Dm:4 G:4", A1));
            chords.AddRange(Notation.Progression("F:4 G:4 Em:4 Am:4 Dm:4 Em:4 F:4 G:4", B));
            chords.AddRange(Notation.Progression("C:4 G:4 Am:4 Em:4 F:4 C:4 Dm:2 G:2 C:4", A2));
            chords.AddRange(Notation.Progression("F:4 C:4 G:4 C:4", Outro));

            // ---- 주선율: 피리 ----
            var mel = sc.Add(BandPart.Melody, Voice.Flute, 0.58f, 0.05f, 0.38f);
            string aHead = "E5:2 G5:1 C6:1 | B5:2 D6:1 B5:1 | C6:1.5 B5:.5 A5:1 E5:1 | G5:3 r:1 | "
                         + "A5:1 C6:1 F6:1.5 E6:.5 | E6:1 D6:1 C6:1 G5:1 | ";
            Notation.Melody(mel, A1, aHead + "F5:1 A5:1 D6:1 C6:1 | B5:2 D6:1 r:1", 0.78f);
            Notation.Melody(mel, B, "A5:2 C6:1.5 A5:.5 | B5:2 D6:1.5 B5:.5 | G5:1 B5:1 E6:1 D6:1 | C6:3 r:1 | "
                                  + "D6:1.5 E6:.5 F6:1 D6:1 | E6:1.5 D6:.5 B5:1 G5:1 | A5:1 C6:1 F6:1 E6:1 | D6:3 r:1", 0.82f);
            Notation.Melody(mel, A2, aHead + "A5:1 D6:1 B5:1 D6:1 | C6:3 r:1", 0.86f);
            Notation.Melody(mel, Outro, "A5:1 C6:1 F6:2 | E6:2 G5:2 | D6:1 B5:1 G5:1 D6:1 | E6:3 r:1", 0.84f);
            mel.Add(End, 2.5, 84, 0.74f);

            // ---- 반짝이: 오르골 8분 반짝임(도입·가') + 가'에서 종이 길게 대선율(화음 3음) ----
            var box = sc.Add(BandPart.Sparkle, Voice.MusicBox, 0.32f, 0.4f, 0.45f);
            var bell = sc.Add(BandPart.Sparkle, Voice.Bell, 0.2f, 0.45f, 0.45f);
            foreach (var c in chords)
            {
                if (c.Beat < A1 || c.Beat >= A2) Arpeggio(box, c, 72, 0.42f);
                if (c.Beat >= A2 && c.Beat < Outro) bell.Add(c.Beat, c.Length - 0.2, c.RootNear(76) + c.Intervals[1], 0.4f);
            }
            for (int k = 0; k < 8; k += 2) Notation.Melody(box, A1 + k * 4 + 7, "G6:.5", 0.4f);
            Notation.Melody(box, End, "C6:.5 E6:.5 G6:.5 C7:1.5", 0.45f);

            // ---- 화음: 가 패드, 나 현악 + 민속 하프 오르내림, 가'·마무리 모두 ----
            var pad = sc.Add(BandPart.Harmony, Voice.Pad, 0.18f, -0.2f, 0.45f);
            var strings = sc.Add(BandPart.Harmony, Voice.Strings, 0.18f, -0.3f, 0.5f);
            var harp = sc.Add(BandPart.Harmony, Voice.FolkHarp, 0.26f, -0.25f, 0.35f);
            foreach (var c in chords)
            {
                foreach (var m in c.Voicing(55)) pad.Add(c.Beat, c.Length - 0.05, m, 0.4f);
                if (c.Beat >= B)
                {
                    foreach (var m in c.Voicing(64)) strings.Add(c.Beat, c.Length - 0.05, m, 0.38f);
                    Arpeggio(harp, c, 48, 0.46f);
                }
            }
            foreach (var m in new[] { 48, 55, 60, 64, 67, 72 }) strings.Add(End, 3, m, 0.45f);

            // ---- 베이스: 가 2분음표, 나 4분음표, 가'·마무리 8분 걷기(뿌리·5음·옥타브·5음) ----
            var bass = sc.Add(BandPart.Bass, Voice.Bass, 0.68f, 0f, 0.1f);
            int[] walk = { 0, 7, 12, 7 };
            foreach (var c in chords)
            {
                if (c.Beat < A1) continue;
                int root = c.RootNear(36);
                double step = c.Beat < B ? 2 : c.Beat < A2 ? 1 : 0.5;
                int i = 0;
                for (double b = c.Beat; b < c.Beat + c.Length - 1e-6; b += step, i++)
                    bass.Add(b, step * 0.9, step < 1 ? root + walk[i % 4] : root, i == 0 ? 0.86f : 0.62f);
            }
            bass.Add(End, 2.5, 36, 0.88f);

            // ---- 리듬: 가 테 북 1·3박, 나 킥+셰이커, 가'·마무리 킥·테두리·셰이커·손북 채움 ----
            var frame = sc.Add(BandPart.Rhythm, Voice.FrameDrum, 0.5f, -0.1f, 0.25f);
            var kick = sc.Add(BandPart.Rhythm, Voice.Kick, 0.74f, 0f, 0.06f);
            var rim = sc.Add(BandPart.Rhythm, Voice.Rim, 0.4f, 0.15f, 0.15f);
            var shaker = sc.Add(BandPart.Rhythm, Voice.Shaker, 0.26f, 0.35f, 0.12f);
            var hand = sc.Add(BandPart.Rhythm, Voice.HandDrum, 0.4f, -0.25f, 0.15f);
            for (int bar = A1 / 4; bar < End / 4; bar++)
            {
                double b0 = bar * 4;
                if (b0 < B) { frame.Add(b0, 0.6, 45, 0.65f); frame.Add(b0 + 2, 0.5, 45, 0.5f); continue; }
                for (int k = 0; k < 8; k++) shaker.Add(b0 + k * 0.5, 0.2, 80, k % 2 == 1 ? 0.5f : 0.28f);
                kick.Add(b0, 0.5, 36, 0.86f);
                kick.Add(b0 + 2, 0.5, 36, 0.7f);
                if (b0 < A2) continue;
                kick.Add(b0 + 2.5, 0.4, 36, 0.5f);
                rim.Add(b0 + 1, 0.3, 60, 0.7f);
                rim.Add(b0 + 3, 0.3, 60, 0.74f);
                if (bar % 4 == 3) Notation.Melody(hand, b0 + 3, "G3:.25 E3:.25 D3:.25 C3:.25", 0.6f);
            }
            kick.Add(End, 1, 36, 0.9f);
            frame.Add(End, 1, 45, 0.7f);
            // ---- 숨 4 + 절정 8: 새 가락으로 한 번 더 크게(마을 축제만큼 길게, 사용자 12-22) ----
            AddClimax(sc, Outro, "Am:4 F:4 C:4 G:4", "C6:2 A5:2 | A5:3 C6:1 | G5:2 E5:2 | D5:2 G5:1 r:1",
                "C:4 G:4 Am:4 Em:4 F:4 C:4 Dm:4 G:4",
                "G6:2 E6:1 C6:1 | D6:2 B5:1 D6:1 | E6:1.5 D6:.5 C6:1 A5:1 | B5:1 D6:1 G6:2 | "
                + "A6:1.5 G6:.5 F6:1 C6:1 | E6:1 G6:1 E6:1 C6:1 | D6:1 F6:1 A6:1 F6:1 | G6:3 r:1", false);
            return sc;
        }
    }
}
