// 역할: 하모니 밴드 규칙 테스트(무대 자리 수, 모든 라비의 파트, 자리 배치, 궁합, 하루 한 번 공연, 편곡 음이 소리 범위 안인지, 옛 저장 옮기기).
using System.Collections.Generic;
using BrambleSong.Logic;
using NUnit.Framework;

namespace BrambleSong.Tests
{
    public class BandRulesTests
    {
        private static MonsterInstance M(int id, string species, bool variant = false)
        {
            return new MonsterInstance { Id = id, SpeciesId = species, Hp = 8, Attack = 1, Speed = 4, IsVariant = variant };
        }

        private static SaveData Stage(int level, params string[] species)
        {
            var s = new SaveData { Day = 3, Coins = 0 };
            s.SetLevel(BuildingId.Stage, level);
            for (int i = 0; i < species.Length; i++) s.Ranch.Add(M(i + 1, species[i]));
            return s;
        }

        [Test]
        public void SeatsGrowWithStageLevel()
        {
            Assert.AreEqual(0, BandRules.SeatCount(0));
            Assert.AreEqual(3, BandRules.SeatCount(1));
            Assert.AreEqual(4, BandRules.SeatCount(2));
            Assert.AreEqual(5, BandRules.SeatCount(3));
            Assert.AreEqual(BandRules.MaxSeats, BandRules.SeatCount(BuildingRules.MaxLevel));
        }

        [Test]
        public void EveryPartHasSeveralSpecies()
        {
            // 조합이 많으려면 파트마다 고를 라비가 여럿이어야 하고, 같은 파트 안에서도 버릇이 달라야 한다.
            var perPart = new int[BandRules.PartCount];
            var styles = new HashSet<int>[BandRules.PartCount];
            for (int i = 0; i < styles.Length; i++) styles[i] = new HashSet<int>();
            foreach (var spec in MonsterCatalog.All.Values)
            {
                var v = BandRules.VoiceOf(spec);
                perPart[(int)v.Part]++;
                styles[(int)v.Part].Add(v.Style);
                Assert.That(v.Style, Is.InRange(0, 2), spec.Id);
            }
            for (int p = 0; p < BandRules.PartCount; p++)
            {
                Assert.GreaterOrEqual(perPart[p], 4, ((BandPart)p).ToString());
                Assert.AreEqual(3, styles[p].Count, ((BandPart)p) + " 버릇 세 가지가 다 쓰여야 한다");
            }
        }

        [Test]
        public void ToggleFillsSeatsAndStopsWhenFull()
        {
            var s = Stage(1, "mole", "bear", "mouse", "deer");
            Assert.AreEqual(SeatResult.Done, BandRules.Toggle(s, 1));
            Assert.AreEqual(SeatResult.Done, BandRules.Toggle(s, 2));
            Assert.AreEqual(SeatResult.Done, BandRules.Toggle(s, 3));
            Assert.AreEqual(SeatResult.NoSeat, BandRules.Toggle(s, 4), "1레벨 무대는 3자리");
            Assert.AreEqual(SeatResult.Done, BandRules.Toggle(s, 2), "선 라비를 다시 누르면 내린다");
            Assert.AreEqual(0, s.BandSeats[1]);
            Assert.AreEqual(SeatResult.Done, BandRules.Toggle(s, 4));
            Assert.AreEqual(4, s.BandSeats[1], "빈 자리 중 첫 자리에 선다");
        }

        [Test]
        public void SoldLabiLeavesTheStage()
        {
            var s = Stage(1, "mole", "bear");
            BandRules.Toggle(s, 1);
            BandRules.Toggle(s, 2);
            s.RemoveMonster(1);
            BandRules.Normalize(s);
            CollectionAssert.DoesNotContain(s.BandSeats, 1);
            var members = new List<MonsterInstance>();
            BandRules.Members(s, members);
            Assert.AreEqual(1, members.Count);
        }

