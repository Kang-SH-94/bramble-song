// 역할: 도감 번호 표와 목록 차례·힌트 표시 규칙(DexNumbers, DexOrderRules)을 검사한다.
// 어디에 쓰나: EditMode 테스트(Unity 없이 dotnet에서도 돈다).
using System.Collections.Generic;
using BrambleSong.Logic;
using NUnit.Framework;

namespace BrambleSong.Tests
{
    public class DexOrderTests
    {
        // 이미 매긴 번호. 새 라비를 넣어도 이 줄은 고치지 않는다: 여기가 빨간불이면 표 가운데에 끼우거나 지운 것이다.
        private const string FirstNumbers =
            "mouse squirrel butterfly moth fox bird hedgehog owl rabbit flowerbadger snail carp otter bear sheep deer mistheron " +
            "toad newt turtle wisp mooncatfish mole bat crab raccoon lizard wolf crystalpangolin boar snake bison panther croc hawk " +
            "ladybug starcat kiwi chameleon sloth cometbird tapir rhino scorpion elk skymanta ursa galaxyturtle songbird";

        private readonly List<string> scratch = new List<string>();

        [Test]
        public void GivenNumbersNeverChange()
        {
            var ids = FirstNumbers.Split(' ');
            for (int i = 0; i < ids.Length; i++) Assert.AreEqual(i + 1, DexNumbers.Of(ids[i]), ids[i]);
        }

        [Test]
        public void EveryLabiHasItsOwnNumber()
        {
            var used = new HashSet<int>();
            foreach (var id in MonsterCatalog.All.Keys)
            {
                int n = DexNumbers.Of(id);
                Assert.Greater(n, 0, id + ": DexNumbers 표 맨 끝에 더하세요");
                Assert.IsTrue(used.Add(n), id + ": 번호가 겹침");
            }
            Assert.AreEqual(MonsterCatalog.All.Count, DexNumbers.Count, "표에 없는 라비 이름이 있거나 두 번 적혔다");
        }

        [Test]
        public void CollectedOrderPutsTamedThenHintedThenRest()
        {
            var save = new SaveData();
            save.DexFor("wolf").Caught = true;
            save.DexFor("fox").Caught = true;
            save.DexFor("owl").HintKeys.Add("hint.wrong_time");
            save.DexFor("carp").KnowsInstrument = true; // 악기만 알아낸 것도 힌트다
            var order = new List<string>();
            DexOrderRules.Build(save, DexSort.Collected, order);
            CollectionAssert.AreEqual(new[] { "fox", "wolf", "owl", "carp", "mouse", "squirrel" }, order.GetRange(0, 6));
            Assert.AreEqual(MonsterCatalog.All.Count, order.Count);
        }

        [Test]
        public void NumberOrderIgnoresProgress()
        {
            var save = new SaveData();
            save.DexFor("songbird").Caught = true;
            var order = new List<string>();
            DexOrderRules.Build(save, DexSort.Number, order);
            for (int i = 0; i < order.Count; i++) Assert.AreEqual(i + 1, DexNumbers.Of(order[i]));
        }

        [Test]
        public void HintCountMatchesTheLinesShown()
        {
            var save = new SaveData();
            // 바람참새는 시간과 날씨를 모두 따져 두 단서의 글이 같다: 한 개로 센다.
            var bird = save.DexFor("bird");
            bird.HintKeys.Add("hint.wrong_time");
            bird.HintKeys.Add("hint.wrong_weather");
            Assert.AreEqual(1, DexOrderRules.HintCount(bird, MonsterCatalog.Get("bird"), scratch));
            bird.KnowsInstrument = true;
            Assert.AreEqual(2, DexOrderRules.HintCount(bird, MonsterCatalog.Get("bird"), scratch));
            // "오늘은 숨었어요"는 다음 날이면 틀린 말이라 힌트로 치지 않는다.
            var fox = save.DexFor("fox");
            fox.HintKeys.Add("hint.fled_today");
            int none = DexOrderRules.HintCount(fox, MonsterCatalog.Get("fox"), scratch);
            Assert.AreEqual(0, none);
            Assert.AreEqual(DexKnowledge.Unknown, DexOrderRules.KnowledgeOf(fox, none));
        }

        [Test]
        public void NewHintMarkGoesAwayOnceSeenAndComesBackWithAnotherHint()
        {
            var entry = new DexEntry { SpeciesId = "fox" };
            Assert.IsFalse(DexOrderRules.HasNewHint(entry, 0));
            Assert.IsTrue(DexOrderRules.HasNewHint(entry, 1));
            DexOrderRules.MarkSeen(entry, 1);
            Assert.IsFalse(DexOrderRules.HasNewHint(entry, 1));
            Assert.IsTrue(DexOrderRules.HasNewHint(entry, 2));
            entry.Caught = true;
            Assert.IsFalse(DexOrderRules.HasNewHint(entry, 2), "테이밍한 라비에는 새 힌트 딱지를 붙이지 않는다");
        }

        [Test]
        public void SavedSortReadsBackAndUnknownValueFallsBack()
        {
            Assert.AreEqual(DexSort.Collected, DexOrderRules.Read(new SaveData().DexSort));
            Assert.AreEqual(DexSort.Number, DexOrderRules.Read((int)DexSort.Number));
            Assert.AreEqual(DexSort.Collected, DexOrderRules.Read(99));
            Assert.AreEqual(DexSort.Collected, DexOrderRules.Next(DexOrderRules.Next(DexSort.Collected)));
        }
    }
}
