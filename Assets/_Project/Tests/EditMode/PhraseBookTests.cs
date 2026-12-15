// 역할: 가락 토막(PhraseBook)과 서식지 반주(HabitatBackingBook) 규칙 테스트. 음 높이가 소리 파일 범위 안, 화음 음 사용, 악기마다 다른 모양, 화음표, 메모리 안 쓰기.
// 붙이는 곳: 없음 (EditMode 테스트, 자동 검사에서도 돈다).
using System.Collections.Generic;
using BrambleSong.Logic;
using BrambleSong.Logic.Sound;
using NUnit.Framework;

namespace BrambleSong.Tests
{
    public class PhraseBookTests
    {
        private static readonly PhraseKind[] Kinds = { PhraseKind.Fall, PhraseKind.Swell, PhraseKind.Bounce, PhraseKind.Trill, PhraseKind.Leap, PhraseKind.Turn, PhraseKind.Climb, PhraseKind.Hush };
        private static readonly Instrument[] Instruments = { Instrument.Flute, Instrument.Drum, Instrument.Harp };

        [Test]
        public void EveryPhraseFitsNoteRangeAndBuffer()
        {
            var buffer = new PhraseNote[PhraseBook.MaxNotes];
            foreach (var chart in CalmSongBook.All.Values)
            {
                var table = PhraseBook.ChordsPerBeat(chart.Chords);
                foreach (var chord in table)
                    foreach (var inst in Instruments)
                        foreach (var kind in Kinds)
                        {
                            int n = PhraseBook.Render(kind, inst, chord, chart.LanePitches[0], chart.StepSeconds, buffer);
                            Assert.Greater(n, 0);
                            Assert.LessOrEqual(n, PhraseBook.MaxNotes);
                            double last = -1;
                            for (int i = 0; i < n; i++)
                            {
                                Assert.That(buffer[i].Midi, Is.InRange(PhraseBook.NoteMin, PhraseBook.NoteMax), chart.BackingKey + " " + inst + " " + kind);
                                Assert.GreaterOrEqual(buffer[i].Offset, last, "음은 시간 순서");
                                Assert.Greater(buffer[i].Length, 0);
                                Assert.That(buffer[i].Velocity, Is.InRange(0.05f, 1f));
                                last = buffer[i].Offset;
                            }
                            // 토막 하나는 두 박(8분 네 칸) 안에서 시작음이 끝난다: 다음 토막과 너무 겹치지 않게.
                            Assert.Less(buffer[n - 1].Offset, chart.StepSeconds * 4 + 1e-6, chart.BackingKey + " " + inst + " " + kind);
                        }
            }
        }

        [Test]
        public void EveryPhraseNoteHasASoundFile()
        {
            var keys = new HashSet<string>();
            foreach (var p in CalmSongBook.AllPlayerNotes()) keys.Add(CalmSongBook.NoteKey(p.Key, p.Value));
            for (int m = PhraseBook.NoteMin; m <= PhraseBook.NoteMax; m++)
                foreach (var inst in Instruments) Assert.IsTrue(keys.Contains(CalmSongBook.NoteKey(inst, m)), inst + " " + m);
        }

        [Test]
        public void MelodicPhrasesUseChordTones()
        {
            var chord = Notation.Progression("Am:4")[0];
            foreach (var inst in new[] { Instrument.Harp })
                foreach (var kind in new[] { PhraseKind.Fall, PhraseKind.Swell, PhraseKind.Bounce })
                    foreach (var note in PhraseBook.Render(kind, inst, chord, 64, 0.3))
                    {
                        int pc = note.Midi % 12;
                        Assert.IsTrue(pc == 9 || pc == 0 || pc == 4, inst + " " + kind + " 음 " + note.Midi + "은 A 단조 화음 음");
                    }
        }

        [Test]
        public void InstrumentsShapeTheSamePhraseDifferently()
        {
            var chord = Notation.Progression("C:4")[0];
            foreach (var kind in Kinds)
            {
                var flute = PhraseBook.Render(kind, Instrument.Flute, chord, 72, 0.3);
                var harp = PhraseBook.Render(kind, Instrument.Harp, chord, 72, 0.3);
                var drum = PhraseBook.Render(kind, Instrument.Drum, chord, 72, 0.3);
                Assert.IsFalse(SameShape(flute, harp), kind + " 피리/하프");
                Assert.IsFalse(SameShape(flute, drum), kind + " 피리/북");
                // 북은 화음과 상관없이 북 네 종류만 친다.
                foreach (var n in drum)
                    Assert.That(new[] { PhraseBook.DrumLow, PhraseBook.DrumMid, PhraseBook.DrumHigh, PhraseBook.DrumSlap }, Does.Contain(n.Midi));
            }
        }

