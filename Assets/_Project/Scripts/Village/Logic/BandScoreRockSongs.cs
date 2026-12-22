// 역할: 하모니 밴드 완성곡 — 리듬이 뚜렷한 곡 다섯(새벽 질주·네온 반딧불·하늘 끝까지·풍요·달빛). BandScoreBook의 나머지 조각.
// 붙이는 곳: 없음 (엔진 없는 작곡 데이터). BandScoreBook.Get이 부르고, 미리듣기 도구("bandscore:<id>")가 WAV로 뽑는다.
// 왜: 사용자 소감(12-22) — 리듬게임인데 동요·민요 느낌이 많다. 달리는 빠르기, 후렴에서 확 터지는 가락, 기타·드럼 밴드 소리,
//     전자음과 춤 박자, 벅차고 희망찬 분위기를 원한다. 그래서 곡마다 "쌓기 → 한 박 멈춤 → 후렴"을 두 번 두고 두 번째 후렴이 더 크다.
// 음은 모두 C장조/가단조 음계 안(무대 곡 표 BandSong이 장음계 도수로 적기 때문).
using System.Collections.Generic;
using BrambleSong.Logic.Sound;

namespace BrambleSong.Logic
{
    public static partial class BandScoreBook
    {
        /// <summary>신나는 곡의 부분. 반주(북·베이스·기타·신스)는 부분마다 정해진 꼴로 치고, 가락과 화음은 곡마다 직접 쓴다.</summary>
        private enum Feel { Intro, Verse, Build, Chorus, Break, Final }

        /// <summary>
        /// 장단 갈래. 곡마다 하나씩 달라 서로 다른 느낌이 난다(사용자 12-22: 리듬감은 있되 폭풍 추격과 느낌이 같을 필요는 없다).
        /// Rock = 기타 8분 질주, Dance = 킥 박마다 + 뒷박 화음, Breakbeat = 엇박 북(드럼 앤 베이스) + 전자 피아노, Ska = 뒷박 찍기 + 걷는 베이스,
        /// City = 밤거리 산책 같은 느긋한 엇박 베이스 + 전자 피아노.
        /// </summary>
        private enum Groove { Rock, Dance, Breakbeat, Ska, City }

        private sealed class Section
        {
            public Feel Feel;
            public string Chords, Melody;
            public double From, Until;
            public Section(Feel feel, string chords, string melody) { Feel = feel; Chords = chords; Melody = melody; }
        }

        /// <summary>
        /// "새벽 질주" (C장조, 166 BPM, 52마디 ≈ 77초). 기타 밴드가 새벽길을 내달리는 희망찬 록.
        /// 짜임: 도입 4 → 가 8 → 쌓기 4 → 후렴 8 → 숨 4 → 쌓기 4 → 후렴 8 → 높인 후렴 8 → 마무리 4.
        /// </summary>
        public static BandScore DawnRush()
        {
            var sc = NewFast("dawn_rush", "새벽 질주", 166);
            const string hook = "C6:1.5 C6:.5 D6:.5 E6:1 C6:.5 | D6:1.5 D6:.5 E6:.5 D6:.5 B5:1 | G5:.5 B5:.5 E6:1.5 D6:.5 B5:1 | C6:1 B5:.5 A5:.5 E5:1 r:1 | "
                              + "C6:1.5 C6:.5 D6:.5 E6:1 C6:.5 | D6:1 G6:1 D6:.5 E6:.5 D6:1 | ";
            var parts = new[]
            {
                new Section(Feel.Intro, "F:4 G:4 Am:4 G:4", null),
                new Section(Feel.Verse, "C:4 G:4 Am:4 F:4 C:4 G:4 F:4 G:4",
                    "r:.5 E5:.5 E5:.5 D5:.5 E5:1 G5:1 | D5:1.5 C5:.5 D5:2 | r:.5 C5:.5 C5:.5 B4:.5 C5:1 E5:1 | A4:3 r:1 | "
                    + "r:.5 E5:.5 E5:.5 D5:.5 E5:1 G5:1 | B5:1.5 A5:.5 G5:1 D5:1 | A5:1 G5:.5 F5:.5 E5:.5 F5:.5 G5:1 | D5:2 r:2"),
                new Section(Feel.Build, "Am:4 Em:4 F:4 G:4",
                    "C5:1 C5:.5 D5:.5 E5:1 A5:1 | G5:1 G5:.5 F5:.5 E5:1 B5:1 | A5:.5 B5:.5 C6:1 A5:.5 C6:.5 D6:1 | D6:2 B5:1 r:1"),
                new Section(Feel.Chorus, "F:4 G:4 Em:4 Am:4 F:4 G:4 C:4 C:4", hook + "E6:1.5 D6:.5 C6:2 | C6:3 r:1"),
                new Section(Feel.Break, "Am:4 F:4 C:4 G:4", "E5:2 A5:2 | C6:2 A5:2 | G5:2 E5:2 | D5:3 r:1"),
                new Section(Feel.Build, "Am:4 Em:4 F:4 G:4",
                    "E5:1 E5:.5 G5:.5 A5:1 C6:1 | B5:1 B5:.5 A5:.5 G5:1 E6:1 | C6:.5 D6:.5 E6:1 C6:.5 E6:.5 F6:1 | D6:2 G6:1 r:1"),
                new Section(Feel.Chorus, "F:4 G:4 Em:4 Am:4 F:4 G:4 Am:4 G:4", hook + "E6:1 D6:.5 C6:.5 A5:1 C6:1 | D6:3 r:1"),
                new Section(Feel.Final, "F:4 G:4 Em:4 Am:4 F:4 G:4 C:4 C:4",
                    "F6:1 E6:.5 C6:.5 A5:.5 C6:.5 F6:1 | G6:1 F6:.5 D6:.5 B5:.5 D6:.5 G6:1 | G6:1.5 E6:.5 B5:.5 D6:.5 E6:1 | A6:1 G6:.5 E6:.5 C6:1 E6:1 | "
                    + "F6:1 E6:.5 C6:.5 A5:.5 C6:.5 F6:1 | D6:.5 E6:.5 G6:1 G6:.5 F6:.5 D6:1 | E6:1.5 D6:.5 E6:.5 G6:1.5 | C6:3 r:1"),
                new Section(Feel.Chorus, "F:4 G:4 C:4 C:4", "C6:1.5 C6:.5 D6:.5 E6:1 C6:.5 | D6:2 G6:2 | E6:1.5 D6:.5 C6:1 G5:1 | C6:3 r:1"),
            };
            Arrange(sc, parts, Groove.Rock, Voice.LeadGuitar, 0.46f, 60);
            // 도입: 신스가 후렴 가락을 미리 들려준다(나중에 터질 때 "그 가락이다" 하고 알아듣게).
            Notation.Melody(sc.Parts[BandPart.Sparkle][0], 0, "C6:1.5 C6:.5 D6:.5 E6:1 C6:.5 | D6:1.5 D6:.5 E6:.5 D6:.5 B5:1 | C6:1 B5:.5 A5:.5 E5:1 A5:1 | B5:.5 D6:.5 G6:2 r:1", 0.62f);
            return sc;
        }

