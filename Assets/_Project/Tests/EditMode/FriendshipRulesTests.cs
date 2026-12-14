// 역할: 이웃 마음(♥) 규칙 테스트(의뢰를 마치면 의뢰인 마음 +1, 셋마다 선물, 최대치, 옛 저장, 미루의 드문 괴물 소문).
using BrambleSong.Logic;
using NUnit.Framework;

namespace BrambleSong.Tests
{
    public class FriendshipRulesTests
    {
        private static RequestData Deliver(int giver)
        {
            return new RequestData { Kind = RequestKind.DeliverMaterial, Giver = giver, Material = CraftMaterial.Wood, Amount = 1, RewardCoins = 5 };
        }

        [Test]
        public void FinishingRequestRaisesGiverHearts()
        {
            var s = new SaveData { Day = 2 };
            s.AddMaterial(CraftMaterial.Wood, 10);
            var r = Deliver(2);
            s.Requests.Add(r);
            Assert.IsTrue(RequestRules.Complete(s, r));
            Assert.AreEqual(1, FriendshipRules.Hearts(s, NeighborId.Daon));
            Assert.AreEqual(0, FriendshipRules.Hearts(s, NeighborId.Bori));
        }

        [Test]
        public void GiftEveryThreeHearts()
        {
            var s = new SaveData { Day = 2 };
            s.AddMaterial(CraftMaterial.Wood, 10);
            int coins0 = s.Coins;
            int tier = 0;
            FriendGift gift = default(FriendGift);
            for (int k = 0; k < 3; k++)
            {
                var r = Deliver(0);
                s.Requests.Add(r);
                Assert.IsTrue(RequestRules.Complete(s, r, out tier, out gift));
                if (k < 2) Assert.AreEqual(0, tier, "셋째 전에는 선물이 없다");
            }
            Assert.AreEqual(1, tier);
            Assert.AreEqual(CraftMaterial.Wood, gift.Material);
            // 나무 10 - 의뢰 3 + 선물 6
            Assert.AreEqual(13, s.MaterialCount(CraftMaterial.Wood));
            Assert.AreEqual(coins0 + 15 + gift.Coins, s.Coins);
        }

        [Test]
        public void HeartsStopAtMax()
        {
            var s = new SaveData();
            FriendGift g;
            int gifts = 0;
            for (int k = 0; k < 20; k++) if (FriendshipRules.AddHeart(s, NeighborId.Soso, out g) > 0) gifts++;
            Assert.AreEqual(FriendshipRules.MaxHearts, FriendshipRules.Hearts(s, NeighborId.Soso));
            Assert.AreEqual(3, gifts);
        }

        [Test]
        public void OldSaveWithoutHeartsWorks()
        {
            var s = new SaveData();
            s.NeighborHearts = null;
            Assert.IsTrue(SaveMigrator.Migrate(s));
            Assert.IsNotNull(s.NeighborHearts);
            Assert.AreEqual(0, FriendshipRules.Hearts(s, NeighborId.Miru));
            FriendGift g;
            Assert.AreEqual(0, FriendshipRules.AddHeart(s, (NeighborId)7, out g), "모르는 의뢰인 번호는 건너뛴다");
        }

        [Test]
        public void MiruTellsRareAfterFriendship()
        {
            var s = new SaveData { Day = 1 };
            // 순한 괴물을 모두 만난 상태: 친해지기 전에는 소문이 없다.
            foreach (var spec in MonsterCatalog.All.Values) if (!spec.IsRare) s.DexFor(spec.Id).Caught = true;
            bool anyRare = false;
            foreach (var spec in MonsterCatalog.All.Values) if (spec.IsRare && !spec.IsFierce && spec.Habitats.Length > 0) anyRare = true;
            Assert.IsNull(NeighborRules.UnmetSpecies(s));
            FriendGift g;
            for (int k = 0; k < FriendshipRules.MiruRareRumorHearts; k++) FriendshipRules.AddHeart(s, NeighborId.Miru, out g);
            if (anyRare)
            {
                var id = NeighborRules.UnmetSpecies(s);
                Assert.IsNotNull(id);
                Assert.IsTrue(MonsterCatalog.Get(id).IsRare);
            }
        }
    }
}
