// 역할: 배경음악(메인화면, 옵션, 튜토리얼, 마을, 지도, 서식지 넷, 전투)을 직접 작곡해 적어 둔 곳.
// 붙이는 곳: 없음 (엔진 없는 코드). SoundBank가 목록을 돈다. 모두 우리가 쓴 곡이라 저작권 문제가 없다.
// 읽는 법: Notation.Melody의 "A4:1 C5:.5"는 음이름:박, r은 쉼표. 화음 진행 "F:4 Am:4"는 화음:박.
// 곡 분위기: 모두 귀가 편하게 느리거나 보통 빠르기, 큰 소리 없이(TargetRmsDb -22 안팎) 오래 들어도 괜찮게.
using System.Collections.Generic;

namespace BrambleSong.Logic.Sound
{
    public static class MusicBook
    {
        public static IEnumerable<SoundEntry> Entries()
        {
            yield return Music(SoundKeys.MusicTitle, Title);
            yield return Music(SoundKeys.MusicOptions, Options);
            yield return Music(SoundKeys.MusicTutorial, Tutorial);
            yield return Music(SoundKeys.MusicVillageSmall, () => Village(SoundKeys.MusicVillageSmall, 1));
            yield return Music(SoundKeys.MusicVillage, () => Village(SoundKeys.MusicVillage, 2));
            yield return Music(SoundKeys.MusicVillageFull, () => Village(SoundKeys.MusicVillageFull, 3));
            yield return Music(SoundKeys.MusicMap, Map);
            yield return Music(SoundKeys.MusicGlade, Glade);
            yield return Music(SoundKeys.MusicSpring, Spring);
            yield return Music(SoundKeys.MusicSwamp, Swamp);
            yield return Music(SoundKeys.MusicCave, Cave);
            yield return Music(SoundKeys.MusicGladeNight, GladeNight);
            yield return Music(SoundKeys.MusicSpringNight, SpringNight);
            yield return Music(SoundKeys.MusicSwampNight, SwampNight);
            yield return Music(SoundKeys.MusicBattle, Battle);
        }

        private static SoundEntry Music(string key, System.Func<Song> compose)
        {
            return new SoundEntry { Key = key, Category = SoundCategory.Music, Render = () => Mixer.Render(compose()) };
        }

        private static Song NewSong(string key, double bpm, int bars, float room = 0.6f, double rms = -22)
        {
            return new Song { Key = key, Bpm = bpm, LengthBeats = bars * 4, Loop = true, RoomSize = room, TargetRmsDb = rms };
        }

        // 마디 번호(1부터)를 박으로.
        private static double Bar(int bar)
        {
            return (bar - 1) * 4;
        }

        // ------------------------------------------------------------
        // 메인화면: "덤불 속 노래" 주제가. F장조, 80 BPM, 32마디.
        // 하프 펼침화음으로 열고, 피리가 주제 가락(A), 종과 현이 받는 가운데(B), 주제 반복(A')으로 돌아온다.
        // ------------------------------------------------------------
        private const string ThemeA =
            "A4:1 C5:1 F5:1.5 E5:.5 | E5:1 D5:.5 C5:.5 C5:2 | D5:1 F5:1 Bb5:1.5 A5:.5 | A5:3 r:1 |" +
            "A5:1 G5:.5 F5:.5 F5:1 D5:1 | F5:1.5 E5:.5 D5:1 C5:1 | D5:1 F5:1 E5:1 G5:1 | G5:3 r:1";
        private const string ThemeAEnd =
            "A4:1 C5:1 F5:1.5 E5:.5 | E5:1 D5:.5 C5:.5 C5:2 | D5:1 F5:1 Bb5:1.5 A5:.5 | A5:3 r:1 |" +
            "A5:1 G5:.5 F5:.5 F5:1 D5:1 | F5:1.5 E5:.5 D5:1 C5:1 | D5:1 F5:1 E5:1 C5:1 | F5:3 r:1";
        private const string ThemeAChords = "F:4 Am:4 Bb:4 F:4 Dm:4 Bb:4 Gm7:4 C:4";
        private const string ThemeAEndChords = "F:4 Am:4 Bb:4 F:4 Dm:4 Bb:4 Gm7:2 C:2 F:4";

