// 역할: 여러 장 도움말(TutorialPages) 검사 — 장마다 번역표 글(네 언어)과 그림 장면이 있고, 숨은 덤불 도움말에 경계 막대 장이 있는지.
using System.Collections.Generic;
using System.IO;
using BrambleSong.Logic;
using NUnit.Framework;

namespace BrambleSong.Tests
{
    public class TutorialPagesTests
    {
        private static Dictionary<string, string[]> LoadStrings()
        {
            var dir = new DirectoryInfo(TestContext.CurrentContext.TestDirectory);
            string path = null;
            while (dir != null && path == null)
            {
                var p = Path.Combine(dir.FullName, "Assets", "_Project", "Localization", "Resources", "Strings.txt");
                if (File.Exists(p)) path = p;
                dir = dir.Parent;
            }
            Assert.IsNotNull(path, "번역표를 찾지 못했다");
            var map = new Dictionary<string, string[]>();
            foreach (var line in File.ReadAllLines(path))
            {
                if (line.Length == 0 || line.StartsWith("#")) continue;
                var cols = line.Split('\t');
                map[cols[0]] = cols;
            }
            return map;
        }

        [Test]
        public void EveryPageHasTextAndArt()
        {
            var strings = LoadStrings();
            foreach (var card in TutorialPages.SplitCards)
            {
                var pages = TutorialPages.For(card);
                Assert.Greater(pages.Length, 1, card);
                Assert.AreEqual(card, pages[0], card + ": 첫 장은 카드 자기 키(튜토리얼 진행·읽음 표시가 이 키를 본다)");
                foreach (var page in pages)
                {
                    Assert.IsTrue(strings.ContainsKey(page), page + " 번역표에 없음");
                    Assert.GreaterOrEqual(strings[page].Length, 5, page + " 네 언어 칸");
                    for (int i = 1; i <= 4; i++) Assert.IsNotEmpty(strings[page][i].Trim(), page + " 언어 칸 " + i);
                    Assert.IsNotNull(TutorialArt.For(page), page + " 그림 장면 없음");
                }
            }
        }

        [Test]
        public void UnsplitCardIsItself()
        {
            // 환영 카드는 12-20에 두 장(할 일 안내)으로 나눴다. 나누지 않은 카드 예로 사나운 라비 카드를 본다.
            CollectionAssert.AreEqual(new[] { "tutorial.once.fierce" }, TutorialPages.For("tutorial.once.fierce"));
        }

        [Test]
        public void HiddenBushCardExplainsAlertWithBar()
        {
            // 사용자 지적: 덤불 도움말에 "라비의 경계" 막대 설명이 빠졌다 → 막대 그림이 있는 장이 있어야 한다.
            bool hasAlertBar = false, hasSlots = false;
            foreach (var page in TutorialPages.For("tutorial.once.hidden"))
            {
                var scene = TutorialArt.For(page);
                if (scene.Widget == TutorialArtWidget.AlertBar) hasAlertBar = true;
                if (scene.Widget == TutorialArtWidget.StreakSlots) hasSlots = true;
            }
            Assert.IsTrue(hasAlertBar, "경계 막대 장");
            Assert.IsTrue(hasSlots, "토막 칸 장");
            bool callBar = false;
            foreach (var page in TutorialPages.For("tutorial.once.call")) callBar |= TutorialArt.For(page).Widget == TutorialArtWidget.AlertBar;
            Assert.IsTrue(callBar, "한 키 부르기 도움말에도 경계 막대 장");
        }
    }
}
