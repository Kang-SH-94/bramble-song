// 역할: 서식지 머리 위 안내의 키 칸(E/R) 표 테스트. 어디에 쓰나: EditMode 테스트(Unity 없이 dotnet에서도 돈다).
using BrambleSong.Logic;
using NUnit.Framework;

namespace BrambleSong.Tests
{
    public class PromptKeyRulesTests
    {
        [Test]
        public void InstrumentPromptsShowInstrumentKey()
        {
            // 노래 자리(확성기) "악기 꺼내 곡 부르기"가 E로 보이던 버그
            Assert.IsTrue(PromptKeyRules.UsesInstrumentKey(HabitatPrompt.Pole));
            Assert.IsTrue(PromptKeyRules.UsesInstrumentKey(HabitatPrompt.Play));
        }

        [Test]
        public void InteractPromptsShowInteractKey()
        {
            foreach (var p in new[] { HabitatPrompt.Exit, HabitatPrompt.Tame, HabitatPrompt.Stone, HabitatPrompt.Node, HabitatPrompt.Gate, HabitatPrompt.Bush })
                Assert.IsFalse(PromptKeyRules.UsesInstrumentKey(p), p.ToString());
        }

        [Test]
        public void PlayPromptHiddenOnEmptyFlatEvenIfHerdIsFarAway()
        {
            // 구역 어딘가에 무리가 있기만 해도 평지에서 "악기 꺼내기"가 계속 뜨던 버그(사용자 지적 12-17)
            Assert.IsFalse(PromptKeyRules.ShowPlayPrompt(false, 30, false, false, double.MaxValue));
            Assert.IsFalse(PromptKeyRules.ShowPlayPrompt(false, double.MaxValue, false, false, double.MaxValue));
        }

        [Test]
        public void PlayPromptShownWhenSomethingListensNearby()
        {
            Assert.IsTrue(PromptKeyRules.ShowPlayPrompt(false, HabitatEventRules.LureRange - 0.5, false, false, double.MaxValue));
            Assert.IsTrue(PromptKeyRules.ShowPlayPrompt(true, double.MaxValue, false, false, double.MaxValue));
            Assert.IsTrue(PromptKeyRules.ShowPlayPrompt(false, double.MaxValue, true, false, double.MaxValue));
            Assert.IsTrue(PromptKeyRules.ShowPlayPrompt(false, double.MaxValue, false, true, double.MaxValue));
            Assert.IsTrue(PromptKeyRules.ShowPlayPrompt(false, double.MaxValue, false, false, HabitatPhraseBook.HearRange - 0.5));
            Assert.IsFalse(PromptKeyRules.ShowPlayPrompt(false, double.MaxValue, false, false, HabitatPhraseBook.HearRange + 0.5));
        }
    }
}
