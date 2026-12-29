// 역할: 라비 속성 표(ElementRules)가 기획서 "속성과 지역"과 같은지, 풀어 주기 고리가 한 바퀴로 닫히는지 검사한다.
// 붙이는 곳: 없음 (EditMode 테스트).
using System.Collections.Generic;
using BrambleSong.Logic;
using NUnit.Framework;

namespace BrambleSong.Tests
{
    public class ElementTests
    {
        [Test]
        public void EverySpeciesIsListedWithAnElement()
        {
            // 표에 빠진 종이 생기면 지역 속성으로 조용히 떨어지므로, 새 종을 더할 때 표에도 적게 한다.
            foreach (var s in MonsterCatalog.All.Values)
                Assert.IsTrue(ElementRules.IsListed(s.Id), s.Id + "의 속성이 표에 없어요");
        }

        [Test]
        public void CurrentRosterCountsMatchDesignDoc()
        {
            // 기획서: 풀 7, 물 4, 이끼 6, 흙 8, 바람 2, 별 3, 전기 1, 바다 0
            // + 흔적 우두머리 4종(12-18): 풀·물·이끼·흙 하나씩(사는 서식지 속성)
            // + 별빛 숲 13종(12-20): 별 10, 손님 이끼(꿈나무늘보)·흙(운석코뿔소)·전기(망원경카멜레온) 하나씩
            // + 동물이 아닌 라비 6종(12-28): 바람 2(홀씨뭉치·메아리꼬마), 물·이끼·흙·별 하나씩
            // + 지지직(12-29): 늪에 사는 라디오라 전기
            var expect = new Dictionary<LabiElement, int>
            {
                { LabiElement.Leaf, 8 }, { LabiElement.Water, 6 }, { LabiElement.Moss, 9 }, { LabiElement.Earth, 11 },
                { LabiElement.Wind, 5 }, { LabiElement.Star, 14 }, { LabiElement.Electric, 3 }, { LabiElement.Sea, 0 },
            };
            var count = new Dictionary<LabiElement, int>();
            foreach (var s in MonsterCatalog.All.Values)
            {
                int c;
                count.TryGetValue(s.Element, out c);
                count[s.Element] = c + 1;
            }
            foreach (var kv in expect)
            {
                int c;
                count.TryGetValue(kv.Key, out c);
                Assert.AreEqual(kv.Value, c, kv.Key + " 속성 종 수");
            }
        }

        [Test]
        public void HabitatsKeepTheirElements()
        {
            Assert.AreEqual(LabiElement.Leaf, ElementRules.OfHabitat(HabitatId.Glade));
            Assert.AreEqual(LabiElement.Water, ElementRules.OfHabitat(HabitatId.Spring));
            Assert.AreEqual(LabiElement.Moss, ElementRules.OfHabitat(HabitatId.Swamp));
            Assert.AreEqual(LabiElement.Earth, ElementRules.OfHabitat(HabitatId.Cave));
        }

        [Test]
        public void ClearRingVisitsEveryElementOnce()
        {
            // 바람→이끼→물→흙→전기→별→바다→풀→바람: 장막 주인에서 "푸는 쪽"으로 거꾸로 따라가면 8번에 제자리로 온다.
            var seen = new HashSet<LabiElement>();
            var e = LabiElement.Moss;
            for (int i = 0; i < ElementRules.Count; i++)
            {
                Assert.IsTrue(seen.Add(e), e + "가 고리에 두 번 나와요");
                e = ElementRules.ClearedBy(e);
            }
            Assert.AreEqual(LabiElement.Moss, e);
            Assert.AreEqual(ElementRules.Count, seen.Count);
            Assert.IsTrue(ElementRules.Clears(LabiElement.Wind, LabiElement.Moss), "바람은 안개를 걷는다");
            Assert.IsTrue(ElementRules.Clears(LabiElement.Earth, LabiElement.Electric), "흙은 전기를 땅으로 흘린다");
            Assert.IsFalse(ElementRules.Clears(LabiElement.Moss, LabiElement.Wind), "고리는 한 방향");
        }

        [Test]
        public void VeilOrderMatchesElements()
        {
            Assert.AreEqual(ElementVeil.Pollen, ElementRules.VeilOf(LabiElement.Leaf));
            Assert.AreEqual(ElementVeil.Spray, ElementRules.VeilOf(LabiElement.Water));
            Assert.AreEqual(ElementVeil.Fog, ElementRules.VeilOf(LabiElement.Moss));
            Assert.AreEqual(ElementVeil.Thorns, ElementRules.VeilOf(LabiElement.Earth));
            Assert.AreEqual(ElementVeil.Dark, ElementRules.VeilOf(LabiElement.Star));
        }

        [Test]
        public void FavoritePhrasesStayInFirstGradeKeys()
        {
            // 1등급 악기(4키)로도 낼 수 있어야 첫 지역부터 쓸 수 있다.
            for (int i = 0; i < ElementRules.Count; i++)
                Assert.LessOrEqual((int)ElementRules.FavoritePhrase((LabiElement)i), (int)PhraseKind.Trill);
        }

        [Test]
        public void NameKeysExistForEveryElement()
        {
            var keys = new HashSet<string>();
            for (int i = 0; i < ElementRules.Count; i++)
                Assert.IsTrue(keys.Add(ElementRules.NameKey((LabiElement)i)));
        }

        [Test]
        public void HomeBoostFollowsHabitatElement()
        {
            Assert.IsTrue(ElementRules.IsHome("mole", HabitatId.Cave));
            Assert.IsFalse(ElementRules.IsHome("mole", HabitatId.Spring));
        }
        [Test]
        public void FavoriteBonusOnlyForTheElementsPhrase()
        {
            Assert.AreEqual(ElementRules.FavoriteLikeWeight, ElementRules.FavoriteBonus(LabiElement.Earth, PhraseKind.Fall));
            Assert.AreEqual(0, ElementRules.FavoriteBonus(LabiElement.Earth, PhraseKind.Trill));
        }

        [Test]
        public void MatchingCompanionHalvesBossDuelGauge()
        {
            // 동굴(흙) 우두머리의 가시는 물 동료(이슬달팽이)가 무르게 한다. 맞는 동료면 게이지가 절반.
            Assert.IsTrue(ElementRules.CompanionClearsHabitat("snail", HabitatId.Cave));
            Assert.IsFalse(ElementRules.CompanionClearsHabitat("mole", HabitatId.Cave));
            Assert.IsFalse(ElementRules.CompanionClearsHabitat(null, HabitatId.Cave));
            Assert.Less(TrailBossRules.DuelGaugeFor(true), TrailBossRules.DuelGaugeFor(false));
            Assert.AreEqual(TrailBossRules.DuelGaugeMax, TrailBossRules.DuelGaugeFor(false), "맞는 동료가 없으면 원래 값");
        }

        [Test]
        public void SwitchOffKeepsBossGaugeUnchanged()
        {
            // 기능 스위치가 꺼져 있으면 지금 게임과 똑같아야 한다.
            bool on = ElementRules.Enabled; // 스위치(상수)를 변수로 받아 "닿지 않는 코드" 경고를 피한다
            if (on) Assert.Ignore("스위치가 켜져 있음");
            var b = new BossDuelState(HabitatId.Cave, "snail");
            Assert.IsFalse(b.ElementMatch);
            Assert.AreEqual(TrailBossRules.DuelGaugeMax, b.GaugeMax);
        }
    }
}
