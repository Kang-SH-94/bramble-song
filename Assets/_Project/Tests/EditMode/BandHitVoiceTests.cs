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
        // 미리듣기에서 들어 보고 타격음을 넣기로 한 곡. 여기 없는 곡은 원래 "탁" 소리를 그대로 낸다.
        private static readonly BandSongId[] Voiced =
        {
            BandSongId.DawnRush, BandSongId.Festival, BandSongId.FirstStage, BandSongId.AcornHideSeek, BandSongId.RoundSong, BandSongId.RainyTeahouse,
            BandSongId.MarketGroove, BandSongId.LouderStars, BandSongId.MorningStar, BandSongId.StormChaseKorean, BandSongId.FluteMedley,
            BandSongId.HarpMedley, BandSongId.UnsentLetter,
        };

        [TestCaseSource(nameof(Voiced))]
        public void VoicedSongsHaveASoundOnEveryCell(BandSongId id)
        {
            var made = new HashSet<string> { SoundKeys.BandHitKick, SoundKeys.BandHitSnare };
            foreach (var name in BandHitClips.Names()) made.Add(BandHitClips.KeyOf(name));
            var preload = new List<string>();
            BandHitVoice.CollectKeys(id, preload);
            int steps = BandSongBook.Get(id).Bars * BandSongBook.StepsPerBar;
            for (double step = 0; step <= steps + 8; step += 0.5) // 곡 끝을 조금 넘겨도 오류가 없어야 한다
            {
                var hit = BandHitVoice.At(id, step, BandJudge.Perfect);
                Assert.IsTrue(made.Contains(hit.Key), id + " 칸 " + step + ": 만들지 않는 소리 " + hit.Key);
                Assert.IsTrue(preload.Contains(hit.Key), id + ": 미리 읽지 않는 소리 " + hit.Key);
                // 1을 넘으면 큰 소리에서 잘려 노래와의 크기 비율이 달라진다
                Assert.That(hit.Volume, Is.InRange(0.03f, 1.36f), id + " 칸 " + step);
                Assert.That(hit.Pitch, Is.InRange(0.94f, 1.06f), id + ": 반음 넘게 옮기면 음색이 달라진다");
                Assert.Less(BandHitVoice.At(id, step, BandJudge.Good).Volume, hit.Volume, "좋아요는 완벽보다 여리게");
            }
        }

        [Test]
        public void SongsKeepTheSoundTheUserPicked()
        {
            Assert.IsTrue(UsesOnly(BandSongId.HarpMedley, "band.hit.bell."), "하프 메들리 = 맑은 종");
            Assert.IsTrue(UsesOnly(BandSongId.UnsentLetter, "band.hit.epiano."), "편지 = 전기 피아노");
            Assert.IsTrue(UsesOnly(BandSongId.FluteMedley, "band.hit.guitar."), "피리 메들리 = 통기타");
            Assert.IsTrue(UsesOnly(BandSongId.MorningStar, "band.hit.tambourine"), "새벽별 = 탬버린");
        }

        private static bool UsesOnly(BandSongId id, string prefix)
        {
            for (double step = 0; step < BandSongBook.Get(id).Bars * BandSongBook.StepsPerBar; step += 0.5)
                if (!BandHitVoice.At(id, step, BandJudge.Perfect).Key.StartsWith(prefix)) return false;
            return true;
        }

        [Test]
        public void OtherSongsKeepTheOriginalTap()
        {
            foreach (BandSongId id in Enum.GetValues(typeof(BandSongId)))
            {
                if (Array.IndexOf(Voiced, id) >= 0) continue;
                var hit = BandHitVoice.At(id, 12, BandJudge.Perfect);
                Assert.AreEqual(SoundKeys.BandHitPerfect, hit.Key, id.ToString());
                Assert.AreEqual(BandHitSound.TapVolume, hit.Volume);
                Assert.IsFalse(hit.Rings);
            }
        }

        [Test]
        public void ToneClipIsShiftedToTheExactNote()
        {
            for (int semitone = 0; semitone <= BandHitClips.HighestNote - BandHitClips.LowestNote; semitone++)
            {
                float pitch;
                string key = BandHitClips.ToneKey(BandHitTone.EPiano, semitone, out pitch);
                double midi = int.Parse(key.Substring(key.LastIndexOf('.') + 1)) + 12 * Math.Log(pitch, 2);
                Assert.AreEqual(BandHitClips.LowestNote + semitone, midi, 0.01);
            }
        }

        [Test]
        public void RingLastsUntilTheNextNoteOrTheEndOfTheHold()
        {
            var notes = new List<BandChartNote>
            {
                new BandChartNote { Step = 0, Lane = 0 }, new BandChartNote { Step = 0, Lane = 2, HoldSteps = 8 },
                new BandChartNote { Step = 4, Lane = 1 }, new BandChartNote { Step = 4.5, Lane = 1 }, new BandChartNote { Step = 40, Lane = 1 },
            };
            bool holds;
            Assert.AreEqual(1.6, BandHitVoice.RingSeconds(notes, 0, 0.2, out holds), 1e-6, "긴 노트는 끝까지");
            Assert.IsTrue(holds);
            Assert.AreEqual(0.25, BandHitVoice.RingSeconds(notes, 4, 0.2, out holds), 1e-6, "다음 노트가 바로 나와도 잠깐은 울린다");
            Assert.IsFalse(holds);
            Assert.AreEqual(2.0, BandHitVoice.RingSeconds(notes, 4.5, 0.2, out holds), 1e-6, "오래 쉬는 곳에서는 2초까지만");
            Assert.AreEqual(2.0, BandHitVoice.RingSeconds(notes, 40, 0.2, out holds), 1e-6, "마지막 노트");
        }

        [Test]
        public void HitRecordingsAreInTheRepository()
        {
            string root = TestContext.CurrentContext.TestDirectory;
            while (root != null && !Directory.Exists(Path.Combine(root, "SoundSamples"))) root = Path.GetDirectoryName(root);
            if (root == null) Assert.Ignore("저장소 폴더를 찾지 못했다");
            var names = new List<string>(BandHitClips.Names()) { "kick", "snare" };
            foreach (var name in names) FileAssert.Exists(Path.Combine(root, "SoundSamples", SampleLibrary.HitFolder, name + ".pcm"));
        }

        private static BandPlaySession OneHold(out BandChartNote note)
        {
            note = new BandChartNote { Step = 10, Lane = 1, HoldSteps = 4 }; // 2.0초부터 2.8초까지, 4분음표 둘
            return new BandPlaySession(new List<BandChartNote> { note }, 0.2);
        }

        // 1/60초마다 돌리며 나온 굴림을 모은다. releaseAt에 손을 뗀다.
        private static List<KeyValuePair<double, float>> Play(BandHoldStyle style, double releaseAt)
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
                while (roll.Next(session, style, 1, t, out note, out at, out volume))
                {
                    Assert.AreEqual(0, note);
                    result.Add(new KeyValuePair<double, float>(at, volume));
                }
            }
            return result;
        }

        [Test]
        public void SlowRollGetsSofterAndHasNoEndingHit()
        {
            var r = Play(BandHoldStyle.Slow, 9.0);
            Assert.AreEqual(1, r.Count, "반 박 0.2초는 너무 촘촘해 한 박(0.4초)마다 한 번");
            Assert.AreEqual(2.4, r[0].Key, 1e-6);
            Assert.Less(r[0].Value, 0.33f, "처음 친 소리보다 훨씬 여리게");
        }

        [Test]
        public void DenseRollHasNoEndingHit()
        {
            var r = Play(BandHoldStyle.Dense, 9.0);
            Assert.AreEqual(7, r.Count, "4분의 1박마다 한 번, 끝에서는 치지 않는다");
            for (int i = 0; i < r.Count; i++) Assert.AreEqual(2.0 + 0.1 * (i + 1), r[i].Key, 1e-6);
        }

        [Test]
        public void SlowSongsHitOnlyOnce()
        {
            Assert.AreEqual(BandHoldStyle.Once, BandHitVoice.HoldStyleOf(BandSongId.RainyTeahouse));
            Assert.AreEqual(BandHoldStyle.Once, BandHitVoice.HoldStyleOf(BandSongId.MarketGroove));
            Assert.AreEqual(0, Play(BandHoldStyle.Once, 9.0).Count);
        }

        [Test]
        public void LettingGoEarlyStopsTheRoll()
        {
            var r = Play(BandHoldStyle.Dense, 2.32);
            foreach (var x in r) Assert.LessOrEqual(x.Key, 2.32 + BandHoldRoll.LookAheadSeconds + 1e-6, "뗀 뒤에는 새 소리가 없다");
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
