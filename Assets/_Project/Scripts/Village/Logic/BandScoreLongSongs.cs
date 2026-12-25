// 역할: 하모니 밴드 완성곡 — 예전 8마디 조합식 곡(마을 노래·바람·메아리)을 마을 축제만큼 긴 완성곡으로 다시 쓴 것. BandScoreBook의 나머지 조각.
// 붙이는 곳: 없음 (엔진 없는 작곡 데이터). BandScoreBook.Get이 부르고, 미리듣기 도구("bandscore:<id>")가 WAV로 뽑는다.
// 왜: 이 곡들은 20초 남짓이라 공연이 시작하자마자 끝난 느낌이었다(사용자 소감 12-22, "마을 축제 정도는 되어야").
//     원래 가락(BandSongBook의 8마디)을 '가'로 그대로 살리고, 새 가락(나) → 숨 고르기(다) → 절정(가') → 마무리를 더했다.
//     같은 마디를 되풀이해 늘리지 않는다: 절정의 가락도 원래 가락을 높여 새로 쓴 것이다.
// 음은 모두 C장조/가단조 음계 안(무대 곡 표 BandSong이 장음계 도수로 적기 때문).
using BrambleSong.Logic.Sound;

namespace BrambleSong.Logic
{
    public static partial class BandScoreBook
    {
        // 세 곡이 같이 쓰는 짜임(박 위치 = 마디 × 4): 도입 4 → 가 8 → 나 8 → 다 4 → 절정 8 → 마무리 4 → 끝맺음 1.
        private const int LongA = 16, LongB = 48, LongBreak = 80, LongTop = 96, LongOutro = 128, LongEnd = 144;

