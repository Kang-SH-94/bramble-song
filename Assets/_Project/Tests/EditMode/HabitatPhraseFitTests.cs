// 역할: 서식지 가락 토막의 음 길이 맞춤 테스트 (모든 음이 2박 칸 안, 다음 음 전에 끝남, 반 박 칸 끝에 맞춤).
using BrambleSong.Logic;
using BrambleSong.Logic.Sound;
using NUnit.Framework;

namespace BrambleSong.Tests
{
    public class HabitatPhraseFitTests
    {
        private static readonly Instrument[] Instruments = { Instrument.Flute, Instrument.Harp, Instrument.Drum };

        [Test]
        public void EveryNoteEndsInsideTheTwoBeatSlotOnTheGrid()
        {
            double step = 60.0 / 72 / 2; // 샘가 72 BPM의 반 박
            double slot = HabitatPhraseBook.PhraseBeats * step * 2;
            var buffer = new PhraseNote[PhraseBook.MaxNotes];
            var chord = new ChordSpan();
            foreach (var inst in Instruments)
                for (int k = 0; k < 8; k++)
                {
                    int n = PhraseBook.Render((PhraseKind)k, inst, chord, 60, step, buffer);
                    HabitatPhraseFit.Fit(buffer, n, step, slot);
                    for (int i = 0; i < n; i++)
                    {
                        string at = inst + " " + (PhraseKind)k + " " + i;
                        double end = buffer[i].Offset + buffer[i].Length;
                        Assert.LessOrEqual(end, slot + 1e-9, at + " 2박 칸을 넘는다");
                        if (i + 1 < n) Assert.LessOrEqual(end, buffer[i + 1].Offset + 1e-9, at + " 다음 음과 겹친다");
                        // 한 칸 이상인 음은 반 박 칸 끝 바로 앞에서 끝난다(박이 또렷하게).
                        bool cutByNext = i + 1 < n && System.Math.Abs(end - buffer[i + 1].Offset) < 1e-9;
                        if (!cutByNext && buffer[i].Length >= step * 0.75)
                        {
                            double gridEnd = end + step * HabitatPhraseFit.Gap;
                            Assert.AreEqual(0, System.Math.IEEERemainder(gridEnd, step), 1e-6, at + " 칸 끝에 안 맞는다");
                        }
                    }
                }
        }

        [Test]
        public void LongEndNoteIsCutToSlot()
        {
            double step = 0.4, slot = 1.6;
            var b = new PhraseNote[2];
            b[0] = new PhraseNote { Offset = 0, Length = 0.36 };
            b[1] = new PhraseNote { Offset = 1.2, Length = 1.2 }; // 끝 음을 3칸 끌던 것
            HabitatPhraseFit.Fit(b, 2, step, slot);
            Assert.AreEqual(0.4 - 0.4 * HabitatPhraseFit.Gap, b[0].Length, 1e-9);
            Assert.AreEqual(0.4 - 0.4 * HabitatPhraseFit.Gap, b[1].Length, 1e-9, "칸 끝에서 끊긴다");
        }
    }
}