        private static Song Title()
        {
            var s = NewSong(SoundKeys.MusicTitle, 80, 32);
            var chords = Notation.Progression(
                "F:4 Dm:4 Bb:4 C:4 " +                                   // 1-4 머리
                ThemeAChords + " " +                                      // 5-12 A
                "Dm:4 Bb:4 F:4 C:4 Dm:4 Bb:4 Gm:4 Csus4:2 C:2 " +         // 13-20 B
                ThemeAEndChords + " " +                                   // 21-28 A'
                "Bb:4 F:4 Gm7:4 C:4");                                    // 29-32 이음
            var harp = s.NewPart(Voice.Harp, 0.42f, -0.25f, 0.4f);
            harp.Humanize = 0.006;
            Arrange.Arpeggio(harp, chords, 53, 0.5, new[] { 0, 1, 2, 3, 4, 3, 2, 1 }, 0.5f, 1.5);

            var flute = s.NewPart(Voice.Flute, 0.55f, 0.1f, 0.35f);
            flute.Humanize = 0.01;
            Notation.Melody(flute, Bar(5), ThemeA, 0.75f);
            Notation.Melody(flute, Bar(21), ThemeAEnd, 0.75f);
            // 이음 마디: 주제 첫머리를 한 번 더 살짝.
            Notation.Melody(flute, Bar(30), "A4:1 C5:1 F5:2 | r:4 | r:4", 0.55f);

            var bell = s.NewPart(Voice.Bell, 0.28f, 0.35f, 0.55f);
            Notation.Melody(bell, Bar(13),
                "D5:1.5 E5:.5 F5:1 A5:1 | G5:2 F5:1 D5:1 | C5:1.5 D5:.5 F5:1 A5:1 | G5:2 E5:2 |" +
                "D5:1.5 E5:.5 F5:1 A5:1 | Bb5:2 A5:1 F5:1 | G5:1 A5:1 Bb5:1 D6:1 | C6:3 r:1", 0.7f);
            var strings = s.NewPart(Voice.Strings, 0.2f, 0, 0.5f);
            Arrange.Pad(strings, Notation.Progression("Dm:4 Bb:4 F:4 C:4 Dm:4 Bb:4 Gm:4 Csus4:2 C:2", Bar(13)), 57, 0.55f);

            var pad = s.NewPart(Voice.Pad, 0.24f, 0, 0.5f);
            Arrange.Pad(pad, chords, 48, 0.5f);
            var bass = s.NewPart(Voice.Bass, 0.45f);
            var bassChords = Notation.Progression(ThemeAChords + " Dm:4 Bb:4 F:4 C:4 Dm:4 Bb:4 Gm:4 Csus4:2 C:2 " + ThemeAEndChords + " Bb:4 F:4 Gm7:4 C:4", Bar(5));
            Arrange.Bass(bass, bassChords, 36, 1, "R-5-", 0.6f);
            // B 부분만 북을 살짝 넣어 곡에 굴곡을 준다.
            Arrange.Drum(s.NewPart(Voice.FrameDrum, 0.3f, -0.1f, 0.3f), Bar(13), 32, 0.5, "X-----x-", 45, 0.55f);
            return s;
        }

        // ------------------------------------------------------------
        // 옵션 창: 오르골. C장조, 66 BPM, 16마디. 아주 작고 단순하게.
        // ------------------------------------------------------------
        private static Song Options()
        {
            var s = NewSong(SoundKeys.MusicOptions, 66, 16, 0.55f, -25);
            var chords = Notation.Progression("C:4 Am:4 F:4 G:4 C:4 Em:4 F:4 G:4 F:4 G:4 Em:4 Am:4 Dm:4 G:4 C:4 C:4");
            var box = s.NewPart(Voice.MusicBox, 0.4f, 0.15f, 0.45f);
            box.Humanize = 0.006;
            Notation.Melody(box, 0,
                "E6:1 G6:1 E6:1 C6:1 | A5:2 C6:2 | F6:1 E6:1 D6:1 C6:1 | D6:3 r:1 |" +
                "E6:1 G6:1 G6:2 | B5:2 E6:2 | A5:1 C6:1 F6:1 E6:1 | D6:4 |" +
                "C6:1 A5:1 C6:1 F6:1 | D6:1 B5:1 D6:1 G6:1 | E6:2 B5:2 | C6:2 A5:2 |" +
                "F6:1 E6:1 D6:1 A5:1 | B5:2 D6:1 G5:1 | C6:4 | r:4", 0.6f);
            Arrange.Arpeggio(s.NewPart(Voice.Kalimba, 0.28f, -0.2f, 0.4f), chords, 48, 1, new[] { 0, 2, 1, 2 }, 0.5f, 1);
            Arrange.Pad(s.NewPart(Voice.Pad, 0.18f, 0, 0.5f), chords, 48, 0.5f);
            return s;
        }