        /// <summary>
        /// "마을 노래" (C장조, 96 BPM, 36마디 ≈ 92초). 모닥불에 둘러앉아 부르는 마을 노래 — 손북과 민속 하프, 오카리나.
        /// 나는 반 박 늦게 들어오는 가락으로 살랑이고, 다에서 북이 멎었다가 절정에서 종과 현악까지 모두 함께 부른다.
        /// </summary>
        public static BandScore VillageSong()
        {
            var sc = NewLong("village_song", "마을 노래", 96, 0.45f, -18f);
            var chords = sc.Chords;
            chords.AddRange(Notation.Progression("C:4 F:4 C:4 G:4", 0));
            chords.AddRange(Notation.Progression("C:4 G:4 Am:4 F:4 C:4 G:4 F:4 C:4", LongA));
            chords.AddRange(Notation.Progression("Dm:4 G:4 C:4 Am:4 Dm:4 Em:4 F:4 G:4", LongB));
            chords.AddRange(Notation.Progression("F:4 G:4 Am:4 G:4", LongBreak));
            chords.AddRange(Notation.Progression("C:4 G:4 Am:4 F:4 C:4 G:4 F:2 G:2 C:4", LongTop));
            chords.AddRange(Notation.Progression("F:4 C:4 F:2 G:2 C:4", LongOutro));

            // ---- 주선율: 오카리나. 가 = 원래 마을 곡 가락 ----
            var mel = sc.Add(BandPart.Melody, Voice.Ocarina, 0.6f, 0.05f, 0.3f);
            Notation.Melody(mel, LongA, "G5:1 E5:1 C5:1 E5:.5 G5:.5 | B5:1 G5:1 D5:1 r:1 | A5:1 C6:1 A5:.5 G5:.5 E5:1 | F5:1 A5:1 C6:1 r:1 | "
                                      + "G5:1 E5:.5 G5:.5 C6:1 G5:1 | B5:1 D6:1 B5:.5 G5:1.5 | A5:1 F5:1 E5:1 D5:1 | C5:2 r:2", 0.76f);
            Notation.Melody(mel, LongB, "r:.5 F5:.5 A5:.5 D6:1.5 C6:1 | B5:1.5 A5:.5 G5:2 | r:.5 E5:.5 G5:.5 C6:1.5 B5:1 | A5:3 r:1 | "
                                      + "r:.5 F5:.5 A5:.5 D6:1.5 E6:1 | D6:1 B5:1 G5:2 | A5:1 C6:1 F6:1.5 E6:.5 | D6:3 r:1", 0.8f);
            Notation.Melody(mel, LongBreak, "C6:2 A5:2 | B5:2 G5:2 | A5:2 C6:2 | D6:3 r:1", 0.62f);
            Notation.Melody(mel, LongTop, "G5:1 E5:.5 G5:.5 C6:1 E6:1 | D6:1 B5:1 G5:1 B5:.5 D6:.5 | C6:1 E6:1 C6:.5 B5:.5 A5:1 | A5:.5 C6:.5 F6:1.5 E6:.5 C6:1 | "
                                        + "G5:1 E5:.5 G5:.5 C6:1 E6:1 | D6:1 G6:1 D6:.5 B5:1.5 | A5:1 C6:1 B5:1 D6:1 | C6:3 r:1", 0.86f);
            Notation.Melody(mel, LongOutro, "A5:1 F5:1 C6:2 | G5:1 E5:1 C6:2 | A5:1 C6:1 B5:1 D6:1 | C6:3 r:1", 0.76f);
            mel.Add(LongEnd, 3, 72, 0.66f);

            // ---- 반짝이: 칼림바 — 도입에서 가락 첫머리를 미리, 쉬는 자리에 대답, 다는 혼자 흐르고 절정은 종이 3음을 길게 ----
            var kal = sc.Add(BandPart.Sparkle, Voice.Kalimba, 0.4f, 0.35f, 0.35f);
            var bell = sc.Add(BandPart.Sparkle, Voice.Bell, 0.18f, 0.4f, 0.45f);
            Notation.Melody(kal, 0, "G5:1 E5:1 C5:1 E5:.5 G5:.5 | A5:1 F5:1 C6:1 r:1 | G5:1 E5:.5 G5:.5 C6:1 G5:1 | B5:.5 D6:.5 B5:.5 G5:.5 D5:1 r:1", 0.55f);
            Notation.Melody(kal, LongA + 7, "B5:.25 D6:.25 G6:.5", 0.48f);
            Notation.Melody(kal, LongA + 15, "C6:.5 A5:.5", 0.48f);
            Notation.Melody(kal, LongA + 30, "E5:.5 G5:.5 C6:.5 E6:.5", 0.48f);
            Notation.Melody(kal, LongB + 6, "G5:.5 B5:.5 D6:1", 0.44f);
            Notation.Melody(kal, LongB + 14, "E5:.5 A5:.5 C6:1", 0.44f);
            Notation.Melody(kal, LongB + 22, "G5:.5 B5:.5 E6:1", 0.44f);
            Notation.Melody(kal, LongB + 30, "G5:.25 B5:.25 D6:.25 G6:.25 D6:1", 0.5f);
            foreach (var c in chords)
            {
                if (c.Beat >= LongBreak && c.Beat < LongTop) Arpeggio(kal, c, 72, 0.42f);
                if (c.Beat >= LongTop && c.Beat < LongOutro) bell.Add(c.Beat, c.Length - 0.2, c.RootNear(76) + c.Intervals[1], 0.4f);
            }
            for (int k = 0; k < 8; k += 2) Notation.Melody(kal, LongTop + k * 4 + 3.5, "G6:.25 E6:.25", 0.4f);
            Notation.Melody(kal, LongOutro + 14, "E6:.5 G6:.5 E6:.5 C6:.5", 0.44f);
            Notation.Melody(kal, LongEnd, "C6:.5 E6:.5 G6:1.5", 0.44f);

            // ---- 화음: 민속 하프 — 가는 "쿵짝"의 짝, 나는 오르내림, 절정에 현악 ----
            var harp = sc.Add(BandPart.Harmony, Voice.FolkHarp, 0.32f, -0.25f, 0.3f);
            var strings = sc.Add(BandPart.Harmony, Voice.Strings, 0.17f, -0.2f, 0.4f);
            foreach (var c in chords)
            {
                bool strum = c.Beat >= LongA && c.Beat < LongB || c.Beat >= LongTop && c.Beat < LongOutro;
                if (strum)
                    for (double b = c.Beat + 1; b < c.Beat + c.Length; b += 2)
                    {
                        foreach (var m in c.Voicing(55)) harp.Add(b, 0.8, m, 0.46f);
                        harp.Add(b + 0.5, 0.4, c.RootNear(67), 0.32f); // "짝" 뒤 작은 튕김
                    }
                else if (c.Beat >= LongBreak && c.Beat < LongTop)
                    foreach (var m in c.Voicing(55)) harp.Add(c.Beat, c.Length - 0.1, m, 0.42f);
                else Arpeggio(harp, c, 48, 0.44f);
                if (c.Beat >= LongBreak) foreach (var m in c.Voicing(c.Beat >= LongTop && c.Beat < LongOutro ? 64 : 55)) strings.Add(c.Beat, c.Length - 0.05, m, 0.4f);
            }
            foreach (var m in new[] { 48, 55, 60, 64, 67 }) harp.Add(LongEnd, 3, m, 0.46f);
            foreach (var m in new[] { 55, 60, 64 }) strings.Add(LongEnd, 3, m, 0.4f);

            Unison(strings, mel, LongTop, LongOutro, 0.5f);

            // ---- 베이스: 가 뿌리·5음, 나 당김, 다 길게, 절정은 다음 뿌리로 걸어감 ----
            var bass = sc.Add(BandPart.Bass, Voice.Bass, 0.68f, 0f, 0.1f);
            foreach (var c in chords)
            {
                int root = c.RootNear(36);
                int fifth = root + 7 > 47 ? root - 5 : root + 7;
                if (c.Beat < LongA && c.Beat < 8) continue; // 앞 두 마디는 칼림바와 하프만
                if (c.Beat < LongA || c.Beat >= LongBreak && c.Beat < LongTop || c.Length < 4) { bass.Add(c.Beat, c.Length - 0.1, root, 0.68f); continue; }
                bass.Add(c.Beat, 1.4, root, 0.8f);
                if (c.Beat >= LongB) bass.Add(c.Beat + 1.5, 0.45, root, 0.52f);
                bass.Add(c.Beat + 2, 0.9, fifth, 0.64f);
                if (c.Beat >= LongTop) bass.Add(c.Beat + 3, 0.9, WalkTo(root, ChordAt(chords, c.Beat + c.Length).RootNear(36)), 0.54f);
            }
            bass.Add(LongEnd, 3, 36, 0.76f);

            // ---- 리듬: 손북 "덩 따 덩덩 따", 나부터 셰이커, 다는 손북만 살짝, 절정은 킥·테두리까지 ----
            var hand = sc.Add(BandPart.Rhythm, Voice.HandDrum, 0.55f, -0.1f, 0.18f);
            var shaker = sc.Add(BandPart.Rhythm, Voice.Shaker, 0.26f, 0.35f, 0.12f);
            var kick = sc.Add(BandPart.Rhythm, Voice.Kick, 0.76f, 0f, 0.05f);
            var rim = sc.Add(BandPart.Rhythm, Voice.Rim, 0.4f, 0.15f, 0.12f);
            for (int bar = 2; bar < LongEnd / 4; bar++)
            {
                double b0 = bar * 4;
                bool isBreak = b0 >= LongBreak && b0 < LongTop, top = b0 >= LongTop && b0 < LongOutro;
                if (b0 + 4 == LongTop) { LiftRoll(hand, b0); continue; }
                if (IsPhraseEnd(b0)) { DrumFill(hand, b0, 0.66f); continue; }
                hand.Add(b0, 0.4, 45, isBreak ? 0.5f : 0.74f);
                if (isBreak) continue;
                hand.Add(b0 + 1, 0.25, 52, 0.52f);
                hand.Add(b0 + 2, 0.3, 45, 0.6f);
                hand.Add(b0 + 2.5, 0.3, 45, 0.42f);
                hand.Add(b0 + 3, 0.25, 52, 0.56f);
                if (b0 >= LongB) for (int k = 0; k < 8; k++) shaker.Add(b0 + k * 0.5, 0.2, 76, k % 2 == 1 ? 0.52f : 0.3f);
                if (!top) continue;
                for (int k = 0; k < 4; k++) kick.Add(b0 + k, 0.5, 36, k == 0 ? 0.9f : 0.72f); // 박마다 쿵: 절정이 확 열리게
                rim.Add(b0 + 1, 0.3, 60, 0.66f);
                rim.Add(b0 + 3, 0.3, 60, 0.7f);
            }
            hand.Add(LongEnd, 1, 45, 0.7f);
            kick.Add(LongEnd, 1, 36, 0.8f);
            return sc;
        }

