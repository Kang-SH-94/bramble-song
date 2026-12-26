// 역할: 번역표 읽기 규칙과, 실제 번역표(Localization/Resources/Strings.txt)에 빠진 칸·틀린 자리표시가 없는지 검사한다.
// 실제 표 검사는 Unity Test Runner와 자동 검사(dotnet) 둘 다에서 돌도록 파일을 직접 읽는다 (Unity 기능 없이).
using System;
using System.Collections.Generic;
using System.IO;
using System.Text.RegularExpressions;
using BrambleSong.Logic;
using NUnit.Framework;

namespace BrambleSong.Tests
{
    public class LocalizationTableTests
    {
        private const string Sample =
            "# 설명 줄\n" +
            "key\tko\ten\tja\tzh\n" +
            "menu.start\t시작\tStart\tスタート\t开始\n" +
            "\n" +
            "menu.only_en\t\tOnly English\t\t\n" +
            "hud.coins\t{0} 골드\t{0} gold\t{0} ゴールド\t{0} 金币\n" +
            "text.lines\t첫 줄\\n둘째 줄\tLine one\\nLine two\t\t\n";

        /// <summary>"나무이(가) 모자라요"처럼 괄호가 그대로 보이던 글: 앞 글자의 받침에 맞는 조사 하나만 남는다.</summary>
        [TestCase("나무이(가) 모자라요", "나무가 모자라요")]
        [TestCase("돌이(가) 모자라요", "돌이 모자라요")]
        [TestCase("피리을(를) 다듬었어요", "피리를 다듬었어요")]
        [TestCase("숲속 빈터 2은(는) 잠겨 있어요", "숲속 빈터 2는 잠겨 있어요")]
        [TestCase("마을(으)로 가요 · 시간이 밤(으)로 흘러요", "마을로 가요 · 시간이 밤으로 흘러요")]
        [TestCase("숲속 빈터 3(으)로 가기", "숲속 빈터 3으로 가기")]
        [TestCase("아침(이)나 낮", "아침이나 낮")]
        [TestCase("비(이)나 안개", "비나 안개")]
        [TestCase("Lv(으)로", "Lv(으)로")]
        [TestCase("괄호 (없음)", "괄호 (없음)")]
        public void KoreanParticlesFollowTheLetterBefore(string raw, string shown)
        {
            Assert.AreEqual(shown, KoreanParticles.Resolve(raw));
        }

        [Test]
        public void ReadsEveryLanguage()
        {
            var t = LocalizationTable.Parse(Sample);
            CollectionAssert.IsEmpty(t.Errors);
            Assert.AreEqual("시작", t.Get("menu.start", Language.Korean));
            Assert.AreEqual("Start", t.Get("menu.start", Language.English));
            Assert.AreEqual("スタート", t.Get("menu.start", Language.Japanese));
            Assert.AreEqual("开始", t.Get("menu.start", Language.ChineseSimplified));
        }

        /// <summary>칸 앞뒤 빈칸은 잘리므로 \\s로 적는다: 도감 힌트가 "아침이나낮에"로 붙어 보인 버그.</summary>
        [Test]
        public void SpaceEscapeKeepsEdgeSpaces()
        {
            var t = LocalizationTable.Parse("key\tko\ten\tja\tzh\nword.or\t(이)나\\s\t\\sor\\s\tか\t或\n");
            Assert.AreEqual("(이)나 ", t.Get("word.or", Language.Korean));
            Assert.AreEqual(" or ", t.Get("word.or", Language.English));
        }

        [Test]
        public void EmptyCellFallsBackToEnglish()
        {
            var t = LocalizationTable.Parse(Sample);
            Assert.AreEqual("Only English", t.Get("menu.only_en", Language.Japanese));
            Assert.IsFalse(t.HasOwnText("menu.only_en", Language.Japanese));
        }

        [Test]
        public void MissingKeyShowsKeyItself()
        {
            var t = LocalizationTable.Parse(Sample);
            Assert.AreEqual("no.such.key", t.Get("no.such.key", Language.Korean));
            Assert.AreEqual(string.Empty, t.Get(null, Language.Korean));
        }

