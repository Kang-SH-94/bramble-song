// 역할: 달래기 몸짓 울음 규칙 테스트(몸짓마다 높이가 다르고, 날카롭게 높지 않고, 모든 종에 몸짓 울음 소리가 있다).
// 붙이는 곳: 없음 (EditMode 테스트). 시험 소감: 부름이 라비 소리 같지 않고 높아서 듣기 싫었다.
using System.Collections.Generic;
using System.IO;
using System.Linq;
using BrambleSong.Logic;
using BrambleSong.Logic.Sound;
using NUnit.Framework;

namespace BrambleSong.Tests
{
    public class GestureCryTests
    {
        [Test]
        public void EveryGestureHasItsOwnPitch()
        {
            var seen = new HashSet<int>();
            for (int k = 0; k < 8; k++) Assert.IsTrue(seen.Add(GestureCry.SemitonesFor((PhraseKind)k)), "몸짓 " + k + " 높이가 겹침");
        }

        [Test]
        public void PitchStaysGentle()
        {
            for (int k = 0; k < 8; k++)
            {
                int st = GestureCry.SemitonesFor((PhraseKind)k);
                Assert.That(st, Is.InRange(-12, 7), "울음을 너무 높이거나 낮추면 그 라비 소리로 안 들린다");
            }
        }

        [Test]
        public void EverySpeciesHasGestureCrySound()
        {
            var keys = new HashSet<string>(SoundBank.All().Select(e => e.Key));
            foreach (var id in MonsterCallBook.Species)
            {
                string key = SoundKeys.MonsterGesture(id);
                Assert.AreEqual("monster.gesture." + id, key);
                Assert.IsTrue(keys.Contains(key), key + " 소리가 없음");
            }
            Assert.AreEqual(SoundKeys.MonsterGestureDefault, SoundKeys.MonsterGesture("unknown_species"));
        }

        [Test]
        public void GestureCryIsShortSoBeatsDoNotBlur()
        {
            var entry = SoundBank.All().First(e => e.Key == "monster.gesture.fox");
            var sound = entry.Render();
            Assert.Less(sound.Seconds, 0.7, "몸짓 울음이 길면 다음 박 울음과 겹쳐 박이 안 느껴진다");
            Assert.Greater(sound.Seconds, 0.05);
        }

        /// <summary>들소 울음은 실제 소 녹음이어야 한다(합성 울음이 "울음소리처럼 안 들린다"는 소감). 파일이 빠지면 조용히 옛 합성음으로 돌아가므로 지킨다.</summary>
        [Test]
        public void BisonCryUsesTheRecording()
        {
            string root = Path.GetFullPath(TestContext.CurrentContext.TestDirectory);
            while (root != null && !Directory.Exists(Path.Combine(root, "SoundSamples"))) root = Path.GetDirectoryName(root);
            if (root == null) root = Directory.GetCurrentDirectory(); // Unity 테스트 실행기: 프로젝트 폴더에서 돈다
            SampleLibrary.Clear();
            try
            {
                SampleLibrary.LoadFolder(Path.Combine(root, "SoundSamples"));
                Assert.IsNotNull(SampleLibrary.CallOf("bison"), "SoundSamples/calls/bison.pcm이 없다");
                var cry = SoundBank.All().First(e => e.Key == "monster.call.bison").Render();
                Assert.That(cry.Seconds, Is.InRange(2.0, 3.0), "녹음 울음 길이가 아니다");
                Assert.LessOrEqual(Mixer.Peak(cry.Samples), 0.351f);
                var gesture = SoundBank.All().First(e => e.Key == "monster.gesture.bison").Render();
                Assert.Less(gesture.Seconds, 0.7, "몸짓 울음이 길면 다음 박 울음과 겹친다");
                Assert.Greater(Mixer.RmsDb(gesture.Samples), -25f, "몸짓 울음이 녹음의 작은 앞부분에서 잘렸다");
            }
            finally { SampleLibrary.Clear(); }
        }
    }
}