        [Test]
        public void CombosFollowLineup()
        {
            var combos = new List<BandCombo>();
            // 두더지(리듬) + 곰(베이스) = 그루브. 마을 곡은 주선율을 살리는데 주선율이 없다.
            BandRules.Combos(new[] { M(1, "mole"), M(2, "bear") }, BandSongId.Village, combos);
            CollectionAssert.Contains(combos, BandCombo.Groove);
            CollectionAssert.DoesNotContain(combos, BandCombo.SongMatch);

            // 다섯 파트 모두: 두더지·곰·사슴·쥐·나비
            BandRules.Combos(new[] { M(1, "mole"), M(2, "bear"), M(3, "deer"), M(4, "mouse"), M(5, "butterfly") }, BandSongId.Village, combos);
            CollectionAssert.Contains(combos, BandCombo.FullBand);
            CollectionAssert.Contains(combos, BandCombo.SongMatch);

            // 주선율 둘 + 금빛 주선율
            BandRules.Combos(new[] { M(1, "mouse", true), M(2, "bird") }, BandSongId.Village, combos);
            CollectionAssert.Contains(combos, BandCombo.Duet);
            CollectionAssert.Contains(combos, BandCombo.StarSolo);

            // 빈터 라비 셋(쥐·다람쥐·나비) = 고향 친구
            BandRules.Combos(new[] { M(1, "mouse"), M(2, "squirrel"), M(3, "butterfly") }, BandSongId.Village, combos);
            CollectionAssert.Contains(combos, BandCombo.Hometown);

            // 밤 라비 셋(박쥐·올빼미·도깨비불)
            BandRules.Combos(new[] { M(1, "bat"), M(2, "owl"), M(3, "wisp") }, BandSongId.Village, combos);
            CollectionAssert.Contains(combos, BandCombo.NightChorus);

            // 북을 좋아하는 셋(두더지·곰·두꺼비) = 한목소리, 리듬 둘은 아님
            BandRules.Combos(new[] { M(1, "mole"), M(2, "bear"), M(3, "toad") }, BandSongId.Village, combos);
            CollectionAssert.Contains(combos, BandCombo.OneVoice);
            CollectionAssert.DoesNotContain(combos, BandCombo.BigBeat);
        }

        [Test]
        public void EveryComboIsReachable()
        {
            // 모든 궁합을 실제 라비로 이룰 수 있어야 한다(영영 못 찾는 궁합이 없게).
            var found = new HashSet<BandCombo>();
            var combos = new List<BandCombo>();
            var ids = new List<string>(MonsterCatalog.All.Keys);
            var r = new SeededRandom(7);
            for (int t = 0; t < 4000 && found.Count < BandRules.ComboCount; t++)
            {
                var lineup = new List<MonsterInstance>();
                int n = 1 + (int)(r.NextDouble() * BandRules.MaxSeats);
                for (int i = 0; i < n; i++) lineup.Add(M(i + 1, ids[(int)(r.NextDouble() * ids.Count)], r.NextDouble() < 0.2));
                foreach (var song in BandSongBook.Order)
                {
                    BandRules.Combos(lineup, song, combos);
                    foreach (var c in combos) found.Add(c);
                }
            }
            Assert.AreEqual(BandRules.ComboCount, found.Count);
            Assert.AreEqual(BandRules.ComboCount, System.Enum.GetValues(typeof(BandCombo)).Length);
        }

        [Test]
        public void ConcertOncePerDayPaysAndRecordsCombos()
        {
            var s = Stage(1, "mole", "bear", "mouse");
            Assert.AreEqual(ConcertResult.NoMembers, BandRules.Check(s, BandSongId.Village));
            BandRules.Toggle(s, 1);
            BandRules.Toggle(s, 2);
            BandRules.Toggle(s, 3);
            var members = new List<MonsterInstance>();
            var combos = new List<BandCombo>();
            var fresh = new List<BandCombo>();
            int coins, ups;
            Assert.AreEqual(ConcertResult.Played, BandRules.Perform(s, BandSongId.Village, new FixedRandom(0.5), members, combos, fresh, out coins, out ups));
            Assert.Greater(coins, 0);
            Assert.AreEqual(coins, s.Coins);
            Assert.AreEqual(1, s.ConcertsDone);
            CollectionAssert.Contains(fresh, BandCombo.Groove);
            CollectionAssert.Contains(s.FoundCombos, (int)BandCombo.Groove);
            Assert.AreEqual(BandRules.ConcertExp, s.FindMonster(1).Exp);
            Assert.AreEqual(ConcertResult.AlreadyPlayed, BandRules.Perform(s, BandSongId.Village, new FixedRandom(0.5), members, combos, fresh, out coins, out ups));
            s.Day++;
            Assert.AreEqual(ConcertResult.Played, BandRules.Perform(s, BandSongId.Village, new FixedRandom(0.5), members, combos, fresh, out coins, out ups));
            Assert.AreEqual(0, fresh.Count, "이미 찾은 궁합은 다시 새로 알리지 않는다");
        }

