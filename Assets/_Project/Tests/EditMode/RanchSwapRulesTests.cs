// 역할: 목장이 가득 찼을 때 새 라비와 겹치는 라비를 바꾸는 규칙(RanchSwapRules)을 확인한다.
// 왜: 목장이 ★1 겹치기로 차면 새 종을 길들여도 숲으로 돌아가 진행(솜털·비늘 재료)이 막혔다(가상 플레이테스트 12-21).
using BrambleSong.Logic;
using NUnit.Framework;

namespace BrambleSong.Tests
{
    public class RanchSwapRulesTests
    {
        private static MonsterInstance Add(SaveData s, string species, int level = 1, bool variant = false)
        {
            var m = new MonsterInstance { Id = s.NextMonsterId++, SpeciesId = species, Level = level, IsVariant = variant };
            s.Ranch.Add(m);
            return m;
        }

        private static MonsterSpec Spec(string id) { return MonsterCatalog.Get(id); }

        [Test]
        public void FullRanchOfDuplicatesOffersLowestDuplicate()
        {
            var s = new SaveData();
            var keep = Add(s, "mouse", 3);
            var low = Add(s, "mouse", 1);
            Add(s, "fox");
            var newSpec = Spec("fox");
            // 새 라비가 이미 있는 종(여우)이면 바꿔도 얻는 게 없다.
            Assert.AreEqual(-1, RanchSwapRules.Candidate(s, newSpec, false));
            // 새 종이면 겹치는 생쥐 중 레벨 낮은 쪽.
            var owl = Spec("owl") ?? Spec("bat");
            Assert.AreEqual(low.Id, RanchSwapRules.Candidate(s, owl, false));
            Assert.AreNotEqual(keep.Id, RanchSwapRules.Candidate(s, owl, false));
        }

        [Test]
        public void NeverOffersCompanionWorkerVariantOrUnique()
        {
            var s = new SaveData();
            var a = Add(s, "mouse");
            var b = Add(s, "mouse", 1, true);
            var c = Add(s, "squirrel");
            s.CompanionIds.Add(a.Id);
            var mouse2 = Spec("snail");
            // a는 동료, b는 루미, c는 한 마리뿐인 같은 등급(★1) 종: 보낼 라비가 없다.
            Assert.AreEqual(-1, RanchSwapRules.Candidate(s, mouse2, false));
            var bat = Spec("bat");
            var d = Add(s, "squirrel");
            s.RanchStations.Add(new RanchStation { WorkerId = d.Id });
            var e = Add(s, "squirrel");
            Assert.AreEqual(c.Id, RanchSwapRules.Candidate(s, bat, false), "일하는 d 말고 먼저 온 c");
        }

        [Test]
        public void FullOfUniqueLowGradesOffersLowerGradeForHigherGrade()
        {
            // 목장 1단계가 서로 다른 ★1·★2로 차면 ★3 솜털 라비를 못 넣어 목장2(솜털)가 막혔다(가상 플레이테스트 12-21).
            var s = new SaveData();
            var fox = Add(s, "fox");
            var mouse = Add(s, "mouse", 2);
            var snail = Add(s, "snail", 1);
            Add(s, "bat");
            var sheep = Spec("sheep");
            Assert.AreEqual(snail.Id, RanchSwapRules.Candidate(s, sheep, false), "★1 중 레벨 낮은 달팽이");
            Assert.IsFalse(RanchSwapRules.IsDuplicate(s, snail.Id));
            Assert.AreEqual(snail.Id, RanchSwapRules.Candidate(s, Spec("otter"), false), "★2 새 라비에는 ★1을 보낸다");
            // 같은 등급(★1) 새 라비에는 겹치지 않는 ★1을 보내자고 하지 않는다.
            Assert.AreEqual(-1, RanchSwapRules.Candidate(s, Spec("moth"), false));
            Assert.AreNotEqual(fox.Id, mouse.Id);
        }

        [Test]
        public void DoesNotSwapAwayHigherGradeForLowerGrade()
        {
            var s = new SaveData();
            Add(s, "fox");
            Add(s, "fox");
            // ★2 여우 두 마리를 ★1 새 종과 바꾸자고 하지 않는다.
            Assert.AreEqual(-1, RanchSwapRules.Candidate(s, Spec("mouse"), false));
        }

        [Test]
        public void VariantOfOwnedSpeciesStillOffered()
        {
            var s = new SaveData();
            Add(s, "mouse");
            var low = Add(s, "mouse");
            Assert.AreEqual(s.Ranch[0].Id, RanchSwapRules.Candidate(s, Spec("mouse"), true), "루미는 같은 종이어도 받을 만하다");
            Assert.AreNotEqual(-1, low.Id);
        }

        [Test]
        public void SwapPaysSellPriceAndKeepsCount()
        {
            var s = new SaveData();
            Add(s, "mouse");
            var low = Add(s, "mouse");
            int before = s.Ranch.Count, coins = s.Coins;
            var incoming = new MonsterInstance { Id = s.NextMonsterId++, SpeciesId = "bat", Level = 1 };
            int price = RanchSwapRules.Swap(s, low.Id, incoming);
            Assert.AreEqual(RanchRules.SellPrice(low, Spec("mouse")), price);
            Assert.AreEqual(coins + price, s.Coins);
            Assert.AreEqual(before, s.Ranch.Count);
            Assert.IsNull(s.FindMonster(low.Id));
            Assert.IsNotNull(s.FindMonster(incoming.Id));
            Assert.AreEqual(-1, RanchSwapRules.Swap(s, 9999, incoming));
        }
    }
}
