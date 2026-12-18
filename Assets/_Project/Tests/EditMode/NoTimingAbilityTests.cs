// 역할: 동료 능력·건물이 박자 판정 폭을 바꾸지 않는지 지키는 테스트.
// 사용자 결정(12-19): 판정 관련 능력은 넣지 않는다. 예전엔 바람참새·반딧불사슴·수정비늘천산갑(Slow)과 공방 3레벨이 판정을 넓혔다.
using BrambleSong.Logic;
using NUnit.Framework;

namespace BrambleSong.Tests
{
    public class NoTimingAbilityTests
    {
        [Test]
        public void NoSpeciesWidensTimingWindow()
        {
            foreach (var s in MonsterCatalog.All.Values)
                Assert.AreNotEqual(CompanionAbility.Slow, s.Ability, s.Id + "가 판정을 넓히는 능력을 가졌어요");
        }

        [Test]
        public void ReplacedAbilitiesMatchChosenEffects()
        {
            Assert.AreEqual(CompanionAbility.Reach, MonsterCatalog.Get("bird").Ability);
            Assert.AreEqual(CompanionAbility.Glow, MonsterCatalog.Get("deer").Ability);
            Assert.AreEqual(CompanionAbility.Shield, MonsterCatalog.Get("crystalpangolin").Ability);
        }

        [Test]
        public void WindsparrowMakesMelodiesReachFarther()
        {
            Assert.AreEqual(HabitatPhraseBook.HearRange, AbilityRules.HearRange(HabitatPhraseBook.HearRange, false), 1e-9);
            Assert.Greater(AbilityRules.HearRange(HabitatPhraseBook.HearRange, true), HabitatPhraseBook.HearRange);
            // 동료가 따라 불러 넓어진 거리에도 더해진다.
            Assert.Greater(AbilityRules.HearRange(CompanionMusicRules.EchoHearRange, true), CompanionMusicRules.EchoHearRange);
            // 더 멀리 닿으면 악기 꺼내기 안내도 그만큼 먼 덤불에 뜬다.
            double far = HabitatPhraseBook.HearRange + AbilityRules.ReachExtra / 2;
            Assert.IsFalse(PromptKeyRules.ShowPlayPrompt(false, double.MaxValue, false, false, far));
            Assert.IsTrue(PromptKeyRules.ShowPlayPrompt(false, double.MaxValue, false, false, far, AbilityRules.HearRange(HabitatPhraseBook.HearRange, true)));
        }

        [Test]
        public void HighNestOpensOnlyWithWindsparrow()
        {
            CollectionAssert.AreEquivalent(new[] { "bird" }, GateRules.SpeciesWith(GateRules.AbilityFor(GateKind.HighNest)));
        }
    }
}