        // ------------------------------------------------------------
        // 튜토리얼: G장조, 90 BPM, 16마디. 박자를 배우는 화면이라 큰북·테두리 소리로 박이 또렷하다.
        // ------------------------------------------------------------
        private static Song Tutorial()
        {
            var s = NewSong(SoundKeys.MusicTutorial, 90, 16, 0.45f);
            var chords = Notation.Progression("G:4 C:4 D:4 G:4 Em:4 C:4 Am:4 D:4 G:4 C:4 D:4 G:4 Em:4 C:4 Am:4 D:4");
            var mar = s.NewPart(Voice.Marimba, 0.5f, 0.1f, 0.3f);
            mar.Humanize = 0.005;
            const string phrase =
                "B4:.5 D5:.5 G5:1 D5:.5 B4:.5 G4:1 | C5:.5 E5:.5 G5:1 E5:1 C5:1 | D5:.5 F#5:.5 A5:1 F#5:.5 D5:.5 A4:1 | G5:2 r:2 |" +
                "E5:.5 G5:.5 B5:1 G5:.5 E5:.5 B4:1 | C5:.5 E5:.5 G5:1 A5:1 G5:1 |";
            Notation.Melody(mar, 0, phrase + "E5:1 C5:1 A4:1 C5:1 | D5:1 E5:1 F#5:1 A5:1", 0.7f);
            Notation.Melody(mar, Bar(9), phrase + "C5:1 E5:1 A5:1 F#5:1 | A5:2 F#5:2", 0.7f);
            Arrange.Bass(s.NewPart(Voice.Pluck, 0.5f, -0.1f, 0.2f), chords, 36 + 12, 1, "R5O5", 0.6f);
            Arrange.Pad(s.NewPart(Voice.Pad, 0.2f), chords, 52, 0.5f);
            Arrange.Drum(s.NewPart(Voice.Kick, 0.45f), 0, s.LengthBeats, 1, "x-x-", 40, 0.6f);
            Arrange.Drum(s.NewPart(Voice.Rim, 0.18f, 0.2f, 0.2f), 0, s.LengthBeats, 1, "-x-x", 70, 0.5f);
            Arrange.Drum(s.NewPart(Voice.Shaker, 0.14f, 0.35f, 0.1f), 0, s.LengthBeats, 0.5, "ox", 80, 0.5f);
            return s;
        }