        [Test]
        public void CombosRaiseTheReward()
        {
            var plain = new List<BandCombo>();
            var lineup = new[] { M(1, "mole"), M(2, "bear") };
            var withCombos = new List<BandCombo>();
            BandRules.Combos(lineup, BandSongId.Village, withCombos);
            Assert.Greater(BandRules.PreviewCoins(lineup, withCombos), BandRules.PreviewCoins(lineup, plain));
        }

        /// <summary>무대 창에 보이는 보상이 실제로 받는 보상과 같은지. 도전을 켜도 보이는 값이 그대로였던 버그.</summary>
        [Test]
        public void ShownRewardIncludesChallengesAndDifficulty()
        {
            int all = 0;
            foreach (var m in BandModifiers.All) all |= (int)m;
            for (int d = 0; d < BandChart.DifficultyCount; d++)
                foreach (int mods in new[] { 0, (int)BandModifier.SuddenDeath, all })
                {
                    var s = Stage(1, "mole", "bear");
                    BandRules.Toggle(s, 1);
                    BandRules.Toggle(s, 2);
                    var members = new List<MonsterInstance>();
                    var combos = new List<BandCombo>();
                    BandRules.Members(s, members);
                    BandRules.Combos(members, BandSongId.Village, combos);
                    int shown = BandRecords.ExpectedCoins(s, members, combos, (BandDifficulty)d, mods);
                    int plain = BandRecords.ExpectedCoins(s, members, combos, (BandDifficulty)d, 0);
                    int coins, ups;
                    BandRules.Perform(s, BandSongId.Village, new FixedRandom(0.5), members, combos, new List<BandCombo>(),
                        BandRecords.RewardMultiplier(BandRecords.PreviewRank, (BandDifficulty)d, mods), out coins, out ups);
                    Assert.AreEqual(coins, shown, "보이는 보상 = 받는 보상");
                    if (mods != 0) Assert.Greater(shown, plain, "도전을 켜면 보이는 보상도 오른다");
                }
        }

        [Test]
        public void SongsNeedTheirScores()
        {
            var s = Stage(1, "mouse");
            Assert.IsTrue(BandSongBook.IsUnlocked(s, BandSongId.Village));
            Assert.IsFalse(BandSongBook.IsUnlocked(s, BandSongId.Moon));
            BandRules.Toggle(s, 1);
            Assert.AreEqual(ConcertResult.SongLocked, BandRules.Check(s, BandSongId.Moon));
            s.KnownSongs.Add((int)SongId.Moon);
            Assert.AreEqual(ConcertResult.Played, BandRules.Check(s, BandSongId.Moon));
        }

        [Test]
        public void SongsAreEightBarsOfEighths()
        {
            foreach (var id in BandSongBook.Order)
            {
                var song = BandSongBook.Get(id);
                // 조합식 곡은 8마디. 완성곡(BandScoreBook)은 곡 길이 그대로(규칙 바뀜: 완성곡 먼저 만들기).
                if (BandScoreBook.Get(id) == null) Assert.AreEqual(8, song.Bars, id.ToString());
                Assert.AreEqual(song.Bars * BandSongBook.StepsPerBar, song.StepCount, id.ToString());
                Assert.AreNotEqual(BandSongBook.Hold, song.Melody[0], id + " 첫 칸은 끌기일 수 없다");
            }
        }

