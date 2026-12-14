// 역할: 마을 의뢰 게시판 규칙 테스트(아침에 붙이기, 같은 씨앗 같은 의뢰, 다 했는지 판정, 보상, 내려놓기).
using BrambleSong.Logic;
using NUnit.Framework;

namespace BrambleSong.Tests
{
    public class RequestRulesTests
    {
        private static MonsterInstance Monster(int id, string species)
        {
            return new MonsterInstance { Id = id, SpeciesId = species, Hp = 8, Attack = 1, Speed = 4 };
        }

        [Test]
        public void RefillPostsThreeOncePerDay()
        {
            var s = new SaveData { Day = 2 };
            Assert.IsTrue(RequestRules.Refill(s));
            Assert.AreEqual(RequestRules.MaxOpen, s.Requests.Count);
            Assert.IsFalse(RequestRules.Refill(s), "같은 날 두 번 붙이지 않는다");
            Assert.AreEqual(RequestRules.MaxOpen, s.Requests.Count);
        }

        [Test]
        public void SameDayGivesSameRequests()
        {
            // 버그 재현용: 같은 날짜·같은 저장이면 같은 의뢰가 붙는다.
            var a = new SaveData { Day = 5 };
            var b = new SaveData { Day = 5 };
            RequestRules.Refill(a);
            RequestRules.Refill(b);
            Assert.AreEqual(a.Requests.Count, b.Requests.Count);
            for (int i = 0; i < a.Requests.Count; i++)
            {
                Assert.AreEqual(a.Requests[i].Kind, b.Requests[i].Kind);
                Assert.AreEqual(a.Requests[i].Amount, b.Requests[i].Amount);
                Assert.AreEqual(a.Requests[i].SpeciesId, b.Requests[i].SpeciesId);
            }
        }

        [Test]
        public void EmptySlotRefillsNextMorningOnly()
        {
            var s = new SaveData { Day = 1 };
            RequestRules.Refill(s);
            RequestRules.Drop(s, s.Requests[0]);
            RequestRules.Refill(s);
            Assert.AreEqual(RequestRules.MaxOpen - 1, s.Requests.Count, "내려놓은 자리는 오늘은 비어 있다");
            s.Day = 2;
            RequestRules.Refill(s);
            Assert.AreEqual(RequestRules.MaxOpen, s.Requests.Count);
        }

        [Test]
        public void DeliverTakesMaterialsAndPays()
        {
            var s = new SaveData { Coins = 0 };
            var r = new RequestData { Kind = RequestKind.DeliverMaterial, Material = CraftMaterial.Stone, Amount = 3, RewardCoins = 19, RewardMaterial = CraftMaterial.Wood, RewardMaterialAmount = 2 };
            s.Requests.Add(r);
            s.AddMaterial(CraftMaterial.Stone, 2);
            Assert.IsFalse(RequestRules.Complete(s, r), "모자라면 끝낼 수 없다");
            Assert.AreEqual(2, RequestRules.Progress(s, r));
            s.AddMaterial(CraftMaterial.Stone, 2);
            Assert.IsTrue(RequestRules.Complete(s, r));
            Assert.AreEqual(1, s.MaterialCount(CraftMaterial.Stone));
            Assert.AreEqual(2, s.MaterialCount(CraftMaterial.Wood));
            Assert.AreEqual(19, s.Coins);
            Assert.AreEqual(0, s.Requests.Count);
            Assert.AreEqual(1, s.RequestsDone);
            Assert.IsFalse(RequestRules.Complete(s, r), "같은 의뢰로 두 번 받지 않는다");
        }

        [Test]
        public void ShowMonsterKeepsMonster()
        {
            var s = new SaveData();
            var r = new RequestData { Kind = RequestKind.ShowMonster, SpeciesId = "fox", Amount = 1, RewardCoins = 35 };
            s.Requests.Add(r);
            Assert.IsFalse(RequestRules.CanComplete(s, r));
            s.Ranch.Add(Monster(1, "fox"));
            Assert.IsTrue(RequestRules.Complete(s, r));
            Assert.AreEqual(1, s.Ranch.Count, "보여 주기만 하고 괴물은 목장에 남는다");
        }

        [Test]
        public void FeedCountsOnlyToday()
        {
            var s = new SaveData { Day = 4 };
            var r = new RequestData { Kind = RequestKind.FeedMonsters, Amount = 2 };
            s.Requests.Add(r);
            var a = Monster(1, "mouse");
            var b = Monster(2, "fox");
            a.LastFedDay = 4;
            b.LastFedDay = 3;
            s.Ranch.Add(a);
            s.Ranch.Add(b);
            Assert.AreEqual(1, RequestRules.Progress(s, r));
            b.LastFedDay = 4;
            Assert.IsTrue(RequestRules.CanComplete(s, r));
        }

        [Test]
        public void HappyUsesRanchAreas()
        {
            var s = new SaveData();
            s.Ranch.Add(Monster(1, "mouse")); // 건초를 좋아한다 (목장 1레벨에 열린다)
            s.Ranch.Add(Monster(2, "bat"));   // 바위를 좋아한다 (목장 3레벨)
            s.SetLevel(BuildingId.Ranch, 1);
            Assert.AreEqual(1, RequestRules.HappyCount(s));
            s.SetLevel(BuildingId.Ranch, 3);
            Assert.AreEqual(2, RequestRules.HappyCount(s));
        }

        [Test]
        public void ShowMonsterNeverAsksForFierceOrOwned()
        {
            // 여러 날 뽑아 봐도 사나운 괴물이나 이미 가진 괴물은 부탁하지 않고, 첫 사흘은 피리로 달랠 괴물만.
            for (int day = 1; day <= 40; day++)
            {
                var s = new SaveData { Day = day };
                s.Ranch.Add(Monster(1, "mouse"));
                RequestRules.Refill(s);
                foreach (var r in s.Requests)
                {
                    Assert.AreNotEqual(RequestKind.FeedMonsters, r.Kind, "괴물이 한 마리면 먹이 의뢰는 없다");
                    if (r.Kind == RequestKind.DeliverMaterial) Assert.AreNotEqual(CraftMaterial.Fang, r.Material);
                    if (r.Kind != RequestKind.ShowMonster) continue;
                    var spec = MonsterCatalog.Get(r.SpeciesId);
                    Assert.IsFalse(spec.IsFierce, r.SpeciesId);
                    Assert.IsFalse(spec.IsRare, r.SpeciesId);
                    Assert.AreNotEqual("mouse", r.SpeciesId);
                    if (day <= 3) Assert.AreEqual(Instrument.Flute, spec.LikedInstrument, r.SpeciesId);
                }
            }
        }

        [Test]
        public void OldSaveGetsEmptyBoard()
        {
            var s = new SaveData { Version = 2, Requests = null };
            Assert.IsTrue(SaveMigrator.Migrate(s));
            Assert.IsNotNull(s.Requests);
            Assert.AreEqual(0, s.Requests.Count);
        }
    }
}