        [Test]
        public void ChordTableHasOneChordPerBeatAndWraps()
        {
            var table = PhraseBook.ChordsPerBeat("C:4 Am:2 F:1 G:1");
            Assert.AreEqual(8, table.Length);
            Assert.AreEqual("C", table[3].Name);
            Assert.AreEqual("Am", table[4].Name);
            Assert.AreEqual("Am", table[5].Name);
            Assert.AreEqual("F", table[6].Name);
            Assert.AreEqual("G", table[7].Name);
            Assert.AreEqual("C", PhraseBook.ChordAt(table, 8.5).Name);
            Assert.AreEqual("G", PhraseBook.ChordAt(table, -0.5).Name);
            Assert.AreEqual(1.5, PhraseBook.SnapToHalfBeat(1.3), 1e-9);
            Assert.AreEqual(2.0, PhraseBook.SnapToHalfBeat(1.8), 1e-9);
        }

        [Test]
        public void SmallBufferIsRejected()
        {
            var chord = Notation.Progression("C:4")[0];
            Assert.Throws<System.ArgumentException>(() => PhraseBook.Render(PhraseKind.Fall, Instrument.Flute, chord, 72, 0.3, new PhraseNote[3]));
        }

        [Test]
        public void EveryHabitatHasAQuietBackingLoopWithChords()
        {
            var keys = new HashSet<string>();
            foreach (var e in SoundBank.All()) keys.Add(e.Key);
            foreach (HabitatId id in System.Enum.GetValues(typeof(HabitatId)))
            {
                var b = HabitatBackingBook.Get(id);
                Assert.AreEqual(id, b.Habitat);
                Assert.IsTrue(keys.Contains(b.Key), b.Key);
                var table = PhraseBook.ChordsPerBeat(b.Chords);
                Assert.AreEqual(b.LoopBeats, table.Length, 1e-9, b.Key + ": 화음 길이 = 한 바퀴");
                Assert.AreEqual(0, b.LoopBeats % 4, 1e-9, b.Key + ": 마디 단위");
            }
            // 한 바퀴 샘플 수가 정확해야 이어 틀어도 박이 밀리지 않는다.
            var glade = HabitatBackingBook.Get(HabitatId.Glade);
            var sound = Mixer.Render(HabitatBackingBook.BuildSong(glade));
            Assert.AreEqual((int)System.Math.Round(glade.LoopSeconds * SoundMath.SampleRate), sound.Frames);
            Assert.Less(Mixer.Peak(sound.Samples), 0.5f, "조용한 반주");
        }

        private static bool SameShape(PhraseNote[] a, PhraseNote[] b)
        {
            if (a.Length != b.Length) return false;
            for (int i = 0; i < a.Length; i++)
                if (System.Math.Abs(a[i].Offset - b[i].Offset) > 1e-6 || a[i].Midi != b[i].Midi) return false;
            return true;
        }

        [Test]
        public void LongFluteNotesCoverEveryHeight()
        {
            // 토막의 긴 끝음·홀드가 짧은 음 파일에서 툭 끊기지 않게, 모든 피리 높이에 긴 음 파일이 있어야 한다.
            var keys = new HashSet<string>();
            foreach (var e in SoundBank.All()) keys.Add(e.Key);
            for (int m = PhraseBook.NoteMin; m <= PhraseBook.NoteMax; m++)
            {
                float pitch;
                int anchor = CalmSongBook.LongNoteAnchor(m, out pitch);
                Assert.IsTrue(keys.Contains(CalmSongBook.LongNoteKey(Instrument.Flute, anchor)), m.ToString());
                Assert.That(pitch, Is.InRange(0.94f, 1.06f), "재생 속도로 옮기는 폭은 ±1반음까지");
            }
        }

        [Test]
        public void LongPhraseNotesAreLongerThanShortFiles()
        {
            // 짧은 파일보다 긴 끝음이 실제로 있는지(없으면 긴 음 파일이 쓰일 일이 없다).
            var buffer = new PhraseNote[PhraseBook.MaxNotes];
            var chord = PhraseBook.ChordsPerBeat("C:4")[0];
            bool any = false;
            foreach (var kind in Kinds)
            {
                int n = PhraseBook.Render(kind, Instrument.Flute, chord, 72, 0.3, buffer);
                for (int i = 0; i < n; i++) if (buffer[i].Length > CalmSongBook.ShortFluteSeconds) any = true;
            }
            Assert.IsTrue(any);
        }
    }
}
