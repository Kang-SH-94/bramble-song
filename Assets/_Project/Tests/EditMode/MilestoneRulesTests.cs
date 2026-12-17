// 역할: 수집 기록 규칙 테스트(종 수 세기, 사나운 괴물 따로, 한 번만 받기, 옛 저장).
using BrambleSong.Logic;
using NUnit.Framework;

namespace BrambleSong.Tests
{
    public class MilestoneRulesTests
    {
        private static void Befriend(SaveData s, string id)
        {
            s.DexFor(id).Caught = true;
        }

        [Test]
        public void SpeciesCountIgnoresFierceAndUncaught()
        {
            var s = new SaveData();
            Befriend(s, "mouse");
            Befriend(s, "fox");
            Befriend(s, "boar"); // 사나운 괴물은 "종 수"에 안 들어가고 따로 센다
            s.DexFor("bird"); // 본 적만 있음
            var d = MilestoneRules.Get(MilestoneId.Species3);
            Assert.AreEqual(2, MilestoneRules.Progress(s, d));
            Assert.IsFalse(MilestoneRules.CanClaim(s, d));
            Assert.IsTrue(MilestoneRules.CanClaim(s, MilestoneRules.Get(MilestoneId.FirstFierce)));
            Befriend(s, "bird");
            Assert.IsTrue(MilestoneRules.CanClaim(s, d));
        }

        [Test]
        public void ClaimOnce()
        {
            var s = new SaveData { Coins = 0 };
            Befriend(s, "mouse"); Befriend(s, "fox"); Befriend(s, "bird");
            Assert.IsTrue(MilestoneRules.Claim(s, MilestoneId.Species3));
            Assert.AreEqual(15, s.Coins);
            Assert.AreEqual(1, s.Threads);
            Assert.AreEqual(0, s.MaterialCount(CraftMaterial.Stone), "수집 기록은 재료를 주지 않는다");
            Assert.IsFalse(MilestoneRules.Claim(s, MilestoneId.Species3), "두 번 받지 않는다");
            Assert.AreEqual(15, s.Coins);
            Assert.AreEqual(1, s.Threads);
            Assert.AreEqual(0, MilestoneRules.ClaimableCount(s));
        }

        [Test]
        public void AllSpeciesTargetFollowsCatalog()
        {
            int gentle = 0;
            foreach (var spec in MonsterCatalog.All.Values) if (!spec.IsFierce) gentle++;
            Assert.AreEqual(gentle, MilestoneRules.TargetOf(MilestoneRules.Get(MilestoneId.SpeciesAll)));
            Assert.Greater(gentle, 7, "모든 종 기록이 7종 기록보다 뒤에 와야 한다");
        }

        [Test]
        public void RequestsAndVariant()
        {
            var s = new SaveData { RequestsDone = 5 };
            Assert.IsTrue(MilestoneRules.CanClaim(s, MilestoneRules.Get(MilestoneId.Requests5)));
            Assert.IsFalse(MilestoneRules.CanClaim(s, MilestoneRules.Get(MilestoneId.Requests15)));
            Assert.IsFalse(MilestoneRules.CanClaim(s, MilestoneRules.Get(MilestoneId.FirstVariant)));
            s.Ranch.Add(new MonsterInstance { Id = 1, SpeciesId = "mouse", IsVariant = true });
            Assert.IsTrue(MilestoneRules.CanClaim(s, MilestoneRules.Get(MilestoneId.FirstVariant)));
        }

        [Test]
        public void EveryIdHasOneDefinition()
        {
            foreach (MilestoneId id in System.Enum.GetValues(typeof(MilestoneId)))
            {
                int n = 0;
                foreach (var d in MilestoneRules.All) if (d.Id == id) n++;
                Assert.AreEqual(1, n, id.ToString());
            }
        }

        [Test]
        public void OldSaveGetsEmptyClaims()
        {
            var s = new SaveData { ClaimedMilestones = null };
            Assert.IsTrue(SaveMigrator.Migrate(s));
            Assert.IsNotNull(s.ClaimedMilestones);
        }
    
