// 역할: 효과음과 짧은 곡(징글)을 모두 정한다. 높이가 있는 소리는 악기 음으로, 없는 소리는 Fx로 그린다.
// 붙이는 곳: 없음 (엔진 없는 코드). SoundBank가 목록을 돈다.
// 귀 피로 규칙: 자주 나는 소리(판정, 발소리, 화면 이동)는 짧고 작게(최고 크기 0.2~0.35), 날카로운 고음을 피한다.
using System;
using System.Collections.Generic;

namespace BrambleSong.Logic.Sound
{
    public static class SfxBook
    {
        public static IEnumerable<SoundEntry> Entries()
        {
            // ---------- 화면(UI): 칼림바·마림바로 부드럽게 ----------
            yield return Tonal(SoundKeys.UiMove, 0.22, 0.2, Voice.Kalimba, "G5:.12");
            yield return Tonal(SoundKeys.UiConfirm, 0.32, 0.2, Voice.Kalimba, "D5:.08 G5:.2");
            yield return Tonal(SoundKeys.UiCancel, 0.28, 0.2, Voice.Marimba, "G5:.08 D5:.2");
            yield return Tonal(SoundKeys.UiOpen, 0.3, 0.3, Voice.Harp, "C5:.05 E5:.05 G5:.05 C6:.3");
            yield return Tonal(SoundKeys.UiClose, 0.26, 0.3, Voice.Harp, "C6:.05 G5:.05 E5:.05 C5:.3");
            yield return Tonal(SoundKeys.UiError, 0.3, 0.1, Voice.Marimba, "Bb3:.12 Bb3:.25");
            yield return Tonal(SoundKeys.UiTab, 0.22, 0.1, Voice.Marimba, "C5:.1");
            yield return Tonal(SoundKeys.UiSlider, 0.15, 0, Voice.Tick, "G5:.03");
            yield return Tonal(SoundKeys.UiToggle, 0.25, 0.1, Voice.Kalimba, "E5:.06 A5:.15");
            yield return Tonal(SoundKeys.UiArm, 0.28, 0.1, Voice.Marimba, "E5:.1 E5:.15");
            yield return Tonal(SoundKeys.UiTutorialStep, 0.3, 0.3, Voice.Kalimba, "C5:.08 G5:.08 C6:.3");

            // ---------- 발소리 (살금살금은 같은 소리를 작게) ----------
            yield return Custom(SoundKeys.StepGrass, b =>
            {
                Fx.Noise(b, 0, 0.09, 3200, 2200, 0.9, 1f, 0.004, 11, 0.4f);
                Fx.Tone(b, 0, 0.05, 140, 90, 0.4f, 60);
            }, 0.15, 0.05f, 0.28f);
            yield return Custom(SoundKeys.StepStone, b =>
            {
                Fx.Noise(b, 0, 0.04, 1800, 1400, 2, 0.9f, 0.001, 12);
                Fx.Tone(b, 0, 0.06, 180, 110, 0.6f, 70);
            }, 0.12, 0.08f, 0.28f);
            yield return Custom(SoundKeys.StepMud, b =>
            {
                Fx.Noise(b, 0, 0.14, 700, 300, 2.5, 1f, 0.01, 13, 0f, true);
                Fx.Tone(b, 0.02, 0.1, 220, 120, 0.35f, 25);
            }, 0.2, 0.05f, 0.28f);
            yield return Custom(SoundKeys.StepWood, b => Fx.Knock(b, 0, 260, 0.8f, 14), 0.15, 0.08f, 0.26f);

            // ---------- 서식지 ----------
            yield return Custom(SoundKeys.BushRustle, b =>
            {
                Fx.Noise(b, 0, 0.45, 2600, 3400, 0.8, 1f, 0.03, 21, 0.5f);
                Fx.Noise(b, 0.12, 0.3, 2000, 2600, 0.8, 0.6f, 0.02, 22, 0.5f);
            }, 0.6, 0.06f, 0.32f);
            yield return Custom(SoundKeys.BushRustleWarn, b =>
            {
                Fx.Noise(b, 0, 0.7, 2200, 3200, 0.8, 1f, 0.02, 23, 0.35f);
                Fx.Noise(b, 0.2, 0.5, 1500, 2400, 0.8, 0.8f, 0.02, 24, 0.35f);
                Fx.Noise(b, 0.45, 0.3, 1800, 2800, 0.8, 0.7f, 0.02, 25, 0.35f);
            }, 0.9, 0.06f, 0.42f);
            yield return Custom(SoundKeys.Gather, b =>
            {
                Fx.Noise(b, 0, 0.2, 2400, 2800, 0.8, 0.6f, 0.01, 26, 0.5f);
                Fx.Note(b, 0.12, Voice.Kalimba, 72, 0.08, 0.6f, 1);
                Fx.Note(b, 0.2, Voice.Kalimba, 79, 0.2, 0.6f, 2);
            }, 1.2, 0.15f, 0.34f);
            yield return Tonal(SoundKeys.Clue, 0.3, 0.35, Voice.Kalimba, "A5:.1 E6:.4");
            yield return Tonal(SoundKeys.ProbeRight, 0.4, 0.45, Voice.Harp, "C5:.04 E5:.04 G5:.04 B5:.04 D6:.04 E6:.6");
            yield return Tonal(SoundKeys.ProbeWrong, 0.3, 0.2, Voice.Hum, "E4:.18 Eb4:.35");
            yield return Custom(SoundKeys.MonsterFlee, b =>
            {
                Fx.Noise(b, 0, 0.45, 500, 2600, 1.2, 1f, 0.05, 31);
                Fx.Noise(b, 0.05, 0.5, 2200, 3000, 0.8, 0.6f, 0.02, 32, 0.5f);
            }, 0.7, 0.1f, 0.4f);

            // ---------- 달래기: 판정 소리는 아주 자주 나므로 가장 짧고 작다 ----------
            // 세는 박은 "가이드"라 판정 소리보다 또렷하게: 나무 실로폰 음. 예전 0.03초 째깍은 반주에 묻혀 세는 동안 아무 소리도 안 들렸다(시험 소감).
            yield return Tonal(SoundKeys.CalmCountIn, 0.5, 0.1, Voice.Marimba, "G5:.14");
            yield return Tonal(SoundKeys.CalmCountInAccent, 0.55, 0.15, Voice.Marimba, "C6:.18");
            // 몸짓 달래기 가이드 박: 울림 없는 짧은 나무 블록(테두리 치는 소리). 나무 실로폰은 울림이 남아 종소리처럼 들렸다(시험 소감).
            // 시작이 바로 세게 나는 소리라 박 자리가 또렷하다.
            yield return Tonal(SoundKeys.CalmGuide, 0.42, 0, Voice.Rim, "C5:.06");
            // 박 방식 3번(미리듣기에서 사용자가 고름): 마디 첫 박은 낮은 테 북(강), 박 사이는 작은 셰이커, 세기는 솔·미·레 뒤 높은 도.
            yield return Tonal(SoundKeys.CalmGuideDown, 0.5, 0.1, Voice.FrameDrum, "A2:.3");
            yield return Tonal(SoundKeys.CalmGuideShaker, 0.16, 0.05, Voice.Shaker, "G#5:.1");
            yield return Tonal(SoundKeys.CalmCountInMi, 0.5, 0.1, Voice.Marimba, "E5:.14");
            yield return Tonal(SoundKeys.CalmCountInRe, 0.5, 0.1, Voice.Marimba, "D5:.14");
            yield return Tonal(SoundKeys.CalmGo, 0.34, 0.4, Voice.Bell, "C6:.5", "G5:.5");
            yield return Tonal(SoundKeys.CalmPerfect, 0.18, 0.25, Voice.MusicBox, "G6:.08");
            yield return Tonal(SoundKeys.CalmGood, 0.12, 0.15, Voice.MusicBox, "D6:.06");
            yield return Custom(SoundKeys.CalmMiss, b =>
            {
                Fx.Tone(b, 0, 0.15, 120, 70, 0.8f, 25);
                Fx.Noise(b, 0, 0.06, 600, 400, 1, 0.3f, 0.002, 41, 0f, true);
            }, 0.25, 0.05f, 0.24f);
            // 공연 손맛 소리(완성곡은 곡이 이미 다 울리므로 "내가 쳤다"는 느낌만 더한다). 음 높이 없는 소리라 어느 화음에도 안 부딪힌다.
            yield return Custom(SoundKeys.BandHit, b =>
            {
                Fx.Knock(b, 0, 620, 0.9f, 51);
                Fx.Noise(b, 0, 0.015, 3200, 2600, 1.2, 0.35f, 0.0005, 52);
            }, 0.12, 0.04f, 0.45f); // 0.3이면 녹음 곡(노래)에 묻혀 안 들렸다(12-26 테스터)
            yield return Custom(SoundKeys.BandHitPerfect, b =>
            {
                Fx.Knock(b, 0, 620, 0.9f, 53);
                Fx.Noise(b, 0, 0.015, 3200, 2600, 1.2, 0.35f, 0.0005, 54);
                Fx.Noise(b, 0.01, 0.09, 9000, 7000, 2.5, 0.22f, 0.004, 55); // 아주 작은 "찰랑" 반짝임
            }, 0.15, 0.1f, 0.48f);
            // 노래에 맞춘 타격음(BandHitVoice). 크기는 사용자가 노래와 함께 들어 보고 고른 값이다.
            yield return DrumHit(SoundKeys.BandHitKick, "kick", 0.309f, b =>
            {
                Fx.Tone(b, 0, 0.18, 120, 50, 1f, 18);
                Fx.Noise(b, 0, 0.01, 2500, 1500, 1, 0.2f, 0.0005, 57);
            });
            yield return DrumHit(SoundKeys.BandHitSnare, "snare", 0.228f, b =>
            {
                Fx.Tone(b, 0, 0.1, 210, 170, 0.6f, 30);
                Fx.Noise(b, 0, 0.12, 3000, 2200, 1, 0.7f, 0.001, 58);
            });
            // 다른 노래들의 북·탬버린·악기 음(BandHitClips). 녹음은 악기끼리 귀에 같은 크기로 맞춰 두었으므로 키우지 않고 그대로 쓴다.
            foreach (var hitName in BandHitClips.Names()) yield return SongHit(hitName);
            // 공연 놓침 소리: 놓쳤는데 아무 소리가 없어 이상하다는 소감. 음 높이가 흐린 낮은 "툭"이라 화음과 안 부딪히고, 작게 낸다.
            yield return Custom(SoundKeys.BandMiss, b =>
            {
                Fx.Tone(b, 0, 0.12, 150, 95, 0.7f, 30);
                Fx.Noise(b, 0, 0.04, 700, 500, 1, 0.25f, 0.002, 56, 0f, true);
            }, 0.16, 0.03f, 0.22f);
            yield return Custom(SoundKeys.CalmEmpty, b => Fx.Noise(b, 0, 0.05, 900, 700, 1.5, 1f, 0.002, 42), 0.08, 0f, 0.14f);
            yield return Tonal(SoundKeys.CalmHarmony, 0.32, 0.5, Voice.Bell, "C6:.08 E6:.08 G6:.08 C7:.8");
            yield return Tonal(SoundKeys.CalmMoodChange, 0.3, 0.4, Voice.Harp, "G5:.05 E5:.05 C5:.05 E5:.05 G5:.05 C6:.4");

            // ---------- 사나운 괴물, 전투 ----------
            yield return Custom(SoundKeys.FierceNotice, b =>
            {
                Fx.Note(b, 0, Voice.Strings, 52, 0.4, 0.6f, 3);
                Fx.Note(b, 0, Voice.Strings, 55, 0.4, 0.5f, 4);
                Fx.Note(b, 0, Voice.Strings, 58, 0.4, 0.45f, 5);
                Fx.Note(b, 0, Voice.FrameDrum, 40, 0.3, 1f, 6);
            }, 1.4, 0.15f, 0.5f);
            yield return Custom(SoundKeys.FierceWindup, b =>
            {
                // 공격 예고: 낮은 으르렁(떨리는 낮은 소음)과 점점 커지는 낮은 현. 끝이 공격 순간이라 끝으로 갈수록 커진다.
                Fx.Noise(b, 0, 0.6, 180, 320, 3, 1f, 0.5, 101, 0.25f, true);
                Fx.Note(b, 0.05, Voice.Strings, 40, 0.55, 0.5f, 102);
                Fx.Note(b, 0.05, Voice.Strings, 46, 0.55, 0.35f, 103);
            }, 0.75, 0.05f, 0.42f);
            yield return Tonal(SoundKeys.FierceTired, 0.36, 0.3, Voice.Hum, "A4:.25 F4:.25 D4:.6");
            yield return Custom(SoundKeys.BattleHit, b =>
            {
                Fx.Tone(b, 0, 0.12, 160, 70, 0.9f, 30);
                Fx.Noise(b, 0, 0.06, 1200, 700, 1.2, 0.7f, 0.001, 51);
            }, 0.2, 0.05f, 0.4f);
            yield return Custom(SoundKeys.BattleHitHeavy, b =>
            {
                Fx.Tone(b, 0, 0.25, 110, 45, 1f, 14);
                Fx.Noise(b, 0, 0.12, 900, 400, 1.2, 0.8f, 0.001, 52);
            }, 0.35, 0.08f, 0.5f);
            yield return Tonal(SoundKeys.BattleCheer, 0.34, 0.3, Voice.Flute, "G5:.08 B5:.08 D6:.3");
            yield return Tonal(SoundKeys.BattleCompanionDown, 0.34, 0.3, Voice.Marimba, "E4:.18 C4:.18 A3:.5");

            // ---------- 폭풍 ----------
            // 천둥: 갈라지는 날카로운 소리 없이 낮게 구르기만 한다(놀라게 하지 않기, 귀 피로 규칙).
            yield return Custom(SoundKeys.StormThunder, b =>
            {
                Fx.Noise(b, 0, 2.6, 150, 70, 1.1, 1f, 0.12, 401, 0.2f, true);
                Fx.Noise(b, 0.45, 2.0, 110, 60, 1.1, 0.8f, 0.2, 402, 0.2f, true);
                Fx.Tone(b, 0.05, 1.6, 62, 38, 0.5f, 2.2, 0.1);
            }, 3.0, 0.35f, 0.36f);
            yield return Custom(SoundKeys.StormWing, b =>
            {
                Fx.Noise(b, 0, 0.45, 420, 900, 1.4, 0.8f, 0.2, 403);
                Fx.Noise(b, 0.4, 0.55, 800, 320, 1.4, 1f, 0.15, 404);
            }, 1.1, 0.15f, 0.3f);

            // ---------- 마을, 목장 ----------
            yield return Custom(SoundKeys.BuildHammer, b =>
            {
                Fx.Knock(b, 0, 300, 1f, 61);
                Fx.Knock(b, 0.28, 290, 0.9f, 62);
                Fx.Knock(b, 0.56, 310, 1f, 63);
            }, 0.8, 0.1f, 0.42f);
            yield return Tonal(SoundKeys.BuildDone, 0.42, 0.4, Voice.Marimba, "C5:.08 E5:.08 G5:.08 C6:.5", "G4:.32 E5:.5");
            yield return Custom(SoundKeys.Craft, b =>
            {
                Fx.Knock(b, 0, 420, 0.6f, 64);
                Fx.Knock(b, 0.15, 400, 0.6f, 65);
                Fx.Note(b, 0.32, Voice.Harp, 67, 0.05, 0.7f, 7);
                Fx.Note(b, 0.37, Voice.Harp, 71, 0.05, 0.7f, 8);
                Fx.Note(b, 0.42, Voice.Harp, 74, 0.05, 0.7f, 9);
                Fx.Note(b, 0.47, Voice.Harp, 79, 0.5, 0.8f, 10);
            }, 1.8, 0.2f, 0.42f);
            yield return Custom(SoundKeys.Feed, b =>
            {
                for (int i = 0; i < 4; i++) Fx.Noise(b, i * 0.13, 0.07, 1600, 1100, 1, 0.8f, 0.002, 70u + (uint)i, 0.3f);
                Fx.Note(b, 0.55, Voice.Hum, 69, 0.25, 0.7f, 11);
            }, 1.1, 0.1f, 0.36f);
            yield return Custom(SoundKeys.EggHatch, b =>
            {
                for (int i = 0; i < 5; i++) Fx.Noise(b, i * 0.11 + (i % 2) * 0.03, 0.025, 2600, 2000, 2, 0.9f, 0.001, 80u + (uint)i);
                Fx.Note(b, 0.6, Voice.Kalimba, 72, 0.08, 0.7f, 12);
                Fx.Note(b, 0.68, Voice.Kalimba, 76, 0.08, 0.7f, 13);
                Fx.Note(b, 0.76, Voice.Kalimba, 79, 0.08, 0.7f, 14);
                Fx.Note(b, 0.84, Voice.Kalimba, 84, 0.4, 0.7f, 15);
            }, 2, 0.2f, 0.4f);
            yield return Tonal(SoundKeys.Coin, 0.3, 0.2, Voice.Bell, "B5:.06 E6:.3");
            yield return Tonal(SoundKeys.Sell, 0.34, 0.2, Voice.Bell, "B5:.06 E6:.1 B5:.06 E6:.1 G6:.35");
            yield return Tonal(SoundKeys.ItemGet, 0.32, 0.3, Voice.MusicBox, "C6:.07 E6:.07 G6:.35");
            yield return Custom(SoundKeys.Door, b =>
            {
                Fx.Knock(b, 0, 180, 0.7f, 91);
                Fx.Noise(b, 0.02, 0.3, 400, 900, 1, 0.35f, 0.05, 92, 0f, true);
            }, 0.45, 0.15f, 0.32f);

            // ---------- 지도 ----------
            yield return Tonal(SoundKeys.MapSelect, 0.28, 0.2, Voice.Kalimba, "E5:.06 B5:.2");
            yield return Custom(SoundKeys.MapTravel, b =>
            {
                for (int i = 0; i < 4; i++) Fx.Noise(b, i * 0.2, 0.09, 2800, 2000, 0.9, 0.7f, 0.004, 95u + (uint)i, 0.4f);
                Fx.Note(b, 0.85, Voice.Harp, 67, 0.05, 0.7f, 16);
                Fx.Note(b, 0.9, Voice.Harp, 72, 0.4, 0.7f, 17);
            }, 1.8, 0.15f, 0.34f);

            // ---------- 짧은 곡 ----------
            yield return Jingle(SoundKeys.JingleBefriend, 120, 6, s =>
            {
                var chords = Notation.Progression("C:2 F:1 G:1 C:2");
                Arrange.Arpeggio(s.NewPart(Voice.Harp, 0.5f, -0.2f, 0.4f), chords, 60, 0.25, new[] { 0, 1, 2, 3, 4, 5, 6, 7 }, 0.55f, 1);
                Notation.Melody(s.NewPart(Voice.Flute, 0.6f, 0.1f, 0.4f), 0, "E5:.5 G5:.5 C6:1 A5:.5 B5:.5 C6:2");
                Arrange.Pad(s.NewPart(Voice.Pad, 0.3f), chords, 48);
                s.NewPart(Voice.Bell, 0.25f, 0.4f, 0.6f).Add(4, 2, 84, 0.6f).Add(4.5, 1.5, 91, 0.4f);
            });
            yield return Jingle(SoundKeys.JingleTame, 108, 7, s =>
            {
                var chords = Notation.Progression("Em:2 C:1 D:1 E:3");
                Arrange.Pad(s.NewPart(Voice.Strings, 0.4f), chords, 52);
                Notation.Melody(s.NewPart(Voice.Flute, 0.6f, 0.1f, 0.4f), 0, "B4:.5 E5:.5 G5:1 G5:.5 A5:.5 G#5:3");
                s.NewPart(Voice.FrameDrum, 0.6f, 0, 0.3f).Add(0, 1, 40).Add(2, 1, 43).Add(3, 1, 45).Add(4, 1, 40, 1f);
                Arrange.Arpeggio(s.NewPart(Voice.Harp, 0.4f, -0.3f, 0.4f), Notation.Progression("E:3", 4), 52, 0.25, new[] { 0, 1, 2, 3, 4, 5, 6, 7, 8, 9, 10, 11 }, 0.5f, 1);
            });
            yield return Jingle(SoundKeys.JingleFlee, 84, 5, s =>
            {
                Notation.Melody(s.NewPart(Voice.Flute, 0.5f, 0, 0.45f), 0, "D5:.75 C5:.25 Bb4:1 A4:2");
                Arrange.Pad(s.NewPart(Voice.Pad, 0.35f), Notation.Progression("Gm:2 D:2"), 48);
            });
            yield return Jingle(SoundKeys.JingleLevelUp, 132, 5, s =>
            {
                Notation.Melody(s.NewPart(Voice.Marimba, 0.55f, -0.1f, 0.3f), 0, "C5:.25 E5:.25 G5:.25 C6:.25 E6:.5 D6:.5 E6:2");
                s.NewPart(Voice.Bell, 0.3f, 0.3f, 0.6f).Add(2, 2, 88, 0.6f);
                Arrange.Pad(s.NewPart(Voice.Pad, 0.3f), Notation.Progression("C:2 G:1 C:2"), 48);
            });
            yield return Jingle(SoundKeys.JingleDayStart, 96, 6, s =>
            {
                Notation.Melody(s.NewPart(Voice.Bell, 0.4f, 0.2f, 0.6f), 0, "G5:1 B5:1 D6:2");
                Arrange.Arpeggio(s.NewPart(Voice.Kalimba, 0.4f, -0.2f, 0.4f), Notation.Progression("G:2 C:1 D:1 G:2"), 55, 0.5, new[] { 0, 1, 2, 1 }, 0.5f, 1);
                Arrange.Pad(s.NewPart(Voice.Pad, 0.28f), Notation.Progression("G:2 C:1 D:1 G:2"), 48);
            });
            yield return Jingle(SoundKeys.JingleDayEnd, 72, 6, s =>
            {
                var chords = Notation.Progression("F:2 C:2 G:1 C:1");
                Notation.Melody(s.NewPart(Voice.Harp, 0.5f, 0, 0.5f), 0, "A5:1 G5:1 E5:1 D5:1 C5:2");
                Arrange.Arpeggio(s.NewPart(Voice.Harp, 0.3f, -0.3f, 0.5f), chords, 48, 0.5, new[] { 0, 1, 2, 1 }, 0.45f, 1);
                Arrange.Pad(s.NewPart(Voice.Pad, 0.28f), chords, 48);
            });
            yield return Jingle(SoundKeys.JingleDiscovery, 110, 4, s =>
            {
                Notation.Melody(s.NewPart(Voice.Bell, 0.4f, 0.2f, 0.6f), 0, "E5:.5 A5:.5 E6:2");
                Notation.Melody(s.NewPart(Voice.Kalimba, 0.4f, -0.2f, 0.4f), 0, "A4:.25 C5:.25 E5:.25 A5:.25 C6:2");
                Arrange.Pad(s.NewPart(Voice.Pad, 0.25f), Notation.Progression("Am:1 F:3"), 48);
            });
        }

