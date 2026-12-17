// 역할: 박 방식 3번(강약 박·세기 높이)과 녹음 악기 음색 고르기 테스트. 붙이는 곳: 없음(EditMode 테스트).
using BrambleSong.Logic;
using BrambleSong.Logic.Sound;
using NUnit.Framework;

namespace BrambleSong.Tests
{
    public class CalmGuideBeatTests
    {
        [Test]
        public void Bar_starts_every_four_beats()
        {
            Assert.IsTrue(GestureRules.IsBarStart(0));
            Assert.IsFalse(GestureRules.IsBarStart(1));
            Assert.IsTrue(GestureRules.IsBarStart(4));
            Assert.IsTrue(GestureRules.IsBarStart(8));
        }

        [Test]
        public void Count_goes_sol_mi_re_then_high_do()
        {
            Assume.That(GestureRules.AccentedGuide);
            Assert.AreEqual(new[] { 0, 1, 2, 3 }, new[] { 0, 1, 2, 3 }.Select4(i => GestureRules.CountToneIndex(i, 4)));
        }

        [Test]
        public void Last_count_is_always_the_high_signal()
        {
            for (int beats = 2; beats <= 6; beats++) Assert.AreEqual(3, GestureRules.CountToneIndex(beats - 1, beats));
        }

        [Test]
        public void Player_instruments_use_chosen_recordings()
        {
            Assume.That(CalmSongBook.RecordedInstruments);
            Assert.AreEqual(Voice.Ocarina, CalmSongBook.PlayerVoice(Instrument.Flute, 72));
            Assert.AreEqual(Voice.FolkHarp, CalmSongBook.PlayerVoice(Instrument.Harp, 60));
            Assert.AreEqual(Voice.HandDrum, CalmSongBook.PlayerVoice(Instrument.Drum, 55)); // 북은 지금 게임 손북 그대로
            Assert.IsTrue(CalmSongBook.HasElectricTone(Instrument.Drum)); // 12-17: 북도 전자 드럼·신스 드럼 버전이 생겼다
            Assert.AreNotEqual(CalmSongBook.NoteKey(Instrument.Flute, 72), CalmSongBook.NoteKey(Instrument.Flute, 72, 2));
            Assert.AreNotEqual(CalmSongBook.NoteKey(Instrument.Flute, 72, 2), CalmSongBook.NoteKey(Instrument.Flute, 72, 3));
            Assert.AreNotEqual(CalmSongBook.NoteKey(Instrument.Drum, 50), CalmSongBook.NoteKey(Instrument.Drum, 50, 3));
        }

        [Test]
        public void Electric_tiers_use_chosen_tones()
        {
            // 전자 버전: 피리 = 전자 오르간, 하프 = 녹음 전자 피아노, 북 = 전자 드럼.
            // 신시사이저 버전: 피리 = 부드러운 신스, 하프 = 뜯는 신스, 북 = 신스 드럼 (12-17 시안 승인).
            Assert.AreEqual(Voice.ElectricOrgan, CalmSongBook.PlayerVoice(Instrument.Flute, 72, 2));
            Assert.AreEqual(Voice.EPiano, CalmSongBook.PlayerVoice(Instrument.Harp, 60, 2));
            Assert.AreEqual(Voice.SynthLead, CalmSongBook.PlayerVoice(Instrument.Flute, 72, 3));
            Assert.AreEqual(Voice.SynthPluck, CalmSongBook.PlayerVoice(Instrument.Harp, 60, 3));
            Assert.AreEqual(Voice.DrumMachine, CalmSongBook.PlayerVoice(Instrument.Drum, 55, 2));
            Assert.AreEqual(Voice.SynthDrum, CalmSongBook.PlayerVoice(Instrument.Drum, 55, 3));
            Assert.AreEqual(CalmSongBook.PlayerVoice(Instrument.Flute, 72), CalmSongBook.PlayerVoice(Instrument.Flute, 72, 1));
            // 이어지는 음색만 긴 음 파일을 쓴다(건반 피아노·뜯는 하프는 저절로 잦아든다).
            Assert.IsTrue(CalmSongBook.HasLongNotes(Instrument.Flute, 2));
            Assert.IsTrue(CalmSongBook.HasLongNotes(Instrument.Flute, 3));
            Assert.IsFalse(CalmSongBook.HasLongNotes(Instrument.Harp, 3), "뜯는 신스는 저절로 잦아든다");
            Assert.IsFalse(CalmSongBook.HasLongNotes(Instrument.Harp, 2));
            Assert.IsFalse(CalmSongBook.HasLongNotes(Instrument.Harp, 1));
            Assert.AreEqual(CalmSongBook.LongNoteKey(Instrument.Flute, 60), CalmSongBook.LongNoteKey(Instrument.Flute, 60, 1));
            Assert.AreNotEqual(CalmSongBook.LongNoteKey(Instrument.Flute, 60, 2), CalmSongBook.LongNoteKey(Instrument.Flute, 60, 3));
        }

        [Test]
        public void Every_tier_long_note_is_in_sound_bank()
        {
            var keys = new System.Collections.Generic.HashSet<string>();
            foreach (var e in SoundBank.All()) keys.Add(e.Key);
            foreach (var inst in new[] { Instrument.Flute, Instrument.Harp })
                for (int t = 1; t <= 3; t++)
                {
                    Assert.IsTrue(keys.Contains(CalmSongBook.NoteKey(inst, 72, t)), inst + " " + t);
                    if (!CalmSongBook.HasLongNotes(inst, t)) continue;
                    foreach (int a in CalmSongBook.LongNoteAnchors())
                        Assert.IsTrue(keys.Contains(CalmSongBook.LongNoteKey(inst, a, t)), inst + " " + t + " " + a);
                }
        }

        [Test]
        public void Recorded_voice_without_samples_still_makes_sound()
        {
            // 녹음 폴더가 없을 때(자동 검사 등)도 무음이 되지 않고 코드 음색으로 난다.
            SampleLibrary.Clear();
            foreach (var v in new[] { Voice.Ocarina, Voice.FolkHarp, Voice.EPiano, Voice.SynthLead, Voice.ElectricOrgan })
            {
                var b = Voices.Render(v, 72, 0.3, 1f, 1);
                float peak = 0;
                foreach (var x in b) peak = System.Math.Max(peak, System.Math.Abs(x));
                Assert.Greater(peak, 0.01f, v.ToString());
            }
        }

        [Test]
        public void Sample_is_pitched_to_target()
        {
            // 440Hz(A4 = 69) 사인 녹음을 넣고 81(한 옥타브 위)로 내면 주기가 절반이 된다.
            SampleLibrary.Clear();
            int sr = SoundMath.SampleRate;
            var data = new float[sr];
            for (int i = 0; i < data.Length; i++) data[i] = (float)System.Math.Sin(2 * System.Math.PI * 440 * i / sr);
            SampleLibrary.Register(Voice.Ocarina, 69, data);
            var b = new float[sr / 4];
            SampleLibrary.Render(Voice.Ocarina, b, 81, b.Length, 0.05, true);
            int crossings = 0;
            for (int i = 1000; i < 1000 + sr / 10; i++) if (b[i - 1] < 0 && b[i] >= 0) crossings++;
            SampleLibrary.Clear();
            Assert.That(crossings, Is.InRange(86, 90)); // 880Hz × 0.1초 = 88
        }
    }

    internal static class ArrayTestExt
    {
        public static int[] Select4(this int[] a, System.Func<int, int> f)
        {
            var r = new int[a.Length];
            for (int i = 0; i < a.Length; i++) r[i] = f(a[i]);
            return r;
        }
    }
}
