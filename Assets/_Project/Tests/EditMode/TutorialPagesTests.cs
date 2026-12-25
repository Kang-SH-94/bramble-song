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

        // 부르기를 한 키로 바꾼 뒤에도 첫 카드는 "가락을 불어요"라고 가르쳤다(12-25 사용자 "옛날 튜토리얼이네").
        // 새 방식이 켜져 있는 동안 뜨는 카드·안내에 옛 부르기 말이 남으면 잡는다.
        [Test]
        public void ShownTutorialTeachesTheOneKeyCall()
        {
            if (!CallRules.Enabled) Assert.Ignore("옛 부르기로 돌려 둔 상태");
            var strings = LoadStrings();
            var shown = new List<string>();
            foreach (var card in TutorialFlow.CardTextKeys()) shown.AddRange(TutorialPages.For(card));
            foreach (TutorialStage stage in System.Enum.GetValues(typeof(TutorialStage)))
            {
                var flow = new TutorialFlow(new TutorialData { Stage = stage });
                foreach (TutorialScreen screen in System.Enum.GetValues(typeof(TutorialScreen)))
                {
                    string key = flow.Current(screen).TextKey;
                    if (key != null) shown.Add(key);
                }
            }
            CollectionAssert.DoesNotContain(shown, "tutorial.once.hidden");
            CollectionAssert.DoesNotContain(shown, "tutorial.probe");
            string[] old = { "이어 불", "토막 하나로", "가락 키로", "꺼내 가락을 불어요", "without a break", "take out your instrument and play\\n", "旋律を吹く\\nラビ", "吹奏旋律\\n用拉比" };
            foreach (var key in shown)
                foreach (var cell in strings[key])
                    foreach (var word in old) Assert.IsFalse(cell.ToLowerInvariant().Contains(word), key + ": 옛 부르기 말 \"" + word + "\"");
        }

        // 서식지에서 가락을 부는 키는 1 2 3 4(Play)다: 걷는 손 그대로 움직여 끝낼 수 있게(D가 걷기와 겹쳐 연주가 안 끝나던 지적).
        // 테이밍과 공연만 D F J K(Rhythm)로 적는다.
        [Test]
        public void HabitatHelpShowsNumberKeysForPhrases()
        {
            var strings = LoadStrings();
            foreach (var key in new[] { "tutorial.once.pole", "tutorial.once.hidden", "tutorial.once.hidden.p4", "tutorial.once.herd.p2", "tutorial.once.song.p2" })
                for (int lang = 1; lang <= 4; lang++)
                {
                    StringAssert.Contains("@Play ", strings[key][lang], key);
                    StringAssert.DoesNotContain("@Rhythm", strings[key][lang], key);
                }
            foreach (var pair in strings)
                if (pair.Key.StartsWith("tutorial.once.boss") || pair.Key.StartsWith("tutorial.once.b_stage"))
                    foreach (var cell in pair.Value) StringAssert.DoesNotContain("@Play", cell, pair.Key);
        }

        // 막힌 자리 안내가 괄호에 라비 이름을 늘어놓아 아직 못 만난 라비까지 알려 줬다(사용자 지적 12-26).
        // 이름을 끼울 자리({0}이 바위의 힘 숫자인 줄 빼고)와 괄호가 없어야 한다.
        [Test]
        public void GateHintsDoNotNameLabi()
        {
            foreach (var pair in LoadStrings())
            {
                if (!pair.Key.StartsWith("gate.need.") || pair.Key == "gate.need.boulder" || pair.Key == "gate.need.boulder_push") continue;
                for (int lang = 1; lang <= 4; lang++) StringAssert.DoesNotContain("{", pair.Value[lang], pair.Key);
            }
            StringAssert.DoesNotContain("{1}", LoadStrings()["gate.need.boulder_push"][1]);
        }

        // 막힌 자리 안내가 괄호에 라비 이름을 늘어놓아 아직 못 만난 라비까지 알려 줬다(사용자 지적 12-26).
        // 이름을 끼울 자리({0}이 바위의 힘 숫자인 줄 빼고)와 괄호가 없어야 한다.
        [Test]
        public void GateHintsDoNotNameLabi()
        {
            foreach (var pair in LoadStrings())
            {
                if (!pair.Key.StartsWith("gate.need.") || pair.Key == "gate.need.boulder" || pair.Key == "gate.need.boulder_push") continue;
                for (int lang = 1; lang <= 4; lang++) StringAssert.DoesNotContain("{", pair.Value[lang], pair.Key);
            }
            StringAssert.DoesNotContain("{1}", LoadStrings()["gate.need.boulder_push"][1]);
        }

        [Test]
        public void CallCardTeachesEveryKeyOfTheCall()
        {
            var strings = LoadStrings();
            for (int lang = 1; lang <= 4; lang++)
            {
                string all = "";
                foreach (var page in TutorialPages.For("tutorial.once.call")) all += "\\n" + strings[page][lang];
                foreach (var action in new[] { "Instrument", "Cheer", "SwitchInstrument", "CallSong", "Sneak", "Interact" })
                    StringAssert.Contains("\\n@" + action + " ", all, "언어 칸 " + lang + ": 부르기 도움말에 키가 빠졌다");
            }
        }
    }
}