        /// <summary>음 높이가 있는 짧은 효과음. melody 둘째 줄이 있으면 같이 겹친다.</summary>
        private static SoundEntry Tonal(string key, double peak, double reverb, Voice voice, string melody, string second = null)
        {
            return new SoundEntry
            {
                Key = key,
                Category = SoundCategory.Sfx,
                Render = () =>
                {
                    // 박을 초로 쓰려고 BPM 60으로 둔다(1박 = 1초).
                    var s = new Song { Key = key, Bpm = 60, Loop = false, RoomSize = 0.35f, TargetPeak = peak };
                    double end = Notation.Melody(s.NewPart(voice, 1f, 0, (float)reverb), 0, melody, 0.8f, 0, 1.0);
                    if (second != null) end = Math.Max(end, Notation.Melody(s.NewPart(voice, 0.7f, 0, (float)reverb), 0, second, 0.7f, 0, 1.0));
                    s.LengthBeats = end;
                    return Mixer.Render(s, true);
                },
            };
        }

        private static SoundEntry Custom(string key, Action<float[]> draw, double seconds, float reverb, float peak)
        {
            return new SoundEntry
            {
                Key = key,
                Category = SoundCategory.Sfx,
                Render = () =>
                {
                    var b = Fx.Buffer(seconds + 0.6);
                    draw(b);
                    return Fx.Finish(b, reverb, peak);
                },
            };
        }