        /// <summary>
        /// "네온 반딧불" (가단조, 138 BPM, 44마디 ≈ 78초). 반딧불이 네온 불빛처럼 번쩍이는 전자 춤곡.
        /// 짜임: 도입 4 → 가 8 → 쌓기 4 → 후렴 8 → 숨 4 → 쌓기 4 → 높인 후렴 8 → 마무리 4. 킥이 박마다, 화음은 뒷박마다 울려 몸이 들썩인다.
        /// </summary>
        public static BandScore NeonFirefly()
        {
            var sc = NewFast("neon_firefly", "네온 반딧불", 138);
            const string build = "D5:.5 F5:.5 A5:1 D5:.5 F5:.5 A5:1 | E5:.5 G5:.5 B5:1 E5:.5 G5:.5 B5:1 | F5:.5 A5:.5 C6:.5 A5:.5 F5:.5 A5:.5 C6:.5 F6:.5 | G5:.5 B5:.5 D6:.5 G6:.5 D6:1 r:1";
            var parts = new[]
            {
                new Section(Feel.Intro, "Am:4 F:4 C:4 G:4", null),
                new Section(Feel.Verse, "Am:4 F:4 C:4 G:4 Am:4 F:4 C:4 G:4",
                    "A5:.5 r:.5 A5:.5 C6:.5 B5:.5 A5:.5 E5:1 | F5:.5 r:.5 F5:.5 A5:.5 G5:.5 F5:.5 C5:1 | G5:.5 r:.5 G5:.5 C6:.5 B5:.5 G5:.5 E5:1 | D5:.5 G5:.5 B5:1 r:2 | "
                    + "A5:.5 r:.5 A5:.5 C6:.5 B5:.5 A5:.5 E6:1 | C6:.5 r:.5 C6:.5 A5:.5 G5:.5 A5:.5 F5:1 | E5:.5 G5:.5 C6:.5 G5:.5 E6:1 D6:1 | B5:2 r:2"),
                new Section(Feel.Build, "Dm:4 Em:4 F:4 G:4", build),
                new Section(Feel.Chorus, "F:4 G:4 Am:4 C:4 F:4 G:4 Am:4 Am:4",
                    "C6:.75 C6:.75 A5:.5 C6:.5 D6:.5 E6:1 | D6:.75 D6:.75 B5:.5 D6:.5 E6:.5 G6:1 | E6:.75 E6:.75 C6:.5 A5:.5 C6:.5 E6:1 | G6:1 E6:.5 D6:.5 C6:1 r:1 | "
                    + "C6:.75 C6:.75 A5:.5 C6:.5 D6:.5 E6:1 | D6:.75 D6:.75 B5:.5 G6:.5 F6:.5 D6:1 | E6:1 C6:.5 D6:.5 E6:.5 D6:.5 C6:1 | A5:3 r:1"),
                new Section(Feel.Break, "Am:4 F:4 C:4 G:4", "E5:2 C5:2 | A5:3 C6:1 | G5:2 E5:2 | D5:3 r:1"),
                new Section(Feel.Build, "Dm:4 Em:4 F:4 G:4", build),
                new Section(Feel.Final, "F:4 G:4 Am:4 C:4 F:4 G:4 Am:4 Am:4",
                    "F6:.75 F6:.75 E6:.5 C6:.5 E6:.5 F6:1 | G6:.75 G6:.75 F6:.5 D6:.5 F6:.5 G6:1 | A6:.75 A6:.75 G6:.5 E6:.5 C6:.5 E6:1 | G6:1 E6:.5 D6:.5 C6:1 E6:1 | "
                    + "F6:.75 F6:.75 E6:.5 C6:.5 E6:.5 F6:1 | G6:.75 G6:.75 D6:.5 B5:.5 D6:.5 G6:1 | E6:1 C6:.5 D6:.5 E6:.5 G6:.5 E6:1 | A5:3 r:1"),
                new Section(Feel.Chorus, "F:4 G:4 Am:4 Am:4", "C6:.75 C6:.75 A5:.5 C6:.5 D6:.5 E6:1 | D6:.75 D6:.75 B5:.5 D6:.5 E6:.5 G6:1 | E6:1 C6:.5 B5:.5 A5:2 | A5:3 r:1"),
            };
            Arrange(sc, parts, Groove.Dance, Voice.SynthLead, 0.52f, 57);
            var pluck = sc.Parts[BandPart.Sparkle][0];
            for (int k = 0; k < 4; k++) Sixteenths(pluck, ChordAt(sc.Chords, k * 4), 0.3f + 0.06f * k); // 도입: 멀리서 불빛이 다가오듯 점점 크게
            return sc;
        }