        /// <summary>
        /// "바람" (C장조, 104 BPM, 36마디 ≈ 85초). 풀밭을 스치는 바람 — 피리가 날고 오르골·하프가 쉬지 않고 오르내린다.
        /// 나는 높은 데서 길게 활공하고, 다에서 바람이 잦아들었다가 절정에서 가락이 가장 높이 오른다. 반짝이 파트가 주인공이다.
        /// </summary>
        public static BandScore WindSong()
        {
            var sc = NewLong("wind_song", "바람", 104, 0.55f, -18f);
            var chords = sc.Chords;
            chords.AddRange(Notation.Progression("C:4 F:4 Am:4 G:4", 0));
            chords.AddRange(Notation.Progression("C:4 F:4 C:4 G:4 Am:4 F:4 G:4 C:4", LongA));
            chords.AddRange(Notation.Progression("Am:4 F:4 C:4 G:4 Am:4 F:4 Dm:4 G:4", LongB));
            chords.AddRange(Notation.Progression("F:4 Em:4 Dm:4 G:4", LongBreak));
            chords.AddRange(Notation.Progression("C:4 F:4 C:4 G:4 Am:4 F:4 G:4 C:4", LongTop));
            chords.AddRange(Notation.Progression("F:4 C:4 Dm:2 G:2 C:4", LongOutro));

            // ---- 주선율: 피리. 가 = 원래 바람의 노래 가락 ----
            var mel = sc.Add(BandPart.Melody, Voice.Flute, 0.56f, 0.05f, 0.35f);
            Notation.Melody(mel, LongA, "C5:.5 E5:.5 G5:1 C6:1 G5:.5 E5:.5 | F5:1 A5:1 C6:1 A5:1 | G5:.5 E5:.5 C5:.5 E5:.5 G5:1 r:1 | D5:1 G5:1 B5:1 G5:1 | "
                                      + "A5:1 C6:.5 A5:.5 E5:1 C5:1 | F5:.5 A5:.5 C6:1 A5:1 F5:1 | G5:1 B5:1 D6:1 B5:1 | C6:2 r:2", 0.78f);
            Notation.Melody(mel, LongB, "E6:2 D6:1 C6:1 | C6:1.5 A5:.5 F5:2 | G5:1 C6:1 E6:1 D6:1 | D6:3 r:1 | "
                                      + "E6:2 D6:.5 C6:.5 A5:1 | C6:1 F6:1.5 E6:.5 C6:1 | D6:1 A5:1 F6:1 D6:1 | B5:2 D6:1 r:1", 0.8f);
            Notation.Melody(mel, LongBreak, "A5:4 | G5:4 | F5:2 A5:2 | B5:3 r:1", 0.6f);
            Notation.Melody(mel, LongTop, "C5:.5 E5:.5 G5:.5 C6:.5 E6:1 C6:1 | F6:1 E6:.5 C6:.5 A5:1 C6:1 | E6:.5 C6:.5 G5:.5 C6:.5 E6:1 G5:1 | D6:1 B5:1 G5:1 D6:1 | "
                                        + "E6:1 C6:.5 E6:.5 A5:1 C6:1 | C6:.5 A5:.5 F6:1 C6:1 A5:1 | B5:1 D6:1 G6:1 D6:1 | E6:3 r:1", 0.86f);
            Notation.Melody(mel, LongOutro, "A5:1 C6:1 F6:2 | E6:1 C6:1 G5:2 | F5:1 A5:1 B5:1 D6:1 | C6:3 r:1", 0.76f);
            mel.Add(LongEnd, 3, 84, 0.62f);

            // ---- 반짝이: 오르골 — 도입·나·다는 8분 오르내림, 가는 두 마디마다 스치는 돌풍, 절정은 16분 돌풍 ----
            var box = sc.Add(BandPart.Sparkle, Voice.MusicBox, 0.36f, 0.4f, 0.4f);
            foreach (var c in chords)
            {
                bool a = c.Beat >= LongA && c.Beat < LongB, top = c.Beat >= LongTop && c.Beat < LongOutro;
                if (!a && !top) { Arpeggio(box, c, 72, c.Beat < LongA || c.Beat >= LongBreak && c.Beat < LongTop ? 0.48f : 0.34f); continue; }
                int bar = (int)(c.Beat / 4);
                if (bar % 2 == 1) Gust(box, c, c.Beat + 2, top ? 0.46f : 0.42f);      // 마디 뒤 절반에 아래에서 위로
                else if (top) box.Add(c.Beat, 1.5, c.RootNear(84), 0.4f);             // 절정: 마디 첫 박에 반짝
                else box.Add(c.Beat + 3, 0.8, c.RootNear(79) + (c.Intervals.Length > 2 ? 7 : 0), 0.34f);
            }
            Notation.Melody(box, LongEnd, "C6:.25 E6:.25 G6:.5 C7:1.5", 0.42f);

            // ---- 화음: 하프 8분 오르내림 + 나·절정에 현악 ----
            var harp = sc.Add(BandPart.Harmony, Voice.Harp, 0.28f, -0.3f, 0.35f);
            var strings = sc.Add(BandPart.Harmony, Voice.Strings, 0.17f, -0.2f, 0.45f);
            foreach (var c in chords)
            {
                bool isBreak = c.Beat >= LongBreak && c.Beat < LongTop;
                if (c.Beat < 8 || isBreak) foreach (var m in c.Voicing(55)) harp.Add(c.Beat, c.Length - 0.1, m, 0.4f);
                else Arpeggio(harp, c, 48, 0.44f);
                if (c.Beat >= LongB) foreach (var m in c.Voicing(c.Beat >= LongTop && c.Beat < LongOutro ? 64 : 57)) strings.Add(c.Beat, c.Length - 0.05, m, isBreak ? 0.34f : 0.42f);
            }
            foreach (var m in new[] { 48, 55, 60, 64, 67 }) harp.Add(LongEnd, 3, m, 0.44f);
            foreach (var m in new[] { 60, 64, 67 }) strings.Add(LongEnd, 3, m, 0.4f);

            Unison(strings, mel, LongTop, LongOutro, 0.42f);

            // ---- 베이스: 가볍게 — 가 1박·2박 뒤 반, 나·절정은 옥타브를 살짝 넘김 ----
            var bass = sc.Add(BandPart.Bass, Voice.Bass, 0.64f, 0f, 0.1f);
            foreach (var c in chords)
            {
                if (c.Beat < 8) continue;
                int root = c.RootNear(36);
                if (c.Beat < LongA || c.Beat >= LongBreak && c.Beat < LongTop || c.Length < 4) { bass.Add(c.Beat, c.Length - 0.1, root, 0.64f); continue; }
                bass.Add(c.Beat, 1.4, root, 0.78f);
                bass.Add(c.Beat + 1.5, 0.9, root + 7, 0.54f);
                bass.Add(c.Beat + 2.5, 0.45, c.Beat >= LongB ? root + 12 : root, 0.56f);
                bass.Add(c.Beat + 3, 0.9, c.Beat >= LongTop ? WalkTo(root, ChordAt(chords, c.Beat + c.Length).RootNear(36)) : root + 7, 0.52f);
            }
            bass.Add(LongEnd, 3, 36, 0.72f);

            // ---- 리듬: 셰이커가 바람 소리(16분), 테 북 1박·2박 뒤 반, 절정에 킥·테두리 ----
            var shaker = sc.Add(BandPart.Rhythm, Voice.Shaker, 0.24f, 0.35f, 0.18f);
            var frame = sc.Add(BandPart.Rhythm, Voice.FrameDrum, 0.48f, -0.1f, 0.2f);
            var kick = sc.Add(BandPart.Rhythm, Voice.Kick, 0.74f, 0f, 0.05f);
            var rim = sc.Add(BandPart.Rhythm, Voice.Rim, 0.38f, 0.15f, 0.14f);
            for (int bar = 2; bar < LongEnd / 4; bar++)
            {
                double b0 = bar * 4;
                bool isBreak = b0 >= LongBreak && b0 < LongTop, top = b0 >= LongTop && b0 < LongOutro;
                for (int k = 0; k < 16; k++) // 마디 안에서 커졌다 작아지는 물결 = 바람
                    if (!isBreak || k % 2 == 0) shaker.Add(b0 + k * 0.25, 0.12, 72, (isBreak ? 0.18f : 0.24f) + 0.22f * (k < 8 ? k : 16 - k) / 8f);
                if (b0 + 4 == LongTop) { LiftRoll(frame, b0); continue; }
                if (IsPhraseEnd(b0)) { DrumFill(frame, b0, 0.6f); continue; }
                frame.Add(b0, 0.5, 45, isBreak ? 0.42f : 0.64f);
                if (isBreak) continue;
                frame.Add(b0 + 1.5, 0.4, 50, 0.42f);
                frame.Add(b0 + 2.5, 0.4, 45, 0.5f);
                if (b0 >= LongB) { rim.Add(b0 + 1, 0.3, 60, 0.56f); rim.Add(b0 + 3, 0.3, 60, 0.62f); }
                if (top) { kick.Add(b0, 0.5, 36, 0.84f); kick.Add(b0 + 2, 0.5, 36, 0.7f); kick.Add(b0 + 2.5, 0.4, 36, 0.46f); }
            }
            frame.Add(LongEnd, 1, 45, 0.66f);
            kick.Add(LongEnd, 1, 36, 0.76f);
            return sc;
        }

