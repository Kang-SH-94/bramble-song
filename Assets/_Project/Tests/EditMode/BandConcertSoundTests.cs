// 역할: 공연 소리가 박에 맞는지 테스트. 맞힌 음이 누른 순간이 아니라 박 자리에 울리는지, 꾸밈음이 엇박으로 쏠리지 않는지 본다.
// 왜: 테스트 소감 "박자도 엇박도 심하고 노래처럼 안 들린다". 맞힌 음이 판정 폭만큼 흔들렸고, 어려움 꾸밈음이 모두 엇박이었다.
using System.Collections.Generic;
using BrambleSong.Logic;
using BrambleSong.Logic.Sound;
using NUnit.Framework;

namespace BrambleSong.Tests
{
    public class BandConcertSoundTests
    {
        [Test]
        public void HitTapIsSilentWhenTurnedOff()
        {
            Assert.IsNull(BandHitSound.TapKey(BandJudge.Perfect, false), "옵션을 끄면 완벽 소리도 안 난다");
            Assert.IsNull(BandHitSound.TapKey(BandJudge.Good, false), "옵션을 끄면 맞힘 소리가 안 난다");
            Assert.AreEqual(SoundKeys.BandHitPerfect, BandHitSound.TapKey(BandJudge.Perfect, true));
            Assert.AreEqual(SoundKeys.BandHit, BandHitSound.TapKey(BandJudge.Good, true));
            Assert.AreEqual(1f, SettingsRules.NoteHitGain(new SettingsData().NoteHitVolume), 1e-6f, "처음에는 정한 크기로 켜져 있다");
            Assert.AreEqual(0f, SettingsRules.NoteHitGain(SettingsRules.VolumeMin), "끝까지 줄이면 소리가 안 난다");
        }

        /// <summary>
        /// 처음 옵션 값에서 맞힘 소리가 녹음 곡에 묻히지 않는다(테스터: 노트를 쳐도 소리가 안 난다).
        /// 예전에는 맞힘 소리가 곡 평균보다 10dB쯤 작았다.
        /// </summary>
        [TestCase(SoundKeys.BandHit)]
        [TestCase(SoundKeys.BandHitPerfect)]
        public void BandHitTapIsHeardOverRecordedSongs(string key)
        {
            const double songMeanDb = -18.4; // SongRecordings 녹음 곡들의 평균 크기(ffmpeg volumedetect로 잰 -17.3~-19.4)
            RenderedSound tap = null;
            foreach (var e in SoundBank.All()) if (e.Key == key) tap = e.Render();
            Assert.IsNotNull(tap);
            int n = SoundMath.SampleRate / 10 * tap.Channels; // 귀에 "탁"으로 들리는 앞 0.1초
            double sum = 0;
            for (int i = 0; i < n; i++) sum += tap.Samples[i] * tap.Samples[i];
            var options = new SettingsData();
            double tapDb = Db(System.Math.Sqrt(sum / n)) + Db(SettingsRules.VolumeToGain(options.SfxVolume)) + Db(BandHitSound.TapVolume);
            double songDb = songMeanDb + Db(SettingsRules.VolumeToGain(options.MusicVolume));
            Assert.GreaterOrEqual(tapDb, songDb - 3, "맞힘 소리가 곡에 묻힌다");
        }

        private static double Db(double gain) { return 20 * System.Math.Log10(gain); }

        [Test]
        public void EarlyHitWaitsForTheBeat()
        {
            Assert.AreEqual(10.0, BandHitSound.When(10.0, 9.9), 1e-9, "일찍 치면 박 자리(10초)에 울린다");
            Assert.AreEqual(10.08, BandHitSound.When(10.0, 10.08), 1e-9, "늦게 치면 바로 울린다");
            Assert.AreEqual(0.52, BandHitSound.Length(0.6, 10.0, 10.08), 1e-9, "늦은 만큼 짧게");
            Assert.AreEqual(0.6, BandHitSound.Length(0.6, 10.0, 9.9), 1e-9, "일찍 치면 길이 그대로");
            Assert.AreEqual(BandHitSound.MinLength, BandHitSound.Length(0.05, 10.0, 10.1), 1e-9);
        }

        [Test]
        public void EmbellishmentsStayMostlyOnTheBeat()
        {
            foreach (var id in BandSongBook.Order)
                foreach (var d in new[] { BandDifficulty.Normal, BandDifficulty.Hard })
                {
                    var song = BandSongBook.Get(id);
                    var members = new List<MonsterInstance>
                    {
                        new MonsterInstance { Id = 1, SpeciesId = "mole" }, new MonsterInstance { Id = 2, SpeciesId = "bear" },
                        new MonsterInstance { Id = 3, SpeciesId = "deer" }, new MonsterInstance { Id = 4, SpeciesId = "mouse" },
                    };
                    var plain = new List<BandNote>();
                    BandArranger.Arrange(song, members, plain);
                    var arranged = new List<BandNote>(plain);
                    BandEmbellisher.Embellish(song, members, d, arranged);
                    int added = arranged.Count - plain.Count, off = 0;
                    int plainOff = 0;
                    foreach (var n in plain) if (n.Step % 2 != 0) plainOff++;
                    foreach (var n in arranged) if (n.Step % 2 != 0) off++;
                    off -= plainOff;
                    Assert.Greater(added, 0);
                    Assert.LessOrEqual(off, added * 0.5, id + " " + d + ": 더한 꾸밈음의 절반 넘게 엇박이면 박이 흐려진다");
                }
        }

