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

        [Test]
        public void NoteKeysAndWalkKeysDoNotStealEachOther()
        {
            // 걷기 아래 = S, 6키 왼쪽 끝 노트 = S, 4키 첫 노트 = D, 응원 = Space
            var paths = new List<string> { "<Keyboard>/s", "<Keyboard>/s", "<Keyboard>/d", "<Keyboard>/space" };
            var uses = new List<KeyUse> { KeyUse.Walk, KeyUse.Notes, KeyUse.Notes, KeyUse.Other };
            Assert.AreEqual(1, KeyNames.FindConflict(paths, uses, 2, "<Keyboard>/s"), "노트 키를 S로 바꾸면 다른 노트와만 바뀌어야 한다");
            Assert.AreEqual(-1, KeyNames.FindConflict(paths, uses, 0, "<Keyboard>/d"), "걷기 키가 노트 키를 빼앗으면 안 된다");
            Assert.AreEqual(3, KeyNames.FindConflict(paths, uses, 2, "<Keyboard>/space"), "공연 중에도 쓰는 키는 그대로 서로 바꾼다");
        }
    }
}
