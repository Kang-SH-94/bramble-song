// 역할: 완성곡(BandScoreBook) 규칙 테스트 — 갈래 소리를 더하면 전체 곡이 되는지, 무대 라비 파트만 악보가 되는지, 쉬움이 순한지.
// 붙이는 곳: 없음 (EditMode 테스트).
using System;
using System.Collections.Generic;
using BrambleSong.Logic;
using BrambleSong.Logic.Sound;
using NUnit.Framework;

namespace BrambleSong.Tests
{
    public class BandScoreTests
    {
        [Test]
        public void StemsAddUpToFullSong()
        {
            // 짧은 곡으로 본다(완성곡 전체를 그리면 테스트가 느리다).
            var song = new Song { Key = "t", Bpm = 120, LengthBeats = 4, Loop = false, TargetRmsDb = -18f };
            var a = song.NewPart(Voice.Flute, 0.6f, 0.2f, 0.3f);
            var b = song.NewPart(Voice.Bass, 0.8f, 0f, 0.1f);
            a.Humanize = b.Humanize = 0.006;
            Notation.Melody(a, 0, "C5:1 E5:1 G5:2");
            Notation.Melody(b, 0, "C3:2 G2:2");
            var full = Mixer.Render(song);
            var sa = Mixer.RenderStem(song, p => p == a);
            var sb = Mixer.RenderStem(song, p => p == b);
            Assert.AreEqual(full.Samples.Length, sa.Samples.Length);
            Assert.AreEqual(full.Samples.Length, sb.Samples.Length);
            double err = 0;
            for (int i = 0; i < full.Samples.Length; i++) err = Math.Max(err, Math.Abs(full.Samples[i] - sa.Samples[i] - sb.Samples[i]));
            Assert.Less(err, 1e-3, "갈래를 더하면 전체 곡과 같아야 미리듣기 느낌 그대로 들린다");
        }

        [Test]
        public void FestivalHasScoreAndStemsForEveryPart()
        {
            var sc = BandScoreBook.Get(BandSongId.Festival);
            Assert.IsNotNull(sc);
            foreach (var p in BandScoreBook.StemParts)
            {
                Assert.IsTrue(sc.Parts.ContainsKey(p), p.ToString());
                Assert.IsFalse(string.IsNullOrEmpty(sc.StemKeys[sc.StemIndex((int)p)]), p.ToString());
            }
            var song = BandSongBook.Get(BandSongId.Festival);
            Assert.AreEqual(48, song.Bars, "녹음판은 가·나를 한 번 더 한다");
            Assert.AreEqual(sc.Song.Bpm, song.Bpm);
            Assert.AreEqual(BandArranger.TotalSteps(song) / 2.0, sc.Song.LengthBeats, 1e-6, "공연 길이 = 갈래 길이");
        }

        [Test]
        public void OnlySeatedPartsBecomeNotes()
        {
            var sc = BandScoreBook.Get(BandSongId.Festival);
            var members = new List<MonsterInstance>();
            var melodySpecies = FirstSpeciesOf(BandPart.Melody);
            members.Add(new MonsterInstance { SpeciesId = melodySpecies });
            members.Add(new MonsterInstance { SpeciesId = melodySpecies }); // 같은 파트 둘째는 맡지 않는다
            var notes = new List<BandNote>();
            BandScoreBook.ToNotes(sc, members, notes);
            Assert.Greater(notes.Count, 50);
            foreach (var n in notes)
            {
                Assert.AreEqual(BandPart.Melody, n.Part);
                Assert.AreEqual(0, n.Seat);
            }
            for (int i = 1; i < notes.Count; i++) Assert.LessOrEqual(notes[i - 1].Step, notes[i].Step);
        }

        [Test]
        public void FestivalEasyIsGentle()
        {
            var sc = BandScoreBook.Get(BandSongId.Festival);
            var song = BandSongBook.Get(BandSongId.Festival);
            var members = new List<MonsterInstance>();
            foreach (var p in BandScoreBook.StemParts) members.Add(new MonsterInstance { SpeciesId = FirstSpeciesOf(p) });
            var notes = new List<BandNote>();
            BandScoreBook.ToNotes(sc, members, notes);
            var chart = new List<BandChartNote>();
            BandChart.Build(song, notes, members, BandDifficulty.Easy, chart);
            Assert.Greater(chart.Count, 30, "쉬움도 곡 내내 칠 거리가 있다");
            var perBar = new Dictionary<int, int>();
            foreach (var c in chart)
            {
                Assert.AreEqual(0, c.Step % 4, 1e-9, "쉬움은 1·3박만");
                Assert.AreEqual(0, c.HoldSteps, 1e-9, "쉬움은 롱노트 없음");
                int bar = (int)(c.Step / 8);
                int k;
                perBar.TryGetValue(bar, out k);
                perBar[bar] = k + 1;
            }
            foreach (var kv in perBar) Assert.LessOrEqual(kv.Value, 2, "쉬움은 마디에 둘까지");
            var master = new List<BandChartNote>();
            BandChart.Build(song, notes, members, BandDifficulty.Master, master);
            Assert.Greater(master.Count, chart.Count * 3, "마스터는 쉬움보다 확실히 많다");
        }