        // ------------------------------------------------------------
        // 마을: D장조, 104 BPM, 24마디. 아코디언 같은 리드 가락 + 쿵짝 반주. 아늑하고 정겨운 느낌.
        // ------------------------------------------------------------
        // 마을이 자라면(stage 1 작은 마을, 2 중간, 3 다 자란 마을) 같은 곡에 악기가 하나씩 늘어난다.
        private static Song Village(string key, int stage)
        {
            var s = NewSong(key, 104, 24, 0.5f);
            const string aChords = "D:4 G:4 A:4 D:4 Bm:4 G:4 Em7:2 A:2 D:4";
            const string bChords = "G:4 A:4 F#m:4 Bm:4 G:4 A:4 Bm:4 A:4";
            var chords = Notation.Progression(aChords + " " + bChords + " " + aChords);
            const string aMel =
                "F#5:1 A5:1 A5:1.5 F#5:.5 | G5:1 B5:1 B5:1.5 G5:.5 | A5:.5 G5:.5 F#5:.5 E5:.5 E5:1 C#5:1 | D5:3 r:1 |" +
                "F#5:1 D5:1 B4:1 D5:1 | G5:1.5 F#5:.5 E5:1 D5:1 | E5:1 G5:1 C#5:1 E5:1 | D5:2 A4:2";
            const string bMel =
                "B5:1.5 A5:.5 G5:1 D5:1 | C#5:1 E5:1 A5:2 | A5:1.5 F#5:.5 C#5:1 F#5:1 | D5:1 F#5:1 B5:2 |" +
                "B5:1 A5:1 G5:1 F#5:1 | E5:1 F#5:1 G5:1 A5:1 | F#5:1.5 E5:.5 D5:1 B4:1 | C#5:2 E5:2";
            var reed = s.NewPart(Voice.Reed, 0.42f, 0.1f, 0.3f);
            reed.Humanize = 0.008;
            Notation.Melody(reed, 0, aMel, 0.7f);
            Notation.Melody(reed, Bar(17), aMel, 0.7f);
            // 가운데(B)는 하프가 가락을 받고 리드는 쉰다. 같은 소리만 이어지면 귀가 지친다.
            // 작은 마을은 하프가 아직 없어서 뜯는 기타(Pluck)가 B 가락을 조용히 받는다.
            var harpMel = s.NewPart(stage >= 2 ? Voice.Harp : Voice.Pluck, stage >= 2 ? 0.45f : 0.3f, -0.1f, 0.35f);
            Notation.Melody(harpMel, Bar(9), bMel, 0.7f);
            // 쿵(베이스 1·3박) 짝(뜯는 화음 2·4박).
            Arrange.Bass(s.NewPart(Voice.Bass, 0.5f), chords, 36, 1, stage >= 3 ? "R-5R" : "R-5-", 0.65f);
            Arrange.Arpeggio(s.NewPart(Voice.Pluck, 0.18f, -0.3f, 0.25f), chords, 57, 1, new[] { -1, 1, -1, 1 }, 0.5f, 0.5);
            Arrange.Arpeggio(s.NewPart(Voice.Pluck, 0.16f, 0.3f, 0.25f), chords, 57, 1, new[] { -1, 2, -1, 2 }, 0.5f, 0.5);
            Arrange.Drum(s.NewPart(Voice.Shaker, 0.14f, 0.35f, 0.1f), 0, s.LengthBeats, 0.5, "ox", 80, 0.5f);
            if (stage >= 2)
            {
                Arrange.Drum(s.NewPart(Voice.Kick, 0.35f), 0, s.LengthBeats, 1, "x-x-", 40, 0.55f);
                Arrange.Pad(s.NewPart(Voice.Pad, 0.14f), chords, 50, 0.45f);
            }
            if (stage >= 3)
            {
                // 다 자란 마을: 피리가 A 가락을 한 옥타브 위에서 겹치고(마지막 A만), 현이 깔리고, 종이 B에서 맞선율을, 손뼉이 뒷박을.
                var flute = s.NewPart(Voice.Flute, 0.22f, -0.2f, 0.4f);
                flute.Humanize = 0.01;
                Notation.Melody(flute, Bar(17), aMel, 0.6f, 12);
                Arrange.Pad(s.NewPart(Voice.Strings, 0.14f, 0, 0.45f), chords, 57, 0.45f);
                var bell = s.NewPart(Voice.Bell, 0.1f, 0.4f, 0.55f);
                Notation.Melody(bell, Bar(9), "D6:4 | E6:4 | C#6:4 | D6:4 | B5:4 | C#6:4 | D6:4 | E6:4", 0.5f);
                Arrange.Drum(s.NewPart(Voice.Snap, 0.16f, 0.2f, 0.2f), 0, s.LengthBeats, 1, "-x-x", 70, 0.5f);
            }
            return s;
        }

        // ------------------------------------------------------------
        // 서식지 지도: 주제가 A를 조금 빠르게(92 BPM), 하프와 피리만으로 가볍게. 16마디.
        // ------------------------------------------------------------
        private static Song Map()
        {
            var s = NewSong(SoundKeys.MusicMap, 92, 16, 0.5f, -23);
            var chords = Notation.Progression(ThemeAChords + " " + ThemeAEndChords);
            var flute = s.NewPart(Voice.Flute, 0.45f, 0.1f, 0.35f);
            flute.Humanize = 0.01;
            Notation.Melody(flute, 0, ThemeA, 0.7f, -12);
            var harpMel = s.NewPart(Voice.Harp, 0.42f, -0.1f, 0.35f);
            Notation.Melody(harpMel, Bar(9), ThemeAEnd, 0.7f);
            Arrange.Arpeggio(s.NewPart(Voice.Pluck, 0.25f, -0.3f, 0.3f), chords, 53, 0.5, new[] { 0, 2, 1, 2, 0, 2, 1, 2 }, 0.5f);
            Arrange.Bass(s.NewPart(Voice.Bass, 0.42f), chords, 36, 1, "R-5-", 0.6f);
            Arrange.Drum(s.NewPart(Voice.Shaker, 0.12f, 0.35f, 0.1f), 0, s.LengthBeats, 0.5, "ox", 80, 0.5f);
            return s;
        }

