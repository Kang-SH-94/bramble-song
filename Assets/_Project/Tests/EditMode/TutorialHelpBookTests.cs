// 역할: 도움말 다시 보기(TutorialHelpBook) 검사 — 본 카드만, 표 순서대로 나오고, 모든 카드 이름이 번역표 네 언어에 있는지.
using System.IO;
using System.Collections.Generic;
using BrambleSong.Logic;
using NUnit.Framework;

namespace BrambleSong.Tests
{
    public class TutorialHelpBookTests
    {
        [Test]
        public void NewGameShowsNothingAndSeenCardsAppearInOrder()
        {
            var d = new TutorialData();
            Assert.AreEqual(0, TutorialHelpBook.Seen(d).Count, "환영 카드도 안 닫은 새 판은 빈 목록");

            var flow = new TutorialFlow(d);
            flow.DismissCard(); // 환영 카드 닫기 → 다음 단계
            d.Seen = (TutorialOnce)(TutorialFlow.BitOf(TutorialOnce.HerdIntro) | TutorialFlow.BitOf(TutorialOnce.FierceIntro));
            var list = TutorialHelpBook.Seen(d);
            Assert.AreEqual(3, list.Count);
            Assert.AreEqual("tutorial.welcome", list[0].TextKey);
            Assert.AreEqual("tutorial.once.fierce", list[1].TextKey);
            Assert.AreEqual("tutorial.once.herd", list[2].TextKey);
            Assert.AreEqual("help.name.herd", list[2].NameKey);
            Assert.AreEqual("Sneak", list[2].KeyAction, "다시 볼 때도 카드 글의 키 자리가 채워져야 한다");
        }

        [Test]
        public void SkippedTutorialStillListsWelcome()
        {
            var d = new TutorialData();
            new TutorialFlow(d).Skip();
            var list = TutorialHelpBook.Seen(d);
            Assert.AreEqual(1, list.Count);
            Assert.AreEqual("tutorial.welcome", list[0].TextKey);
        }

        [Test]
        public void EveryCardHasNameInFourLanguages()
        {
            var dir = new DirectoryInfo(TestContext.CurrentContext.TestDirectory);
            string path = null;
            while (dir != null && path == null)
            {
                var p = Path.Combine(dir.FullName, "Assets", "_Project", "Localization", "Resources", "Strings.txt");
                if (File.Exists(p)) path = p;
                dir = dir.Parent;
            }
            Assert.IsNotNull(path);
            var map = new Dictionary<string, string[]>();
            foreach (var line in File.ReadAllLines(path))
            {
                if (line.Length == 0 || line.StartsWith("#")) continue;
                var cols = line.Split('\t');
                map[cols[0]] = cols;
            }
            foreach (var k in TutorialHelpBook.AllNameKeys())
            {
                Assert.IsTrue(map.ContainsKey(k), "번역표에 도움말 이름이 없다: " + k);
                Assert.GreaterOrEqual(map[k].Length, 5, k);
                for (int i = 1; i < 5; i++) Assert.IsNotEmpty(map[k][i].Trim(), k);
            }
        }
    }
}
