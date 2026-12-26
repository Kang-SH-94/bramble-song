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
        [TestCase("<Keyboard>/printScreen", "PrtSc")]
        [TestCase("<Keyboard>/pageDown", "PgDn")]
        [TestCase("<Keyboard>/numpadMultiply", "Num*")]
        [TestCase("<Keyboard>/numpadEnter", "Enter")]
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

        // 걷기 오른쪽 = D, 4키 첫 노트 = D, 살피기 = E, 응원 = Space (처음 키 설정 그대로)
        private static readonly string[] shared = { "<Keyboard>/d", "<Keyboard>/d", "<Keyboard>/e", "<Keyboard>/space" };
        private static readonly KeyUse[] sharedUses = { KeyUse.Walk, KeyUse.Notes, KeyUse.Other, KeyUse.Other };

        [Test]
        public void SwappingNeverLeavesOneKeyDoingTwoThings()
        {
            var swaps = new List<int>();
            Assert.AreEqual(2, KeyNames.PlanSwap(shared, sharedUses, 1, "<Keyboard>/e", swaps), "노트 D를 E로 바꾸면 살피기가 D(걷기)가 되니 막아야 한다");
            Assert.AreEqual(2, KeyNames.PlanSwap(shared, sharedUses, 0, "<Keyboard>/e", swaps), "걷기 D를 E로 바꿔도 살피기가 D(노트)가 된다");
            Assert.AreEqual(-1, KeyNames.PlanSwap(shared, sharedUses, 2, "<Keyboard>/d", swaps));
            CollectionAssert.AreEqual(new[] { 0, 1 }, swaps, "살피기가 D를 가져가면 D를 나눠 쓰던 두 칸이 모두 비켜야 한다");
            Assert.AreEqual(-1, KeyNames.PlanSwap(shared, sharedUses, 2, "<Keyboard>/space", swaps));
            CollectionAssert.AreEqual(new[] { 3 }, swaps);
            Assert.AreEqual(-1, KeyNames.PlanSwap(shared, sharedUses, 1, "<Keyboard>/r", swaps));
            Assert.AreEqual(0, swaps.Count);
            Assert.AreEqual(-1, KeyNames.PlanSwap(shared, sharedUses, 2, "<Keyboard>/e", swaps), "같은 키를 다시 누르면 그대로");
        }

        [Test]
        public void KeysThatWindowsTakesFirstAreNotAccepted()
        {
            foreach (var k in new[] { "leftAlt", "rightAlt", "alt", "leftMeta", "rightMeta" }) Assert.IsTrue(KeyNames.IsSystemKey("<Keyboard>/" + k), k);
            foreach (var k in new[] { "a", "tab", "leftShift", "leftCtrl", "space" }) Assert.IsFalse(KeyNames.IsSystemKey("<Keyboard>/" + k), k);
        }

        [Test]
        public void ArrowKeysAreNotHandedToOtherActions()
        {
            var paths = new List<string> { "<Keyboard>/upArrow", "<Keyboard>/e" };
            var uses = new List<KeyUse> { KeyUse.Notes, KeyUse.Other };
            Assert.AreEqual(1, KeyNames.PlanSwap(paths, uses, 0, "<Keyboard>/e", new List<int>()), "살피기가 위 방향키(걷기)를 받으면 안 된다");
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
