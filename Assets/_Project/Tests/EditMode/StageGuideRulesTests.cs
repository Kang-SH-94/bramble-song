// 역할: 무대 창 안내 규칙(StageGuideRules) 자동 테스트. 알아서 채우기, 이룰 수 있는 합주 보너스, 차례·탭 보이기를 본다.
using System.Collections.Generic;
using System.Linq;
using BrambleSong.Logic;
using NUnit.Framework;

namespace BrambleSong.Tests
{
    public class StageGuideRulesTests
    {
        private const BandSongId Song = BandSongId.Festival;

        private static SaveData Save(int stageLevel, params string[] species)
        {
            var save = new SaveData();
            save.SetLevel(BuildingId.Stage, stageLevel);
            int id = 1;
            foreach (var sp in species) save.Ranch.Add(new MonsterInstance { Id = id++, SpeciesId = sp });
            BandRules.Normalize(save);
            return save;
        }

        private static List<BandCombo> CombosOf(SaveData save)
        {
            var members = new List<MonsterInstance>();
            var combos = new List<BandCombo>();
            BandRules.Members(save, members);
            BandRules.Combos(members, Song, combos);
            return combos;
        }

        [Test]
        public void NewGameStartsOnEasy()
        {
            Assert.AreEqual((int)BandDifficulty.Easy, new SaveData().BandDifficultyPick);
        }

        [Test]
        public void StepsGoFromSeatToPlayThenStopPushing()
        {
            var save = Save(1, "mole");
            Assert.AreEqual(StageStep.Seat, StageGuideRules.CurrentStep(save, 0));
            Assert.AreEqual(StageStep.Play, StageGuideRules.CurrentStep(save, 1));
            save.ConcertsDone = 1;
            Assert.AreEqual(StageStep.None, StageGuideRules.CurrentStep(save, 1), "해 본 사람에게는 재촉하지 않는다");
            Assert.AreEqual(StageStep.Seat, StageGuideRules.CurrentStep(save, 0), "무대가 비면 다시 라비부터");
        }

        [Test]
        public void FillKeepsChosenLabiAndLeavesNoEmptySeat()
        {
            var save = Save(1, "mouse", "fox", "bird", "mole", "bear");
            BandRules.Seat(save, 1, 2);
            Assert.IsTrue(StageGuideRules.CanFill(save));
            Assert.AreEqual(2, StageGuideRules.FillEmpty(save, Song));
            Assert.AreEqual(2, save.BandSeats[1], "내가 고른 라비는 그대로");
            Assert.IsFalse(save.BandSeats.Take(3).Contains(0));
            Assert.AreEqual(3, save.BandSeats.Take(3).Distinct().Count(), "같은 라비가 두 번 서지 않는다");
            Assert.AreEqual(0, save.BandSeats[3], "아직 없는 자리에는 세우지 않는다");
            Assert.IsFalse(StageGuideRules.CanFill(save));
        }

        [Test]
        public void FillMixesDifferentSounds()
        {
            // 가락 라비 셋만 세우면 받는 멜이 적다. 박자·낮은 소리가 있으면 섞어 세운다.
            var save = Save(1, "mouse", "raccoon", "bird", "mole", "bear");
            StageGuideRules.FillEmpty(save, Song);
            CollectionAssert.Contains(CombosOf(save), BandCombo.Groove);
        }

        [Test]
        public void FillWorksWithFewerLabiThanSeats()
        {
            var save = Save(3, "mole");
            Assert.AreEqual(1, StageGuideRules.FillEmpty(save, Song));
            Assert.IsFalse(StageGuideRules.CanFill(save));
            Assert.AreEqual(0, StageGuideRules.FillEmpty(Save(1), Song));
        }

        [Test]
        public void MakeableAgreesWithTryingEveryLineup()
        {
            // 빨리 고르는 방법이 모든 조합을 다 해 본 답과 같은지. 다르면 "할 수 있어요"가 거짓말이 된다.
            var random = new System.Random(7);
            var species = MonsterCatalog.All.Select(m => m.Key).ToArray();
            for (int round = 0; round < 60; round++)
            {
                var pick = Enumerable.Range(0, 1 + random.Next(8)).Select(_ => species[random.Next(species.Length)]).ToArray();
                var save = Save(1 + random.Next(3), pick);
                int seats = BandRules.SeatCount(save.LevelOf(BuildingId.Stage));
                var possible = new HashSet<BandCombo>();
                var made = new List<BandCombo>();
                for (int mask = 1; mask < 1 << save.Ranch.Count; mask++)
                {
                    var g = save.Ranch.Where((m, i) => (mask & 1 << i) != 0).ToList();
                    if (g.Count > seats) continue;
                    BandRules.Combos(g, Song, made);
                    possible.UnionWith(made);
                }
                var group = new List<MonsterInstance>();
                for (int c = 0; c < BandRules.ComboCount; c++)
                    Assert.AreEqual(possible.Contains((BandCombo)c), StageGuideRules.Makeable(save, Song, (BandCombo)c, group),
                        (BandCombo)c + " / " + string.Join(",", pick) + " / 자리 " + seats);
            }
        }

        [Test]
        public void SeatGroupMakesTheBonusAndKeepsOthersWhenItCan()
        {
            var save = Save(1, "mouse", "mole", "bear");
            BandRules.Seat(save, 0, 1);
            var group = new List<MonsterInstance>();
            Assert.IsTrue(StageGuideRules.Makeable(save, Song, BandCombo.Groove, group));
            StageGuideRules.SeatGroup(save, Song, BandCombo.Groove, group);
            CollectionAssert.Contains(CombosOf(save), BandCombo.Groove);
            CollectionAssert.Contains(save.BandSeats, 1, "서 있던 라비도 남은 자리에 그대로 선다");
        }

        [Test]
        public void NewSongPromiseOnlyWhenOneWillOpen()
        {
            var save = Save(1, "mole", "bear");
            Assert.IsTrue(StageGuideRules.OpensNewSong(save, BandCombo.Groove));
            save.FoundCombos.Add((int)BandCombo.Groove);
            Assert.IsFalse(StageGuideRules.OpensNewSong(save, BandCombo.Groove));
        }

        [Test]
        public void RareTabsAppearLaterButNeverHideWhatIsOwned()
        {
            var save = Save(1, "mole");
            Assert.IsFalse(StageGuideRules.ShowsRecordsTab(save));
            Assert.IsFalse(StageGuideRules.ShowsFrameTab(save));
            save.OwnedFrames.Add((int)RhythmFrame.EmeraldJazz);
            Assert.IsTrue(StageGuideRules.ShowsFrameTab(save), "얻은 테두리가 있으면 바로 보인다");
            save.OwnedFrames.Clear();
            save.BandRecords.Add(new BandRecord());
            Assert.IsTrue(StageGuideRules.ShowsRecordsTab(save));
            save.ConcertsDone = StageGuideRules.FrameTabConcerts;
            Assert.IsTrue(StageGuideRules.ShowsFrameTab(save));
        }
    }
}
