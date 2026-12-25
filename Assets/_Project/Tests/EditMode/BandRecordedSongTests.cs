// 역할: 노래가 있는 녹음 곡(새벽 질주) 규칙 테스트 — 소리 파일이 있는지, 갈래가 하나인지, 꾸미기가 막히는지, 악보 글이 맞는지.
// 붙이는 곳: 없음 (EditMode 테스트).
using System.Collections.Generic;
using System.IO;
using System.Linq;
using BrambleSong.Logic;
using BrambleSong.Logic.Sound;
using NUnit.Framework;

namespace BrambleSong.Tests
{
    public class BandRecordedSongTests
    {
        private static BandScore Song { get { return BandScoreBook.Get(BandSongId.DawnRush); } }

        [Test]
        public void RecordingPlaysAsOneFileForEveryPart()
        {
            Assert.IsTrue(Song.IsRecording);
            Assert.AreEqual(1, Song.StemKeys.Count(k => !string.IsNullOrEmpty(k)), "소리는 한 파일");
            for (int p = 0; p < BandRules.PartCount; p++) Assert.AreEqual(0, Song.StemIndex(p), "어느 파트를 놓쳐도 같은 소리를 줄인다");
            var stems = BandScoreBook.Get(BandSongId.Village);
            for (int p = 0; p < BandRules.PartCount; p++) Assert.AreEqual(p, stems.StemIndex(p), "갈래 곡은 파트마다 따로");
            Assert.IsFalse(SoundBank.All().Any(e => e.Key == Song.StemKeys[0]), "녹음 곡은 코드로 그리지 않는다");
        }

        /// <summary>노트를 놓쳐도 녹음 곡의 노래는 작아지지 않는다(먹먹하게 들린다는 친구 테스트 소감).</summary>
        [Test]
        public void MissDoesNotTurnTheSingingDown()
        {
            foreach (var sc in BandScoreBook.All()) Assert.AreEqual(!sc.IsRecording, sc.DucksOnMiss, sc.Id);
        }

        /// <summary>
        /// 조용한 부분이 긴 곡은 원본에 가까운 음질로 둔다. 160kbps로 줄이고 Unity가 또 줄이면 조용한 곳의 높은 소리가 뭉개진다.
        /// ogg 첫머리(Vorbis 정보)에 적힌 비트율로 본다.
        /// </summary>
        [Test]
        public void QuietSongKeepsHighSoundQuality()
        {
            Assert.IsTrue(BandScoreBook.Get(BandSongId.UnsentLetter).FineSound);
            Assert.IsTrue(BandScoreBook.Get(BandSongId.FluteMedley).FineSound);
            Assert.IsTrue(BandScoreBook.Get(BandSongId.HarpMedley).FineSound);
            string root = TestContext.CurrentContext.TestDirectory;
            while (root != null && !Directory.Exists(Path.Combine(root, "SongRecordings"))) root = Path.GetDirectoryName(root);
            if (root == null) root = Directory.GetCurrentDirectory();
            foreach (var r in SoundBank.Recordings())
            {
                if (r.Category != SoundCategory.BandRecordingFine) continue;
                var head = new byte[64];
                using (var f = File.OpenRead(Path.Combine(root, "SongRecordings", r.File))) f.Read(head, 0, head.Length);
                // 쪽 머리 28바이트 + "\x01vorbis" 7 + 버전 4 + 채널 1 + 표본율 4 + 최대 비트율 4 → 보통 비트율
                Assert.AreEqual((byte)'v', head[29], r.File);
                Assert.GreaterOrEqual(System.BitConverter.ToInt32(head, 48), 400000, r.File);
            }
        }

        [Test]
        public void EveryRecordingFileExists()
        {
            // 파일이 빠지면 Unity에서 곡이 무음이 된다.
            string root = TestContext.CurrentContext.TestDirectory;
            while (root != null && !Directory.Exists(Path.Combine(root, "SongRecordings"))) root = Path.GetDirectoryName(root);
            if (root == null) root = Directory.GetCurrentDirectory();
            foreach (var r in SoundBank.Recordings()) Assert.IsTrue(File.Exists(Path.Combine(root, "SongRecordings", r.File)), r.File);
        }

        [Test]
        public void RecordedSongCannotBeCustomizedEvenWithOldSave()
        {
            var save = new SaveData();
            save.FoundSpecialCombos.Add(BandSongUnlocks.SpecialFor(BandSongId.DawnRush, BandSongUnlocks.Special).Id);
            BandSongStyleRules.ToggleMute(save, BandSongId.DawnRush, BandPart.Bass); // 예전 곡일 때 저장한 꾸밈
            BandSongStyleRules.CycleTone(save, BandSongId.DawnRush, BandPart.Melody);
            Assert.IsFalse(BandSongStyleRules.CanCustomize(save, BandSongId.DawnRush));
            Assert.AreEqual(0, BandSongStyleRules.MutedMask(save, BandSongId.DawnRush));
            Assert.IsFalse(BandSongStyleRules.IsMuted(save, BandSongId.DawnRush, BandPart.Bass));
            Assert.AreEqual(0, BandSongStyleRules.Tone(save, BandSongId.DawnRush, BandPart.Melody));
        }

