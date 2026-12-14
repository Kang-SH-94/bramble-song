// 역할: 목장 아침 선물 규칙 테스트(먹은 괴물만, 기분 좋으면 반드시, 상한, 고향 재료, 사나운 괴물은 송곳니).
using BrambleSong.Logic;
using NUnit.Framework;

namespace BrambleSong.Tests
{
    public class RanchGiftTests
    {
        private static MonsterInstance Monster(int id, string species, int fedDay)
        {
            return new MonsterInstance { Id = id, SpeciesId = species, Hp = 8, Attack = 1, Speed = 4, LastFedDay = fedDay };
        }

        [Test]
        public void OnlyFedMonstersBringGifts()
        {
            var s = new SaveData { Day = 3 };
            s.SetLevel(BuildingId.Ranch, 1); // 건초 구역: 솜털쥐 기분 좋음 → 반드시 가져온다
            s.Ranch.Add(Monster(1, "mouse", 3));
            s.Ranch.Add(Monster(2, "mouse", 2)); // 어제 먹음: 오늘 선물 없음
            var gifts = new int[(int)CraftMaterial.Fang + 1];
            Assert.AreEqual(1, RanchGiftRules.Collect(s, new FixedRandom(0.9), gifts));
            int total = 0;
            foreach (var g in gifts) total += g;
            Assert.AreEqual(1, total);
        }

        [Test]
        public void UnhappyNeedsLuck()
        {
            var s = new SaveData { Day = 3 };
            s.SetLevel(BuildingId.Ranch, 1);
            s.Ranch.Add(Monster(1, "bat", 3)); // 바위 구역(3레벨)이 없어 기분 보통
            Assert.AreEqual(0, RanchGiftRules.Collect(s, new FixedRandom(0.9), null), "확률 50%를 넘는 값이면 못 가져온다");
            Assert.AreEqual(1, RanchGiftRules.Collect(s, new FixedRandom(0.1), null));
        }

        [Test]
        public void GiftsAreCapped()
        {
            var s = new SaveData { Day = 5 };
            s.SetLevel(BuildingId.Ranch, 2);
            for (int i = 0; i < 9; i++) s.Ranch.Add(Monster(i + 1, "mouse", 5));
            Assert.AreEqual(RanchGiftRules.MaxGiftsPerMorning, RanchGiftRules.Collect(s, new FixedRandom(0.3), null));
        }

        [Test]
        public void GiftComesFromHome()
        {
            // 동굴박쥐의 고향은 동굴: 돌이나 이끼. 사나운 멧돼지는 송곳니.
            for (int i = 0; i < 10; i++)
            {
                var g = RanchGiftRules.GiftOf(MonsterCatalog.Get("bat"), new FixedRandom(i / 10.0, (9 - i) / 10.0));
                Assert.IsTrue(g == CraftMaterial.Stone || g == CraftMaterial.Moss, g.ToString());
            }
            Assert.AreEqual(CraftMaterial.Fang, RanchGiftRules.GiftOf(MonsterCatalog.Get("boar"), new FixedRandom(0.5)));
        }

        [Test]
        public void EndDayReportsGifts()
        {
            var s = new SaveData { Day = 2 };
            s.SetLevel(BuildingId.Ranch, 1);
            s.Ranch.Add(Monster(1, "mouse", 2));
            var report = DayFlow.EndDay(s, new FixedRandom(0.2));
            int total = 0;
            foreach (var g in report.Gifts) total += g;
            Assert.AreEqual(1, total);
            Assert.AreEqual(3, s.Day);
        }
    }
}
