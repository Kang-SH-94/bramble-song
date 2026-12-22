// 역할: 주간 공연 의뢰 테스트(같은 주 같은 의뢰, 열린 곡만, 조건 판정, 주에 한 번 보상).
using System.Collections.Generic;
using BrambleSong.Logic;
using NUnit.Framework;

namespace BrambleSong.Tests
{
    public class BandWeeklyTests
    {
        private static BandResult Result(BandRank rank, bool full = false, int mods = 0, bool failed = false)
        {
            return new BandResult { Song = BandSongId.Village, Difficulty = BandDifficulty.Hard, Rank = rank, FullCombo = full, Modifiers = mods, Failed = failed, Score = 1 };
        }

        [Test]
        public void SameWeekKeepsRequestNewWeekChangesIt()
        {
            var save = new SaveData { Day = 1 };
            bool changed;
            var a = BandWeeklyRules.Current(save, out changed);
            Assert.IsTrue(changed);
            save.Day = 7;
            var b = BandWeeklyRules.Current(save, out changed);
            Assert.IsFalse(changed, "같은 주(1~7일)는 같은 의뢰");
            Assert.AreSame(a, b);
            save.Day = 8;
            var c = BandWeeklyRules.Current(save, out changed);
            Assert.IsTrue(changed);
            Assert.AreEqual(1, c.Week);
            Assert.AreEqual(7, BandWeeklyRules.DaysLeft(1));
            Assert.AreEqual(1, BandWeeklyRules.DaysLeft(7));
            Assert.AreEqual(7, BandWeeklyRules.DaysLeft(8));
        }

        [Test]
        public void RequestsUseOpenSongsAndValidValues()
        {
            for (int day = 1; day < 400; day += 7)
            {
                var save = new SaveData { Day = day };
                bool changed;
                var w = BandWeeklyRules.Current(save, out changed);
                Assert.IsTrue(BandSongBook.IsUnlocked(save, (BandSongId)w.Song), "닫힌 곡은 의뢰하지 않는다");
                Assert.That(w.Difficulty, Is.InRange(1, 3), "보통·어려움·마스터");
                Assert.That(w.Condition, Is.InRange(0, 4));
                if (w.Condition == (int)BandWeeklyCondition.WithoutPart) Assert.That(w.Param, Is.InRange(0, BandRules.PartCount - 1));
                if (w.Condition == (int)BandWeeklyCondition.RankAtLeast) Assert.That(w.Param, Is.InRange((int)BandRank.S, (int)BandRank.SS));
            }
        }

        [Test]
        public void ConditionsAreChecked()
        {
            var mole = new MonsterInstance { Id = 1, SpeciesId = "mole" };
            var members = new List<MonsterInstance> { mole };
            var noCombos = new List<BandCombo>();
            var w = new BandWeeklyData { Week = 0, Song = (int)BandSongId.Village, Difficulty = (int)BandDifficulty.Hard };

            w.Condition = (int)BandWeeklyCondition.RankAtLeast; w.Param = (int)BandRank.SS;
            Assert.IsFalse(BandWeeklyRules.Satisfies(w, Result(BandRank.S), members, noCombos));
            Assert.IsTrue(BandWeeklyRules.Satisfies(w, Result(BandRank.SS), members, noCombos));
            Assert.IsFalse(BandWeeklyRules.Satisfies(w, Result(BandRank.SSS, failed: true), members, noCombos), "실패한 판은 안 된다");

            var r = Result(BandRank.SSS);
            r.Difficulty = BandDifficulty.Normal;
            Assert.IsFalse(BandWeeklyRules.Satisfies(w, r, members, noCombos), "난이도가 다르면 안 된다");

            int molePart = (int)BandRules.VoiceOf(MonsterCatalog.Get("mole")).Part;
            w.Condition = (int)BandWeeklyCondition.WithoutPart; w.Param = molePart;
            Assert.IsFalse(BandWeeklyRules.Satisfies(w, Result(BandRank.SSS), members, noCombos), "뺄 파트가 무대에 있다");
            w.Param = (molePart + 1) % BandRules.PartCount;
            Assert.IsTrue(BandWeeklyRules.Satisfies(w, Result(BandRank.A), members, noCombos));
            Assert.IsFalse(BandWeeklyRules.Satisfies(w, Result(BandRank.B), members, noCombos));

            w.Condition = (int)BandWeeklyCondition.WithCombo; w.Param = (int)BandCombo.Groove;
            Assert.IsFalse(BandWeeklyRules.Satisfies(w, Result(BandRank.SSS), members, noCombos));
            Assert.IsTrue(BandWeeklyRules.Satisfies(w, Result(BandRank.A), members, new List<BandCombo> { BandCombo.Groove }));

            w.Condition = (int)BandWeeklyCondition.WithModifier; w.Param = (int)BandModifier.Mirror;
            Assert.IsFalse(BandWeeklyRules.Satisfies(w, Result(BandRank.SSS), members, noCombos));
            Assert.IsTrue(BandWeeklyRules.Satisfies(w, Result(BandRank.A, mods: (int)(BandModifier.Mirror | BandModifier.Hidden)), members, noCombos));

            w.Condition = (int)BandWeeklyCondition.FullCombo;
            Assert.IsFalse(BandWeeklyRules.Satisfies(w, Result(BandRank.SSS), members, noCombos));
            Assert.IsTrue(BandWeeklyRules.Satisfies(w, Result(BandRank.C, full: true), members, noCombos));
        }

        [Test]
        public void RewardIsGivenOncePerWeek()
        {
            var save = new SaveData { Day = 3 };
            var mole = new MonsterInstance { Id = 1, SpeciesId = "mole" };
            save.Ranch.Add(mole);
            save.BandWeekly = new BandWeeklyData { Week = 0, Song = (int)BandSongId.Village, Difficulty = (int)BandDifficulty.Hard, Condition = (int)BandWeeklyCondition.FullCombo };
            int coinsBefore = save.Coins, fangBefore = save.MaterialCount(CraftMaterial.Fang);
            int coins; string egg;
            var members = new List<MonsterInstance> { mole };
            Assert.IsTrue(BandWeeklyRules.TryComplete(save, Result(BandRank.S, full: true), members, new List<BandCombo>(), new FixedRandom(0.1), out coins, out egg));
            Assert.AreEqual(BandWeeklyRules.RewardCoins(save.BandWeekly), coins);
            Assert.AreEqual(coinsBefore + coins, save.Coins);
            Assert.AreEqual(fangBefore + BandWeeklyRules.FangReward, save.MaterialCount(CraftMaterial.Fang));
            Assert.AreEqual("mole", egg);
            Assert.IsTrue(save.Eggs[0].ParentVariant);
            Assert.IsTrue(save.BandWeekly.Done);
            Assert.IsFalse(BandWeeklyRules.TryComplete(save, Result(BandRank.S, full: true), members, new List<BandCombo>(), new FixedRandom(0.1), out coins, out egg), "주에 한 번");
        }
    }
}