        /// <summary>
        /// "하늘 끝까지" (C장조, 174 BPM, 56마디 ≈ 79초). 쪼개지는 엇박 북(드럼 앤 베이스) 위로 전자 피아노와 신스가 날아오르는 가장 빠른 곡.
        /// 짜임: 도입 4 → 가 8 → 쌓기 4 → 후렴 8 → 가' 8(반은 숨 고르듯) → 쌓기 4 → 후렴 8 → 높인 후렴 8 → 마무리 4.
        /// </summary>
        public static BandScore SkyHigh()
        {
            var sc = NewFast("sky_high", "하늘 끝까지", 174);
            const string build = "F5:1 A5:1 D6:1 C6:.5 A5:.5 | G5:1 B5:1 E6:1 D6:.5 B5:.5 | A5:.5 C6:.5 F6:1 E6:.5 C6:.5 A5:1 | B5:.5 D6:.5 G6:2 r:1";
            const string chorusCh = "C:4 G:4 Am:4 F:4 C:4 G:4 F:2 G:2 C:4";
            const string chorus = "E6:1.5 D6:.5 C6:1 G5:1 | D6:1.5 C6:.5 B5:1 G5:1 | C6:1 D6:.5 E6:.5 A5:1 C6:1 | F6:1.5 E6:.5 C6:2 | "
                                + "E6:1.5 D6:.5 C6:1 G6:1 | D6:1 B5:.5 D6:.5 G6:2 | F6:.5 E6:.5 C6:1 D6:.5 E6:.5 G6:1 | C6:3 r:1";
            const string verseEnd = "A5:1 E5:.5 E5:.5 A5:.5 B5:.5 C6:1 | D6:.5 C6:.5 A5:1 F5:2 | E5:.5 G5:.5 C6:1 D6:.5 C6:.5 G5:1 | D6:3 r:1";
            var parts = new[]
            {
                new Section(Feel.Intro, "C:4 G:4 Am:4 F:2 G:2", null),
                new Section(Feel.Verse, "Am:4 F:4 C:4 G:4 Am:4 F:4 C:4 G:4",
                    "A5:1 E5:.5 E5:.5 A5:.5 B5:.5 C6:1 | B5:.5 A5:.5 F5:1 A5:2 | G5:1 E5:.5 E5:.5 G5:.5 A5:.5 C6:1 | B5:2 G5:1 r:1 | " + verseEnd),
                new Section(Feel.Build, "Dm:4 Em:4 F:4 G:4", build),
                new Section(Feel.Chorus, chorusCh, chorus),
                new Section(Feel.Break, "Am:4 F:4 C:4 G:4", "C6:2 B5:1 A5:1 | C6:1 A5:1 F5:2 | E5:1 G5:1 C6:1 E6:1 | D6:3 r:1"),
                new Section(Feel.Verse, "Am:4 F:4 C:4 G:4", verseEnd),
                new Section(Feel.Build, "Dm:4 Em:4 F:4 G:4", build),
                new Section(Feel.Chorus, chorusCh, chorus),
                new Section(Feel.Final, "F:4 G:4 Em:4 Am:4 F:4 G:4 C:4 C:4",
                    "F6:1.5 G6:.5 A6:1 F6:1 | G6:1.5 F6:.5 D6:1 B5:1 | G6:1 E6:.5 B5:.5 E6:1 G6:1 | A6:1.5 G6:.5 E6:1 C6:1 | "
                    + "F6:1.5 G6:.5 A6:1 F6:1 | G6:1 D6:.5 G6:.5 B6:1 G6:1 | G6:1.5 E6:.5 C6:.5 D6:.5 E6:1 | C6:3 r:1"),
                new Section(Feel.Chorus, "C:4 G:4 F:2 G:2 C:4", "E6:1.5 D6:.5 C6:1 G5:1 | D6:1 B5:.5 D6:.5 G6:2 | F6:1 E6:1 D6:1 G6:1 | C6:3 r:1"),
            };
            Arrange(sc, parts, Groove.Breakbeat, Voice.SynthLead, 0.54f, 60);
            Notation.Melody(sc.Parts[BandPart.Sparkle][0], 0, "E6:1.5 D6:.5 C6:1 G5:1 | D6:1.5 C6:.5 B5:1 G5:1 | C6:1 D6:.5 E6:.5 A5:1 C6:1 | F6:1 E6:.5 D6:.5 G6:1 r:1", 0.62f);
            return sc;
        }