        // ------------------------------------------------------------
        // 숲속 빈터: C장조, 84 BPM, 16마디. 목가적인 피리와 하프. 뒤 여덟 마디는 비워 두어 환경음이 들리게 한다.
        // ------------------------------------------------------------
        private static Song Glade()
        {
            var s = NewSong(SoundKeys.MusicGlade, 84, 16, 0.6f, -23);
            var chords = Notation.Progression("C:4 F:4 Am:4 G:4 C:4 F:4 Dm:4 G:4 F:4 C:4 Am:4 Em:4 F:4 C:4 Dm:2 G:2 C:4");
            var flute = s.NewPart(Voice.Flute, 0.5f, 0.1f, 0.4f);
            flute.Humanize = 0.01;
            Notation.Melody(flute, 0,
                "E5:1.5 G5:.5 C6:2 | A5:1 G5:1 F5:2 | E5:1.5 D5:.5 C5:1 E5:1 | D5:4 |" +
                "E5:1.5 G5:.5 C6:1 D6:1 | C6:1 A5:1 F5:2 | F5:1 E5:1 D5:1 A5:1 | G5:4 |" +
                "r:16 | A5:2 C6:2 | G5:2 E5:2 | F5:2 D5:2 | C5:4", 0.7f);
            var harp = s.NewPart(Voice.Harp, 0.38f, -0.25f, 0.45f);
            harp.Humanize = 0.006;
            Arrange.Arpeggio(harp, chords, 48, 0.5, new[] { 0, 2, 4, 2, 1, 2, 4, 2 }, 0.5f, 1.2);
            // 비워 둔 마디 9~12에는 하프가 짧은 맞선율을 친다.
            Notation.Melody(s.NewPart(Voice.Harp, 0.3f, 0.3f, 0.5f), Bar(9), "C6:1 A5:1 F5:2 | E5:1 G5:1 C6:2 | C6:1 B5:.5 A5:.5 E5:2 | G5:1 E5:1 B4:2", 0.55f);
            Arrange.Pad(s.NewPart(Voice.Pad, 0.18f), chords, 48, 0.5f);
            Arrange.Bass(s.NewPart(Voice.Bass, 0.4f), chords, 36, 2, "R5", 0.55f);
            return s;
        }

        // ------------------------------------------------------------
        // 샘가: D장조, 72 BPM, 16마디. 칼림바가 물방울처럼 굴러가고, 종이 느리게 가락을 짚는다.
        // ------------------------------------------------------------
        private static Song Spring()
        {
            var s = NewSong(SoundKeys.MusicSpring, 72, 16, 0.7f, -23);
            var chords = Notation.Progression("D:4 Gmaj7:4 Bm:4 A:4 D:4 Gmaj7:4 Em7:4 A:4 G:4 A:4 F#m:4 Bm:4 G:4 A:4 Bm:4 A:4");
            var kal = s.NewPart(Voice.Kalimba, 0.3f, -0.25f, 0.45f);
            kal.Humanize = 0.006;
            Arrange.Arpeggio(kal, chords, 62, 0.5, new[] { 0, 2, 1, 3, 2, 1, 3, 2 }, 0.5f, 1);
            var bell = s.NewPart(Voice.Bell, 0.3f, 0.2f, 0.6f);
            Notation.Melody(bell, 0,
                "F#5:2 A5:2 | B5:2 F#5:2 | D6:2 B5:2 | C#6:2 A5:2 | F#5:2 A5:1 D6:1 | B5:4 | G5:2 D6:2 | C#6:4", 0.6f);
            var flute = s.NewPart(Voice.Flute, 0.4f, 0.1f, 0.45f);
            flute.Humanize = 0.01;
            Notation.Melody(flute, Bar(9),
                "B5:1.5 A5:.5 G5:2 | A5:1.5 G5:.5 E5:2 | F#5:1.5 E5:.5 C#5:2 | D5:4 |" +
                "B4:1 D5:1 G5:2 | A5:1 C#6:1 A5:2 | B5:1.5 A5:.5 F#5:2 | E5:4", 0.65f);
            Arrange.Pad(s.NewPart(Voice.Pad, 0.2f), chords, 50, 0.5f);
            Arrange.Bass(s.NewPart(Voice.Bass, 0.38f), chords, 36, 2, "R5", 0.55f);
            return s;
        }

