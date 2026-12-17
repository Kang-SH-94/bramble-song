// 역할: 곡 꾸미기 빠르기·음색 테스트(BandScoreVariant, BandSongStyleRules, 빠르기별 기록, 녹음 묶음).
// 왜: 사용자 결정 — 열린 곡은 빠르기 3단계(기록은 단계마다 따로)와 파트 음색을 바꿀 수 있게. 원곡은 건드리지 않고,
//     꾸민 곡 갈래는 다 더하면 곡 목표 크기가 되어야 한다(미리 만든 갈래와 같은 균형).
using System.Collections.Generic;
using System.IO;
using BrambleSong.Logic;
using BrambleSong.Logic.Sound;
using NUnit.Framework;

namespace BrambleSong.Tests
{
    public class BandScoreVariantTests
    {
        [Test]
        public void PlainMeansNormalTempoAndOriginalTones()
        {
            Assert.IsTrue(BandScoreVariant.IsPlain(BandTempo.Normal, null));
            Assert.IsTrue(BandScoreVariant.IsPlain(BandTempo.Normal, new List<int> { 0, 0, 0, 0, 0 }));
            Assert.IsTrue(BandScoreVariant.IsPlain(BandTempo.Normal, new List<int> { 3, 3, 0, 0, 0 }), "리듬·베이스는 바꿀 음색이 없어 그대로");
            Assert.IsFalse(BandScoreVariant.IsPlain(BandTempo.Fast, null));
            Assert.IsFalse(BandScoreVariant.IsPlain(BandTempo.Normal, new List<int> { 0, 0, 0, 1, 0 }));
            Assert.AreEqual(BandScoreVariant.Tag(BandTempo.Slow, new List<int> { 0, 0, 1 }), BandScoreVariant.Tag(BandTempo.Slow, new List<int> { 0, 0, 1, 0, 0 }));
        }

        [Test]
        public void MakeChangesTempoAndOnlyTheChosenPartVoice()
        {
            var src = BandScoreBook.Get(BandSongId.Festival);
            double bpm = src.Song.Bpm;
            var melodyBefore = new List<Voice>();
            foreach (var p in src.Parts[BandPart.Melody]) melodyBefore.Add(p.Voice);
            var tones = new List<int> { 0, 0, 0, 4, 0 }; // 주선율 → 전자(SynthLead)
            var v = BandScoreVariant.Make(src, BandTempo.Fast, tones);
            Assert.AreEqual(bpm * 1.15, v.Song.Bpm, 1e-9);
            Assert.AreEqual(bpm, src.Song.Bpm, 1e-9, "원곡은 그대로");
            Assert.AreEqual(src.Song.Parts.Count, v.Song.Parts.Count);
            foreach (var p in v.Parts[BandPart.Melody]) Assert.AreEqual(Voice.SynthLead, p.Voice);
            for (int i = 0; i < melodyBefore.Count; i++) Assert.AreEqual(melodyBefore[i], src.Parts[BandPart.Melody][i].Voice, "원곡 음색 그대로");
            for (int i = 0; i < src.Parts[BandPart.Harmony].Count; i++)
                Assert.AreEqual(src.Parts[BandPart.Harmony][i].Voice, v.Parts[BandPart.Harmony][i].Voice, "안 고른 파트는 그대로");
            for (int i = 0; i < src.StemKeys.Length; i++)
            {
                StringAssert.StartsWith(src.StemKeys[i], v.StemKeys[i]);
                Assert.AreNotEqual(src.StemKeys[i], v.StemKeys[i]);
            }
        }

