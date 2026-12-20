// 역할: 목장 합주(RanchJamRules) 테스트. 하루 한 번, 궁합 힌트 고르기·남기기를 본다.
using System.Collections.Generic;
using BrambleSong.Logic;
using NUnit.Framework;

namespace BrambleSong.Tests
{
    public class RanchJamTests
    {
        private static MonsterInstance M(int id, string species)
        {
            return new MonsterInstance { Id = id, SpeciesId = species, Hp = 8, Attack = 1, Speed = 4 };
        }

        private sealed class Fixed : IRandom
        {
            private readonly double v;
            public Fixed(double v) { this.v = v; }
            public double NextDouble() { return v; }
        }

        [Test]
        public void RollsOncePerDay()
        {
            var save = new SaveData { Day = 3 };
            Assert.IsTrue(RanchJamRules.Roll(save, 3, new Fixed(0.0)), "확률 안이면 합주가 열린다");
            Assert.IsFalse(RanchJamRules.Roll(save, 3, new Fixed(0.0)), "같은 날 두 번 열리지 않는다");
            save.Day = 4;
            Assert.IsFalse(RanchJamRules.Roll(save, 3, new Fixed(0.99)), "확률 밖이면 안 열린다");
            Assert.IsTrue(RanchJamRules.RolledToday(save), "안 열려도 오늘은 다시 정하지 않는다(들락날락 다시 굴리기 막기)");
        }

        [Test]
        public void NeedsTwoLabi()
        {
            var save = new SaveData();
            Assert.IsFalse(RanchJamRules.Roll(save, 1, new Fixed(0.0)));
            Assert.IsFalse(RanchJamRules.RolledToday(save), "라비가 모자랄 때는 오늘 몫을 쓰지 않는다");
            var plan = new RanchJamPlan();
            Assert.IsFalse(RanchJamRules.Plan(save, new List<MonsterInstance> { M(1, "mole") }, new SeededRandom(1), plan));
        }

        [Test]
        public void PrefersUnfoundCombos()
        {
            // 두더지(리듬)+곰(베이스) = 그루브. 다른 라비는 주선율 하나씩이라 그루브만이 이룰 수 있는 궁합 대부분이다.
            var pen = new List<MonsterInstance> { M(1, "mole"), M(2, "bear"), M(3, "deer"), M(4, "butterfly"), M(5, "mouse"), M(6, "snail") };
            var save = new SaveData();
            var plan = new RanchJamPlan();
            Assert.IsTrue(RanchJamRules.Plan(save, pen, new SeededRandom(7), plan));
            Assert.That(plan.Members.Count, Is.InRange(RanchJamRules.MinMembers, RanchJamRules.MaxMembers));
            Assert.IsNotEmpty(plan.Combos, "궁합을 이룰 수 있으면 궁합 있는 편성을 고른다");
            var check = new List<BandCombo>();
            BandRules.Combos(plan.Members, plan.Song, check);
            CollectionAssert.AreEquivalent(check, plan.Combos, "계획의 궁합은 공연 궁합 규칙 그대로다");
        }

        [Test]
        public void UnfoundSpecialPairPlaysItsThemeAndLeavesClue()
        {
            // 늑대+곰이 목장에 있으면 특별 궁합(동굴 지킴이)을 먼저 들려주고, 곡은 그 테마곡 조각이다.
            var pen = new List<MonsterInstance> { M(1, "wolf"), M(2, "bear"), M(3, "mouse"), M(4, "snail"), M(5, "butterfly") };
            var save = new SaveData();
            var plan = new RanchJamPlan();
            Assert.IsTrue(RanchJamRules.Plan(save, pen, new SeededRandom(3), plan));
            Assert.AreEqual(1, plan.Specials.Count);
            Assert.AreEqual(BandSongId.CaveOath, plan.Song, "못 이룬 특별 궁합이면 잠긴 테마곡 조각이 단서");

            var heard = new List<BandSpecialCombo>();
            RanchJamRules.RememberSpecialHints(save, plan, heard);
            Assert.AreEqual(1, heard.Count);
            var hint = RanchJamRules.SpecialHintFor(save, heard[0]);
            Assert.IsNotNull(hint);
            CollectionAssert.AreEquivalent(new[] { "wolf", "bear" }, hint.Species, "단서에는 열쇠 라비만 적는다");
            foreach (BandCombo c in System.Enum.GetValues(typeof(BandCombo)))
                Assert.IsNull(RanchJamRules.HintFor(save, c), "특별 궁합 단서가 기본 궁합 힌트로 읽히지 않는다");
            RanchJamRules.RememberSpecialHints(save, plan, heard);
            Assert.AreEqual(0, heard.Count, "두 번째는 새 단서가 아니다");

            // 공연으로 이룬 뒤에는 특별 궁합을 먼저 고르지 않는다(이미 연 곡).
            save.FoundSpecialCombos.Add(plan.Specials[0].Id);
            var again = new RanchJamPlan();
            RanchJamRules.Plan(save, pen, new SeededRandom(3), again);
            Assert.IsTrue(BandSongBook.IsUnlocked(save, again.Song), "이룬 뒤에는 열린 곡 중에서 고른다");
        }

