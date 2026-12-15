// 역할: 라비 몸짓 부위 이름 표 검사(꼬리 없는 라비에 꼬리가 없고, 한 종 안에서 이름이 안 겹치고, 번역표에 다 있다).
// 붙이는 곳: 없음 (EditMode 테스트). 시험 소감: 꼬리가 없는 라비인데 "꼬리"라고 떴다.
using System.IO;
using System.Linq;
using BrambleSong.Logic;
using NUnit.Framework;

namespace BrambleSong.Tests
{
    public class GestureBodyPartsTests
    {
        [TestCase("moth")]
        [TestCase("butterfly")]
        [TestCase("snail")]
        [TestCase("crab")]
        [TestCase("toad")]
        [TestCase("wisp")]
        [TestCase("bear")]
        public void TaillessLabiHaveNoTail(string id)
        {
            CollectionAssert.DoesNotContain(GestureBodyParts.KeysFor(id), GestureBodyParts.Prefix + "tail");
        }

        [Test]
        public void NamesDoNotRepeatWithinASpecies()
        {
            foreach (var id in MonsterCatalog.All.Keys)
            {
                var keys = GestureBodyParts.KeysFor(id);
                Assert.AreEqual(8, keys.Length, id);
                Assert.AreEqual(keys.Length, keys.Distinct().Count(), id + " 몸짓 이름이 겹침: " + string.Join(", ", keys));
            }
        }

        [Test]
        public void EveryPartHasStrings()
        {
            var table = LocalizationTable.Parse(File.ReadAllText(StringsFileTests.FindStringsFile()));
            foreach (var p in GestureBodyParts.AllPartNames().Distinct())
                Assert.IsTrue(table.Has(GestureBodyParts.Prefix + p), "번역표에 없음: " + p);
        }
    }
}
