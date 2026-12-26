// 역할: 노래에 맞춘 타격음(BandHitVoice), 긴 노트 굴리기(BandHoldRoll), 타격음 크기 옵션이 맞게 도는지 테스트.
// 붙이는 곳: 없음 (EditMode 테스트).
using System;
using System.Collections.Generic;
using System.IO;
using BrambleSong.Logic;
using BrambleSong.Logic.Sound;
using NUnit.Framework;

namespace BrambleSong.Tests
{
    public class BandHitVoiceTests
    {
        [Test]
        public void DawnRushHitsAreDrumsAllTheWayThrough()
        {
            int steps = BandSongBook.Get(BandSongId.DawnRush).Bars * BandSongBook.StepsPerBar;
            bool kick = false, snare = false;
            for (double step = 0; step <= steps + 8; step += 0.5) // 곡 끝을 조금 넘겨도 오류가 없어야 한다
            {
                float volume;
                string key = BandHitVoice.KeyAt(BandSongId.DawnRush, step, BandJudge.Perfect, out volume);
                kick |= key == SoundKeys.BandHitKick;
                snare |= key == SoundKeys.BandHitSnare;
                Assert.IsTrue(key == SoundKeys.BandHitKick || key == SoundKeys.BandHitSnare, "칸 " + step);
                Assert.That(volume, Is.InRange(0.49f, 1.36f), "칸 " + step);
                float good;
                BandHitVoice.KeyAt(BandSongId.DawnRush, step, BandJudge.Good, out good);
                Assert.Less(good, volume, "좋아요는 완벽보다 여리게");
            }
            Assert.IsTrue(kick && snare, "큰북과 작은북이 모두 나온다");
        }

        [Test]
        public void OtherSongsKeepTheOriginalTap()
        {
            foreach (var id in BandSongBook.Order)
            {
                if (id == BandSongId.DawnRush) continue;
                float volume;
                Assert.AreEqual(SoundKeys.BandHitPerfect, BandHitVoice.KeyAt(id, 12, BandJudge.Perfect, out volume), id.ToString());
                Assert.AreEqual(BandHitSound.TapVolume, volume);
            }
        }

        [TestCase("kick")]
        [TestCase("snare")]
        public void DrumRecordingsAreInTheRepository(string name)
        {
            string root = TestContext.CurrentContext.TestDirectory;
            while (root != null && !Directory.Exists(Path.Combine(root, "SoundSamples"))) root = Path.GetDirectoryName(root);
            if (root == null) Assert.Ignore("저장소 폴더를 찾지 못했다");
            FileAssert.Exists(Path.Combine(root, "SoundSamples", SampleLibrary.HitFolder, name + ".pcm"));
        }

        private static BandPlaySession OneHold(out BandChartNote note)
        {
            note = new BandChartNote { Step = 10, Lane = 1, HoldSteps = 4 }; // 2.0초부터 2.8초까지, 4분음표 둘
            return new BandPlaySession(new List<BandChartNote> { note }, 0.2);
        }

        // 1/60초마다 돌리며 나온 굴림을 모은다. releaseAt에 손을 뗀다.
        private static List<KeyValuePair<double, float>> Play(double releaseAt)
        {
            BandChartNote n;
            var session = OneHold(out n);
            var roll = new BandHoldRoll();
            var result = new List<KeyValuePair<double, float>>();
            bool pressed = false, released = false;
            for (double t = 1.9; t < 3.2; t += 1 / 60.0)
            {
                if (!pressed && t >= 2.0) { session.Press(1, t); pressed = true; }
                if (!released && t >= releaseAt) { session.Release(1, t); released = true; }
                session.Tick(t);
                int note; double at; float volume;
                while (roll.Next(session, 1, t, out note, out at, out volume))
                {
                    Assert.AreEqual(0, note);
                    result.Add(new KeyValuePair<double, float>(at, volume));
                }
            }
            return result;
        }

        [TestCase(9.0, TestName = "끝을 넘겨 계속 누름")]
        [TestCase(2.75, TestName = "끝 바로 앞에서 뗌(끝까지 누른 것으로 침)")]
        public void HoldRollsLouderAndEndsOnTheLastBeat(double releaseAt)
        {
            var r = Play(releaseAt);
            Assert.AreEqual(8, r.Count, "4분의 1박마다 한 번, 마지막은 마무리");
            for (int i = 0; i < r.Count; i++)
            {
                Assert.AreEqual(2.0 + 0.1 * (i + 1), r[i].Key, 1e-6);
                if (i > 0) Assert.Greater(r[i].Value, r[i - 1].Value, "점점 커진다");
            }
            Assert.AreEqual(BandHoldRoll.EndVolume, r[r.Count - 1].Value);
        }

        [Test]
        public void LettingGoEarlyStopsTheRoll()
        {
            var r = Play(2.32);
            foreach (var x in r)
            {
                Assert.LessOrEqual(x.Key, 2.32 + BandHoldRoll.LookAheadSeconds + 1e-6, "뗀 뒤에는 새 소리가 없다");
                Assert.Less(x.Value, BandHoldRoll.EndVolume, "마무리 소리도 없다");
            }
            Assert.AreEqual(3, r.Count);
        }

        [Test]
        public void OldTurnedOffHitSoundStaysOff()
        {
            var off = new SettingsData { Version = 2, NoteHitSound = false };
            Assert.IsTrue(SettingsRules.Migrate(off));
            Assert.AreEqual(0, off.NoteHitVolume);
            var on = new SettingsData { Version = 2 };
            SettingsRules.Migrate(on);
            Assert.AreEqual(SettingsRules.NoteHitVolumeDefault, on.NoteHitVolume);
            // 새 형식에서 다시 켠 값은 다시 읽어도 꺼지지 않는다
            off.NoteHitVolume = 50;
            SettingsRules.Migrate(off);
            Assert.AreEqual(50, off.NoteHitVolume);
        }
    }
}