        [Test]
        public void SameSeedSamePlan()
        {
            var pen = new List<MonsterInstance> { M(1, "mole"), M(2, "bear"), M(3, "deer"), M(4, "butterfly"), M(5, "fox") };
            var a = new RanchJamPlan();
            var b = new RanchJamPlan();
            RanchJamRules.Plan(new SaveData(), pen, new SeededRandom(42), a);
            RanchJamRules.Plan(new SaveData(), pen, new SeededRandom(42), b);
            Assert.AreEqual(a.Song, b.Song);
            Assert.AreEqual(a.Members.Count, b.Members.Count);
            for (int i = 0; i < a.Members.Count; i++) Assert.AreEqual(a.Members[i].Id, b.Members[i].Id);
        }

        [Test]
        public void RemembersOnlyUnfoundCombosAsHints()
        {
            var save = new SaveData();
            save.FoundCombos.Add((int)BandCombo.SongMatch);
            var plan = new RanchJamPlan { Song = BandSongId.Village };
            plan.Members.Add(M(1, "mole"));
            plan.Members.Add(M(2, "bear"));
            plan.Combos.Add(BandCombo.Groove);
            plan.Combos.Add(BandCombo.SongMatch);
            var heard = new List<BandCombo>();
            RanchJamRules.RememberHints(save, plan, heard);
            CollectionAssert.AreEqual(new[] { BandCombo.Groove }, heard, "이미 찾은 궁합은 힌트로 남기지 않는다");
            var hint = RanchJamRules.HintFor(save, BandCombo.Groove);
            Assert.IsNotNull(hint);
            CollectionAssert.AreEqual(new[] { "mole", "bear" }, hint.Species);
            Assert.IsNull(RanchJamRules.HintFor(save, BandCombo.SongMatch));

            RanchJamRules.RememberHints(save, plan, heard);
            Assert.IsEmpty(heard, "두 번째로 들으면 새 힌트가 아니다");
            Assert.AreEqual(1, save.JamHints.Count, "같은 궁합 힌트는 하나만 둔다");
        }
    
        [Test]
        public void JamStartsOnlyWhenItsSpotIsOnScreen()
        {
            // 버그 재현: 울타리 옆이지만 합주 자리가 화면 오른쪽 밖(1.3)이면 노래만 들렸다.
            Assert.IsFalse(RanchJamRules.InView(1.3f, 0.5f, RanchJamRules.StartViewMargin));
            Assert.IsFalse(RanchJamRules.InView(0.95f, 0.5f, RanchJamRules.StartViewMargin));
            Assert.IsTrue(RanchJamRules.InView(0.6f, 0.4f, RanchJamRules.StartViewMargin));
        }

        [Test]
        public void JamStopsWhenItsSpotLeavesTheScreen()
        {
            // 가장자리 근처는 계속 울리고(켜졌다 꺼짐 방지), 확실히 나가면 멈춘다.
            Assert.IsTrue(RanchJamRules.InView(1.05f, 0.5f, RanchJamRules.StopViewMargin));
            Assert.IsFalse(RanchJamRules.InView(1.3f, 0.5f, RanchJamRules.StopViewMargin));
            Assert.Less(RanchJamRules.StopViewMargin, RanchJamRules.StartViewMargin);
        }
}
}
