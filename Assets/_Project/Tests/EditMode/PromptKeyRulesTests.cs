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
    }
}