        /// <summary>
        /// "메아리" (C장조, 100 BPM, 36마디 ≈ 89초). 산골짜기에 대고 부르면 돌아오는 노래 — 부르고(리드) 쉬면 마림바와 베이스가 되받는다.
        /// 다는 베이스가 혼자 부르고 나머지가 되받는 자리(주인공 바꾸기), 절정에서는 쉬는 자리 없이 다 같이 부른다. 베이스 파트가 주인공이다.
        /// </summary>
        public static BandScore EchoSong()
        {
            var sc = NewLong("echo_song", "메아리", 100, 0.65f, -18f);
            var chords = sc.Chords;
            chords.AddRange(Notation.Progression("C:4 F:4 C:4 G:4", 0));
            chords.AddRange(Notation.Progression("C:4 F:4 C:4 G:4 C:4 F:4 G:4 C:4", LongA));
            chords.AddRange(Notation.Progression("Am:4 Em:4 F:4 G:4 Am:4 Em:4 F:4 G:4", LongB));
            chords.AddRange(Notation.Progression("Dm:4 Em:4 F:4 G:4", LongBreak));
            chords.AddRange(Notation.Progression("C:4 F:4 C:4 G:4 C:4 F:4 G:4 C:4", LongTop));
            chords.AddRange(Notation.Progression("F:4 C:4 G:4 C:4", LongOutro));

            // ---- 주선율: 리드. 가 = 원래 메아리 노래 가락(부르고 쉰다) ----
            var mel = sc.Add(BandPart.Melody, Voice.Reed, 0.54f, -0.05f, 0.35f);
            Notation.Melody(mel, LongA, "C5:.5 E5:.5 G5:.5 r:.5 C5:.5 E5:.5 G5:.5 r:.5 | A5:1 F5:1 r:2 | G5:.5 E5:.5 C6:.5 r:.5 G5:.5 E5:.5 C6:.5 r:.5 | B5:1 G5:1 r:2 | "
                                      + "C6:1 G5:1 C6:1 E6:1 | D6:1 C6:1 A5:1 F5:1 | G5:1 D5:1 B5:1 G5:1 | C6:2 r:2", 0.78f);
            Notation.Melody(mel, LongB, "A5:.5 C6:.5 E6:1 r:2 | G5:.5 B5:.5 E6:1 r:2 | A5:.5 C6:.5 F6:1 E6:1 C6:1 | D6:3 r:1 | "
                                      + "A5:.5 C6:.5 E6:1 r:2 | B5:.5 D6:.5 E6:1 r:2 | F6:1 E6:1 C6:1 A5:1 | B5:2 D6:1 r:1", 0.8f);
            Notation.Melody(mel, LongBreak, "r:2 D5:1 F5:1 | r:2 E5:1 G5:1 | r:2 F5:1 A5:1 | B5:3 r:1", 0.64f);
            Notation.Melody(mel, LongTop, "C5:.5 E5:.5 G5:1 C6:.5 G5:.5 E5:1 | A5:1 C6:1 F6:1 C6:1 | G5:.5 E5:.5 C6:1 E6:.5 D6:.5 C6:1 | B5:1 D6:1 G6:1 D6:1 | "
                                        + "E6:1 C6:1 G5:1 C6:1 | F6:1 E6:1 C6:1 A5:1 | B5:1 G5:1 D6:1 B5:1 | C6:3 r:1", 0.84f);
            Notation.Melody(mel, LongOutro, "A5:.5 C6:.5 F6:1 r:2 | G5:.5 C6:.5 E6:1 r:2 | B5:1 D6:1 G5:1 B5:1 | C6:3 r:1", 0.74f);
            mel.Add(LongEnd, 3, 72, 0.62f);

            // ---- 반짝이: 마림바 메아리 — 앞 가락을 두 박 뒤에 작게(오른쪽에서) 되받고, 한 번 더 아주 작게 ----
            var echo = sc.Add(BandPart.Sparkle, Voice.Marimba, 0.44f, 0.5f, 0.45f);
            Notation.Melody(echo, 0, "C5:.5 E5:.5 G5:1 C5:.5 E5:.5 G5:1 | A5:1 F5:1 A5:.5 F5:.5 C5:1 | G5:.5 E5:.5 C6:1 G5:.5 E5:.5 C6:1 | B5:1 G5:1 B5:.5 G5:.5 D5:1", 0.5f);
            Notation.Melody(echo, LongA + 6, "A5:.5 F5:.5 A5:.5 F5:.5", 0.46f);
            Notation.Melody(echo, LongA + 14, "B5:.5 G5:.5 B5:.5 G5:.5", 0.46f);
            Notation.Melody(echo, LongA + 16, "r:.5 E5:.5 r:.5 E5:.5 r:.5 E5:.5 r:.5 G5:.5 | r:.5 A5:.5 r:.5 A5:.5 r:.5 F5:.5 r:.5 C5:.5 | r:.5 B4:.5 r:.5 B4:.5 r:.5 D5:.5 r:.5 D5:.5", 0.34f);
            Notation.Melody(echo, LongA + 30, "G5:.5 C6:.5 E6:1", 0.46f);
            Notation.Melody(echo, LongB + 2, "A5:.5 C6:.5 E6:1", 0.48f);
            Notation.Melody(echo, LongB + 6, "G5:.5 B5:.5 E6:1", 0.48f);
            Notation.Melody(echo, LongB + 14, "B5:.5 D6:.5 G5:1", 0.44f);
            Notation.Melody(echo, LongB + 18, "A5:.5 C6:.5 E6:1", 0.48f);
            Notation.Melody(echo, LongB + 22, "B5:.5 D6:.5 E6:1", 0.48f);
            Notation.Melody(echo, LongB + 30, "D6:.5 B5:.5 G5:1", 0.44f);
            foreach (var c in chords)
                if (c.Beat >= LongTop && c.Beat < LongOutro)
                {
                    // 절정: 쉬지 않고 뒷박마다 화음 음을 찍어 물결처럼 받친다.
                    var v = c.Voicing(72);
                    for (int i = 0; i < 4; i++) echo.Add(c.Beat + i + 0.5, 0.4, v[i % v.Length], 0.42f);
                }
            Notation.Melody(echo, LongOutro + 2, "A5:.5 C6:.5 F6:1", 0.42f);
            Notation.Melody(echo, LongOutro + 6, "G5:.5 C6:.5 E6:1", 0.34f);
            Notation.Melody(echo, LongOutro + 13, "C6:.5 r:.5 G5:.5 r:.5 E5:.5 r:.5", 0.36f);
            Notation.Melody(echo, LongEnd + 1, "C6:1 C6:1", 0.26f);

            // ---- 화음: 패드가 골짜기 울림, 뜯는 현이 2·4박, 절정에 현악 ----
            var pad = sc.Add(BandPart.Harmony, Voice.Pad, 0.18f, -0.2f, 0.5f);
            var pluck = sc.Add(BandPart.Harmony, Voice.Pluck, 0.26f, -0.35f, 0.3f);
            var strings = sc.Add(BandPart.Harmony, Voice.Strings, 0.17f, -0.25f, 0.45f);
            foreach (var c in chords)
            {
                foreach (var m in c.Voicing(55)) pad.Add(c.Beat, c.Length - 0.05, m, 0.4f);
                bool isBreak = c.Beat >= LongBreak && c.Beat < LongTop;
                if (c.Beat >= LongA && !isBreak)
                    for (double b = c.Beat + 1; b < c.Beat + c.Length; b += 2)
                        foreach (var m in c.Voicing(60)) pluck.Add(b, 0.35, m, 0.46f);
                if (c.Beat >= LongTop && c.Beat < LongOutro) foreach (var m in c.Voicing(64)) strings.Add(c.Beat, c.Length - 0.05, m, 0.42f);
            }
            foreach (var m in new[] { 55, 60, 64, 67 }) pad.Add(LongEnd, 3, m, 0.44f);

            Unison(strings, mel, LongTop, LongOutro, 0.5f);

            // ---- 베이스: 가락이 쉬면 두 박짜리 대답(뿌리 → 3음 → 5음), 다에서는 주인공 ----
            var bass = sc.Add(BandPart.Bass, Voice.Bass, 0.74f, 0f, 0.14f);
            foreach (var c in chords)
            {
                if (c.Beat < 8 || c.Beat >= LongBreak && c.Beat < LongTop) continue;
                int root = c.RootNear(36);
                int bar = (int)(c.Beat / 4);
                bool answers = c.Beat >= LongA && c.Beat < LongA + 16 && bar % 2 == 1            // 가: 둘째·넷째 마디 뒤 절반
                    || c.Beat >= LongB && c.Beat < LongBreak && bar % 4 < 2                      // 나: 부르고 쉬는 마디
                    || c.Beat >= LongOutro && c.Beat < LongOutro + 8;
                bass.Add(c.Beat, 1.4, root, 0.8f);
                if (answers)
                {
                    bass.Add(c.Beat + 2, 0.45, root, 0.7f);
                    bass.Add(c.Beat + 2.5, 0.45, root + c.Intervals[1], 0.62f);
                    bass.Add(c.Beat + 3, 0.9, root + 7, 0.72f);
                }
                else
                {
                    bass.Add(c.Beat + 1.5, 0.45, root, 0.5f);
                    bass.Add(c.Beat + 2, 0.9, root + 7, 0.64f);
                    bass.Add(c.Beat + 3, 0.9, WalkTo(root, ChordAt(chords, c.Beat + c.Length).RootNear(36)), 0.52f);
                }
            }
            Notation.Melody(bass, LongBreak, "D3:.5 F3:.5 A3:1 r:2 | E3:.5 G3:.5 B3:1 r:2 | F3:.5 A3:.5 C4:1 r:2 | G2:.5 A2:.5 B2:.5 D3:.5 G3:1 G2:1", 0.84f);
            bass.Add(LongEnd, 3, 36, 0.76f);

            // ---- 리듬: 손북이 부름을 받쳐 띄엄띄엄, 나부터 째깍, 다는 손가락 튕기기만, 절정은 킥·테두리·셰이커 ----
            var kick = sc.Add(BandPart.Rhythm, Voice.Kick, 0.76f, 0f, 0.06f);
            var hand = sc.Add(BandPart.Rhythm, Voice.HandDrum, 0.48f, -0.15f, 0.3f);
            var snap = sc.Add(BandPart.Rhythm, Voice.Snap, 0.4f, 0.2f, 0.3f);
            var tick = sc.Add(BandPart.Rhythm, Voice.Tick, 0.22f, 0.3f, 0.12f);
            var shaker = sc.Add(BandPart.Rhythm, Voice.Shaker, 0.24f, 0.4f, 0.12f);
            for (int bar = 2; bar < LongEnd / 4; bar++)
            {
                double b0 = bar * 4;
                bool isBreak = b0 >= LongBreak && b0 < LongTop, top = b0 >= LongTop && b0 < LongOutro;
                if (b0 + 4 == LongTop) { LiftRoll(hand, b0); continue; }
                if (IsPhraseEnd(b0)) { DrumFill(hand, b0, 0.66f); continue; }
                snap.Add(b0 + 1, 0.3, 60, 0.6f);
                snap.Add(b0 + 3, 0.3, 60, 0.66f);
                if (isBreak) continue;
                kick.Add(b0, 0.5, 36, 0.84f);
                kick.Add(b0 + 2.5, 0.4, 36, 0.56f);
                hand.Add(b0 + 1.5, 0.3, 50, 0.44f);
                hand.Add(b0 + 3.5, 0.3, 45, 0.42f);
                if (b0 >= LongB) for (int k = 0; k < 8; k++) tick.Add(b0 + k * 0.5, 0.12, 84, k % 2 == 0 ? 0.42f : 0.26f);
                if (!top) continue;
                kick.Add(b0 + 1, 0.4, 36, 0.66f); kick.Add(b0 + 2, 0.4, 36, 0.66f); kick.Add(b0 + 3, 0.4, 36, 0.66f); // 박마다 쿵
                for (int k = 0; k < 8; k++) shaker.Add(b0 + k * 0.5, 0.2, 76, k % 2 == 1 ? 0.52f : 0.3f);
            }
            kick.Add(LongEnd, 1, 36, 0.84f);
            hand.Add(LongEnd + 1, 0.5, 45, 0.4f);
            hand.Add(LongEnd + 2, 0.5, 45, 0.24f);
            return sc;
        }