        [Test]
        public void BackslashNBecomesNewLine()
        {
            var t = LocalizationTable.Parse(Sample);
            Assert.AreEqual("첫 줄\n둘째 줄", t.Get("text.lines", Language.Korean));
        }

        [Test]
        public void FormatsAndSurvivesBadPattern()
        {
            var t = LocalizationTable.Parse(Sample + "bad.pattern\t{0 골드\t{0 gold\t\t\n");
            Assert.AreEqual("12 골드", t.Format("hud.coins", Language.Korean, 12));
            Assert.AreEqual("{0 골드", t.Format("bad.pattern", Language.Korean, 12));
        }

        [Test]
        public void ColumnOrderComesFromHeader()
        {
            var t = LocalizationTable.Parse("en\tkey\tko\nYes\tui.yes\t네\n");
            CollectionAssert.IsEmpty(t.Errors);
            Assert.AreEqual("네", t.Get("ui.yes", Language.Korean));
            Assert.AreEqual("Yes", t.Get("ui.yes", Language.ChineseSimplified));
        }

        [Test]
        public void ReportsDuplicateKeyAndExtraTab()
        {
            var t = LocalizationTable.Parse("key\tko\ten\na\t가\tA\na\t나\tB\nb\t다\tC\textra\n");
            Assert.AreEqual(2, t.Errors.Count);
            Assert.AreEqual("가", t.Get("a", Language.Korean));
        }

        [Test]
        public void FindsPlaceholderIndexes()
        {
            CollectionAssert.AreEqual(new[] { 0, 1 }, LocalizationTable.PlaceholderIndexes("{1}개 중 {0:N0} {{x}}"));
            CollectionAssert.IsEmpty(LocalizationTable.PlaceholderIndexes("없음"));
        }

        [Test]
        public void LanguageCodesRoundTrip()
        {
            foreach (Language l in Enum.GetValues(typeof(Language)))
            {
                Language back;
                Assert.IsTrue(LanguageCodes.TryParse(LanguageCodes.Code(l), out back));
                Assert.AreEqual(l, back);
            }
            Assert.AreEqual(Language.English, LanguageCodes.Sanitize(99));
            Assert.AreEqual(Language.Japanese, LanguageCodes.Sanitize(2));
        }
    }

    /// <summary>실제 번역표 검사. 새 글자를 더할 때 네 언어 칸·자리표시가 맞는지 자동으로 지킨다 (작업 규칙 6번).</summary>
    public class StringsFileTests
    {
        private static readonly Regex KeyPattern = new Regex(@"^[a-z0-9_]+(\.[a-z0-9_]+)+$");

        /// <summary>Unity(작업 폴더 = 프로젝트 폴더)와 dotnet(작업 폴더 = 빌드 폴더) 어디서 돌아도 표를 찾도록 위로 올라가며 찾는다.</summary>
        public static string FindStringsFile()
        {
            foreach (string start in new[] { Directory.GetCurrentDirectory(), AppContext.BaseDirectory })
            {
                var dir = new DirectoryInfo(start);
                while (dir != null)
                {
                    string path = Path.Combine(dir.FullName, "Assets", "_Project", "Localization", "Resources", "Strings.txt");
                    if (File.Exists(path)) return path;
                    dir = dir.Parent;
                }
            }
            return null;
        }

        private static LocalizationTable Load()
        {
            string path = FindStringsFile();
            Assert.IsNotNull(path, "번역표 파일을 찾지 못함");
            return LocalizationTable.Parse(File.ReadAllText(path));
        }

        [Test]
        public void HasNoParseErrors()
        {
            var t = Load();
            CollectionAssert.IsEmpty(t.Errors);
            Assert.Greater(t.Count, 0);
        }

        [Test]
        public void EveryKeyHasEnglishAndKorean()
        {
            var t = Load();
            var missing = new List<string>();
            foreach (string key in t.Keys)
            {
                if (!t.HasOwnText(key, Language.English)) missing.Add(key + " (en)");
                if (!t.HasOwnText(key, Language.Korean)) missing.Add(key + " (ko)");
            }
            CollectionAssert.IsEmpty(missing);
        }