        /// <summary>북 녹음(SoundSamples/hits)으로 만드는 타격음. 녹음이 없으면(자동 검사 등) draw로 대신 그린다.</summary>
        private static SoundEntry DrumHit(string key, string sample, float peak, Action<float[]> draw)
        {
            return new SoundEntry
            {
                Key = key,
                Category = SoundCategory.Sfx,
                Render = () =>
                {
                    var take = SampleLibrary.HitOf(sample);
                    if (take != null) return Fx.Finish((float[])take.Clone(), 0f, peak);
                    var b = Fx.Buffer(0.45);
                    draw(b);
                    return Fx.Finish(b, 0f, peak);
                },
            };
        }

        // 노래별 타격음 하나. 녹음이 없으면(자동 검사·옛 저장소) 비슷한 짧은 북이나 음으로 대신 낸다.
        private static SoundEntry SongHit(string name)
        {
            return new SoundEntry
            {
                Key = BandHitClips.KeyOf(name),
                Category = SoundCategory.Sfx,
                Render = () =>
                {
                    var take = SampleLibrary.HitOf(name);
                    if (take != null)
                    {
                        float peak = 0;
                        foreach (float v in take) peak = Math.Max(peak, Math.Abs(v));
                        return Fx.Finish((float[])take.Clone(), 0f, peak);
                    }
                    double hz = BandHitClips.FallbackHz(name);
                    var b = Fx.Buffer(hz > 0 ? 1.6 : 0.45);
                    if (hz > 0) Fx.Tone(b, 0, 1.6, hz, hz, 1f, 3);
                    else Fx.Knock(b, 0, name.EndsWith("kick") ? 90 : 220, 0.9f, 59);
                    return Fx.Finish(b, 0f, 0.3f);
                },
            };
        }

        private static SoundEntry Jingle(string key, double bpm, double beats, Action<Song> compose)
        {
            return new SoundEntry
            {
                Key = key,
                Category = SoundCategory.Jingle,
                Render = () =>
                {
                    var s = new Song { Key = key, Bpm = bpm, LengthBeats = beats, Loop = false, RoomSize = 0.6f, TargetRmsDb = -21 };
                    compose(s);
                    return Mixer.Render(s);
                },
            };
        }
    }
}