        [Test]
        public void SheetIsCleanAndVoiceNotesDoNotOverlap()
        {
            double end = Song.Song.LengthBeats;
            foreach (var kv in Song.Parts)
                foreach (var part in kv.Value)
                    foreach (var n in part.Notes)
                    {
                        Assert.GreaterOrEqual(n.Beat, 0);
                        Assert.Less(n.Beat, end, kv.Key.ToString());
                        Assert.Greater(n.Length, 0, kv.Key + " " + n.Beat);
                    }
            var voice = Song.Parts[BandPart.Melody][0].Notes;
            for (int i = 1; i < voice.Count; i++)
                Assert.GreaterOrEqual(voice[i].Beat, voice[i - 1].Beat + voice[i - 1].Length - 1e-6, "노래 음 겹침 " + voice[i].Beat);
        }

        [Test]
        public void NoLongStretchWithoutNotes()
        {
            // 어느 난이도든 노트가 5초 넘게 끊기지 않는다(노래가 길게 쉬는 곳도 악기를 친다). 곡 처음(카운트)과 마지막 여운은 뺀다.
            var song = BandSongBook.Get(BandSongId.DawnRush);
            var members = new List<MonsterInstance>();
            foreach (var p in BandScoreBook.StemParts)
                members.Add(new MonsterInstance { SpeciesId = MonsterCatalog.All.Values.First(m => BandRules.VoiceOf(m).Part == p).Id });
            for (int d = 0; d < BandChart.DifficultyCount; d++)
            {
                var notes = new List<BandNote>();
                var chart = new List<BandChartNote>();
                BandConcertChart.Build(song, members, (BandDifficulty)d, 0, song.StepSeconds, 0, -1, -1, notes, chart);
                for (int i = 1; i < chart.Count; i++)
                    Assert.LessOrEqual((chart[i].Step - chart[i - 1].Step) * song.StepSeconds, 5.0, (BandDifficulty)d + " " + chart[i].Step);
            }
        }

        [Test]
        public void SwingSongPutsOffbeatsOnTheThirds()
        {
            Assert.AreEqual(2.0 / 3, BandSwing.Map(0.5, 2.0 / 3), 1e-9, "박의 1/3");
            Assert.AreEqual(8 + 4.0 / 3, BandSwing.Map(9, 2.0 / 3), 1e-9, "박의 2/3");
            for (double s = 0; s < 8; s += 0.5) Assert.AreEqual(s, BandSwing.Map(s, BandSwing.Straight), 1e-9, "보통 곡은 그대로");
            for (int d = 0; d < BandChart.DifficultyCount; d++)
            {
                var chart = ChartOf(BandSongId.RainyTeahouse, (BandDifficulty)d);
                Assert.Greater(chart.Count, 100);
                for (int i = 0; i < chart.Count; i++)
                {
                    double thirds = chart[i].Step * 1.5; // 한 박 = 2칸 = 셋
                    Assert.AreEqual(System.Math.Round(thirds), thirds, 1e-6, (BandDifficulty)d + " " + chart[i].Step);
                    if (i > 0) Assert.GreaterOrEqual(chart[i].Step, chart[i - 1].Step - 1e-9, "칸 순서");
                }
            }
        }

        [Test]
        public void FunkSongDelaysOnlyTheSixteenths()
        {
            // 8분 자리는 그대로, 16분 뒷칸만 녹음처럼 늦게 울린다.
            Assert.AreEqual(3, BandSwing.MapSixteenth(3, 0.585), 1e-9);
            Assert.AreEqual(3.585, BandSwing.MapSixteenth(3.5, 0.585), 1e-9);
            Assert.AreEqual(4, BandSwing.MapSixteenth(4, 0.585), 1e-9);
            var chart = ChartOf(BandSongId.MarketGroove, BandDifficulty.Master);
            int late = 0;
            for (int i = 0; i < chart.Count; i++)
            {
                double inside = chart[i].Step - System.Math.Floor(chart[i].Step + 1e-9);
                bool delayed = System.Math.Abs(inside - 0.585) < 1e-6;
                Assert.IsTrue(delayed || System.Math.Abs(inside) < 1e-6, "칸 " + chart[i].Step);
                if (delayed) late++;
            }
            Assert.Greater(late, 50, "마스터에는 16분 뒷칸 노트가 있다");
        }

