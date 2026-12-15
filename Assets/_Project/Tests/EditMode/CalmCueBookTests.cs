// 역할: 달래기 장식 소리(CalmCueBook) 규칙 테스트. 모든 소리가 화음 음인지, 소리 파일 범위 안인지, 도입이 박마다 나는지,
//       끝 화음이 으뜸화음 근음으로 닫히는지, 북 높이 싣기가 화음을 따르는지.
// 붙이는 곳: 없음 (EditMode 테스트, 자동 검사에서도 돈다).
using System.Collections.Generic;
using BrambleSong.Logic;
using BrambleSong.Logic.Sound;
using NUnit.Framework;

namespace BrambleSong.Tests
{
    public class CalmCueBookTests
    {
        private static bool InChord(ChordSpan c, int midi)
        {
            int pc = ((midi % 12) + 12) % 12;
            foreach (int iv in c.Intervals) if ((c.Root + iv) % 12 == pc) return true;
            return false;
        }

        private static void AssertCuesValid(CueNote[] b, int n)
        {
            Assert.Greater(n, 0);
            Assert.LessOrEqual(n, CalmCueBook.MaxCues);
            for (int i = 0; i < n; i++)
            {
                Assert.GreaterOrEqual(b[i].Offset, 0);
                Assert.GreaterOrEqual(b[i].Midi, CalmCueBook.MinMidi(b[i].Tone), b[i].Tone.ToString());
                Assert.LessOrEqual(b[i].Midi, CalmCueBook.MaxMidi(b[i].Tone), b[i].Tone.ToString());
                Assert.That(b[i].Velocity, Is.InRange(0.05f, 1f));
            }
        }

        [Test]
        public void EveryCueIsAChordToneInRange()
        {
            var b = new CueNote[CalmCueBook.MaxCues];
            foreach (var chart in CalmSongBook.All.Values)
            {
                var table = PhraseBook.ChordsPerBeat(chart.Chords);
                double spb = 60.0 / chart.Bpm;
                foreach (var chord in table)
                {
                    int n = CalmCueBook.JudgeChime(chord, true, b); AssertCuesValid(b, n); Assert.IsTrue(InChord(chord, b[0].Midi));
                    n = CalmCueBook.JudgeChime(chord, false, b); AssertCuesValid(b, n); Assert.IsTrue(InChord(chord, b[0].Midi));
                    n = CalmCueBook.MissNote(chord, b); AssertCuesValid(b, n); Assert.IsTrue(InChord(chord, b[0].Midi));
                    n = CalmCueBook.Sigh(chord, spb, b); AssertCuesValid(b, n);
                    for (int i = 0; i < n; i++) Assert.IsTrue(InChord(chord, b[i].Midi));
                    n = CalmCueBook.Pickup(chord, spb, b); AssertCuesValid(b, n);
                    for (int i = 0; i < n; i++) Assert.IsTrue(InChord(chord, b[i].Midi));
                }
                for (int beats = 4; beats <= 8; beats++) AssertCuesValid(b, CalmCueBook.Intro(table, beats, spb, b));
                AssertCuesValid(b, CalmCueBook.Cadence(table, spb, b));
            }
        }

        [Test]
        public void IntroSoundsOnEveryBeat()
        {
            var b = new CueNote[CalmCueBook.MaxCues];
            var table = PhraseBook.ChordsPerBeat("C:4 F:4 G:4 C:4");
            int n = CalmCueBook.Intro(table, 6, 0.5, b);
            var beats = new HashSet<int>();
            for (int i = 0; i < n; i++) if (b[i].Tone == CalmTone.Chime) beats.Add((int)System.Math.Round(b[i].Offset / 0.5));
            Assert.AreEqual(6, beats.Count, "박을 셀 수 있게 박마다 종소리가 있어야 해요");
        }

        [Test]
        public void CadenceEndsOnHomeRoot()
        {
            var b = new CueNote[CalmCueBook.MaxCues];
            var table = PhraseBook.ChordsPerBeat("Am:4 F:4 G:4 E:4");
            int n = CalmCueBook.Cadence(table, 0.5, b);
            CueNote lastHum = default(CueNote);
            for (int i = 0; i < n; i++) if (b[i].Tone == CalmTone.Hum && b[i].Offset >= lastHum.Offset) lastHum = b[i];
            Assert.AreEqual(9, lastHum.Midi % 12, "라비 노래는 으뜸화음 근음(A)으로 끝나야 해요");
        }

        [Test]
        public void HarmonyIsAChordToneAbove()
        {
            var table = PhraseBook.ChordsPerBeat("C:4 Am:4 Dm:4 G7:4");
            foreach (var chord in table)
                for (int m = 55; m <= 84; m++)
                {
                    int h = CalmCueBook.HarmonyAbove(chord, m);
                    Assert.Greater(h, m);
                    Assert.LessOrEqual(h - m, 9);
                    Assert.IsTrue(InChord(chord, h), chord.Name + " " + m + " -> " + h);
                }
        }

        [Test]
        public void TunedDrumsFollowTheChord()
        {
            var table = PhraseBook.ChordsPerBeat("C:4 F:4 G:4 Am:4");
            foreach (var chord in table)
            {
                int mid = PhraseBook.DrumMid, high = PhraseBook.DrumHigh, low = PhraseBook.DrumLow;
                Assert.IsTrue(CalmCueBook.TuneDrum(chord, ref mid));
                Assert.IsTrue(CalmCueBook.TuneDrum(chord, ref high));
                Assert.IsFalse(CalmCueBook.TuneDrum(chord, ref low), "낮은 북은 박의 뼈대라 그대로");
                Assert.IsTrue(InChord(chord, mid));
                Assert.IsTrue(InChord(chord, high));
                Assert.GreaterOrEqual(mid, CalmCueBook.MinMidi(CalmTone.Tom));
                Assert.LessOrEqual(high, CalmCueBook.MaxMidi(CalmTone.Tom));
            }
        }

        [Test]
        public void EveryToneHeightHasASoundFile()
        {
            var keys = new HashSet<string>();
            foreach (var e in SoundBank.All()) keys.Add(e.Key);
            foreach (var tone in CalmCueBook.AllTones)
                for (int m = CalmCueBook.MinMidi(tone); m <= CalmCueBook.MaxMidi(tone); m++)
                {
                    float pitch;
                    int anchor = CalmCueBook.Anchor(tone, m, out pitch);
                    Assert.IsTrue(keys.Contains(CalmCueBook.Key(tone, anchor)), CalmCueBook.Key(tone, anchor));
                    Assert.That(pitch, Is.InRange(0.88f, 1.13f), "재생 속도로 옮기는 폭은 ±2반음까지");
                }
        }
    }
}