        [Test]
        public void VillageLoopSkipsClimaxAndGrowsWithVillage()
        {
            var small = BandScoreBook.VillageLoop("t1", 1);
            var full = BandScoreBook.VillageLoop("t3", 3);
            Assert.IsTrue(small.Loop);
            Assert.AreEqual(64, small.LengthBeats, 1e-9, "가 + 가' = 16마디");
            Assert.Less(small.Parts.Count, full.Parts.Count, "마을이 자라면 파트가 늘어난다");
            // 클라이맥스(나)의 높은 음은 주선율에 없다. 가' 끝의 높은 두 음(G5 → C6)도 뺐다(되풀이 끝에서 확 튀어 오른다는 소감).
            foreach (var p in full.Parts)
                if (p.Voice == Voice.Flute)
                    foreach (var n in p.Notes)
                    {
                        Assert.Less(n.Midi, 84, "주선율 C6 이상은 나(클라이맥스)·마무리에만");
                        if (n.Beat >= 60) Assert.LessOrEqual(n.Midi, 74, "되풀이 끝 마디는 낮게(D5 이하) 닫힌다");
                    }
            foreach (var p in full.Parts)
                foreach (var n in p.Notes) Assert.Less(n.Beat, 64, "되풀이 길이 안");
        }

        /// <summary>
        /// 녹음 곡 악보의 마디 첫 박이 노래의 첫 박과 같다. 화음(베이스)은 대개 마디 첫 박에서 바뀌므로, 다른 박에서 더 자주 바뀌면 마디가 밀린 것이다.
        /// "별보다 크게"가 한 박 밀려 노트의 센 박이 노래와 어긋난 버그(12-22).
        /// </summary>
        [TestCase(BandSongId.LouderStars)]
        [TestCase(BandSongId.UnsentLetter)]
        [TestCase(BandSongId.MorningStar)]
        [TestCase(BandSongId.RoundSong)]
        [TestCase(BandSongId.AcornHideSeek)]
        [TestCase(BandSongId.FirstStage)]
        [TestCase(BandSongId.FluteMedley)]
        [TestCase(BandSongId.HarpMedley)]
        [TestCase(BandSongId.DawnRush)]
        [TestCase(BandSongId.RainyTeahouse)]
        [TestCase(BandSongId.StormChaseKorean)]
        [TestCase(BandSongId.StormChaseJapanese)]
        [TestCase(BandSongId.StormChaseChinese)]
        [TestCase(BandSongId.StormChaseEnglish)]
        public void RecordedSongBarsStartOnTheDownbeat(BandSongId id)
        {
            var changes = new int[4];
            int before = -1;
            foreach (var n in BandScoreBook.Get(id).Parts[BandPart.Bass][0].Notes)
            {
                int pitch = (int)n.Midi % 12;
                if (before >= 0 && pitch != before) changes[(int)System.Math.Floor(n.Beat + 1e-6) % 4]++;
                before = pitch;
            }
            string counts = id + ": 박마다 베이스가 바뀐 횟수 " + string.Join(", ", changes);
            for (int beat = 1; beat < 4; beat++) Assert.Greater(changes[0], changes[beat], counts);
        }

