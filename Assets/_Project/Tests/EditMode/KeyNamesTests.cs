// 역할: 키 이름 줄이기와 키 겹침 찾기 테스트.
using System.Collections.Generic;
using BrambleSong.Logic;
using NUnit.Framework;

namespace BrambleSong.Tests
{
    public class KeyNamesTests
    {
        [TestCase("<Keyboard>/e", "E")]
        [TestCase("<Keyboard>/leftShift", "Shift")]
        [TestCase("<Keyboard>/space", "Space")]
        [TestCase("<Keyboard>/escape", "Esc")]
        [TestCase("<Keyboard>/1", "1")]
        [TestCase("<Keyboard>/digit2", "2")]
        [TestCase("<Keyboard>/f5", "F5")]
        [TestCase("<Keyboard>/upArrow", "↑")]
        [TestCase("<Keyboard>/numpad3", "Num3")]
        [TestCase("<Mouse>/leftButton", "LMB")]
        [TestCase("", "")]
        public void ShortNames(string path, string expected)
        {
            Assert.AreEqual(expected, KeyNames.Short(path));
        }

        [Test]
        public void FindsOtherSlotUsingSameKey()
        {
            var paths = new List<string> { "<Keyboard>/e", "<Keyboard>/q", "<Keyboard>/space" };
            Assert.AreEqual(1, KeyNames.FindConflict(paths, 0, "<Keyboard>/Q"));
            Assert.AreEqual(-1, KeyNames.FindConflict(paths, 0, "<Keyboard>/e")); // 자기 자신은 겹침이 아니다
            Assert.AreEqual(-1, KeyNames.FindConflict(paths, 0, "<Keyboard>/r"));
        }
    }
}