        [Test]
        public void KeysUseDottedLowerCase()
        {
            var bad = new List<string>();
            foreach (string key in Load().Keys) if (!KeyPattern.IsMatch(key)) bad.Add(key);
            CollectionAssert.IsEmpty(bad, "키는 영어 소문자·숫자·_ 를 점으로 이은 모양 (예: menu.start)");
        }

        [Test]
        public void PlaceholdersMatchAcrossLanguages()
        {
            var t = Load();
            var bad = new List<string>();
            foreach (string key in t.Keys)
            {
                var english = LocalizationTable.PlaceholderIndexes(t.Get(key, Language.English));
                foreach (Language l in Enum.GetValues(typeof(Language)))
                {
                    if (!t.HasOwnText(key, l)) continue;
                    if (!english.SetEquals(LocalizationTable.PlaceholderIndexes(t.Get(key, l)))) bad.Add(key + " (" + LanguageCodes.Code(l) + ")");
                }
            }
            CollectionAssert.IsEmpty(bad, "언어마다 {0} {1} 자리표시가 같아야 한다");
        }

        [Test]
        public void WorkshopEffectsMatchRules()
        {
            // 공방 단계 설명은 실제 규칙과 맞아야 한다: 그 레벨에 만들 수 있게 되는 악기만 적는다.
            // 버그: 악기를 목동 레벨로 열던 때 "공방 2레벨: 하프"가 남아 "공방을 안 올렸는데 하프를 만든다"는 지적이 나왔다.
            var t = Load();
            for (int level = 1; level <= BuildingRules.MaxLevel; level++)
            {
                string en = t.Get(VillageRules.EffectKey(BuildingId.Workshop, level), Language.English).ToLowerInvariant();
                Assert.AreEqual(BuildingRules.WorkshopLevelFor(Instrument.Harp) == level, en.Contains("harp"), "공방 " + level + "레벨 설명의 하프");
                Assert.AreEqual(BuildingRules.WorkshopLevelFor(Instrument.Drum) == level, en.Contains("drum"), "공방 " + level + "레벨 설명의 북");
                for (int v = 2; v <= InstrumentVersionRules.Count; v++)
                {
                    string word = v == InstrumentVersionRules.Electric ? "electric" : "synthesizer";
                    Assert.AreEqual(InstrumentVersionRules.WorkshopLevelFor(v) == level, en.Contains(word), "공방 " + level + "레벨 설명의 " + word);
                }
            }
        }

        [Test]
        public void WorkshopEffectDoesNotOfferOwnedInstruments()
        {
            // 버그(12-26 지적): 북을 이미 가졌는데 공방 "다음" 줄에 "북을 만들 수 있어요"가 나왔다.
            var t = Load();
            for (int level = 1; level <= BuildingRules.MaxLevel; level++)
            {
                var none = new SaveData();
                Assert.AreEqual(VillageRules.EffectKey(BuildingId.Workshop, level), VillageRules.EffectKey(BuildingId.Workshop, level, none), "아직 없으면 그대로 알린다");
                var all = new SaveData();
                foreach (var i in VillageRules.CraftableInstruments) all.OwnedInstruments.Add(i);
                string en = t.Get(VillageRules.EffectKey(BuildingId.Workshop, level, all), Language.English).ToLowerInvariant();
                StringAssert.DoesNotContain("harp", en);
                StringAssert.DoesNotContain("drum", en);
                StringAssert.DoesNotContain("craft", en);
                // 악기 말고 좋아지는 것(소리)은 그대로 알린다.
                StringAssert.Contains("sound", en);
                StringAssert.DoesNotContain("building.", en, "번역표에 글이 있어야 한다");
            }
            // 사진 속 저장: 공방 1레벨에 북만 있다. 하프는 아직 만들 수 있고, 다음 레벨의 북은 말하지 않는다.
            var drumOnly = new SaveData();
            drumOnly.OwnedInstruments.Add(Instrument.Drum);
            Assert.AreEqual("building.workshop.effect.1", VillageRules.EffectKey(BuildingId.Workshop, 1, drumOnly));
            Assert.AreEqual("building.workshop.effect.2.owned", VillageRules.EffectKey(BuildingId.Workshop, 2, drumOnly));
        }
    }
}