        /// <summary>
        /// "풍요" (C장조, 144 BPM, 48마디 ≈ 82초). 예전 8마디 풍요의 통통 튀는 가락을 뒷박에 맞춰 뛰노는 스카로 바꿔 썼다.
        /// 짜임: 도입 4 → 가 8(원래 가락) → 쌓기 4 → 후렴 8 → 숨 4 → 쌓기 4 → 후렴 8 → 원래 가락을 높여 다 같이 8.
        /// </summary>
        public static BandScore PlentyRock()
        {
            var sc = NewFast("plenty_song", "풍요", 144);
            const string build = "E5:.5 r:.5 E5:.5 A5:.5 C6:1 B5:1 | B5:.5 r:.5 B5:.5 G5:.5 E5:2 | F5:.5 A5:.5 C6:.5 A5:.5 D6:1 C6:1 | B5:.5 D6:.5 G6:2 r:1";
            const string chorusCh = "F:4 C:4 G:4 Am:4 F:4 C:4 G:4 C:4";
            const string chorus = "A5:.5 C6:.5 F6:.5 C6:.5 A5:1 C6:1 | G5:.5 C6:.5 E6:.5 C6:.5 G5:1 E6:1 | D6:.5 B5:.5 G5:.5 B5:.5 D6:1 G6:1 | E6:1.5 D6:.5 C6:1 r:1 | "
                                + "A5:.5 C6:.5 F6:.5 C6:.5 A5:1 C6:1 | G5:.5 C6:.5 E6:.5 G6:.5 E6:1 C6:1 | D6:1 B5:.5 D6:.5 G6:1 D6:1 | C6:3 r:1";
            var parts = new[]
            {
                new Section(Feel.Intro, "C:4 Am:4 F:4 G:4", null),
                new Section(Feel.Verse, "C:4 Am:4 F:4 G:4 C:4 Am:4 G:4 C:4",
                    "C5:.5 r:.5 C5:.5 E5:.5 G5:.5 r:.5 G5:1 | A5:.5 r:.5 A5:.5 G5:.5 E5:1 r:1 | F5:.5 r:.5 F5:.5 A5:.5 C6:.5 r:.5 A5:1 | G5:1 D5:1 G5:1 B5:1 | "
                    + "C6:.5 r:.5 C6:.5 B5:.5 G5:.5 r:.5 E5:1 | C5:.5 r:.5 E5:.5 G5:.5 A5:1 r:1 | B5:1 G5:1 D5:1 E5:1 | C5:2 r:2"),
                new Section(Feel.Build, "Am:4 Em:4 F:4 G:4", build),
                new Section(Feel.Chorus, chorusCh, chorus),
                new Section(Feel.Break, "F:4 C:4 Dm:4 G:4", "A5:2 F5:2 | G5:2 E5:2 | F5:2 A5:2 | D6:3 r:1"),
                new Section(Feel.Build, "Am:4 Em:4 F:4 G:4", build),
                new Section(Feel.Chorus, chorusCh, chorus),
                new Section(Feel.Final, "C:4 Am:4 F:4 G:4 C:4 Am:4 G:4 C:4",
                    "C6:.5 r:.5 C6:.5 E6:.5 G6:1 G6:1 | A6:.5 r:.5 A6:.5 G6:.5 E6:2 | F6:.5 r:.5 F6:.5 A6:.5 F6:1 C6:1 | D6:1 B5:1 G5:1 D6:1 | "
                    + "E6:.5 r:.5 E6:.5 D6:.5 C6:1 G5:1 | C6:.5 r:.5 E6:.5 G6:.5 A6:1 E6:1 | G6:1 D6:1 B5:1 D6:1 | C6:3 r:1"),
            };
            Arrange(sc, parts, Groove.Ska, Voice.Reed, 0.66f, 60);
            Notation.Melody(sc.Parts[BandPart.Sparkle][0], 0, "C6:.5 r:.5 C6:.5 E6:.5 G6:.5 r:.5 G6:1 | A6:.5 r:.5 A6:.5 G6:.5 E6:1 r:1 | F6:.5 r:.5 F6:.5 A6:.5 F6:.5 r:.5 C6:1 | D6:1 B5:1 G6:1 r:1", 0.6f);
            return sc;
        }

