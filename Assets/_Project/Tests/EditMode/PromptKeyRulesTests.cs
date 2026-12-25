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
        public void PlayPromptSaysWhatListens()
        {
            // 반딧불 때문에 뜬 "악기 꺼내기"가 빈자리에 뜬 것으로 보였던 지적(12-26): 안내마다 대상 이름이 다르다.
            const double none = double.MaxValue;
            Assert.AreEqual(PlayTarget.Trail, PromptKeyRules.TargetOf(true, none, false, true, none, 7));
            Assert.AreEqual(PlayTarget.Lost, PromptKeyRules.TargetOf(false, none, true, false, 2, 7));
            Assert.AreEqual(PlayTarget.Firefly, PromptKeyRules.TargetOf(false, none, false, true, 2, 7));
            Assert.AreEqual(PlayTarget.Herd, PromptKeyRules.TargetOf(false, HabitatEventRules.LureRange, false, false, none, 7));
            Assert.AreEqual(PlayTarget.HiddenLabi, PromptKeyRules.TargetOf(false, none, false, false, 6.9, 7));
            Assert.AreEqual(PlayTarget.None, PromptKeyRules.TargetOf(false, none, false, false, 7.1, 7));
            var seen = new System.Collections.Generic.HashSet<string>();
            foreach (PlayTarget t in System.Enum.GetValues(typeof(PlayTarget))) Assert.IsTrue(seen.Add(PromptKeyRules.TextKey(t)), t.ToString());
        }

        [Test]
        public void EveryPhraseLightsMoreFireflies()
        {
            Assert.AreEqual(0, HabitatEventRules.FirefliesLit(0, 4, 9));
            for (int i = 1; i <= 4; i++) Assert.Greater(HabitatEventRules.FirefliesLit(i, 4, 9), HabitatEventRules.FirefliesLit(i - 1, 4, 9));
            Assert.AreEqual(9, HabitatEventRules.FirefliesLit(4, 4, 9));
        }

        [Test]
        public void BubbleKnowsWhenItHidesTheTarget()
        {
            var spot = new PromptSpot { X = 100, Y = 50 };
            Assert.IsTrue(PromptPlacement.Covers(spot, 120, 26, 160, 60, 20, 16), "말풍선 뒤에 있는 대상");
            Assert.IsFalse(PromptPlacement.Covers(spot, 120, 26, 300, 60, 20, 16), "옆에 떨어진 대상");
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
