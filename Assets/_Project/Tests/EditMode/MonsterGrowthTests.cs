// 역할: 라비가 자란 것을 보여 주는 규칙 테스트(경험치 막대 중간값, 오른 능력치 기록, 저녁 연주가 자란 라비를 알려 줌, 먹이 글이 규칙과 맞음).
using System.Collections.Generic;
using System.IO;
using BrambleSong.Logic;
using NUnit.Framework;

namespace BrambleSong.Tests
{
    public class MonsterGrowthTests
    {
        [Test]
        public void BarFillsFromOldToNewAndRestartsOnLevelUp()
        {
            var m = new MonsterInstance { SpeciesId = "fox", Level = 1, Exp = 16, Hp = 10, Attack = 3, Speed = 5 };
            var g = MonsterGrowth.Give(m, 8, new FixedRandom(0.1));
            int level;
            double exp;
            g.At(0, out level, out exp);
            Assert.AreEqual(1, level);
            Assert.AreEqual(16, exp, 1e-9);
            g.At(0.25, out level, out exp);
            Assert.AreEqual(1, level);
            Assert.AreEqual(18, exp, 1e-9);
            g.At(1, out level, out exp);
            Assert.AreEqual(m.Level, level, "다 차면 실제 레벨과 같다");
            Assert.AreEqual(m.Exp, exp, 1e-9, "다 차면 실제 경험치와 같다");
        }

        [Test]
        public void RecordsWhatImproved()
        {
            var m = new MonsterInstance { SpeciesId = "fox", Level = 1, Exp = 16, Hp = 10, Attack = 3, Speed = 5 };
            var g = MonsterGrowth.Give(m, 8, new FixedRandom(0.1));
            Assert.AreEqual(1, g.LevelUps);
            Assert.AreEqual(2, g.HpUp);
            Assert.AreEqual(1, g.AttackUp);
            Assert.AreEqual(0, g.SpeedUp);
        }

        [Test]
        public void SerenadeReportsOnlyListeners()
        {
            var s = new SaveData { Day = 4 };
            s.Ranch.Add(new MonsterInstance { Id = 1, SpeciesId = "bat", Hp = 8, Attack = 1, Speed = 4 });  // 피리
            s.Ranch.Add(new MonsterInstance { Id = 2, SpeciesId = "bear", Hp = 8, Attack = 1, Speed = 4 }); // 북
            var grown = new List<MonsterGrowth>();
            int listeners, ups;
            SerenadeRules.Play(s, Instrument.Flute, new FixedRandom(0.5), out listeners, out ups, grown);
            Assert.AreEqual(1, grown.Count);
            Assert.AreEqual(1, grown[0].Monster.Id);
            Assert.AreEqual(SerenadeRules.ListenExp, grown[0].Gained);
        }

        // 먹이는 경험치도 능력치도 안 올리는데 도움말이 "하루 한 번 주면 라비가 자라고"라고 말하던 버그(12-26).
        [Test]
        public void HelpDoesNotSayFeedingMakesLabiGrow()
        {
            Assert.IsFalse(RanchRules.FeedRaisesStats, "먹이가 다시 능력치를 올리면 도움말도 같이 바꾼다");
            var m = new MonsterInstance { SpeciesId = "fox" };
            int coins = 10;
            RanchRules.Feed(m, Food.Meat, 1, ref coins);
            Assert.AreEqual(0, m.Exp);
            var table = LocalizationTable.Parse(File.ReadAllText(StringsFileTests.FindStringsFile()));
            StringAssert.DoesNotContain("자라", table.Get("tutorial.once.b_ranch", Language.Korean));
            StringAssert.DoesNotContain("grow", table.Get("tutorial.once.b_ranch", Language.English));
        }
    }
}