        // ---------- 세 곡이 같이 쓰는 작은 도구 ----------

        private static BandScore NewLong(string id, string titleKo, double bpm, float room, double rmsDb)
        {
            return new BandScore { Id = id, TitleKo = titleKo, Song = new Song { Key = "band_" + id, Bpm = bpm, Loop = false, RoomSize = room, TargetRmsDb = rmsDb, LengthBeats = LongEnd + 4 } };
        }

        /// <summary>다음 부분으로 넘어가는 마디인지(북 채움을 넣는 자리).</summary>
        private static bool IsPhraseEnd(double barStart)
        {
            double next = barStart + 4;
            return next == LongA || next == LongB || next == LongBreak || next == LongTop || next == LongOutro;
        }

        /// <summary>북 채움: 앞 절반은 평소처럼, 뒤 절반은 높은 북에서 낮은 북으로 굴려 다음 부분을 부른다.</summary>
        private static void DrumFill(Part drum, double barStart, float vel)
        {
            drum.Add(barStart, 0.4, 45, vel);
            drum.Add(barStart + 1, 0.3, 52, vel * 0.8f);
            Notation.Melody(drum, barStart + 2, "G3:.5 G3:.5 E3:.25 E3:.25 D3:.25 A2:.25", vel);
        }

        /// <summary>
        /// 절정 바로 앞 마디: 북을 4분 → 8분 → 16분으로 몰아 점점 크게 하고, 마지막 한 박은 비운다.
        /// 왜: 쌓아 올리다 숨을 멈춘 뒤 터져야 벅차오른다(사용자 12-22 "뽕맛"). 가락도 이 박은 쉰다.
        /// </summary>
        private static void LiftRoll(Part drum, double barStart)
        {
            drum.Add(barStart, 0.3, 45, 0.42f);
            for (int k = 0; k < 2; k++) drum.Add(barStart + 1 + k * 0.5, 0.25, 47, 0.5f + 0.06f * k);
            for (int k = 0; k < 4; k++) drum.Add(barStart + 2 + k * 0.25, 0.2, 50, 0.62f + 0.08f * k);
        }