        // ------------------------------------------------------------
        // 늪: D 도리아(단조인데 B가 높은 음계), 70 BPM, 16마디. 낮은 마림바가 끈적하게 돌고, 리드가 낮게 운다.
        // ------------------------------------------------------------
        private static Song Swamp()
        {
            var s = NewSong(SoundKeys.MusicSwamp, 70, 16, 0.6f, -23);
            var chords = Notation.Progression("Dm:4 Dm:4 C:4 Dm:4 Dm:4 G:4 C:4 Dm:4 Bb:4 C:4 Dm:4 Am:4 Bb:4 C:4 G:4 Dm:4");
            var mar = s.NewPart(Voice.Marimba, 0.42f, -0.2f, 0.35f);
            mar.Humanize = 0.006;
            Arrange.Arpeggio(mar, chords, 50, 0.5, new[] { 0, 2, 1, 2, 0, 2, 3, 2 }, 0.5f);
            var reed = s.NewPart(Voice.Reed, 0.3f, 0.15f, 0.45f);
            reed.Humanize = 0.01;
            Notation.Melody(reed, Bar(5), "D5:1.5 C5:.5 A4:2 | B4:1 D5:1 G4:2 | E5:1.5 D5:.5 C5:2 | D5:4", 0.6f, -12);
            Notation.Melody(reed, Bar(13), "F5:1.5 D5:.5 Bb4:2 | E5:1.5 G5:.5 E5:2 | D5:1 B4:1 G4:2 | A4:4", 0.6f, -12);
            Arrange.Bass(s.NewPart(Voice.Bass, 0.5f), chords, 36, 1, "R--5", 0.6f);
            Arrange.Drum(s.NewPart(Voice.FrameDrum, 0.32f, 0, 0.3f), 0, s.LengthBeats, 0.5, "X---x--o", 43, 0.55f);
            Arrange.Drum(s.NewPart(Voice.Rim, 0.1f, 0.3f, 0.3f), 0, s.LengthBeats, 1, "--x-", 70, 0.4f);
            Arrange.Pad(s.NewPart(Voice.Pad, 0.16f), chords, 45, 0.45f);
            return s;
        }

        // ------------------------------------------------------------
        // 동굴 입구: A단조, 60 BPM, 16마디. 깔린 소리 위에 종이 드문드문, 울림을 크게.
        // ------------------------------------------------------------
        private static Song Cave()
        {
            var s = NewSong(SoundKeys.MusicCave, 60, 16, 0.9f, -24);
            var chords = Notation.Progression("Am:8 F:8 Am:8 Em:8 Am:8 Dm:8 F:8 E:8");
            var drone = s.NewPart(Voice.Pad, 0.3f, 0, 0.6f);
            foreach (var c in chords)
            {
                int r = c.RootNear(33);
                drone.Add(c.Beat, c.Length, r, 0.6f).Add(c.Beat, c.Length, r + 7, 0.45f);
            }
            Arrange.Pad(s.NewPart(Voice.Strings, 0.14f, 0, 0.6f), chords, 52, 0.45f);
            var bell = s.NewPart(Voice.Bell, 0.3f, 0.25f, 0.8f);
            bell.Humanize = 0.02;
            Notation.Melody(bell, 0,
                "E5:3 r:1 A5:2 G5:2 | F5:3 r:1 C5:4 | E5:3 r:1 B5:2 A5:2 | G5:4 E5:4 |" +
                "C6:3 r:1 B5:2 A5:2 | F5:3 r:1 A5:2 D5:2 | C5:4 A4:4 | G#4:4 B4:4", 0.55f);
            // 낮은 하프를 아주 드물게 뜯어 공간이 넓게 느껴지게 한다.
            Arrange.Arpeggio(s.NewPart(Voice.Harp, 0.2f, -0.35f, 0.8f), chords, 45, 2, new[] { 0, -1, 2, -1 }, 0.45f, 2);
            return s;
        }