        [Test]
        public void StemsAddUpToTheSongLoudnessAndShareLength()
        {
            // 짧은 곡 하나로 본다(전체 곡 그리기는 자동 검사에 무겁다).
            var song = new Song { Key = "t", Bpm = 120, LengthBeats = 8, Loop = false, TargetRmsDb = -18 };
            var sc = new BandScore { Id = "tiny", Song = song };
            sc.Add(BandPart.Melody, Voice.Flute, 0.6f).Add(0, 2, 72).Add(2, 2, 76);
            sc.Add(BandPart.Bass, Voice.Bass, 0.6f).Add(0, 4, 36).Add(4, 4, 43);
            sc.StemKeys = new string[BandScoreBook.StemParts.Length];
            for (int i = 0; i < sc.StemKeys.Length; i++) sc.StemKeys[i] = "band.tiny." + i;
            var v = BandScoreVariant.Make(sc, BandTempo.Slow, null);
            var stems = BandScoreVariant.RenderStems(v, 1);
            Assert.AreEqual(BandScoreBook.StemParts.Length, stems.Length);
            var sum = new float[stems[0].Samples.Length];
            foreach (var st in stems)
            {
                Assert.AreEqual(stems[0].Samples.Length, st.Samples.Length, "갈래 길이가 같아야 같이 틀어 박이 맞는다");
                for (int k = 0; k < sum.Length; k++) sum[k] += st.Samples[k];
            }
            Assert.AreEqual(Mixer.RmsDb(sum), song.TargetRmsDb, 1.0, "갈래를 더하면 곡 목표 크기");
            Assert.That(Mixer.Peak(stems[(int)BandPart.Rhythm].Samples), Is.LessThan(1e-6f), "음이 없는 파트 갈래는 조용");
        }

        [Test]
        public void TempoAndTonesAreSavedPerSong()
        {
            var s = new SaveData();
            Assert.AreEqual(BandTempo.Normal, BandSongStyleRules.Tempo(s, BandSongId.Festival));
            BandSongStyleRules.SetTempo(s, BandSongId.Festival, BandTempo.Slow);
            Assert.AreEqual(BandTempo.Slow, BandSongStyleRules.Tempo(s, BandSongId.Festival));
            Assert.AreEqual(BandTempo.Normal, BandSongStyleRules.Tempo(s, BandSongId.MoonLullaby));
            Assert.AreEqual(0, BandSongStyleRules.CycleTone(s, BandSongId.Festival, BandPart.Rhythm), "리듬은 바꿀 음색이 없다");
            int n = BandTones.CountFor(BandPart.Melody);
            for (int i = 1; i < n; i++) Assert.AreEqual(i, BandSongStyleRules.CycleTone(s, BandSongId.Festival, BandPart.Melody));
            Assert.AreEqual(0, BandSongStyleRules.CycleTone(s, BandSongId.Festival, BandPart.Melody), "끝에서 곡 그대로로 돌아온다");
        }

        [Test]
        public void RecordsAreKeptPerTempo()
        {
            var s = new SaveData();
            BandRecords.Submit(s, new BandResult { Song = BandSongId.Festival, Difficulty = BandDifficulty.Easy, Score = 500000, Rank = BandRank.B });
            BandRecords.Submit(s, new BandResult { Song = BandSongId.Festival, Difficulty = BandDifficulty.Easy, Score = 900000, Rank = BandRank.S, Tempo = BandTempo.Fast });
            Assert.AreEqual(500000, BandRecords.Find(s, BandSongId.Festival, BandDifficulty.Easy).BestScore, "보통 기록은 그대로");
            Assert.AreEqual(900000, BandRecords.Find(s, BandSongId.Festival, BandDifficulty.Easy, BandTempo.Fast).BestScore);
            Assert.IsNull(BandRecords.Find(s, BandSongId.Festival, BandDifficulty.Easy, BandTempo.Slow));
        }

        [Test]
        public void SamplePackRoundTrips()
        {
            string root = Path.Combine(Path.GetTempPath(), "bandpack_" + System.Guid.NewGuid().ToString("N"));
            Directory.CreateDirectory(Path.Combine(root, "ocarina"));
            var pcm = new byte[3200];
            for (int i = 0; i < pcm.Length; i += 2) { short v = (short)(System.Math.Sin(i * 0.05) * 8000); pcm[i] = (byte)v; pcm[i + 1] = (byte)(v >> 8); }
            File.WriteAllBytes(Path.Combine(root, "ocarina", "72.pcm"), pcm);
            try
            {
                var packed = SampleLibrary.Pack(root);
                SampleLibrary.Clear();
                Assert.AreEqual(1, SampleLibrary.LoadPacked(packed));
                Assert.IsTrue(SampleLibrary.Has(Voice.Ocarina));
                Assert.AreEqual(0, SampleLibrary.LoadPacked(new byte[] { 1, 2, 3, 4, 5, 6, 7, 8 }), "형식이 틀리면 읽지 않는다");
            }
            finally
            {
                SampleLibrary.Clear();
                Directory.Delete(root, true);
            }
        }
    }
}
