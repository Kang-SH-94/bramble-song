// 역할: 몸짓 달래기에서 내 대답 음이 그 곡의 조 안 음인지, 몸짓 높낮이 순서가 라비 울음과 같은지 검사한다.
// 붙이는 곳: 없음 (EditMode 테스트). 버그(12-17): 첫 가락 음에 반음을 더해 바장조 곡에서 레♭·라♭이 울려 "음이 이상하다"는 소감.
using BrambleSong.Logic;
using BrambleSong.Logic.Sound;
using NUnit.Framework;

namespace BrambleSong.Tests
{
    public class GestureAnswerKeyTests
    {
        private static readonly int[] Major = { 0, 2, 4, 5, 7, 9, 11 };
        private static readonly int[] Minor = { 0, 2, 3, 5, 7, 8, 10 };

        private static bool InScale(int midi, int tonic, bool minor)
        {
            int pc = ((midi - tonic) % 12 + 12) % 12;
            return System.Array.IndexOf(minor ? Minor : Major, pc) >= 0;
        }

        private static bool IsMinor(ChordSpan c)
        {
            bool m3 = false, M3 = false;
            foreach (int iv in c.Intervals) { if (iv % 12 == 3) m3 = true; if (iv % 12 == 4) M3 = true; }
            return m3 && !M3;
        }

        [Test]
        public void AnxiousMouseAnswersStayInFMajor()
        {
            var song = CalmSongBook.Get("mouse", Mood.Anxious);
            Assume.That(song != null);
            var first = PhraseBook.ChordsPerBeat(song.Chords)[0];
            for (int k = 0; k < 4; k++)
            {
                int m = GestureCry.AnswerMidiInKey(first.Root, IsMinor(first), (PhraseKind)k);
                int pc = m % 12;
                Assert.AreNotEqual(1, pc, "레♭(C#)은 바장조 밖 음");
                Assert.AreNotEqual(8, pc, "라♭(G#)은 바장조 밖 음");
            }
        }

        [Test]
        public void EveryAnswerIsInTheSongKeyAndRange()
        {
            foreach (var pair in CalmSongBook.All)
            {
                var song = pair.Value;
                if (song == null || string.IsNullOrEmpty(song.Chords)) continue;
                var first = PhraseBook.ChordsPerBeat(song.Chords)[0];
                bool minor = IsMinor(first);
                for (int k = 0; k < 8; k++)
                {
                    int m = GestureCry.AnswerMidiInKey(first.Root, minor, (PhraseKind)k);
                    Assert.IsTrue(InScale(m, first.Root, minor), pair.Key + " 몸짓 " + k + " 음 " + m);
                    Assert.That(m, Is.InRange(GestureCry.AnswerMidiLow, GestureCry.AnswerMidiHigh), pair.Key + " 몸짓 " + k);
                }
            }
        }

        [Test]
        public void SongsStartOnTheirTonicChord()
        {
            // 대답 음의 조를 첫 화음으로 정하므로, 곡 가락이 대부분 그 조 안에 있어야 한다.
            foreach (var pair in CalmSongBook.All)
            {
                var song = pair.Value;
                if (song == null || string.IsNullOrEmpty(song.Chords) || song.MelodyPitches == null || song.MelodyPitches.Length == 0) continue;
                var first = PhraseBook.ChordsPerBeat(song.Chords)[0];
                bool minor = IsMinor(first);
                int inKey = 0;
                foreach (int p in song.MelodyPitches) if (InScale(p, first.Root, minor)) inKey++;
                Assert.GreaterOrEqual(inKey, song.MelodyPitches.Length * 0.85, pair.Key + " 가락이 첫 화음의 조와 안 맞는다");
            }
        }

        [Test]
        public void GestureOrderMatchesCryOrder()
        {
            for (int tonic = 0; tonic < 12; tonic++)
                foreach (bool minor in new[] { false, true })
                    for (int a = 0; a < 8; a++)
                        for (int b = 0; b < 8; b++)
                        {
                            int da = GestureCry.SemitonesFor((PhraseKind)a), db = GestureCry.SemitonesFor((PhraseKind)b);
                            if (da < db) Assert.Less(GestureCry.AnswerMidiInKey(tonic, minor, (PhraseKind)a), GestureCry.AnswerMidiInKey(tonic, minor, (PhraseKind)b));
                        }
        }

        [Test]
        public void DrumAnswerIsOneTunedHitInTomRange()
        {
            // 그림자표범(북) 소감 12-17: 북은 몸짓마다 4~8번 두드리는 토막이라 누를 때마다 연타가 났다. 이제 손북 한 번(높이 하나).
            for (int tonic = 0; tonic < 12; tonic++)
                foreach (bool minor in new[] { false, true })
                    for (int k = 0; k < 8; k++)
                    {
                        int m = GestureCry.DrumAnswerMidi(tonic, minor, (PhraseKind)k);
                        Assert.That(m, Is.InRange(CalmCueBook.MinMidi(CalmTone.Tom), CalmCueBook.MaxMidi(CalmTone.Tom)), "손북 음 범위 밖이면 옥타브가 접혀 높낮이 순서가 깨진다");
                        Assert.IsTrue(InScale(m, tonic, minor));
                        for (int b = 0; b < 8; b++)
                            if (GestureCry.SemitonesFor((PhraseKind)k) < GestureCry.SemitonesFor((PhraseKind)b))
                                Assert.Less(m, GestureCry.DrumAnswerMidi(tonic, minor, (PhraseKind)b));
                    }
        }
    }
}