        // ------------------------------------------------------------
        // 밤 변주: 낮 곡과 같은 조·화음으로, 느리게, 북 없이, 오르골·종·하프가 자장가처럼. 밤 환경음(귀뚜라미)이 아래 깔린다.
        // ------------------------------------------------------------
        private static Song GladeNight()
        {
            var s = NewSong(SoundKeys.MusicGladeNight, 66, 16, 0.75f, -25);
            var chords = Notation.Progression("C:4 F:4 Am:4 G:4 C:4 F:4 Dm:4 G:4 F:4 C:4 Am:4 Em:4 F:4 C:4 Dm:2 G:2 C:4");
            var box = s.NewPart(Voice.MusicBox, 0.42f, 0.15f, 0.55f);
            box.Humanize = 0.008;
            Notation.Melody(box, 0,
                "E5:2 G5:2 | C6:2 A5:2 | G5:2 E5:2 | D5:4 | E5:2 G5:2 | A5:2 F5:2 | F5:2 D5:2 | G4:4 |" +
                "r:16 | A5:2 C6:2 | G5:2 E5:2 | F5:2 D5:2 | C5:4", 0.55f);
            // 비워 둔 마디 9~12는 낮은 하프가 천천히 화음을 펼친다.
            Arrange.Arpeggio(s.NewPart(Voice.Harp, 0.26f, -0.25f, 0.6f), chords, 48, 1, new[] { 0, 1, 2, 1 }, 0.45f, 2);
            Arrange.Pad(s.NewPart(Voice.Pad, 0.2f, 0, 0.6f), chords, 48, 0.45f);
            Arrange.Bass(s.NewPart(Voice.Bass, 0.3f), chords, 36, 4, "R", 0.5f);
            return s;
        }

        private static Song SpringNight()
        {
            var s = NewSong(SoundKeys.MusicSpringNight, 60, 16, 0.8f, -25);
            var chords = Notation.Progression("D:4 Gmaj7:4 Bm:4 A:4 D:4 Gmaj7:4 Em7:4 A:4 G:4 A:4 F#m:4 Bm:4 G:4 A:4 Bm:4 A:4");
            // 칼림바 물방울을 4분음표로 느리게, 종이 낮 가락을 한 번만 짚고 뒤 여덟 마디는 현이 이어 노래한다.
            Arrange.Arpeggio(s.NewPart(Voice.Kalimba, 0.24f, -0.25f, 0.6f), chords, 62, 1, new[] { 0, 2, 1, 2 }, 0.45f, 1.5);
            Notation.Melody(s.NewPart(Voice.Bell, 0.26f, 0.2f, 0.7f), 0,
                "F#5:2 A5:2 | B5:2 F#5:2 | D6:2 B5:2 | C#6:2 A5:2 | F#5:2 A5:1 D6:1 | B5:4 | G5:2 D6:2 | C#6:4", 0.5f);
            Notation.Melody(s.NewPart(Voice.Strings, 0.2f, 0.1f, 0.6f), Bar(9),
                "B4:2 G4:2 | A4:2 E4:2 | F#4:2 C#4:2 | D4:4 | B4:2 D5:2 | C#5:2 A4:2 | B4:2 F#4:2 | E4:4", 0.5f);
            Arrange.Pad(s.NewPart(Voice.Pad, 0.2f, 0, 0.6f), chords, 50, 0.45f);
            Arrange.Bass(s.NewPart(Voice.Bass, 0.3f), chords, 36, 4, "R", 0.5f);
            return s;
        }