        /// <summary>
        /// "달빛" (가단조, 108 BPM, 40마디 ≈ 91초). 예전 8마디 달빛의 가락을, 달 뜬 밤길을 걷는 듯한 도시 밤 노래(시티 팝풍)로 바꿔 썼다.
        /// 왜: 느린 자장가는 "달빛 자장가"가 이미 있다. 이 곡은 엇박 베이스와 색소폰 같은 가락으로 고개가 끄덕여지게 한다.
        /// 짜임: 도입 4 → 가 8(원래 가락) → 쌓기 4 → 후렴 8 → 숨 4(원래 가락 첫 줄) → 높인 후렴 8 → 마무리 4.
        /// </summary>
        public static BandScore MoonDrive()
        {
            var sc = NewFast("moon_song", "달빛", 108);
            const string chorusCh = "F:4 G:4 Em7:4 Am7:4 F:4 G:4 Am7:4 Am7:4";
            const string old = "A5:1 C6:1 E6:2 | C6:1 A5:1 F5:2 | G5:1 E5:1 G5:.5 C6:1.5 | ";
            var parts = new[]
            {
                new Section(Feel.Intro, "Am7:4 F:4 C:4 G:4", null),
                new Section(Feel.Verse, "Am7:4 F:4 C:4 G:4 Am7:4 F:4 G:4 Am7:4",
                    old + "B5:1.5 G5:.5 D5:2 | A5:1 C6:1 E6:1 D6:.5 C6:.5 | A5:2 F5:1 A5:1 | G5:1 B5:1 D6:1 B5:1 | A5:2 r:2"),
                new Section(Feel.Build, "Dm7:4 Em7:4 F:4 G:4",
                    "D5:.5 F5:.5 A5:1 C6:1 A5:1 | E5:.5 G5:.5 B5:1 D6:1 B5:1 | F5:.5 A5:.5 C6:1 E6:1 C6:1 | D6:2 G5:1 r:1"),
                new Section(Feel.Chorus, chorusCh,
                    "E6:1.5 C6:.5 A5:1 C6:1 | D6:1.5 B5:.5 G5:1 B5:1 | B5:.5 D6:.5 E6:1 D6:.5 B5:.5 G5:1 | C6:1 A5:.5 C6:.5 E6:2 | "
                    + "F6:1.5 E6:.5 C6:1 A5:1 | G6:1.5 F6:.5 D6:1 B5:1 | C6:.5 B5:.5 A5:1 E6:1 C6:1 | A5:3 r:1"),
                new Section(Feel.Break, "Am:4 F:4 C:4 G:4", old + "B5:1.5 G5:.5 D5:1 r:1"),
                new Section(Feel.Final, chorusCh,
                    "A6:1.5 G6:.5 E6:1 C6:1 | G6:1.5 F6:.5 D6:1 B5:1 | E6:.5 G6:.5 B5:1 D6:1 E6:1 | C6:1 E6:1 A6:2 | "
                    + "A6:1.5 G6:.5 F6:1 C6:1 | D6:.5 G6:.5 F6:1 D6:1 B5:1 | C6:.5 D6:.5 E6:1 C6:1 B5:1 | A5:3 r:1"),
                new Section(Feel.Chorus, "F:4 G:4 Am7:4 Am7:4", "E6:1.5 C6:.5 A5:1 C6:1 | D6:1 B5:1 G5:1 B5:1 | C6:1 B5:1 A5:2 | A5:3 r:1"),
            };
            Arrange(sc, parts, Groove.City, Voice.Reed, 0.62f, 57);
            Notation.Melody(sc.Parts[BandPart.Sparkle][0], 0, "E6:1.5 C6:.5 A5:1 C6:1 | A5:1 C6:1 F6:2 | E6:1 G6:1 E6:1 C6:1 | D6:3 r:1", 0.5f);
            return sc;
        }

        // ---------- 신나는 곡이 같이 쓰는 반주 ----------

        private static BandScore NewFast(string id, string titleKo, double bpm)
        {
            return new BandScore { Id = id, TitleKo = titleKo, Song = new Song { Key = "band_" + id, Bpm = bpm, Loop = false, RoomSize = 0.3f, TargetRmsDb = -16f } };
        }

        /// <summary>곡 하나의 반주 악기들(부분마다 다시 찾지 않게 묶어 둔다).</summary>
        private sealed class Backline
        {
            public Groove Groove;
            public int ChordBase;
            public Part Bass, Spark, Pad, Stab, GuitarL, GuitarR;
        }

        /// <summary>부분 목록을 이어 다섯 파트를 채운다. 장단 갈래마다 악기와 치는 꼴이 다르다.</summary>
        private static void Arrange(BandScore sc, Section[] parts, Groove groove, Voice lead, float leadGain, int chordBase)
        {
            var chords = sc.Chords;
            double at = 0;
            bool synthBass = groove == Groove.Dance || groove == Groove.Breakbeat;
            var mel = sc.Add(BandPart.Melody, lead, leadGain, 0.03f, 0.22f);
            var line = new Backline { Groove = groove, ChordBase = chordBase };
            line.Bass = sc.Add(BandPart.Bass, synthBass ? Voice.SynthBass : Voice.Bass, synthBass ? 0.72f : 0.46f, 0f, 0.03f);
            line.Spark = groove == Groove.Ska ? sc.Add(BandPart.Sparkle, Voice.Marimba, 0.5f, 0.3f, 0.2f) : sc.Add(BandPart.Sparkle, Voice.SynthPluck, 0.55f, 0.3f, 0.3f);
            line.Pad = sc.Add(BandPart.Harmony, Voice.Pad, 0.26f, -0.1f, 0.4f);
            // 화음 찍는 악기: 록·춤곡은 톱니 신스, 엇박 북은 전자 피아노, 스카는 전자 오르간.
            line.Stab = groove == Groove.Breakbeat || groove == Groove.City ? sc.Add(BandPart.Harmony, Voice.EPiano, 0.25f, -0.15f, 0.25f)
                : groove == Groove.Ska ? sc.Add(BandPart.Harmony, Voice.ElectricOrgan, 0.24f, -0.3f, 0.15f)
                : sc.Add(BandPart.Harmony, Voice.SuperSaw, groove == Groove.Rock ? 0.16f : 0.3f, 0f, 0.25f);
            if (groove == Groove.Rock)
            {
                // 기타 두 대를 왼쪽·오른쪽에 벌려 세운다(음마다 난수가 달라 두 사람이 치는 듯 넓게 들린다).
                line.GuitarL = sc.Add(BandPart.Harmony, Voice.PowerGuitar, 0.3f, -0.75f, 0.1f);
                line.GuitarR = sc.Add(BandPart.Harmony, Voice.PowerGuitar, 0.3f, 0.75f, 0.1f);
            }
            var chorus = sc.Add(BandPart.Harmony, Voice.Strings, 0.36f, 0.1f, 0.4f);
            var drums = new DrumKit(sc, groove);

            foreach (var s in parts)
            {
                s.From = at;
                var ch = Notation.Progression(s.Chords, at);
                chords.AddRange(ch);
                s.Until = at = ch[ch.Count - 1].Beat + ch[ch.Count - 1].Length;
                bool big = IsBig(s);
                float melVel = big ? 0.88f : s.Feel == Feel.Break ? 0.64f : s.Feel == Feel.Build ? 0.78f : 0.76f;
                if (s.Melody != null) Notation.Melody(mel, s.From, s.Melody, melVel);
                if (big) Unison(chorus, mel, s.From, s.Until, 0.5f); // 후렴은 한 옥타브 아래로 함께 부른다
                drums.Play(s);
                foreach (var c in ch) Backing(line, s, c, ChordAfter(ch, c));
            }
            sc.Song.LengthBeats = at + 4;

            // 끝맺음: 모두 함께 한 번 "쾅" 치고 울린다.
            var end = chords[chords.Count - 1];
            mel.Add(at, 2.5, end.RootNear(72), 0.8f);
            line.Bass.Add(at, 2.5, end.RootNear(33), 0.85f);
            foreach (var m in end.Voicing(chordBase)) line.Stab.Add(at, 2.5, m, 0.6f);
            if (line.GuitarL != null) { line.GuitarL.Add(at, 2.5, end.RootNear(40), 0.7f); line.GuitarR.Add(at, 2.5, end.RootNear(40), 0.7f); }
            Notation.Melody(line.Spark, at, end.Intervals[1] == 3 ? "A5:.25 C6:.25 E6:.25 A6:1" : "C6:.25 E6:.25 G6:.25 C7:1", 0.5f);
            drums.Hit(at);
        }