        [Test]
        public void ArrangementStaysInSoundRange()
        {
            // 모든 종을 모든 곡에 세워 보고, 음이 소리 파일 범위(북은 네 북 소리) 안인지 본다.
            var notes = new List<BandNote>();
            foreach (var id in BandSongBook.Order)
                foreach (var spec in MonsterCatalog.All.Values)
                {
                    BandArranger.Arrange(BandSongBook.Get(id), new[] { M(1, spec.Id, true), M(2, spec.Id) }, notes);
                    Assert.Greater(notes.Count, 0, spec.Id);
                    foreach (var n in notes)
                    {
                        if (n.Tone == Instrument.Drum)
                            Assert.That(n.Midi, Is.EqualTo(PhraseBook.DrumLow).Or.EqualTo(PhraseBook.DrumMid).Or.EqualTo(PhraseBook.DrumHigh).Or.EqualTo(PhraseBook.DrumSlap), spec.Id);
                        else
                            Assert.That(n.Midi, Is.InRange(PhraseBook.NoteMin, PhraseBook.NoteMax), id + " " + spec.Id);
                        Assert.That(n.Step, Is.InRange(-1, BandArranger.TotalSteps(BandSongBook.Get(id))), spec.Id);
                        Assert.That(n.Velocity, Is.InRange(0.05f, 1f), spec.Id);
                    }
                }
        }

        [Test]
        public void DifferentLineupsSoundDifferent()
        {
            // "같은 곡도 편성마다 다르게": 같은 파트라도 버릇이 다르면 음 목록이 다르다.
            var a = new List<BandNote>();
            var b = new List<BandNote>();
            var song = BandSongBook.Get(BandSongId.Village);
            BandArranger.Arrange(song, new[] { M(1, "mole") }, a);
            BandArranger.Arrange(song, new[] { M(1, "hedgehog") }, b);
            Assert.AreNotEqual(a.Count, b.Count);
            BandArranger.Arrange(song, new[] { M(1, "bear") }, a);
            BandArranger.Arrange(song, new[] { M(1, "toad") }, b);
            Assert.AreNotEqual(Signature(a), Signature(b));
        }

        private static int Signature(List<BandNote> notes)
        {
            int h = 17;
            foreach (var n in notes) h = h * 31 + n.Midi * 7 + (int)(n.Step * 4);
            return h;
        }

        [Test]
        public void ArrangementIsSorted()
        {
            var notes = new List<BandNote>();
            BandArranger.Arrange(BandSongBook.Get(BandSongId.Echo), new[] { M(1, "mole"), M(2, "fox"), M(3, "wisp"), M(4, "deer"), M(5, "wolf") }, notes);
            for (int i = 1; i < notes.Count; i++) Assert.LessOrEqual(notes[i - 1].Step, notes[i].Step);
        }

        [Test]
        public void DegreesMapToMajorScale()
        {
            Assert.AreEqual(0, BandSongBook.DegreeToSemitones(0));
            Assert.AreEqual(4, BandSongBook.DegreeToSemitones(2));
            Assert.AreEqual(12, BandSongBook.DegreeToSemitones(7));
            Assert.AreEqual(14, BandSongBook.DegreeToSemitones(8));
            Assert.AreEqual(-1, BandSongBook.DegreeToSemitones(-1));
            Assert.AreEqual(-12, BandSongBook.DegreeToSemitones(-7));
        }

        [Test]
        public void OldSaveGetsEmptyBand()
        {
            var old = new SaveData { BandSeats = null, FoundCombos = null };
            old.BuildingLevels = new List<int> { 1, 0, 0, 1, 0, 0 }; // 무대 칸이 없던 저장
            Assert.IsTrue(SaveMigrator.Migrate(old));
            Assert.IsNotNull(old.BandSeats);
            Assert.IsNotNull(old.FoundCombos);
            Assert.AreEqual(0, old.LevelOf(BuildingId.Stage));
            BandRules.Normalize(old);
            Assert.AreEqual(BandRules.MaxSeats, old.BandSeats.Count);
        }

        [Test]
        public void StageCostsNoFang()
        {
            for (int lv = 1; lv <= BuildingRules.MaxLevel; lv++)
                foreach (var m in BuildingRules.CostToReach(BuildingId.Stage, lv).Materials)
                    Assert.AreNotEqual(CraftMaterial.Fang, m.Kind);
        }
    }
}
