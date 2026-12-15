// 역할: 목장 저녁 연주 규칙 테스트(하루 한 번, 가진 악기만, 좋아하는 괴물만 듣고 자람, 기분 좋음이 수입·선물·의뢰에 이어짐).
using BrambleSong.Logic;
using NUnit.Framework;

namespace BrambleSong.Tests
{
    public class SerenadeRulesTests
    {
        private static MonsterInstance Monster(int id, string species, int fedDay = 0)
        {
            return new MonsterInstance { Id = id, SpeciesId = species, Hp = 8, Attack = 1, Speed = 4, LastFedDay = fedDay };
        }

        private static SaveData Ranch()
        {
            var s = new SaveData { Day = 4 };
            s.SetLevel(BuildingId.Ranch, 1); // 건초·꽃 구역: 곰(꽃)만 기분 좋음, 박쥐(바위)·여우(그늘)는 보통
            s.Ranch.Add(Monster(1, "bat"));   // 피리
            s.Ranch.Add(Monster(2, "bear"));  // 북
            s.Ranch.Add(Monster(3, "fox"));   // 피리
            return s;
        }

        [Test]
        public void OnlyFansListenAndGrow()
        {
            var s = Ranch();
            Assert.AreEqual(2, SerenadeRules.ListenerCount(s, Instrument.Flute));
            int listeners, ups;
            Assert.AreEqual(SerenadeResult.Played, SerenadeRules.Play(s, Instrument.Flute, new FixedRandom(0.5), out listeners, out ups));
            Assert.AreEqual(2, listeners);
            Assert.AreEqual(SerenadeRules.ListenExp, s.FindMonster(1).Exp);
            Assert.AreEqual(0, s.FindMonster(2).Exp, "북을 좋아하는 곰은 피리 연주를 듣지 않는다");
            Assert.IsTrue(SerenadeRules.Heard(s, MonsterCatalog.Get("bat")));
            Assert.IsFalse(SerenadeRules.Heard(s, MonsterCatalog.Get("bear")));
        }

        [Test]
        public void OncePerDay()
        {
            var s = Ranch();
            int l, u;
            SerenadeRules.Play(s, Instrument.Flute, new FixedRandom(0.5), out l, out u);
            Assert.AreEqual(SerenadeResult.AlreadyPlayed, SerenadeRules.Play(s, Instrument.Flute, new FixedRandom(0.5), out l, out u));
            Assert.AreEqual(SerenadeRules.ListenExp, s.FindMonster(1).Exp, "두 번째 연주로 경험치가 또 오르지 않는다");
            s.Day++;
            Assert.IsFalse(SerenadeRules.PlayedToday(s));
            Assert.IsFalse(SerenadeRules.Heard(s, MonsterCatalog.Get("bat")), "다음 날에는 기분 좋음이 사라진다");
        }

        [Test]
        public void NeedsOwnedInstrumentAndMonsters()
        {
            var s = Ranch();
            int l, u;
            Assert.AreEqual(SerenadeResult.NoInstrument, SerenadeRules.Play(s, Instrument.Drum, new FixedRandom(0.5), out l, out u));
            Assert.IsFalse(SerenadeRules.PlayedToday(s));
            var empty = new SaveData { Day = 2 };
            Assert.AreEqual(SerenadeResult.NoMonsters, SerenadeRules.Check(empty, Instrument.Flute));
        }

        [Test]
        public void NewSaveHasNotPlayed()
        {
            // 새 저장(0일째 포함)이나 옛 저장(칸이 0)에서 "오늘 이미 연주함"으로 잘못 읽지 않는다.
            Assert.IsFalse(SerenadeRules.PlayedToday(new SaveData { Day = 0 }));
            Assert.IsFalse(SerenadeRules.PlayedToday(new SaveData { Day = 1 }));
        }

        [Test]
        public void HeardMonstersEarnMoreAndGift()
        {
            var s = Ranch();
            s.FindMonster(1).LastFedDay = s.Day; // 박쥐만 먹음
            int before = DayFlow.TotalIncome(s);
            Assert.AreEqual(0, RanchGiftRules.Collect(s, new FixedRandom(0.9), null), "기분 보통이면 운이 없을 때 선물이 없다");
            Assert.AreEqual(1, RequestRules.HappyCount(s), "곰만 기분 좋음");
            int l, u;
            SerenadeRules.Play(s, Instrument.Flute, new FixedRandom(0.5), out l, out u);
            Assert.Greater(DayFlow.TotalIncome(s), before, "연주를 들은 괴물은 25% 더 번다");
            Assert.AreEqual(1, RanchGiftRules.Collect(s, new FixedRandom(0.9), null), "연주를 들은 먹은 괴물은 반드시 선물을 가져온다");
            Assert.AreEqual(3, RequestRules.HappyCount(s), "피리를 들은 박쥐·여우도 의뢰의 기분 좋은 괴물 수에 센다");
        }
    }
}