        private static bool IsBig(Section s) { return s.Feel == Feel.Chorus || s.Feel == Feel.Final; }

        private static ChordSpan ChordAfter(List<ChordSpan> list, ChordSpan c)
        {
            foreach (var x in list) if (x.Beat > c.Beat + 1e-6) return x;
            return c;
        }

        /// <summary>화음 하나 동안의 베이스·기타·찍는 화음·반짝이.</summary>
        private static void Backing(Backline k, Section s, ChordSpan c, ChordSpan next)
        {
            var v = c.Voicing(k.ChordBase);
            bool big = IsBig(s);
            if (s.Feel == Feel.Break)
            {
                k.Bass.Add(c.Beat, c.Length - 0.1, c.RootNear(33), 0.6f);
                foreach (var m in v) k.Pad.Add(c.Beat, c.Length - 0.05, m, 0.6f);
                Arpeggio(k.Spark, c, 60, 0.42f);
                return;
            }
            // 쌓기의 마지막 한 박은 모두 멈춘다 → 후렴이 터지는 느낌.
            double end = c.Beat + c.Length - (s.Feel == Feel.Build && c.Beat + c.Length >= s.Until ? 1 : 0);
            float grow = (float)((c.Beat - s.From) / (s.Until - s.From)); // 부분 안에서 얼마나 왔나(쌓기에서 점점 크게)

            if (s.Feel != Feel.Intro || c.Beat >= 8) BassLine(k, s, c, next, end, grow);
            if (k.GuitarL != null && (s.Feel != Feel.Intro || c.Beat >= 8)) Guitars(k, s, c, end, grow);

            if (s.Feel == Feel.Build)
            {
                foreach (var m in v) k.Pad.Add(c.Beat, end - c.Beat - 0.05, m, 0.4f + 0.4f * grow);
                for (double b = c.Beat; b < end - 1e-6; b += 0.5)
                {
                    k.Spark.Add(b, 0.4, v[(int)(b * 2) % v.Length] + 12, 0.36f + 0.2f * grow);
                    foreach (var m in v) k.Stab.Add(b, 0.3, m, 0.3f + 0.4f * grow); // 8분으로 조여 간다
                }
                return;
            }
            Stabs(k, s, c, v, end);
            if (!big || s.Feel == Feel.Final) foreach (var m in v) k.Pad.Add(c.Beat, c.Length - 0.05, big ? m + 12 : m, big ? 0.5f : 0.42f);

            if (big && (k.Groove == Groove.Dance || k.Groove == Groove.Breakbeat)) Sixteenths(k.Spark, c, 0.44f);
            else if (big) Arpeggio(k.Spark, c, k.Groove == Groove.Ska ? 60 : 72, 0.46f);
            else if (s.Feel == Feel.Verse) for (double b = c.Beat + 0.5; b < end - 1e-6; b += 1) k.Spark.Add(b, 0.3, v[(int)b % v.Length] + 12, 0.34f);
        }

