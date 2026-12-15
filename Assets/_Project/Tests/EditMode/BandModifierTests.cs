// 역할: 공연 챌린지 수식어 테스트(보상 배율, 빠르게, 거울, 놓치면 끝, 금빛 기운 알 확률·목장 자리).
using System.Collections.Generic;
using BrambleSong.Logic;
using NUnit.Framework;

namespace BrambleSong.Tests
{
    public class BandModifierTests
    {
        [Test]
        public void MoreModsMorePay()
        {
            Assert.AreEqual(1.0, BandModifiers.Multiplier(0), 1e-9);
            int all = 0;
            foreach (var m in BandModifiers.All)
            {
                Assert.Greater(BandModifiers.Bonus(m), 0, m.ToString());
                all |= (int)m;
            }
            Assert.AreEqual(1.8, BandModifiers.Multiplier(all), 1e-9);
            Assert.AreEqual(1.5, BandModifiers.Tempo((int)BandModifier.Fast), 1e-9);
            Assert.AreEqual(1.0, BandModifiers.Tempo(0), 1e-9);
        }

        [Test]
        public void ToggleFlipsOneBit()
        {
            int m = BandModifiers.Toggle(0, BandModifier.Hidden);
            Assert.IsTrue(BandModifiers.Has(m, BandModifier.Hidden));
            Assert.IsFalse(BandModifiers.Has(m, BandModifier.Mirror));
            Assert.AreEqual(0, BandModifiers.Toggle(m, BandModifier.Hidden));
        }

        [Test]
        public void MirrorFlipsLanes()
        {
            var chart = new List<BandChartNote> { new BandChartNote { Lane = 0 }, new BandChartNote { Lane = 5 } };
            BandModifiers.Apply((int)BandModifier.Mirror, 6, chart);
            Assert.AreEqual(5, chart[0].Lane);
            Assert.AreEqual(0, chart[1].Lane);
            BandModifiers.Apply(0, 6, chart);
            Assert.AreEqual(5, chart[0].Lane, "거울이 꺼져 있으면 그대로");
        }

        [Test]
        public void GoldenEggNeedsModsAndRank()
        {
            int mods = (int)(BandModifier.Fast | BandModifier.SuddenDeath);
            Assert.AreEqual(0, BandModifiers.GoldenEggChance(0, BandRank.SSS));
            Assert.AreEqual(0, BandModifiers.GoldenEggChance(mods, BandRank.A));
            Assert.AreEqual(0.25, BandModifiers.GoldenEggChance(mods, BandRank.S), 1e-9);
            int all = 0;
            foreach (var m in BandModifiers.All) all |= (int)m;
            Assert.AreEqual(BandModifiers.MaxGoldenEggChance, BandModifiers.GoldenEggChance(all, BandRank.SSS), 1e-9);
        }

        [Test]
        public void GoldenEggIsAMemberSpeciesAndNeedsRoom()
        {
            var save = new SaveData { Day = 2 };
            var mole = new MonsterInstance { Id = 1, SpeciesId = "mole" };
            save.Ranch.Add(mole);
            int all = 0;
            foreach (var m in BandModifiers.All) all |= (int)m;
            var id = BandModifiers.RollGoldenEgg(save, new[] { mole }, all, BandRank.SSS, new FixedRandom(0.1));
            Assert.AreEqual("mole", id);
            Assert.AreEqual(1, save.Eggs.Count);
            Assert.IsTrue(save.Eggs[0].ParentVariant, "금빛이 잘 나오는 알");
            Assert.IsNull(BandModifiers.RollGoldenEgg(save, new[] { mole }, all, BandRank.SSS, new FixedRandom(0.9)), "확률 밖");
            // 목장이 가득 차면 주지 않는다
            for (int i = 2; i <= 20; i++) save.Ranch.Add(new MonsterInstance { Id = i, SpeciesId = "mouse" });
            Assert.IsNull(BandModifiers.RollGoldenEgg(save, new[] { mole }, all, BandRank.SSS, new FixedRandom(0.0)));
        }

        [Test]
        public void FastChartIsJudgedAtTheFasterTempo()
        {
            var notes = new List<BandChartNote> { new BandChartNote { Step = 6, Lane = 0 } };
            double step = 0.3 / BandModifiers.FastTempo;
            var ses = new BandPlaySession(notes, step);
            Assert.AreEqual(BandJudge.Perfect, ses.Press(0, 6 * step));
        }
    }
}
