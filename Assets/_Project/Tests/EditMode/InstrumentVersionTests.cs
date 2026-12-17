// 역할: 악기 버전(나무·전자·신시사이저 소리) 규칙 테스트. 공방 단계로 열리고, 키 수(다듬기)와 따로 움직이는지 본다.
using BrambleSong.Logic;
using BrambleSong.Logic.Sound;
using NUnit.Framework;

namespace BrambleSong.Tests
{
    public class InstrumentVersionTests
    {
        [Test]
        public void OldSaveReadsAsWood()
        {
            var save = new SaveData();
            save.InstrumentVersions = null; // 옛 저장(칸 없음)
            Assert.AreEqual(InstrumentVersionRules.Wood, save.InstrumentVersionOf(Instrument.Flute));
            Assert.AreEqual(InstrumentVersionRules.Wood, InstrumentVersionRules.Current(save, Instrument.Harp));
        }

        [Test]
        public void VersionsOpenByWorkshopLevel()
        {
            var save = new SaveData();
            save.SetLevel(BuildingId.Workshop, 1);
            Assert.IsFalse(InstrumentVersionRules.Select(save, Instrument.Flute, InstrumentVersionRules.Electric), "공방 1레벨은 나무만");
            save.SetLevel(BuildingId.Workshop, 2);
            Assert.IsTrue(InstrumentVersionRules.Select(save, Instrument.Flute, InstrumentVersionRules.Electric));
            Assert.IsFalse(InstrumentVersionRules.Select(save, Instrument.Flute, InstrumentVersionRules.Synth), "신시사이저는 공방 3레벨");
            save.SetLevel(BuildingId.Workshop, 3);
            Assert.IsTrue(InstrumentVersionRules.Select(save, Instrument.Flute, InstrumentVersionRules.Synth));
            Assert.AreEqual(InstrumentVersionRules.Synth, InstrumentVersionRules.Current(save, Instrument.Flute));
            Assert.IsTrue(InstrumentVersionRules.Select(save, Instrument.Flute, InstrumentVersionRules.Wood), "언제든 나무로 돌아갈 수 있다");
        }

        [Test]
        public void CannotPickVersionOfInstrumentNotOwned()
        {
            var save = new SaveData();
            save.SetLevel(BuildingId.Workshop, 3);
            Assert.IsFalse(InstrumentVersionRules.Select(save, Instrument.Harp, InstrumentVersionRules.Electric));
            Assert.AreEqual(InstrumentVersionRules.Wood, save.InstrumentVersionOf(Instrument.Harp));
        }

        [Test]
        public void VersionAndKeyCountAreSeparate()
        {
            // 예전엔 다듬기(키 수)를 하면 소리가 저절로 전자로 바뀌었다. 이제 둘은 따로다.
            var save = new SaveData();
            save.SetLevel(BuildingId.Workshop, 3);
            save.SetInstrumentGrade(Instrument.Flute, 3);
            Assert.AreEqual(InstrumentVersionRules.Wood, InstrumentVersionRules.Current(save, Instrument.Flute), "8키여도 나무 소리");
            InstrumentVersionRules.Select(save, Instrument.Flute, InstrumentVersionRules.Synth);
            Assert.AreEqual(3, save.InstrumentGradeOf(Instrument.Flute));
            save.SetInstrumentGrade(Instrument.Flute, 1);
            Assert.AreEqual(InstrumentVersionRules.Synth, InstrumentVersionRules.Current(save, Instrument.Flute), "4키여도 신시사이저 소리");
        }

        [Test]
        public void EveryInstrumentSoundsDifferentPerVersion()
        {
            // 북도 버전마다 소리가 달라야 한다(전자 드럼, 신스 드럼). 하프 신시사이저는 피리와 다른 뜯는 신스.
            foreach (Instrument inst in System.Enum.GetValues(typeof(Instrument)))
            {
                var wood = CalmSongBook.PlayerVoice(inst, 59, 1);
                var electric = CalmSongBook.PlayerVoice(inst, 59, 2);
                var synth = CalmSongBook.PlayerVoice(inst, 59, 3);
                Assert.AreNotEqual(wood, electric, inst + " 나무/전자");
                Assert.AreNotEqual(electric, synth, inst + " 전자/신시");
                Assert.AreNotEqual(wood, synth, inst + " 나무/신시");
            }
            Assert.AreNotEqual(CalmSongBook.PlayerVoice(Instrument.Flute, 60, 3), CalmSongBook.PlayerVoice(Instrument.Harp, 60, 3));
        }

        [Test]
        public void NewVoicesMakeSound()
        {
            foreach (var v in new[] { Voice.DrumMachine, Voice.SynthDrum, Voice.SynthPluck })
                foreach (int m in new[] { PhraseBook.DrumLow, PhraseBook.DrumMid, PhraseBook.DrumHigh, PhraseBook.DrumSlap, 72 })
                {
                    var b = Voices.Render(v, m, 0.3, 1f, 7);
                    float peak = 0;
                    foreach (var s in b) peak = System.Math.Max(peak, System.Math.Abs(s));
                    Assert.Greater(peak, 0.05f, v + " " + m);
                    Assert.LessOrEqual(peak, 1.5f, v + " " + m);
                }
        }
    }
}