        private static List<BandChartNote> ChartOf(BandSongId id, BandDifficulty d)
        {
            var song = BandSongBook.Get(id);
            var members = new List<MonsterInstance>();
            foreach (var p in BandScoreBook.StemParts)
                members.Add(new MonsterInstance { SpeciesId = MonsterCatalog.All.Values.First(m => BandRules.VoiceOf(m).Part == p).Id });
            var notes = new List<BandNote>();
            var chart = new List<BandChartNote>();
            BandConcertChart.Build(song, members, d, 0, song.StepSeconds, 0, -1, -1, notes, chart);
            return chart;
        }

        [Test]
        public void StormChaseHasAllFourLanguages()
        {
            Assert.AreEqual(4, BandSongVersions.Ready.Count);
            foreach (var v in BandSongVersions.Ready)
            {
                var sc = BandScoreBook.Get(v.Id);
                Assert.IsTrue(sc.IsRecording, v.Id.ToString());
                double end = sc.Song.LengthBeats;
                foreach (var kv in sc.Parts)
                    foreach (var part in kv.Value)
                        foreach (var n in part.Notes)
                        {
                            Assert.IsTrue(n.Beat >= 0 && n.Beat < end && n.Length > 0, v.Id + " " + kv.Key + " " + n.Beat);
                            // 이 빠르기의 16분 자리(0.08초)는 같은 길을 이어 칠 수 없어 8분 자리만 쓴다.
                            Assert.AreEqual(0, n.Beat * 2 % 1, 1e-9, v.Id + " " + kv.Key + " " + n.Beat);
                        }
                var voice = sc.Parts[BandPart.Melody][0].Notes.OrderBy(n => n.Beat).ToList();
                for (int i = 1; i < voice.Count; i++) Assert.Greater(voice[i].Beat, voice[i - 1].Beat, v.Id + " 가락 겹침");
            }
        }

        [Test]
        public void StormChaseVersionsHaveSimilarNoteDensity()
        {
            // 어느 언어를 고르든 같은 난이도로 느껴져야 한다: 초당 노트 수가 가장 많은 버전과 적은 버전의 차이는 10% 안.
            for (int d = 0; d < BandChart.DifficultyCount; d++)
            {
                double min = double.MaxValue, max = 0;
                foreach (var v in BandSongVersions.Ready)
                {
                    var song = BandSongBook.Get(v.Id);
                    var chart = ChartOf(v.Id, (BandDifficulty)d);
                    double rate = chart.Count / (song.Bars * BandSongBook.StepsPerBar * song.StepSeconds);
                    min = System.Math.Min(min, rate);
                    max = System.Math.Max(max, rate);
                    for (int i = 1; i < chart.Count; i++)
                        Assert.LessOrEqual((chart[i].Step - chart[i - 1].Step) * song.StepSeconds, 5.0, v.Id + " " + (BandDifficulty)d + " " + chart[i].Step);
                }
                Assert.LessOrEqual(max / min, 1.1, ((BandDifficulty)d).ToString());
            }
        }

        [Test]
        public void OldStormInstrumentalIsNotRendered()
        {
            foreach (var e in SoundBank.All()) Assert.IsFalse(e.Key.StartsWith("band.storm_chase."), e.Key);
            Assert.AreNotEqual(BandSongId.StormChase, BandSongVersions.Ensure(new SaveData(), BandSongId.StormChase, Language.English), "잠긴 곡 조각도 버전으로 튼다");
        }

        /// <summary>마을 축제 녹음은 우리 악보를 올려 만든 연주라, 원래 악보에서 가·나를 한 번 더 이은 것과 박이 같아야 한다.</summary>
        [Test]
        public void FestivalSheetRepeatsTheMiddleSection()
        {
            var sc = BandScoreBook.Get(BandSongId.Festival);
            var src = BandScoreBook.VillageFair();
            Assert.IsTrue(sc.IsRecording);
            Assert.AreEqual(104, sc.Song.Bpm);
            Assert.AreEqual(src.Song.LengthBeats + 64, sc.Song.LengthBeats, 1e-9);
            var mel = sc.Parts[BandPart.Melody][0].Notes;
            var old = src.Parts[BandPart.Melody][0].Notes;
            Assert.AreEqual(old.Count + old.Count(n => n.Beat >= 16 && n.Beat < 80), mel.Count, "가·나만 두 번");
            foreach (var n in old) if (n.Beat >= 16) Assert.IsTrue(mel.Any(m => System.Math.Abs(m.Beat - n.Beat - 64) < 1e-9 && m.Midi == n.Midi), n.Beat.ToString());
            for (int i = 1; i < sc.Chords.Count; i++)
                Assert.AreEqual(sc.Chords[i - 1].Beat + sc.Chords[i - 1].Length, sc.Chords[i].Beat, 1e-9, "화음이 빈틈없이 이어진다");
        }
    }
}