        /// <summary>새 완성곡 셋(12-16)도 다섯 파트·갈래 키·곡 표 길이가 맞고, 쉬움이 순하며 모든 난이도에 칠 거리가 있다.</summary>
        [Test]
        public void EveryScoreSongIsCompleteAndPlayable()
        {
            var members = new List<MonsterInstance>();
            foreach (var p in BandScoreBook.StemParts) members.Add(new MonsterInstance { SpeciesId = FirstSpeciesOf(p) });
            foreach (var id in new[] { BandSongId.Festival, BandSongId.MoonLullaby, BandSongId.ForestRun, BandSongId.RainyTeahouse,
                                       BandSongId.MarketGroove, BandSongId.HillMarch, BandSongId.HomeFields, BandSongId.RoundSong, BandSongId.StarSolo,
                                       BandSongId.FirstStage, BandSongId.FireflyPath, BandSongId.CaveOath, BandSongId.AcornHideSeek, BandSongId.StormChase, BandSongId.BrambleTheme,
                                       BandSongId.DawnRush, BandSongId.NeonFirefly, BandSongId.SkyHigh, BandSongId.LouderStars, BandSongId.UnsentLetter, BandSongId.MorningStar, BandSongId.FluteMedley, BandSongId.HarpMedley })
            {
                var sc = BandScoreBook.Get(id);
                Assert.IsNotNull(sc, id.ToString());
                foreach (var p in BandScoreBook.StemParts) Assert.IsTrue(sc.Parts.ContainsKey(p), id + " " + p);
                var song = BandSongBook.Get(id);
                Assert.AreEqual(id, song.Id);
                Assert.AreEqual(BandArranger.TotalSteps(song) / 2.0, sc.Song.LengthBeats, 1e-6, id + ": 공연 길이 = 갈래 길이");
                // 규칙이 바뀜(사용자 결정): 처음 열린 완성곡은 마을 축제·첫 무대, 악기 메들리는 악기를 얻으면, 나머지는 궁합을 찾으면 열린다(BandSongUnlocksTests).
                var open = new SaveData();
                var combo = BandSongUnlocks.ComboFor(id);
                if (combo.HasValue) open.FoundCombos.Add((int)combo.Value);
                var special = BandSongUnlocks.SpecialFor(id, BandSongUnlocks.Special);
                if (special != null) open.FoundSpecialCombos.Add(special.Id);
                bool quest = BandSongUnlocks.NeedsQuest(id); // 폭풍 추격·별보다 크게는 퀘스트로 열린다(12-22)
                if (quest) open.FoundSpecialCombos.Add(BandSongUnlocks.QuestIdFor(id));
                var medley = BandInstrumentSongs.ForSong(id);
                if (medley != null && !open.OwnedInstruments.Contains(medley.Instrument)) open.OwnedInstruments.Add(medley.Instrument);
                Assert.IsTrue(combo.HasValue || medley != null || special != null || quest || id == BandSongId.Festival || id == BandSongId.FirstStage, id + ": 처음 여는 곡 말고는 궁합이나 퀘스트로 열린다");
                Assert.IsTrue(BandSongBook.IsUnlocked(open, id), id + ": 궁합을 찾으면 열림");
                var notes = new List<BandNote>();
                BandScoreBook.ToNotes(sc, members, notes);
                int last = -1;
                for (int d = 0; d < BandChart.DifficultyCount; d++)
                {
                    var chart = new List<BandChartNote>();
                    BandChart.Build(song, notes, members, (BandDifficulty)d, chart);
                    Assert.Greater(chart.Count, 30, id + " " + (BandDifficulty)d);
                    Assert.Greater(chart.Count, last, id + ": 난이도가 오를수록 노트가 많다");
                    last = chart.Count;
                    if (d == 0) foreach (var c in chart) Assert.AreEqual(0, c.HoldSteps, 1e-9, id + " 쉬움은 롱노트 없음");
                }
            }
        }

        /// <summary>공연곡은 마을 축제쯤 되어야 한다(사용자 12-22: 20초 남짓한 곡은 너무 짧다). 다시 쓴 곡이 다시 짧아지지 않게 지킨다.</summary>
        [Test]
        public void LengthenedSongsAreAtLeastAsLongAsFestival()
        {
            // 기준은 사용자가 말한 때의 마을 축제(33마디, 76초). 녹음판은 더 길어져 기준으로 쓰지 않는다.
            var old = BandScoreBook.VillageFair().Song;
            double fair = old.LengthBeats * old.SecondsPerBeat;
            foreach (var id in new[] { BandSongId.Village, BandSongId.Wind, BandSongId.Echo, BandSongId.StormChase,
                                       BandSongId.Plenty, BandSongId.DawnRush, BandSongId.NeonFirefly, BandSongId.SkyHigh })
            {
                Assert.GreaterOrEqual(Seconds(id), fair, id.ToString());
                var sc = BandScoreBook.Get(id);
                Assert.AreEqual(BandArranger.TotalSteps(BandSongBook.Get(id)) / 2.0, sc.Song.LengthBeats, 1e-6, id + ": 공연 길이 = 갈래 길이");
            }
        }

        private static double Seconds(BandSongId id)
        {
            var song = BandScoreBook.Get(id).Song;
            return song.LengthBeats * song.SecondsPerBeat;
        }

        private static string FirstSpeciesOf(BandPart part)
        {
            foreach (var spec in MonsterCatalog.All.Values)
                if (BandRules.VoiceOf(spec).Part == part) return spec.Id;
            Assert.Fail("파트 " + part + " 라비가 없다");
            return null;
        }
    }
}