        private static void BassLine(Backline k, Section s, ChordSpan c, ChordSpan next, double end, float grow)
        {
            int root = c.RootNear(33);
            bool big = IsBig(s);
            float vel = big ? 0.82f : s.Feel == Feel.Build ? 0.55f + 0.25f * grow : 0.64f;
            if (k.Groove == Groove.Breakbeat && s.Feel != Feel.Build)
            {
                // 북이 잘게 쪼개지는 대신 베이스는 길게 미끄러진다(1박, 2박 뒤 반의 앞, 4박).
                if (c.Length < 4) { k.Bass.Add(c.Beat, c.Length - 0.1, root, vel); return; }
                k.Bass.Add(c.Beat, 1.4, root, vel);
                k.Bass.Add(c.Beat + 1.5, 0.9, root, vel * 0.85f);
                k.Bass.Add(c.Beat + 2.5, 0.9, root + 12, vel * 0.8f);
                k.Bass.Add(c.Beat + 3.5, 0.42, root + 7, vel * 0.8f);
                return;
            }
            if (k.Groove == Groove.City && s.Feel != Feel.Build)
            {
                // 엇박 베이스: 1박 길게, 2박 뒤 반에 옥타브로 튀고, 3박 뒤 반에서 다음 마디로 민다.
                k.Bass.Add(c.Beat, 1.2, root, vel);
                k.Bass.Add(c.Beat + 1.5, 0.4, root + 12, vel * 0.8f);
                k.Bass.Add(c.Beat + 2, 0.4, root, vel * 0.7f);
                k.Bass.Add(c.Beat + 2.5, 0.9, root, vel * 0.9f);
                k.Bass.Add(c.Beat + 3.5, 0.4, root + 7, vel * 0.75f);
                return;
            }
            if (k.Groove == Groove.Ska && s.Feel != Feel.Build)
            {
                // 걷는 베이스: 뿌리 → 3음 → 5음 → 다음 뿌리로 가는 길음.
                int target = next.RootNear(33);
                int[] walk = { root, root + c.Intervals[1], root + 7, target == root ? root + c.Intervals[1] : WalkTo(root, target) };
                for (int i = 0; i < 4 && c.Beat + i < end - 1e-6; i++) k.Bass.Add(c.Beat + i, 0.8, walk[i], i == 0 ? vel : vel * 0.82f);
                return;
            }
            for (double b = c.Beat; b < end - 1e-6; b += 0.5)
            {
                bool off = b - System.Math.Floor(b) > 0.4;
                // 춤곡 후렴은 킥이 앞박, 베이스가 뒷박을 맡아 번갈아 밀고 당긴다. 그 밖은 8분으로 달린다.
                if (k.Groove == Groove.Dance && big) k.Bass.Add(b, off ? 0.42 : 0.2, off ? root + 12 : root, off ? 0.86f : 0.5f);
                else k.Bass.Add(b, 0.42, big && (b - c.Beat) % 4 >= 3 && off ? root + 12 : root, off ? vel * 0.8f : vel);
            }
        }

        private static void Guitars(Backline k, Section s, ChordSpan c, double end, float grow)
        {
            int root = c.RootNear(40);
            if (IsBig(s))
            {
                // 후렴: 길게 울리는 파워 코드를 1박과 2박 뒤 반에서 긁고(당김), 4박은 8분으로 몰아친다.
                foreach (var g in new[] { k.GuitarL, k.GuitarR })
                {
                    g.Add(c.Beat, 1.44, root, 0.8f);
                    if (c.Length < 4) continue;
                    g.Add(c.Beat + 1.5, 1.44, root, 0.74f);
                    g.Add(c.Beat + 3, 0.44, root, 0.7f);
                    g.Add(c.Beat + 3.5, 0.44, root, 0.74f);
                }
                return;
            }
            // 가·쌓기: 손바닥으로 막고 8분으로 잘게(힘을 모으는 소리). 한 음은 0.2초보다 짧아야 막은 소리가 난다.
            for (double b = c.Beat; b < end - 1e-6; b += 0.5)
                ((int)(b * 2) % 2 == 0 ? k.GuitarL : k.GuitarR).Add(b, 0.3, root, s.Feel == Feel.Build ? 0.5f + 0.35f * grow : 0.5f);
        }

        /// <summary>화음 찍기: 장단의 성격이 가장 잘 드러나는 자리.</summary>
        private static void Stabs(Backline k, Section s, ChordSpan c, int[] v, double end)
        {
            bool big = IsBig(s);
            switch (k.Groove)
            {
                case Groove.Rock:
                    if (big) foreach (var m in v) k.Stab.Add(c.Beat, c.Length - 0.05, m, 0.6f);
                    break;
                case Groove.Dance:
                    if (!big) break;
                    foreach (var m in v)
                    {
                        k.Stab.Add(c.Beat, 0.2, m, 0.55f);
                        for (double b = c.Beat + 0.5; b < end - 1e-6; b += 1) k.Stab.Add(b, 0.4, m, 0.85f); // 뒷박 "읏-짜"
                    }
                    break;
                case Groove.Breakbeat:
                    // 전자 피아노 3+3+2: 엇갈린 자리를 짚어 북과 맞물린다.
                    foreach (double at in new[] { 0, 1.5, 3 })
                        if (c.Beat + at < end - 1e-6) foreach (var m in v) k.Stab.Add(c.Beat + at, at == 3 ? 0.8 : 1.2, m, big ? 0.72f : 0.46f);
                    break;
                case Groove.City:
                    foreach (double at in new[] { 0.5, 1.5, 3 })
                        if (c.Beat + at < end - 1e-6) foreach (var m in v) k.Stab.Add(c.Beat + at, at == 1.5 ? 1.2 : 0.4, m, big ? 0.8f : 0.6f);
                    break;
                case Groove.Ska:
                    for (double b = c.Beat + 0.5; b < end - 1e-6; b += 1) foreach (var m in v) k.Stab.Add(b, 0.22, m, big ? 0.85f : 0.66f);
                    break;
            }
        }

        /// <summary>화음을 16분음표로 돌린다(전자 춤곡의 반짝이는 물결).</summary>
        private static void Sixteenths(Part p, ChordSpan c, float vel)
        {
            var v = c.Voicing(69);
            int[] order = { 0, 1, 2, 3, 2, 1, 2, 1 };
            int steps = (int)(c.Length * 4);
            for (int i = 0; i < steps; i++)
            {
                int k = order[i % 8];
                p.Add(c.Beat + i * 0.25, 0.22, v[k % 3] + (k >= 3 ? 12 : 0), i % 4 == 0 ? vel : vel * 0.75f);
            }
        }

        /// <summary>드럼 세트(킥·작은북·하이햇·크래시). 부분마다 치는 꼴이 다르다.</summary>
        private sealed class DrumKit
        {
            private readonly Part kick, snare, hat, crash;
            private readonly Groove groove;