        /// <summary>절정에서 주선율을 한 옥타브 아래로 함께 부른다(여럿이 합창하는 느낌으로 두껍게).</summary>
        private static void Unison(Part to, Part melody, double from, double until, float vel)
        {
            foreach (var n in melody.Notes)
                if (n.Beat >= from && n.Beat < until) to.Add(n.Beat, n.Length, n.Midi - 12, vel);
        }

        /// <summary>다음 뿌리로 걸어가는 길음(흰 건반만): 같은 뿌리면 5음 아래, 위로 가면 한 음 아래에서, 내려가면 한 음 위에서.</summary>
        private static int WalkTo(int root, int target)
        {
            if (target == root) return root + 7 > 47 ? root - 5 : root + 7;
            int step = target > root ? -1 : 1;
            int m = target + step;
            while (!IsWhiteKey(m)) m += step;
            return m;
        }

        private static bool IsWhiteKey(int midi)
        {
            int pc = midi % 12;
            return pc == 0 || pc == 2 || pc == 4 || pc == 5 || pc == 7 || pc == 9 || pc == 11;
        }

        /// <summary>돌풍: 화음 음을 16분음표로 아래에서 위로 두 박 동안 쓸어 올렸다가 내려놓는다.</summary>
        private static void Gust(Part p, ChordSpan c, double beat, float vel)
        {
            var v = c.Voicing(72);
            int[] order = { 0, 1, 2, 3, 4, 3, 2, 1 }; // 3부터는 한 옥타브 위
            for (int i = 0; i < 8; i++)
                p.Add(beat + i * 0.25, 0.5, v[order[i] % 3] + (order[i] >= 3 ? 12 : 0), vel * (0.7f + 0.3f * order[i] / 4f));
        }
    }
}