        private static Song SwampNight()
        {
            var s = NewSong(SoundKeys.MusicSwampNight, 60, 16, 0.75f, -25);
            var chords = Notation.Progression("Dm:4 Dm:4 C:4 Dm:4 Dm:4 G:4 C:4 Dm:4 Bb:4 C:4 Dm:4 Am:4 Bb:4 C:4 G:4 Dm:4");
            // 마림바 대신 낮은 하프가 드문드문, 테 북은 느린 심장처럼 마디에 한 번, 리드가 멀리서 낮 가락을 부른다.
            Arrange.Arpeggio(s.NewPart(Voice.Harp, 0.24f, -0.2f, 0.55f), chords, 50, 1, new[] { 0, -1, 2, 1 }, 0.45f, 1.5);
            var reed = s.NewPart(Voice.Reed, 0.22f, 0.15f, 0.6f);
            reed.Humanize = 0.01;
            Notation.Melody(reed, Bar(5), "D5:1.5 C5:.5 A4:2 | B4:1 D5:1 G4:2 | E5:1.5 D5:.5 C5:2 | D5:4", 0.5f, -12);
            Notation.Melody(reed, Bar(13), "F5:1.5 D5:.5 Bb4:2 | E5:1.5 G5:.5 E5:2 | D5:1 B4:1 G4:2 | A4:4", 0.5f, -12);
            Arrange.Drum(s.NewPart(Voice.FrameDrum, 0.18f, 0, 0.4f), 0, s.LengthBeats, 4, "x", 41, 0.45f);
            Arrange.Pad(s.NewPart(Voice.Pad, 0.2f, 0, 0.55f), chords, 45, 0.45f);
            Arrange.Bass(s.NewPart(Voice.Bass, 0.34f), chords, 36, 2, "R5", 0.5f);
            return s;
        }

        // ------------------------------------------------------------
        // 전투(사나운 괴물): E단조, 132 BPM, 16마디. 북이 몰아치지만 날카로운 소리는 쓰지 않는다.
        // ------------------------------------------------------------
        private static Song Battle()
        {
            var s = NewSong(SoundKeys.MusicBattle, 132, 16, 0.45f, -21);
            var chords = Notation.Progression("Em:4 Em:4 C:4 D:4 Em:4 Em:4 C:4 B:4 Am:4 Em:4 C:4 D:4 Am:4 Em:4 C:2 D:2 B:4");
            var flute = s.NewPart(Voice.Flute, 0.45f, 0.1f, 0.3f);
            Notation.Melody(flute, 0,
                "E5:.5 E5:.5 G5:.5 E5:.5 B5:1 A5:1 | G5:.5 F#5:.5 E5:1 B4:2 | C5:.5 E5:.5 G5:1 E5:.5 G5:.5 C6:1 | B5:1 A5:1 F#5:1 D5:1 |" +
                "E5:.5 E5:.5 G5:.5 E5:.5 B5:1 A5:1 | G5:.5 A5:.5 B5:1 E6:2 | C6:1 B5:1 G5:1 E5:1 | D#5:2 F#5:2 |" +
                "A5:1.5 G5:.5 E5:1 C5:1 | B4:1.5 E5:.5 G5:2 | E5:1 G5:1 C6:1 B5:1 | A5:2 F#5:2 |" +
                "A5:1.5 B5:.5 C6:1 A5:1 | G5:1.5 F#5:.5 E5:1 B4:1 | C5:1 E5:1 D5:1 F#5:1 | B4:2 D#5:1 F#5:1", 0.75f);
            Arrange.Bass(s.NewPart(Voice.Bass, 0.55f), chords, 36, 0.5, "RRRRR5RO", 0.65f);
            Arrange.Arpeggio(s.NewPart(Voice.Strings, 0.22f, -0.15f, 0.3f), chords, 52, 1, new[] { 0, -1, 1, 2 }, 0.55f, 0.5);
            Arrange.Arpeggio(s.NewPart(Voice.Pluck, 0.18f, 0.3f, 0.25f), chords, 64, 0.5, new[] { 0, 2, 1, 2 }, 0.45f);
            Arrange.Drum(s.NewPart(Voice.Kick, 0.55f), 0, s.LengthBeats, 0.5, "X--x-xX-", 40, 0.7f);
            Arrange.Drum(s.NewPart(Voice.FrameDrum, 0.35f, -0.25f, 0.25f), 0, s.LengthBeats, 0.5, "--x---xx", 52, 0.6f);
            Arrange.Drum(s.NewPart(Voice.FrameDrum, 0.3f, 0.25f, 0.25f), 0, s.LengthBeats, 0.5, "----X---", 47, 0.65f);
            Arrange.Drum(s.NewPart(Voice.Shaker, 0.14f, 0.4f, 0.1f), 0, s.LengthBeats, 0.25, "xoxo", 80, 0.45f);
            return s;
        }
    }
}