            public DrumKit(BandScore sc, Groove groove)
            {
                this.groove = groove;
                kick = sc.Add(BandPart.Rhythm, Voice.Kick, 0.9f, 0f, 0.03f);
                snare = sc.Add(BandPart.Rhythm, Voice.Snare, 0.95f, 0.05f, 0.16f);
                hat = sc.Add(BandPart.Rhythm, Voice.HiHat, 0.75f, 0.3f, 0.05f);
                crash = sc.Add(BandPart.Rhythm, Voice.Crash, 0.55f, -0.25f, 0.2f);
            }

            public void Hit(double beat)
            {
                kick.Add(beat, 0.5, 36, 1f);
                snare.Add(beat, 0.3, 60, 0.8f);
                crash.Add(beat, 1, 60, 0.85f);
            }

            public void Play(Section s)
            {
                bool dance = groove == Groove.Dance;
                int bars = (int)System.Math.Round((s.Until - s.From) / 4);
                bool big = s.Feel == Feel.Chorus || s.Feel == Feel.Final;
                if (big) crash.Add(s.From, 1, 60, 0.9f);
                if (big && bars > 4) crash.Add(s.From + 16, 1, 60, 0.7f);
                for (int bar = 0; bar < bars; bar++)
                {
                    double b0 = s.From + bar * 4;
                    bool last = bar == bars - 1;
                    if (s.Feel == Feel.Build)
                    {
                        // 쌓기: 킥 박마다, 작은북이 4분 → 8분 → 16분으로 촘촘해지고 마지막 한 박은 멈춘다.
                        double step = bar < bars - 2 ? 1 : last ? 0.25 : 0.5;
                        double until = last ? 3 : 4;
                        for (double b = 0; b < until; b += 1) kick.Add(b0 + b, 0.4, 36, 0.75f);
                        for (double b = 0; b < until - 1e-6; b += step) snare.Add(b0 + b, 0.2, 60, 0.32f + 0.5f * (float)((bar * 4 + b) / (bars * 4)));
                        continue;
                    }
                    if (s.Feel == Feel.Break)
                    {
                        for (int k = 0; k < 4; k++) hat.Add(b0 + k, 0.1, 42, 0.4f);
                        if (last) for (int k = 0; k < 4; k++) snare.Add(b0 + 3 + k * 0.25, 0.15, 60, 0.35f + 0.1f * k);
                        continue;
                    }
                    if (s.Feel == Feel.Intro && bar < 2)
                    {
                        for (int k = 0; k < 8; k++) hat.Add(b0 + k * 0.5, 0.1, 42, k % 2 == 0 ? 0.6f : 0.4f);
                        if (bar == 0 || dance) for (int k = 0; k < 4; k += dance ? 1 : 4) kick.Add(b0 + k, 0.5, 36, 0.75f);
                        continue;
                    }
                    // 킥
                    if (dance && (big || s.Feel == Feel.Intro)) for (int k = 0; k < 4; k++) kick.Add(b0 + k, 0.5, 36, k == 0 ? 0.95f : 0.85f);
                    else if (groove == Groove.Breakbeat)
                    {
                        // 엇박 북: 킥은 1박과 3박 뒤 반, 작은북 사이사이에 여린 헛치기 → 몸이 앞으로 쏠리는 장단
                        kick.Add(b0, 0.5, 36, 0.95f);
                        kick.Add(b0 + 2.5, 0.5, 36, 0.88f);
                        if (bar % 2 == 1) kick.Add(b0 + 0.75, 0.4, 36, 0.6f);
                        snare.Add(b0 + 1.75, 0.15, 60, 0.26f);
                        if (!last) snare.Add(b0 + 2.25, 0.15, 60, 0.3f);
                        if (big) for (int k = 0; k < 16; k += 2) hat.Add(b0 + k * 0.25 + 0.25, 0.08, 42, 0.26f);
                    }
                    else if (groove == Groove.Ska)
                    {
                        kick.Add(b0, 0.5, 36, 0.92f);
                        kick.Add(b0 + 2, 0.5, 36, 0.84f);
                        if (big && bar % 2 == 1) kick.Add(b0 + 2.5, 0.4, 36, 0.62f);
                    }
                    else
                    {
                        kick.Add(b0, 0.5, 36, 0.92f);
                        kick.Add(b0 + 1.5, 0.4, 36, 0.66f);
                        kick.Add(b0 + 2, 0.5, 36, 0.8f);
                        if (big && bar % 2 == 1) kick.Add(b0 + 3.5, 0.4, 36, 0.66f);
                    }
                    // 하이햇: 후렴은 뒷박을 열어 시원하게
                    for (int k = 0; k < 8; k++)
                    {
                        bool open = big && k % 2 == 1 && groove != Groove.Breakbeat;
                        hat.Add(b0 + k * 0.5, 0.1, open ? 46 : 42, open ? 0.72f : k % 2 == 0 ? 0.56f : 0.42f);
                    }
                    // 작은북: 2·4박, 부분 끝 마디는 채움
                    snare.Add(b0 + 1, 0.3, 60, big ? 0.9f : 0.74f);
                    if (!last) { snare.Add(b0 + 3, 0.3, 60, big ? 0.92f : 0.78f); continue; }
                    snare.Add(b0 + 2.5, 0.2, 60, 0.6f);
                    for (int k = 0; k < 4; k++) snare.Add(b0 + 3 + k * 0.25, 0.15, 60, 0.6f + 0.1f * k);
                }
            }
        }
    }
}