        [Test]
        public void MusicAndNeighborMilestones()
        {
            var s = new SaveData { Day = 3 };
            s.Ranch.Add(new MonsterInstance { Id = 1, SpeciesId = "mouse" });
            Assert.IsFalse(MilestoneRules.CanClaim(s, MilestoneRules.Get(MilestoneId.AllInstruments)));
            s.OwnedInstruments.Add(Instrument.Drum);
            s.OwnedInstruments.Add(Instrument.Harp);
            Assert.IsTrue(MilestoneRules.CanClaim(s, MilestoneRules.Get(MilestoneId.AllInstruments)));

            // 저녁 연주는 하루 한 번씩 센다.
            int l, u;
            for (int d = 0; d < 10; d++)
            {
                SerenadeRules.Play(s, Instrument.Flute, new FixedRandom(0.5), out l, out u);
                SerenadeRules.Play(s, Instrument.Flute, new FixedRandom(0.5), out l, out u); // 같은 날 두 번째는 안 센다
                s.Day++;
            }
            Assert.AreEqual(10, s.SerenadesDone);
            Assert.IsTrue(MilestoneRules.CanClaim(s, MilestoneRules.Get(MilestoneId.Serenades10)));

            FriendGift g;
            for (int k = 0; k < 9; k++) FriendshipRules.AddHeart(s, NeighborId.Bori, out g);
            Assert.IsTrue(MilestoneRules.CanClaim(s, MilestoneRules.Get(MilestoneId.BestFriend)));
            Assert.IsFalse(MilestoneRules.CanClaim(s, MilestoneRules.Get(MilestoneId.FriendsAll)));
            for (int n = 1; n < NeighborRules.Count; n++)
                for (int k = 0; k < 3; k++) FriendshipRules.AddHeart(s, (NeighborId)n, out g);
            Assert.IsTrue(MilestoneRules.CanClaim(s, MilestoneRules.Get(MilestoneId.FriendsAll)));
        }
    

        // 사용자 지적: 보상이 너무 크고, 아직 안 간 지역에서만 나는 재료(이끼·송곳니)도 받을 수 있었다.
        [Test]
        public void RewardsAreSmallAndGiveNoMaterials()
        {
            int threads = 0;
            foreach (var d in MilestoneRules.All)
            {
                Assert.AreEqual(0, d.RewardAmount, d.Id + ": 재료를 주면 지역 순서를 건너뛴다");
                // 재화 개편: 긴 종 수 기록(50·75·100종)은 늦게 이루므로 멜이 크다. 그래도 200을 넘지 않는다.
                Assert.LessOrEqual(d.RewardCoins, 200, d.Id + ": 멜이 너무 크다");
                Assert.Greater(d.RewardThreads, 0, d.Id + ": 실타래를 준다");
                threads += d.RewardThreads;
            }
            Assert.AreEqual(36, threads);
        }

        [Test]
        public void SpeciesMilestonesCountBefriendedSpecies()
        {
            // 종 수 기록은 모두 같은 진행(친해진 순한 종 수)을 쓰고, 목표가 클수록 보상도 크다.
            var s = new SaveData();
            int lastTarget = 0, lastCoins = 0;
            foreach (var id in new[] { MilestoneId.Species3, MilestoneId.Species5, MilestoneId.Species7, MilestoneId.Species10, MilestoneId.Species20, MilestoneId.Species30, MilestoneId.Species50, MilestoneId.Species75, MilestoneId.Species100 })
            {
                var d = MilestoneRules.Get(id);
                Assert.AreEqual(MilestoneRules.Progress(s, MilestoneRules.Get(MilestoneId.Species3)), MilestoneRules.Progress(s, d), id.ToString());
                Assert.Greater(d.Target, lastTarget, id.ToString());
                // 10종부터는 100종 기준 새 표(재화 개편)라 그 안에서만 커지는지 본다.
                if (d.Target > 10) Assert.GreaterOrEqual(d.RewardCoins, lastCoins, id.ToString());
                lastTarget = d.Target;
                lastCoins = d.RewardCoins;
            }
            Assert.AreEqual(12, (int)MilestoneId.Species10);
            Assert.AreEqual(17, (int)MilestoneId.Species100);
        }
    }
}