        private static List<MonsterInstance> Duo()
        {
            return new List<MonsterInstance> { new MonsterInstance { Id = 1, SpeciesId = "mole" }, new MonsterInstance { Id = 2, SpeciesId = "mouse" } };
        }

        [Test]
        public void EasyIsGentle()
        {
            // 쉬움도 어렵다는 소감: 쉬움은 마디에 둘, 1·3박에만.
            foreach (var id in BandSongBook.Order)
            {
                var song = BandSongBook.Get(id);
                var members = Duo();
                var arranged = new List<BandNote>();
                BandArranger.Arrange(song, members, arranged);
                var chart = new List<BandChartNote>();
                BandChart.Build(song, arranged, members, BandDifficulty.Easy, chart);
                foreach (var n in chart) Assert.AreEqual(0, n.Step % 4, 1e-9, id + ": 쉬움 노트는 1·3박에만");
                Assert.LessOrEqual(chart.Count, (song.Bars + 1) * 2, id + ": 쉬움은 마디에 둘까지");
            }
        }

        [Test]
        public void HouseBandFillsMissingPartsButIsNotCharted()
        {
            // 라비 둘(리듬+주선율)만 세워도 베이스·화음이 들려야 노래처럼 들린다. 무대 반주는 치는 노트가 아니다.
            var song = BandSongBook.Get(BandSongId.Village);
            var members = Duo();
            var arranged = new List<BandNote>();
            BandArranger.Arrange(song, members, arranged);
            bool bass = false, hum = false, houseDrum = false;
            foreach (var n in arranged)
            {
                if (n.Seat != BandHouseBand.Seat) continue;
                if (n.IsCue && n.CueTone == CalmTone.Bass) bass = true;
                if (n.IsCue && n.CueTone == CalmTone.Hum) hum = true;
                if (n.Part == BandPart.Rhythm) houseDrum = true;
            }
            Assert.IsTrue(bass, "베이스 라비가 없으면 무대 반주가 베이스를 낸다");
            Assert.IsTrue(hum, "화음 라비가 없으면 허밍 화음");
            Assert.IsFalse(houseDrum, "리듬 라비가 있으면 무대 반주 북은 비켜 준다");
            foreach (var d in new[] { BandDifficulty.Easy, BandDifficulty.Normal, BandDifficulty.Hard, BandDifficulty.Master })
            {
                var chart = new List<BandChartNote>();
                BandChart.Build(song, arranged, members, d, chart);
                foreach (var c in chart) Assert.GreaterOrEqual(arranged[c.Source].Seat, 0, "무대 반주 음은 악보에 안 들어간다");
            }
        }

        [Test]
        public void HoldsAreFewAndPlayableByHand()
        {
            // 롱노트가 너무 많아 손가락으로 누르기 힘들다는 소감: 마디에 하나까지, 누르는 동안 같은 손으로 칠 노트가 없게.
            var full = new List<MonsterInstance>
            {
                new MonsterInstance { Id = 1, SpeciesId = "mole" }, new MonsterInstance { Id = 2, SpeciesId = "bear" },
                new MonsterInstance { Id = 3, SpeciesId = "deer" }, new MonsterInstance { Id = 4, SpeciesId = "mouse" },
                new MonsterInstance { Id = 5, SpeciesId = "butterfly" },
            };
            foreach (var id in BandSongBook.Order)
                foreach (var d in new[] { BandDifficulty.Normal, BandDifficulty.Hard, BandDifficulty.Master })
                {
                    var song = BandSongBook.Get(id);
                    var arranged = new List<BandNote>();
                    BandArranger.Arrange(song, full, arranged);
                    BandEmbellisher.Embellish(song, full, d, arranged);
                    var chart = new List<BandChartNote>();
                    BandChart.Build(song, arranged, full, d, chart);
                    int keys = BandChart.KeyCount(d);
                    var holdBars = new HashSet<int>();
                    foreach (var h in chart)
                    {
                        if (h.HoldSteps <= 0) continue;
                        Assert.IsTrue(holdBars.Add((int)(h.Step / BandSongBook.StepsPerBar)), id + " " + d + ": 홀드는 마디에 하나까지");
                        foreach (var o in chart)
                        {
                            if (o.Step <= h.Step - 1e-6 || o.Step >= h.Step + h.HoldSteps - 1e-6) continue;
                            if (o.Step == h.Step && o.Lane == h.Lane) continue;
                            bool otherHand = (o.Lane < keys / 2) != (h.Lane < keys / 2);
                            Assert.IsTrue(keys >= 8 && otherHand && o.HoldSteps <= 0, id + " " + d + ": 홀드를 누르는 동안 같은 손 노트가 있으면 안 된다");
                        }
                    }
                }
        }
    }
}
